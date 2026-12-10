// WebLink.cs
namespace RedlineGarage.Core.Models;

public class WebLink
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string Category { get; set; } = "Parts";   // Parts / Forum / Manual / Reference
    public int SortOrder { get; set; }
}