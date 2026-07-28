using System.Globalization;
using FamilyRollup.Web.Interfaces;
using FamilyRollup.Web.Models.Relationship;
using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Services;

public class RollupService : IRollupService
{
    private const string DepositAssessmentLabel =
        "Deposit Assessment Fee Per $1000";

    public AnalysisResult AnalyzeStatements(
        IReadOnlyCollection<Statement> statements,
        decimal relationshipCreditRatePercent = 0.25m,
        decimal relationshipReservePercent = 10.0m)
    {
        ArgumentNullException.ThrowIfNull(statements);

        if (statements.Count == 0)
        {
            throw new ArgumentException(
                "At least one subsidiary statement is required.",
                nameof(statements));
        }

        ValidateRates(
            relationshipCreditRatePercent,
            relationshipReservePercent);

        var accounts = statements
            .OrderBy(
                statement => statement.AccountId,
                StringComparer.Ordinal)
            .ToList();

        ValidateStatements(accounts);

        var rollup =
            BuildRollup(accounts);

        var grandTotal =
            RoundMoney(
                rollup.Values.Sum());

        var relationshipRows =
            BuildRelationshipRows(accounts);

        var totalBook =
            accounts.Sum(
                account =>
                    account.AverageDailyBookBalance ?? 0m);

        var totalFloat =
            accounts.Sum(
                account =>
                    account.LessAverageDailyFloat ?? 0m);

        var totalCollected =
            accounts.Sum(
                account =>
                    account.AverageDailyCollectedBalance ?? 0m);

        var totalCredits =
            accounts.Sum(
                account =>
                    RoundMoney(account.EarningsCredit));

        var totalAnalyzedCharges =
            accounts.Sum(
                account =>
                    account.AnalyzedCharges);

        var totalFeesPassed =
            accounts.Sum(
                account =>
                    account.FeesPassedToParent ??
                    Math.Max(
                        account.AnalyzedCharges -
                        account.EarningsCredit,
                        0m));

        var totalServiceBalanceRequired =
            accounts.Sum(
                account =>
                    account.ServiceBalanceRequired ?? 0m);

        var totalServiceFeeSavings =
            accounts.Sum(
                account =>
                    account.Metrics
                        .TotalServiceFeeSavingsDueToSpecial ??
                    0m);

        totalBook = RoundMoney(totalBook);
        totalFloat = RoundMoney(totalFloat);
        totalCollected = RoundMoney(totalCollected);
        totalCredits = RoundMoney(totalCredits);
        totalAnalyzedCharges =
            RoundMoney(totalAnalyzedCharges);
        totalFeesPassed =
            RoundMoney(totalFeesPassed);
        totalServiceBalanceRequired =
            RoundMoney(totalServiceBalanceRequired);
        totalServiceFeeSavings =
            RoundMoney(totalServiceFeeSavings);

        var ddaReserve =
            totalCollected *
            (relationshipReservePercent / 100m);

        var balanceSupportingServices =
            totalCollected - ddaReserve;

        ddaReserve = RoundMoney(ddaReserve);
        balanceSupportingServices =
            RoundMoney(balanceSupportingServices);

        var serviceDetailGroups =
            AggregateServiceRows(accounts);

        var serviceDetailTotal =
            RoundMoney(
                serviceDetailGroups.Sum(
                    group => group.Subtotal));

        var accountHistoryExcessDeficit =
            CalculateAccountHistoryExcessDeficit(
                accounts);

        var periodStart = accounts
            .Select(account => account.PeriodStart)
            .FirstOrDefault(value =>
                !string.IsNullOrWhiteSpace(value));

        var periodEnd = accounts
            .Select(account => account.PeriodEnd)
            .FirstOrDefault(value =>
                !string.IsNullOrWhiteSpace(value));

        var periodDays =
            CalculatePeriodDays(
                periodStart,
                periodEnd)
            ?? accounts
                .Select(account => account.PeriodDays)
                .FirstOrDefault(value => value is not null)
            ?? 30;

        var businessName = accounts
            .Select(account => account.BusinessName)
            .FirstOrDefault(value =>
                !string.IsNullOrWhiteSpace(value))
            ?? "";

        var parentAccountId = accounts
            .Select(
                account =>
                    account.RelationshipParentAccountId)
            .FirstOrDefault(value =>
                !string.IsNullOrWhiteSpace(value));

        var relationshipStatement =
            new RelationshipStatement
            {
                BusinessName = businessName,
                ParentAccountId = parentAccountId,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                PeriodDays = periodDays,
                StatementMonth =
                    BuildStatementMonth(periodEnd),

                RelationshipCreditRatePercent =
                    decimal.Round(
                        relationshipCreditRatePercent,
                        4,
                        MidpointRounding.AwayFromZero),

                RelationshipReservePercent =
                    decimal.Round(
                        relationshipReservePercent,
                        4,
                        MidpointRounding.AwayFromZero),

                BalanceRequirements =
                    new BalanceRequirements
                    {
                        AverageDailyBookBalance =
                            totalBook,

                        LessAverageDailyFloat =
                            totalFloat,

                        AverageDailyCollectedBalance =
                            totalCollected,

                        DdaBalanceReserve =
                            ddaReserve,

                        BalanceToSupportServices =
                            balanceSupportingServices,

                        ServiceBalanceRequired =
                            totalServiceBalanceRequired
                    },

                AccountHistoryTotals =
                    new AccountHistoryTotals
                    {
                        AverageLedgerBalance =
                            totalBook,

                        BalanceSupportingServices =
                            balanceSupportingServices,

                        ServiceBalanceRequired =
                            totalServiceBalanceRequired,

                        ExcessDeficitBalance =
                            accountHistoryExcessDeficit
                    },

                NetEarnings =
                    new NetEarnings
                    {
                        CurrentPeriodCredit =
                            totalCredits,

                        CurrentPeriodAnalyzedCharges =
                            totalAnalyzedCharges,

                        AnalyzedChargesDueAfterCredit =
                            totalFeesPassed,

                        TotalFeesNowDue =
                            totalFeesPassed
                    },

                AccountSummaryRows =
                    relationshipRows,

                ServiceDetailGroups =
                    serviceDetailGroups,

                ServiceDetailTotalActivityCharges =
                    serviceDetailTotal,

                ServiceSummaryTotalServiceFeeSavingsDueToSpecial =
                    totalServiceFeeSavings,

                TotalFeesPassedToParent =
                    totalFeesPassed,

                TotalSubsidiaryAnalyzedCharges =
                    totalAnalyzedCharges,

                TotalSubsidiaryEarnedCredit =
                    totalCredits,

                MathChecks =
                    BuildMathChecks(
                        relationshipRows,
                        serviceDetailGroups,
                        totalAnalyzedCharges,
                        totalFeesPassed,
                        totalServiceBalanceRequired,
                        serviceDetailTotal)
            };

        relationshipStatement.SummaryTooltips =
            BuildSummaryTooltips(
                accounts,
                relationshipRows,
                relationshipReservePercent,
                totalCollected,
                ddaReserve,
                totalServiceBalanceRequired,
                totalCredits,
                totalAnalyzedCharges,
                totalFeesPassed,
                serviceDetailTotal,
                totalServiceFeeSavings);

        return new AnalysisResult
        {
            Accounts = accounts,
            Rollup = rollup,
            GrandTotal = grandTotal,
            AccountCount = accounts.Count,
            RelationshipRows = relationshipRows,
            RelationshipTotals =
                new RelationshipTotals
                {
                    TotalAverageDailyBookBalance =
                        totalBook,

                    TotalAverageDailyCollectedBalance =
                        totalCollected,

                    TotalEarningsCredit =
                        totalCredits,

                    TotalAnalyzedCharges =
                        totalAnalyzedCharges,

                    TotalFeesPassedToParent =
                        totalFeesPassed,

                    RelationshipCurrentPeriodCredit =
                        totalCredits,

                    RelationshipAnalyzedCharges =
                        totalAnalyzedCharges,

                    RelationshipFeesDueAfterCredit =
                        totalFeesPassed
                },
            RelationshipStatement =
                relationshipStatement
        };
    }

    private static void ValidateRates(
        decimal relationshipCreditRatePercent,
        decimal relationshipReservePercent)
    {
        if (relationshipCreditRatePercent < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(relationshipCreditRatePercent),
                "Credit rate cannot be negative.");
        }

        if (relationshipReservePercent < 0m ||
            relationshipReservePercent > 100m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(relationshipReservePercent),
                "Reserve percent must be between 0 and 100.");
        }
    }

    private static void ValidateStatements(
        IEnumerable<Statement> accounts)
    {
        var missingAccountIds = accounts
            .Where(account =>
                string.IsNullOrWhiteSpace(
                    account.AccountId))
            .Select(account => account.Filename)
            .ToList();

        if (missingAccountIds.Count > 0)
        {
            throw new InvalidOperationException(
                "Missing account ID for statement(s): " +
                string.Join(", ", missingAccountIds));
        }

        var missingServiceBalances = accounts
            .Where(account =>
                account.ServiceBalanceRequired is null)
            .Select(account =>
                string.IsNullOrWhiteSpace(account.AccountId)
                    ? account.Filename
                    : account.AccountId)
            .ToList();

        if (missingServiceBalances.Count > 0)
        {
            throw new InvalidOperationException(
                "Missing parsed Service Balance Required / " +
                "Balance Required value for account(s): " +
                string.Join(", ", missingServiceBalances) +
                ". This field must be the sum of parsed " +
                "subsidiary values.");
        }
    }

    private static Dictionary<string, decimal> BuildRollup(
        IEnumerable<Statement> accounts)
    {
        var totals =
            new Dictionary<string, decimal>(
                StringComparer.Ordinal);

        foreach (var account in accounts)
        {
            foreach (var item in account.Items)
            {
                totals[item.Key] =
                    totals.GetValueOrDefault(item.Key) +
                    item.Value;
            }
        }

        return totals
            .OrderBy(
                item => item.Key,
                StringComparer.Ordinal)
            .ToDictionary(
                item => item.Key,
                item => RoundMoney(item.Value),
                StringComparer.Ordinal);
    }

    private static List<RelationshipRow>
        BuildRelationshipRows(
            IEnumerable<Statement> accounts)
    {
        var rows = new List<RelationshipRow>();

        foreach (var account in accounts)
        {
            var analyzed =
                account.AnalyzedCharges;

            var credit =
                account.EarningsCredit;

            var feesPassed =
                account.FeesPassedToParent ??
                Math.Max(
                    analyzed - credit,
                    0m);

            var ledger =
                account.AverageDailyBookBalance ?? 0m;

            var available =
                account.AverageDailyCollectedBalance ?? 0m;

            rows.Add(
                new RelationshipRow
                {
                    AccountId =
                        account.AccountId,

                    AverageLedgerBalance =
                        ledger,

                    AverageAvailableBalance =
                        available,

                    EarnedCredit =
                        credit,

                    ActivityCharge =
                        analyzed,

                    AnalysisPosition =
                        feesPassed,

                    TooltipAverageLedgerBalance =
                        $"Account {account.AccountId} " +
                        "Average Daily Book Balance " +
                        $"from statement = {FormatMoney(ledger)}",

                    TooltipAverageAvailableBalance =
                        $"Account {account.AccountId} " +
                        "Average Daily Collected Balance " +
                        $"from statement = {FormatMoney(available)}",

                    TooltipEarnedCredit =
                        $"Account {account.AccountId} " +
                        "Current Period Credit " +
                        $"from statement = {FormatMoney(credit)}",

                    TooltipActivityCharge =
                        $"Account {account.AccountId} " +
                        "Current Period Analyzed Charges " +
                        $"from statement = {FormatMoney(analyzed)}",

                    TooltipAnalysisPosition =
                        $"Account {account.AccountId} " +
                        "Fees Passed to Parent " +
                        "(or due after credit) = " +
                        FormatMoney(feesPassed)
                });
        }

        return rows
            .OrderBy(
                row => row.AccountId,
                StringComparer.Ordinal)
            .ToList();
    }

    private static List<ServiceDetailGroup>
        AggregateServiceRows(
            IEnumerable<Statement> accounts)
    {
        var groupedRows =
            new Dictionary<string, AggregatedRowState>(
                StringComparer.Ordinal);

        var lineItemOrder =
            new List<string>();

        foreach (var account in accounts)
        {
            foreach (var serviceRow in account.ServiceRows)
            {
                if (!groupedRows.TryGetValue(
                        serviceRow.LineItem,
                        out var state))
                {
                    state = new AggregatedRowState
                    {
                        Category =
                            serviceRow.Category,

                        LineItem =
                            serviceRow.LineItem,

                        UnitPrice =
                            serviceRow.UnitPrice
                    };

                    groupedRows.Add(
                        serviceRow.LineItem,
                        state);

                    lineItemOrder.Add(
                        serviceRow.LineItem);
                }

                state.Volume +=
                    serviceRow.Volume;

                state.Charge +=
                    serviceRow.Charge;

                state.HasVolume |=
                    serviceRow.HasVolume;

                state.HasUnitPrice |=
                    serviceRow.HasUnitPrice;

                if (state.UnitPrice == 0m &&
                    serviceRow.UnitPrice > 0m)
                {
                    state.UnitPrice =
                        serviceRow.UnitPrice;
                }
            }
        }

        var aggregatedRows =
            lineItemOrder
                .Select(lineItem =>
                {
                    var state =
                        groupedRows[lineItem];

                    return new AggregatedServiceRow
                    {
                        Category =
                            state.Category,

                        LineItem =
                            state.LineItem,

                        Volume =
                            state.Volume,

                        VolumeDisplay =
                            state.HasVolume
                                ? FormatVolume(
                                    state.Volume)
                                : "",

                        UnitPrice =
                            state.UnitPrice,

                        UnitPriceDisplay =
                            state.HasUnitPrice
                                ? FormatPrice(
                                    state.UnitPrice)
                                : "",

                        HasVolume =
                            state.HasVolume,

                        HasUnitPrice =
                            state.HasUnitPrice,

                        Charge =
                            RoundMoney(
                                state.Charge)
                    };
                })
                .ToList();

        var categoryOrder =
            aggregatedRows
                .Select(row => row.Category)
                .Distinct(
                    StringComparer.Ordinal)
                .ToList();

        return categoryOrder
            .Select(category =>
            {
                var rows = aggregatedRows
                    .Where(row =>
                        string.Equals(
                            row.Category,
                            category,
                            StringComparison.Ordinal))
                    .ToList();

                return new ServiceDetailGroup
                {
                    Category = category,
                    Rows = rows,
                    Subtotal =
                        RoundMoney(
                            rows.Sum(
                                row => row.Charge))
                };
            })
            .ToList();
    }

    private static decimal
        CalculateAccountHistoryExcessDeficit(
            IEnumerable<Statement> accounts)
    {
        var total = accounts.Sum(account =>
        {
            if (account
                    .AccountHistoryExcessDeficitBalance
                is not null)
            {
                return account
                    .AccountHistoryExcessDeficitBalance
                    .Value;
            }

            var ledger =
                account
                    .AccountHistoryAverageLedgerBalance ??
                account.AverageDailyBookBalance ??
                0m;

            var serviceRequired =
                account.ServiceBalanceRequired ?? 0m;

            return ledger - serviceRequired;
        });

        return RoundMoney(total);
    }

    private static Dictionary<string, string>
        BuildSummaryTooltips(
            IReadOnlyCollection<Statement> accounts,
            IReadOnlyCollection<RelationshipRow> relationshipRows,
            decimal relationshipReservePercent,
            decimal averageDailyCollectedBalance,
            decimal ddaBalanceReserve,
            decimal serviceBalanceRequired,
            decimal currentPeriodCredit,
            decimal currentPeriodAnalyzedCharges,
            decimal analyzedChargesDueAfterCredit,
            decimal totalActivityCharges,
            decimal totalServiceFeeSavings)
    {
        var rowsByAccountId = relationshipRows
            .ToDictionary(
                row => row.AccountId,
                StringComparer.Ordinal);

        var orderedAccounts = accounts
            .OrderBy(
                account => account.AccountId,
                StringComparer.Ordinal)
            .ToList();

        var earnedCreditTerms = orderedAccounts
            .Select(account =>
            {
                var row = rowsByAccountId[account.AccountId];

                return $"{account.AccountId} " +
                       FormatMoney(row.EarnedCredit);
            });

        var activityChargeTerms = orderedAccounts
            .Select(account =>
            {
                var row = rowsByAccountId[account.AccountId];

                return $"{account.AccountId} " +
                       FormatMoney(row.ActivityCharge);
            });

        var analysisPositionTerms = orderedAccounts
            .Select(account =>
            {
                var row = rowsByAccountId[account.AccountId];

                return $"{account.AccountId} " +
                       FormatMoney(row.AnalysisPosition);
            });

        var serviceBalanceTerms = orderedAccounts
            .Select(account =>
            {
                var amount =
                    account.ServiceBalanceRequired ?? 0m;

                return $"{account.AccountId} " +
                       $"{FormatMoney(amount)} " +
                       $"({ToServiceBalanceSourceValue(
                           account.ServiceBalanceRequiredSource)})";
            });

        return new Dictionary<string, string>(
            StringComparer.Ordinal)
        {
            ["dda_balance_reserve"] =
                "Average Daily Collected Balance " +
                $"{FormatMoney(averageDailyCollectedBalance)} " +
                $"× {relationshipReservePercent:0.0000}% = " +
                FormatMoney(ddaBalanceReserve),

            ["service_balance_required"] =
                "Sum of subsidiary Service Balance Required " +
                "roll-up values = " +
                string.Join(
                    " + ",
                    serviceBalanceTerms) +
                " = " +
                FormatMoney(serviceBalanceRequired),

            ["current_period_credit"] =
                "Sum of Relationship Account Summary " +
                "Earned Credit column = " +
                string.Join(
                    " + ",
                    earnedCreditTerms) +
                " = " +
                FormatMoney(currentPeriodCredit),

            ["current_period_analyzed_charges"] =
                "Sum of Relationship Account Summary " +
                "Activity Charge column = " +
                string.Join(
                    " + ",
                    activityChargeTerms) +
                " = " +
                FormatMoney(currentPeriodAnalyzedCharges),

            ["analyzed_charges_due_after_credit"] =
                "Sum of Relationship Account Summary " +
                "Analysis Position column = " +
                string.Join(
                    " + ",
                    analysisPositionTerms) +
                " = " +
                FormatMoney(analyzedChargesDueAfterCredit),

            ["total_activity_charges"] =
                "Sum of aggregated SERVICE CHARGE DETAIL " +
                "activity charges = " +
                FormatMoney(totalActivityCharges),

            ["total_fees_passed_to_parent"] =
                "Sum of subsidiary Fees Passed to the " +
                "Parent Account values = " +
                FormatMoney(analyzedChargesDueAfterCredit),

            ["total_service_fee_savings_due_to_special"] =
                "Summed from each subsidiary SERVICE SUMMARY " +
                "'Total Service Fee Savings due to Special' = " +
                FormatMoney(totalServiceFeeSavings)
        };
    }

    private static string ToServiceBalanceSourceValue(
        FamilyRollup.Web.Models.Core.ServiceBalanceSource source)
    {
        return source switch
        {
            FamilyRollup.Web.Models.Core.ServiceBalanceSource.Labeled =>
                "labeled",

            FamilyRollup.Web.Models.Core.ServiceBalanceSource
                .AccountHistory =>
                "account_history",

            FamilyRollup.Web.Models.Core.ServiceBalanceSource.Missing =>
                "missing",

            _ =>
                source
                    .ToString()
                    .ToLowerInvariant()
        };
    }

    private static RelationshipMathChecks BuildMathChecks(
        IReadOnlyCollection<RelationshipRow> relationshipRows,
        IReadOnlyCollection<ServiceDetailGroup> serviceGroups,
        decimal analyzedCharges,
        decimal feesPassed,
        decimal serviceBalanceRequired,
        decimal serviceDetailTotal)
    {
        var activityChargeTotal =
            RoundMoney(
                relationshipRows.Sum(
                    row => row.ActivityCharge));

        var analysisPositionTotal =
            RoundMoney(
                relationshipRows.Sum(
                    row => row.AnalysisPosition));

        var depositAssessment =
            serviceGroups
                .SelectMany(group => group.Rows)
                .FirstOrDefault(row =>
                    string.Equals(
                        row.LineItem,
                        DepositAssessmentLabel,
                        StringComparison.OrdinalIgnoreCase));

        var depositVolume =
            depositAssessment?.Volume ?? 0m;

        var depositCharge =
            depositAssessment?.Charge ?? 0m;

        var depositRate =
            depositAssessment?.UnitPrice ?? 0m;

        var volumeTimesRate =
            depositVolume * depositRate;

        return new RelationshipMathChecks
        {
            ActivityChargeColumnTotal =
                activityChargeTotal,

            NetEarningsAnalyzedCharges =
                analyzedCharges,

            ActivityChargeDifference =
                RoundMoney(
                    analyzedCharges -
                    activityChargeTotal),

            AnalysisPositionColumnTotal =
                analysisPositionTotal,

            NetEarningsDueAfterCredit =
                feesPassed,

            DueAfterCreditDifference =
                RoundMoney(
                    feesPassed -
                    analysisPositionTotal),

            ServiceBalanceRequiredParsedTotal =
                serviceBalanceRequired,

            ServiceBalanceRequiredAccountHistoryDisplayTotal =
                serviceBalanceRequired,

            ServiceDetailTotalActivityCharges =
                serviceDetailTotal,

            ServiceDetailVsActivityChargeDifference =
                RoundMoney(
                    serviceDetailTotal -
                    activityChargeTotal),

            DepositAssessmentVolume =
                depositVolume,

            DepositAssessmentCharge =
                depositCharge,

            DepositAssessmentVolumeTimesRate =
                volumeTimesRate,

            DepositAssessmentChargeDifference =
                depositCharge -
                volumeTimesRate
        };
    }

    private static int? CalculatePeriodDays(
        string? periodStart,
        string? periodEnd)
    {
        if (string.IsNullOrWhiteSpace(periodStart) ||
            string.IsNullOrWhiteSpace(periodEnd))
        {
            return null;
        }

        var format = "MM/dd/yy";

        if (!DateTime.TryParseExact(
                periodStart,
                format,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var startDate) ||
            !DateTime.TryParseExact(
                periodEnd,
                format,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var endDate))
        {
            return null;
        }

        return (endDate - startDate).Days + 1;
    }

    private static string BuildStatementMonth(
        string? periodEnd)
    {
        if (string.IsNullOrWhiteSpace(periodEnd))
        {
            return "MM/YY";
        }

        if (DateTime.TryParseExact(
                periodEnd,
                "MM/dd/yy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var endDate))
        {
            return endDate.ToString(
                "MM/yy",
                CultureInfo.InvariantCulture);
        }

        return "MM/YY";
    }

    private static string FormatVolume(
        decimal value)
    {
        if (value == decimal.Truncate(value))
        {
            return value.ToString(
                "#,0",
                CultureInfo.InvariantCulture);
        }

        return value
            .ToString(
                "#,0.###",
                CultureInfo.InvariantCulture)
            .TrimEnd('0')
            .TrimEnd('.');
    }

    private static string FormatPrice(
        decimal value)
    {
        return value.ToString(
            "#,0.0000",
            CultureInfo.InvariantCulture);
    }

    private static string FormatMoney(
        decimal value)
    {
        return value.ToString(
            "$#,0.00;-$#,0.00",
            CultureInfo.InvariantCulture);
    }

    private static decimal RoundMoney(
        decimal value)
    {
        return decimal.Round(
            value,
            2,
            MidpointRounding.AwayFromZero);
    }

    private sealed class AggregatedRowState
    {
        public string Category { get; set; } = "";

        public string LineItem { get; set; } = "";

        public decimal Volume { get; set; }

        public decimal UnitPrice { get; set; }

        public bool HasVolume { get; set; }

        public bool HasUnitPrice { get; set; }

        public decimal Charge { get; set; }
    }
}
