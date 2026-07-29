using System.Text.Json;
using FamilyRollup.Web.Models.Relationship;
using FamilyRollup.Web.Models.Statements;
using FamilyRollup.Web.Services;
using FamilyRollup.Web.Services.Configuration;

namespace FamilyRollup.Web.Diagnostics;

public static class RollupBaselineValidation
{
    private const string SourceDirectory =
        "/workspaces/AnalysisStatements/Analyisis Statements";

    private const string PythonBaselinePath =
        "/workspaces/AnalysisStatements/Baseline/" +
        "python_rollup_baseline.json";

    private const string CSharpBaselinePath =
        "/workspaces/AnalysisStatements/Baseline/" +
        "csharp_rollup_baseline.json";

    private static readonly JsonSerializerOptions JsonOptions =
        new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true
        };

    private static readonly HashSet<string> IgnoredComparisonPaths =
        new(StringComparer.Ordinal)
        {
            // Parser parity is locked independently by the subsidiary
            // snapshot comparison. Python and C# intentionally use
            // different internal model shapes for parsed accounts.
            "$.accounts",

            // These human-audit dictionaries are a remaining functional
            // implementation item and are tested separately when added.
            "$.relationship_statement.line_item_breakdowns",
            "$.relationship_statement.service_detail_tooltips",
            "$.relationship_statement.summary_tooltips",

            // MVC and PDF display metadata is outside the core financial parity contract.
            "$.relationship_statement.source_business_name",
            "$.relationship_statement.business_address",
            "$.relationship_statement.business_address_lines",
            "$.relationship_statement.contact_name",
            "$.relationship_statement.contact_phone"
        };

    public static async Task WriteAsync()
    {
        var result = await BuildAnalysisResultAsync();

        // Serialize the complete AnalysisResult so the C# snapshot
        // has the same top-level shape as the Python baseline.

        var outputDirectory =
            Path.GetDirectoryName(CSharpBaselinePath);

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        var json = JsonSerializer.Serialize(
            result,
            JsonOptions);

        await File.WriteAllTextAsync(
            CSharpBaselinePath,
            json);

        Console.WriteLine(
            "===== C# ROLLUP BASELINE =====");
        Console.WriteLine(
            $"Output: {CSharpBaselinePath}");
        Console.WriteLine(
            $"Accounts: {result.AccountCount}");
        Console.WriteLine(
            $"Rollup items: {result.Rollup.Count}");
        Console.WriteLine(
            $"Grand total: {result.GrandTotal:0.00}");
    }

    public static async Task CompareAsync()
    {
        await WriteAsync();

        if (!File.Exists(PythonBaselinePath))
        {
            throw new FileNotFoundException(
                "Python rollup baseline was not found.",
                PythonBaselinePath);
        }

        using var pythonDocument =
            JsonDocument.Parse(
                await File.ReadAllTextAsync(
                    PythonBaselinePath));

        using var csharpDocument =
            JsonDocument.Parse(
                await File.ReadAllTextAsync(
                    CSharpBaselinePath));

        var differences = new List<string>();

        CompareElements(
            pythonDocument.RootElement,
            csharpDocument.RootElement,
            "$",
            differences);

        Console.WriteLine();
        Console.WriteLine(
            "===== ROLLUP SNAPSHOT COMPARISON =====");
        Console.WriteLine(
            $"Python baseline: {PythonBaselinePath}");
        Console.WriteLine(
            $"C# baseline: {CSharpBaselinePath}");
        Console.WriteLine(
            $"Differences: {differences.Count}");

        if (differences.Count == 0)
        {
            Console.WriteLine();
            Console.WriteLine(
                "PASS: Python and C# rollup snapshots match.");
            return;
        }

        Console.WriteLine();

        foreach (var difference in differences)
        {
            Console.WriteLine(difference);
        }

        throw new InvalidOperationException(
            "Python and C# rollup snapshots do not match.");
    }

    private static async Task<AnalysisResult>
        BuildAnalysisResultAsync()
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

        var statements = new List<Statement>();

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
            var pdfBytes =
                await File.ReadAllBytesAsync(pdfPath);

            statements.Add(
                parser.ParseStatement(
                    Path.GetFileName(pdfPath),
                    pdfBytes));
        }

        var rollupService =
            new RollupService();

        return rollupService.AnalyzeStatements(
            statements,
            relationshipCreditRatePercent: 0.25m,
            relationshipReservePercent: 10.0m);
    }

    private static void CompareElements(
        JsonElement expected,
        JsonElement actual,
        string path,
        ICollection<string> differences)
    {
        if (IgnoredComparisonPaths.Contains(path))
        {
            return;
        }

        if (expected.ValueKind != actual.ValueKind)
        {
            if (AreEquivalentNumbers(expected, actual))
            {
                return;
            }

            differences.Add(
                $"{path}: JSON type differs. " +
                $"Python={expected.ValueKind}, " +
                $"C#={actual.ValueKind}");

            return;
        }

        switch (expected.ValueKind)
        {
            case JsonValueKind.Object:
                CompareObjects(
                    expected,
                    actual,
                    path,
                    differences);
                return;

            case JsonValueKind.Array:
                CompareArrays(
                    expected,
                    actual,
                    path,
                    differences);
                return;

            case JsonValueKind.Number:
                CompareNumbers(
                    expected,
                    actual,
                    path,
                    differences);
                return;

            case JsonValueKind.String:
                if (!string.Equals(
                        expected.GetString(),
                        actual.GetString(),
                        StringComparison.Ordinal))
                {
                    differences.Add(
                        $"{path}: value differs. " +
                        $"Python={expected.GetRawText()}, " +
                        $"C#={actual.GetRawText()}");
                }

                return;

            case JsonValueKind.True:
            case JsonValueKind.False:
                if (expected.GetBoolean() != actual.GetBoolean())
                {
                    differences.Add(
                        $"{path}: value differs. " +
                        $"Python={expected.GetRawText()}, " +
                        $"C#={actual.GetRawText()}");
                }

                return;

            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return;

            default:
                if (!string.Equals(
                        expected.GetRawText(),
                        actual.GetRawText(),
                        StringComparison.Ordinal))
                {
                    differences.Add(
                        $"{path}: value differs. " +
                        $"Python={expected.GetRawText()}, " +
                        $"C#={actual.GetRawText()}");
                }

                return;
        }
    }

    private static void CompareObjects(
        JsonElement expected,
        JsonElement actual,
        string path,
        ICollection<string> differences)
    {
        var expectedProperties = expected
            .EnumerateObject()
            .ToDictionary(
                property => property.Name,
                property => property.Value,
                StringComparer.Ordinal);

        var actualProperties = actual
            .EnumerateObject()
            .ToDictionary(
                property => property.Name,
                property => property.Value,
                StringComparer.Ordinal);

        foreach (var property in expectedProperties)
        {
            var propertyPath =
                $"{path}.{property.Key}";

            if (IgnoredComparisonPaths.Contains(propertyPath))
            {
                continue;
            }

            if (!actualProperties.TryGetValue(
                    property.Key,
                    out var actualValue))
            {
                differences.Add(
                    $"{propertyPath}: missing from C# snapshot.");
                continue;
            }

            CompareElements(
                property.Value,
                actualValue,
                propertyPath,
                differences);
        }

        foreach (var property in actualProperties)
        {
            var propertyPath =
                $"{path}.{property.Key}";

            if (IgnoredComparisonPaths.Contains(propertyPath))
            {
                continue;
            }

            if (expectedProperties.ContainsKey(property.Key))
            {
                continue;
            }

            differences.Add(
                $"{propertyPath}: " +
                "unexpected property in C# snapshot.");
        }
    }

    private static void CompareArrays(
        JsonElement expected,
        JsonElement actual,
        string path,
        ICollection<string> differences)
    {
        var expectedItems =
            expected.EnumerateArray().ToList();

        var actualItems =
            actual.EnumerateArray().ToList();

        if (expectedItems.Count != actualItems.Count)
        {
            differences.Add(
                $"{path}: array length differs. " +
                $"Python={expectedItems.Count}, " +
                $"C#={actualItems.Count}");
        }

        var count =
            Math.Min(
                expectedItems.Count,
                actualItems.Count);

        for (var index = 0; index < count; index++)
        {
            CompareElements(
                expectedItems[index],
                actualItems[index],
                $"{path}[{index}]",
                differences);
        }
    }

    private static void CompareNumbers(
        JsonElement expected,
        JsonElement actual,
        string path,
        ICollection<string> differences)
    {
        if (AreEquivalentNumbers(expected, actual))
        {
            return;
        }

        differences.Add(
            $"{path}: numeric value differs. " +
            $"Python={expected.GetRawText()}, " +
            $"C#={actual.GetRawText()}");
    }

    private static bool AreEquivalentNumbers(
        JsonElement expected,
        JsonElement actual)
    {
        if (expected.ValueKind != JsonValueKind.Number ||
            actual.ValueKind != JsonValueKind.Number)
        {
            return false;
        }

        if (expected.TryGetDecimal(out var expectedDecimal) &&
            actual.TryGetDecimal(out var actualDecimal))
        {
            // Python baselines use binary floating-point numbers,
            // while C# financial calculations use decimal. Treat
            // differences below half a cent as equivalent.
            return Math.Abs(
                expectedDecimal - actualDecimal) < 0.005m;
        }

        if (expected.TryGetDouble(out var expectedDouble) &&
            actual.TryGetDouble(out var actualDouble))
        {
            return expectedDouble.Equals(actualDouble);
        }

        return string.Equals(
            expected.GetRawText(),
            actual.GetRawText(),
            StringComparison.Ordinal);
    }

    private sealed class RollupBaselineSnapshot
    {
        public RelationshipStatement RelationshipStatement
        {
            get;
            init;
        } = new();

        public List<RelationshipRow> AccountSummaryRows
        {
            get;
            init;
        } = new();

        public List<ServiceDetailGroup> ServiceDetailGroups
        {
            get;
            init;
        } = new();

        public RelationshipMathChecks MathChecks
        {
            get;
            init;
        } = new();
    }
}
