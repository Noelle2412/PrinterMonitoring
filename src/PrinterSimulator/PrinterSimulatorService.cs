using PrinterSimulator.Models;
using PrinterSimulator.Services;

namespace PrinterSimulator;

public class PrinterSimulatorService : BackgroundService
{
    private readonly PrinterStateService _printerStateService;
    private readonly ILogger<PrinterSimulatorService> _logger;

    public PrinterSimulatorService(
        PrinterStateService printerStateService,
        ILogger<PrinterSimulatorService> logger
    )
    {
        _printerStateService = printerStateService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Printer simulator started.");

        _printerStateService.ExecuteCommand(PrinterCommand.Start, out var message);

        _logger.LogInformation("{Message}", message);

        while (!stoppingToken.IsCancellationRequested)
        {
            _printerStateService.Tick();

            var snapshot = _printerStateService.GetSnapshot();

            _logger.LogInformation(
                "Printer: {PrinterId} | Status: {Status} | Job: {Job} | Progress: {Progress:F0}% | Printed: {PrintedItems} | Temperature: {Temperature:F1}°C | Paper: {PaperLevel:F1}% | Ink: C {InkLevelC}% M {InkLevelM}% Y {InkLevelY}% K {InkLevelK}%",
                snapshot.PrinterId,
                snapshot.Status,
                snapshot.CurrentJob,
                snapshot.Progress,
                snapshot.PrintedItems,
                snapshot.Temperature,
                snapshot.PaperLevel,
                snapshot.InkLevels.Cyan,
                snapshot.InkLevels.Magenta,
                snapshot.InkLevels.Yellow,
                snapshot.InkLevels.Black
            );
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        }
    }
}
