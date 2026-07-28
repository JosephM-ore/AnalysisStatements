namespace FamilyRollup.Web.Models.Relationship;

public class NetEarnings
{
    public decimal CurrentPeriodCredit { get; set; }

    public decimal CurrentPeriodAnalyzedCharges { get; set; }

    public decimal AnalyzedChargesDueAfterCredit { get; set; }

    public decimal TotalFeesNowDue { get; set; }
}
