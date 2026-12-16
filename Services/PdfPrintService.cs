using System.Drawing;
using System.Drawing.Printing;
using PrintSample.Models;
using Syncfusion.DocIO;
using Syncfusion.DocIO.DLS;
using Syncfusion.DocIORenderer;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Parsing;
using Syncfusion.PdfToImageConverter;

namespace PrintSample.Services;

/// <summary>
/// 1. Word → PDF (Syncfusion DocIO), PDF used as is.
/// 2. Each PDF page is rendered to an image (Syncfusion PdfToImageConverter).
/// 3. The images are printed with System.Drawing.Printing.PrintDocument, using the paper size, orientation,
///    margins, copies and duplex chosen by the user instead of the printer's defaults.
/// </summary>
public class PdfPrintService(IWebHostEnvironment env)
{
    private const int RenderDpi = 300;

    /// <summary>Where "Microsoft Print to PDF" output is saved (and downloaded from).</summary>
    public string OutputFolder => Path.Combine(env.ContentRootPath, "App_Data", "print-output");

    /// <summary>Printed when no file is uploaded.</summary>
    public string DefaultPdfPath => Path.Combine(env.ContentRootPath, "Data", "default.pdf");

    /// <summary>Prints the document. FileName is set when the output was saved to a PDF file.</summary>
    public (string Message, string? FileName) Print(PrintRequest request)
    {
        // No upload: print the sample's default PDF.
        if (request.File == null || request.File.Length == 0)
        {
            using var defaultPdf = new MemoryStream(File.ReadAllBytes(DefaultPdfPath));
            return PrintPdf(defaultPdf, request, "default");
        }

        using MemoryStream pdf = ToPdf(request.File);
        string jobName = string.Concat(Path.GetFileNameWithoutExtension(request.File.FileName)
            .Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        return PrintPdf(pdf, request, jobName);
    }

    /// <summary>Step 1: Word documents are converted to PDF; PDF files are used as they are.</summary>
    private static MemoryStream ToPdf(IFormFile file)
    {
        var input = new MemoryStream();
        file.CopyTo(input);
        input.Position = 0;

        string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext == ".pdf") return input;
        if (ext is not (".docx" or ".doc"))
            throw new InvalidOperationException("Only PDF (.pdf) and Word (.docx, .doc) files are supported.");

        using (input)
        using (var word = new WordDocument(input, FormatType.Automatic))
        using (var renderer = new DocIORenderer())
        using (PdfDocument converted = renderer.ConvertToPDF(word))
        {
            var output = new MemoryStream();
            converted.Save(output);
            output.Position = 0;
            return output;
        }
    }

    /// <summary>Steps 2 and 3: render each page and print it with the requested settings.</summary>
    private (string Message, string? FileName) PrintPdf(MemoryStream pdf, PrintRequest s, string jobName)
    {
        // Page sizes (in points) are needed to render each page at the print resolution.
        var pageSizes = new List<SizeF>();
        using (var loaded = new PdfLoadedDocument(new MemoryStream(pdf.ToArray())))
        {
            foreach (PdfLoadedPage page in loaded.Pages)
            {
                bool rotated = page.Rotation is PdfPageRotateAngle.RotateAngle90 or PdfPageRotateAngle.RotateAngle270;
                pageSizes.Add(rotated ? new SizeF(page.Size.Height, page.Size.Width) : new SizeF(page.Size.Width, page.Size.Height));
            }
        }

        using var converter = new PdfToImageConverter();
        pdf.Position = 0;
        converter.Load(pdf);

        using var document = new PrintDocument { DocumentName = jobName };

        // --- Printer -------------------------------------------------------------------------
        document.PrinterSettings.PrinterName = s.PrinterName;
        if (!document.PrinterSettings.IsValid)
            throw new InvalidOperationException($"Printer '{s.PrinterName}' was not found.");

        // --- Paper size: must be one the printer driver supports ---------------------------
        PaperSize paper = document.PrinterSettings.PaperSizes.Cast<PaperSize>()
            .FirstOrDefault(p => p.PaperName == s.PaperSize)
            ?? throw new InvalidOperationException($"Paper size '{s.PaperSize}' is not supported by this printer.");
        document.DefaultPageSettings.PaperSize = paper;

        // --- Orientation ---------------------------------------------------------------------
        document.DefaultPageSettings.Landscape = s.Landscape;

        // --- Margins (PrintDocument uses hundredths of an inch) ------------------------------
        document.DefaultPageSettings.Margins = new System.Drawing.Printing.Margins(
            MmToHundredthInch(s.MarginLeft), MmToHundredthInch(s.MarginRight),
            MmToHundredthInch(s.MarginTop), MmToHundredthInch(s.MarginBottom));
        document.OriginAtMargins = false;

        // The printer can't print inside its unprintable (hardware) area.
        float hardX = document.DefaultPageSettings.HardMarginX, hardY = document.DefaultPageSettings.HardMarginY;
        if (Math.Min(s.MarginLeft, s.MarginRight) < hardX * 0.254 || Math.Min(s.MarginTop, s.MarginBottom) < hardY * 0.254)
            throw new InvalidOperationException(
                $"Margins must be at least {hardX * 0.254:0.#} mm (left/right) and {hardY * 0.254:0.#} mm (top/bottom) for this printer.");

        // --- Copies and duplex ---------------------------------------------------------------
        document.PrinterSettings.Copies = Math.Max((short)1, s.Copies);
        document.PrinterSettings.Collate = true;
        if (Enum.TryParse(s.Duplex, out Duplex duplex) && duplex != Duplex.Default)
        {
            if (duplex != Duplex.Simplex && !document.PrinterSettings.CanDuplex)
                throw new InvalidOperationException("This printer cannot print two-sided.");
            document.PrinterSettings.Duplex = duplex;
        }

        // "Microsoft Print to PDF" would ask for a file name; write to App_Data/print-output instead (handy for testing).
        string? outputFile = null;
        if (s.PrinterName == "Microsoft Print to PDF")
        {
            Directory.CreateDirectory(OutputFolder);
            outputFile = Path.Combine(OutputFolder, $"{jobName}-{DateTime.Now:yyyyMMdd-HHmmss}.pdf");
            document.PrinterSettings.PrintToFile = true;
            document.PrinterSettings.PrintFileName = outputFile;
        }

        // Print silently, without a progress dialog.
        document.PrintController = new StandardPrintController();

        int pageIndex = 0;
        document.PrintPage += (_, e) =>
        {
            SizeF pagePt = pageSizes[pageIndex];

            // Render the page at RenderDpi, keeping its aspect ratio.
            var pixels = new Syncfusion.Drawing.SizeF(pagePt.Width / 72f * RenderDpi, pagePt.Height / 72f * RenderDpi);
            using Stream png = converter.Convert(pageIndex, pixels, true, false, false);
            using var image = Image.FromStream(png);

            // Graphics units are hundredths of an inch; the origin is the corner of the printable area,
            // so shift by the hardware margins to place the page relative to the physical sheet.
            RectangleF area = e.MarginBounds;
            area.Offset(-e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY);

            // Page size in hundredths of an inch.
            float w = pagePt.Width / 72f * 100f, h = pagePt.Height / 72f * 100f;
            float scale = s.FitToPage ? Math.Min(area.Width / w, area.Height / h) : 1f;
            w *= scale; h *= scale;

            var target = new RectangleF(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);
            e.Graphics!.SetClip(area);                  // nothing prints outside the margins
            e.Graphics.DrawImage(image, target);

            pageIndex++;
            e.HasMorePages = pageIndex < pageSizes.Count;
        };

        document.Print();

        return outputFile == null
            ? ($"Sent {pageSizes.Count} page(s) to {s.PrinterName}: {paper.PaperName}, {(s.Landscape ? "landscape" : "portrait")}, " +
               $"margins {s.MarginTop}/{s.MarginRight}/{s.MarginBottom}/{s.MarginLeft} mm, {document.PrinterSettings.Copies} copy(ies).", null)
            : ($"Printed {pageSizes.Count} page(s) to {outputFile}", Path.GetFileName(outputFile));
    }

    private static int MmToHundredthInch(double mm) => (int)Math.Round(mm / 25.4 * 100);
}
