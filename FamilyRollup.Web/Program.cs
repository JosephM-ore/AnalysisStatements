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
}

app.Run();
