using System.Windows;
using System.Windows.Controls;
using RedlineGarage.Core.Models;
using RedlineGarage.ViewModels;

namespace RedlineGarage.Views;

public partial class SpecsView : UserControl, IRefreshable
{
    private readonly SpecsViewModel _vm = new();

    public SpecsView()
    {
        InitializeComponent();
        DataContext = _vm;
        Loaded += SpecsView_Loaded;
    }

    // WPF bug workaround: grouped views can lose XAML-defined column
    // widths on first measure. Reset + re-apply each width after load.
    private void SpecsView_Loaded(object sender, RoutedEventArgs e)
    {
        foreach (var col in SpecsGrid.Columns)
        {
            var w = col.Width;
            col.Width = new DataGridLength(0, DataGridLengthUnitType.Pixel);
            col.Width = w;
        }
    }

    private void BikePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BikePicker.SelectedItem is Motorcycle bike)
            _vm.SelectBike(bike);
    }

    private void SpecsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _vm.SelectedSpec = SpecsGrid.SelectedItem as SpecEntry;
    }

    public void Refresh()
    {
        if (BikePicker.SelectedItem is Motorcycle bike) _vm.SelectBike(bike);
    }
}