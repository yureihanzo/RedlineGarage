using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using RedlineGarage.Core.Models;
using RedlineGarage.ViewModels;

namespace RedlineGarage.Views;

public partial class DashboardView : UserControl, IRefreshable
{
    private readonly FleetDashboardViewModel _vm = new();

    public DashboardView()
    {
        InitializeComponent();
        DataContext = _vm;
        _vm.Suggestions.CollectionChanged += SuggestionsChanged;
    }

    // stateless fleet: full rebuild on every tab activation
    public void Refresh() => _vm.Reload();

    private void SuggestionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SuggestionsPanel.Visibility = _vm.Suggestions.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SuggestionsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SuggestionsList.SelectedItem is FleetTile tile)
            _vm.AddScheduleFromSuggestion(tile);
    }

    private void CloseSuggestions_Click(object sender, RoutedEventArgs e)
        => SuggestionsPanel.Visibility = Visibility.Collapsed;

    private void MarkDone_Click(object sender, RoutedEventArgs e)
    {
        // the tile carries its own bike — no shared selection to trust (v0.9.0 principle)
        if (sender is FrameworkElement el && el.DataContext is FleetTile tile)
        {
            RedlineGarage.Helpers.PendingPrefill.Put(tile.BikeId, tile.TaskName);

            var tabs = FindAncestor<TabControl>(this);
            if (tabs != null)
            {
                for (int i = 0; i < tabs.Items.Count; i++)
                    if (tabs.Items[i] is TabItem t && t.Header?.ToString() == "MAINTENANCE")
                    {
                        tabs.SelectedIndex = i;
                        break;
                    }
            }
        }
    }

    private static T? FindAncestor<T>(DependencyObject node) where T : DependencyObject
    {
        while (node != null)
        {
            if (node is T match) return match;
            node = VisualTreeHelper.GetParent(node);
        }
        return null;
    }
}