using System.Globalization;
using System.Text.RegularExpressions;
using FamilyRollup.Web.Models.Relationship;

namespace FamilyRollup.Web.Services.Parsers;

public static class AccountHistoryParser
{
    private static readonly Regex CurrentPeriodRowRegex = new(
        @"^\s*\d{2}/(?:\d{2}|\d{4})\s+" +
        @"(\(?[0-9,]+(?:\.[0-9]+)?\)?)\s+" +
        @"(\(?[0-9,]+(?:\.[0-9]+)?\)?)\s+" +
        @"(\(?[0-9,]+(?:\.[0-9]+)?\)?)\s+" +
        @"(\(?[0-9,]+(?:\.[0-9]+)?\)?)",
        RegexOptions.Multiline |
        RegexOptions.IgnoreCase |
        RegexOptions.Compiled);

    public static AccountHistoryTotals Parse(string section)
    {
        if (string.IsNullOrWhiteSpace(section))
        {
            return new AccountHistoryTotals();
        }

        var match = CurrentPeriodRowRegex.Match(section);

        if (!match.Success)
        {
            return new AccountHistoryTotals();
        }

        return new AccountHistoryTotals
        {
            AverageLedgerBalance = ParseAmount(match.Groups[1].Value),
            BalanceSupportingServices = ParseAmount(match.Groups[2].Value),
            ServiceBalanceRequired = ParseAmount(match.Groups[3].Value),
            ExcessDeficitBalance = ParseAmount(match.Groups[4].Value)
        };
    }

    private static decimal? ParseAmount(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var cleaned = token.Trim();
        var isNegative =
            cleaned.StartsWith("(") &&
            cleaned.EndsWith(")");

        cleaned = cleaned
            .Replace(",", "")
            .Replace("(", "")
            .Replace(")", "");

        if (!decimal.TryParse(
                cleaned,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var result))
        {
            return null;
        }

        return isNegative ? -result : result;
    }
}
