using FamilyRollup.Web.Models.Relationship;
using FamilyRollup.Web.Models.Statements;

namespace FamilyRollup.Web.Models;

public sealed class AnalysisPageViewModel
{
    public string AppVersion { get; set; } = "v2.16";

    public string AliasJson { get; set; } = "";

    public decimal RelationshipCreditRate { get; set; } = 0.25m;

    public decimal RelationshipReservePercent { get; set; } = 10.0m;

    public string RelationshipBusinessName { get; set; } = "";

    public string RelationshipBusinessAddress { get; set; } = "";

    public string RelationshipContactName { get; set; } = "";

    public string RelationshipContactPhone { get; set; } = "";

    public AnalysisResult? Result { get; set; }

    public Statement? ParentResult { get; set; }

    public List<LineItemComparisonRow> LineItemComparisonRows
    {
        get;
        set;
    } = new();

    public List<RelationshipComparisonRow>
        RelationshipComparisonRows
    {
        get;
        set;
    } = new();

    public string RollupCsv { get; set; } = "";

    public string? Error { get; set; }

    public bool HasResult => Result is not null;
}
