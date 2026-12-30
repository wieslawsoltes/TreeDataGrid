using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input;
using TreeDataGrid.Controls.A.Adapters;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;
using Core = global::TreeDataGrid.Abstractions;

namespace TreeDataGrid.Controls.A.Presentation
{
    /// <summary>Native presentation of Core models. Owns only UI columns and input state.</summary>
    public sealed class TreeDataGridPresentation<TModel> : TreeDataGridPresentation where TModel : class
    {
        private readonly CellColumnFactory<TModel> _factory;
        private readonly Dictionary<Core.Models.IColumn<TModel>, ColumnView> _cells;
        private Dictionary<IColumn, Core.Models.IColumn<TModel>>? _modelByCell;
        private Dictionary<Core.Models.IColumn, Core.Models.IColumn<TModel>>? _ownerByInnerModel;
        private readonly HashSet<Core.Models.IColumn<TModel>> _failedColumns;
        private readonly PropertyChangedEventHandler _columnChanged;
        private readonly INotifyCollectionChanged? _columnNotifications;
        private readonly PresentationColumns _columns;
        private TreeDataGridRows<TModel>? _rows;
        private ITreeDataGridSelectionInteraction? _interaction;
        private Core.Selection.ITreeDataGridSelection? _selectionIdentity;
        private Core.Selection.ITreeDataGridRowSelectionModel<TModel>? _selection;
        private Core.Selection.ITreeDataGridCellSelectionModel<TModel>? _cellSelection;
        private Core.CellIndex[] _selectedCells = Array.Empty<Core.CellIndex>();
        private bool _nativeSelectionSubscribed;
        private bool _disposed;
        private bool _suspended;
        public TreeDataGridPresentation(Core.ITreeDataGridSource<TModel> model, TreeDataGridPresentationOptions<TModel>? options = null)
        {
            Model = model ?? throw new ArgumentNullException(nameof(model));
            _cells = new(model.Columns.Count, ReferenceEqualityComparer.Instance);
            _failedColumns = new(ReferenceEqualityComparer.Instance);
            _columnChanged = OnColumnPropertyChanged;
            _factory = new(options ?? new());
            _columns = new(this);
            _columnNotifications = model.Columns as INotifyCollectionChanged;
            try
            {
                foreach (Core.Models.IColumn<TModel> column in model.Columns)
                {
                    var cell = CreateColumn(column);
                    if (column.IsVisible) _columns.Add(cell);
                }
                UpdateSelection();
                if (_columnNotifications is not null) _columnNotifications.CollectionChanged += OnColumnsChanged;
                Model.PropertyChanged += OnModelPropertyChanged;
                Model.Sorted += OnSorted;
            }
            catch
            {
                Dispose();
                throw;
            }
        }
        public override object SourceIdentity => Model;
        public override bool CanSelectMultiple => _selection?.SingleSelect == false;
        public override void Select(IndexPath index, bool replace)
        { if (_selection is null) return; if (replace) _selection.SelectedIndex = index.ToCore(); else _selection.Select(index.ToCore()); }
        public override void Deselect(IndexPath index) => _selection?.Deselect(index.ToCore());
        public override bool IsSelected(IndexPath index) => _selection?.IsSelected(index.ToCore()) ?? false;
        public Core.ITreeDataGridSource<TModel> Model { get; }
        public override IColumns Columns => _columns;
        public override ITreeDataGridRows Rows
        {
            get
            {
                _rows ??= new(Model.Rows);
                _rows.SetRows(Model.Rows);
                return _rows;
            }
        }
        public override bool IsHierarchical => Model.IsHierarchical;
        public override bool IsSorted => Model.IsSorted;
        public override ITreeDataGridSelectionInteraction? SelectionInteraction => _interaction;
        public override IReadOnlyList<object?>? SelectedItems => _selection?.SelectedItems;
        public override object? SelectedItem => _selection?.SelectedItem;
        public override IReadOnlyList<IndexPath>? SelectedIndexes => _selection?.SelectedIndexes.ToAvalonia();
        internal override bool HasRowSelection => _selection is not null;
        internal override bool PreservesSelectionOnSourceReset =>
            _selection is Core.Selection.TreeSelectionModelBase<TModel> { PreserveSelectionOnSourceReset: true };
        public override IndexPath FindModelIndex(object? model) => Model.FindModelIndex(model).ToAvalonia();
        public override void ClearSelection() => _selection?.Clear();
        public override void SelectBatch(IReadOnlyList<IndexPath> indexes)
        {
            if (_selection is null)
                return;
            if (indexes is null || indexes.Count == 0)
            {
                _selection.Clear();
                return;
            }
            if (!CanSelectMultiple)
            {
                _selection.SelectedIndex = indexes[indexes.Count - 1].ToCore();
                return;
            }
            _selection.BeginBatchUpdate();
            try
            {
                _selection.Clear();
                for (var i = 0; i < indexes.Count; ++i)
                    _selection.Select(indexes[i].ToCore());
            }
            finally
            {
                _selection.EndBatchUpdate();
            }
        }
        internal override void ExpandAncestors(IndexPath indexPath)
        {
            if (!IsHierarchical || indexPath.Count <= 1)
                return;

            var corePath = indexPath.ToCore();
            if (Model is Core.HierarchicalTreeDataGridSource<TModel> hierarchical)
            {
                hierarchical.Expand(corePath.Slice(0, corePath.Count - 1));
                return;
            }

            var rows = Rows;
            for (var depth = 1; depth < indexPath.Count; ++depth)
            {
                var rowIndex = rows.ModelIndexToRowIndex(indexPath.Slice(0, depth));
                if (rowIndex >= 0 && rowIndex < rows.Count && rows[rowIndex] is Core.Models.IExpander expander && !expander.IsExpanded)
                    expander.IsExpanded = true;
            }
        }
        public override event PropertyChangedEventHandler? PropertyChanged;
        public override event Action? Sorted;
        public override bool SortBy(IColumn column, ListSortDirection direction) => Model.SortBy(GetModel(column), direction);
        public override bool SortBy(IReadOnlyList<TreeDataGridSortDescription> descriptions)
        {
            if (descriptions is null || descriptions.Count == 0)
                return Model.SortBy(Array.Empty<Core.SortDescription>());

            var mapped = new List<Core.SortDescription>(descriptions.Count);
            for (var i = 0; i < descriptions.Count; ++i)
            {
                var desc = descriptions[i];
                if (desc is null)
                    continue;

                if (desc.Column is not null)
                {
                    var modelColumn = GetModel(desc.Column);
                    if (modelColumn is not null)
                        mapped.Add(new Core.SortDescription(modelColumn, desc.Direction));
                    continue;
                }

                Core.Models.IColumn? target = null;
                if (desc.ColumnIndex is { } idx && idx >= 0 && idx < _columns.Count)
                    target = GetModel(_columns[idx]);

                if (target is not null)
                {
                    mapped.Add(new Core.SortDescription(target, desc.Direction));
                }
                else if (!string.IsNullOrWhiteSpace(desc.SortMemberPath))
                {
                    mapped.Add(new Core.SortDescription(desc.SortMemberPath!, desc.Direction));
                }
                else if (desc.ColumnHeader is not null)
                {
                    foreach (var modelCol in Model.Columns)
                    {
                        if (Equals(modelCol.Header, desc.ColumnHeader))
                        {
                            mapped.Add(new Core.SortDescription(modelCol, desc.Direction));
                            break;
                        }
                    }
                }
            }

            return mapped.Count > 0 && Model.SortBy(mapped);
        }
        public override void ClearSort()
        {
            Model.ClearSort();
            foreach (var pair in _cells)
            {
                pair.Value.Cell.SortDirection = null;
                var modelSortDirection = pair.Key.SortDirection;
                if (pair.Value.LastModelSortDirection != modelSortDirection)
                {
                    ref var entry = ref CollectionsMarshal.GetValueRefOrNullRef(_cells, pair.Key);
                    if (!Unsafe.IsNullRef(ref entry))
                        entry = entry with { LastModelSortDirection = modelSortDirection };
                }
            }
        }
        internal override bool CanSortColumn(IColumn column)
        {
            var model = GetModel(column);
            if (model is null)
                return false;
            var inner = model is Core.Models.HierarchicalExpanderColumn<TModel> expander ? expander.Inner : model;
            if (inner is Core.Models.ColumnBase<TModel> columnBase)
            {
                if (columnBase.Options.CanUserSortColumn == false)
                    return false;
                if (columnBase.Options.CanUserSortColumn == true)
                    return true;
            }
            return model.GetComparison(ListSortDirection.Ascending) is not null;
        }
        internal override bool AllowTriStateSortingForColumn(IColumn column) =>
            GetModel(column)?.AllowTriStateSorting ?? false;
        internal override string? GetSortMemberPath(IColumn column) =>
            GetModel(column)?.SortMemberPath ?? column.SortMemberPath;
        private Core.Models.IColumn<TModel>? GetModel(IColumn column)
        {
            EnsureLookupMaps();
            return _modelByCell!.TryGetValue(column, out var model) ? model : null;
        }
        private void EnsureLookupMaps()
        {
            if (_modelByCell is not null)
                return;

            _modelByCell = new Dictionary<IColumn, Core.Models.IColumn<TModel>>(_cells.Count, ReferenceEqualityComparer.Instance);
            foreach (var pair in _cells)
            {
                _modelByCell[pair.Value.Cell] = pair.Key;
                if (pair.Key is Core.Models.HierarchicalExpanderColumn<TModel> expander)
                {
                    _ownerByInnerModel ??= new Dictionary<Core.Models.IColumn, Core.Models.IColumn<TModel>>(ReferenceEqualityComparer.Instance);
                    _ownerByInnerModel[expander.Inner] = pair.Key;
                }
            }
        }
        private void InvalidateLookupMaps()
        {
            _modelByCell = null;
            _ownerByInnerModel = null;
        }
        public override void MoveRows(IEnumerable<IndexPath> indexes, IndexPath target, TreeDataGridRowDropPosition position, DragDropEffects effects) =>
            Model.MoveRows(Model, indexes.Select(x => x.ToCore()), target.ToCore(), (Core.RowDropPosition)position, (Core.RowMoveEffects)effects);
        internal override void Suspend()
        {
            if (_disposed || _suspended) return;
            _suspended = true;
            UnsubscribeNativeSelection();
            (_interaction as IDisposable)?.Dispose();
            _interaction = null;
            _selection = null;
            _selectionIdentity = null;
            PropertyChanged?.Invoke(this, new(nameof(SelectionInteraction)));
            _rows?.Suspend();
            Model.PropertyChanged -= OnModelPropertyChanged;
            Model.Sorted -= OnSorted;
            if (_columnNotifications is not null) _columnNotifications.CollectionChanged -= OnColumnsChanged;
            foreach (var column in _cells.Keys) column.PropertyChanged -= _columnChanged;
            foreach (var column in _failedColumns) column.PropertyChanged -= _columnChanged;
        }
        internal override void Resume()
        {
            if (_disposed || !_suspended) return;
            SynchronizeColumns();
            foreach (var pair in _cells)
            {
                SyncColumnFromModel(pair.Key, pair.Value, propertyName: null);
                pair.Key.PropertyChanged += _columnChanged;
            }
            _suspended = false;
            SynchronizeRows();
            _rows?.Resume();
            UpdateSelection();
            if (_columnNotifications is not null) _columnNotifications.CollectionChanged += OnColumnsChanged;
            Model.PropertyChanged += OnModelPropertyChanged;
            Model.Sorted += OnSorted;
        }
        public override void Dispose()
        {
            if (_disposed) return;
            Suspend();
            _disposed = true;
            _rows?.Dispose();
            foreach (var pair in _cells) (pair.Value.Cell as IDisposable)?.Dispose();
            _cells.Clear();
            InvalidateLookupMaps();
            _failedColumns.Clear();
        }
        private void UpdateSelection()
        {
            var selection = Model.Selection;
            if (ReferenceEquals(selection, _selectionIdentity)) return;
            if (selection is not null && selection is not Core.Selection.ITreeDataGridRowSelectionModel<TModel> &&
                selection is not Core.Selection.ITreeDataGridCellSelectionModel<TModel>)
                throw new NotSupportedException("This presentation requires a Core row or cell selection model.");
            UnsubscribeNativeSelection();
            (_interaction as IDisposable)?.Dispose();
            _selection = selection as Core.Selection.ITreeDataGridRowSelectionModel<TModel>;
            _selectionIdentity = selection;
            _interaction = selection switch
            {
                Core.Selection.ITreeDataGridRowSelectionModel<TModel> rows => new TreeDataGridRowSelectionInteraction<TModel>(Model, rows),
                Core.Selection.ITreeDataGridCellSelectionModel<TModel> cells => new TreeDataGridCellSelectionInteraction<TModel>(Model, cells),
                _ => null
            };
            _cellSelection = selection as Core.Selection.ITreeDataGridCellSelectionModel<TModel>;
            if (HasNativeSelectionSubscribers)
                SubscribeNativeSelection();
            PropertyChanged?.Invoke(this, new(nameof(SelectionInteraction)));
        }
        protected override void OnNativeSelectionSubscribersChanged(bool hasSubscribers)
        {
            if (hasSubscribers && !_suspended && !_disposed)
                SubscribeNativeSelection();
            else
                UnsubscribeNativeSelection();
        }
        private void SubscribeNativeSelection()
        {
            if (_nativeSelectionSubscribed)
                return;

            if (_selection is not null)
            {
                _selection.SelectionChanged += OnNativeSelectionChanged;
                _selection.SourceReset += OnNativeSourceReset;
                _nativeSelectionSubscribed = true;
            }
            if (_cellSelection is not null)
            {
                _selectedCells = _cellSelection.SelectedIndexes.ToArray();
                _cellSelection.SelectionChanged += OnNativeCellSelectionChanged;
                _nativeSelectionSubscribed = true;
            }
        }
        private void UnsubscribeNativeSelection()
        {
            if (_nativeSelectionSubscribed)
            {
                if (_selection is not null)
                {
                    _selection.SelectionChanged -= OnNativeSelectionChanged;
                    _selection.SourceReset -= OnNativeSourceReset;
                }
                if (_cellSelection is not null)
                    _cellSelection.SelectionChanged -= OnNativeCellSelectionChanged;
                _nativeSelectionSubscribed = false;
            }
            _selectedCells = Array.Empty<Core.CellIndex>();
        }
        internal override void ApplySelectionMode(TreeDataGridSelectionMode mode)
        {
            var single = (mode & TreeDataGridSelectionMode.Multiple) == 0;
            if ((mode & TreeDataGridSelectionMode.Cell) != 0)
            {
                if (Model.Selection is not Core.Selection.ITreeDataGridCellSelectionModel<TModel>)
                    Model.Selection = new Core.Selection.TreeDataGridCellSelectionModel<TModel>(Model);
                ((Core.Selection.ITreeDataGridCellSelectionModel<TModel>)Model.Selection).SingleSelect = single;
            }
            else
            {
                if (Model.Selection is not Core.Selection.ITreeDataGridRowSelectionModel<TModel>)
                    Model.Selection = new Core.Selection.TreeDataGridRowSelectionModel<TModel>(Model);
                ((Core.Selection.ITreeDataGridRowSelectionModel<TModel>)Model.Selection).SingleSelect = single;
            }
        }
        private void OnNativeSelectionChanged(object? sender, Core.Selection.TreeSelectionModelSelectionChangedEventArgs<TModel> e) =>
            RaiseNativeSelectionChanged(e);
        private void OnNativeSourceReset(object? sender, Core.Selection.TreeSelectionModelSourceResetEventArgs e) =>
            RaiseNativeSourceReset();
        private void OnNativeCellSelectionChanged(object? sender, EventArgs e)
        {
            var selected = _cellSelection!.SelectedIndexes.ToArray();
            var previous = _selectedCells;
            _selectedCells = selected;
            RaiseNativeCellSelectionChanged(previous.Except(selected), selected.Except(previous));
        }
        private void OnModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Model.Selection)) UpdateSelection();
            else
            {
                if (e.PropertyName == nameof(Model.Rows)) SynchronizeRows();
                PropertyChanged?.Invoke(this, e);
            }
        }
        private void OnSorted() => Sorted?.Invoke();
        private void OnColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e) => SynchronizeColumns();
        private ICellColumn<TModel> CreateColumn(Core.Models.IColumn<TModel> model)
        {
            ICellColumn<TModel>? cell = null;
            try
            {
                cell = CreateCell(model);
                _cells.Add(model, new(cell, model.PresentationKey, model.SortDirection));
                InvalidateLookupMaps();
                var wasFailed = _failedColumns.Remove(model);
                if (!_suspended && !wasFailed) model.PropertyChanged += _columnChanged;
                return cell;
            }
            catch
            {
                if (_cells.Remove(model))
                {
                    InvalidateLookupMaps();
                    model.PropertyChanged -= _columnChanged;
                }
                if (!_suspended && _failedColumns.Add(model))
                    model.PropertyChanged += _columnChanged;
                (cell as IDisposable)?.Dispose();
                throw;
            }
        }
        private ICellColumn<TModel> CreateCell(Core.Models.IColumn<TModel> model)
        {
            var cell = model.Accept(_factory);
            try
            {
                if (cell.Width != model.Width.ToAvalonia()) cell.SetWidth(model.Width.ToAvalonia());
                cell.SortDirection = model.SortDirection;
                return cell;
            }
            catch
            {
                (cell as IDisposable)?.Dispose();
                throw;
            }
        }
        private void RemoveColumn(Core.Models.IColumn<TModel> model)
        {
            model.PropertyChanged -= _columnChanged;
            var cell = _cells[model].Cell;
            _cells.Remove(model);
            InvalidateLookupMaps();
            (cell as IDisposable)?.Dispose();
        }
        private void ReplaceColumn(Core.Models.IColumn<TModel> model)
        {
            var previous = _cells[model];
            var replacement = CreateCell(model);
            _cells[model] = new(replacement, model.PresentationKey, model.SortDirection);
            InvalidateLookupMaps();
            var index = _columns.IndexOf(previous.Cell);
            if (index >= 0) _columns.RemoveAt(index);
            (previous.Cell as IDisposable)?.Dispose();
        }
        private void SynchronizeColumns()
        {
            _rows?.ClearCellPool();
            var desired = Model.Columns;
            if (_cells.Count > 0 || _failedColumns.Count > 0)
            {
                var desiredSet = new HashSet<Core.Models.IColumn>(
                    desired,
                    ReferenceEqualityComparer.Instance);
                foreach (var removed in _cells.Keys.Where(x => !desiredSet.Contains(x)).ToArray())
                    RemoveColumn(removed);
                foreach (var removed in _failedColumns.Where(x => !desiredSet.Contains(x)).ToArray())
                {
                    removed.PropertyChanged -= _columnChanged;
                    _failedColumns.Remove(removed);
                }
                foreach (var changed in _cells.Keys.Where(x =>
                    x.PresentationKey != _cells[x].Key).ToArray())
                    ReplaceColumn(changed);
            }
            foreach (Core.Models.IColumn<TModel> model in desired)
            {
                if (_cells.ContainsKey(model)) continue;
                CreateColumn(model);
            }
            var target = 0;
            foreach (Core.Models.IColumn<TModel> model in desired)
            {
                if (!model.IsVisible) continue;
                var cell = _cells[model].Cell;
                if (target >= _columns.Count || !ReferenceEquals(_columns[target], cell))
                {
                    var oldIndex = _columns.IndexOf(cell);
                    if (oldIndex >= 0) _columns.RemoveAt(oldIndex);
                    _columns.Insert(target, cell);
                }
                ++target;
            }
            while (_columns.Count > target) _columns.RemoveAt(_columns.Count - 1);
        }
        private void SynchronizeRows() => _rows?.SetRows(Model.Rows);
        private void OnColumnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Core.Models.IColumn.PresentationKey) ||
                e.PropertyName == nameof(Core.Models.IColumn.IsVisible))
            {
                SynchronizeColumns();
                return;
            }

            if (e.PropertyName != nameof(Core.Models.IColumn.Width) &&
                e.PropertyName != nameof(Core.Models.IColumn.SortDirection) &&
                e.PropertyName != nameof(Core.Models.IColumn.SortMemberPath) &&
                e.PropertyName != nameof(Core.Models.IColumn.Header))
            {
                return;
            }

            if (sender is Core.Models.IColumn<TModel> directModel && _cells.TryGetValue(directModel, out var directView))
            {
                SyncColumnFromModel(directModel, directView, e.PropertyName);
                return;
            }

            if (sender is Core.Models.IColumn innerSender)
            {
                EnsureLookupMaps();
                if (_ownerByInnerModel is not null &&
                    _ownerByInnerModel.TryGetValue(innerSender, out var ownerModel) &&
                    _cells.TryGetValue(ownerModel, out var ownerView))
                {
                    SyncColumnFromModel(ownerModel, ownerView, e.PropertyName);
                    return;
                }
            }

            foreach (var pair in _cells)
                SyncColumnFromModel(pair.Key, pair.Value, e.PropertyName);
        }

        private void SyncColumnFromModel(Core.Models.IColumn<TModel> model, ColumnView view, string? propertyName)
        {
            if (propertyName is null || propertyName == nameof(Core.Models.IColumn.Width))
            {
                var avaloniaWidth = model.Width.ToAvalonia();
                if (view.Cell.Width != avaloniaWidth)
                {
                    var index = _columns.IndexOf(view.Cell);
                    if (index >= 0) _columns.SetColumnWidth(index, avaloniaWidth);
                    else ((IUpdateColumnLayout)view.Cell).SetWidth(avaloniaWidth);
                }
            }

            if (propertyName == nameof(Core.Models.IColumn.SortDirection))
            {
                view.Cell.SortDirection = model.SortDirection;
                if (view.LastModelSortDirection != model.SortDirection)
                {
                    ref var entry = ref CollectionsMarshal.GetValueRefOrNullRef(_cells, model);
                    if (!Unsafe.IsNullRef(ref entry))
                        entry = entry with { LastModelSortDirection = model.SortDirection };
                }
            }
            else if (propertyName is null)
            {
                if (model.SortDirection != view.LastModelSortDirection)
                {
                    view.Cell.SortDirection = model.SortDirection;
                    ref var entry = ref CollectionsMarshal.GetValueRefOrNullRef(_cells, model);
                    if (!Unsafe.IsNullRef(ref entry))
                        entry = entry with { LastModelSortDirection = model.SortDirection };
                }
            }

            if (propertyName is null || propertyName == nameof(Core.Models.IColumn.SortMemberPath))
            {
                if (view.Cell is ColumnBase<TModel> columnBase)
                    columnBase.SortMemberPath = model.SortMemberPath;
            }

            if (propertyName is null || propertyName == nameof(Core.Models.IColumn.Header))
            {
                if (view.Cell is ColumnBase<TModel> columnBase)
                    columnBase.Header = model.Header;
                else if (view.Cell is CellColumnBase<TModel> cellColumnBase)
                    cellColumnBase.Header = model.Header;
                else if (view.Cell is ExpanderColumnPresentation<TModel> expander)
                    expander.NotifyHeaderChanged();
            }
        }
        private readonly record struct ColumnView(ICellColumn<TModel> Cell, string? Key, ListSortDirection? LastModelSortDirection);
        private sealed class PresentationColumns : ColumnListBase<ICellColumn<TModel>>, IColumns
        {
            private readonly TreeDataGridPresentation<TModel> _owner;
            public PresentationColumns(TreeDataGridPresentation<TModel> owner) => _owner = owner;
            public new void SetColumnWidth(int index, GridLength width)
            {
                base.SetColumnWidth(index, width);
                if (_owner.GetModel(this[index]) is { } model) model.Width = width.ToCore();
            }
        }
    }
}
