using System.Windows;
using System.Windows.Controls;
using RedlineGarage.Core.Models;
using RedlineGarage.ViewModels;

namespace RedlineGarage.Views;

public partial class MaintenanceView : UserControl, IRefreshable
{
    private readonly MaintenanceViewModel _vm = new();

    public MaintenanceView()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    public void Refresh()
    {
        _vm.Reload();

        // dashboard MARK DONE handoff: select that bike, pre-fill the entry form
        if (RedlineGarage.Helpers.PendingPrefill.TryTake(out int bikeId, out string taskName))
        {
            var bike = BikePicker.Items.OfType<Motorcycle>()
                .FirstOrDefault(b => b.Id == bikeId);
            if (bike != null)
            {
                BikePicker.SelectedItem = bike;   // fires SelectBike via the picker
                _vm.PrefillEntry(taskName);
            }
        }
    }

    private void BikePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BikePicker.SelectedItem is Motorcycle bike)
            _vm.SelectBike(bike);
    }

    private void HistoryGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _vm.SelectedLog = (HistoryGrid.SelectedItem as HistoryRow)?.Log;
    }

    private void RemoveStaged_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.DataContext is StagedPart staged)
            _vm.RemoveStaged(staged);
    }

    private void RemoveSchedule_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el && el.DataContext is ServiceSchedule s)
            _vm.RemoveSchedule(s);
    }

    private void ShopsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ShopsList.SelectedItem is Shop shop)
        {
            // fresh instance — don't bind the form directly to the shared list item
            _vm.CurrentShop = new Shop
            {
                Id = shop.Id,
                Name = shop.Name,
                Phone = shop.Phone,
                City = shop.City,
                Notes = shop.Notes
            };
        }
    }

    // right-click shortcuts on history rows
    private void EditLogMenu_Click(object sender, RoutedEventArgs e)
        => _vm.LoadForEditCommand.Execute(null);

    private void DeleteLogMenu_Click(object sender, RoutedEventArgs e)
        => _vm.DeleteLogCommand.Execute(null);
}