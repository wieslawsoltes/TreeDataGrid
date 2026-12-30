using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Avalonia.Input;
using TreeDataGrid.Controls.A.Models;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;
using TreeDataGrid.Controls.A.Utils;

namespace TreeDataGrid.Controls.A
{
    internal interface IHierarchicalExpandableSource
    {
        void Expand(IndexPath index);
    }

    /// <summary>
    /// A data source for a <see cref="TreeDataGrid"/> which displays a hierarchial tree where each
    /// row may have multiple columns.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    public sealed class HierarchicalTreeDataGridSource<TModel> : NotifyingBase,
        ITreeDataGridSource<TModel>,
        IDisposable,
        ITreeDataGridSelectionFactory,
        IExpanderRowController<TModel>,
        IHierarchicalExpandableSource
        where TModel: class
    {
        private IEnumerable<TModel> _items;
        private TreeDataGridItemsSourceView<TModel> _itemsView;
        private IExpanderColumn<TModel>? _expanderColumn;
        private HierarchicalRows<TModel>? _rows;
        private Comparison<TModel>? _comparison;
        private ITreeDataGridSelection? _selection;
        private bool _isSelectionSet;
        private Func<TModel, bool>? _filter;
        private FilteredExpanderColumn<TModel>? _filteredExpanderColumn;
        private HashSet<IColumn<TModel>>? _trackedColumns;
        private PropertyChangedEventHandler? _columnPropertyChangedHandler;
        private LegacyActiveSortKey _singleSortKey;
        private bool _hasSingleSortKey;
        private LegacyActiveSortKey[]? _activeSortKeys;

        public HierarchicalTreeDataGridSource(TModel item)
            : this(new[] { item })
        {
        }

        public HierarchicalTreeDataGridSource(IEnumerable<TModel> items)
        {
            _items = items;
            _itemsView = TreeDataGridItemsSourceView<TModel>.GetOrCreate(items);
            Columns = new ColumnList<TModel>();
            Columns.CollectionChanged += OnColumnsCollectionChanged;
        }

        public IEnumerable<TModel> Items 
        {
            get => _items;
            set
            {
                if (_items != value)
                {
                    _items = value;
                    UpdateItemsView(recreateRows: _filter is not null);
                }
            }
        }

        public IRows Rows => GetOrCreateRows();
        public ColumnList<TModel> Columns { get; }

        public ITreeDataGridSelection? Selection
        {
            get
            {
                if (_selection == null && !_isSelectionSet)
                    _selection = new TreeDataGridRowSelectionModel<TModel>(this);
                return _selection;
            }
            set
            {
                if (_selection != value || value is null)
                {
                    if (value is not null && value.Source != _items && value.Source != _itemsView)
                        throw new InvalidOperationException("Selection source must be set to Items.");
                    _selection = value;
                    _isSelectionSet = true;
                    RaisePropertyChanged();
                }
            }
        }

        IEnumerable<object> ITreeDataGridSource.Items => _itemsView;

        public ITreeDataGridCellSelectionModel<TModel>? CellSelection => Selection as ITreeDataGridCellSelectionModel<TModel>;
        public ITreeDataGridRowSelectionModel<TModel>? RowSelection => Selection as ITreeDataGridRowSelectionModel<TModel>;
        public bool IsHierarchical => true;
        public bool IsSorted => _comparison is not null;

        IColumns ITreeDataGridSource.Columns => Columns;

        public event EventHandler<TreeDataGridRowModelEventArgs>? RowExpanding;
        public event EventHandler<TreeDataGridRowModelEventArgs>? RowExpanded;
        public event EventHandler<TreeDataGridRowModelEventArgs>? RowCollapsing;
        public event EventHandler<TreeDataGridRowModelEventArgs>? RowCollapsed;
        public event Action? Sorted;

        public void Dispose()
        {
            Columns.CollectionChanged -= OnColumnsCollectionChanged;
            StopTrackingColumns();
            _rows?.Dispose();
            GC.SuppressFinalize(this);
        }

        public void ClearSort(IColumn? column = null)
        {
            if (column is not null)
            {
                if (column is not IColumn<TModel> typed || !Columns.Contains(typed) || column.SortDirection is null)
                    return;
            }

            var hadDirection = false;
            for (var i = 0; i < Columns.Count; ++i)
            {
                if (Columns[i].SortDirection is not null)
                {
                    hadDirection = true;
                    break;
                }
            }

            if (_comparison is null && !hadDirection)
                return;

            _comparison = null;
            _hasSingleSortKey = false;
            _singleSortKey = default;
            _activeSortKeys = null;
            StopTrackingColumns();
            _rows?.Sort(null);

            foreach (var c in Columns)
                c.SortDirection = null;

            Sorted?.Invoke();
        }

        void ITreeDataGridSource.ClearSort() => ClearSort(null);

        public void Filter(Func<TModel, bool>? predicate)
        {
            _filter = predicate;
            RefreshFilter();
        }

        public void RefreshFilter()
        {
            UpdateItemsView(recreateRows: true);
        }

        /// <summary>
        /// Collapses the row at the specified index.
        /// </summary>
        /// <param name="index">The index path of the row to collapse.</param>
        public void Collapse(IndexPath index) => GetOrCreateRows().Collapse(index);

        /// <summary>
        /// Collapses all rows.
        /// </summary>
        public void CollapseAll() => GetOrCreateRows().ExpandCollapseRecursive(_ => false);

        /// <summary>
        /// Expands the row at the specified index.
        /// </summary>
        /// <param name="index">The index path of the row to expand.</param>
        public void Expand(IndexPath index) => GetOrCreateRows().Expand(index);

        /// <summary>
        /// Expands all rows.
        /// </summary>
        public void ExpandAll() => GetOrCreateRows().ExpandCollapseRecursive(_ => true);

        /// <summary>
        /// Expands or collapses rows according to a condition.
        /// </summary>
        /// <param name="predicate">
        /// A function which is passed a model instance and returns a boolean value representing
        /// the desired expanded state of the row.
        /// </param>
        public void ExpandCollapseRecursive(Func<TModel, bool> predicate)
        {
            GetOrCreateRows().ExpandCollapseRecursive(predicate);
        }

        /// <summary>
        /// Expands or collapses rows according to a condition, starting from the specified row.
        /// </summary>
        /// <param name="row">
        /// The row from which to start expanding or collapsing.
        /// </param>
        /// <param name="predicate">
        /// A function which is passed a model instance and returns a boolean value representing
        /// the desired expanded state of the row.
        /// </param>
        public void ExpandCollapseRecursive(HierarchicalRow<TModel> row, Func<TModel, bool> predicate)
        {
            GetOrCreateRows().ExpandCollapseRecursive(predicate, row);
        }

        public bool TryGetModelAt(IndexPath index, [NotNullWhen(true)] out TModel? result)
        {
            if (_expanderColumn is null)
                throw new InvalidOperationException("No expander column defined.");

            var items = (IEnumerable<TModel>?)Items;
            var count = index.Count;

            for (var depth = 0; depth < count; ++depth)
            {
                var i = index[depth];

                if (i < items?.Count())
                {
                    var e = items.ElementAt(i)!;

                    if (depth < count - 1)
                    {
                        items = GetModelChildren(e);
                    }
                    else
                    {
                        result = e;
                        return true;
                    }
                }
                else
                {
                    break;
                }
            }

            result = default;
            return false;
        }

        public void Sort(Comparison<TModel>? comparison)
        {
            _comparison = comparison;
            _rows?.Sort(_comparison);
        }

        ITreeDataGridSelection ITreeDataGridSelectionFactory.CreateRowSelectionModel()
        {
            return new TreeDataGridRowSelectionModel<TModel>(this);
        }

        ITreeDataGridSelection ITreeDataGridSelectionFactory.CreateCellSelectionModel()
        {
            return new TreeDataGridCellSelectionModel<TModel>(this);
        }

        IEnumerable<object>? ITreeDataGridSource.GetModelChildren(object model)
        {
            return GetModelChildren((TModel)model);
        }

        public IndexPath FindModelIndex(object? model)
        {
            if (model is null)
                return default;

            if (_rows is not null)
            {
                for (var i = 0; i < _rows.Count; ++i)
                {
                    if (ReferenceEquals(_rows[i].Model, model))
                        return _rows.RowIndexToModelIndex(i);
                }
            }

            if (TryFindModelPath(_itemsView, model, useReferenceEquality: true, out var refPath))
                return refPath;

            if (_rows is not null)
            {
                for (var i = 0; i < _rows.Count; ++i)
                {
                    if (Equals(_rows[i].Model, model))
                        return _rows.RowIndexToModelIndex(i);
                }
            }

            if (TryFindModelPath(_itemsView, model, useReferenceEquality: false, out var eqPath))
                return eqPath;

            return default;
        }

        private bool TryFindModelPath(
            IEnumerable<TModel> roots,
            object target,
            bool useReferenceEquality,
            out IndexPath result)
        {
            var visited = new HashSet<TModel>(ReferenceEqualityComparer.Instance);
            return Search(roots, default, target, useReferenceEquality, visited, out result);

            bool Search(
                IEnumerable<TModel> level,
                IndexPath parentPath,
                object item,
                bool byRef,
                HashSet<TModel> seen,
                out IndexPath found)
            {
                var index = 0;
                foreach (var current in level)
                {
                    var path = parentPath.Append(index++);
                    if (byRef ? ReferenceEquals(current, item) : Equals(current, item))
                    {
                        found = path;
                        return true;
                    }

                    if (current is not null && _expanderColumn is not null && seen.Add(current))
                    {
                        var children = GetModelChildren(current);
                        if (children is not null && Search(children, path, item, byRef, seen, out found))
                            return true;
                    }
                }

                found = default;
                return false;
            }
        }

        public bool SortBy(IColumn? column, ListSortDirection direction)
        {
            if (column is IColumn<TModel> columnBase &&
                LegacyMultiColumnSortHelper.TryBuildSingleColumnSort(
                    Columns,
                    columnBase,
                    direction,
                    out var comparison,
                    out var activeKey) &&
                comparison is not null)
            {
                _singleSortKey = activeKey;
                _hasSingleSortKey = true;
                _activeSortKeys = null;
                EnsureTrackingColumns();
                Sort(comparison!);
                LegacyMultiColumnSortHelper.ApplySingleColumnDirection(Columns, columnBase, in activeKey);
                Sorted?.Invoke();
                return true;
            }

            return false;
        }

        public bool SortBy(IReadOnlyList<TreeDataGridSortDescription> descriptions)
        {
            if (descriptions is null || descriptions.Count == 0)
            {
                ClearSort();
                return true;
            }

            if (LegacyMultiColumnSortHelper.TryBuildCompositeComparison(
                Columns,
                descriptions,
                out var comparison,
                out var directions,
                out var activeKeys) &&
                comparison is not null)
            {
                _hasSingleSortKey = false;
                _singleSortKey = default;
                _activeSortKeys = activeKeys;
                EnsureTrackingColumns();
                Sort(comparison!);
                LegacyMultiColumnSortHelper.ApplyDirections(Columns, directions);
                Sorted?.Invoke();
                return true;
            }

            return false;
        }

        internal void SyncColumnDirection(IColumn<TModel> column)
        {
            if (IsSorted)
                LegacyMultiColumnSortHelper.SyncColumnDirection(Columns, column, _hasSingleSortKey, _singleSortKey, _activeSortKeys, clearIfUnmatched: false);
        }

        void ITreeDataGridSource.DragDropRows(
            ITreeDataGridSource source,
            IEnumerable<IndexPath> indexes,
            IndexPath targetIndex,
            TreeDataGridRowDropPosition position,
            DragDropEffects effects)
        {
            IList<TModel> GetItems(IndexPath path)
            {
                IEnumerable<TModel>? children;

                if (path.Count == 0)
                    children = _items;
                else if (TryGetModelAt(path, out var parent))
                    children = GetModelChildren(parent);
                else
                    throw new IndexOutOfRangeException();

                if (children is null)
                    throw new InvalidOperationException("The requested drop target has no children.");

                return children as IList<TModel> ??
                    throw new InvalidOperationException("Items does not implement IList<T>.");
            }

            if (effects != DragDropEffects.Move)
                throw new NotSupportedException("Only move is currently supported for drag/drop.");
            if (IsSorted)
                throw new NotSupportedException("Drag/drop is not supported on sorted data.");

            IList<TModel> targetItems;
            int ti;

            if (position == TreeDataGridRowDropPosition.Inside)
            {
                targetItems = GetItems(targetIndex);
                ti = targetItems.Count;
            }
            else
            {
                targetItems = GetItems(targetIndex[..^1]);
                ti = targetIndex[^1];
            }

            if (position == TreeDataGridRowDropPosition.After)
                ++ti;

            var sourceItems = new List<TModel>();

            foreach (var g in indexes.GroupBy(x => x[..^1]))
            {
                var items = GetItems(g.Key);

                foreach (var i in g.Select(x => x[^1]).OrderByDescending(x => x))
                {
                    sourceItems.Add(items[i]);

                    if (items == targetItems && i < ti)
                        --ti;
                    
                    items.RemoveAt(i);
                }
            }

            for (var si = sourceItems.Count - 1; si >= 0; --si)
            {
                targetItems.Insert(ti++, sourceItems[si]);
            }
        }

        void IExpanderRowController<TModel>.OnBeginExpandCollapse(IExpanderRow<TModel> row)
        {
            if (row is HierarchicalRow<TModel> r)
            {
                if (!row.IsExpanded)
                    RowExpanding?.Invoke(this, CreateRowEventArgs(r));
                else
                    RowCollapsing?.Invoke(this, CreateRowEventArgs(r));
            }
        }

        void IExpanderRowController<TModel>.OnEndExpandCollapse(IExpanderRow<TModel> row)
        {
            if (row is HierarchicalRow<TModel> r)
            {
                if (row.IsExpanded)
                    RowExpanded?.Invoke(this, CreateRowEventArgs(r));
                else
                    RowCollapsed?.Invoke(this, CreateRowEventArgs(r));
            }
        }

        void IExpanderRowController<TModel>.OnChildCollectionChanged(
            IExpanderRow<TModel> row,
            NotifyCollectionChangedEventArgs e)
        {
        }

        internal IEnumerable<TModel>? GetModelChildren(TModel model)
        {
            _ = _expanderColumn ?? throw new InvalidOperationException("No expander column defined.");
            var children = _expanderColumn.GetChildModels(model);
            return _filter is null || children is null ? children : children.Where(_filter);
        }

        internal int GetRowIndex(in IndexPath index, int fromRowIndex = 0)
        {
            var result = -1;
            _rows?.TryGetRowIndex(index, out result, fromRowIndex);
            return result;
        }

        private HierarchicalRows<TModel> GetOrCreateRows()
        {
            if (_rows is null)
            {
                if (Columns.Count == 0)
                    throw new InvalidOperationException("No columns defined.");
                if (_expanderColumn is null)
                    throw new InvalidOperationException("No expander column defined.");
                _rows = new HierarchicalRows<TModel>(this, _itemsView, GetActiveExpanderColumn(), _comparison);
            }

            return _rows;
        }

        private void OnColumnsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    HandleAdd(e.NewItems);
                    TrackColumns(e.NewItems);
                    break;

                case NotifyCollectionChangedAction.Remove:
                    HandleRemoveReplaceOrMove(e.OldItems, "removed");
                    UntrackColumns(e.OldItems);
                    break;

                case NotifyCollectionChangedAction.Replace:
                    HandleRemoveReplaceOrMove(e.NewItems, "replaced");
                    UntrackColumns(e.OldItems);
                    TrackColumns(e.NewItems);
                    break;

                case NotifyCollectionChangedAction.Move:
                    HandleRemoveReplaceOrMove(e.NewItems, "moved");
                    break;

                case NotifyCollectionChangedAction.Reset:
                    if (_expanderColumn is not null)
                    {
                        throw new InvalidOperationException("The expander column cannot be removed by a reset.");
                    }
                    StopTrackingColumns();
                    if (IsSorted)
                    {
                        foreach (var column in Columns)
                            TrackColumn(column);
                    }
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void EnsureTrackingColumns()
        {
            _trackedColumns ??= new HashSet<IColumn<TModel>>(ReferenceEqualityComparer.Instance);
            _columnPropertyChangedHandler ??= OnColumnPropertyChanged;
            for (var i = 0; i < Columns.Count; ++i)
            {
                var column = Columns[i];
                if (_trackedColumns.Add(column))
                    column.PropertyChanged += _columnPropertyChangedHandler;
            }
        }

        private void StopTrackingColumns()
        {
            if (_trackedColumns is not null && _columnPropertyChangedHandler is not null)
            {
                foreach (var column in _trackedColumns)
                    column.PropertyChanged -= _columnPropertyChangedHandler;
                _trackedColumns.Clear();
            }
        }

        private void TrackColumns(IList? items)
        {
            if (items is null || !IsSorted)
                return;
            foreach (var item in items)
            {
                if (item is IColumn<TModel> col)
                    TrackColumn(col);
            }
        }

        private void TrackColumn(IColumn<TModel> column)
        {
            if (!IsSorted)
                return;
            _trackedColumns ??= new HashSet<IColumn<TModel>>(ReferenceEqualityComparer.Instance);
            _columnPropertyChangedHandler ??= OnColumnPropertyChanged;
            if (_trackedColumns.Add(column))
                column.PropertyChanged += _columnPropertyChangedHandler;
            if (column.IsVisible)
                LegacyMultiColumnSortHelper.SyncColumnDirection(Columns, column, _hasSingleSortKey, _singleSortKey, _activeSortKeys, clearIfUnmatched: false);
        }

        private void UntrackColumns(IList? items)
        {
            if (items is null || _trackedColumns is null || _columnPropertyChangedHandler is null)
                return;
            foreach (var item in items)
            {
                if (item is IColumn<TModel> col && _trackedColumns.Remove(col))
                    col.PropertyChanged -= _columnPropertyChangedHandler;
            }
        }

        private void OnColumnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!IsSorted || sender is not IColumn<TModel> col)
                return;

            if (e.PropertyName == nameof(IColumn.IsVisible) && col.IsVisible)
            {
                LegacyMultiColumnSortHelper.SyncColumnDirection(Columns, col, _hasSingleSortKey, _singleSortKey, _activeSortKeys, clearIfUnmatched: false);
            }
            else if (e.PropertyName == nameof(IColumn.SortMemberPath))
            {
                LegacyMultiColumnSortHelper.SyncColumnDirection(Columns, col, _hasSingleSortKey, _singleSortKey, _activeSortKeys, clearIfUnmatched: true);
            }
        }

        private void HandleAdd(IList? newItems)
        {
            if (newItems is not null)
            {
                foreach (var i in newItems)
                {
                    if (i is IExpanderColumn<TModel> expander)
                    {
                        if (_expanderColumn is not null)
                        {
                            throw new InvalidOperationException("Only one expander column is allowed.");
                        }

                        _expanderColumn = expander;
                        _filteredExpanderColumn = null;
                        break;
                    }
                }
            }
        }

        private void HandleRemoveReplaceOrMove(IList? items, string action)
        {
            if (items is not null)
            {
                foreach (var i in items)
                {
                    if (i is IExpanderColumn<TModel> && _expanderColumn is not null)
                    {
                        throw new InvalidOperationException($"The expander column cannot be {action}.");
                    }
                }
            }
        }

        private IExpanderColumn<TModel> GetActiveExpanderColumn()
        {
            _ = _expanderColumn ?? throw new InvalidOperationException("No expander column defined.");

            if (_filter is null)
                return _expanderColumn;

            return _filteredExpanderColumn ??= new FilteredExpanderColumn<TModel>(_expanderColumn, () => _filter);
        }

        private static TreeDataGridRowModelEventArgs CreateRowEventArgs(HierarchicalRow<TModel> row)
        {
            return new TreeDataGridRowModelEventArgs(
                new TreeDataGridRowModel(row.Model, row.ModelIndexPath));
        }

        private void UpdateItemsView(bool recreateRows)
        {
            var filtered = _filter is null ? _items : _items.Where(_filter).ToList();
            _itemsView = TreeDataGridItemsSourceView<TModel>.GetOrCreate(filtered);

            if (_selection is object)
                _selection.Source = _filter is null ? _items : _itemsView;

            if (recreateRows)
            {
                _rows?.Dispose();
                _rows = null;
                RaisePropertyChanged(nameof(Rows));
            }
            else
            {
                _rows?.SetItems(_itemsView);
            }
        }
    }
}
