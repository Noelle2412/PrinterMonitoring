using System.Threading;
using PrinterSimulator.Services;

namespace PrinterSimulator.OpcUa;

public sealed class PrinterSnapshotCache
{
    private readonly PrinterStateService _printerStateService;

    private PrinterSnapshot _current;

    public PrinterSnapshotCache(PrinterStateService printerStateService)
    {
        _printerStateService = printerStateService;
        _current = printerStateService.GetSnapshot();
    }

    public PrinterSnapshot Current => Volatile.Read(ref _current);

    public void Refresh()
    {
        var snapshot = _printerStateService.GetSnapshot();

        Volatile.Write(ref _current, snapshot);
    }
}
