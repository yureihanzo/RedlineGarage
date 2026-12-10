using System.Windows;
using System.Windows.Controls;
using RedlineGarage.Core.Models;
using RedlineGarage.ViewModels;

namespace RedlineGarage.Views;

public partial class ProjectsView : UserControl, IRefreshable
{
    private readonly ProjectsViewModel _vm = new();

    public ProjectsView()
    {
        InitializeComponent();
        DataContext = _vm;
    }

    public void Refresh() => _vm.Reload();

    private void BikePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (BikePicker.SelectedItem is Motorcycle bike)
            _vm.SelectBike(bike);
    }

    private void ProjectList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProjectList.SelectedItem is Project project)
        {
            _vm.SelectedProject = project;
        }
    }
}