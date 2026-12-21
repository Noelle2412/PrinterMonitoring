using PrinterSimulator.Models;
using PrinterSimulator.Simulation;

namespace PrinterSimulator.Services;

public class PrinterStateService
{
    private readonly object _lock = new();

    private readonly PrinterState _printer;
    private readonly PrinterStateMachine _stateMachine;

    public PrinterStateService()
    {
        _printer = new PrinterState();
        _stateMachine = new PrinterStateMachine(_printer);
    }

    public void Tick()
    {
        lock (_lock)
        {
            _stateMachine.Tick();
        }
    }

    public bool ExecuteCommand(PrinterCommand command, out string message)
    {
        lock (_lock)
        {
            return _stateMachine.ExecuteCommand(command, out message);
        }
    }

    public PrinterSnapshot GetSnapshot()
    {
        lock (_lock)
        {
            return new PrinterSnapshot(
                _printer.PrinterId,
                _printer.Manufacturer,
                _printer.Model,
                _printer.Status,
                _printer.IsOnline,
                _printer.HasError,
                _printer.ErrorMessage,
                _printer.CurrentJob,
                _printer.Progress,
                _printer.PrintedItems,
                _printer.TargetItems,
                _printer.Temperature,
                _printer.PaperLevel,
                _printer.InkLevels
            );
        }
    }
}
