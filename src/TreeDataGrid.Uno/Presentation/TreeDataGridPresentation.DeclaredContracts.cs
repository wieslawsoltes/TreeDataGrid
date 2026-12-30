using System;
using System.Collections.Generic;
using System.ComponentModel;
using TreeDataGrid.Controls.Uno.Selection;
using IColumn = TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumn;

namespace TreeDataGrid.Controls.Uno.Presentation;

public sealed partial class TreeDataGridPresentation<TModel> where TModel : class
{
    // Restore the generic presenter's portable declaration owners, without a
    // second source, selection projection, event store or subscription lifetime.
    public override object SourceIdentity => base.SourceIdentity;
    public override bool IsHierarchical => base.IsHierarchical;
    public override bool IsSorted => base.IsSorted;
    public override bool CanSelectMultiple => base.CanSelectMultiple;
    public override bool HasRowSelection => base.HasRowSelection;
    public override object? SelectedItem => base.SelectedItem;
    public override IReadOnlyList<object?>? SelectedItems => base.SelectedItems;
    public override ITreeDataGridSelectionInteraction? SelectionInteraction => base.SelectionInteraction;

    public override event PropertyChangedEventHandler? PropertyChanged
    {
        add => base.PropertyChanged += value;
        remove => base.PropertyChanged -= value;
    }

    public override event Action? Sorted
    {
        add => base.Sorted += value;
        remove => base.Sorted -= value;
    }

    public override bool SortBy(IColumn column, ListSortDirection direction) => base.SortBy(column, direction);
    public override bool SortBy(IReadOnlyList<TreeDataGridSortDescription> descriptions) => base.SortBy(descriptions);
    public override void ClearSort() => base.ClearSort();
    public override void ClearSelection() => base.ClearSelection();
    public override void SelectBatch(IReadOnlyList<global::TreeDataGrid.Abstractions.IndexPath> indexes) => base.SelectBatch(indexes);
    public override global::TreeDataGrid.Abstractions.IndexPath FindModelIndex(object? model) => base.FindModelIndex(model);
    public override void ExpandAncestors(global::TreeDataGrid.Abstractions.IndexPath indexPath) => base.ExpandAncestors(indexPath);
}
