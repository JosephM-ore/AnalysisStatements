using System.Globalization;
using System.Text.RegularExpressions;
using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Services.Parsers;

public static class StatementMetricsParser
{
    public static StatementMetrics Parse(string text)
    {
        return new StatementMetrics
        {
            CreditRatePercent = ExtractMoney(
                text,
                @"Current Period Credit\s*\(\s*([0-9]+(?:\.[0-9]+)?)\s*%\)"),

            CurrentPeriodCredit = ExtractMoney(
                text,
                @"Current Period Credit\s*\(\s*[0-9]+(?:\.[0-9]+)?\s*%\)\s*([0-9,]+\.[0-9]{2})"),

            CurrentPeriodAnalyzedCharges = ExtractMoney(
                text,
                @"Current Period Analyzed Charges\s*([0-9,]+\.[0-9]{2})"),

            AnalyzedChargesDueAfterCredit = ExtractMoney(
                text,
                @"Analyzed Charges Due after Credit\s*([0-9,]+\.[0-9]{2})"),

            FeesPassedToParent = ExtractMoney(
                text,
                @"Fees Passed to the Parent Account\s*([0-9,]+\.[0-9]{2})"),

            TotalFeesNowDue = ExtractMoney(
                text,
                @"Total Fees Now Due\s*([0-9,]+\.[0-9]{2})"),

            AverageDailyBookBalance = ExtractMoney(
                text,
                @"Average Daily Book Balance\s*([0-9,]+\.[0-9]{2})"),

            LessAverageDailyFloat = ExtractMoney(
                text,
                @"Less Average Daily Float\s*([0-9,]+\.[0-9]{2})"),

            AverageDailyCollectedBalance = ExtractMoney(
                text,
                @"Average Daily Collected Balance\s*([0-9,]+\.[0-9]{2})"),

            BalanceToSupportServices = ExtractMoney(
                text,
                @"Balance to Support Services\s*([0-9,]+\.[0-9]{2})"),

            TotalServiceFeeSavingsDueToSpecial = ExtractMoney(
                text,
                @"Total Service Fee Savings due to Special\s*([0-9,]+\.[0-9]{2})")
        };
    }

    private static decimal? ExtractMoney(
        string text,
        string pattern)
    {
        var match = Regex.Match(
            text,
            pattern,
            RegexOptions.IgnoreCase |
            RegexOptions.Multiline);

        if (!match.Success || match.Groups.Count < 2)
        {
            return null;
        }

        var cleaned = match.Groups[1]
            .Value
            .Replace(",", "");

        return decimal.TryParse(
            cleaned,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var result)
            ? result
            : null;
    }
}
