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

    private void MarkDone_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement el
            && el.DataContext is ScheduleTile tile
            && _vm.Bike is Motorcycle bike
            && !string.IsNullOrWhiteSpace(tile.TaskName))
        {
            RedlineGarage.Helpers.PendingPrefill.Put(bike.Id, tile.TaskName);

            // jump to the MAINTENANCE tab — refresh + prefill happen on arrival
            var tabs = FindAncestor<System.Windows.Controls.TabControl>(this);
            if (tabs != null)
            {
                for (int i = 0; i < tabs.Items.Count; i++)
                    if (tabs.Items[i] is System.Windows.Controls.TabItem t
                        && t.Header?.ToString() == "MAINTENANCE")
                    {
                        tabs.SelectedIndex = i;
                        break;
                    }
            }
        }
    }

    private static T? FindAncestor<T>(System.Windows.DependencyObject node) where T : System.Windows.DependencyObject
    {
        while (node != null)
        {
            if (node is T match) return match;
            node = System.Windows.Media.VisualTreeHelper.GetParent(node);
        }
        return null;
    }
}