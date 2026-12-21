using System.Collections.Concurrent;
using PrinterMonitoring.Backend.Models;

namespace PrinterMonitoring.Backend.Services;

public class PrinterDataService
{
    private readonly ConcurrentDictionary<string, PrinterSnapshot> _snapshots = new(
        StringComparer.OrdinalIgnoreCase
    );

    public void Update(string printerId, PrinterSnapshot snapshot)
    {
        _snapshots[printerId] = snapshot;
    }

    public bool TryGetCurrent(string printerId, out PrinterSnapshot? snapshot)
    {
        return _snapshots.TryGetValue(printerId, out snapshot);
    }

    public IReadOnlyDictionary<string, PrinterSnapshot> GetAll()
    {
        return _snapshots;
    }
}
