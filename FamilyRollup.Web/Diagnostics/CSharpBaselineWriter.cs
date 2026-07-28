using System.Text.Json;
using FamilyRollup.Web.Models.Core;
using FamilyRollup.Web.Models.Statements;
using FamilyRollup.Web.Services;
using FamilyRollup.Web.Services.Configuration;

namespace FamilyRollup.Web.Diagnostics;

public static class CSharpBaselineWriter
{
    private const string SourceDirectory =
        "/workspaces/AnalysisStatements/Analyisis Statements";

    private const string OutputPath =
        "/workspaces/AnalysisStatements/Baseline/" +
        "csharp_subsidiary_baseline.json";

    public static async Task RunAsync()
    {
        var aliasPath = Path.Combine(
            SourceDirectory,
            "config",
            "default_aliases.json");

        var aliasConfiguration =
            AliasConfigurationProvider.Load(aliasPath);

        var extractionService =
            new PdfTextExtractionService();

        var statementParser =
            new StatementParserService(
                extractionService,
                aliasConfiguration);

        var pdfPaths = Directory
            .GetFiles(
                SourceDirectory,
                "Subsidiary Account Analysis Statement *.pdf")
            .OrderBy(
                path => path,
                StringComparer.OrdinalIgnoreCase)
            .ToList();

        var snapshots =
            new List<Dictionary<string, object?>>();

        foreach (var pdfPath in pdfPaths)
        {
            var filename =
                Path.GetFileName(pdfPath);

            var pdfBytes =
                await File.ReadAllBytesAsync(pdfPath);

            var statement =
                statementParser.ParseStatement(
                    filename,
                    pdfBytes);

            snapshots.Add(
                BuildSnapshot(statement));
        }

        var outputDirectory =
            Path.GetDirectoryName(OutputPath);

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        var jsonOptions =
            new JsonSerializerOptions
            {
                WriteIndented = true
            };

        var json =
            JsonSerializer.Serialize(
                snapshots,
                jsonOptions);

        await File.WriteAllTextAsync(
            OutputPath,
            json);

        Console.WriteLine();
        Console.WriteLine(
            "===== C# BASELINE SNAPSHOT =====");

        Console.WriteLine(
            $"Statements written: {snapshots.Count}");

        Console.WriteLine(
            $"Output: {OutputPath}");
    }

    private static Dictionary<string, object?> BuildSnapshot(
        Statement statement)
    {
        return new Dictionary<string, object?>
        {
            ["filename"] =
                statement.Filename,

            ["account_id"] =
                statement.AccountId,

            ["business_name"] =
                statement.BusinessName,

            ["relationship_parent_account_id"] =
                statement.RelationshipParentAccountId,

            ["statement_type"] =
                ToStatementTypeValue(
                    statement.StatementType),

            ["period_start"] =
                statement.PeriodStart,

            ["period_end"] =
                statement.PeriodEnd,

            ["period_days"] =
                statement.PeriodDays,

            ["service_row_count"] =
                statement.ServiceRows.Count,

            ["service_rows"] =
                statement.ServiceRows
                    .Select(BuildServiceRowSnapshot)
                    .ToList(),

            ["items"] =
                statement.Items,

            ["statement_total"] =
                statement.StatementTotal,

            ["service_detail_total"] =
                statement.ServiceDetailTotal,

            ["service_detail_reconciliation_delta"] =
                statement.ServiceDetailReconciliationDelta,

            ["analyzed_charges"] =
                statement.AnalyzedCharges,

            ["earnings_credit"] =
                statement.EarningsCredit,

            ["analyzed_charges_due_after_credit"] =
                statement.AnalyzedChargesDueAfterCredit,

            ["fees_passed_to_parent"] =
                statement.FeesPassedToParent,

            ["average_daily_book_balance"] =
                statement.AverageDailyBookBalance,

            ["average_daily_collected_balance"] =
                statement.AverageDailyCollectedBalance,

            ["less_average_daily_float"] =
                statement.LessAverageDailyFloat,

            ["service_balance_required"] =
                statement.ServiceBalanceRequired,

            ["service_balance_required_source"] =
                ToServiceBalanceSourceValue(
                    statement.ServiceBalanceRequiredSource),

            ["account_history_average_ledger_balance"] =
                statement.AccountHistoryAverageLedgerBalance,

            ["account_history_balance_supporting_services"] =
                statement.AccountHistoryBalanceSupportingServices,

            ["account_history_excess_deficit_balance"] =
                statement.AccountHistoryExcessDeficitBalance
        };
    }

    private static Dictionary<string, object?> BuildServiceRowSnapshot(
        ServiceRow row)
    {
        return new Dictionary<string, object?>
        {
            ["category"] =
                row.Category,

            ["line_item"] =
                row.LineItem,

            ["source_label"] =
                row.SourceLabel,

            ["volume"] =
                row.Volume,

            ["volume_raw"] =
                row.VolumeRaw,

            ["unit_price"] =
                row.UnitPrice,

            ["unit_price_raw"] =
                row.UnitPriceRaw,

            ["has_volume"] =
                row.HasVolume,

            ["has_unit_price"] =
                row.HasUnitPrice,

            ["charge"] =
                row.Charge
        };
    }

    private static string ToStatementTypeValue(
        StatementType statementType)
    {
        return statementType switch
        {
            StatementType.Parent =>
                "parent",

            StatementType.Subsidiary =>
                "subsidiary",

            _ =>
                statementType
                    .ToString()
                    .ToLowerInvariant()
        };
    }

    private static string ToServiceBalanceSourceValue(
        ServiceBalanceSource source)
    {
        return source switch
        {
            ServiceBalanceSource.Labeled =>
                "labeled",

            ServiceBalanceSource.AccountHistory =>
                "account_history",

            ServiceBalanceSource.Missing =>
                "missing",

            _ =>
                source
                    .ToString()
                    .ToLowerInvariant()
        };
    }
}
