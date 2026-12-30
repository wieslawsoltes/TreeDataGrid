using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia.Input;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Presentation;
using TreeDataGrid.Controls.A.Selection;
namespace TreeDataGrid.Controls.A.Adapters
{
    // Compatibility goes from the old source API into the control's presentation contract.
    internal sealed class LegacySourcePresentation : TreeDataGridPresentation
    {
        public LegacySourcePresentation(ITreeDataGridSource source) => Source = source;
        private ITreeDataGridRowSelectionModel? RowSelection => Source.Selection as ITreeDataGridRowSelectionModel;
        public override object SourceIdentity => Source;
        public override bool CanSelectMultiple => RowSelection?.SingleSelect == false;
        public override void Select(IndexPath index, bool replace)
        { if (RowSelection is not { } selection) return; if (replace) selection.SelectedIndex = index; else selection.Select(index); }
        public override void Deselect(IndexPath index) => RowSelection?.Deselect(index);
        public override bool IsSelected(IndexPath index) => RowSelection?.IsSelected(index) ?? false;
        public ITreeDataGridSource Source { get; }
        public override IColumns Columns => Source.Columns;
        public override ITreeDataGridRows Rows => Source.Rows;
        public override bool IsHierarchical => Source.IsHierarchical;
        public override bool IsSorted => Source.IsSorted;
        public override ITreeDataGridSelectionInteraction? SelectionInteraction => Source.Selection as ITreeDataGridSelectionInteraction;
        public override IReadOnlyList<object?>? SelectedItems => (Source.Selection as ITreeDataGridRowSelectionModel)?.SelectedItems;
        public override object? SelectedItem => RowSelection?.SelectedItem;
        public override IReadOnlyList<IndexPath>? SelectedIndexes => (Source.Selection as ITreeDataGridRowSelectionModel)?.SelectedIndexes;
        internal override bool HasRowSelection => RowSelection is not null;
        internal override bool PreservesSelectionOnSourceReset =>
            RowSelection is IPreserveSelectionOnSourceReset { PreserveSelectionOnSourceReset: true };
        public override IndexPath FindModelIndex(object? model) => Source.FindModelIndex(model);
        public override void ClearSelection() => RowSelection?.Clear();
        public override void SelectBatch(IReadOnlyList<IndexPath> indexes)
        {
            if (RowSelection is not { } selection)
                return;
            if (indexes is null || indexes.Count == 0)
            {
                selection.Clear();
                return;
            }
            if (!CanSelectMultiple)
            {
                selection.SelectedIndex = indexes[indexes.Count - 1];
                return;
            }
            selection.BeginBatchUpdate();
            try
            {
                selection.Clear();
                for (var i = 0; i < indexes.Count; ++i)
                    selection.Select(indexes[i]);
            }
            finally
            {
                selection.EndBatchUpdate();
            }
        }
        internal override void ExpandAncestors(IndexPath indexPath)
        {
            if (!IsHierarchical || indexPath.Count <= 1)
                return;

            if (Source is IHierarchicalExpandableSource expandable)
            {
                expandable.Expand(indexPath.Slice(0, indexPath.Count - 1));
                return;
            }

            var rows = Rows;
            for (var depth = 1; depth < indexPath.Count; ++depth)
            {
                var rowIndex = rows.ModelIndexToRowIndex(indexPath.Slice(0, depth));
                if (rowIndex >= 0 && rowIndex < rows.Count && rows[rowIndex] is global::TreeDataGrid.Abstractions.Models.IExpander expander && !expander.IsExpanded)
                    expander.IsExpanded = true;
            }
        }
        public override event PropertyChangedEventHandler? PropertyChanged { add => Source.PropertyChanged += value; remove => Source.PropertyChanged -= value; }
        public override event Action? Sorted { add => Source.Sorted += value; remove => Source.Sorted -= value; }
        public override bool SortBy(IColumn column, ListSortDirection direction) => Source.SortBy(column, direction);
        public override bool SortBy(IReadOnlyList<TreeDataGridSortDescription> descriptions) => Source.SortBy(descriptions);
        public override void ClearSort() => Source.ClearSort();
        public override void MoveRows(IEnumerable<IndexPath> indexes, IndexPath target, TreeDataGridRowDropPosition position, DragDropEffects effects) => Source.DragDropRows(Source, indexes, target, position, effects);
        public override void Dispose() { }
    }
}
