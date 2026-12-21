namespace PrinterSimulator.Models;

public class PrinterState
{
    // Identification
    public string PrinterId { get; set; } = "PRINTER-001";
    public string Manufacturer { get; set; } = "Acme";
    public string Model { get; set; } = "Industrial Printer X1";

    // Operational state
    public PrinterStatus Status { get; set; } = PrinterStatus.Idle;

    public bool IsOnline { get; set; } = true;
    public bool HasError { get; set; } = false;
    public string ErrorMessage { get; set; } = string.Empty;

    // Production
    public string CurrentJob { get; set; } = string.Empty;
    public double Progress { get; set; }
    public int PrintedItems { get; set; }
    public int TargetItems { get; set; }

    // Measurements
    public double Temperature { get; set; } = 25.0;
    public double PaperLevel { get; set; } = 100.0;
    public InkLevels InkLevels { get; set; } = new(78, 81, 79, 73);
}
