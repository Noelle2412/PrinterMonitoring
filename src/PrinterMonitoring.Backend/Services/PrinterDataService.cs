using System.Collections.Concurrent;
using System.Text.Json;
using Opc.Ua;
using PrinterMonitoring.Backend.Models;

namespace PrinterMonitoring.Backend.Services;

public class PrinterDataService
{
    private readonly ConcurrentDictionary<string, PrinterSnapshot> _snapshots = new(
        StringComparer.OrdinalIgnoreCase
    );

    public void UpdateValue(string printerId, string propertyName, DataValue dataValue)
    {
        if (StatusCode.IsBad(dataValue.StatusCode))
        {
            throw new ServiceResultException(dataValue.StatusCode);
        }

        object? value = dataValue.WrappedValue.Value;
        _snapshots.AddOrUpdate(
            printerId,
            _ => ApplyValue(PrinterSnapshot.Empty, propertyName, value),
            (_, current) => ApplyValue(current, propertyName, value)
        );
    }

    private static PrinterSnapshot ApplyValue(
        PrinterSnapshot snapshot,
        string propertyName,
        object? value
    )
    {
        PrinterSnapshot updated = propertyName switch
        {
            "PrinterId" => snapshot with { PrinterId = (string)value! },
            "Manufacturer" => snapshot with { Manufacturer = (string)value! },
            "Model" => snapshot with { Model = (string)value! },
            "State" => snapshot with { State = (int)value! },
            "IsOnline" => snapshot with { IsOnline = (bool)value! },
            "HasError" => snapshot with { HasError = (bool)value! },
            "ErrorMessage" => snapshot with { ErrorMessage = (string)value! },
            "CurrentJob" => snapshot with { CurrentJob = (string)value! },
            "Progress" => snapshot with { Progress = (double)value! },
            "PrintedItems" => snapshot with { PrintedItems = (int)value! },
            "TargetItems" => snapshot with { TargetItems = (int)value! },
            "Temperature" => snapshot with { Temperature = (double)value! },
            "PaperLevel" => snapshot with { PaperLevel = (double)value! },
            "InkLevel" => snapshot with
            {
                InkLevels = JsonSerializer.Deserialize<Dictionary<string, double>>((string)value!)
                    ?? throw new InvalidOperationException("InkLevel must contain a JSON object."),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(propertyName), propertyName, null),
        };

        return updated with
        {
            LastUpdatedUtc = DateTime.UtcNow,
        };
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
