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

    public RelayCommand SaveCommand { get; }         // save edits to selected part
    public RelayCommand NewPartCommand { get; }
    public RelayCommand RestockCommand { get; }
    public RelayCommand ConsumeCommand { get; }      // ad-hoc consumption (no log)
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
        NewLocationCommand = new RelayCommand(AddLocation);
        Load();
    }

    public void Load()
    {
        Parts.Clear();
        Locations.Clear();
        using var db = new GarageDbContext();
        foreach (var p in db.Parts.Include(p => p.Location)
                                   .OrderBy(p => p.Category).ThenBy(p => p.Name))
            Parts.Add(p);
        foreach (var loc in db.StorageLocations.OrderBy(l => l.Cabinet).ThenBy(l => l.Shelf))
            Locations.Add(loc);
    }

    private void SavePart()
    {
        if (SelectedPart == null) return;
        using var db = new GarageDbContext();

        if (SelectedPart.Id == 0)
        {
            if (!string.IsNullOrWhiteSpace(SelectedPart.PartNumber) &&
                db.Parts.Any(p => p.PartNumber == SelectedPart.PartNumber))
            {
                System.Windows.MessageBox.Show($"Part #{SelectedPart.PartNumber} already exists.",
                    "Sims Corse", System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);
                return;
            }
            db.Parts.Add(SelectedPart);
        }
        else
            db.Parts.Update(SelectedPart);

        db.SaveChanges();
        var savedId = SelectedPart.Id;
        Load();
        SelectedPart = Parts.FirstOrDefault(p => p.Id == savedId);   // form keeps showing it
    }

    private void DeletePart()
    {
        if (SelectedPart == null || SelectedPart.Id == 0) return;
        using var db = new GarageDbContext();
        var part = db.Parts.Find(SelectedPart.Id);
        if (part == null) return;
        var usages = db.PartUsages.Where(u => u.PartId == part.Id).ToList();
        db.PartUsages.RemoveRange(usages);      // clean the ledger too
        db.Parts.Remove(part);
        db.SaveChanges();
        Load();
        SelectedPart = null;
        OnPropertyChanged(nameof(SelectedPart));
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
            Notes = $"manual {kind}"
        });
        db.SaveChanges();
        Load();
        // re-pick the same part so the form keeps showing it
        SelectedPart = Parts.FirstOrDefault(p => p.Id == part.Id);
        OnPropertyChanged(nameof(SelectedPart));
    }

    private void NewLocation()
    {
        // quick-add via the location fields bound on the form; caller fills them
        var loc = new StorageLocation();
        using var db = new GarageDbContext();
        db.StorageLocations.Add(loc);
        db.SaveChanges();
        Locations.Add(loc);
    }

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