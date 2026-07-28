using FamilyRollup.Web.Models.Core;

namespace FamilyRollup.Web.Models.Statements;

public class Statement
{
    public string Filename { get; set; } = "";

    public string AccountId { get; set; } = "";

    public string? BusinessName { get; set; }

    public string? RelationshipParentAccountId { get; set; }

    public StatementType StatementType { get; set; }

    public string? PeriodStart { get; set; }

    public string? PeriodEnd { get; set; }

    public int? PeriodDays { get; set; }

    public Dictionary<string, decimal> Items { get; set; } = new();

    public StatementMetrics Metrics { get; set; } = new();

    public List<ServiceRow> ServiceRows { get; set; } = new();

    public decimal StatementTotal { get; set; }

    public decimal ServiceDetailTotal { get; set; }

    public decimal ServiceDetailReconciliationDelta { get; set; }

    public decimal AnalyzedCharges { get; set; }

    public decimal EarningsCredit { get; set; }

    public decimal AnalyzedChargesDueAfterCredit { get; set; }

    public decimal? FeesPassedToParent { get; set; }

    public decimal? AverageDailyBookBalance { get; set; }

    public decimal? AverageDailyCollectedBalance { get; set; }

    public decimal? LessAverageDailyFloat { get; set; }

    public decimal? ServiceBalanceRequired { get; set; }

    public ServiceBalanceSource ServiceBalanceRequiredSource { get; set; }

    public decimal? AccountHistoryAverageLedgerBalance { get; set; }

    public decimal? AccountHistoryBalanceSupportingServices { get; set; }

    public decimal? AccountHistoryServiceBalanceRequired { get; set; }

    public decimal? AccountHistoryExcessDeficitBalance { get; set; }
}
