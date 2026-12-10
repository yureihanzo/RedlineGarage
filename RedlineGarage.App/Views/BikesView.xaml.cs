using RedlineGarage.Core.Models;
using RedlineGarage.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace RedlineGarage.Views;

public partial class BikesView : UserControl, IRefreshable
{
    private readonly BikeListViewModel _vm = new();

    public BikesView()
    {
        InitializeComponent();
        DataContext = _vm;
        _vm.SelectedChanged += OnSelectedChanged;
    }

    private void OnSelectedChanged(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(() =>
        {
            BikeList.SelectedItem = _vm.Selected;
            FormPanel.DataContext = _vm.Selected;
        });
    }

    private void BikeList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BikeList.SelectedItem is Motorcycle bike)
        {
            _vm.Selected = bike;
            FormPanel.DataContext = bike;
        }
    }

    public void Refresh() => _vm.ReloadList();
}