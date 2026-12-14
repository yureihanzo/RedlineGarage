namespace RedlineGarage.Core.Models;

public class PartUsage
{
    public int Id { get; set; }
    public int PartId { get; set; }
    public int? MotorcycleId { get; set; }
    public int? MaintenanceLogId { get; set; }   // set when consumed doing maintenance
    public int? ProjectId { get; set; }         // set when booked against a project (NEW)
    public int QuantityUsed { get; set; }        // negative = removal, positive = restock
    public DateTime DateUsed { get; set; } = DateTime.Today;
    public string? Notes { get; set; }

    public Part Part { get; set; } = null!;
    public Project? Project { get; set; }
    public decimal? UnitCostAtTime { get; set; }   // cost snapshot when the row was written
}