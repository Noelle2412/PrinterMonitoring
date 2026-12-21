namespace PrinterMonitoring.Backend.Configuration;

public class PrinterConnectionOptions
{
    public List<PrinterEndpointOptions> Printers { get; set; } = [];
}

public class PrinterEndpointOptions
{
    public string Id { get; set; } = string.Empty;

    public string EndpointUrl { get; set; } = string.Empty;
}
