using FamilyRollup.Web.Services;
using FamilyRollup.Web.Services.Configuration;

namespace FamilyRollup.Web.Diagnostics;

public static class RollupValidation
{
    private const string SourceDirectory =
        "/workspaces/AnalysisStatements/Analyisis Statements";

    public static async Task RunAsync()
    {
        var aliases =
            AliasConfigurationProvider.Load(
                Path.Combine(
                    SourceDirectory,
                    "config",
                    "default_aliases.json"));

        var extractor =
            new PdfTextExtractionService();

        var parser =
            new StatementParserService(
                extractor,
                aliases);

        var statements = new List<
            FamilyRollup.Web.Models.Statements.Statement>();

        var pdfPaths = Directory
            .GetFiles(
                SourceDirectory,
                "Subsidiary Account Analysis Statement *.pdf")
            .OrderBy(
                path => path,
                StringComparer.OrdinalIgnoreCase);

        foreach (var pdfPath in pdfPaths)
        {
            var bytes =
                await File.ReadAllBytesAsync(pdfPath);

            statements.Add(
                parser.ParseStatement(
                    Path.GetFileName(pdfPath),
                    bytes));
        }

        var rollupService =
            new RollupService();

        var result =
            rollupService.AnalyzeStatements(
                statements,
                relationshipCreditRatePercent: 0.25m,
                relationshipReservePercent: 10.0m);

        var relationship =
            result.RelationshipStatement;

        Console.WriteLine();
        Console.WriteLine(
            "===== C# CORE ROLLUP VALIDATION =====");

        Console.WriteLine(
            $"Account count: {result.AccountCount}");

        Console.WriteLine(
            $"Rollup line items: {result.Rollup.Count}");

        Console.WriteLine(
            $"Grand total: {result.GrandTotal:0.00}");

        Console.WriteLine(
            $"Relationship rows: " +
            $"{relationship.AccountSummaryRows.Count}");

        Console.WriteLine(
            $"Service groups: " +
            $"{relationship.ServiceDetailGroups.Count}");

        Console.WriteLine(
            $"Service detail total: " +
            $"{relationship.ServiceDetailTotalActivityCharges:0.00}");

        Console.WriteLine(
            $"Relationship credit: " +
            $"{relationship.NetEarnings.CurrentPeriodCredit:0.00}");

        Console.WriteLine(
            $"Relationship analyzed charges: " +
            $"{relationship.NetEarnings.CurrentPeriodAnalyzedCharges:0.00}");

        Console.WriteLine(
            $"Relationship fees due: " +
            $"{relationship.NetEarnings.AnalyzedChargesDueAfterCredit:0.00}");

        Console.WriteLine(
            $"Book balance: " +
            $"{relationship.BalanceRequirements.AverageDailyBookBalance:0.00}");

        Console.WriteLine(
            $"Collected balance: " +
            $"{relationship.BalanceRequirements.AverageDailyCollectedBalance:0.00}");

        Console.WriteLine(
            $"DDA reserve: " +
            $"{relationship.BalanceRequirements.DdaBalanceReserve:0.00}");

        Console.WriteLine(
            $"Balance supporting services: " +
            $"{relationship.BalanceRequirements.BalanceToSupportServices:0.00}");

        Console.WriteLine(
            $"Service balance required: " +
            $"{relationship.BalanceRequirements.ServiceBalanceRequired:0.00}");

        Console.WriteLine(
            $"Excess/deficit balance: " +
            $"{relationship.AccountHistoryTotals.ExcessDeficitBalance:0.00}");

        Console.WriteLine();
        Console.WriteLine("===== C# ROLLUP LINE ITEMS =====");

        foreach (var item in result.Rollup)
        {
            Console.WriteLine(
                $"{item.Key}: {item.Value:0.00}");
        }

        Console.WriteLine();
        Console.WriteLine("===== C# SERVICE GROUPS =====");

        foreach (
            var group in relationship.ServiceDetailGroups)
        {
            Console.WriteLine(
                $"{group.Category}: " +
                $"{group.Subtotal:0.00}");

            foreach (var row in group.Rows)
            {
                Console.WriteLine(
                    $"  {row.LineItem} | " +
                    $"Volume={row.Volume} | " +
                    $"UnitPrice={row.UnitPrice} | " +
                    $"Charge={row.Charge:0.00}");
            }
        }
    }
}
