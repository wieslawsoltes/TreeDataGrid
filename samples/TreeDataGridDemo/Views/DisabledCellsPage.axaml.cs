using Avalonia.Controls;
using Avalonia.Interactivity;
using TreeDataGridDemo.Models;
using TreeDataGridDemo.ViewModels;

namespace TreeDataGridDemo.Views;

public partial class DisabledCellsPage : UserControl
{
    public DisabledCellsPage()
    {
        InitializeComponent();
    }

    private void CycleSelectedRowTypeClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not DisabledCellsPageViewModel vm)
            return;

        var selected = CodeBehindGrid.SelectedItem as AssaySample
            ?? DeclarativeGrid.SelectedItem as AssaySample
            ?? (vm.Items.Count > 0 ? vm.Items[0] : null);
        vm.CycleRowType(selected);
    }

    private void ToggleAllLocksClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is DisabledCellsPageViewModel vm)
            vm.ToggleAllLocks();
    }
}
