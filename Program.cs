using System.Runtime.Versioning;
using PrintSample.Services;

// Printing uses System.Drawing.Printing, which is available on Windows only.
[assembly: SupportedOSPlatform("windows")]

var builder = WebApplication.CreateBuilder(args);

// Syncfusion license: set "Syncfusion:LicenseKey" in appsettings.json (without it, output has a trial watermark).
var licenseKey = builder.Configuration["Syncfusion:LicenseKey"];
if (!string.IsNullOrWhiteSpace(licenseKey))
    Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(licenseKey);

builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<PdfPrintService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
