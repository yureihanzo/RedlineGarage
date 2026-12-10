using Microsoft.EntityFrameworkCore;
using RedlineGarage.Data;
using RedlineGarage.Views;
using System.Windows;
using System.Windows.Controls;

namespace RedlineGarage;

public partial class MainWindow : Window
{
    public string AppTitle { get; set; } = "SIMS CORSE";

    public MainWindow()
    {
        InitializeComponent();
        try
        {
            using var db = new GarageDbContext();            
            var title = db.Settings
                .FirstOrDefault(s => s.Key == "AppTitle")?.Value;
            if (!string.IsNullOrWhiteSpace(title)) AppTitle = title.ToUpper();
        }
        catch { /* DB not reachable — keep default title */ }
        DataContext = this;
    }

    private void TabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is TabControl tc && tc.SelectedItem is TabItem tab)
        {
            System.Diagnostics.Debug.WriteLine($"TAB SWITCH -> header: {tab.Header}, content type: {tab.Content?.GetType().Name ?? "NULL"}");
            if (tab.Content is IRefreshable r)
            {
                System.Diagnostics.Debug.WriteLine($"   -> refreshing {tab.Header}");
                r.Refresh();
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"   -> {tab.Header} does NOT implement IRefreshable");
            }
        }
    }
}