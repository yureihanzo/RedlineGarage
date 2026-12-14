using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Data;

namespace RedlineGarage.ViewModels;

public class ProjectsViewModel : INotifyPropertyChanged
{
    public ObservableCollection<Motorcycle> Bikes { get; } = new();
    public ObservableCollection<Project> Projects { get; } = new();
    public ObservableCollection<ProjectTask> Tasks { get; } = new();
    public ObservableCollection<Part> Parts { get; } = new();
    public ObservableCollection<PartUsage> Usages { get; } = new();

    public ProjectStatus[] StatusOptions { get; } = Enum.GetValues<ProjectStatus>();

    private Motorcycle? _selectedBike;
    public Motorcycle? SelectedBike
    {
        get => _selectedBike;
        private set { _selectedBike = value; OnPropertyChanged(); }
    }

    private Project? _selectedProject;
    public Project? SelectedProject
    {
        get => _selectedProject;
        set { _selectedProject = value; OnPropertyChanged(); LoadProjectDetails(); }
    }

    private Part? _selectedPart;
    public Part? SelectedPart
    {
        get => _selectedPart;
        set { _selectedPart = value; OnPropertyChanged(); }
    }

    private string _bookingQuantity = "1";
    public string BookingQuantity
    {
        get => _bookingQuantity;
        set { _bookingQuantity = value; OnPropertyChanged(); }
    }

    private string _statusMessage = "Pick a bike, then select or create a project.";
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    private decimal _spentSoFar;
    public decimal SpentSoFar
    {
        get => _spentSoFar;
        private set { _spentSoFar = value; OnPropertyChanged(); }
    }

    // Budget minus spending; only meaningful when a budget is set.
    private decimal? _budgetRemaining;
    public decimal? BudgetRemaining
    {
        get => _budgetRemaining;
        private set { _budgetRemaining = value; OnPropertyChanged(); }
    }

    public RelayCommand NewProjectCommand { get; }
    public RelayCommand SaveProjectCommand { get; }
    public RelayCommand DeleteProjectCommand { get; }
    public RelayCommand AddTaskCommand { get; }
    public RelayCommand SaveTasksCommand { get; }
    public RelayCommand BookPartCommand { get; }     // consume against the project
    public RelayCommand ReturnPartCommand { get; }   // wrong part goes back to stock

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public ProjectsViewModel()
    {
        NewProjectCommand = new RelayCommand(NewProject);
        SaveProjectCommand = new RelayCommand(SaveProject);
        DeleteProjectCommand = new RelayCommand(DeleteProject);
        AddTaskCommand = new RelayCommand(AddTask);
        SaveTasksCommand = new RelayCommand(SaveTasks);
        BookPartCommand = new RelayCommand(() => BookPart(-1));
        ReturnPartCommand = new RelayCommand(() => BookPart(+1));

        using (var db = new GarageDbContext())
        {
            foreach (var b in db.Motorcycles.Where(b => b.IsActive)) Bikes.Add(b);
            foreach (var p in db.Parts.OrderBy(p => p.Name)) Parts.Add(p);
        }
    }

    public void SelectBike(Motorcycle bike)
    {
        SelectedBike = bike;
        LoadProjects();
    }

    private void LoadProjects()
    {
        Projects.Clear();
        if (SelectedBike == null) return;
        using var db = new GarageDbContext();
        foreach (var p in db.Projects
                     .Where(p => p.MotorcycleId == SelectedBike.Id)
                     .OrderBy(p => p.Status).ThenBy(p => p.Title))
            Projects.Add(p);
        StatusMessage = Projects.Count == 0
            ? "No projects for this bike yet — hit ＋ NEW PROJECT."
            : $"{Projects.Count} project(s). Select one to view details.";
    }

    private void LoadProjectDetails()
    {
        Tasks.Clear();
        Usages.Clear();
        SpentSoFar = 0;
        BudgetRemaining = null;

        if (SelectedProject == null || SelectedProject.Id == 0) return;

        using var db = new GarageDbContext();
        foreach (var t in db.ProjectTasks
                     .Where(t => t.ProjectId == SelectedProject.Id)
                     .OrderBy(t => t.IsComplete).ThenBy(t => t.DueDate).ThenBy(t => t.Title))
            Tasks.Add(t);

        decimal spent = 0;
        foreach (var u in db.PartUsages
                     .Include(u => u.Part)
                     .Where(u => u.ProjectId == SelectedProject.Id)
                     .OrderBy(u => u.DateUsed))
        {
            Usages.Add(u);
            // consumed rows are negative; returns are positive and cancel cost naturally
            spent += -u.QuantityUsed * (u.UnitCostAtTime ?? u.Part?.UnitCost ?? 0);
        }
        SpentSoFar = spent;
        if (SelectedProject.Budget.HasValue)
            BudgetRemaining = SelectedProject.Budget.Value - spent;
    }

    private void NewProject()
    {
        if (SelectedBike == null)
        {
            StatusMessage = "Pick a bike first.";
            return;
        }
        // fresh instance every time — the v0.3.0 CurrentEntry lesson
        SelectedProject = new Project
        {
            MotorcycleId = SelectedBike.Id,
            Status = ProjectStatus.Planned,
            StartedDate = DateTime.Today
        };
        StatusMessage = "New project — fill in the details and hit SAVE PROJECT.";
    }

    private void SaveProject()
    {
        if (SelectedProject == null) return;
        if (string.IsNullOrWhiteSpace(SelectedProject.Title))
        {
            StatusMessage = "TITLE is required — give the project a name first.";
            return;
        }

        using var db = new GarageDbContext();
        if (SelectedProject.Id == 0)
            db.Projects.Add(SelectedProject);
        else
            db.Projects.Update(SelectedProject);
        db.SaveChanges();

        int savedId = SelectedProject.Id;
        LoadProjects();

        // re-pick the saved project so the form keeps showing it
        SelectedProject = Projects.FirstOrDefault(p => p.Id == savedId);
        OnPropertyChanged(nameof(SelectedProject));
        StatusMessage = $"Saved “{SelectedProject?.Title}”.";
    }

    private void DeleteProject()
    {
        if (SelectedProject == null || SelectedProject.Id == 0)
        {
            StatusMessage = "Nothing saved is selected — nothing to delete.";
            return;
        }

        using var db = new GarageDbContext();
        var project = db.Projects.Find(SelectedProject.Id);
        if (project == null) return;

        var usages = db.PartUsages.Where(u => u.ProjectId == project.Id).ToList();

        // 1. restore any booked stock back to the parts bins (ledger reversal)
        foreach (var u in usages)
        {
            var part = db.Parts.Find(u.PartId);
            if (part != null) part.QuantityOnHand += -u.QuantityUsed;
        }

        // 2. remove the ledger rows, tasks, and the project itself
        db.PartUsages.RemoveRange(usages);
        db.ProjectTasks.RemoveRange(db.ProjectTasks.Where(t => t.ProjectId == project.Id));
        db.Projects.Remove(project);
        db.SaveChanges();

        SelectedProject = null;
        OnPropertyChanged(nameof(SelectedProject));
        LoadProjects();
        StatusMessage = "Project deleted — stock from it was returned to inventory.";
    }

    // ---- tasks (batch-save grid, same trick as the schedules grid) ----

    private void AddTask()
    {
        if (SelectedProject == null || SelectedProject.Id == 0)
        {
            StatusMessage = "Save the project first, then add tasks.";
            return;
        }
        Tasks.Add(new ProjectTask { ProjectId = SelectedProject.Id });
    }

    private void SaveTasks()
    {
        if (SelectedProject == null || SelectedProject.Id == 0) return;
        using var db = new GarageDbContext();
        foreach (var t in Tasks)
        {
            if (string.IsNullOrWhiteSpace(t.Title)) continue;   // skip blank rows
            if (t.Id == 0) db.ProjectTasks.Add(t);
            else db.ProjectTasks.Update(t);
        }
        db.SaveChanges();
        LoadProjectDetails();
        StatusMessage = "Tasks saved.";
    }

    // ---- parts booking: direction -1 = consume, +1 = return to stock ----

    private void BookPart(int direction)
    {
        if (SelectedProject == null || SelectedProject.Id == 0)
        {
            StatusMessage = "Save the project before booking parts against it.";
            return;
        }
        if (SelectedPart == null)
        {
            StatusMessage = "Pick a part to book first.";
            return;
        }
        if (!int.TryParse(BookingQuantity, out int qty) || qty < 1)
        {
            StatusMessage = "QTY must be a whole number of 1 or more.";
            return;
        }

        using var db = new GarageDbContext();
        var part = db.Parts.Find(SelectedPart.Id);
        if (part == null) return;

        if (direction == -1 && part.QuantityOnHand < qty)
        {
            StatusMessage = $"Not enough stock — {part.Name} has {part.QuantityOnHand} on hand.";
            return;
        }

        string verb = direction == -1 ? "booked to" : "returned from";
        part.QuantityOnHand += direction * qty;
        db.PartUsages.Add(new PartUsage
        {
            PartId = part.Id,
            MotorcycleId = SelectedProject.MotorcycleId,
            ProjectId = SelectedProject.Id,
            QuantityUsed = direction * qty,
            DateUsed = DateTime.Today,
            UnitCostAtTime = part.UnitCost,
            Notes = $"{verb} project “{SelectedProject.Title}”"
        });
        db.SaveChanges();

        // re-pick the same part so the dropdown keeps its selection
        int partId = part.Id;
        foreach (var p in Parts.Where(p => p.Id == partId))
        {
            // refresh quantities shown in the parts dropdown
            p.QuantityOnHand = part.QuantityOnHand;
        }
        SelectedPart = Parts.FirstOrDefault(p => p.Id == partId);
        OnPropertyChanged(nameof(SelectedPart));

        LoadProjectDetails();   // refreshes usage grid + cost roll-up
        StatusMessage = $"{qty} × {part.Name} {verb} “{SelectedProject.Title}”.";
    }

    public void Reload()
    {
        using var db = new GarageDbContext();
        Bikes.Clear();
        foreach (var b in db.Motorcycles.Where(b => b.IsActive)) Bikes.Add(b);
        Parts.Clear();
        foreach (var p in db.Parts.OrderBy(p => p.Name)) Parts.Add(p);
        LoadProjects();
    }
}