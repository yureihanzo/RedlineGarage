using Microsoft.EntityFrameworkCore;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Data;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Security.Policy;

namespace RedlineGarage.ViewModels;

// one row in the "parts used this visit" staging list
public class StagedPart : INotifyPropertyChanged
{
    public Part Part { get; }
    public int PartId => Part.Id;
    public string PartName => Part.Name;

    private int _quantity = 1;
    public int Quantity
    {
        get => _quantity;
        set { _quantity = value; OnPropertyChanged(); OnPropertyChanged(nameof(Summary)); OnPropertyChanged(nameof(HasEnoughStock)); }
    }

    public bool HasEnoughStock => Part.QuantityOnHand >= Quantity;
    public string Summary => $"{Part.QuantityOnHand} on hand · {(Part.UnitCost.HasValue ? Part.UnitCost.Value * Quantity : 0):C} est.";

    public StagedPart(Part part, int quantity)
    {
        Part = part;
        Quantity = quantity;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
// one row in the HISTORY grid: the log plus its rolled-up parts usage
public class HistoryRow
{
    public MaintenanceLog Log { get; }
    public string PartsSummary { get; }

    public HistoryRow(MaintenanceLog log, string partsSummary)
    {
        Log = log;
        PartsSummary = partsSummary;
    }

    // passthrough properties so the grid columns keep their simple bindings
    public DateTime Date => Log.Date;
    public int? Odometer => Log.Odometer;
    public string TaskName => Log.TaskName;
    public string WorkPerformedBy => Log.WorkPerformedBy;
    public decimal? Cost => Log.Cost;
    public string? Description => Log.Description;
    public bool HasParts => !string.IsNullOrEmpty(PartsSummary);
}

public class MaintenanceViewModel : INotifyPropertyChanged
{
    public ObservableCollection<Motorcycle> Bikes { get; } = new();
    public ObservableCollection<Shop> Shops { get; } = new();
    public ObservableCollection<HistoryRow> Logs { get; } = new();
    public ObservableCollection<ServiceSchedule> Schedules { get; } = new();
    public ObservableCollection<Part> Parts { get; } = new();
    public ObservableCollection<StagedPart> StagedParts { get; } = new();
    public RelayCommand AttachPartsCommand { get; }
    public string[] WhoOptions { get; } = { "Self", "Shop" };

    public Motorcycle? SelectedBike { get; private set; }

    // the form's entry — ALWAYS swapped for a fresh instance after a save (CurrentEntry lesson)
    private MaintenanceLog _newEntry = new();
    public MaintenanceLog NewEntry
    {
        get => _newEntry;
        set { _newEntry = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsEditing)); }
    }

    public bool IsEditing => NewEntry.Id != 0;

    // ---- shops editor ----
    private Shop _currentShop = new();
    public Shop CurrentShop
    {
        get => _currentShop;
        set { _currentShop = value; OnPropertyChanged(); }
    }

    private Shop? _selectedShop;
    public Shop? SelectedShop
    {
        get => _selectedShop;
        set { _selectedShop = value; OnPropertyChanged(); }
    }

    // ---- parts staging ----
    private Part? _selectedPart;
    public Part? SelectedPart
    {
        get => _selectedPart;
        set { _selectedPart = value; OnPropertyChanged(); }
    }

    private string _stagedQty = "1";
    public string StagedQty
    {
        get => _stagedQty;
        set { _stagedQty = value; OnPropertyChanged(); }
    }

    private string _statusMessage = "Pick a bike, fill the form, tally any parts used, then LOG IT.";
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    private MaintenanceLog? _selectedLog;
    public MaintenanceLog? SelectedLog
    {
        get => _selectedLog;
        set { _selectedLog = value; OnPropertyChanged(); }
    }

    public RelayCommand AddEntryCommand { get; }        // LOG IT (adds or saves the edit)
    public RelayCommand CancelEditCommand { get; }
    public RelayCommand LoadForEditCommand { get; }
    public RelayCommand DeleteLogCommand { get; }
    public RelayCommand StagePartCommand { get; }
    public RelayCommand AddScheduleCommand { get; }
    public RelayCommand SaveSchedulesCommand { get; }
    public RelayCommand NewShopCommand { get; }
    public RelayCommand SaveShopCommand { get; }
    public RelayCommand DeleteShopCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public MaintenanceViewModel()
    {
        AddEntryCommand = new RelayCommand(AddEntry);
        CancelEditCommand = new RelayCommand(CancelEdit);
        LoadForEditCommand = new RelayCommand(LoadForEdit);
        DeleteLogCommand = new RelayCommand(DeleteLog);
        StagePartCommand = new RelayCommand(StagePart);
        AttachPartsCommand = new RelayCommand(AttachPartsToSelectedLog);
        AddScheduleCommand = new RelayCommand(AddSchedule);
        SaveSchedulesCommand = new RelayCommand(SaveSchedules);
        NewShopCommand = new RelayCommand(NewShop);
        SaveShopCommand = new RelayCommand(SaveShop);
        DeleteShopCommand = new RelayCommand(DeleteShop);

        using var db = new GarageDbContext();
        foreach (var b in db.Motorcycles.Where(b => b.IsActive)) Bikes.Add(b);
        foreach (var s in db.Shops.OrderBy(s => s.Name)) Shops.Add(s);
        foreach (var p in db.Parts.OrderBy(p => p.Name)) Parts.Add(p);
    }

    public void SelectBike(Motorcycle bike)
    {
        SelectedBike = bike;
        LoadLogs();
        LoadSchedules();
        LoadParts();
    }

    // tab-refresh entry point (IRefreshable)
    public void Reload()
    {
        Bikes.Clear();
        Shops.Clear();
        Parts.Clear();
        using var db = new GarageDbContext();
        foreach (var b in db.Motorcycles.Where(b => b.IsActive)) Bikes.Add(b);
        foreach (var s in db.Shops.OrderBy(s => s.Name)) Shops.Add(s);
        foreach (var p in db.Parts.OrderBy(p => p.Name)) Parts.Add(p);
        if (SelectedBike != null)
        {
            LoadLogs();
            LoadSchedules();
            StatusMessage = "Refreshed.";
        }
    }

    private void LoadLogs()
    {
        Logs.Clear();
        if (SelectedBike == null) return;

        using var db = new GarageDbContext();
        var bikeLogs = db.MaintenanceLogs
            .Where(l => l.MotorcycleId == SelectedBike.Id)
            .OrderByDescending(l => l.Date).ThenByDescending(l => l.Odometer)
            .ToList();

        // roll up each log's ledger rows into "2× Oil Filter, 1× Sprocket" text
        var logIds = bikeLogs.Select(l => l.Id).ToList();
        var usages = db.PartUsages
            .Include(u => u.Part)
            .Where(u => u.MaintenanceLogId != null && logIds.Contains(u.MaintenanceLogId.Value))
            .ToList();

        var summaryByLog = usages
            .GroupBy(u => u.MaintenanceLogId!.Value)
            .ToDictionary(
                g => g.Key,
                g => string.Join(", ",
                    g.GroupBy(u => u.Part.Name)
                     .Select(pg => $"{-1 * pg.Sum(u => u.QuantityUsed)}× {pg.Key}")));

        foreach (var log in bikeLogs)
            Logs.Add(new HistoryRow(
                log,
                summaryByLog.TryGetValue(log.Id, out var s) ? s : ""));
    }

    private void LoadParts()
    {
        Parts.Clear();
        using var db = new GarageDbContext();
        foreach (var p in db.Parts.OrderBy(p => p.Name)) Parts.Add(p);
    }

    // ---- parts staging ----

    private void StagePart()
    {
        if (SelectedPart == null)
        {
            StatusMessage = "Pick a part to stage first.";
            return;
        }
        if (!int.TryParse(StagedQty, out int qty) || qty < 1)
        {
            StatusMessage = "QTY must be a whole number of 1 or more.";
            return;
        }

        // staging the same part twice just bumps the quantity
        var existing = StagedParts.FirstOrDefault(sp => sp.PartId == SelectedPart.Id);
        if (existing != null)
        {
            existing.Quantity += qty;
            StatusMessage = $"{existing.PartName} now staged × {existing.Quantity}.";
            return;
        }

        StagedParts.Add(new StagedPart(SelectedPart, qty));
        StatusMessage = $"Staged {SelectedPart.Name} × {qty}. It commits when you hit LOG IT.";
    }

    // attach staged parts to an EXISTING log — the "forgot to add it at the time" path
    private void AttachPartsToSelectedLog()
    {
        if (SelectedLog == null)
        {
            StatusMessage = "Click a history row first — parts attach to the selected log.";
            return;
        }
        if (StagedParts.Count == 0)
        {
            StatusMessage = "Nothing staged — pick a part and hit ＋ STAGE PART first.";
            return;
        }

        var shortParts = StagedParts.Where(sp => !sp.HasEnoughStock).ToList();
        var toConsume = StagedParts.Where(sp => sp.HasEnoughStock).ToList();
        if (toConsume.Count == 0)
        {
            StatusMessage = "Every staged part is short on stock — fix the qtys first.";
            return;
        }

        using var db = new GarageDbContext();
        var log = db.MaintenanceLogs.Find(SelectedLog.Id);
        if (log == null) return;

        foreach (var staged in toConsume)
        {
            var part = db.Parts.Find(staged.PartId);
            if (part == null) continue;
            part.QuantityOnHand -= staged.Quantity;
            db.PartUsages.Add(new PartUsage
            {
                PartId = part.Id,
                MotorcycleId = log.MotorcycleId,
                MaintenanceLogId = log.Id,
                QuantityUsed = -staged.Quantity,          // signed: consume
                DateUsed = log.Date,
                Notes = $"attached after the fact: {log.TaskName}"
            });
        }
        db.SaveChanges();

        foreach (var staged in toConsume)
            StagedParts.Remove(staged);

        LoadLogs();
        LoadParts();

        if (shortParts.Count > 0)
        {
            string names = string.Join(", ", shortParts
                .Select(sp => $"{sp.PartName} (only {sp.Part.QuantityOnHand} on hand)"));
            StatusMessage = $"Attached some parts to log #{log.Id}, but NOT consumed: {names}. Fix the qty or REMOVE.";
        }
        else
        {
            StatusMessage = $"Attached {toConsume.Count} part type(s) to log #{log.Id} (\"{log.TaskName}\").";
        }
    }

    public void RemoveStaged(StagedPart staged)
    {
        StagedParts.Remove(staged);
        StatusMessage = $"Removed {staged.PartName} from the list.";
    }       

    // ---- LOG IT: save the log, consume sufficient staged parts ----

    private void AddEntry()
    {
        if (SelectedBike == null)
        {
            StatusMessage = "Pick a bike first.";
            return;
        }
        if (string.IsNullOrWhiteSpace(NewEntry.TaskName))
        {
            StatusMessage = "TASK is mandatory — give the entry a name before logging.";
            return;
        }

        // Self ⇒ no shop association
        if (NewEntry.WorkPerformedBy == "Self") NewEntry.ShopId = null;
        NewEntry.MotorcycleId = SelectedBike.Id;

        var shortParts = StagedParts.Where(sp => !sp.HasEnoughStock).ToList();

        using var db = new GarageDbContext();
        if (NewEntry.Id == 0)
            db.MaintenanceLogs.Add(NewEntry);
        else
            db.MaintenanceLogs.Update(NewEntry);
        db.SaveChanges();
        int logId = NewEntry.Id;
        var logDate = NewEntry.Date;
        string taskName = NewEntry.TaskName;

        // consume the parts that have enough stock; skip the short ones
        int consumedTypes = 0;
        foreach (var staged in StagedParts.Where(sp => sp.HasEnoughStock).ToList())
        {
            var part = db.Parts.Find(staged.PartId);
            if (part == null) continue;
            part.QuantityOnHand -= staged.Quantity;
            db.PartUsages.Add(new PartUsage
            {
                PartId = part.Id,
                MotorcycleId = SelectedBike.Id,
                MaintenanceLogId = logId,
                QuantityUsed = -staged.Quantity,          // signed: consume
                DateUsed = logDate,
                Notes = $"during maintenance: {taskName}"
            });
            consumedTypes++;
        }
        db.SaveChanges();

        // clear the consumed rows, KEEP the short ones so the qty can be fixed
        foreach (var staged in StagedParts.Where(sp => sp.HasEnoughStock).ToList())
            StagedParts.Remove(staged);

        // fresh instance for the next entry (CurrentEntry lesson — never reuse)
        bool wasEditing = NewEntry.Id != 0;
        NewEntry = new MaintenanceLog { Date = logDate, WorkPerformedBy = "Self" };
        LoadLogs();
        LoadParts();

        // point the history selection at the log we just saved (attaching leftovers
        // to it is then one click)
        SelectedLog = Logs.Where(r => r.Log.Id == logId).Select(r => r.Log).FirstOrDefault();

        if (shortParts.Count > 0)
        {
            string names = string.Join(", ", shortParts
                .Select(sp => $"{sp.PartName} (only {sp.Part.QuantityOnHand} on hand)"));
            StatusMessage = "Saved, but NOT consumed: " + names
                + ". Fix the qty in the list, then hit ATTACH TO SELECTED LOG (it's already "
                + "pointing at this entry) — or REMOVE it.";
        }
        else
        {
            string partsNote = consumedTypes == 0
                ? "no parts were staged"
                : $"{consumedTypes} part type(s) consumed";
            StatusMessage = wasEditing
                ? $"Saved changes to log #{logId} (\"{taskName}\") — {partsNote}."
                : $"Logged \"{taskName}\" — {partsNote}.";
            StagedParts.Clear();
        }
    }

    // ---- edit / delete history entries ----

    private void LoadForEdit()
    {
        if (SelectedLog == null)
        {
            StatusMessage = "Click a history row first, then EDIT.";
            return;
        }

        // copy into a FRESH instance (detach from the grid's entity)
        NewEntry = new MaintenanceLog
        {
            Id = SelectedLog.Id,
            MotorcycleId = SelectedLog.MotorcycleId,
            Date = SelectedLog.Date,
            Odometer = SelectedLog.Odometer,
            TaskName = SelectedLog.TaskName,
            Description = SelectedLog.Description,
            Cost = SelectedLog.Cost,
            HoursSpent = SelectedLog.HoursSpent,
            Notes = SelectedLog.Notes,
            WorkPerformedBy = SelectedLog.WorkPerformedBy,
            ShopId = SelectedLog.ShopId
        };
        StatusMessage = $"Editing log #{SelectedLog.Id} — LOG IT saves your changes, CANCEL EDIT aborts.";
    }

    private void CancelEdit()
    {
        NewEntry = new MaintenanceLog { Date = DateTime.Today, WorkPerformedBy = "Self" };
        StagedParts.Clear();
        StatusMessage = "Edit cancelled — fresh entry form.";
    }

    // dashboard MARK DONE lands here: start a fresh entry for a due task.
    // Creates a REAL log when saved — cost, parts staging, notes all available.
    public void PrefillEntry(string taskName)
    {
        NewEntry = new MaintenanceLog
        {
            TaskName = taskName,
            Date = DateTime.Today,
            Odometer = SelectedBike?.Odometer,
            WorkPerformedBy = "Self"
        };
        OnPropertyChanged(nameof(NewEntry));
        StatusMessage = $"MARK DONE: pre-filled \"{taskName}\" — add cost/parts if any, then LOG IT to record the completion.";
    }

    private void DeleteLog()
    {
        if (SelectedLog == null)
        {
            StatusMessage = "Click a history row first, then DELETE LOG.";
            return;
        }

        using var db = new GarageDbContext();
        var log = db.MaintenanceLogs.Find(SelectedLog.Id);
        if (log == null) return;

        // reverse any parts this log consumed (DeleteProject pattern):
        // restore stock, remove the ledger rows, then the log itself
        var usages = db.PartUsages.Where(u => u.MaintenanceLogId == log.Id).ToList();
        foreach (var u in usages)
        {
            var part = db.Parts.Find(u.PartId);
            if (part != null) part.QuantityOnHand += -u.QuantityUsed;
        }
        db.PartUsages.RemoveRange(usages);
        db.MaintenanceLogs.Remove(log);
        db.SaveChanges();

        int restoredCount = usages.Count;
        SelectedLog = null;
        LoadLogs();
        LoadParts();
        StatusMessage = restoredCount > 0
            ? $"Deleted log and returned {restoredCount} part usage row(s) to stock."
            : "Log deleted (no parts were tied to it).";
    }

    // ---- shops editor ----

    private void NewShop()
    {
        CurrentShop = new Shop();
        StatusMessage = "New shop — type a name (phone/city/notes optional) and hit SAVE SHOP.";
    }

    private void SaveShop()
    {
        if (string.IsNullOrWhiteSpace(CurrentShop.Name))
        {
            StatusMessage = "Shop NAME is mandatory.";
            return;
        }

        // duplicate-name guard (a different shop with the same name)
        if (Shops.Any(s => s.Id != CurrentShop.Id
                        && string.Equals(s.Name, CurrentShop.Name, StringComparison.OrdinalIgnoreCase)))
        {
            StatusMessage = $"\"{CurrentShop.Name}\" already exists — pick another name.";
            return;
        }

        using var db = new GarageDbContext();
        if (CurrentShop.Id == 0)
            db.Shops.Add(CurrentShop);
        else
            db.Shops.Update(CurrentShop);
        db.SaveChanges();

        Shops.Clear();
        foreach (var s in db.Shops.OrderBy(s => s.Name)) Shops.Add(s);
        StatusMessage = $"Saved shop “{CurrentShop.Name}”.";
        CurrentShop = new Shop();
    }

    private void DeleteShop()
    {
        if (CurrentShop.Id == 0)
        {
            StatusMessage = "Click a shop in the list to load it, then DELETE SHOP.";
            return;
        }

        using var db = new GarageDbContext();
        int id = CurrentShop.Id;

        // a shop referenced by logs can't go — the FK would dangle
        int refCount = db.MaintenanceLogs.Count(l => l.ShopId == id);
        if (refCount > 0)
        {
            StatusMessage = $"Can't delete “{CurrentShop.Name}” — {refCount} log entry(s) still name this shop.";
            return;
        }

        var shop = db.Shops.Find(id);
        if (shop != null) db.Shops.Remove(shop);
        db.SaveChanges();

        Shops.Clear();
        foreach (var s in db.Shops.OrderBy(s => s.Name)) Shops.Add(s);
        StatusMessage = "Shop deleted.";
        CurrentShop = new Shop();
    }

    // ---- schedules (unchanged batch-save grid from v0.3.0) ----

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
            if (string.IsNullOrWhiteSpace(s.TaskName)) continue;   // skip blank rows
            if (s.Id == 0) db.ServiceSchedules.Add(s);
            else db.ServiceSchedules.Update(s);
        }
        db.SaveChanges();
        LoadSchedules();
    }

    // remove a schedule row — the accidental/typo/stale cleanup path.
    // Unsaved rows (Id 0, added but never saved) just leave the grid;
    // saved rows are deleted from the DB. Schedules are rules, not records —
    // deleting one never touches logs or ledger history.
    public void RemoveSchedule(ServiceSchedule schedule)
    {
        if (schedule == null) return;

        if (schedule.Id == 0)
        {
            Schedules.Remove(schedule);
            StatusMessage = "Removed the unsaved schedule row.";
            return;
        }

        using var db = new GarageDbContext();
        var row = db.ServiceSchedules.Find(schedule.Id);
        if (row != null) db.ServiceSchedules.Remove(row);
        db.SaveChanges();

        Schedules.Remove(schedule);
        StatusMessage = $"Deleted schedule \"{schedule.TaskName}\" — dashboard tile for it is gone on next refresh.";
    }
}