using Microsoft.EntityFrameworkCore;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Core.Services;
using RedlineGarage.Data;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RedlineGarage.ViewModels;

public class ScheduleTile : INotifyPropertyChanged
{
    public ServiceSchedule Schedule { get; init; } = null!;
    private ServiceStatusResult _result = new(ServiceStatus.Unknown, "", null);
    public ServiceStatusResult Result
    {
        get => _result;
        set { _result = value; OnPropertyChanged(); }
    }
    public string TaskName => Schedule.TaskName;

    public string StatusColor => Result.Status switch
    {
        ServiceStatus.Ok => "#5CCD4E",        // Borg green
        ServiceStatus.DueSoon => "#FFB400",   // amber
        ServiceStatus.Overdue => "#E10600",   // Corse red
        _ => "#8A8A99"                        // grey (unknown)
    };
    public string StatusLabel => Result.Status switch
    {
        ServiceStatus.Ok => "OK",
        ServiceStatus.DueSoon => "DUE SOON",
        ServiceStatus.Overdue => "OVERDUE",
        _ => "NO RECORD"
    };

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}

public class DashboardViewModel : INotifyPropertyChanged
{
    public ObservableCollection<Motorcycle> Bikes { get; } = new();
    public ObservableCollection<ScheduleTile> Tiles { get; } = new();
    public ObservableCollection<string> Suggestions { get; } = new();
    public Motorcycle? Bike => SelectedBike;
    private Motorcycle? _selectedBike;
    public Motorcycle? SelectedBike
    {
        get => _selectedBike;
        private set { _selectedBike = value; OnPropertyChanged(); }
    }

    public RelayCommand SuggestCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public DashboardViewModel()
    {
        SuggestCommand = new RelayCommand(SuggestSchedules);
        using (var db = new GarageDbContext())
            foreach (var b in db.Motorcycles.Where(b => b.IsActive)) Bikes.Add(b);
    }

    public void SelectBike(Motorcycle bike)
    {
        SelectedBike = bike;
        RebuildTiles();
    }

    private void RebuildTiles()
    {
        Tiles.Clear();
        Suggestions.Clear();
        if (SelectedBike == null) return;

        using var db = new GarageDbContext();
        var schedules = db.ServiceSchedules
            .Where(s => s.MotorcycleId == SelectedBike.Id).ToList();

        var today = DateTime.Today;
        foreach (var s in schedules)
        {
            var lastLog = db.MaintenanceLogs
                .Where(l => l.MotorcycleId == SelectedBike.Id && l.TaskName == s.TaskName)
                .OrderByDescending(l => l.Date).FirstOrDefault();

            Tiles.Add(new ScheduleTile
            {
                Schedule = s,
                Result = ServiceDueCalculator.Evaluate(s, SelectedBike, lastLog, today)
            });
        }

        // bikes with no schedules at all get a nudge, not a blank screen
        if (Tiles.Count == 0)
            Suggestions.Add("No schedules yet — add them on the MAINTENANCE tab, or click SUGGEST below.");

        // low-stock tiles (fleet-wide, not per-bike)
        using var lowDb = new GarageDbContext();
        foreach (var part in lowDb.Parts.Include(p => p.Location)
                         .Where(p => p.QuantityOnHand < p.MinimumQuantity).ToList())
        {
            Tiles.Add(new ScheduleTile
            {
                Schedule = new ServiceSchedule { TaskName = $"PART LOW: {part.Name}" },
                Result = new ServiceStatusResult(
                    ServiceStatus.Overdue,
                    $"{part.MinimumQuantity - part.QuantityOnHand} below minimum · {part.Location?.Breadcrumb}",
                    null)
            });
        }
    }

    // YOUR FEATURE: derive schedule candidates from logged task names
    // that have no schedule yet — so schedules "come from the log history".
    private void SuggestSchedules()
    {
        Suggestions.Clear();
        if (SelectedBike == null) return;

        using var db = new GarageDbContext();
        var scheduled = db.ServiceSchedules
            .Where(s => s.MotorcycleId == SelectedBike.Id)
            .Select(s => s.TaskName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var loggedTasks = db.MaintenanceLogs
            .Where(l => l.MotorcycleId == SelectedBike.Id)
            .Select(l => l.TaskName).Distinct().ToList();

        int found = 0;
        foreach (var task in loggedTasks)
            if (!scheduled.Contains(task))
            {
                Suggestions.Add(task);
                found++;
            }

        if (found == 0 && Suggestions.Count == 0)
            Suggestions.Add("Every logged task already has a schedule. Nice.");
    }

    // Called by the view after the user accepts a suggestion:
    public void AddScheduleFromSuggestion(string taskName)
    {
        if (SelectedBike == null) return;
        using var db = new GarageDbContext();
        db.ServiceSchedules.Add(new ServiceSchedule
        {
            MotorcycleId = SelectedBike.Id,
            TaskName = taskName
        });
        db.SaveChanges();
        RebuildTiles();
    }

    public void Refresh()
    {
        var selectedId = SelectedBike?.Id;
        Bikes.Clear();
        using var db = new GarageDbContext();
        foreach (var b in db.Motorcycles.Where(b => b.IsActive)) Bikes.Add(b);
        if (selectedId != null)
            SelectedBike = Bikes.FirstOrDefault(b => b.Id == selectedId);
        RebuildTiles();
    }
}