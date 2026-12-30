using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia.Input;
using TreeDataGrid.Controls.A.Models;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;
using TreeDataGrid.Controls.A.Utils;

namespace TreeDataGrid.Controls.A
{
    /// <summary>
    /// A data source for a <see cref="TreeDataGrid"/> which displays a flat grid.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    public sealed class FlatTreeDataGridSource<TModel> : NotifyingBase,
        ITreeDataGridSource<TModel>,
        ITreeDataGridSelectionFactory,
        IDisposable
            where TModel: class
    {
        private IEnumerable<TModel> _items;
        private TreeDataGridItemsSourceView<TModel> _itemsView;
        private AnonymousSortableRows<TModel>? _rows;
        private IComparer<TModel>? _comparer;
        private ITreeDataGridSelection? _selection;
        private bool _isSelectionSet;
        private Func<TModel, bool>? _filter;
        private HashSet<IColumn<TModel>>? _trackedColumns;
        private PropertyChangedEventHandler? _columnPropertyChangedHandler;
        private LegacyActiveSortKey _singleSortKey;
        private bool _hasSingleSortKey;
        private LegacyActiveSortKey[]? _activeSortKeys;
        private bool _columnsSubscribed;

        public FlatTreeDataGridSource(IEnumerable<TModel> items)
        {
            _items = items;
            _itemsView = TreeDataGridItemsSourceView<TModel>.GetOrCreate(items);
            Columns = new ColumnList<TModel>();
        }

        public ColumnList<TModel> Columns { get; }
        public IRows Rows => _rows ??= CreateRows();
        IColumns ITreeDataGridSource.Columns => Columns;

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
        public bool IsHierarchical => false;
        public bool IsSorted => _comparer is not null;

        public event Action? Sorted;

        public void Dispose()
        {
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

            if (_comparer is null && !hadDirection)
                return;

            _comparer = null;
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
            UpdateItemsView();
        }

        void ITreeDataGridSource.DragDropRows(
            ITreeDataGridSource source,
            IEnumerable<IndexPath> indexes,
            IndexPath targetIndex,
            TreeDataGridRowDropPosition position,
            DragDropEffects effects)
        {
            if (effects != DragDropEffects.Move)
                throw new NotSupportedException("Only move is currently supported for drag/drop.");
            if (IsSorted)
                throw new NotSupportedException("Drag/drop is not supported on sorted data.");
            if (position == TreeDataGridRowDropPosition.Inside)
                throw new ArgumentException("Invalid drop position.", nameof(position));
            if (indexes.Any(x => x.Count != 1))
                throw new ArgumentException("Invalid source index.", nameof(indexes));
            if (targetIndex.Count != 1)
                throw new ArgumentException("Invalid target index.", nameof(targetIndex));
            if (_items is not IList<TModel> items)
                throw new InvalidOperationException("Items does not implement IList<T>.");

            if (position == TreeDataGridRowDropPosition.None)
                return;

            var ti = targetIndex[0];

            if (position == TreeDataGridRowDropPosition.After)
                ++ti;

            var sourceItems = new List<TModel>();

            foreach (var src in indexes.OrderByDescending(x => x))
            {
                var i = src[0];
                sourceItems.Add(items[i]);
                items.RemoveAt(i);

                if (i < ti)
                    --ti;
            }

            for (var si = sourceItems.Count - 1; si >= 0; --si)
            {
                items.Insert(ti++, sourceItems[si]);
            }
        }

        public bool SortBy(IColumn? column, ListSortDirection direction)
        {
            if (column is IColumn<TModel> typedColumn &&
                LegacyMultiColumnSortHelper.TryBuildSingleColumnSort(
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
                LegacyMultiColumnSortHelper.ApplySingleColumnDirection(Columns, typedColumn, in activeKey);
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
                LegacyMultiColumnSortHelper.SyncColumnDirection(Columns, column, _hasSingleSortKey, _singleSortKey, _activeSortKeys, clearIfUnmatched: false);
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

        ITreeDataGridSelection ITreeDataGridSelectionFactory.CreateRowSelectionModel()
        {
            return new TreeDataGridRowSelectionModel<TModel>(this);
        }

        ITreeDataGridSelection ITreeDataGridSelectionFactory.CreateCellSelectionModel()
        {
            return new TreeDataGridCellSelectionModel<TModel>(this);
        }

        private void UpdateItemsView()
        {
            var filtered = _filter is null ? _items : _items.Where(_filter).ToList();
            _itemsView = TreeDataGridItemsSourceView<TModel>.GetOrCreate(filtered);
            _rows?.SetItems(_itemsView);

            if (_selection is object)
                _selection.Source = _filter is null ? _items : _itemsView;

            RaisePropertyChanged(nameof(Rows));
        }
    }
}
