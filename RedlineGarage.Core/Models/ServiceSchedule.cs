// ServiceSchedule.cs  — powers the v0.4 dashboard
namespace RedlineGarage.Core.Models;

public class ServiceSchedule
{
    public int Id { get; set; }
    public int MotorcycleId { get; set; }
    public string TaskName { get; set; } = "";   // must match log TaskName
    public int? IntervalDistance { get; set; }   // e.g. 4000 (mi/km); null = N/A
    public int? IntervalMonths { get; set; }     // e.g. 12; null = N/A
}