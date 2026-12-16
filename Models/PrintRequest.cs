namespace PrintSample.Models;

/// <summary>The print settings chosen on the page. These override the printer's defaults.</summary>
public class PrintRequest
{
    public IFormFile? File { get; set; }

    public string PrinterName { get; set; } = "";

    /// <summary>A paper name reported by the printer driver, e.g. "A4" or "Letter".</summary>
    public string PaperSize { get; set; } = "";

    public bool Landscape { get; set; }

    // Margins in millimetres.
    public double MarginLeft { get; set; } = 20;
    public double MarginTop { get; set; } = 20;
    public double MarginRight { get; set; } = 20;
    public double MarginBottom { get; set; } = 20;

    /// <summary>true = scale each page to fit inside the margins; false = print at actual size.</summary>
    public bool FitToPage { get; set; } = true;

    public short Copies { get; set; } = 1;

    /// <summary>Simplex, Vertical (two-sided, long edge) or Horizontal (two-sided, short edge).</summary>
    public string Duplex { get; set; } = "Simplex";
}
