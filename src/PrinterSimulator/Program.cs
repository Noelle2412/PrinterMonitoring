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

        nodes.AddVariable<string>("PrinterId", identification.Node.NodeId)
            .Bind(out IValueUpdater<string> printerIdUpdater);
        nodes.AddVariable<string>("Manufacturer", identification.Node.NodeId)
            .Bind(out IValueUpdater<string> manufacturerUpdater);
        nodes.AddVariable<string>("Model", identification.Node.NodeId)
            .Bind(out IValueUpdater<string> modelUpdater);
        nodes.AddVariable<int>("State", status.Node.NodeId)
            .Bind(out IValueUpdater<int> stateUpdater);
        nodes.AddVariable<bool>("IsOnline", status.Node.NodeId)
            .Bind(out IValueUpdater<bool> isOnlineUpdater);
        nodes.AddVariable<bool>("HasError", status.Node.NodeId)
            .Bind(out IValueUpdater<bool> hasErrorUpdater);
        nodes.AddVariable<string>("ErrorMessage", status.Node.NodeId)
            .Bind(out IValueUpdater<string> errorMessageUpdater);
        nodes.AddVariable<string>("CurrentJob", production.Node.NodeId)
            .Bind(out IValueUpdater<string> currentJobUpdater);
        nodes.AddVariable<double>("Progress", production.Node.NodeId)
            .Bind(out IValueUpdater<double> progressUpdater);
        nodes.AddVariable<int>("PrintedItems", production.Node.NodeId)
            .Bind(out IValueUpdater<int> printedItemsUpdater);
        nodes.AddVariable<int>("TargetItems", production.Node.NodeId)
            .Bind(out IValueUpdater<int> targetItemsUpdater);
        nodes.AddVariable<double>("Temperature", sensors.Node.NodeId)
            .Bind(out IValueUpdater<double> temperatureUpdater);
        nodes.AddVariable<double>("PaperLevel", sensors.Node.NodeId)
            .Bind(out IValueUpdater<double> paperLevelUpdater);
        nodes.AddVariable<string>("InkLevel", sensors.Node.NodeId)
            .Bind(out IValueUpdater<string> inkLevelUpdater);

        nodes
            .Simulation(TimeSpan.FromMilliseconds(250))
            .OnTick(
                (ctx, elapsed) =>
                {
                    snapshotCache.Refresh();
                    var snapshot = snapshotCache.Current;
                    printerIdUpdater.SetValue(snapshot.PrinterId);
                    manufacturerUpdater.SetValue(snapshot.Manufacturer);
                    modelUpdater.SetValue(snapshot.Model);
                    stateUpdater.SetValue((int)snapshot.Status);
                    isOnlineUpdater.SetValue(snapshot.IsOnline);
                    hasErrorUpdater.SetValue(snapshot.HasError);
                    errorMessageUpdater.SetValue(snapshot.ErrorMessage);
                    currentJobUpdater.SetValue(snapshot.CurrentJob);
                    progressUpdater.SetValue(snapshot.Progress);
                    printedItemsUpdater.SetValue(snapshot.PrintedItems);
                    targetItemsUpdater.SetValue(snapshot.TargetItems);
                    temperatureUpdater.SetValue(snapshot.Temperature);
                    paperLevelUpdater.SetValue(snapshot.PaperLevel);
                    inkLevelUpdater.SetValue(
                        System.Text.Json.JsonSerializer.Serialize(snapshot.InkLevels.ToDictionary())
                    );
                }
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
