namespace FamilyRollup.Web.Models.Relationship;

public class BalanceRequirements
{
    public decimal? AverageDailyBookBalance { get; set; }

    public decimal? LessAverageDailyFloat { get; set; }

    public decimal? AverageDailyCollectedBalance { get; set; }

    public decimal? DdaBalanceReserve { get; set; }

    public decimal? BalanceToSupportServices { get; set; }

    public decimal? ServiceBalanceRequired { get; set; }
}
