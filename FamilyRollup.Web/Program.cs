using FamilyRollup.Web.Services;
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

var pdfPath =
    "/workspaces/AnalysisStatements/Analyisis Statements/Subsidiary Account Analysis Statement 3678.pdf";

if (File.Exists(pdfPath))
{
    var bytes = await File.ReadAllBytesAsync(pdfPath);

    var extractor = new PdfTextExtractionService();

    var text = extractor.ExtractText(bytes);



    Console.WriteLine("===== PDF EXTRACTION TEST =====");
    var metadata =
    FamilyRollup.Web.Services.Parsers
        .StatementMetadataParser.Parse(
            text,
            Path.GetFileName(pdfPath));

    Console.WriteLine();
    Console.WriteLine("===== METADATA TEST =====");
    Console.WriteLine($"AccountId: {metadata.AccountId}");
    Console.WriteLine($"BusinessName: {metadata.BusinessName}");
    Console.WriteLine($"PeriodStart: {metadata.PeriodStart}");
    Console.WriteLine($"PeriodEnd: {metadata.PeriodEnd}");
    Console.WriteLine($"PeriodDays: {metadata.PeriodDays}");
    var metrics =
    FamilyRollup.Web.Services.Parsers
        .StatementMetricsParser.Parse(text);

    Console.WriteLine();
    Console.WriteLine("===== METRICS TEST =====");

    Console.WriteLine(
        $"Credit: {metrics.CurrentPeriodCredit}");

    Console.WriteLine(
        $"Analyzed Charges: {metrics.CurrentPeriodAnalyzedCharges}");

    Console.WriteLine(
        $"Fees Passed To Parent: {metrics.FeesPassedToParent}");

    Console.WriteLine(
        $"Average Book Balance: {metrics.AverageDailyBookBalance}");

    Console.WriteLine(
        $"Average Collected Balance: {metrics.AverageDailyCollectedBalance}");

    Console.WriteLine(
        $"Balance To Support Services: {metrics.BalanceToSupportServices}");
    var netEarningsSection =
    FamilyRollup.Web.Services.Parsers.SectionLocator
        .ExtractSection(
            text,
            "NET EARNINGS",
            "BALANCE REQUIREMENTS");

    Console.WriteLine();
    Console.WriteLine("===== NET EARNINGS SECTION =====");
    Console.WriteLine(netEarningsSection);

    var balanceRequirementsSection =
    FamilyRollup.Web.Services.Parsers.SectionLocator
        .ExtractSection(
            text,
            "BALANCE REQUIREMENTS",
            "Account History");

    Console.WriteLine();
    Console.WriteLine("===== BALANCE REQUIREMENTS SECTION =====");
    Console.WriteLine(balanceRequirementsSection);

    var balanceRequirements =
    FamilyRollup.Web.Services.Parsers
        .BalanceRequirementsParser.Parse(
            balanceRequirementsSection ?? "");

    Console.WriteLine();
    Console.WriteLine("===== BALANCE REQUIREMENTS MODEL =====");

    Console.WriteLine(
        $"Book Balance: {balanceRequirements.AverageDailyBookBalance}");

    Console.WriteLine(
        $"Float: {balanceRequirements.LessAverageDailyFloat}");

    Console.WriteLine(
        $"Collected: {balanceRequirements.AverageDailyCollectedBalance}");

    Console.WriteLine(
        $"Reserve: {balanceRequirements.DdaBalanceReserve}");

    Console.WriteLine(
        $"Support Services: {balanceRequirements.BalanceToSupportServices}");

    var accountHistorySection =
    FamilyRollup.Web.Services.Parsers.SectionLocator
        .ExtractSection(
            text,
            "Account History",
            "SERVICE SUMMARY");

    Console.WriteLine();
    Console.WriteLine("===== ACCOUNT HISTORY SECTION =====");
    Console.WriteLine(accountHistorySection);

    var history =
    FamilyRollup.Web.Services.Parsers
        .AccountHistoryParser.Parse(
            accountHistorySection ?? "");

    Console.WriteLine();
    Console.WriteLine("===== ACCOUNT HISTORY MODEL =====");

    Console.WriteLine(
        $"Ledger: {history.AverageLedgerBalance}");

    Console.WriteLine(
        $"Supporting Services: {history.BalanceSupportingServices}");

    Console.WriteLine(
        $"Service Required: {history.ServiceBalanceRequired}");

    Console.WriteLine(
        $"Excess Deficit: {history.ExcessDeficitBalance}");

    var records =
    FamilyRollup.Web.Services.Parsers
        .LineRecordBuilder.Build(text);

    Console.WriteLine();
    Console.WriteLine("===== FIRST 40 RECORDS =====");

    foreach (var record in records.Take(40))
    {
        Console.WriteLine(record.Clean);
    }
    var serviceChargeSection =
    FamilyRollup.Web.Services.Parsers.SectionLocator
        .ExtractSection(
            text,
            "SERVICE CHARGE DETAIL",
            "NET EARNINGS");

    Console.WriteLine();
    Console.WriteLine("===== SERVICE CHARGE SECTION =====");
    Console.WriteLine(serviceChargeSection);

    var serviceRows =
        FamilyRollup.Web.Services.Parsers.ServiceChargeParser
            .Parse(serviceChargeSection ?? "");

    Console.WriteLine();
    Console.WriteLine("===== SERVICE CHARGE ROWS =====");

    foreach (var row in serviceRows)
    {
        Console.WriteLine(
            $"{row.Category} | " +
            $"{row.LineItem} | " +
            $"Volume={row.Volume} | " +
            $"UnitPrice={row.UnitPrice} | " +
            $"Charge={row.Charge:0.00}");
    }

    var serviceDetailTotal =
        serviceRows.Sum(row => row.Charge);

    var analyzedCharges =
        metrics.CurrentPeriodAnalyzedCharges ?? 0m;

    var reconciliationDifference =
        analyzedCharges - serviceDetailTotal;

    Console.WriteLine();
    Console.WriteLine(
        $"Service Detail Total: {serviceDetailTotal:0.00}");

    Console.WriteLine(
        $"Analyzed Charges: {analyzedCharges:0.00}");

    Console.WriteLine(
        $"Reconciliation Difference: {reconciliationDifference:0.00}");
}

app.Run();
