namespace FamilyRollup.Web.Models.Relationship;

public sealed class RelationshipComparisonRow
{
    public string Metric { get; set; } = "";

    public decimal ChildValue { get; set; }

    public decimal ParentValue { get; set; }

    public decimal Difference { get; set; }
}
