using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using FamilyRollup.Web.Interfaces;
using FamilyRollup.Web.Models;
using FamilyRollup.Web.Models.Core;
using FamilyRollup.Web.Models.Relationship;
using FamilyRollup.Web.Models.Statements;
using FamilyRollup.Web.Services.Configuration;

namespace FamilyRollup.Web.Services;

public sealed class AnalysisWorkflowService :
    IAnalysisWorkflowService
{
    public const string AppVersion = "v2.16";

    public const decimal DefaultRelationshipCreditRate =
        0.25m;

    public const decimal DefaultReservePercent =
        10.0m;

    private const int MaximumSingleLineLength = 120;

    private const string SourceDirectory =
        "/workspaces/AnalysisStatements/Analyisis Statements";

    private readonly IPdfTextExtractionService
        _pdfTextExtractionService;

    private readonly IRollupService _rollupService;

    private readonly ICsvExportService _csvExportService;

    private static readonly JsonSerializerOptions
        AliasJsonOptions =
            new()
            {
                PropertyNameCaseInsensitive = true,
                WriteIndented = true
            };

    public AnalysisWorkflowService(
        IPdfTextExtractionService pdfTextExtractionService,
        IRollupService rollupService,
        ICsvExportService csvExportService)
    {
        _pdfTextExtractionService =
            pdfTextExtractionService;

        _rollupService =
            rollupService;

        _csvExportService =
            csvExportService;
    }

    public AnalysisPageViewModel CreateInitialModel()
    {
        var aliases =
            LoadDefaultAliases();

        return new AnalysisPageViewModel
        {
            AppVersion = AppVersion,
            AliasJson =
                SerializeAliasConfiguration(aliases),
            RelationshipCreditRate =
                DefaultRelationshipCreditRate,
            RelationshipReservePercent =
                DefaultReservePercent
        };
    }

    public AliasConfiguration ParseAliasConfiguration(
        string? rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return LoadDefaultAliases();
        }

        try
        {
            using var document =
                JsonDocument.Parse(rawJson);

            if (document.RootElement.ValueKind !=
                JsonValueKind.Object)
            {
                return LoadDefaultAliases();
            }

            var configuration =
                JsonSerializer.Deserialize<
                    AliasConfiguration>(
                    rawJson,
                    AliasJsonOptions);

            if (configuration is null)
            {
                return LoadDefaultAliases();
            }

            configuration.Aliases ??=
                new Dictionary<string, List<string>>(
                    StringComparer.OrdinalIgnoreCase);

            configuration.IgnoreTerms ??=
                new List<string>();

            return NormalizeAliasComparer(
                configuration);
        }
        catch
        {
            return LoadDefaultAliases();
        }
    }

    public string SerializeAliasConfiguration(
        AliasConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return JsonSerializer.Serialize(
            configuration,
            AliasJsonOptions);
    }

    public async Task<AnalysisPageViewModel>
        AnalyzeUploadsAsync(
            IReadOnlyCollection<IFormFile> childFiles,
            IFormFile? parentFile,
            string? aliasJson,
            string? relationshipCreditRateRaw,
            string? relationshipReservePercentRaw,
            string? businessName,
            string? businessAddress,
            string? contactName,
            string? contactPhone)
    {
        var aliases =
            ParseAliasConfiguration(aliasJson);

        var creditRate =
            ParseDecimalOrDefault(
                relationshipCreditRateRaw,
                DefaultRelationshipCreditRate);

        var reservePercent =
            ParseDecimalOrDefault(
                relationshipReservePercentRaw,
                DefaultReservePercent);

        var model =
            CreateRequestModel(
                aliases,
                creditRate,
                reservePercent,
                businessName,
                businessAddress,
                contactName,
                contactPhone);

        var usableChildFiles = childFiles
            .Where(file =>
                file is not null &&
                !string.IsNullOrWhiteSpace(file.FileName))
            .ToList();

        if (usableChildFiles.Count == 0)
        {
            model.Error =
                "Upload at least one subsidiary " +
                "statement PDF.";

            return model;
        }

        try
        {
            var parser =
                new StatementParserService(
                    _pdfTextExtractionService,
                    aliases);

            var statements =
                new List<Statement>();

            foreach (var file in usableChildFiles)
            {
                var bytes =
                    await ReadFileAsync(file);

                statements.Add(
                    parser.ParseStatement(
                        Path.GetFileName(file.FileName),
                        bytes));
            }

            var result =
                _rollupService.AnalyzeStatements(
                    statements,
                    creditRate,
                    reservePercent);

            ApplyRelationshipDisplayFields(
                result,
                model.RelationshipBusinessName,
                model.RelationshipBusinessAddress,
                model.RelationshipContactName,
                model.RelationshipContactPhone);

            Statement? parsedParent = null;

            if (parentFile is not null &&
                !string.IsNullOrWhiteSpace(
                    parentFile.FileName))
            {
                var parentBytes =
                    await ReadFileAsync(parentFile);

                parsedParent =
                    parser.ParseStatement(
                        Path.GetFileName(
                            parentFile.FileName),
                        parentBytes);
            }

            PopulateSuccessfulModel(
                model,
                result,
                parsedParent);

            return model;
        }
        catch (Exception exception)
        {
            model.Error =
                "Failed to parse statements: " +
                exception.Message;

            return model;
        }
    }

    public async Task<AnalysisPageViewModel>
        AnalyzeSamplesAsync(
            string? businessName,
            string? businessAddress,
            string? contactName,
            string? contactPhone)
    {
        var aliases =
            LoadDefaultAliases();

        var model =
            CreateRequestModel(
                aliases,
                DefaultRelationshipCreditRate,
                DefaultReservePercent,
                businessName,
                businessAddress,
                contactName,
                contactPhone);

        var childPaths = Directory
            .GetFiles(
                SourceDirectory,
                "Subsidiary Account Analysis Statement *.pdf")
            .OrderBy(
                path => path,
                StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (childPaths.Count == 0)
        {
            model.Error =
                "No sample subsidiary PDFs found " +
                "in this folder.";

            return model;
        }

        try
        {
            var parser =
                new StatementParserService(
                    _pdfTextExtractionService,
                    aliases);

            var statements =
                new List<Statement>();

            foreach (var childPath in childPaths)
            {
                var bytes =
                    await File.ReadAllBytesAsync(
                        childPath);

                statements.Add(
                    parser.ParseStatement(
                        Path.GetFileName(childPath),
                        bytes));
            }

            var result =
                _rollupService.AnalyzeStatements(
                    statements,
                    DefaultRelationshipCreditRate,
                    DefaultReservePercent);

            ApplyRelationshipDisplayFields(
                result,
                model.RelationshipBusinessName,
                model.RelationshipBusinessAddress,
                model.RelationshipContactName,
                model.RelationshipContactPhone);

            Statement? parsedParent = null;

            var parentPath = Directory
                .GetFiles(
                    SourceDirectory,
                    "Family Parent Analysis Statement *.pdf")
                .OrderBy(
                    path => path,
                    StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(parentPath))
            {
                var parentBytes =
                    await File.ReadAllBytesAsync(
                        parentPath);

                parsedParent =
                    parser.ParseStatement(
                        Path.GetFileName(parentPath),
                        parentBytes);
            }

            PopulateSuccessfulModel(
                model,
                result,
                parsedParent);

            return model;
        }
        catch (Exception exception)
        {
            model.Error =
                "Failed to parse sample files: " +
                exception.Message;

            return model;
        }
    }

    private void PopulateSuccessfulModel(
        AnalysisPageViewModel model,
        AnalysisResult result,
        Statement? parent)
    {
        model.Result = result;
        model.ParentResult = parent;
        model.RollupCsv =
            _csvExportService.Export(result);

        model.RelationshipBusinessName =
            result.RelationshipStatement.BusinessName;

        model.RelationshipBusinessAddress =
            result.RelationshipStatement.BusinessAddress;

        model.RelationshipContactName =
            result.RelationshipStatement.ContactName;

        model.RelationshipContactPhone =
            result.RelationshipStatement.ContactPhone;

        if (parent is null)
        {
            return;
        }

        model.LineItemComparisonRows =
            BuildLineItemComparisonRows(
                result.Rollup,
                parent.Items);

        model.RelationshipComparisonRows =
            BuildRelationshipComparisonRows(
                result,
                parent);
    }

    private AnalysisPageViewModel CreateRequestModel(
        AliasConfiguration aliases,
        decimal creditRate,
        decimal reservePercent,
        string? businessName,
        string? businessAddress,
        string? contactName,
        string? contactPhone)
    {
        return new AnalysisPageViewModel
        {
            AppVersion = AppVersion,
            AliasJson =
                SerializeAliasConfiguration(aliases),
            RelationshipCreditRate =
                creditRate,
            RelationshipReservePercent =
                reservePercent,
            RelationshipBusinessName =
                CleanSingleLine(businessName),
            RelationshipBusinessAddress =
                CleanAddress(businessAddress),
            RelationshipContactName =
                CleanSingleLine(contactName),
            RelationshipContactPhone =
                CleanSingleLine(contactPhone)
        };
    }

    private static void ApplyRelationshipDisplayFields(
        AnalysisResult result,
        string businessName,
        string businessAddress,
        string contactName,
        string contactPhone)
    {
        var statement =
            result.RelationshipStatement;

        var sourceName =
            CleanSingleLine(
                string.IsNullOrWhiteSpace(
                    statement.SourceBusinessName)
                    ? statement.BusinessName
                    : statement.SourceBusinessName);

        statement.SourceBusinessName =
            sourceName;

        statement.BusinessName =
            string.IsNullOrWhiteSpace(businessName)
                ? sourceName
                : businessName;

        statement.BusinessAddress =
            businessAddress;

        statement.BusinessAddressLines =
            StandardizeAddressLines(
                businessAddress);

        statement.ContactName =
            contactName;

        statement.ContactPhone =
            contactPhone;
    }

    private static List<LineItemComparisonRow>
        BuildLineItemComparisonRows(
            IReadOnlyDictionary<string, decimal> rollup,
            IReadOnlyDictionary<string, decimal>
                parentItems)
    {
        var allKeys = rollup.Keys
            .Concat(parentItems.Keys)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(
                key => key,
                StringComparer.Ordinal);

        return allKeys
            .Select(key =>
            {
                var childValue =
                    rollup.GetValueOrDefault(key);

                var parentValue =
                    parentItems.GetValueOrDefault(key);

                return new LineItemComparisonRow
                {
                    LineItem = key,
                    ChildRollup = childValue,
                    ParentStatement = parentValue,
                    Difference =
                        RoundMoney(
                            childValue -
                            parentValue)
                };
            })
            .ToList();
    }

    private static List<RelationshipComparisonRow>
        BuildRelationshipComparisonRows(
            AnalysisResult childResult,
            Statement parent)
    {
        var relationship =
            childResult.RelationshipStatement;

        var parentAnalyzed =
            parent.Metrics
                .CurrentPeriodAnalyzedCharges ??
            parent.AnalyzedCharges;

        var parentCredit =
            parent.EarningsCredit;

        var parentDue =
            parent.Metrics.TotalFeesNowDue ??
            parent.AnalyzedChargesDueAfterCredit;

        var parentCollected =
            parent.AverageDailyCollectedBalance ??
            0m;

        var parentSavings =
            parent.Metrics
                .TotalServiceFeeSavingsDueToSpecial ??
            0m;

        var parentServiceBalance =
            GetParentServiceBalanceRequired(parent) ??
            0m;

        var values = new[]
        {
            (
                "Average Daily Collected Balance",
                relationship.BalanceRequirements
                    .AverageDailyCollectedBalance ?? 0m,
                parentCollected
            ),
            (
                "Earnings Credit",
                relationship.NetEarnings
                    .CurrentPeriodCredit,
                parentCredit
            ),
            (
                "Analyzed Charges",
                relationship.NetEarnings
                    .CurrentPeriodAnalyzedCharges,
                parentAnalyzed
            ),
            (
                "Fees Passed To Parent",
                relationship.TotalFeesPassedToParent,
                parentAnalyzed
            ),
            (
                "Fees Due After Credit",
                relationship.NetEarnings
                    .AnalyzedChargesDueAfterCredit,
                parentDue
            ),
            (
                "Service Balance Required",
                relationship.BalanceRequirements
                    .ServiceBalanceRequired ?? 0m,
                parentServiceBalance
            ),
            (
                "Total Service Fee Savings Due To Special",
                relationship
                    .ServiceSummaryTotalServiceFeeSavingsDueToSpecial,
                parentSavings
            )
        };

        return values
            .Select(value =>
                new RelationshipComparisonRow
                {
                    Metric = value.Item1,
                    ChildValue = value.Item2,
                    ParentValue = value.Item3,
                    Difference =
                        RoundMoney(
                            value.Item2 -
                            value.Item3)
                })
            .ToList();
    }

    private static decimal?
        GetParentServiceBalanceRequired(
            Statement parent)
    {
        if (parent.ServiceBalanceRequired is not null)
        {
            return parent.ServiceBalanceRequired;
        }

        if (parent.Metrics.ServiceBalanceRequired
            is not null)
        {
            return parent.Metrics
                .ServiceBalanceRequired;
        }

        if (parent
                .AccountHistoryServiceBalanceRequired
            is not null)
        {
            return parent
                .AccountHistoryServiceBalanceRequired;
        }

        return null;
    }

    private static async Task<byte[]> ReadFileAsync(
        IFormFile file)
    {
        await using var stream =
            new MemoryStream();

        await file.CopyToAsync(stream);

        return stream.ToArray();
    }

    private static AliasConfiguration
        LoadDefaultAliases()
    {
        var path = Path.Combine(
            SourceDirectory,
            "config",
            "default_aliases.json");

        return NormalizeAliasComparer(
            AliasConfigurationProvider.Load(path));
    }

    private static AliasConfiguration
        NormalizeAliasComparer(
            AliasConfiguration configuration)
    {
        configuration.Aliases =
            new Dictionary<string, List<string>>(
                configuration.Aliases,
                StringComparer.OrdinalIgnoreCase);

        return configuration;
    }

    private static decimal ParseDecimalOrDefault(
        string? raw,
        decimal defaultValue)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return defaultValue;
        }

        return decimal.TryParse(
            raw,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var value)
            ? value
            : defaultValue;
    }

    private static string CleanSingleLine(
        string? raw,
        int maximumLength =
            MaximumSingleLineLength)
    {
        var value = Regex.Replace(
            raw ?? "",
            @"\s+",
            " ").Trim();

        return value.Length <= maximumLength
            ? value
            : value[..maximumLength];
    }

    private static string CleanAddress(
        string? raw)
    {
        const int maximumAddressLines = 4;

        var normalized = (raw ?? "")
            .Replace("\r\n", "\n")
            .Replace('\r', '\n');

        var lines = normalized
            .Split('\n')
            .Select(line =>
                Regex.Replace(
                    line,
                    @"\s+",
                    " ").Trim())
            .Where(line =>
                !string.IsNullOrWhiteSpace(line))
            .Select(line =>
                line.Length <= MaximumSingleLineLength
                    ? line
                    : line[..MaximumSingleLineLength])
            .Take(maximumAddressLines);

        return string.Join(
            "\n",
            lines);
    }

    private static List<string>
        StandardizeAddressLines(
            string raw)
    {
        const int maximumAddressLines = 4;

        var lines = raw
            .Split(
                '\n',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
            .Take(maximumAddressLines)
            .ToList();

        if (lines.Count != 1)
        {
            return lines;
        }

        const string streetSuffixes =
            "Ave|Avenue|Blvd|Boulevard|Cir|Circle|" +
            "Ct|Court|Dr|Drive|Expy|Expressway|" +
            "Hwy|Highway|Ln|Lane|Pkwy|Parkway|" +
            "Pl|Place|Rd|Road|St|Street|Ter|" +
            "Terrace|Trl|Trail|Way";

        const string unitPattern =
            @"(?:\s+(?:Apt|Apartment|Bldg|Building|" +
            @"Floor|Fl|Suite|Ste|Unit|#)\s*[\w-]+)*";

        var pattern =
            @"^(.+?\b(?:" +
            streetSuffixes +
            @")\b" +
            unitPattern +
            @")\s+([A-Za-z .'-]+,\s*[A-Z]{2}\s+" +
            @"\d{5}(?:-\d{4})?)$";

        var match = Regex.Match(
            lines[0],
            pattern,
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            return lines;
        }

        return new List<string>
        {
            match.Groups[1].Value.Trim(),
            match.Groups[2].Value.Trim()
        };
    }

    private static decimal RoundMoney(
        decimal value)
    {
        return decimal.Round(
            value,
            2,
            MidpointRounding.AwayFromZero);
    }
}
