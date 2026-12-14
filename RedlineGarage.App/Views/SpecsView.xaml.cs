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
    }

    public void Refresh()
    {
        _vm.Reload();

        // re-point the combo at the re-picked instance — the VM has no
        // change-notification, so the picker won't follow on its own.
        // This fires SelectionChanged, which calls SelectBike → LoadSpecs.
        if (_vm.SelectedBike != null)
            BikePicker.SelectedItem = _vm.SelectedBike;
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
}