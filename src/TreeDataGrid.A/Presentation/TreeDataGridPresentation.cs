using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia.Input;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;
using Core = global::TreeDataGrid.Abstractions;

namespace TreeDataGrid.Controls.A.Presentation
{
    /// <summary>View-owned layout, cell realization and input state. Never owns the source model.</summary>
    public abstract class TreeDataGridPresentation : INotifyPropertyChanged, IDisposable
    {
        public abstract object SourceIdentity { get; }
        public abstract bool CanSelectMultiple { get; }
        public abstract void Select(IndexPath index, bool replace);
        public abstract void Deselect(IndexPath index);
        public abstract bool IsSelected(IndexPath index);
        public abstract IColumns Columns { get; }
        public abstract ITreeDataGridRows Rows { get; }
        public abstract bool IsHierarchical { get; }
        public abstract bool IsSorted { get; }
        public abstract ITreeDataGridSelectionInteraction? SelectionInteraction { get; }
        public abstract IReadOnlyList<object?>? SelectedItems { get; }
        public virtual object? SelectedItem => SelectedItems is { Count: > 0 } items ? items[0] : null;
        public abstract IReadOnlyList<IndexPath>? SelectedIndexes { get; }
        internal virtual bool HasRowSelection => false;
        internal virtual bool PreservesSelectionOnSourceReset => false;
        public virtual IndexPath FindModelIndex(object? model)
        {
            if (model is null)
                return default;
            var rowIndex = Rows.FindRowIndex(model);
            return rowIndex >= 0 ? Rows.RowIndexToModelIndex(rowIndex) : default;
        }
        public virtual void ClearSelection() { }
        public virtual void SelectBatch(IReadOnlyList<IndexPath> indexes)
        {
            ClearSelection();
            for (var i = 0; i < indexes.Count; ++i)
                Select(indexes[i], replace: i == 0);
        }
        internal virtual void ExpandAncestors(IndexPath indexPath) { }
        public abstract event PropertyChangedEventHandler? PropertyChanged;
        public abstract event Action? Sorted;
        public abstract bool SortBy(IColumn column, ListSortDirection direction);
        public virtual bool SortBy(IReadOnlyList<TreeDataGridSortDescription> descriptions) => false;
        public virtual void ClearSort() { }
        internal virtual bool CanSortColumn(IColumn column) => column.CanUserSort;
        internal virtual bool AllowTriStateSortingForColumn(IColumn column) => column.AllowTriStateSorting;
        internal virtual string? GetSortMemberPath(IColumn column) => column.SortMemberPath;
        public abstract void MoveRows(IEnumerable<IndexPath> indexes, IndexPath target, TreeDataGridRowDropPosition position, DragDropEffects effects);
        public abstract void Dispose();
        internal virtual void Suspend() { }
        internal virtual void Resume() { }
        private EventHandler<TreeDataGridSelectionChangedEventArgs>? _nativeSelectionChanged;
        private EventHandler? _nativeSourceReset;
        internal event EventHandler<TreeDataGridSelectionChangedEventArgs>? NativeSelectionChanged
        {
            add
            {
                var had = HasNativeSelectionSubscribers;
                _nativeSelectionChanged += value;
                if (!had && HasNativeSelectionSubscribers) OnNativeSelectionSubscribersChanged(true);
            }
            remove
            {
                var had = HasNativeSelectionSubscribers;
                _nativeSelectionChanged -= value;
                if (had && !HasNativeSelectionSubscribers) OnNativeSelectionSubscribersChanged(false);
            }
        }
        internal event EventHandler? NativeSourceReset
        {
            add
            {
                var had = HasNativeSelectionSubscribers;
                _nativeSourceReset += value;
                if (!had && HasNativeSelectionSubscribers) OnNativeSelectionSubscribersChanged(true);
            }
            remove
            {
                var had = HasNativeSelectionSubscribers;
                _nativeSourceReset -= value;
                if (had && !HasNativeSelectionSubscribers) OnNativeSelectionSubscribersChanged(false);
            }
        }
        protected bool HasNativeSelectionSubscribers => _nativeSelectionChanged is not null || _nativeSourceReset is not null;
        protected virtual void OnNativeSelectionSubscribersChanged(bool hasSubscribers) { }
        internal virtual void ApplySelectionMode(TreeDataGridSelectionMode mode) { }
        protected void RaiseNativeSourceReset() => _nativeSourceReset?.Invoke(this, EventArgs.Empty);
        protected void RaiseNativeSelectionChanged(Core.Selection.TreeSelectionModelSelectionChangedEventArgs e) =>
            _nativeSelectionChanged?.Invoke(this, new TreeDataGridSelectionChangedEventArgs(
                Adapters.CoreConversions.ToAvalonia(e.DeselectedIndexes),
                Adapters.CoreConversions.ToAvalonia(e.SelectedIndexes), e.DeselectedItems, e.SelectedItems));
        protected void RaiseNativeCellSelectionChanged(IEnumerable<Core.CellIndex> deselected, IEnumerable<Core.CellIndex> selected) =>
            _nativeSelectionChanged?.Invoke(this, new TreeDataGridSelectionChangedEventArgs(
                deselectedCellIndexes: deselected.Select(x => new CellIndex(x.ColumnIndex, Adapters.CoreConversions.ToAvalonia(x.RowIndex))).ToArray(),
                selectedCellIndexes: selected.Select(x => new CellIndex(x.ColumnIndex, Adapters.CoreConversions.ToAvalonia(x.RowIndex))).ToArray()));
        public static TreeDataGridPresentation Create(Core.ITreeDataGridSource model, ITreeDataGridPresentationOptions? options = null) =>
            options?.Create(model) ?? model.Accept(Factory.Instance);
        private sealed class Factory : Core.ITreeDataGridSourceVisitor<TreeDataGridPresentation>
        {
            public static Factory Instance { get; } = new();
            public TreeDataGridPresentation Visit<T>(Core.ITreeDataGridSource<T> model) where T : class => new TreeDataGridPresentation<T>(model);
        }
    }
}
