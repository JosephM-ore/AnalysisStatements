using FamilyRollup.Web.Diagnostics;
using FamilyRollup.Web.Interfaces;
using FamilyRollup.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddSingleton<
    IPdfTextExtractionService,
    PdfTextExtractionService>();

builder.Services.AddSingleton<
    IRollupService,
    RollupService>();

builder.Services.AddSingleton<
    ICsvExportService,
    CsvExportService>();

var app = builder.Build();

if (args.Contains(
        "--write-rollup-baseline",
        StringComparer.OrdinalIgnoreCase))
{
    await RollupBaselineValidation.WriteAsync();
    return;
}

if (args.Contains(
        "--compare-rollup-baseline",
        StringComparer.OrdinalIgnoreCase))
{
    await RollupBaselineValidation.CompareAsync();
    return;
}

if (args.Contains(
        "--write-csv-baseline",
        StringComparer.OrdinalIgnoreCase))
{
    await CsvBaselineValidation.WriteAsync();
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
