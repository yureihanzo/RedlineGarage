using RedlineGarage.Core.Models;
using RedlineGarage.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace RedlineGarage.Views;

public partial class InventoryView : UserControl, IRefreshable
{
    private readonly InventoryViewModel _vm = new();

    public InventoryView()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    public void Refresh() => _vm.Load();

    private void PartsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _vm.SelectedPart = PartsGrid.SelectedItem as Part;
    }
}