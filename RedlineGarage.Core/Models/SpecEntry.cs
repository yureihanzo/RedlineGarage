namespace RedlineGarage.Core.Models;

public class SpecEntry
{
    public int Id { get; set; }
    public int MotorcycleId { get; set; }
    public string Category { get; set; } = "";   // "Battery", "Tires", "Spark Plugs"...
    public string Name { get; set; } = "";       // "Front tire size"
    public string Value { get; set; } = "";      // "120/70-ZR17"
}