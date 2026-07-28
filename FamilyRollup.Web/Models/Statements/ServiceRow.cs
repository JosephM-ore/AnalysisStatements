namespace FamilyRollup.Web.Models.Statements;

public class ServiceRow
{
    public string Category { get; set; } = "";

    public string LineItem { get; set; } = "";

    public string SourceLabel { get; set; } = "";

    public decimal Volume { get; set; }

    public string VolumeRaw { get; set; } = "";

    public decimal UnitPrice { get; set; }

    public string UnitPriceRaw { get; set; } = "";

    public bool HasVolume { get; set; }

    public bool HasUnitPrice { get; set; }

    public decimal Charge { get; set; }
}