using Opc.Ua;
using Opc.Ua.Client;
using PrinterMonitoring.Backend.Configuration;
using PrinterMonitoring.Backend.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton<PrinterDataService>();
builder.Services.AddOpenApi();
builder
    .Services.AddOpcUa()
    .AddClient(options =>
    {
        options.ApplicationName = "PrinterMonitoring.Backend";
        options.ApplicationUri = "urn:localhost:PrinterMonitoring.Backend";
        options.ProductUri = "urn:example.com:PrinterMonitoring.Backend";
        options.PkiRoot = Path.Combine(builder.Environment.ContentRootPath, "pki");
    })
    .AddDiscoveryAndConnect(options =>
    {
        options.DiscoveryUrl = "opc.tcp://localhost:4840/PrinterSimulator";
        // This must match the security mode offered by your simulator.
        options.SecurityMode = MessageSecurityMode.SignAndEncrypt;
        options.SecurityPolicyUri = SecurityPolicies.Basic256Sha256;
    });
builder.Services.AddSingleton<PrinterConnectionManager>();

builder.Services.AddHostedService(provider =>
    provider.GetRequiredService<PrinterConnectionManager>()
);
builder.Services.Configure<PrinterConnectionOptions>(
    builder.Configuration.GetSection("PrinterConnections")
);
builder.Services.AddSingleton<PrinterNodeDiscovery>();
builder.Services.AddSingleton<PrinterCommandService>();
builder.Services.AddHostedService<PrinterMonitoringWorker>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
