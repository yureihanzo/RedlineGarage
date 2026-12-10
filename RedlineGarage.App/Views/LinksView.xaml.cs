// LinksView.xaml.cs
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using RedlineGarage.Core.Models;
using RedlineGarage.ViewModels;

namespace RedlineGarage.Views;

public partial class LinksView : UserControl, IRefreshable
{
    private readonly LinksViewModel _vm = new();

    public LinksView()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    public void Refresh() => _vm.Load();

    private void LinksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _vm.SelectedLink = LinksGrid.SelectedItem as WebLink;
    }

    private void LinksGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        _vm.OpenSelected();
    }
}