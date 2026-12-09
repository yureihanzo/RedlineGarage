using System.Windows;
using Microsoft.EntityFrameworkCore;
using RedlineGarage.Data;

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
}