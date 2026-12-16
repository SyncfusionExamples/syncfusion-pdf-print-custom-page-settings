using System.Diagnostics;
using System.Drawing.Printing;
using Microsoft.AspNetCore.Mvc;
using PrintSample.Models;
using PrintSample.Services;

namespace PrintSample.Controllers;

public class HomeController(PdfPrintService printService, ILogger<HomeController> logger) : Controller
{
    public IActionResult Index()
    {
        ViewBag.Printers = PrinterSettings.InstalledPrinters.Cast<string>().ToList();
        ViewBag.DefaultPrinter = new PrinterSettings().PrinterName;
        return View();
    }

    /// <summary>Paper sizes and duplex support of the selected printer.</summary>
    [HttpGet]
    public IActionResult PrinterInfo(string name)
    {
        var settings = new PrinterSettings { PrinterName = name };
        if (!settings.IsValid) return NotFound();
        return Json(new
        {
            paperSizes = settings.PaperSizes.Cast<PaperSize>().Select(p => p.PaperName).Distinct(),
            defaultPaper = settings.DefaultPageSettings.PaperSize.PaperName,
            canDuplex = settings.CanDuplex
        });
    }

    [HttpPost]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public IActionResult Print(PrintRequest request)
    {
        try
        {
            var (message, fileName) = printService.Print(request);
            string? downloadUrl = fileName == null ? null : Url.Action(nameof(Download), new { fileName });
            return Json(new { success = true, message, downloadUrl, fileName });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Printing failed");
            return Json(new { success = false, message = ex.Message });
        }
    }

    /// <summary>Downloads a PDF saved by "Microsoft Print to PDF".</summary>
    [HttpGet]
    public IActionResult Download(string fileName)
    {
        // Only a plain file name inside the output folder is allowed (no paths).
        string safeName = Path.GetFileName(fileName ?? "");
        string path = Path.Combine(printService.OutputFolder, safeName);
        if (safeName.Length == 0 || safeName != fileName || !System.IO.File.Exists(path))
            return NotFound();

        return PhysicalFile(path, "application/pdf", safeName);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
