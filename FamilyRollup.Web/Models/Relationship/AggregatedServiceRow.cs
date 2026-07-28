namespace FamilyRollup.Web.Models.Relationship;

public class AggregatedServiceRow
{
    public string Category { get; set; } = "";

    public string LineItem { get; set; } = "";

    public decimal Volume { get; set; }

    public string VolumeDisplay { get; set; } = "";

    public decimal UnitPrice { get; set; }

    public string UnitPriceDisplay { get; set; } = "";

    public bool HasVolume { get; set; }

    public bool HasUnitPrice { get; set; }

    public decimal Charge { get; set; }
}
