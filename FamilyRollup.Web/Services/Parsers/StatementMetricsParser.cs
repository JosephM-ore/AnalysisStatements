using System.Text.RegularExpressions;
using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Services.Parsers;

public static class StatementMetricsParser
{
    public static StatementMetrics Parse(string text)
    {
        return new StatementMetrics
        {
           CurrentPeriodCredit =
                ExtractMoney(
                    text,
                    @"Current Period Credit.*?\)\s*([0-9,]+\.[0-9]{2})"),

            CurrentPeriodAnalyzedCharges =
                ExtractMoney(
                    text,
                    @"Current Period Analyzed Charges([0-9,]+\.[0-9]{2})"),

            FeesPassedToParent =
                ExtractMoney(
                    text,
                    @"Fees Passed to the Parent Account([0-9,]+\.[0-9]{2})"),

            AverageDailyBookBalance =
                ExtractMoney(
                    text,
                    @"Average Daily Book Balance([0-9,]+\.[0-9]{2})"),

            AverageDailyCollectedBalance =
                ExtractMoney(
                    text,
                    @"Average Daily Collected Balance([0-9,]+\.[0-9]{2})"),

            BalanceToSupportServices =
                ExtractMoney(
                    text,
                    @"Balance to Support Services([0-9,]+\.[0-9]{2})")
        };
    }

    private static decimal? ExtractMoney(
        string text,
        string pattern)
    {
        var match =
            Regex.Match(
                text,
                pattern,
                RegexOptions.Singleline |
                RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            return null;
        }

        var value =
            match.Groups[1]
                .Value
                .Replace(",", "");

        if (decimal.TryParse(
            value,
            out var result))
        {
            return result;
        }

        return null;
    }
}