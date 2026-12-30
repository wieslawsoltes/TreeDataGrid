using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Abstractions.Selection;
using TreeDataGrid.Abstractions.Utils;

namespace TreeDataGrid.Abstractions
{
    /// <summary>
    /// A data source which displays a flat grid.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    public class FlatTreeDataGridSource<TModel> : NotifyingBase,
        ITreeDataGridSource<TModel>,
        IDisposable
            where TModel : class
    {
        private IEnumerable<TModel> _items;
        private TreeDataGridItemsSourceView<TModel> _itemsView;
        private AnonymousSortableRows<TModel>? _rows;
        private IComparer<TModel>? _comparer;
        private ITreeDataGridSelection? _selection;
        private HashSet<IColumn<TModel>>? _trackedColumns;
        private PropertyChangedEventHandler? _columnPropertyChangedHandler;
        private ActiveSortKey _singleSortKey;
        private bool _hasSingleSortKey;
        private ActiveSortKey[]? _activeSortKeys;
        private bool _columnsSubscribed;
        private bool _isSelectionSet;
        private Func<TModel, bool>? _filter;

        public FlatTreeDataGridSource(IEnumerable<TModel> items)
        {
            _items = items;
            _itemsView = TreeDataGridItemsSourceView<TModel>.GetOrCreate(items);
            Columns = new ColumnList<TModel>();
        }

        public ColumnList<TModel> Columns { get; }
        public IRows Rows => _rows ??= CreateRows();
        IReadOnlyList<IColumn> ITreeDataGridSource.Columns => Columns;

        public IEnumerable<TModel> Items
        {
            get => _items;
            set
            {
                if (_items != value)
                {
                    _items = value;
                    UpdateItemsView();
                    RaisePropertyChanged();
                }
            }
        }

        public ITreeDataGridSelection? Selection
        {
            get
            {
                if (_selection == null && !_isSelectionSet)
                {
                    _selection = new TreeDataGridRowSelectionModel<TModel>(this);
                    if (_filter is not null)
                        _selection.Source = _itemsView;
                }
                return _selection;
            }
            set
            {
                if (_selection != value || value is null)
                {
                    if (value is not null && value.Source != _items && value.Source != _itemsView)
                        throw new InvalidOperationException("Selection source must be set to Items.");
                    if (value is not null && _filter is not null && value.Source == _items)
                        value.Source = _itemsView;
                    _selection = value;
                    _isSelectionSet = true;
                    RaisePropertyChanged();
                }
            }
        }

        IEnumerable<object> ITreeDataGridSource.Items => _filter is null ? _items : _itemsView;

        /// <summary>Gets a value indicating whether a filter predicate is applied.</summary>
        public bool IsFiltered => _filter is not null;

        public ITreeDataGridRowSelectionModel<TModel>? RowSelection => Selection as ITreeDataGridRowSelectionModel<TModel>;
        public bool IsHierarchical => false;
        public bool IsSorted => _comparer is not null;

        public TResult Accept<TResult>(ITreeDataGridSourceVisitor<TResult> visitor) => visitor.Visit(this);

        public event Action? Sorted;

        public void Dispose()
        {
            StopTrackingColumns();
            _rows?.Dispose();
            GC.SuppressFinalize(this);
        }

        private void EnsureTrackingColumns()
        {
            if (!_columnsSubscribed)
            {
                Columns.CollectionChanged += OnColumnsCollectionChanged;
                _columnsSubscribed = true;
            }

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
            if (_columnsSubscribed)
            {
                Columns.CollectionChanged -= OnColumnsCollectionChanged;
                _columnsSubscribed = false;
            }

            if (_trackedColumns is not null && _columnPropertyChangedHandler is not null)
            {
                foreach (var column in _trackedColumns)
                    column.PropertyChanged -= _columnPropertyChangedHandler;
                _trackedColumns.Clear();
            }
        }

        private void OnColumnsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (!IsSorted)
                return;

            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                if (_trackedColumns is not null && _columnPropertyChangedHandler is not null)
                {
                    foreach (var column in _trackedColumns)
                        column.PropertyChanged -= _columnPropertyChangedHandler;
                    _trackedColumns.Clear();
                }
                for (var i = 0; i < Columns.Count; ++i)
                    TrackColumn(Columns[i]);
                return;
            }

            if (e.OldItems is not null && _trackedColumns is not null && _columnPropertyChangedHandler is not null)
            {
                foreach (var item in e.OldItems)
                {
                    if (item is IColumn<TModel> col && _trackedColumns.Remove(col))
                        col.PropertyChanged -= _columnPropertyChangedHandler;
                }
            }

            if (e.NewItems is not null)
            {
                foreach (var item in e.NewItems)
                {
                    if (item is IColumn<TModel> col)
                        TrackColumn(col);
                }
            }
        }

        private void TrackColumn(IColumn<TModel> column)
        {
            _trackedColumns ??= new HashSet<IColumn<TModel>>(ReferenceEqualityComparer.Instance);
            _columnPropertyChangedHandler ??= OnColumnPropertyChanged;
            if (_trackedColumns.Add(column))
                column.PropertyChanged += _columnPropertyChangedHandler;
            if (IsSorted && column.IsVisible)
                MultiColumnSortHelper.SyncColumnDirection(Columns, column, _hasSingleSortKey, _singleSortKey, _activeSortKeys, clearIfUnmatched: false);
        }

        private void OnColumnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (!IsSorted || sender is not IColumn<TModel> col)
                return;

            if (e.PropertyName == nameof(IColumn.IsVisible) && col.IsVisible)
            {
                MultiColumnSortHelper.SyncColumnDirection(Columns, col, _hasSingleSortKey, _singleSortKey, _activeSortKeys, clearIfUnmatched: false);
            }
            else if (e.PropertyName == nameof(IColumn.SortMemberPath))
            {
                MultiColumnSortHelper.SyncColumnDirection(Columns, col, _hasSingleSortKey, _singleSortKey, _activeSortKeys, clearIfUnmatched: true);
            }
        }

        public void MoveRows(
            ITreeDataGridSource source,
            IEnumerable<IndexPath> indexes,
            IndexPath targetIndex,
            RowDropPosition position,
            RowMoveEffects effects)
        {
            if (effects != RowMoveEffects.Move)
                throw new NotSupportedException("Only move is currently supported for drag/drop.");
            if (IsSorted)
                throw new NotSupportedException("Drag/drop is not supported on sorted data.");
            if (IsFiltered)
                throw new NotSupportedException("Drag/drop is not supported on filtered data.");
            if (position is not RowDropPosition.None and not RowDropPosition.Before and
                not RowDropPosition.After and not RowDropPosition.Inside)
            {
                throw new ArgumentOutOfRangeException(nameof(position));
            }
            if (position == RowDropPosition.None)
                return;
            if (position == RowDropPosition.Inside)
                throw new ArgumentException("Invalid drop position.", nameof(position));
            var orderedIndexes = indexes.OrderByDescending(x => x).ToArray();
            if (orderedIndexes.Length == 0)
                return;
            if (orderedIndexes.Any(x => x.Count != 1))
                throw new ArgumentException("Invalid source index.", nameof(indexes));
            for (var i = 1; i < orderedIndexes.Length; ++i)
            {
                if (orderedIndexes[i] == orderedIndexes[i - 1])
                    throw new ArgumentException("Duplicate source index.", nameof(indexes));
            }
            if (targetIndex.Count != 1)
                throw new ArgumentException("Invalid target index.", nameof(targetIndex));
            if (_items is not IList<TModel> items)
                throw new InvalidOperationException("Items does not implement IList<T>.");
            if (items.IsReadOnly)
                throw new InvalidOperationException("Items is read-only.");

            foreach (var index in orderedIndexes)
            {
                if ((uint)index[0] >= (uint)items.Count)
                    throw new ArgumentOutOfRangeException(nameof(indexes));
            }

            if ((uint)targetIndex[0] >= (uint)items.Count)
                throw new ArgumentOutOfRangeException(nameof(targetIndex));

            var ti = targetIndex[0];

            if (position == RowDropPosition.After)
                ++ti;

            var selection = _selection as ITreeSelectionModel ??
                (_selection as TreeDataGridCellSelectionModel<TModel>)?.RowSelection;
            var selectedIndexes = selection?.SelectedIndexes
                .Where(x => x.Count == 1)
                .Select(x => x[0])
                .ToArray();
            var primaryIndex = selection?.SelectedIndex.Count == 1 ? selection.SelectedIndex[0] : -1;
            var anchorIndex = selection?.AnchorIndex.Count == 1 ? selection.AnchorIndex[0] : -1;
            var rangeAnchorIndex = selection?.RangeAnchorIndex.Count == 1 ?
                selection.RangeAnchorIndex[0] : -1;
            var indexMap = Enumerable.Range(0, items.Count).ToList();
            var sourceItems = new List<(TModel Item, int OriginalIndex)>();

            foreach (var src in orderedIndexes)
            {
                var i = src[0];
                sourceItems.Add((items[i], indexMap[i]));
                items.RemoveAt(i);
                indexMap.RemoveAt(i);

                if (i < ti)
                    --ti;
            }

            for (var si = sourceItems.Count - 1; si >= 0; --si)
            {
                items.Insert(ti, sourceItems[si].Item);
                indexMap.Insert(ti++, sourceItems[si].OriginalIndex);
            }

            if (_rows is not null && items is not INotifyCollectionChanged)
                _rows.SetItems(_itemsView);

            IndexPath MapAnchor(int originalIndex)
            {
                var mappedIndex = originalIndex >= 0 ? indexMap.IndexOf(originalIndex) : -1;
                return mappedIndex >= 0 ? new IndexPath(mappedIndex) : default;
            }

            if (selection is not null)
            {
                selection.BeginBatchUpdate();
                try
                {
                    if (selectedIndexes is { Length: > 0 })
                    {
                        selection.Clear();

                        if (primaryIndex >= 0)
                            selection.Select(new IndexPath(indexMap.IndexOf(primaryIndex)));

                        foreach (var selectedIndex in selectedIndexes)
                        {
                            if (selectedIndex != primaryIndex)
                                selection.Select(new IndexPath(indexMap.IndexOf(selectedIndex)));
                        }
                    }

                    selection.AnchorIndex = MapAnchor(anchorIndex);
                    selection.RangeAnchorIndex = MapAnchor(rangeAnchorIndex);
                }
                finally
                {
                    selection.EndBatchUpdate();
                }
            }
        }

        public bool SortBy(IColumn? column, ListSortDirection direction)
        {
            if (column is IColumn<TModel> typedColumn &&
                MultiColumnSortHelper.TryBuildSingleColumnSort(
                    Columns,
                    typedColumn,
                    direction,
                    out var comparer,
                    out var activeKey) &&
                comparer is not null)
            {
                _comparer = new FuncComparer<TModel>(comparer);
                _singleSortKey = activeKey;
                _hasSingleSortKey = true;
                _activeSortKeys = null;
                EnsureTrackingColumns();
                _rows?.Sort(_comparer);
                MultiColumnSortHelper.ApplySingleColumnDirection(Columns, typedColumn, in activeKey);
                Sorted?.Invoke();
                return true;
            }

            return false;
        }

        public bool SortBy(IReadOnlyList<SortDescription> descriptions)
        {
            if (descriptions is null || descriptions.Count == 0)
            {
                ClearSort();
                return true;
            }

            if (MultiColumnSortHelper.TryBuildCompositeComparison(
                Columns,
                descriptions,
                out var comparer,
                out var directions,
                out var activeKeys) && comparer is not null)
            {
                _comparer = new FuncComparer<TModel>(comparer);
                _hasSingleSortKey = false;
                _singleSortKey = default;
                _activeSortKeys = activeKeys;
                EnsureTrackingColumns();
                _rows?.Sort(_comparer);
                MultiColumnSortHelper.ApplyDirections(Columns, directions);
                Sorted?.Invoke();
                return true;
            }

            return false;
        }

        /// <summary>Restores the source order and clears all column sort indicators.</summary>
        public void ClearSort()
        {
            var hadDirection = false;
            foreach (var column in Columns)
            {
                if (column.SortDirection is not null)
                {
                    hadDirection = true;
                    break;
                }
            }

            if (_comparer is null && !hadDirection)
                return;
            _comparer = null;
            _hasSingleSortKey = false;
            _singleSortKey = default;
            _activeSortKeys = null;
            StopTrackingColumns();
            _rows?.Sort(null);
            foreach (var column in Columns)
                column.SortDirection = null;
            Sorted?.Invoke();
        }

        /// <summary>
        /// Displays only the items that match <paramref name="predicate"/>, or all items when it is null.
        /// </summary>
        /// <remarks>
        /// Row model indexes refer to the filtered item view while a filter is applied.
        /// Call <see cref="RefreshFilter"/> after changing values that the predicate reads.
        /// </remarks>
        public void Filter(Func<TModel, bool>? predicate)
        {
            _filter = predicate;
            RefreshFilter();
        }

        /// <summary>Re-evaluates the current filter against the source items.</summary>
        public void RefreshFilter()
        {
            UpdateItemsView();
        }

        IEnumerable<object> ITreeDataGridSource.GetModelChildren(object model)
        {
            return Enumerable.Empty<object>();
        }

        public IndexPath FindModelIndex(object? model)
        {
            if (model is null)
                return default;

            var count = _itemsView.Count;
            for (var i = 0; i < count; ++i)
            {
                if (ReferenceEquals(_itemsView[i], model))
                    return new IndexPath(i);
            }

            for (var i = 0; i < count; ++i)
            {
                if (Equals(_itemsView[i], model))
                    return new IndexPath(i);
            }

            return default;
        }

        private AnonymousSortableRows<TModel> CreateRows()
        {
            return new AnonymousSortableRows<TModel>(_itemsView, _comparer);
        }

        private void UpdateItemsView()
        {
            var filtered = _filter is null ? _items : _items.Where(_filter).ToList();
            _itemsView = TreeDataGridItemsSourceView<TModel>.GetOrCreate(filtered);
            _rows?.SetItems(_itemsView);

            if (_selection is object)
                _selection.Source = _filter is null ? _items : _itemsView;
        }
    }
}
