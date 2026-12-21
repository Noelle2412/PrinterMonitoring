using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Client.Discovery;
using PrinterMonitoring.Backend.Configuration;

namespace PrinterMonitoring.Backend.Services;

public class PrinterConnectionManager : BackgroundService
{
    private readonly PrinterConnectionOptions _options;
    private readonly IOpcUaDiscoveryService _discovery;
    private readonly IManagedSessionFactory _sessionFactory;
    private readonly OpcUaClientOptions _clientOptions;
    private readonly ILogger<PrinterConnectionManager> _logger;

    private readonly ConcurrentDictionary<string, ManagedSession> _sessions = new();

    public PrinterConnectionManager(
        IOptions<PrinterConnectionOptions> options,
        IOpcUaDiscoveryService discovery,
        IManagedSessionFactory sessionFactory,
        OpcUaClientOptions clientOptions,
        ILogger<PrinterConnectionManager> logger
    )
    {
        _options = options.Value;
        _discovery = discovery;
        _sessionFactory = sessionFactory;
        _clientOptions = clientOptions;
        _logger = logger;
    }

    public bool TryGetSession(string printerId, out ManagedSession? session)
    {
        return _sessions.TryGetValue(printerId, out session);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Printer connection manager starting.");

        try
        {
            foreach (var printer in _options.Printers)
            {
                if (stoppingToken.IsCancellationRequested)
                    break;

                try
                {
                    ManagedSession session = await ConnectPrinterAsync(
                        printer.EndpointUrl,
                        stoppingToken
                    );

                    if (!_sessions.TryAdd(printer.Id, session))
                    {
                        await session.DisposeAsync();
                        _logger.LogWarning("Duplicate printer ID: {PrinterId}", printer.Id);
                        continue;
                    }

                    _logger.LogInformation("Connected to printer {PrinterId}", printer.Id);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to connect to printer {PrinterId}", printer.Id);
                }
            }

            // Keep the managed sessions alive until shutdown.
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Printer connection manager stopping.");
        }
        finally
        {
            foreach (var entry in _sessions)
            {
                try
                {
                    await entry.Value.DisposeAsync();
                    _logger.LogInformation("Disconnected from printer {PrinterId}", entry.Key);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error disposing session for {PrinterId}", entry.Key);
                }
            }

            _sessions.Clear();
        }
    }

    private async Task<ManagedSession> ConnectPrinterAsync(
        string endpointUrl,
        CancellationToken cancellationToken
    )
    {
        // 1. Retrieve the OPC UA application configuration.
        ApplicationConfiguration application =
            _clientOptions.ConfigurationProvider != null
                ? await _clientOptions.ConfigurationProvider.GetAsync(cancellationToken)
                : _clientOptions.Configuration
                    ?? throw new InvalidOperationException(
                        "OPC UA application configuration is missing."
                    );

        // 2. Discover the endpoints offered by this server.
        var endpoints = await _discovery.GetEndpointsAsync(endpointUrl, ct: cancellationToken);

        // 3. Select the endpoint with our configured security.
        EndpointDescription? endpoint = endpoints.Find(e =>
            e.SecurityMode == MessageSecurityMode.SignAndEncrypt
            && e.SecurityPolicyUri == SecurityPolicies.Basic256Sha256
        );

        if (endpoint == null)
        {
            throw new InvalidOperationException(
                $"No matching secure endpoint found at {endpointUrl}"
            );
        }

        // 4. Create a configured endpoint.
        var configuredEndpoint = new ConfiguredEndpoint(
            null,
            endpoint,
            EndpointConfiguration.Create(application)
        );

        // 5. Establish the managed session.
        return await _sessionFactory.ConnectAsync(configuredEndpoint, cancellationToken);
    }
}
