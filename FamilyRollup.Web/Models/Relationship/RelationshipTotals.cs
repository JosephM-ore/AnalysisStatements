namespace FamilyRollup.Web.Models.Relationship;

public class RelationshipTotals
{
    public decimal TotalAverageDailyBookBalance { get; set; }

    public decimal TotalAverageDailyCollectedBalance { get; set; }

    public decimal TotalEarningsCredit { get; set; }

    public decimal TotalAnalyzedCharges { get; set; }

    public decimal TotalFeesPassedToParent { get; set; }

    public decimal RelationshipCurrentPeriodCredit { get; set; }

    public decimal RelationshipAnalyzedCharges { get; set; }

    public decimal RelationshipFeesDueAfterCredit { get; set; }
}
