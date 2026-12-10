// StorageLocation.cs
namespace RedlineGarage.Core.Models;

public class StorageLocation
{
    public int Id { get; set; }
    public string Cabinet { get; set; } = "";   // "Ducati cabinet"
    public string? Shelf { get; set; }          // "3"
    public string? Box { get; set; }            // "1"
    public string? Bin { get; set; }            // "3"

    // breadcrumb, e.g. "Ducati cabinet › shelf 3 › box 1 › bin 3"
    public string Breadcrumb =>
        string.Join(" › ", new[] { Cabinet, Shelf is null ? null : $"shelf {Shelf}",
                                    Box is null ? null : $"box {Box}",
                                    Bin is null ? null : $"bin {Bin}" }
                                  .Where(s => !string.IsNullOrWhiteSpace(s)));
}
