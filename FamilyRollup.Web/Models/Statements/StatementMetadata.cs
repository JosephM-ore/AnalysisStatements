using FamilyRollup.Web.Models.Core;

namespace FamilyRollup.Web.Models.Statements;

public class StatementMetadata
{
    public string AccountId { get; set; } = "";

    public string? BusinessName { get; set; }

    public string? RelationshipParentAccountId { get; set; }

    public StatementType StatementType { get; set; }

    public string? PeriodStart { get; set; }

    public string? PeriodEnd { get; set; }

    public int? PeriodDays { get; set; }
}
