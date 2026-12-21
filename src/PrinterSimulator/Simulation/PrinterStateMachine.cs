using PrinterSimulator.Models;

namespace PrinterSimulator.Simulation;

public class PrinterStateMachine
{
    private readonly PrinterState _printer;
    private int _itemsProducedForCurrentJob;

    public PrinterStateMachine(PrinterState printer)
    {
        _printer = printer;
    }

    public bool ExecuteCommand(PrinterCommand command, out string message)
    {
        switch (command)
        {
            case PrinterCommand.Start when _printer.Status == PrinterStatus.Idle:

                StartNewJob();
                message = "Printing started.";
                return true;

            case PrinterCommand.Pause when _printer.Status == PrinterStatus.Printing:

                _printer.Status = PrinterStatus.Paused;
                message = "Printing paused.";
                return true;

            case PrinterCommand.Resume when _printer.Status == PrinterStatus.Paused:

                _printer.Status = PrinterStatus.Printing;
                message = "Printing resumed.";
                return true;

            case PrinterCommand.Stop
                when _printer.Status is PrinterStatus.Printing or PrinterStatus.Paused:

                StopJob();
                message = "Printing stopped.";
                return true;

            case PrinterCommand.Reset
                when _printer.Status is PrinterStatus.Error or PrinterStatus.Idle:

                ResetPrinter();
                message = "Printer reset.";
                return true;

            default:
                message =
                    $"Command '{command}' is not valid "
                    + $"when printer status is '{_printer.Status}'.";

                return false;
        }
    }

    public void Tick()
    {
        switch (_printer.Status)
        {
            case PrinterStatus.Printing:
                HandlePrinting();
                break;
        }

        UpdateTemperature();
    }

    private void StartNewJob()
    {
        _printer.Status = PrinterStatus.Printing;

        _printer.CurrentJob = $"JOB-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        _printer.TargetItems = Random.Shared.Next(20, 51);
        _printer.Progress = 0;

        _itemsProducedForCurrentJob = 0;
    }

    private void HandlePrinting()
    {
        _printer.Progress = Math.Min(_printer.Progress + 10, 100);

        int producedItems = (int)Math.Floor(_printer.TargetItems * _printer.Progress / 100);

        int newlyProduced = producedItems - _itemsProducedForCurrentJob;

        _itemsProducedForCurrentJob = producedItems;

        _printer.PrintedItems += newlyProduced;

        _printer.PaperLevel = Math.Max(0, _printer.PaperLevel - newlyProduced * 0.2);

        _printer.InkLevels = _printer.InkLevels with
        {
            Black = DecreaseInk(_printer.InkLevels.Black),
            Cyan = DecreaseInk(_printer.InkLevels.Cyan),
            Magenta = DecreaseInk(_printer.InkLevels.Magenta),
            Yellow = DecreaseInk(_printer.InkLevels.Yellow),
        };

        if (_printer.Progress >= 100)
        {
            CompleteJob();
        }
    }

    private static double DecreaseInk(double level) => Math.Max(0, level - Random.Shared.NextDouble());

    private void CompleteJob()
    {
        _printer.Status = PrinterStatus.Idle;
    }

    private void StopJob()
    {
        _printer.Status = PrinterStatus.Idle;
        _printer.CurrentJob = string.Empty;
        _printer.Progress = 0;
        _printer.TargetItems = 0;

        _itemsProducedForCurrentJob = 0;
    }

    private void ResetPrinter()
    {
        _printer.Status = PrinterStatus.Idle;
        _printer.HasError = false;
        _printer.ErrorMessage = string.Empty;
        _printer.CurrentJob = string.Empty;
        _printer.Progress = 0;
        _printer.TargetItems = 0;

        _itemsProducedForCurrentJob = 0;
    }

    private void UpdateTemperature()
    {
        if (_printer.Status == PrinterStatus.Printing)
        {
            _printer.Temperature = Math.Min(65, _printer.Temperature + 1.5);
        }
        else
        {
            _printer.Temperature = Math.Max(25, _printer.Temperature - 0.5);
        }
    }

}
