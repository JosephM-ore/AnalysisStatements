using System.Text.RegularExpressions;
using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Services.Parsers;

public static class StatementMetadataParser
{
    public static StatementMetadata Parse(
        string text,
        string fileName)
    {
        var metadata = new StatementMetadata();

        metadata.AccountId =
            ExtractAccountId(text, fileName);

        metadata.BusinessName =
            ExtractBusinessName(text);

        ExtractPeriod(text, metadata);

        return metadata;
    }

    private static string ExtractAccountId(
        string text,
        string fileName)
    {
        var match = Regex.Match(
            text,
            @"Account:\s*(\d+)",
            RegexOptions.IgnoreCase);

        if (match.Success)
        {
            return match.Groups[1].Value;
        }

        var fileDigits =
            Regex.Match(fileName, @"(\d+)");

        return fileDigits.Success
            ? fileDigits.Groups[1].Value
            : fileName;
    }

    private static string? ExtractBusinessName(
        string text)
    {
        var match = Regex.Match(
            text,
            @"^(.*?)Statement Date:",
            RegexOptions.Singleline);

        if (!match.Success)
        {
            return null;
        }

        var value = match.Groups[1].Value;

        value = value.Replace("\n", " ");
        value = Regex.Replace(value, @"\s+", " ");

        return value.Trim();
    }

    private static void ExtractPeriod(
        string text,
        StatementMetadata metadata)
    {
        var match = Regex.Match(
            text,
            @"FOR THE PERIOD\s+(\d{2}/\d{2}/\d{2})\s+THROUGH\s+(\d{2}/\d{2}/\d{2})",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            return;
        }

        metadata.PeriodStart =
            match.Groups[1].Value;

        metadata.PeriodEnd =
            match.Groups[2].Value;

        if (DateTime.TryParse(
                metadata.PeriodStart,
                out var start)
            &&
            DateTime.TryParse(
                metadata.PeriodEnd,
                out var end))
        {
            metadata.PeriodDays =
                (end - start).Days + 1;
        }
    }
}