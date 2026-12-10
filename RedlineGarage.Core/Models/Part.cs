// Part.cs
namespace RedlineGarage.Core.Models;

public class Part
{
    public int Id { get; set; }
    public string PartNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";        // Brake, Electrical, Engine...
    public int QuantityOnHand { get; set; }
    public int MinimumQuantity { get; set; }          // below this = LOW warning
    public decimal? UnitCost { get; set; }
    public int? LocationId { get; set; }              // where it lives

    public StorageLocation? Location { get; set; }    // EF navigations
    public ICollection<PartUsage> Usages { get; set; } = new List<PartUsage>();
    public bool IsLowStock => QuantityOnHand < MinimumQuantity;
}