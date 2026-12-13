using System.Windows;
using System.Windows.Controls;
using RedlineGarage.Core.Models;
using RedlineGarage.ViewModels;

namespace RedlineGarage.Views;

public partial class InventoryView : UserControl, IRefreshable
{
    private readonly InventoryViewModel _vm = new();

    public InventoryView()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    public void Refresh()
    {
        _vm.Load();
        // keep the grid row and the detail pane pointing at the same, fresh part
        PartsGrid.SelectedItem = _vm.SelectedPart;
    }

    private void PartsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _vm.SelectedPart = PartsGrid.SelectedItem as Part;
    }

    private void DeletePart_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.SelectedPart == null || _vm.SelectedPart.Id == 0)
        {
            _vm.StatusMessage = "Click a saved part row first — nothing to delete.";
            return;
        }

        string name = string.IsNullOrWhiteSpace(_vm.SelectedPart.Name)
            ? "(unnamed part)"
            : _vm.SelectedPart.Name;
        var result = MessageBox.Show(
            $"Delete \"{name}\" and ALL of its stock-history ledger rows?\n\n" +
            "Maintenance/project records that used this part will lose that history. " +
            "This cannot be undone.",
            "Delete part",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        string message = "Deletion cancelled.";
        if (result == MessageBoxResult.Yes
            && _vm.DeleteSelectedPart(out message))
        {
            PartsGrid.SelectedItem = null;
        }
        _vm.StatusMessage = message;
    }
}