namespace FamilyRollup.Web.Models.Statements;

public class StatementMetrics
{
    public decimal? CreditRatePercent { get; set; }

    public decimal? CurrentPeriodCredit { get; set; }

    public decimal? CurrentPeriodAnalyzedCharges { get; set; }

    public decimal? AnalyzedChargesDueAfterCredit { get; set; }

    public decimal? FeesPassedToParent { get; set; }

    public decimal? TotalFeesNowDue { get; set; }

    public decimal? AverageDailyBookBalance { get; set; }

    public decimal? LessAverageDailyFloat { get; set; }

    public decimal? AverageDailyCollectedBalance { get; set; }

    public decimal? DdaBalanceReserve { get; set; }

    public decimal? BalanceToSupportServices { get; set; }

    public decimal? ServiceBalanceRequired { get; set; }

    public decimal? TotalServiceFeeSavingsDueToSpecial { get; set; }
}