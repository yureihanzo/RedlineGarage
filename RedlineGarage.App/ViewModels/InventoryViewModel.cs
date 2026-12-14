using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Data;

namespace RedlineGarage.ViewModels;

public class InventoryViewModel : INotifyPropertyChanged
{
    public ObservableCollection<Part> Parts { get; } = new();
    public ObservableCollection<StorageLocation> Locations { get; } = new();

    private Part? _selectedPart;
    public Part? SelectedPart
    {
        get => _selectedPart;
        set { _selectedPart = value; OnPropertyChanged(); }
    }

    private string _adjustQty = "10";
    public string AdjustQty
    {
        get => _adjustQty;
        set { _adjustQty = value; OnPropertyChanged(); }
    }

    private string _statusMessage = "Click a row to edit it, or ＋ NEW PART. RED qty = below minimum.";
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public RelayCommand SaveCommand { get; }         // save edits to selected part
    public RelayCommand NewPartCommand { get; }
    public RelayCommand RestockCommand { get; }
    public RelayCommand ConsumeCommand { get; }      // ad-hoc consumption (no log)
    public RelayCommand RestockQtyCommand { get; }    // bulk restock of typed qty
    public RelayCommand ConsumeQtyCommand { get; }   // bulk consume of typed qty
    public RelayCommand NewLocationCommand { get; }
    public RelayCommand DeletePartCommand { get; }
    public string NewCabinet { get; set; } = "";
    public string NewShelf { get; set; } = "";
    public string NewBox { get; set; } = "";
    public string NewBin { get; set; } = "";

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public InventoryViewModel()
    {
        SaveCommand = new RelayCommand(SavePart);
        NewPartCommand = new RelayCommand(NewPart);
        RestockCommand = new RelayCommand(() => AdjustStock(+1, "restock"));
        ConsumeCommand = new RelayCommand(() => AdjustStock(-1, "consumption"));
        RestockQtyCommand = new RelayCommand(() => AdjustStockQty(+1, "restock"));
        ConsumeQtyCommand = new RelayCommand(() => AdjustStockQty(-1, "consumption"));
        DeletePartCommand = new RelayCommand(DeletePart);
        NewLocationCommand = new RelayCommand(AddLocation);
        Load();
    }

    public void Load()
    {
        // capture the selection BEFORE the churn — grid SelectionChanged can
        // transiently null SelectedPart while ItemsSource rebuilds
        int keepId = SelectedPart?.Id ?? 0;

        Parts.Clear();
        Locations.Clear();
        using var db = new GarageDbContext();
        foreach (var p in db.Parts.Include(p => p.Location)
                                   .OrderBy(p => p.Category).ThenBy(p => p.Name))
            Parts.Add(p);
        foreach (var loc in db.StorageLocations.OrderBy(l => l.Cabinet).ThenBy(l => l.Shelf))
            Locations.Add(loc);

        // re-pick from the FRESH collection (Id 0 = brand-new unsaved part —
        // leave the form alone in that case)
        if (keepId != 0)
        {
            SelectedPart = Parts.FirstOrDefault(p => p.Id == keepId);
            OnPropertyChanged(nameof(SelectedPart));
        }
    }

    private void SavePart()
    {
        if (SelectedPart == null) return;

        // validation — a saved part must be identifiable (your ghost-row bug)
        if (string.IsNullOrWhiteSpace(SelectedPart.PartNumber)
            && string.IsNullOrWhiteSpace(SelectedPart.Name))
        {
            StatusMessage = "PART NUMBER or NAME is required — a part needs at least one.";
            return;
        }
        if (string.IsNullOrWhiteSpace(SelectedPart.Name))
        {
            StatusMessage = "NAME is required — part number alone isn't enough to find it later.";
            return;
        }

        // duplicate part-number guard
        if (!string.IsNullOrWhiteSpace(SelectedPart.PartNumber))
        {
            using (var checkDb = new GarageDbContext())
            {
                bool dup = checkDb.Parts.Any(p =>
                    p.Id != SelectedPart.Id &&
                    p.PartNumber == SelectedPart.PartNumber);
                if (dup)
                {
                    StatusMessage = $"Part number \"{SelectedPart.PartNumber}\" already exists — not saved.";
                    return;
                }
            }
        }

        // sanity: quantity can't go below zero through the form
        if (SelectedPart.QuantityOnHand < 0) SelectedPart.QuantityOnHand = 0;

        bool isNew = SelectedPart.Id == 0;
        int initialQty = SelectedPart.QuantityOnHand;

        using var db = new GarageDbContext();
        if (isNew)
            db.Parts.Add(SelectedPart);
        else
            db.Parts.Update(SelectedPart);
        db.SaveChanges();

        // NEW part with typed initial stock → ledger row ("reconstructible from
        // the ledger" rule) — ONE block, WITH the v1.0.0 snapshot
        if (isNew && initialQty > 0)
        {
            db.PartUsages.Add(new PartUsage
            {
                PartId = SelectedPart.Id,         // real Id — set by the save above
                QuantityUsed = initialQty,
                DateUsed = DateTime.Today,
                UnitCostAtTime = SelectedPart.UnitCost,
                Notes = "initial stock"
            });
            db.SaveChanges();
        }

        // capture display values BEFORE the refresh; Load() is the last act
        string partName = SelectedPart.Name;
        StatusMessage = isNew
            ? $"Saved \"{partName}\"{(initialQty > 0 ? $" (initial stock {initialQty})" : "")}."
            : $"Saved changes to \"{partName}\".";

        Load();
    }

    // DELETE PART — the real logic. The XAML button goes through the view's
    // confirmation dialog first (InventoryView.xaml.cs DeletePart_Click),
    // then calls DeleteSelectedPart. The command path (thin DeletePart below)
    // exists for symmetry with other tabs but only prints a status message.
    public bool DeleteSelectedPart(out string message)
    {
        message = "";
        if (SelectedPart == null || SelectedPart.Id == 0)
        {
            message = "Click a saved part row first — nothing to delete.";
            return false;
        }

        string partName = SelectedPart.Name;
        int partId = SelectedPart.Id;

        using var db = new GarageDbContext();
        var part = db.Parts.Find(partId);
        if (part == null)
        {
            message = "That part no longer exists (already deleted?).";
            return false;
        }

        var usages = db.PartUsages.Where(u => u.PartId == partId).ToList();
        db.PartUsages.RemoveRange(usages);
        db.Parts.Remove(part);
        db.SaveChanges();

        SelectedPart = null;
        OnPropertyChanged(nameof(SelectedPart));
        Load();
        message = $"Deleted \"{partName}\" and {usages.Count} ledger row(s).";
        return true;
    }

    // command target kept thin — the real logic is DeleteSelectedPart
    private void DeletePart()
    {
        if (SelectedPart == null || SelectedPart.Id == 0)
        {
            StatusMessage = "Click a saved part row first — nothing to delete.";
            return;
        }
        StatusMessage = "Deletion is confirmed in the dialog — the command path is view-mediated.";
    }

    private void NewPart()
    {
        SelectedPart = new Part { MinimumQuantity = 1 };
        OnPropertyChanged(nameof(SelectedPart));
    }

    private void AdjustStock(int direction, string kind)
    {
        if (SelectedPart == null) return;
        using var db = new GarageDbContext();
        var part = db.Parts.Find(SelectedPart.Id);
        if (part == null) return;

        part.QuantityOnHand += direction;                 // ±1 per click
        db.PartUsages.Add(new PartUsage
        {
            PartId = part.Id,
            QuantityUsed = direction,
            MotorcycleId = null,                            // ad-hoc: no bike/log
            UnitCostAtTime = part.UnitCost,
            Notes = $"manual {kind}"
        });
        db.SaveChanges();
        Load();
        // re-pick the same part so the form keeps showing it
        SelectedPart = Parts.FirstOrDefault(p => p.Id == part.Id);
        OnPropertyChanged(nameof(SelectedPart));
    }

    // bulk adjustment: typed qty applied in one click, as a signed ledger row
    private void AdjustStockQty(int direction, string kind)
    {
        if (SelectedPart == null) return;
        if (SelectedPart.Id == 0)
        {
            StatusMessage = "Save the part first — adjustments need a part to live on.";
            return;
        }
        if (!int.TryParse(AdjustQty, out int qty) || qty < 1)
        {
            StatusMessage = $"ADJUST QTY \"{AdjustQty}\" isn't a whole number of 1 or more.";
            return;
        }
        if (direction == -1 && qty > SelectedPart.QuantityOnHand)
        {
            StatusMessage = $"Can't consume {qty} — only {SelectedPart.QuantityOnHand} on hand.";
            return;
        }

        using var db = new GarageDbContext();
        var part = db.Parts.Find(SelectedPart.Id);
        if (part == null) return;

        part.QuantityOnHand += direction * qty;
        db.PartUsages.Add(new PartUsage
        {
            PartId = part.Id,
            QuantityUsed = direction * qty,
            MotorcycleId = null,                            // ad-hoc: no bike/log/project
            UnitCostAtTime = part.UnitCost,
            Notes = $"bulk {kind} (×{qty})"
        });
        db.SaveChanges();

        Load();
        SelectedPart = Parts.FirstOrDefault(p => p.Id == part.Id);
        OnPropertyChanged(nameof(SelectedPart));
        StatusMessage = $"{(direction == 1 ? "Restocked" : "Consumed")} {qty} × {part.Name} (ledger row written).";
    }

    // add a location from the NEW CABINET/SHELF/BOX/BIN fields — duplicate
    // breadcrumb is refused with a warning dialog
    private void AddLocation()
    {
        if (string.IsNullOrWhiteSpace(NewCabinet)) return;

        var candidate = new StorageLocation
        {
            Cabinet = NewCabinet.Trim(),
            Shelf = string.IsNullOrWhiteSpace(NewShelf) ? null : NewShelf.Trim(),
            Box = string.IsNullOrWhiteSpace(NewBox) ? null : NewBox.Trim(),
            Bin = string.IsNullOrWhiteSpace(NewBin) ? null : NewBin.Trim()
        };

        using var db = new GarageDbContext();
        bool exists = db.StorageLocations.ToList().Any(l => l.Breadcrumb == candidate.Breadcrumb);
        if (exists)
        {
            System.Windows.MessageBox.Show("That location already exists.",
                "Sims Corse", System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
            return;
        }

        db.StorageLocations.Add(candidate);
        db.SaveChanges();
        Locations.Add(candidate);

        NewCabinet = ""; NewShelf = ""; NewBox = ""; NewBin = "";
        OnPropertyChanged(nameof(NewCabinet)); OnPropertyChanged(nameof(NewShelf));
        OnPropertyChanged(nameof(NewBox)); OnPropertyChanged(nameof(NewBin));
    }
}
