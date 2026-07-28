using System.Text.Json.Serialization;

namespace FamilyRollup.Web.Models.Core;

public class AliasConfiguration
{
    [JsonPropertyName("aliases")]
    public Dictionary<string, List<string>> Aliases { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("ignore_terms")]
    public List<string> IgnoreTerms { get; set; } = new();
}
