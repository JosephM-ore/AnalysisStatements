using FamilyRollup.Web.Services;
using FamilyRollup.Web.Diagnostics;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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

var samplePdfPath =
    "/workspaces/AnalysisStatements/Analyisis Statements/" +
    "Subsidiary Account Analysis Statement 3678.pdf";

if (File.Exists(samplePdfPath))
{
    var pdfBytes =
        await File.ReadAllBytesAsync(samplePdfPath);

    var extractionService =
        new FamilyRollup.Web.Services
            .PdfTextExtractionService();

    var statementParser =
        new FamilyRollup.Web.Services
            .StatementParserService(
                extractionService);

    var statement =
        statementParser.ParseStatement(
            Path.GetFileName(samplePdfPath),
            pdfBytes);

    Console.WriteLine();
    Console.WriteLine(
        "===== INTEGRATED STATEMENT TEST =====");

    Console.WriteLine(
        $"Filename: {statement.Filename}");

    Console.WriteLine(
        $"Account: {statement.AccountId}");

    Console.WriteLine(
        $"Business: {statement.BusinessName}");

    Console.WriteLine(
        $"Parent Account: " +
        $"{statement.RelationshipParentAccountId}");

    Console.WriteLine(
        $"Type: {statement.StatementType}");

    Console.WriteLine(
        $"Period: {statement.PeriodStart} " +
        $"through {statement.PeriodEnd}");

    Console.WriteLine(
        $"Days: {statement.PeriodDays}");

    Console.WriteLine(
        $"Service Rows: {statement.ServiceRows.Count}");

    Console.WriteLine(
        $"Service Detail Total: " +
        $"{statement.ServiceDetailTotal:0.00}");

    Console.WriteLine(
        $"Analyzed Charges: " +
        $"{statement.AnalyzedCharges:0.00}");

    Console.WriteLine(
        $"Reconciliation Delta: " +
        $"{statement.ServiceDetailReconciliationDelta:0.00}");

    Console.WriteLine(
        $"Credit: {statement.EarningsCredit:0.00}");

    Console.WriteLine(
        $"Due After Credit: " +
        $"{statement.AnalyzedChargesDueAfterCredit:0.00}");

    Console.WriteLine(
        $"Fees Passed: " +
        $"{statement.FeesPassedToParent:0.00}");

    Console.WriteLine(
        $"Book Balance: " +
        $"{statement.AverageDailyBookBalance:0.00}");

    Console.WriteLine(
        $"Collected Balance: " +
        $"{statement.AverageDailyCollectedBalance:0.00}");

    Console.WriteLine(
        $"Service Balance Required: " +
        $"{statement.ServiceBalanceRequired:0.00}");

    Console.WriteLine(
        $"Service Balance Source: " +
        $"{statement.ServiceBalanceRequiredSource}");

    Console.WriteLine(
        $"History Excess/Deficit: " +
        $"{statement.AccountHistoryExcessDeficitBalance:0.00}");

    Console.WriteLine();
    Console.WriteLine("===== LINE ITEMS =====");

    foreach (var item in statement.Items)
    {
        Console.WriteLine(
            $"{item.Key}: {item.Value:0.00}");
    }
}
await SubsidiaryParserValidation.RunAsync();
await CSharpBaselineWriter.RunAsync();
await RollupValidation.RunAsync();
app.Run();
