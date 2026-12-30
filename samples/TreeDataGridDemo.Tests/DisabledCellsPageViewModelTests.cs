using System.Linq;
using TreeDataGridDemo.Models;
using TreeDataGridDemo.ViewModels;
using Xunit;

namespace TreeDataGridDemo.Tests;

public class DisabledCellsPageViewModelTests
{
    [Fact]
    public void Assay_Row_Types_And_Lock_Toggles_Update_Cell_Enabled_Flags()
    {
        var vm = new DisabledCellsPageViewModel();

        Assert.NotEmpty(vm.Items);
        Assert.Equal(7, vm.Source.Columns.Count);

        var sample = vm.Items.First(x => x.RowType == AssayRowType.Sample);
        var control = vm.Items.First(x => x.RowType == AssayRowType.Control);
        var blank = vm.Items.First(x => x.RowType == AssayRowType.Blank);

        Assert.True(sample.CanEditMarker);
        Assert.True(sample.CanEditThreshold);
        Assert.True(sample.CanToggleQc);

        Assert.False(control.CanEditMarker);
        Assert.True(control.CanEditThreshold);
        Assert.True(control.CanToggleQc);

        Assert.False(blank.CanEditMarker);
        Assert.False(blank.CanEditThreshold);
        Assert.False(blank.CanToggleQc);

        vm.LockControlRows = true;
        Assert.True(control.IsLocked);
        Assert.False(control.CanEditThreshold);
        Assert.False(control.CanToggleQc);

        vm.CycleRowType(sample);
        Assert.Equal(AssayRowType.Control, sample.RowType);
        Assert.False(sample.CanEditMarker);
    }
}
