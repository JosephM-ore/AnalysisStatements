using System.Globalization;
using System.Text.RegularExpressions;
using FamilyRollup.Web.Models.Relationship;

namespace FamilyRollup.Web.Services.Parsers;

public static class BalanceRequirementsParser
{
    public static BalanceRequirements Parse(string section)
    {
        return new BalanceRequirements
        {
            AverageDailyBookBalance = ExtractMoney(
                section,
                @"Average Daily Book Balance\s*([0-9,]+\.[0-9]{2})"),

            LessAverageDailyFloat = ExtractMoney(
                section,
                @"Less Average Daily Float\s*([0-9,]+\.[0-9]{2})"),

            AverageDailyCollectedBalance = ExtractMoney(
                section,
                @"Average Daily Collected Balance\s*([0-9,]+\.[0-9]{2})"),

            DdaBalanceReserve = ExtractMoney(
                section,
                @"Less DDA Balance Reserve\s*Requirement\s*\(\s*[0-9]+(?:\.[0-9]+)?\s*([0-9,]+\.[0-9]{2})"),

            BalanceToSupportServices = ExtractMoney(
                section,
                @"Balance to Support Services\s*([0-9,]+\.[0-9]{2})")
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
