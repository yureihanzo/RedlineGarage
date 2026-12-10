// DiagramCallout.cs

namespace RedlineGarage.Core.Models;

public class DiagramCallout
{
    public int Id { get; set; }
    public int MotorcycleId { get; set; }
    public int SpecEntryId { get; set; }     // the live spec value being pointed at
    public double X { get; set; }            // 0–100 percent across the image
    public double Y { get; set; }            // 0–100 percent down the image
    public string Direction { get; set; } = "Right";  // label placement: Right/Left/Top/Bottom

    public SpecEntry SpecEntry { get; set; } = null!;
}