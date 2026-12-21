using Opc.Ua;
using Opc.Ua.Server.Fluent;
using PrinterSimulator;
using PrinterSimulator.Models;
using PrinterSimulator.OpcUa;
using PrinterSimulator.Services;

var builder = Host.CreateApplicationBuilder(args);

var printerStateService = new PrinterStateService();

builder.Services.AddSingleton(printerStateService);
builder.Services.AddHostedService<PrinterSimulatorService>();

var snapshotCache = new PrinterSnapshotCache(printerStateService);
ServiceResult ExecutePrinterCommand(PrinterCommand command)
{
    bool success = printerStateService.ExecuteCommand(command, out string message);
    if (!success)
    {
        return new ServiceResult(StatusCodes.BadInvalidState, (LocalizedText)message);
    }
    return ServiceResult.Good;
}

const string printerNamespace = "urn:example.com:PrinterMonitoring:PrinterSimulator";

// OPC UA Server
builder
    .Services.AddOpcUa()
    .AddServer(options =>
    {
        options.ApplicationName = "PrinterSimulator";
        options.ApplicationUri = "urn:localhost:PrinterSimulator";
        options.ProductUri = printerNamespace;
        options.EndpointUrls.Add("opc.tcp://localhost:4840/PrinterSimulator");
        options.PkiRoot = Path.Combine(builder.Environment.ContentRootPath, "pki");
        // Allow anonymous users to write and call methods
        options.AnonymousAccess = Opc.Ua.Server.Hosting.AnonymousAccess.Unrestricted;
    })
    .AddNodeManager(printerNamespace, nodes =>
    {
        // Printer object
        var printer = nodes.AddObject("Printer");

        // Folders
        var identification = nodes.AddFolder("Identification", printer.Node.NodeId);
        var status = nodes.AddFolder("Status", printer.Node.NodeId);
        var production = nodes.AddFolder("Production", printer.Node.NodeId);
        var sensors = nodes.AddFolder("Sensors", printer.Node.NodeId);

        // Reading Values
        var pollingInterval = TimeSpan.FromMilliseconds(250);
        nodes
            .Simulation(pollingInterval)
            .OnTick(
                (ctx, elapsed) =>
                {
                    snapshotCache.Refresh();
                }
            );

        // Identification
        nodes
            .AddVariable<string>("PrinterId", identification.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.PrinterId);
        nodes
            .AddVariable<string>("Manufacturer", identification.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.Manufacturer);
        nodes
            .AddVariable<string>("Model", identification.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.Model);

        // Status
        nodes
            .AddVariable<int>("State", status.Node.NodeId)
            .PollEvery(pollingInterval, () => (int)snapshotCache.Current.Status);
        nodes
            .AddVariable<bool>("IsOnline", status.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.IsOnline);
        nodes
            .AddVariable<bool>("HasError", status.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.HasError);
        nodes
            .AddVariable<string>("ErrorMessage", status.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.ErrorMessage);

        // Production
        nodes
            .AddVariable<string>("CurrentJob", production.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.CurrentJob);
        nodes
            .AddVariable<double>("Progress", production.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.Progress);
        nodes
            .AddVariable<int>("PrintedItems", production.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.PrintedItems);
        nodes
            .AddVariable<int>("TargetItems", production.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.TargetItems);

        // Sensors
        nodes
            .AddVariable<double>("Temperature", sensors.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.Temperature);
        nodes
            .AddVariable<double>("PaperLevel", sensors.Node.NodeId)
            .PollEvery(pollingInterval, () => snapshotCache.Current.PaperLevel);
        nodes
            .AddVariable<string>("InkLevel", sensors.Node.NodeId)
            .PollEvery(
                pollingInterval,
                () => System.Text.Json.JsonSerializer.Serialize(
                    snapshotCache.Current.InkLevels.ToDictionary()
                )
            );

        // Methods
        nodes
            .AddMethod("Start", printer.Node.NodeId)
            .OnCall((_, _, _, _, _) => ExecutePrinterCommand(PrinterCommand.Start));
        nodes
            .AddMethod("Pause", printer.Node.NodeId)
            .OnCall((_, _, _, _, _) => ExecutePrinterCommand(PrinterCommand.Pause));

        nodes
            .AddMethod("Stop", printer.Node.NodeId)
            .OnCall((_, _, _, _, _) => ExecutePrinterCommand(PrinterCommand.Stop));
        nodes
            .AddMethod("Reset", printer.Node.NodeId)
            .OnCall((_, _, _, _, _) => ExecutePrinterCommand(PrinterCommand.Reset));
        nodes
            .AddMethod("Resume", printer.Node.NodeId)
            .OnCall((_, _, _, _, _) => ExecutePrinterCommand(PrinterCommand.Resume));
    });

var host = builder.Build();

await host.RunAsync();
