using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Data;

namespace RedlineGarage.ViewModels;

// one per pinned callout — carries everything the view needs to draw it
public class CalloutPin : INotifyPropertyChanged
{
    public DiagramCallout Callout { get; }
    public double X { get; }                    // 0–100 percent
    public double Y { get; }                    // 0–100 percent

    private string _label = "";
    public string Label
    {
        get => _label;
        set { _label = value; OnPropertyChanged(); }
    }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

    public CalloutPin(DiagramCallout callout)
    {
        Callout = callout;
        X = callout.X;
        Y = callout.Y;
        // live spec value pulled fresh on every load — the whole point of the feature
        Label = callout.SpecEntry is null
            ? "(spec deleted)"
            : $"{callout.SpecEntry.Name}: {callout.SpecEntry.Value}";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}

public class DiagramViewModel : INotifyPropertyChanged
{
    public ObservableCollection<Motorcycle> Bikes { get; } = new();
    public ObservableCollection<CalloutPin> Pins { get; } = new();
    public ObservableCollection<SpecEntry> Specs { get; } = new();

    private Motorcycle? _selectedBike;
    public Motorcycle? SelectedBike
    {
        get => _selectedBike;
        set { _selectedBike = value; OnPropertyChanged(); }   // public setter — photo picker updates it
    }

    private SpecEntry? _selectedSpec;
    public SpecEntry? SelectedSpec
    {
        get => _selectedSpec;
        set { _selectedSpec = value; OnPropertyChanged(); }
    }

    private CalloutPin? _selectedPin;
    public CalloutPin? SelectedPin
    {
        get => _selectedPin;
        set { _selectedPin = value; OnPropertyChanged(); }
    }

    private string _statusMessage = "Pick a bike, select a spec, switch PIN MODE on, click the bike.";
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public string[] DirectionOptions { get; } = { "Right", "Left", "Top", "Bottom" };

    public RelayCommand DeletePinCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public DiagramViewModel()
    {
        DeletePinCommand = new RelayCommand(DeletePin);
        using var db = new GarageDbContext();
        foreach (var b in db.Motorcycles.Where(b => b.IsActive)) Bikes.Add(b);
    }

    public void SelectBike(Motorcycle bike)
    {
        SelectedBike = bike;
        LoadAll();
    }

    public void LoadAll()
    {
        Pins.Clear();
        SelectedPin = null;
        if (SelectedBike == null) return;

        using var db = new GarageDbContext();
        foreach (var c in db.DiagramCallouts
                     .Include(c => c.SpecEntry)
                     .Where(c => c.MotorcycleId == SelectedBike.Id)
                     .OrderBy(c => c.Id))
            Pins.Add(new CalloutPin(c));

        Specs.Clear();
        foreach (var s in db.SpecEntries
                     .Where(s => s.MotorcycleId == SelectedBike.Id)
                     .OrderBy(s => s.Category).ThenBy(s => s.Name))
            Specs.Add(s);
        SelectedSpec = Specs.FirstOrDefault();

        StatusMessage = Pins.Count == 0
            ? "No pins yet — pick a spec, switch PIN MODE on, click the bike."
            : $"{Pins.Count} pin(s). Click one to select it.";
    }

    // tab-refresh entry point (called by the view's Refresh): refills the bike
    // list — bikes created after startup appear (fresh-DB fix) — WITHOUT
    // touching the selection path. Re-picks the previously selected bike.
    public void Reload()
    {
        int keepBikeId = SelectedBike?.Id ?? 0;
        Bikes.Clear();
        using var bikesDb = new GarageDbContext();
        foreach (var b in bikesDb.Motorcycles.Where(b => b.IsActive))
            Bikes.Add(b);
        SelectedBike = Bikes.FirstOrDefault(b => b.Id == keepBikeId);
        LoadAll();
    }

    // called by the view after the user clicks the photo in PIN MODE
    public void AddPin(double xPercent, double yPercent)
    {
        if (SelectedBike == null) return;
        if (SelectedSpec == null)
        {
            StatusMessage = "Pick a spec first — a pin needs something to point at.";
            return;
        }

        using var db = new GarageDbContext();
        db.DiagramCallouts.Add(new DiagramCallout
        {
            MotorcycleId = SelectedBike.Id,
            SpecEntryId = SelectedSpec.Id,
            X = Math.Round(xPercent, 1),
            Y = Math.Round(yPercent, 1),
            Direction = "Right"
        });
        db.SaveChanges();

        int specId = SelectedSpec.Id;
        LoadAll();
        SelectedSpec = Specs.FirstOrDefault(s => s.Id == specId);
        StatusMessage = $"Pinned \"{SelectedSpec.Name}\" at {xPercent:F0}% / {yPercent:F0}%. Click it to select.";
    }

    public void SetDirection(string direction)
    {
        if (SelectedPin == null) return;
        using var db = new GarageDbContext();
        var callout = db.DiagramCallouts.Find(SelectedPin.Callout.Id);
        if (callout == null) return;
        callout.Direction = direction;
        db.SaveChanges();
        LoadAll();   // re-loads fresh; view redraws after
        StatusMessage = $"Label moved {direction.ToLower()}.";
    }

    private void DeletePin()
    {
        if (SelectedPin == null)
        {
            StatusMessage = "Click a pin on the bike to select it first.";
            return;
        }
        using var db = new GarageDbContext();
        var callout = db.DiagramCallouts.Find(SelectedPin.Callout.Id);
        if (callout != null) db.DiagramCallouts.Remove(callout);
        db.SaveChanges();
        LoadAll();
        StatusMessage = "Pin deleted. (To move one: delete, then re-click the new spot.)";
    }
}