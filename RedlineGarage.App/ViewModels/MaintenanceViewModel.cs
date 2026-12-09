using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Data;

namespace RedlineGarage.ViewModels;

public class MaintenanceViewModel : INotifyPropertyChanged
{
    public ObservableCollection<Motorcycle> Bikes { get; } = new();
    public ObservableCollection<Shop> Shops { get; } = new();
    public ObservableCollection<MaintenanceLog> Logs { get; } = new();
    public ObservableCollection<ServiceSchedule> Schedules { get; } = new();

    public Motorcycle? SelectedBike { get; private set; }

    // the form being filled in — swapped for a fresh instance after each save
    private MaintenanceLog _currentEntry = new();
    public MaintenanceLog CurrentEntry
    {
        get => _currentEntry;
        set { _currentEntry = value; OnPropertyChanged(); }
    }

    public string[] WhoOptions { get; } = { "Self", "Shop" };

    public RelayCommand AddEntryCommand { get; }
    public RelayCommand AddScheduleCommand { get; }
    public RelayCommand SaveSchedulesCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public MaintenanceViewModel()
    {
        AddEntryCommand = new RelayCommand(AddEntry);
        AddScheduleCommand = new RelayCommand(AddSchedule);
        SaveSchedulesCommand = new RelayCommand(SaveSchedules);

        using (var db = new GarageDbContext())
        {
            foreach (var b in db.Motorcycles.Where(b => b.IsActive)) Bikes.Add(b);
            foreach (var s in db.Shops.OrderBy(s => s.Name)) Shops.Add(s);
        }
    }

    public void SelectBike(Motorcycle bike)
    {
        SelectedBike = bike;
        LoadLogs();
        LoadSchedules();
    }

    private void LoadLogs()
    {
        Logs.Clear();
        if (SelectedBike == null) return;
        using var db = new GarageDbContext();
        foreach (var log in db.MaintenanceLogs
                     .Where(l => l.MotorcycleId == SelectedBike.Id)
                     .OrderByDescending(l => l.Date).ThenByDescending(l => l.Odometer))
            Logs.Add(log);
    }

    private void AddEntry()
    {
        if (SelectedBike == null) return;
        if (string.IsNullOrWhiteSpace(CurrentEntry.TaskName)) return;

        var entry = CurrentEntry;
        if (entry.WorkPerformedBy == "Self") entry.ShopId = null;
        entry.MotorcycleId = SelectedBike.Id;

        using var db = new GarageDbContext();
        db.MaintenanceLogs.Add(entry);
        db.SaveChanges();

        var keepDate = entry.Date;
        CurrentEntry = new MaintenanceLog { Date = keepDate };
        LoadLogs();
    }

    // ---- schedules (batch-save grid, same trick as the spec sheet) ----
    private void LoadSchedules()
    {
        Schedules.Clear();
        if (SelectedBike == null) return;
        using var db = new GarageDbContext();
        foreach (var s in db.ServiceSchedules
                     .Where(s => s.MotorcycleId == SelectedBike.Id)
                     .OrderBy(s => s.TaskName))
            Schedules.Add(s);
    }

    private void AddSchedule()
    {
        if (SelectedBike == null) return;
        Schedules.Add(new ServiceSchedule { MotorcycleId = SelectedBike.Id });
    }

    private void SaveSchedules()
    {
        if (SelectedBike == null) return;
        using var db = new GarageDbContext();
        foreach (var s in Schedules)
        {
            if (string.IsNullOrWhiteSpace(s.TaskName)) continue;
            if (s.Id == 0) db.ServiceSchedules.Add(s);
            else db.ServiceSchedules.Update(s);
        }
        db.SaveChanges();
        LoadSchedules();
    }
}