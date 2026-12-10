// DashboardView.xaml.cs
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RedlineGarage.Core.Models;
using RedlineGarage.ViewModels;

namespace RedlineGarage.Views;

public partial class DashboardView : UserControl, IRefreshable
{
    private readonly DashboardViewModel _vm = new();

    public DashboardView()
    {
        InitializeComponent();
        DataContext = _vm;
        // double-click a suggestion to accept it as a schedule
        SuggestionsList.MouseDoubleClick += (s, e) =>
        {
            if (SuggestionsList.SelectedItem is string task && !string.IsNullOrWhiteSpace(task))
                _vm.AddScheduleFromSuggestion(task);
        };
    }

    public void Refresh() => _vm.Refresh();

    private void BikePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BikePicker.SelectedItem is Motorcycle bike)
            _vm.SelectBike(bike);
    }
}