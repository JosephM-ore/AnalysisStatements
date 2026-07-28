using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Models.Relationship;

public class AnalysisResult
{
    public List<Statement> Accounts { get; set; } = new();

    public Dictionary<string, decimal> Rollup { get; set; } =
        new(StringComparer.Ordinal);

    public decimal GrandTotal { get; set; }

    public int AccountCount { get; set; }

    public List<RelationshipRow> RelationshipRows { get; set; } =
        new();

    public RelationshipTotals RelationshipTotals { get; set; } =
        new();

    public RelationshipStatement RelationshipStatement { get; set; } =
        new();
}
