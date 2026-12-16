# Print Sample (ASP.NET Core · .NET 10 · Syncfusion)

Prints a PDF or Word document with the **printer, paper size, orientation, margins, scaling, copies and duplex
chosen on the page**, instead of the printer's defaults.

## How it works

1. **Upload** a PDF (`.pdf`) or Word document (`.docx`, `.doc`). If no file is chosen, the sample's default PDF
   (`Data/default.pdf`, 8 pages) is printed.
2. **Convert**: Word files are converted to PDF with Syncfusion DocIO (`DocIORenderer.ConvertToPDF`). PDF files are used as they are.
3. **Render**: each PDF page is rendered to an image with Syncfusion `PdfToImageConverter` (300 DPI).
4. **Print**: the images are printed with `System.Drawing.Printing.PrintDocument`. The chosen settings are applied
   to the print job:

| Setting | PrintDocument API |
|---------|-------------------|
| Printer | `PrinterSettings.PrinterName` |
| Paper size | `DefaultPageSettings.PaperSize` (one of the printer's `PrinterSettings.PaperSizes`) |
| Orientation | `DefaultPageSettings.Landscape` |
| Margins | `DefaultPageSettings.Margins` (hundredths of an inch); each page is drawn inside `MarginBounds` |
| Scaling | Fit within margins, or actual size (clipped at the margins) |
| Copies | `PrinterSettings.Copies` |
| Duplex | `PrinterSettings.Duplex` (only if `CanDuplex`) |

All the printing code is in `Services/PdfPrintService.cs`.

## Run

Requirements: Windows and the .NET 10 SDK.

```powershell
cd PrintSample
dotnet run --launch-profile http
```

Open http://localhost:5080. The printer list shows the printers installed on the machine running the app.

To test without paper, choose **Microsoft Print to PDF**: the sample writes the printed result to
`App_Data/print-output` instead of asking for a file name, and a **Download the printed PDF** link appears under
the Print button, so you can check the page size and margins.

## Syncfusion license

Put your key in `appsettings.json` → `Syncfusion:LicenseKey`. Without it, the output has a trial watermark.

- Don't have a license? Start a [30-day free trial](https://www.syncfusion.com/downloads), or check whether you
  qualify for the [free Community License](https://www.syncfusion.com/products/communitylicense).
- [How to generate a license key](https://help.syncfusion.com/common/essential-studio/licensing/how-to-generate)
- [How to register the license key in an application](https://help.syncfusion.com/common/essential-studio/licensing/how-to-register-in-an-application)

## Documentation

Word to PDF conversion:
- [Convert Word to PDF in ASP.NET Core](https://help.syncfusion.com/document-processing/word/conversions/word-to-pdf/net/convert-word-document-to-pdf-in-asp-net-core)
- [NuGet packages required for Word to PDF](https://help.syncfusion.com/document-processing/word/conversions/word-to-pdf/net/nuget-packages-required-word-to-pdf)

PDF to image conversion:
- [Convert PDF to image in ASP.NET Core](https://help.syncfusion.com/document-processing/pdf/conversions/pdf-to-image/net/convert-pdf-file-to-image-in-asp-net-core)
- [NuGet packages required for PDF to image](https://help.syncfusion.com/document-processing/pdf/conversions/pdf-to-image/net/nuget-packages-required)
- [PdfToImageConverter API reference](https://help.syncfusion.com/cr/document-processing/Syncfusion.PdfToImageConverter.PdfToImageConverter.html)

Products:
- [Syncfusion .NET PDF Library](https://www.syncfusion.com/document-sdk/net-pdf-library)
- [Syncfusion .NET Word Library](https://www.syncfusion.com/document-sdk/net-word-library)

## Notes

- **Windows only.** `System.Drawing.Printing` works only on Windows. The printers are the ones installed for the
  account the app runs under (for IIS, the application pool identity).
- Microsoft notes that `System.Drawing.Printing` is not supported inside ASP.NET or Windows services. It works for
  this sample; for production, consider running the printing part in a desktop or background worker process.
- Margins smaller than the printer's unprintable area are rejected with a message.
- Server-side printing: the document prints on a printer connected to the server, not on the user's own computer.
