// Project.cs
namespace RedlineGarage.Core.Models;

public class Project
{
    public int Id { get; set; }
    public int MotorcycleId { get; set; }
    public string Title { get; set; } = "";
    public ProjectStatus Status { get; set; } = ProjectStatus.Planned;
    public DateTime? StartedDate { get; set; }
    public DateTime? TargetDate { get; set; }
    public decimal? Budget { get; set; }
    public string? Notes { get; set; }

    public Motorcycle Motorcycle { get; set; } = null!;
    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
    public ICollection<PartUsage> Usages { get; set; } = new List<PartUsage>();
}

public enum ProjectStatus { Planned, InProgress, OnHold, Done }