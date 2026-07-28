using System.Text.RegularExpressions;
using FamilyRollup.Web.Models.Relationship;

namespace FamilyRollup.Web.Services.Parsers;

public static class BalanceRequirementsParser
{
    public static BalanceRequirements Parse(
        string section)
    {
        return new BalanceRequirements
        {
            AverageDailyBookBalance =
                ExtractMoney(
                    section,
                    @"Average Daily Book Balance([0-9,]+\.[0-9]{2})"),

            LessAverageDailyFloat =
                ExtractMoney(
                    section,
                    @"Less Average Daily Float([0-9,]+\.[0-9]{2})"),

            AverageDailyCollectedBalance =
                ExtractMoney(
                    section,
                    @"Average Daily Collected Balance([0-9,]+\.[0-9]{2})"),

            DdaBalanceReserve =
                ExtractReserveAmount(section),

            BalanceToSupportServices =
                ExtractMoney(
                    section,
                    @"Balance to Support Services([0-9,]+\.[0-9]{2})")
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
            RegexOptions.Singleline);

        if (!match.Success)
        {
            return null;
        }

        var value =
            match.Groups[1]
                .Value
                .Replace(",", "");

        return decimal.TryParse(
            value,
            out var result)
            ? result
            : null;
    }

    private static decimal? ExtractReserveAmount(
        string text)
    {
        var match = Regex.Match(
            text,
            @"Less DDA Balance Reserve Requirement.*?Balance to Support Services",
            RegexOptions.IgnoreCase |
            RegexOptions.Singleline);

        if (!match.Success)
        {
            return null;
        }

        var amounts = Regex.Matches(
            match.Value,
            @"[0-9,]+\.[0-9]{2}");

        if (amounts.Count == 0)
        {
            return null;
        }

        decimal largest = 0m;

        foreach (Match amount in amounts)
        {
            var value = decimal.Parse(
                amount.Value.Replace(",", ""));

            if (value > largest)
            {
                largest = value;
            }
        }

        return largest;
    }
}