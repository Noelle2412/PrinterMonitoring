using Microsoft.AspNetCore.Mvc;
using Opc.Ua;
using PrinterMonitoring.Backend.Models;
using PrinterMonitoring.Backend.Services;

namespace PrinterMonitoring.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PrintersController : ControllerBase
{
    private readonly PrinterDataService _printerDataService;
    private readonly PrinterCommandService _printerCommandService;

    public PrintersController(
        PrinterDataService printerDataService,
        PrinterCommandService printerCommandService
    )
    {
        _printerDataService = printerDataService;
        _printerCommandService = printerCommandService;
    }

    [HttpGet]
    public ActionResult<IReadOnlyDictionary<string, PrinterSnapshot>> GetAllPrinters()
    {
        return Ok(_printerDataService.GetAll());
    }

    [HttpGet("{printerId}")]
    public ActionResult<PrinterSnapshot> GetPrinter(string printerId)
    {
        if (!_printerDataService.TryGetCurrent(printerId, out var snapshot))
        {
            return NotFound($"No printer data found for '{printerId}'.");
        }

        return Ok(snapshot);
    }

    [HttpPost("{printerId}/start")]
    public Task<IActionResult> Start(string printerId, CancellationToken cancellationToken) =>
        ExecuteCommandAsync(printerId, PrinterCommand.Start, cancellationToken);

    [HttpPost("{printerId}/pause")]
    public Task<IActionResult> Pause(string printerId, CancellationToken cancellationToken) =>
        ExecuteCommandAsync(printerId, PrinterCommand.Pause, cancellationToken);

    [HttpPost("{printerId}/resume")]
    public Task<IActionResult> Resume(string printerId, CancellationToken cancellationToken) =>
        ExecuteCommandAsync(printerId, PrinterCommand.Resume, cancellationToken);

    [HttpPost("{printerId}/stop")]
    public Task<IActionResult> Stop(string printerId, CancellationToken cancellationToken) =>
        ExecuteCommandAsync(printerId, PrinterCommand.Stop, cancellationToken);

    [HttpPost("{printerId}/reset")]
    public Task<IActionResult> Reset(string printerId, CancellationToken cancellationToken) =>
        ExecuteCommandAsync(printerId, PrinterCommand.Reset, cancellationToken);

    private async Task<IActionResult> ExecuteCommandAsync(
        string printerId,
        PrinterCommand command,
        CancellationToken cancellationToken
    )
    {
        try
        {
            if (!await _printerCommandService.ExecuteAsync(printerId, command, cancellationToken))
            {
                return NotFound($"No active OPC UA session found for printer '{printerId}'.");
            }

            return NoContent();
        }
        catch (ServiceResultException ex) when (ex.StatusCode == Opc.Ua.StatusCodes.BadInvalidState)
        {
            return Conflict(ex.Message);
        }
    }
}
