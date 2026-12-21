namespace PrinterMonitoring.Backend.Models;

public record PrinterSnapshot(
    // Identification
    string PrinterId,
    string Manufacturer,
    string Model,
    // Status
    int State,
    bool IsOnline,
    bool HasError,
    string ErrorMessage,
    // Production
    string CurrentJob,
    double Progress,
    int PrintedItems,
    int TargetItems,
    // Sensors
    double Temperature,
    double PaperLevel,
    Dictionary<string, double> InkLevels,
    // Monitoring metadata
    DateTime LastUpdatedUtc
)
{
    public static PrinterSnapshot Empty =>
        new(
            PrinterId: string.Empty,
            Manufacturer: string.Empty,
            Model: string.Empty,
            State: 0,
            IsOnline: false,
            HasError: false,
            ErrorMessage: string.Empty,
            CurrentJob: string.Empty,
            Progress: 0,
            PrintedItems: 0,
            TargetItems: 0,
            Temperature: 0,
            PaperLevel: 0,
            InkLevels: [],
            LastUpdatedUtc: DateTime.MinValue
        );
}
