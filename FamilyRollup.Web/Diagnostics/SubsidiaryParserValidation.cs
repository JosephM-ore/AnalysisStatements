using FamilyRollup.Web.Models.Statements;
using FamilyRollup.Web.Services;
using FamilyRollup.Web.Services.Configuration;
namespace FamilyRollup.Web.Diagnostics;

public static class SubsidiaryParserValidation
{
    public static async Task RunAsync()
    {
        const string sampleDirectory =
            "/workspaces/AnalysisStatements/Analyisis Statements";

        var subsidiaryFiles = Directory
            .GetFiles(
                sampleDirectory,
                "Subsidiary Account Analysis Statement *.pdf")
            .OrderBy(
                path => path,
                StringComparer.OrdinalIgnoreCase)
            .ToList();

        var extractionService =
            new PdfTextExtractionService();

        
        var aliasPath =
            Path.Combine(
                sampleDirectory,
                "config",
                "default_aliases.json");

        var aliasConfiguration =
            AliasConfigurationProvider.Load(aliasPath);

        var statementParser =
            new StatementParserService(
                extractionService,
                aliasConfiguration);
                
        var parsedStatements =
            new List<Statement>();

        var parserFailures =
            new List<(string Filename, string Error)>();

        Console.WriteLine();
        Console.WriteLine(
            "===== ALL SUBSIDIARY STATEMENT VALIDATION =====");

        Console.WriteLine(
            $"Files discovered: {subsidiaryFiles.Count}");

        Console.WriteLine();

        Console.WriteLine(
            "File | Account | Period | Rows | Detail | Charges | " +
            "Delta | Credit | Passed | Book | Collected | " +
            "Required | Source");

        Console.WriteLine(new string('-', 190));

        foreach (var filePath in subsidiaryFiles)
        {
            var filename =
                Path.GetFileName(filePath);

            try
            {
                var pdfBytes =
                    await File.ReadAllBytesAsync(filePath);

                var statement =
                    statementParser.ParseStatement(
                        filename,
                        pdfBytes);

                parsedStatements.Add(statement);

                var period =
                    $"{statement.PeriodStart ?? "NULL"}-" +
                    $"{statement.PeriodEnd ?? "NULL"}";

                var feesPassed =
                    statement.FeesPassedToParent?.ToString("0.00")
                    ?? "NULL";

                var bookBalance =
                    statement.AverageDailyBookBalance?.ToString("0.00")
                    ?? "NULL";

                var collectedBalance =
                    statement.AverageDailyCollectedBalance?.ToString("0.00")
                    ?? "NULL";

                var serviceRequired =
                    statement.ServiceBalanceRequired?.ToString("0.00")
                    ?? "NULL";

                Console.WriteLine(
                    $"{filename} | " +
                    $"{statement.AccountId} | " +
                    $"{period} | " +
                    $"{statement.ServiceRows.Count} | " +
                    $"{statement.ServiceDetailTotal:0.00} | " +
                    $"{statement.AnalyzedCharges:0.00} | " +
                    $"{statement.ServiceDetailReconciliationDelta:0.00} | " +
                    $"{statement.EarningsCredit:0.00} | " +
                    $"{feesPassed} | " +
                    $"{bookBalance} | " +
                    $"{collectedBalance} | " +
                    $"{serviceRequired} | " +
                    $"{statement.ServiceBalanceRequiredSource}");
            }
            catch (Exception exception)
            {
                parserFailures.Add(
                    (
                        filename,
                        exception.Message
                    ));

                Console.WriteLine(
                    $"{filename} | ERROR | {exception.Message}");
            }
        }

        PrintSummary(
            subsidiaryFiles.Count,
            parsedStatements,
            parserFailures);

        PrintDataQualityChecks(
            parsedStatements);

        PrintParserFailures(
            parserFailures);

        PrintLineItems(
            parsedStatements);
    }

    private static void PrintSummary(
        int discoveredFileCount,
        IReadOnlyCollection<Statement> parsedStatements,
        IReadOnlyCollection<(string Filename, string Error)> parserFailures)
    {
        Console.WriteLine();
        Console.WriteLine("===== VALIDATION SUMMARY =====");

        Console.WriteLine(
            $"Files discovered: {discoveredFileCount}");

        Console.WriteLine(
            $"Statements parsed: {parsedStatements.Count}");

        Console.WriteLine(
            $"Parser failures: {parserFailures.Count}");

        Console.WriteLine(
            $"Total service rows: " +
            $"{parsedStatements.Sum(statement => statement.ServiceRows.Count)}");

        Console.WriteLine(
            $"Total service detail: " +
            $"{parsedStatements.Sum(statement => statement.ServiceDetailTotal):0.00}");

        Console.WriteLine(
            $"Total analyzed charges: " +
            $"{parsedStatements.Sum(statement => statement.AnalyzedCharges):0.00}");

        Console.WriteLine(
            $"Total reconciliation delta: " +
            $"{parsedStatements.Sum(statement => statement.ServiceDetailReconciliationDelta):0.00}");

        Console.WriteLine(
            $"Total credits: " +
            $"{parsedStatements.Sum(statement => statement.EarningsCredit):0.00}");

        Console.WriteLine(
            $"Total fees passed: " +
            $"{parsedStatements.Sum(statement => statement.FeesPassedToParent ?? 0m):0.00}");

        Console.WriteLine(
            $"Total book balance: " +
            $"{parsedStatements.Sum(statement => statement.AverageDailyBookBalance ?? 0m):0.00}");

        Console.WriteLine(
            $"Total collected balance: " +
            $"{parsedStatements.Sum(statement => statement.AverageDailyCollectedBalance ?? 0m):0.00}");

        Console.WriteLine(
            $"Total service balance required: " +
            $"{parsedStatements.Sum(statement => statement.ServiceBalanceRequired ?? 0m):0.00}");
    }

    private static void PrintDataQualityChecks(
        IReadOnlyCollection<Statement> parsedStatements)
    {
        var missingAccountIds = parsedStatements
            .Where(statement =>
                string.IsNullOrWhiteSpace(statement.AccountId))
            .Select(statement => statement.Filename)
            .ToList();

        var missingPeriods = parsedStatements
            .Where(statement =>
                string.IsNullOrWhiteSpace(statement.PeriodStart) ||
                string.IsNullOrWhiteSpace(statement.PeriodEnd))
            .Select(statement => statement.Filename)
            .ToList();

        var missingBookBalances = parsedStatements
            .Where(statement =>
                statement.AverageDailyBookBalance is null)
            .Select(statement => statement.Filename)
            .ToList();

        var missingCollectedBalances = parsedStatements
            .Where(statement =>
                statement.AverageDailyCollectedBalance is null)
            .Select(statement => statement.Filename)
            .ToList();

        var missingServiceBalances = parsedStatements
            .Where(statement =>
                statement.ServiceBalanceRequired is null)
            .Select(statement => statement.Filename)
            .ToList();

        var reconciliationAdjustments = parsedStatements
            .Where(statement =>
                Math.Abs(
                    statement.ServiceDetailReconciliationDelta) >= 0.01m)
            .ToList();

        Console.WriteLine();
        Console.WriteLine("===== DATA QUALITY CHECKS =====");

        Console.WriteLine(
            $"Missing account IDs: {missingAccountIds.Count}");

        Console.WriteLine(
            $"Missing periods: {missingPeriods.Count}");

        Console.WriteLine(
            $"Missing book balances: {missingBookBalances.Count}");

        Console.WriteLine(
            $"Missing collected balances: {missingCollectedBalances.Count}");

        Console.WriteLine(
            $"Missing service balances: {missingServiceBalances.Count}");

        Console.WriteLine(
            $"Reconciliation adjustments: " +
            $"{reconciliationAdjustments.Count}");

        PrintMissingFiles(
            "Missing account IDs",
            missingAccountIds);

        PrintMissingFiles(
            "Missing periods",
            missingPeriods);

        PrintMissingFiles(
            "Missing book balances",
            missingBookBalances);

        PrintMissingFiles(
            "Missing collected balances",
            missingCollectedBalances);

        PrintMissingFiles(
            "Missing service balances",
            missingServiceBalances);

        if (reconciliationAdjustments.Count == 0)
        {
            return;
        }

        Console.WriteLine();
        Console.WriteLine(
            "===== RECONCILIATION ADJUSTMENTS =====");

        foreach (var statement in reconciliationAdjustments)
        {
            Console.WriteLine(
                $"{statement.Filename} | " +
                $"Delta={statement.ServiceDetailReconciliationDelta:0.00} | " +
                $"Final Detail={statement.ServiceDetailTotal:0.00} | " +
                $"Charges={statement.AnalyzedCharges:0.00}");
        }
    }

    private static void PrintMissingFiles(
        string label,
        IReadOnlyCollection<string> filenames)
    {
        if (filenames.Count == 0)
        {
            return;
        }

        Console.WriteLine(
            $"{label}: {string.Join(", ", filenames)}");
    }

    private static void PrintParserFailures(
        IReadOnlyCollection<(string Filename, string Error)> parserFailures)
    {
        if (parserFailures.Count == 0)
        {
            return;
        }

        Console.WriteLine();
        Console.WriteLine("===== PARSER FAILURES =====");

        foreach (var failure in parserFailures)
        {
            Console.WriteLine(
                $"{failure.Filename}: {failure.Error}");
        }
    }

    private static void PrintLineItems(
        IEnumerable<Statement> parsedStatements)
    {
        Console.WriteLine();
        Console.WriteLine("===== PER-ACCOUNT LINE ITEMS =====");

        foreach (var statement in parsedStatements)
        {
            Console.WriteLine();
            Console.WriteLine(
                $"{statement.AccountId} - {statement.Filename}");

            foreach (var item in statement.Items)
            {
                Console.WriteLine(
                    $"  {item.Key}: {item.Value:0.00}");
            }
        }
    }
}
