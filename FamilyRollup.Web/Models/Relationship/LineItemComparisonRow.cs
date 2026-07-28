namespace FamilyRollup.Web.Models.Relationship;

public sealed class LineItemComparisonRow
{
    public string LineItem { get; set; } = "";

    public decimal ChildRollup { get; set; }

    public decimal ParentStatement { get; set; }

    public decimal Difference { get; set; }
}
