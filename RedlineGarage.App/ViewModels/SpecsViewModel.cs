using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using Microsoft.EntityFrameworkCore;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Data;

namespace RedlineGarage.ViewModels;

public class SpecsViewModel
{
    public ObservableCollection<Motorcycle> Bikes { get; } = new();
    public ObservableCollection<SpecEntry> Specs { get; } = new();
    public ICollectionView SpecsView { get; }   // grouped view of Specs

    public Motorcycle? SelectedBike { get; private set; }
    public SpecEntry? SelectedSpec { get; set; }

    public RelayCommand SaveCommand { get; }
    public RelayCommand AddCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand SeedCommand { get; }

    public SpecsViewModel()
    {
        SaveCommand = new RelayCommand(SaveAll);
        AddCommand = new RelayCommand(AddSpec);
        DeleteCommand = new RelayCommand(DeleteSelected);
        SeedCommand = new RelayCommand(SeedGroups);

        SpecsView = CollectionViewSource.GetDefaultView(Specs);
        ((ListCollectionView)SpecsView).CustomSort =
            Comparer<SpecEntry>.Create((a, b) =>
            {
                int c = string.Compare(a.Category, b.Category, StringComparison.OrdinalIgnoreCase);
                return c != 0 ? c : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

        using (var db = new GarageDbContext())
            foreach (var b in db.Motorcycles.Where(b => b.IsActive))
                Bikes.Add(b);
    }

    public void SelectBike(Motorcycle bike)
    {
        SelectedBike = bike;
        LoadSpecs();
    }

    // tab-refresh entry point (IRefreshable) — re-query so bikes created after
    // startup appear in the picker (fresh-DB test finding, v1.0.0). Re-picks the
    // previously selected bike and reloads its specs.
    public void Reload()
    {
        int keepId = SelectedBike?.Id ?? 0;
        Bikes.Clear();
        using var db = new GarageDbContext();
        foreach (var b in db.Motorcycles.Where(b => b.IsActive))
            Bikes.Add(b);
        SelectedBike = Bikes.FirstOrDefault(b => b.Id == keepId);
        LoadSpecs();
    }

    private void LoadSpecs()
    {
        Specs.Clear();
        if (SelectedBike == null) return;
        using var db = new GarageDbContext();
        foreach (var s in db.SpecEntries.Where(s => s.MotorcycleId == SelectedBike.Id))
            Specs.Add(s);
        ApplyGrouping();
    }

    private void ApplyGrouping()
    {
        SpecsView.GroupDescriptions.Clear();
        SpecsView.GroupDescriptions.Add(new PropertyGroupDescription("Category"));
        SpecsView.Refresh();
    }

    private void AddSpec()
    {
        if (SelectedBike == null) return;
        Specs.Add(new SpecEntry { MotorcycleId = SelectedBike.Id, Category = "General" });
        ApplyGrouping();
    }

    private void SaveAll()
    {
        if (SelectedBike == null) return;
        using var db = new GarageDbContext();
        foreach (var s in Specs)
        {
            if (string.IsNullOrWhiteSpace(s.Name) && string.IsNullOrWhiteSpace(s.Value))
                continue;                              // skip fully blank rows
            if (s.Id == 0) db.SpecEntries.Add(s);
            else db.SpecEntries.Update(s);
        }
        db.SaveChanges();
        LoadSpecs();
    }

    private void DeleteSelected()
    {
        if (SelectedSpec == null) return;
        using var db = new GarageDbContext();
        db.SpecEntries.Remove(SelectedSpec);
        db.SaveChanges();
        LoadSpecs();
    }

    // One-click starter: pre-creates the moto-data style groups with the
    // consumable rows you actually maintain. Type values in afterwards.
    private void SeedGroups()
    {
        if (SelectedBike == null || Specs.Count > 0) return;
        string[][] rows =
        {
            new[] { "Tires", "Front tire size", "120/70-ZR17" },
            new[] { "Tires", "Rear tire size", "160/55-ZR17" },
            new[] { "Tires", "Front pressure", "" },
            new[] { "Tires", "Rear pressure", "" },
            new[] { "Battery", "Model", "" },
            new[] { "Battery", "Date installed", "" },
            new[] { "Spark Plugs", "Type", "" },
            new[] { "Spark Plugs", "Gap", "" },
            new[] { "Oil", "Type", "" },
            new[] { "Oil", "Capacity", "" },
            new[] { "Oil", "Filter part number", "" },
            new[] { "Chain & Sprockets", "Front sprocket", "15" },
            new[] { "Chain & Sprockets", "Rear sprocket", "39" },
            new[] { "Chain & Sprockets", "Chain", "" },
            new[] { "Brakes", "Front pads part number", "" },
            new[] { "Brakes", "Rear pads part number", "" },
            new[] { "Coolant", "Type", "" },
            new[] { "Air Filter", "Part number", "" },
            new[] { "Fork", "Oil type", "" },
            new[] { "Fork", "Oil level / air gap", "" },
        };
        foreach (var r in rows)
            Specs.Add(new SpecEntry
            {
                MotorcycleId = SelectedBike.Id,
                Category = r[0],
                Name = r[1],
                Value = r[2]
            });
        ApplyGrouping();
    }
}