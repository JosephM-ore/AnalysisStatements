using System.Globalization;
using System.Text.RegularExpressions;

namespace FamilyRollup.Web.Services;

public static class ParserUtilities
{
    private static readonly Regex WhitespaceRegex =
        new(@"\s+", RegexOptions.Compiled);

    public static string NormalizeWhitespace(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        return WhitespaceRegex.Replace(text, " ").Trim();
    }

    public static decimal ToAmount(string token)
    {
        var cleaned = NormalizeWhitespace(token)
            .ToUpperInvariant()
            .Replace("$", "")
            .Replace(",", "");

        if (string.IsNullOrWhiteSpace(cleaned))
        {
            throw new ArgumentException("Empty amount token");
        }

        decimal sign = 1m;

        if (cleaned.EndsWith("CR"))
        {
            sign *= -1m;
            cleaned = cleaned[..^2].Trim();
        }
        else if (cleaned.EndsWith("DR"))
        {
            cleaned = cleaned[..^2].Trim();
        }

        if (cleaned.EndsWith("-"))
        {
            sign *= -1m;
            cleaned = cleaned[..^1].Trim();
        }

        if (cleaned.StartsWith("-"))
        {
            sign *= -1m;
            cleaned = cleaned[1..].Trim();
        }
        else if (cleaned.StartsWith("+"))
        {
            cleaned = cleaned[1..].Trim();
        }

        if (cleaned.StartsWith("(") &&
            cleaned.EndsWith(")"))
        {
            sign *= -1m;
            cleaned = cleaned[1..^1].Trim();
        }

        if (!Regex.IsMatch(cleaned, @"^\d+\.\d{2,4}$"))
        {
            throw new ArgumentException(
                $"Invalid amount token: {token}");
        }

        return sign *
               decimal.Parse(
                   cleaned,
                   CultureInfo.InvariantCulture);
    }

    public static decimal? TryToAmount(string token)
    {
        try
        {
            return ToAmount(token);
        }
        catch
        {
            return null;
        }
    }

    public static decimal ToNumber(string token)
    {
        var cleaned = NormalizeWhitespace(token)
            .Replace(",", "");

        if (!Regex.IsMatch(cleaned, @"^[+-]?\d+(\.\d+)?$"))
        {
            throw new ArgumentException(
                $"Invalid number token: {token}");
        }

        return decimal.Parse(
            cleaned,
            CultureInfo.InvariantCulture);
    }

    public static decimal? TryToNumber(string token)
    {
        try
        {
            return ToNumber(token);
        }
        catch
        {
            return null;
        }
    }
}