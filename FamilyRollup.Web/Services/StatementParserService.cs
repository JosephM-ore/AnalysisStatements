using FamilyRollup.Web.Interfaces;
using FamilyRollup.Web.Models.Core;
using FamilyRollup.Web.Models.Statements;
using FamilyRollup.Web.Services.Parsers;
using FamilyRollup.Web.Models.Core;

namespace FamilyRollup.Web.Services;

public class StatementParserService : IStatementParserService
{
    private readonly AliasConfiguration _aliasConfiguration;
    private const string ReconciliationLabel =
        "Statement Reconciliation Adjustment";

    private readonly IPdfTextExtractionService _pdfTextExtractionService;

    public StatementParserService(
        IPdfTextExtractionService pdfTextExtractionService,
        AliasConfiguration? aliasConfiguration = null)
    {
        _pdfTextExtractionService =
            pdfTextExtractionService;

        _aliasConfiguration =
            aliasConfiguration ??
            new AliasConfiguration();
    }

    public Statement ParseStatement(
        string filename,
        byte[] pdfBytes)
    {
        if (string.IsNullOrWhiteSpace(filename))
        {
            throw new ArgumentException(
                "A filename is required.",
                nameof(filename));
        }

        ArgumentNullException.ThrowIfNull(pdfBytes);

        if (pdfBytes.Length == 0)
        {
            throw new ArgumentException(
                "PDF content cannot be empty.",
                nameof(pdfBytes));
        }

        var text =
            _pdfTextExtractionService.ExtractText(pdfBytes);

        var metadata =
            StatementMetadataParser.Parse(
                text,
                filename);

        var metrics =
            StatementMetricsParser.Parse(text);

        var balanceSection =
            SectionLocator.ExtractSection(
                text,
                "BALANCE REQUIREMENTS",
                "Account History",
                "SERVICE SUMMARY",
                "SUNWESTBANK.COM",
                "Page ");

        var balanceRequirements =
            BalanceRequirementsParser.Parse(
                balanceSection ?? "");

        var accountHistorySection =
            SectionLocator.ExtractSection(
                text,
                "Account History",
                "SERVICE SUMMARY",
                "SUNWESTBANK.COM",
                "Page ");

        var accountHistory =
            AccountHistoryParser.Parse(
                accountHistorySection ?? "");

        var serviceChargeSection =
            SectionLocator.ExtractSection(
                text,
                "SERVICE CHARGE DETAIL",
                "NET EARNINGS",
                "ACCOUNT HISTORY",
                "SERVICE SUMMARY",
                "SUNWESTBANK.COM",
                "Page ");

        var serviceRows =
            ServiceChargeParser.Parse(
                serviceChargeSection ?? "",
                _aliasConfiguration);

        var items = BuildItems(serviceRows);

        var serviceDetailTotal =
            decimal.Round(
                items.Values.Sum(),
                2,
                MidpointRounding.AwayFromZero);

        var reconciliationDelta = 0m;

        if (metrics.CurrentPeriodAnalyzedCharges is not null)
        {
            reconciliationDelta =
                decimal.Round(
                    metrics.CurrentPeriodAnalyzedCharges.Value -
                    serviceDetailTotal,
                    2,
                    MidpointRounding.AwayFromZero);

            if (Math.Abs(reconciliationDelta) >= 0.01m)
            {
                serviceRows.Add(
                    CreateReconciliationRow(
                        reconciliationDelta));

                items = BuildItems(serviceRows);

                serviceDetailTotal =
                    decimal.Round(
                        items.Values.Sum(),
                        2,
                        MidpointRounding.AwayFromZero);
            }
        }

        var analyzedCharges =
            metrics.CurrentPeriodAnalyzedCharges ??
            serviceDetailTotal;

        var earningsCredit =
            metrics.CurrentPeriodCredit ?? 0m;

        var dueAfterCredit =
            metrics.AnalyzedChargesDueAfterCredit ??
            Math.Max(
                analyzedCharges - earningsCredit,
                0m);

        decimal? feesPassedToParent =
            metrics.FeesPassedToParent;

        if (feesPassedToParent is null &&
            metadata.StatementType ==
            StatementType.Subsidiary)
        {
            feesPassedToParent = dueAfterCredit;
        }

        var labeledServiceBalanceRequired =
            balanceRequirements.ServiceBalanceRequired;

        var accountHistoryServiceBalanceRequired =
            accountHistory.ServiceBalanceRequired;

        var serviceBalanceRequired =
            labeledServiceBalanceRequired ??
            accountHistoryServiceBalanceRequired;

        var serviceBalanceSource =
            labeledServiceBalanceRequired is not null
                ? ServiceBalanceSource.Labeled
                : accountHistoryServiceBalanceRequired is not null
                    ? ServiceBalanceSource.AccountHistory
                    : ServiceBalanceSource.Missing;

        return new Statement
        {
            Filename = filename,
            AccountId = metadata.AccountId,
            BusinessName = metadata.BusinessName,
            RelationshipParentAccountId =
                metadata.RelationshipParentAccountId,
            StatementType = metadata.StatementType,
            PeriodStart = metadata.PeriodStart,
            PeriodEnd = metadata.PeriodEnd,
            PeriodDays = metadata.PeriodDays,
            Items = items,
            Metrics = metrics,
            ServiceRows = serviceRows,
            StatementTotal = serviceDetailTotal,
            ServiceDetailTotal = serviceDetailTotal,
            ServiceDetailReconciliationDelta =
                reconciliationDelta,
            AnalyzedCharges =
                decimal.Round(
                    analyzedCharges,
                    2,
                    MidpointRounding.AwayFromZero),
            EarningsCredit =
                decimal.Round(
                    earningsCredit,
                    2,
                    MidpointRounding.AwayFromZero),
            AnalyzedChargesDueAfterCredit =
                decimal.Round(
                    dueAfterCredit,
                    2,
                    MidpointRounding.AwayFromZero),
            FeesPassedToParent =
                feesPassedToParent is null
                    ? null
                    : decimal.Round(
                        feesPassedToParent.Value,
                        2,
                        MidpointRounding.AwayFromZero),
            AverageDailyBookBalance =
                balanceRequirements.AverageDailyBookBalance,
            AverageDailyCollectedBalance =
                balanceRequirements.AverageDailyCollectedBalance,
            LessAverageDailyFloat =
                balanceRequirements.LessAverageDailyFloat,
            ServiceBalanceRequired =
                serviceBalanceRequired,
            ServiceBalanceRequiredSource =
                serviceBalanceSource,
            AccountHistoryAverageLedgerBalance =
                accountHistory.AverageLedgerBalance,
            AccountHistoryBalanceSupportingServices =
                accountHistory.BalanceSupportingServices,
            AccountHistoryServiceBalanceRequired =
                accountHistory.ServiceBalanceRequired,
            AccountHistoryExcessDeficitBalance =
                accountHistory.ExcessDeficitBalance
        };
    }

    private static Dictionary<string, decimal> BuildItems(
        IEnumerable<ServiceRow> serviceRows)
    {
        return serviceRows
            .GroupBy(
                row => row.LineItem,
                StringComparer.Ordinal)
            .OrderBy(group => group.Key)
            .ToDictionary(
                group => group.Key,
                group => decimal.Round(
                    group.Sum(row => row.Charge),
                    2,
                    MidpointRounding.AwayFromZero),
                StringComparer.Ordinal);
    }

    private static ServiceRow CreateReconciliationRow(
        decimal reconciliationDelta)
    {
        return new ServiceRow
        {
            Category = "Service Charge Detail",
            LineItem = ReconciliationLabel,
            SourceLabel =
                "Auto reconciliation to statement Current Period Analyzed Charges",
            Volume = 0m,
            VolumeRaw = "",
            UnitPrice = 0m,
            UnitPriceRaw = "",
            HasVolume = false,
            HasUnitPrice = false,
            Charge = reconciliationDelta
        };
    }
}
