using FamilyRollup.Web.Models.Statements;
using FamilyRollup.Web.Services;
using FamilyRollup.Web.Services.Configuration;

namespace FamilyRollup.Web.Diagnostics;

public static class CsvBaselineValidation
{
    private const string SourceDirectory =
        "/workspaces/AnalysisStatements/Analyisis Statements";

    private const string OutputPath =
        "/workspaces/AnalysisStatements/Baseline/" +
        "csharp_rollup.csv";

    public static async Task WriteAsync()
    {
        var aliasPath = Path.Combine(
            SourceDirectory,
            "config",
            "default_aliases.json");

        var aliases =
            AliasConfigurationProvider.Load(aliasPath);

        var extractionService =
            new PdfTextExtractionService();

        var parser =
            new StatementParserService(
                extractionService,
                aliases);

        var statements =
            new List<Statement>();

        var pdfPaths = Directory
            .GetFiles(
                SourceDirectory,
                "Subsidiary Account Analysis Statement *.pdf")
            .OrderBy(
                path => path,
                StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (pdfPaths.Count == 0)
        {
            throw new InvalidOperationException(
                "No subsidiary sample PDFs were found in " +
                SourceDirectory);
        }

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

        var csvExportService =
            new CsvExportService();

        var csv =
            csvExportService.Export(result);

        var outputDirectory =
            Path.GetDirectoryName(OutputPath);

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        await File.WriteAllTextAsync(
            OutputPath,
            csv);

        Console.WriteLine(
            "===== C# CSV BASELINE =====");

        Console.WriteLine(
            $"Output: {OutputPath}");

        Console.WriteLine(
            $"Accounts: {result.AccountCount}");

        Console.WriteLine(
            $"Rollup items: {result.Rollup.Count}");

        Console.WriteLine(
            $"Grand total: {result.GrandTotal:0.00}");
    }
}
