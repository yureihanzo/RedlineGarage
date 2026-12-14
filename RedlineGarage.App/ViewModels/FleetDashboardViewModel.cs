using Microsoft.EntityFrameworkCore;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Core.Services;
using RedlineGarage.Data;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RedlineGarage.ViewModels;

// one tile: a schedule, its computed status, and everything the gauge + row need.
// Carries its OWN bike id — no shared selection anywhere (the v0.9.0 principle).
public class FleetTile : INotifyPropertyChanged
{
    public int BikeId { get; init; }
    public string BikeName { get; init; } = "";
    public string TaskName { get; init; } = "";
    public string Caption => TaskName.ToUpperInvariant();
    public ServiceStatusResult Result { get; init; } = new(ServiceStatus.Unknown, "", null);

    // gauge inputs
    public double Fraction { get; init; }              // 0..1+, worst of miles/months
    public bool IsOverdue => Result.Status == ServiceStatus.Overdue;
    public bool IsDueSoon => Result.Status == ServiceStatus.DueSoon;

    public string StatusColor => Result.Status switch
    {
        ServiceStatus.Ok => "#5CCD4E",
        ServiceStatus.DueSoon => "#FFB400",
        ServiceStatus.Overdue => "#E10600",
        _ => "#8A8A99"
    };
    public string StatusLabel => Result.Status switch
    {
        ServiceStatus.Ok => "OK",
        ServiceStatus.DueSoon => "DUE SOON",
        ServiceStatus.Overdue => "OVERDUE",
        _ => "NO RECORD"
    };
    // short text for the numeric window under the gauge — the needle tells the
    // story; the window echoes the DOMINANT dimension only (tach-face brevity)
    public string SubValue
    {
        get
        {
            if (Result.Status == ServiceStatus.Unknown) return "—";
            if (Result.Status == ServiceStatus.Overdue) return "OVERDUE";
            var first = Result.Summary.Split('·')[0].Trim().ToUpperInvariant();
            return first.Replace(" LEFT", "");
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

// one bike section: header info + its tiles, worst offenders first inside.
public class FleetSection : INotifyPropertyChanged
{
    public int BikeId { get; init; }
    public string BikeName { get; init; } = "";
    public ObservableCollection<FleetTile> Tiles { get; } = new();

    // health LED: red = anything overdue, amber = anything due soon, green otherwise
    public string HealthColor
    {
        get
        {
            if (Tiles.Any(t => t.IsOverdue)) return "#E10600";
            if (Tiles.Any(t => t.IsDueSoon)) return "#FFB400";
            return "#5CCD4E";
        }
    }
    // worst section sorts first: any-overdue beats any-soon beats ok
    public int HealthRank
    {
        get
        {
            if (Tiles.Any(t => t.IsOverdue)) return 0;
            if (Tiles.Any(t => t.IsDueSoon)) return 1;
            return 2;
        }
    }
    public string HealthLabel => HealthRank switch
    {
        0 => "ATTENTION",
        1 => "COMING UP",
        _ => "ALL OK"
    };

    public event PropertyChangedEventHandler? PropertyChanged;
}

public class FleetDashboardViewModel : INotifyPropertyChanged
{
    public ObservableCollection<FleetSection> Fleet { get; } = new();
    public ObservableCollection<FleetTile> Suggestions { get; } = new();

    private string _statusMessage = "Fleet status — sections ordered by who needs you most. Expand a row for details.";
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public RelayCommand SuggestCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public FleetDashboardViewModel()
    {
        SuggestCommand = new RelayCommand(SuggestSchedules);
        Reload();
    }

    // stateless rebuild — called on construction AND every tab activation (IRefreshable)
    public void Reload()
    {
        Fleet.Clear();
        Suggestions.Clear();

        using var db = new GarageDbContext();
        var bikes = db.Motorcycles.Where(b => b.IsActive)
            .OrderBy(b => b.Nickname).ToList();
        var today = DateTime.Today;

        foreach (var bike in bikes)
        {
            var section = new FleetSection { BikeId = bike.Id, BikeName = bike.Nickname };

            var schedules = db.ServiceSchedules
                .Where(s => s.MotorcycleId == bike.Id).ToList();

            foreach (var s in schedules)
            {
                var lastLog = db.MaintenanceLogs
                    .Where(l => l.MotorcycleId == bike.Id && l.TaskName == s.TaskName)
                    .OrderByDescending(l => l.Date).FirstOrDefault();

                var result = ServiceDueCalculator.Evaluate(s, bike, lastLog, today);

                // fraction: the WORST of miles/time, so the needle tells the urgent story.
                // unknown status -> 0 (needle parked, grey vibes — honest "no record").
                double frac = 0.0;
                if (result.Status != ServiceStatus.Unknown)
                {
                    if (s.IntervalDistance.HasValue && bike.Odometer.HasValue && lastLog?.Odometer.HasValue == true)
                        frac = Math.Max(frac,
                            (bike.Odometer.Value - lastLog.Odometer.Value) / (double)s.IntervalDistance.Value);
                    if (s.IntervalMonths.HasValue && lastLog != null)
                        frac = Math.Max(frac,
                            (today - lastLog.Date).TotalDays / 30.44 / s.IntervalMonths.Value);
                }

                section.Tiles.Add(new FleetTile
                {
                    BikeId = bike.Id,
                    BikeName = bike.Nickname,
                    TaskName = s.TaskName,
                    Result = result,
                    Fraction = frac
                });
            }

            // worst offenders first inside the section
            var ordered = section.Tiles
                .OrderBy(t => t.Result.Status == ServiceStatus.Overdue ? 0
                            : t.Result.Status == ServiceStatus.DueSoon ? 1 : 2)
                .ThenBy(t => t.TaskName)
                .ToList();
            section.Tiles.Clear();
            foreach (var t in ordered) section.Tiles.Add(t);

            Fleet.Add(section);
        }

        // worst BIKES first — the top of the screen is always "who needs me"
        var ranked = Fleet.OrderBy(s => s.HealthRank).ThenBy(s => s.BikeName).ToList();
        Fleet.Clear();
        foreach (var s in ranked) Fleet.Add(s);

        OnPropertyChanged(nameof(Fleet));
    }

    // fleet-wide suggestion: every active bike's logged-but-unscheduled tasks.
    // Format "TaskName — BikeName has no schedule" so the string self-describes.
    private void SuggestSchedules()
    {
        Suggestions.Clear();
        int found = 0;

        using var db = new GarageDbContext();
        var bikes = db.Motorcycles.Where(b => b.IsActive).ToList();

        foreach (var bike in bikes)
        {
            var scheduled = db.ServiceSchedules
                .Where(s => s.MotorcycleId == bike.Id)
                .Select(s => s.TaskName)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var logged = db.MaintenanceLogs
                .Where(l => l.MotorcycleId == bike.Id)
                .Select(l => l.TaskName).Distinct().ToList();

            foreach (var task in logged)
                if (!scheduled.Contains(task))
                {
                    Suggestions.Add(new FleetTile
                    {
                        BikeId = bike.Id,
                        BikeName = bike.Nickname,
                        TaskName = task
                    });
                    found++;
                }
        }

        StatusMessage = found > 0
            ? $"{found} logged task(s) without schedules — double-click to create."
            : "Every logged task has a schedule. Nice.";
    }

    // create a schedule from a fleet suggestion (double-click path)
    public void AddScheduleFromSuggestion(FleetTile suggestion)
    {
        using var db = new GarageDbContext();
        db.ServiceSchedules.Add(new ServiceSchedule
        {
            MotorcycleId = suggestion.BikeId,
            TaskName = suggestion.TaskName
        });
        db.SaveChanges();

        Suggestions.Remove(suggestion);
        StatusMessage = $"Created schedule \"{suggestion.TaskName}\" for {suggestion.BikeName}. Set its intervals on the MAINTENANCE tab.";
        Reload();
    }
}