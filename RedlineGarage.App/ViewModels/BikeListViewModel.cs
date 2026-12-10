// BikeListViewModel.cs
using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Data;

namespace RedlineGarage.ViewModels;

public class BikeListViewModel
{
    public ObservableCollection<Motorcycle> Bikes { get; } = new();
    public Motorcycle Selected { get; set; } = new();

    public RelayCommand SaveCommand { get; }
    public RelayCommand NewCommand { get; }
    public RelayCommand RetireCommand { get; }

    public BikeListViewModel()
    {
        SaveCommand = new RelayCommand(Save);
        NewCommand = new RelayCommand(New);
        RetireCommand = new RelayCommand(Retire);
        ReloadList();
    }

    public void ReloadList()
    {
        Bikes.Clear();
        using var db = new GarageDbContext();
        foreach (var bike in db.Motorcycles.Where(b => b.IsActive))
            Bikes.Add(bike);
    }

    private void Save()
    {
        using var db = new GarageDbContext();
        if (Selected.Id == 0)
            db.Motorcycles.Add(Selected);
        else
            db.Motorcycles.Update(Selected);
        db.SaveChanges();
        ReloadList();
    }

    private void New()
    {
        Selected = new Motorcycle { OdometerUnit = "mi" };
        RaiseSelectedChanged();
    }

    private void Retire()
    {
        if (Selected.Id == 0) return;
        using var db = new GarageDbContext();
        var bike = db.Motorcycles.Find(Selected.Id);
        if (bike != null) { bike.IsActive = false; db.SaveChanges(); }
        ReloadList();
    }

    // refreshes the form when Selected is swapped in code
    public event EventHandler? SelectedChanged;
    private void RaiseSelectedChanged() => SelectedChanged?.Invoke(this, EventArgs.Empty);
}