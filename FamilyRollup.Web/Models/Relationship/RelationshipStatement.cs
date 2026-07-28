namespace FamilyRollup.Web.Models.Relationship;

public class RelationshipStatement
{
    public string BusinessName { get; set; } = "";

    public string SourceBusinessName { get; set; } = "";

    public string BusinessAddress { get; set; } = "";

    public List<string> BusinessAddressLines { get; set; } =
        new();

    public string ContactName { get; set; } = "";

    public string ContactPhone { get; set; } = "";

    public string? ParentAccountId { get; set; }

    public string? PeriodStart { get; set; }

    public string? PeriodEnd { get; set; }

    public int PeriodDays { get; set; }

    public string StatementMonth { get; set; } = "MM/YY";

    public decimal RelationshipCreditRatePercent { get; set; }

    public decimal RelationshipReservePercent { get; set; }

    public BalanceRequirements BalanceRequirements { get; set; } =
        new();

    public AccountHistoryTotals AccountHistoryTotals { get; set; } =
        new();

    public NetEarnings NetEarnings { get; set; } =
        new();

    public List<RelationshipRow> AccountSummaryRows { get; set; } =
        new();

    public List<ServiceDetailGroup> ServiceDetailGroups { get; set; } =
        new();

    public decimal ServiceDetailTotalActivityCharges { get; set; }

    public decimal ServiceSummaryTotalServiceFeeSavingsDueToSpecial
    {
        get;
        set;
    }

    public decimal TotalFeesPassedToParent { get; set; }

    public decimal TotalSubsidiaryAnalyzedCharges { get; set; }

    public decimal TotalSubsidiaryEarnedCredit { get; set; }

    public RelationshipMathChecks MathChecks { get; set; } =
        new();

    public Dictionary<string, string> LineItemBreakdowns { get; set; } =
        new(StringComparer.Ordinal);

    public Dictionary<string, string> ServiceDetailTooltips { get; set; } =
        new(StringComparer.Ordinal);

    public Dictionary<string, string> SummaryTooltips { get; set; } =
        new(StringComparer.Ordinal);
}
