namespace FamilyRollup.Web.Models.Core;

public class AliasConfiguration
{
    public Dictionary<string, List<string>> Aliases { get; set; } = new();

    public List<string> IgnoreTerms { get; set; } = new();
}