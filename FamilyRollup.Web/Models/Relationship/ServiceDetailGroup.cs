namespace FamilyRollup.Web.Models.Relationship;

public class ServiceDetailGroup
{
    public string Category { get; set; } = "";

    public List<AggregatedServiceRow> Rows { get; set; } = new();

    public decimal Subtotal { get; set; }
}
