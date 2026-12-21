using PrinterSimulator.Models;

namespace PrinterSimulator.Services;

public sealed record PrinterSnapshot(
    string PrinterId,
    string Manufacturer,
    string Model,
    PrinterStatus Status,
    bool IsOnline,
    bool HasError,
    string ErrorMessage,
    string CurrentJob,
    double Progress,
    int PrintedItems,
    int TargetItems,
    double Temperature,
    double PaperLevel,
    InkLevels InkLevels
)
{
    public bool IsPrinting => Status == PrinterStatus.Printing;
}
