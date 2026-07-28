using System.Globalization;
using System.Text.RegularExpressions;
using FamilyRollup.Web.Models.Core;
using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Services.Parsers;

public static class StatementMetadataParser
{
    private static readonly Regex PeriodRegex = new(
        @"FOR THE PERIOD\s+" +
        @"(\d{2}/\d{2}/\d{2})\s+" +
        @"THROUGH\s+" +
        @"(\d{2}/\d{2}/\d{2})",
        RegexOptions.IgnoreCase |
        RegexOptions.Compiled);

    private static readonly Regex ParentAccountRegex = new(
        @"(\d{3,})\s+is the Relationship Parent Account Number",
        RegexOptions.IgnoreCase |
        RegexOptions.Compiled);

    public static StatementMetadata Parse(
        string text,
        string fileName)
    {
        var period = ExtractPeriod(text);

        return new StatementMetadata
        {
            AccountId = ExtractAccountId(text, fileName),
            BusinessName = ExtractBusinessName(text),
            RelationshipParentAccountId =
                ExtractRelationshipParentAccountId(text),
            StatementType = ExtractStatementType(text),
            PeriodStart = period.Start,
            PeriodEnd = period.End,
            PeriodDays = period.Days
        };
    }

    private static string ExtractAccountId(
        string text,
        string fileName)
    {
        var patterns = new[]
        {
            @"account(?: number| #)?[:\s]+([A-Z]?\d{3,})",
            @"acct(?:ount)?[:#\s]+([A-Z]?\d{3,})"
        };

        var snippet = text.Length <= 8000
            ? text
            : text[..8000];

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(
                snippet,
                pattern,
                RegexOptions.IgnoreCase);

            if (match.Success)
            {
                return match.Groups[1].Value;
            }
        }

        var fileMatches = Regex.Matches(
            fileName,
            @"\d{3,}");

        return fileMatches.Count > 0
            ? fileMatches[^1].Value
            : fileName;
    }

    private static string? ExtractBusinessName(string text)
    {
        var stopMarkers = new[]
        {
            "STATEMENT DATE",
            "ACCOUNT:",
            "CONTACT:",
            "PHONE:",
            "SUBSIDIARY ACCOUNT ANALYSIS STATEMENT",
            "FAMILY PARENT ANALYSIS STATEMENT",
            "FOR THE PERIOD"
        };

        var skipMarkers = new[]
        {
            "DEPOSITORY",
            "DEPOSITORY ACCOUNT"
        };

        var candidates = new List<string>();

        var lines = text.Split(
            '\n',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries);

        foreach (var rawLine in lines.Take(80))
        {
            var line = ParserUtilities.NormalizeWhitespace(rawLine);

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var upper = line.ToUpperInvariant();

            if (stopMarkers.Any(marker => upper.Contains(marker)))
            {
                break;
            }

            if (skipMarkers.Any(marker => upper.Contains(marker)))
            {
                continue;
            }

            if (Regex.IsMatch(line, @"\d"))
            {
                continue;
            }

            if (!Regex.IsMatch(line, @"[A-Za-z]"))
            {
                continue;
            }

            candidates.Add(line);

            if (candidates.Count >= 3)
            {
                break;
            }
        }

        return candidates.Count == 0
            ? null
            : ParserUtilities.NormalizeWhitespace(
                string.Join(" ", candidates));
    }

    private static string? ExtractRelationshipParentAccountId(
        string text)
    {
        var match = ParentAccountRegex.Match(text);

        return match.Success
            ? match.Groups[1].Value
            : null;
    }

    private static StatementType ExtractStatementType(
        string text)
    {
        return text.Contains(
            "FAMILY PARENT ANALYSIS STATEMENT",
            StringComparison.OrdinalIgnoreCase)
            ? StatementType.Parent
            : StatementType.Subsidiary;
    }

    private static (
        string? Start,
        string? End,
        int? Days) ExtractPeriod(
            string text)
    {
        var match = PeriodRegex.Match(text);

        if (!match.Success)
        {
            return (null, null, null);
        }

        var startRaw = match.Groups[1].Value;
        var endRaw = match.Groups[2].Value;

        var formats = new[]
        {
            "MM/dd/yy"
        };

        if (!DateTime.TryParseExact(
                startRaw,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var startDate) ||
            !DateTime.TryParseExact(
                endRaw,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var endDate))
        {
            return (startRaw, endRaw, null);
        }

        return (
            startRaw,
            endRaw,
            (endDate - startDate).Days + 1);
    }
}
