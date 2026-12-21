using System.Collections.Concurrent;
using Opc.Ua;
using Opc.Ua.Client;
using PrinterMonitoring.Backend.Models;

namespace PrinterMonitoring.Backend.Services;

public class PrinterCommandService(
    PrinterConnectionManager connectionManager,
    PrinterNodeDiscovery nodeDiscovery
)
{
    private readonly ConcurrentDictionary<string, PrinterNodeIds> _nodeIds = new(
        StringComparer.OrdinalIgnoreCase
    );

    public async Task<bool> ExecuteAsync(
        string printerId,
        PrinterCommand command,
        CancellationToken cancellationToken
    )
    {
        if (
            !connectionManager.TryGetSession(printerId, out ManagedSession? session)
            || session is null
        )
        {
            return false;
        }

        if (!_nodeIds.TryGetValue(printerId, out PrinterNodeIds? nodes))
        {
            nodes = await nodeDiscovery.DiscoverAsync(session, cancellationToken);
            _nodeIds.TryAdd(printerId, nodes);
        }

        NodeId methodId = command switch
        {
            PrinterCommand.Start => nodes.Start,
            PrinterCommand.Pause => nodes.Pause,
            PrinterCommand.Resume => nodes.Resume,
            PrinterCommand.Stop => nodes.Stop,
            PrinterCommand.Reset => nodes.Reset,
            _ => throw new ArgumentOutOfRangeException(nameof(command), command, null),
        };

        await session.CallAsync(nodes.Printer, methodId, cancellationToken);
        return true;
    }
}
