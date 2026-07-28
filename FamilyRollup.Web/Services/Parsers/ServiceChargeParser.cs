using System.Globalization;
using System.Text.RegularExpressions;
using FamilyRollup.Web.Models.Core;
using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Services.Parsers;

public static class ServiceChargeParser
{
    private static readonly HashSet<string> HeaderLines =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "SERVICE CHARGE DETAIL",
            "UNIT",
            "SERVICE",
            "UNIT SERVICE",
            "MONTHLY SERVICE CHARGES",
            "VOLUME",
            "PRICE",
            "CHARGE",
            "MONTHLY SERVICE CHARGES VOLUME PRICE CHARGE"
        };

    private static readonly Regex ThreeValueRowRegex = new(
        @"^(?<label>.+?)\s+" +
        @"(?<volume>[+-]?\d[\d,]*(?:\.\d+)?)\s+" +
        @"(?<unitPrice>[+-]?\d[\d,]*(?:\.\d+)?)\s+" +
        @"(?<charge>\(?[+-]?\$?\d[\d,]*(?:\.\d+)?\)?-?(?:CR|DR)?)$",
        RegexOptions.IgnoreCase |
        RegexOptions.Compiled);

    private static readonly Regex TwoValueRowRegex = new(
        @"^(?<label>.+?)\s+" +
        @"(?<volume>[+-]?\d[\d,]*(?:\.\d+)?)\s+" +
        @"(?<charge>\(?[+-]?\$?\d[\d,]*(?:\.\d+)?\)?-?(?:CR|DR)?)$",
        RegexOptions.IgnoreCase |
        RegexOptions.Compiled);

    private static readonly Regex ChargeOnlyRowRegex = new(
        @"^(?<label>.+?)\s+" +
        @"(?<charge>\(?[+-]?\$?\d[\d,]*(?:\.\d+)?\)?-?(?:CR|DR)?)$",
        RegexOptions.IgnoreCase |
        RegexOptions.Compiled);

    public static List<ServiceRow> Parse(
        string section,
        AliasConfiguration aliasConfiguration)
    {
        ArgumentNullException.ThrowIfNull(
            aliasConfiguration);

        var rows = new List<ServiceRow>();

        if (string.IsNullOrWhiteSpace(section))
        {
            return rows;
        }

        var currentCategory = "Account Services";

        var lines = section.Split(
            '\n',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries);

        foreach (var rawLine in lines)
        {
            var line =
                ParserUtilities.NormalizeWhitespace(
                    rawLine);

            if (string.IsNullOrWhiteSpace(line) ||
                HeaderLines.Contains(line))
            {
                continue;
            }

            if (line.StartsWith(
                    "Subtotal ",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (line.Contains(
                    "#Error",
                    StringComparison.OrdinalIgnoreCase))
            {
                currentCategory =
                    CleanCategory(line);

                continue;
            }

            if (TryParseThreeValueRow(
                    line,
                    currentCategory,
                    aliasConfiguration,
                    out var threeValueRow))
            {
                rows.Add(threeValueRow);
                continue;
            }

            if (TryParseTwoValueRow(
                    line,
                    currentCategory,
                    aliasConfiguration,
                    out var twoValueRow))
            {
                rows.Add(twoValueRow);
                continue;
            }

            if (TryParseChargeOnlyRow(
                    line,
                    currentCategory,
                    aliasConfiguration,
                    out var chargeOnlyRow))
            {
                rows.Add(chargeOnlyRow);
            }
        }

        return rows;
    }

    private static string CleanCategory(
        string line)
    {
        var cleaned = Regex.Replace(
            line,
            @"#Error",
            "",
            RegexOptions.IgnoreCase);

        return ParserUtilities.NormalizeWhitespace(
            cleaned);
    }

    private static bool TryParseThreeValueRow(
        string line,
        string category,
        AliasConfiguration aliasConfiguration,
        out ServiceRow row)
    {
        row = new ServiceRow();

        var match =
            ThreeValueRowRegex.Match(line);

        if (!match.Success)
        {
            return false;
        }

        var volumeRaw =
            match.Groups["volume"].Value;

        var unitPriceRaw =
            match.Groups["unitPrice"].Value;

        var chargeRaw =
            match.Groups["charge"].Value;

        var volume =
            ParseNumber(volumeRaw);

        var unitPrice =
            ParseNumber(unitPriceRaw);

        var charge =
            ParseAmount(chargeRaw);

        if (volume is null ||
            unitPrice is null ||
            charge is null)
        {
            return false;
        }

        var sourceLabel =
            match.Groups["label"].Value.Trim();

        if (AliasNormalizationService.LooksLikeNoise(
                sourceLabel,
                aliasConfiguration))
        {
            return false;
        }

        var canonicalLabel =
            AliasNormalizationService.ApplyAlias(
                sourceLabel,
                aliasConfiguration);

        row = new ServiceRow
        {
            Category = category,
            LineItem = canonicalLabel,
            SourceLabel = sourceLabel,
            Volume = volume.Value,
            VolumeRaw = volumeRaw,
            UnitPrice = unitPrice.Value,
            UnitPriceRaw = unitPriceRaw,
            HasVolume = true,
            HasUnitPrice = true,
            Charge = decimal.Round(
                charge.Value,
                2,
                MidpointRounding.AwayFromZero)
        };

        return true;
    }

    private static bool TryParseTwoValueRow(
        string line,
        string category,
        AliasConfiguration aliasConfiguration,
        out ServiceRow row)
    {
        row = new ServiceRow();

        var match =
            TwoValueRowRegex.Match(line);

        if (!match.Success)
        {
            return false;
        }

        var volumeRaw =
            match.Groups["volume"].Value;

        var chargeRaw =
            match.Groups["charge"].Value;

        var volume =
            ParseNumber(volumeRaw);

        var charge =
            ParseAmount(chargeRaw);

        if (volume is null ||
            charge is null)
        {
            return false;
        }

        var sourceLabel =
            match.Groups["label"].Value.Trim();

        if (AliasNormalizationService.LooksLikeNoise(
                sourceLabel,
                aliasConfiguration))
        {
            return false;
        }

        var canonicalLabel =
            AliasNormalizationService.ApplyAlias(
                sourceLabel,
                aliasConfiguration);

        row = new ServiceRow
        {
            Category = category,
            LineItem = canonicalLabel,
            SourceLabel = sourceLabel,
            Volume = volume.Value,
            VolumeRaw = volumeRaw,
            UnitPrice = 0m,
            UnitPriceRaw = "",
            HasVolume = true,
            HasUnitPrice = false,
            Charge = decimal.Round(
                charge.Value,
                2,
                MidpointRounding.AwayFromZero)
        };

        return true;
    }

    private static bool TryParseChargeOnlyRow(
        string line,
        string category,
        AliasConfiguration aliasConfiguration,
        out ServiceRow row)
    {
        row = new ServiceRow();

        var match =
            ChargeOnlyRowRegex.Match(line);

        if (!match.Success)
        {
            return false;
        }

        var chargeRaw =
            match.Groups["charge"].Value;

        var charge =
            ParseAmount(chargeRaw);

        if (charge is null)
        {
            return false;
        }

        var sourceLabel =
            match.Groups["label"].Value.Trim();

        if (AliasNormalizationService.LooksLikeNoise(
                sourceLabel,
                aliasConfiguration))
        {
            return false;
        }

        var canonicalLabel =
            AliasNormalizationService.ApplyAlias(
                sourceLabel,
                aliasConfiguration);

        row = new ServiceRow
        {
            Category = category,
            LineItem = canonicalLabel,
            SourceLabel = sourceLabel,
            Volume = 0m,
            VolumeRaw = "",
            UnitPrice = 0m,
            UnitPriceRaw = "",
            HasVolume = false,
            HasUnitPrice = false,
            Charge = decimal.Round(
                charge.Value,
                2,
                MidpointRounding.AwayFromZero)
        };

        return true;
    }

    private static decimal? ParseNumber(
        string token)
    {
        var cleaned =
            token.Replace(",", "");

        return decimal.TryParse(
            cleaned,
            NumberStyles.Number |
            NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out var value)
            ? value
            : null;
    }

    private static decimal? ParseAmount(
        string token)
    {
        var cleaned = token
            .Trim()
            .ToUpperInvariant()
            .Replace("$", "")
            .Replace(",", "");

        var multiplier = 1m;

        if (cleaned.EndsWith("CR"))
        {
            multiplier *= -1m;
            cleaned = cleaned[..^2].Trim();
        }
        else if (cleaned.EndsWith("DR"))
        {
            cleaned = cleaned[..^2].Trim();
        }

        if (cleaned.EndsWith("-"))
        {
            multiplier *= -1m;
            cleaned = cleaned[..^1].Trim();
        }

        if (cleaned.StartsWith("(") &&
            cleaned.EndsWith(")"))
        {
            multiplier *= -1m;
            cleaned = cleaned[1..^1].Trim();
        }

        if (!decimal.TryParse(
                cleaned,
                NumberStyles.Number |
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var value))
        {
            return null;
        }

        return multiplier * value;
    }
}
