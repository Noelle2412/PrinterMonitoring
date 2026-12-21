using System.Collections.Concurrent;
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

    private readonly ConcurrentDictionary<string, Subscription> _subscriptions = new(
        StringComparer.OrdinalIgnoreCase
    );

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Printer monitoring worker started.");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                foreach (var printer in _options.Printers)
                {
                    if (_subscriptions.ContainsKey(printer.Id))
                    {
                        continue;
                    }

                    try
                    {
                        await SubscribeToPrinterAsync(printer.Id, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error subscribing to printer {PrinterId}.", printer.Id);
                    }
                }

                if (_subscriptions.Count == _options.Printers.Count)
                {
                    await Task.Delay(Timeout.Infinite, stoppingToken);
                }

                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Printer monitoring worker stopping.");
        }
        finally
        {
            foreach (var entry in _subscriptions)
            {
                try
                {
                    if (
                        _connectionManager.TryGetSession(entry.Key, out ManagedSession? session)
                        && session is not null
                    )
                    {
                        await session.RemoveSubscriptionAsync(entry.Value, CancellationToken.None);
                    }
                    else
                    {
                        entry.Value.Dispose();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error removing subscription for {PrinterId}.", entry.Key);
                }
            }

            _subscriptions.Clear();
        }
    }

    private async Task SubscribeToPrinterAsync(
        string printerId,
        CancellationToken cancellationToken
    )
    {
        if (
            !_connectionManager.TryGetSession(printerId, out ManagedSession? session)
            || session is null
        )
        {
            return;
        }

        PrinterNodeIds nodes = await _nodeDiscovery.DiscoverAsync(session, cancellationToken);
        var subscription = new Subscription(session.DefaultSubscription)
        {
            DisplayName = $"PrinterMonitoring-{printerId}",
            PublishingInterval = 250,
        };
        var monitoredNodes = new Dictionary<string, NodeId>
        {
            ["PrinterId"] = nodes.PrinterId,
            ["Manufacturer"] = nodes.Manufacturer,
            ["Model"] = nodes.Model,
            ["State"] = nodes.State,
            ["IsOnline"] = nodes.IsOnline,
            ["HasError"] = nodes.HasError,
            ["ErrorMessage"] = nodes.ErrorMessage,
            ["CurrentJob"] = nodes.CurrentJob,
            ["Progress"] = nodes.Progress,
            ["PrintedItems"] = nodes.PrintedItems,
            ["TargetItems"] = nodes.TargetItems,
            ["Temperature"] = nodes.Temperature,
            ["PaperLevel"] = nodes.PaperLevel,
            ["InkLevel"] = nodes.InkLevel,
        };

        foreach (var monitoredNode in monitoredNodes)
        {
            var monitoredItem = new MonitoredItem(subscription.DefaultItem)
            {
                StartNodeId = monitoredNode.Value,
                DisplayName = monitoredNode.Key,
                AttributeId = Attributes.Value,
                SamplingInterval = 250,
            };
            monitoredItem.Notification += (_, _) => ProcessNotifications(
                printerId,
                monitoredNode.Key,
                monitoredItem
            );
            subscription.AddItem(monitoredItem);
        }

        session.AddSubscription(subscription);
        try
        {
            await subscription.CreateAsync(cancellationToken);
        }
        catch
        {
            await session.RemoveSubscriptionAsync(subscription, CancellationToken.None);
            throw;
        }

        if (!_subscriptions.TryAdd(printerId, subscription))
        {
            await session.RemoveSubscriptionAsync(subscription, CancellationToken.None);
            return;
        }

        _logger.LogInformation("Subscribed to printer {PrinterId} data changes.", printerId);
    }

    private void ProcessNotifications(
        string printerId,
        string propertyName,
        MonitoredItem monitoredItem
    )
    {
        foreach (DataValue value in monitoredItem.DequeueValues())
        {
            try
            {
                _dataService.UpdateValue(printerId, propertyName, value);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error processing {PropertyName} notification for printer {PrinterId}.",
                    propertyName,
                    printerId
                );
            }
        }
    }
}
