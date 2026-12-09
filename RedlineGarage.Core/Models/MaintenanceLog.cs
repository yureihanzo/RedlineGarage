// MaintenanceLog.cs
namespace RedlineGarage.Core.Models;

public class MaintenanceLog
{
    public int Id { get; set; }
    public int MotorcycleId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public int? Odometer { get; set; }          // reading at time of service
    public string TaskName { get; set; } = "";  // "Oil change", "Valve check"
    public string? Description { get; set; }
    public decimal? Cost { get; set; }
    public decimal? HoursSpent { get; set; }
    public string? Notes { get; set; }

    public string WorkPerformedBy { get; set; } = "Self";  // "Self" or "Shop"
    public int? ShopId { get; set; }          // set when WorkPerformedBy = "Shop"
}