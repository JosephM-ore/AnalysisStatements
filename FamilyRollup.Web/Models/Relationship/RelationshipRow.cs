namespace FamilyRollup.Web.Models.Relationship;

public class RelationshipRow
{
    public string AccountId { get; set; } = "";

    public decimal AverageLedgerBalance { get; set; }

    public decimal AverageAvailableBalance { get; set; }

    public decimal EarnedCredit { get; set; }

    public decimal ActivityCharge { get; set; }

    public decimal AnalysisPosition { get; set; }

    public string TooltipAverageLedgerBalance { get; set; } = "";

    public string TooltipAverageAvailableBalance { get; set; } = "";

    public string TooltipEarnedCredit { get; set; } = "";

    public string TooltipActivityCharge { get; set; } = "";

    public string TooltipAnalysisPosition { get; set; } = "";
}
