using System.ComponentModel;
using System.Linq;
using Avalonia.Input;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGridDemo.Models;
using TreeDataGridDemo.ViewModels;
using Xunit;

namespace TreeDataGridDemo.Tests;

public class DeclarativeShowcasePageViewModelTests
{
    [Fact]
    public void Showcase_Filter_Selection_And_Header_Toggles_Work()
    {
        var vm = new DeclarativeShowcasePageViewModel();

        Assert.Equal(250, vm.VisibleItems.Count);
        Assert.NotNull(vm.ItemsSource);

        vm.ToggleOwnerHeader();
        Assert.Equal("Assigned Engineer", vm.OwnerColumnHeader);
        vm.ToggleOwnerHeader();
        Assert.Equal("Owner", vm.OwnerColumnHeader);

        vm.SelectTopThree();
        Assert.Equal(3, vm.SelectedTasks.Count);
        Assert.NotNull(vm.SelectedTask);
        Assert.Contains("3 total", vm.SelectionSummary);

        vm.FilterText = "Performance";
        Assert.All(vm.VisibleItems, item => Assert.Equal("Performance", item.Category.Name));

        vm.UseEmptyItemsSource = true;
        Assert.Null(vm.ItemsSource);
        vm.UseEmptyItemsSource = false;
        Assert.Same(vm.VisibleItems, vm.ItemsSource);
    }

    [Fact]
    public void Showcase_Activation_Pin_And_Cancelable_Sort_Work()
    {
        var vm = new DeclarativeShowcasePageViewModel();
        var item = vm.VisibleItems.First();
        var initiallyPinned = item.IsPinned;

        vm.TogglePinCommand.Execute(item);
        Assert.Equal(!initiallyPinned, item.IsPinned);
        Assert.Contains("Toggled pin", vm.LastActivationLog);

        vm.RowActivationCommand.Execute(item);
        Assert.Contains("Activated Task", vm.LastActivationLog);

        var column = new TextColumn<ShowcaseTaskItem, string>("Title", x => x.Title);
        var args = new TreeDataGridColumnSortingEventArgs(
            TreeDataGrid.Controls.A.TreeDataGrid.ColumnSortingEvent,
            null,
            column,
            0,
            "Title",
            null,
            ListSortDirection.Ascending,
            KeyModifiers.None);

        vm.BlockSorting = true;
        vm.RecordColumnSorting(args);
        Assert.True(args.Cancel);
        Assert.Contains("Canceled sort", vm.LastSortLog);
    }
}
