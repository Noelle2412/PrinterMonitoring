namespace PrinterSimulator.Models;

public sealed record InkLevels(double Black, double Cyan, double Magenta, double Yellow)
{
    public double[] ToArray() => [Black, Cyan, Magenta, Yellow];

    public Dictionary<string, double> ToDictionary() => new(StringComparer.Ordinal)
    {
        ["black"] = Black,
        ["cyan"] = Cyan,
        ["magenta"] = Magenta,
        ["yellow"] = Yellow,
    };
}
