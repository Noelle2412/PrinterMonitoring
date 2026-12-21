using Microsoft.AspNetCore.Mvc;
using PrinterMonitoring.Backend.Models;
using PrinterMonitoring.Backend.Services;

namespace PrinterMonitoring.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PrintersController : ControllerBase
{
    private readonly PrinterDataService _printerDataService;

    public PrintersController(PrinterDataService printerDataService)
    {
        _printerDataService = printerDataService;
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
}
