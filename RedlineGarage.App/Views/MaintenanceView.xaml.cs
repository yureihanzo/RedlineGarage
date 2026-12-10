// MaintenanceView.xaml.cs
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

    private void BikePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BikePicker.SelectedItem is Motorcycle bike)
            _vm.SelectBike(bike);
    }

    public void Refresh()
    {
        if (BikePicker.SelectedItem is Motorcycle bike) _vm.SelectBike(bike);
    }
}