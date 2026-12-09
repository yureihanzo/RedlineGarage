// Motorcycle.cs
namespace RedlineGarage.Core.Models;

public class Motorcycle
{
    public int Id { get; set; }
    public string Nickname { get; set; } = "";
    public string Make { get; set; } = "";
    public string Model { get; set; } = "";
    public int? Year { get; set; }
    public string? Vin { get; set; }
    public int? Odometer { get; set; }
    public string OdometerUnit { get; set; } = "mi";
    public DateTime? PurchaseDate { get; set; }
    public string? PhotoPath { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;

}
