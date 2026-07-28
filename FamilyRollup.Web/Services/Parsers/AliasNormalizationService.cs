using System.Text.RegularExpressions;
using FamilyRollup.Web.Models.Core;

namespace FamilyRollup.Web.Services.Parsers;

public static class AliasNormalizationService
{
    public static string ApplyAlias(
        string label,
        AliasConfiguration configuration)
    {
        var normalizedLabel = NormalizeForComparison(label);

        foreach (var aliasEntry in configuration.Aliases)
        {
            var canonicalName = aliasEntry.Key;
            var variants = aliasEntry.Value;

            foreach (var variant in variants)
            {
                var normalizedVariant =
                    NormalizeForComparison(variant);

                if (!string.IsNullOrWhiteSpace(normalizedVariant) &&
                    normalizedLabel.Contains(
                        normalizedVariant,
                        StringComparison.Ordinal))
                {
                    return canonicalName;
                }
            }
        }

        return ParserUtilities.NormalizeWhitespace(label);
    }

    public static bool LooksLikeNoise(
        string label,
        AliasConfiguration configuration)
    {
        if (label.Length < 3)
        {
            return true;
        }

        if (Regex.IsMatch(label, @"^[\d/\-. ]+$"))
        {
            return true;
        }

        return configuration.IgnoreTerms.Any(
            term => label.Contains(
                term,
                StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeForComparison(string value)
    {
        var normalized = Regex.Replace(
            value.ToLowerInvariant(),
            @"[^a-z0-9 ]",
            " ");

        return ParserUtilities.NormalizeWhitespace(normalized);
    }
}
