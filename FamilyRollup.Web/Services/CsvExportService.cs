using System.Globalization;
using System.Text;
using FamilyRollup.Web.Interfaces;
using FamilyRollup.Web.Models.Relationship;

namespace FamilyRollup.Web.Services;

public sealed class CsvExportService : ICsvExportService
{
    private static readonly CultureInfo CsvCulture =
        CultureInfo.InvariantCulture;

    public string Export(AnalysisResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var writer = new CsvTextWriter();

        var relationship =
            result.RelationshipStatement;

        var balances =
            relationship.BalanceRequirements;

        var earnings =
            relationship.NetEarnings;

        var accounts =
            result.Accounts.ToList();

        var accountOrder = accounts
            .Select(account => account.AccountId)
            .Where(accountId =>
                !string.IsNullOrWhiteSpace(accountId))
            .ToList();

        writer.WriteRow(
            "Line Item Audit (Human Verification)");

        var lineItemHeader = new List<string>
        {
            "Line Item",
            "Total",
            "Component Sum",
            "Difference",
            "Status"
        };

        lineItemHeader.AddRange(
            accountOrder.Select(
                accountId => $"Acct {accountId}"));

        lineItemHeader.Add("Math");

        writer.WriteRow(lineItemHeader);

        foreach (var rollupItem in result.Rollup
                     .OrderBy(
                         item => item.Key,
                         StringComparer.Ordinal))
        {
            var lineItem = rollupItem.Key;

            var total =
                RoundCsvAmount(rollupItem.Value);

            var componentValues =
                new List<decimal>();

            var componentTerms =
                new List<string>();

            var accountCells =
                new List<string>();

            foreach (var account in accounts)
            {
                var accountAmount =
                    account.Items.TryGetValue(
                        lineItem,
                        out var parsedAmount)
                        ? RoundCsvAmount(parsedAmount)
                        : 0m;

                componentValues.Add(accountAmount);

                accountCells.Add(
                    Math.Abs(accountAmount) >= 0.005m
                        ? FormatCsvAmount(accountAmount)
                        : "");

                if (Math.Abs(accountAmount) >= 0.005m)
                {
                    componentTerms.Add(
                        $"{account.AccountId} " +
                        $"{FormatMoney(accountAmount)}");
                }
            }

            var componentSum =
                RoundCsvAmount(componentValues.Sum());

            var difference =
                RoundCsvAmount(total - componentSum);

            var status =
                Math.Abs(difference) < 0.01m
                    ? "OK"
                    : "CHECK";

            var mathText =
                componentTerms.Count > 0
                    ? string.Join(
                          " + ",
                          componentTerms) +
                      " = " +
                      FormatMoney(componentSum)
                    : "0.00 = " +
                      FormatMoney(componentSum);

            var row = new List<string>
            {
                lineItem,
                FormatCsvAmount(total),
                FormatCsvAmount(componentSum),
                FormatCsvAmount(difference),
                status
            };

            row.AddRange(accountCells);
            row.Add(mathText);

            writer.WriteRow(row);
        }

        writer.WriteRow();

        var balanceToSupport =
            balances.BalanceToSupportServices ?? 0m;

        var serviceBalanceRequired =
            balances.ServiceBalanceRequired ?? 0m;

        var collected =
            balances.AverageDailyCollectedBalance ?? 0m;

        var ddaReserve =
            balances.DdaBalanceReserve ?? 0m;

        var dueAfterCredit =
            earnings.AnalyzedChargesDueAfterCredit;

        writer.WriteRow(
            "Relationship Statement Math");

        writer.WriteRow(
            "Metric",
            "Value",
            "Formula");

        WriteRelationshipRow(
            writer,
            "Average Daily Book Balance",
            balances.AverageDailyBookBalance ?? 0m,
            "Sum of subsidiary Average Daily Book " +
            "Balance values.");

        WriteRelationshipRow(
            writer,
            "Less Average Daily Float",
            balances.LessAverageDailyFloat ?? 0m,
            "Sum of subsidiary Less Average Daily " +
            "Float values.");

        WriteRelationshipRow(
            writer,
            "Average Daily Collected Balance",
            balances.AverageDailyCollectedBalance ?? 0m,
            "Sum of subsidiary Average Daily Collected " +
            "Balance values.");

        WriteRelationshipRow(
            writer,
            "Less DDA Balance Reserve",
            ddaReserve,
            GetSummaryTooltip(
                relationship,
                "dda_balance_reserve"));

        WriteRelationshipRow(
            writer,
            "Balance to Support Services",
            balanceToSupport,
            $"{FormatMoney(collected)} - " +
            $"{FormatMoney(ddaReserve)} = " +
            $"{FormatMoney(balanceToSupport)}");

        WriteRelationshipRow(
            writer,
            "Service Balance Required",
            serviceBalanceRequired,
            GetSummaryTooltip(
                relationship,
                "service_balance_required",
                "Sum of parsed subsidiary values = " +
                FormatMoney(serviceBalanceRequired)));

        WriteRelationshipRow(
            writer,
            "Current Period Credit",
            earnings.CurrentPeriodCredit,
            GetSummaryTooltip(
                relationship,
                "current_period_credit"));

        WriteRelationshipRow(
            writer,
            "Current Period Analyzed Charges",
            earnings.CurrentPeriodAnalyzedCharges,
            GetSummaryTooltip(
                relationship,
                "current_period_analyzed_charges"));

        WriteRelationshipRow(
            writer,
            "Analyzed Charges Due after Credit",
            earnings.AnalyzedChargesDueAfterCredit,
            GetSummaryTooltip(
                relationship,
                "analyzed_charges_due_after_credit"));

        WriteRelationshipRow(
            writer,
            "Total Fees Now Due",
            earnings.TotalFeesNowDue,
            "Matches Analyzed Charges Due after Credit = " +
            FormatMoney(dueAfterCredit));

        WriteRelationshipRow(
            writer,
            "Total Service Fee Savings due to Special",
            relationship
                .ServiceSummaryTotalServiceFeeSavingsDueToSpecial,
            GetSummaryTooltip(
                relationship,
                "total_service_fee_savings_due_to_special"));

        writer.WriteRow();

        writer.WriteRow(
            "Subsidiary Account Inputs");

        writer.WriteRow(
            "Account",
            "Current Period Analyzed Charges",
            "Current Period Credit",
            "Fees Passed To Parent",
            "Service Detail Charges");

        foreach (var account in accounts)
        {
            writer.WriteRow(
                account.AccountId,
                FormatCsvAmount(
                    account.AnalyzedCharges),
                FormatCsvAmount(
                    account.EarningsCredit),
                FormatCsvAmount(
                    account.FeesPassedToParent ?? 0m),
                FormatCsvAmount(
                    account.ServiceDetailTotal));
        }

        return writer.ToString();
    }

    private static void WriteRelationshipRow(
        CsvTextWriter writer,
        string metric,
        decimal amount,
        string formula)
    {
        writer.WriteRow(
            metric,
            FormatCsvAmount(amount),
            formula);
    }

    private static string GetSummaryTooltip(
        RelationshipStatement relationship,
        string key,
        string fallback = "")
    {
        return relationship.SummaryTooltips.TryGetValue(
            key,
            out var tooltip)
            ? tooltip
            : fallback;
    }

    private static decimal RoundCsvAmount(
        decimal value)
    {
        // Python round(value, 2) uses ties-to-even behavior.
        return decimal.Round(
            value,
            2,
            MidpointRounding.ToEven);
    }

    private static string FormatCsvAmount(
        decimal value)
    {
        return value.ToString(
            "0.00",
            CsvCulture);
    }

    private static string FormatMoney(
        decimal value)
    {
        // Python: f"${value:,.2f}"
        // For a negative value, Python emits "$-1.00".
        return "$" + value.ToString(
            "#,0.00;-#,0.00",
            CsvCulture);
    }

    private sealed class CsvTextWriter
    {
        private readonly StringBuilder _output =
            new();

        public void WriteRow(
            params string?[] values)
        {
            WriteRow(
                (IEnumerable<string?>)values);
        }

        public void WriteRow(
            IEnumerable<string?> values)
        {
            ArgumentNullException.ThrowIfNull(values);

            var first = true;

            foreach (var value in values)
            {
                if (!first)
                {
                    _output.Append(',');
                }

                _output.Append(
                    Escape(value ?? ""));

                first = false;
            }

            _output.Append("\r\n");
        }

        public void WriteRow()
        {
            _output.Append("\r\n");
        }

        public override string ToString()
        {
            return _output.ToString();
        }

        private static string Escape(
            string value)
        {
            var requiresQuotes =
                value.Contains(',') ||
                value.Contains('"') ||
                value.Contains('\r') ||
                value.Contains('\n');

            if (!requiresQuotes)
            {
                return value;
            }

            return "\"" +
                   value.Replace(
                       "\"",
                       "\"\"",
                       StringComparison.Ordinal) +
                   "\"";
        }
    }
}
