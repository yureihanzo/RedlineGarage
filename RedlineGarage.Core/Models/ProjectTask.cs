// ProjectTask.cs
namespace RedlineGarage.Core.Models;

public class ProjectTask
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public string Title { get; set; } = "";
    public bool IsComplete { get; set; }
    public DateTime? DueDate { get; set; }

    public Project Project { get; set; } = null!;
}