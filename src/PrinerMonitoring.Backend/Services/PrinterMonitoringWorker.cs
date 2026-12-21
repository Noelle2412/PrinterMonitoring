using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Opc.Ua;
using Opc.Ua.Client;
using PrinterMonitoring.Backend.Configuration;
using PrinterMonitoring.Backend.Models;

namespace PrinterMonitoring.Backend.Services;

public class PrinterMonitoringWorker(
    PrinterConnectionManager connectionManager,
    PrinterNodeDiscovery nodeDiscovery,
    PrinterDataService dataService,
    IOptions<PrinterConnectionOptions> options,
    ILogger<PrinterMonitoringWorker> logger
) : BackgroundService
{
    private readonly PrinterConnectionManager _connectionManager = connectionManager;
    private readonly PrinterNodeDiscovery _nodeDiscovery = nodeDiscovery;
    private readonly PrinterDataService _dataService = dataService;
    private readonly PrinterConnectionOptions _options = options.Value;
    private readonly ILogger<PrinterMonitoringWorker> _logger = logger;

    private readonly ConcurrentDictionary<string, PrinterNodeIds> _nodeIds = new(
        StringComparer.OrdinalIgnoreCase
    );

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Printer monitoring worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            var tasks = _options.Printers.Select(printer =>
                MonitorPrinterAsync(printer.Id, stoppingToken)
            );

            await Task.WhenAll(tasks);

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }

    private async Task MonitorPrinterAsync(string printerId, CancellationToken cancellationToken)
    {
        try
        {
            if (
                !_connectionManager.TryGetSession(printerId, out ManagedSession? session)
                || session is null
            )
            {
                return;
            }

            if (!_nodeIds.TryGetValue(printerId, out var nodeIds))
            {
                nodeIds = await _nodeDiscovery.DiscoverAsync(session, cancellationToken);

                _nodeIds[printerId] = nodeIds;

                _logger.LogInformation("Discovered nodes for {PrinterId}.", printerId);
            }

            // Read all variables concurrently.
            var reads = new Dictionary<string, NodeId>
            {
                ["PrinterId"] = nodeIds.PrinterId,
                ["Manufacturer"] = nodeIds.Manufacturer,
                ["Model"] = nodeIds.Model,
                ["State"] = nodeIds.State,
                ["IsOnline"] = nodeIds.IsOnline,
                ["HasError"] = nodeIds.HasError,
                ["ErrorMessage"] = nodeIds.ErrorMessage,
                ["CurrentJob"] = nodeIds.CurrentJob,
                ["Progress"] = nodeIds.Progress,
                ["PrintedItems"] = nodeIds.PrintedItems,
                ["TargetItems"] = nodeIds.TargetItems,
                ["Temperature"] = nodeIds.Temperature,
                ["PaperLevel"] = nodeIds.PaperLevel,
                ["InkLevel"] = nodeIds.InkLevel,
            };

            var readTasks = reads.ToDictionary(
                item => item.Key,
                item => session.ReadValueAsync(item.Value, cancellationToken)
            );

            await Task.WhenAll(readTasks.Values);

            var values = readTasks.ToDictionary(item => item.Key, item => item.Value.Result);

            // Reject bad OPC UA responses.
            foreach (var item in values)
            {
                if (StatusCode.IsBad(item.Value.StatusCode))
                {
                    throw new ServiceResultException(item.Value.StatusCode);
                }
            }

            var snapshot = new PrinterSnapshot(
                PrinterId: (string)values["PrinterId"].WrappedValue!,
                Manufacturer: (string)values["Manufacturer"].WrappedValue!,
                Model: (string)values["Model"].WrappedValue!,
                State: (int)values["State"].WrappedValue,
                IsOnline: (bool)values["IsOnline"].WrappedValue,
                HasError: (bool)values["HasError"].WrappedValue,
                ErrorMessage: (string)values["ErrorMessage"].WrappedValue!,
                CurrentJob: (string)values["CurrentJob"].WrappedValue!,
                Progress: (double)values["Progress"].WrappedValue,
                PrintedItems: (int)values["PrintedItems"].WrappedValue,
                TargetItems: (int)values["TargetItems"].WrappedValue,
                Temperature: (double)values["Temperature"].WrappedValue,
                PaperLevel: (double)values["PaperLevel"].WrappedValue,
                InkLevels: JsonSerializer.Deserialize<Dictionary<string, double>>(
                    (string)values["InkLevel"].WrappedValue!
                ) ?? throw new InvalidOperationException("InkLevel must contain a JSON object."),
                LastUpdatedUtc: DateTime.Now
            );

            _dataService.Update(printerId, snapshot);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error monitoring printer {PrinterId}.", printerId);
        }
    }
}
