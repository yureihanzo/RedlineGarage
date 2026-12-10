using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using RedlineGarage.Core.Helpers;
using RedlineGarage.Core.Models;
using RedlineGarage.Data;

namespace RedlineGarage.ViewModels;

public class LinksViewModel : INotifyPropertyChanged
{
    public ObservableCollection<WebLink> Links { get; } = new();
    public string[] CategoryOptions { get; } = { "Parts", "Forum", "Manual", "Reference" };

    private WebLink? _selectedLink;
    public WebLink? SelectedLink
    {
        get => _selectedLink;
        set { _selectedLink = value; OnPropertyChanged(); }
    }

    private string _statusMessage = "ADD a link, type its details, SAVE ALL. Double-click or OPEN to launch. File paths (C:\\…) work too.";
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public RelayCommand AddCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand OpenCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? n = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    public LinksViewModel()
    {
        AddCommand = new RelayCommand(AddLink);
        SaveCommand = new RelayCommand(SaveAll);
        DeleteCommand = new RelayCommand(DeleteSelected);
        OpenCommand = new RelayCommand(OpenSelected);
        Load();
    }

    public void Load()
    {
        Links.Clear();
        using var db = new GarageDbContext();
        foreach (var l in db.WebLinks
                     .OrderBy(l => l.SortOrder).ThenBy(l => l.Category).ThenBy(l => l.Title))
            Links.Add(l);
    }

    private void AddLink()
    {
        var link = new WebLink { Title = "New link", Category = "Parts", SortOrder = Links.Count };
        Links.Add(link);
        StatusMessage = "New row added — type the title and path or URL, then SAVE ALL.";
    }

    // a link can be a web address OR a local file path (parts-catalogue PDFs etc.)
    private static bool LooksLikeLocalPath(string url) =>
        url.StartsWith("file:///", StringComparison.OrdinalIgnoreCase)
        || url.StartsWith(@"\\", StringComparison.Ordinal)                       // UNC \\server\share
        || (url.Length >= 3 && char.IsLetter(url[0]) && url[1] == ':'
            && (url[2] == '\\' || url[2] == '/'));                              // C:\ or C:/

    private void SaveAll()
    {
        using var db = new GarageDbContext();
        foreach (var l in Links)
        {
            if (string.IsNullOrWhiteSpace(l.Title) || string.IsNullOrWhiteSpace(l.Url)) continue;
            if (!LooksLikeLocalPath(l.Url)
                && !l.Url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                && !l.Url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                l.Url = "https://" + l.Url;      // forgive missing scheme — web addresses only
            }
            if (l.Id == 0) db.WebLinks.Add(l);
            else db.WebLinks.Update(l);
        }
        db.SaveChanges();
        Load();
        StatusMessage = "Links saved.";
    }

    private void DeleteSelected()
    {
        if (SelectedLink == null)
        {
            StatusMessage = "Click a link row first.";
            return;
        }
        if (SelectedLink.Id != 0)
        {
            using var db = new GarageDbContext();
            var link = db.WebLinks.Find(SelectedLink.Id);
            if (link != null) db.WebLinks.Remove(link);
            db.SaveChanges();
        }
        Load();
        StatusMessage = "Link deleted.";
    }

    public void OpenSelected()
    {
        if (SelectedLink == null)
        {
            StatusMessage = "Click a link row first (or double-click it).";
            return;
        }
        try
        {
            // UseShellExecute opens EITHER a URL in the browser OR a file in its default app
            Process.Start(new ProcessStartInfo(SelectedLink.Url) { UseShellExecute = true });
            StatusMessage = $"Opening {SelectedLink.Title}…";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Couldn't open: {ex.Message}";
        }
    }
}