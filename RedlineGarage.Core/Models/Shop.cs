// Shop.cs
namespace RedlineGarage.Core.Models;

public class Shop
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? City { get; set; }
    public string? Notes { get; set; }
}