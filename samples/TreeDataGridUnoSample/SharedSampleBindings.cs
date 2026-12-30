using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using TreeDataGridDemo.Models;
using TreeDataGrid.Controls.Uno;
using TreeDataGridUnoSample.Demo.ViewModels;

namespace TreeDataGridUnoSample;

internal static class SharedSampleBindings
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        // A genuinely empty collection has no sample object from which to infer
        // the model type. Preserve that contract without enumerating interfaces.
        TreeDataGridBindingRegistry.RegisterCollection<ObservableCollection<Person>, Person>();
        TreeDataGridBindingRegistry.RegisterCollection<ObservableCollection<DragDropItem>, DragDropItem>();
        TreeDataGridBindingRegistry.RegisterCollection<ObservableCollection<FileTreeNodeModel>, FileTreeNodeModel>();
        TreeDataGridBindingRegistry.RegisterCollection<ObservableCollection<ShowcaseTaskItem>, ShowcaseTaskItem>();
        TreeDataGridBindingRegistry.RegisterCollection<DeclarativeShowcasePageViewModel.ResettableObservableCollection<ShowcaseTaskItem>, ShowcaseTaskItem>();
        TreeDataGridBindingRegistry.RegisterCollection<ObservableCollection<AssaySample>, AssaySample>();

        TreeDataGridBindingRegistry.RegisterProperty<ShowcaseCategoryInfo, string>(nameof(ShowcaseCategoryInfo.Name), static x => x.Name);
        TreeDataGridBindingRegistry.RegisterProperty<ShowcaseCategoryInfo, int>(nameof(ShowcaseCategoryInfo.Priority), static x => x.Priority);
        TreeDataGridBindingRegistry.RegisterProperty<ShowcaseTaskItem, int>(nameof(ShowcaseTaskItem.Id), static x => x.Id);
        TreeDataGridBindingRegistry.RegisterProperty<ShowcaseTaskItem, string>(nameof(ShowcaseTaskItem.Title), static x => x.Title);
        TreeDataGridBindingRegistry.RegisterProperty<ShowcaseTaskItem, string>(nameof(ShowcaseTaskItem.Owner), static x => x.Owner, static (x, v) => x.Owner = v);
        TreeDataGridBindingRegistry.RegisterProperty<ShowcaseTaskItem, ShowcaseCategoryInfo>(nameof(ShowcaseTaskItem.Category), static x => x.Category);
        TreeDataGridBindingRegistry.RegisterProperty<ShowcaseTaskItem, int>(nameof(ShowcaseTaskItem.Progress), static x => x.Progress, static (x, v) => x.Progress = v);
        TreeDataGridBindingRegistry.RegisterProperty<ShowcaseTaskItem, bool>(nameof(ShowcaseTaskItem.IsPinned), static x => x.IsPinned, static (x, v) => x.IsPinned = v);

        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, string>(nameof(AssaySample.WellId), static x => x.WellId);
        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, string>(nameof(AssaySample.Name), static x => x.Name);
        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, string>(nameof(AssaySample.RowTypeLabel), static x => x.RowTypeLabel);
        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, string>(nameof(AssaySample.Marker), static x => x.Marker, static (x, v) => x.Marker = v);
        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, double>(nameof(AssaySample.Threshold), static x => x.Threshold, static (x, v) => x.Threshold = v);
        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, bool>(nameof(AssaySample.QcPassed), static x => x.QcPassed, static (x, v) => x.QcPassed = v);
        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, bool>(nameof(AssaySample.IsLocked), static x => x.IsLocked, static (x, v) => x.IsLocked = v);
        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, bool>(nameof(AssaySample.CanEditMarker), static x => x.CanEditMarker);
        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, bool>(nameof(AssaySample.CanEditThreshold), static x => x.CanEditThreshold);
        TreeDataGridBindingRegistry.RegisterProperty<AssaySample, bool>(nameof(AssaySample.CanToggleQc), static x => x.CanToggleQc);
    }
}
