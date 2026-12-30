using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using TreeDataGrid.Controls.A;
using TreeDataGridDemo.Models;
using TreeDataGridDemo.ViewModels;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGridDemo.Views
{
    public partial class DeclarativeShowcasePage : UserControl
    {
        public DeclarativeShowcasePage()
        {
            InitializeComponent();
        }

        private DeclarativeShowcasePageViewModel? ViewModel => DataContext as DeclarativeShowcasePageViewModel;

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }

        private void ToggleOwnerHeaderClick(object? sender, RoutedEventArgs e)
        {
            ViewModel?.ToggleOwnerHeader();
        }

        private void SelectTopThreeClick(object? sender, RoutedEventArgs e)
        {
            ViewModel?.SelectTopThree();
        }

        private void ClearSortClick(object? sender, RoutedEventArgs e)
        {
            this.FindControl<TreeDataGridControl>("ShowcaseGrid")?.ClearSort();
            if (ViewModel is { } vm)
                vm.LastSortLog = "Cleared sort via TreeDataGrid.ClearSort()";
        }

        private void ScrollToFirstClick(object? sender, RoutedEventArgs e)
        {
            ScrollToId(1);
        }

        private void ScrollToItem200Click(object? sender, RoutedEventArgs e)
        {
            ScrollToId(200);
        }

        private void ScrollToId(int id)
        {
            var grid = this.FindControl<TreeDataGridControl>("ShowcaseGrid");
            var item = ViewModel?.GetItemById(id);
            if (grid is not null && item is not null)
                grid.ScrollIntoView(item, focusRow: true);
        }

        private void ShowcaseGrid_ColumnSorting(object? sender, TreeDataGridColumnSortingEventArgs e)
        {
            ViewModel?.RecordColumnSorting(e);
        }

        private void TogglePinRowButtonClick(object? sender, RoutedEventArgs e)
        {
            if (sender is Control { DataContext: ShowcaseTaskItem item })
                ViewModel?.TogglePinCommand.Execute(item);
        }
    }
}
