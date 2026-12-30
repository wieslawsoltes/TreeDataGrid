using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

#nullable enable

namespace TreeDataGrid.Abstractions.Selection
{
    public abstract class TreeSelectionModelBase<T> : ITreeSelectionModel, INotifyPropertyChanged
    {
        private readonly TreeSelectionNode<T> _root;
        private int _count;
        private bool _singleSelect = true;
        private IndexPath _anchorIndex;
        private IndexPath _rangeAnchorIndex;
        private IndexPath _selectedIndex;
        private Operation? _operation;
        private TreeSelectedIndexes<T>? _selectedIndexes;
        private TreeSelectedItems<T>? _selectedItems;
        private int _collectionChanging;
        private int _commitDepth;
        private EventHandler<TreeSelectionModelSelectionChangedEventArgs>? _untypedSelectionChanged;
        private IndexPath _oldSelectedIndexDuringSourceChange;
        private IndexPath _oldAnchorIndexDuringSourceChange;
        private IndexPath _oldRangeAnchorIndexDuringSourceChange;
        private bool _selectedIndexMovedDuringSourceChange;
        private bool _anchorIndexMovedDuringSourceChange;
        private bool _rangeAnchorIndexMovedDuringSourceChange;
        private bool _preserveSelectionOnSourceReset;
        private T? _trackedSelectedItem;
        private List<(IndexPath Path, T? Item)>? _trackedSelectedItems;
        private bool _reconcilingReset;

        protected TreeSelectionModelBase()
        {
            _root = new(this);
        }

        protected TreeSelectionModelBase(IEnumerable source)
            : this()
        {
            Source = source;
        }

        public int Count
        {
            get => _count;
            private set
            {
                if (_count != value)
                {
                    _count = value;
                    RaisePropertyChanged(nameof(Count));
                }
            }
        }

        public bool SingleSelect
        {
            get => _singleSelect;
            set
            {
                if (_singleSelect != value)
                {
                    if (value == true)
                    {
                        SelectedIndex = _selectedIndex;
                    }

                    _singleSelect = value;

                    RaisePropertyChanged(nameof(SingleSelect));
                }
            }
        }

        public bool PreserveSelectionOnSourceReset
        {
            get => _preserveSelectionOnSourceReset;
            set
            {
                if (_preserveSelectionOnSourceReset != value)
                {
                    _preserveSelectionOnSourceReset = value;
                    if (value)
                        CaptureTrackedSelection();
                    else
                    {
                        _trackedSelectedItems = null;
                        _trackedSelectedItem = default;
                    }
                    RaisePropertyChanged(nameof(PreserveSelectionOnSourceReset));
                }
            }
        }

        public IndexPath SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                using var update = BatchUpdate();
                Clear();
                Select(value, updateRangeAnchorIndex: true);
            }
        }

        public IReadOnlyList<IndexPath> SelectedIndexes => _selectedIndexes ??= new(this);
        public T? SelectedItem
        {
            get => Source is null || _selectedIndex == default ? default : GetSelectedItemAt(_selectedIndex);
        }

        public IReadOnlyList<T?> SelectedItems => _selectedItems ??= new(this);

        public IndexPath AnchorIndex
        {
            get => _anchorIndex;
            set
            {
                if (value != default && !TryGetItemAt(value, out _))
                    return;
                using var update = BatchUpdate();
                update.Operation.AnchorIndex = value;
            }
        }

        public IndexPath RangeAnchorIndex
        {
            get => _rangeAnchorIndex;
            set
            {
                if (value != default && !TryGetItemAt(value, out _))
                    return;
                using var update = BatchUpdate();
                update.Operation.RangeAnchorIndex = value;
            }
        }

        object? ITreeSelectionModel.SelectedItem => SelectedItem;
        IReadOnlyList<object?> ITreeSelectionModel.SelectedItems => _selectedItems ??= new(this);

        IEnumerable? ITreeSelectionModel.Source
        {
            get => Source;
            set => throw new NotSupportedException();
        }

        internal TreeSelectionNode<T> Root => _root;

        internal void ResetChildrenSource(in IndexPath parentIndex, IEnumerable<T>? source) =>
            GetNode(parentIndex)?.ResetSource(source);

        protected bool IsSourceCollectionChanging => _collectionChanging > 0;

        protected IEnumerable? Source
        {
            get => _root.Source;
            set
            {
                if (_root.Source != value)
                {
                    if (value is null)
                    {
                        _root.ClearRangesSilent();
                        _count = 0;
                        _selectedIndex = default;
                        _anchorIndex = default;
                        _rangeAnchorIndex = default;
                        _trackedSelectedItems = null;
                        _trackedSelectedItem = default;
                        _root.Source = null;
                        return;
                    }

                    if (_preserveSelectionOnSourceReset &&
                        _root.Source is object &&
                        _trackedSelectedItems is { Count: > 0 } tracked)
                    {
                        var previousItems = tracked.ToArray();
                        var previousPrimary = _trackedSelectedItem;
                        var oldCount = _count;
                        var oldSelectedIndex = _selectedIndex;
                        var oldAnchorIndex = _anchorIndex;
                        var oldRangeAnchorIndex = _rangeAnchorIndex;
                        _root.ClearRangesSilent();
                        _count = 0;
                        _selectedIndex = default;
                        _anchorIndex = default;
                        _rangeAnchorIndex = default;
                        _root.Source = value;
                        ReconcileTrackedSelection(
                            previousItems,
                            previousPrimary,
                            raiseSourceReset: false,
                            parentIndex: default,
                            oldCount: oldCount,
                            oldSelectedIndex: oldSelectedIndex,
                            oldAnchorIndex: oldAnchorIndex,
                            oldRangeAnchorIndex: oldRangeAnchorIndex);
                        return;
                    }

                    if (_root.Source is object)
                    {
                        using var update = BatchUpdate();
                        Clear();
                    }

                    _root.Source = value;
                }
            }
        }

        public event EventHandler<TreeSelectionModelSelectionChangedEventArgs<T>>? SelectionChanged;
        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler<TreeSelectionModelIndexesChangedEventArgs>? IndexesChanged;
        public event EventHandler<TreeSelectionModelSourceResetEventArgs>? SourceReset;

        event EventHandler<TreeSelectionModelSelectionChangedEventArgs>? ITreeSelectionModel.SelectionChanged
        {
            add => _untypedSelectionChanged += value;
            remove => _untypedSelectionChanged -= value;
        }

        public BatchUpdateOperation BatchUpdate() => new(this);

        public void BeginBatchUpdate()
        {
            _operation ??= new Operation(this);
            ++_operation.UpdateCount;
        }

        public void EndBatchUpdate()
        {
            if (_operation is null || _operation.UpdateCount == 0)
                throw new InvalidOperationException("No batch update in progress.");
            if (--_operation.UpdateCount == 0)
                CommitOperation(_operation);
        }

        public void Clear()
        {
            using var update = BatchUpdate();
            var o = update.Operation;
            _root.Clear(o);
            o.SelectedRanges = null;
            o.SelectedIndex = default;
        }

        public void Deselect(IndexPath index)
        {
            if (!IsSelected(index))
                return;

            using var update = BatchUpdate();
            var o = update.Operation;

            o.DeselectedRanges ??= new();
            o.SelectedRanges?.Remove(index);
            o.DeselectedRanges.Add(index);

            if (o.DeselectedRanges?.Contains(_selectedIndex) == true)
                o.SelectedIndex = GetFirstSelectedIndex(_root, except: o.DeselectedRanges);
        }

        public bool IsSelected(IndexPath index)
        {
            if (index == default)
                return false;
            var node = GetNode(index[..^1]);
            return IndexRange.Contains(node?.Ranges, index[^1]);
        }

        public void Select(IndexPath index) => Select(index, updateRangeAnchorIndex: false);

        protected internal abstract IEnumerable<T>? GetChildren(T node);

        protected virtual bool TryGetItemAt(IndexPath index, out T? result)
        {
            var items = (IEnumerable<T>?)_root.ItemsView;
            var count = index.Count;

            for (var i = 0; i < count; ++i)
            {
                if (items is null)
                {
                    result = default;
                    return false;
                }

                if (TryGetElementAt(items, index[i], out var item))
                {
                    if (i == count - 1)
                    {
                        result = item;
                        return true;
                    }
                    else
                    {
                        items = GetChildren(item);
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

        protected virtual void OnSourceCollectionChangeFinished()
        {
        }

        protected void RaisePropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        internal T GetSelectedItemAt(in IndexPath path)
        {
            if (path == default)
                throw new ArgumentOutOfRangeException(nameof(path));
            if (Source is null)
                throw new InvalidOperationException("Cannot get item from null Source.");

            var node = GetNode(path[..^1]);

            if (node?.ItemsView is { } itemsView && path[^1] >= 0 && path[^1] < itemsView.Count)
                return itemsView[path[^1]];

            if (TryGetItemAt(path, out var item))
                return item!;

            throw new ArgumentOutOfRangeException(nameof(path));
        }

        internal void OnNodeCollectionChangeStarted()
        {
            if (_collectionChanging == 0)
            {
                _oldSelectedIndexDuringSourceChange = _selectedIndex;
                _oldAnchorIndexDuringSourceChange = _anchorIndex;
                _oldRangeAnchorIndexDuringSourceChange = _rangeAnchorIndex;
                _selectedIndexMovedDuringSourceChange = false;
                _anchorIndexMovedDuringSourceChange = false;
                _rangeAnchorIndexMovedDuringSourceChange = false;
            }

            ++_collectionChanging;
        }

        internal void OnNodeCollectionChanged(
            IndexPath parentIndex,
            int shiftStartIndex,
            int shiftEndIndex,
            int shiftDelta,
            bool raiseIndexesChanged,
            IReadOnlyList<T?>? removed,
            int moveOldIndex = -1,
            int moveNewIndex = -1,
            int moveCount = 0,
            int replaceOldIndex = -1,
            int replaceOldCount = 0,
            int replaceNewCount = 0)
        {
            if (_operation?.UpdateCount > 0)
                throw new InvalidOperationException("Source collection was modified during selection update.");
            if (shiftDelta == 0 && !(removed?.Count > 0) && !raiseIndexesChanged && replaceOldIndex < 0)
                return;

            if (raiseIndexesChanged)
            {
                if (IndexesChanged is not null)
                {
                    IndexesChanged.Invoke(
                        this,
                        new TreeSelectionModelIndexesChangedEventArgs(parentIndex, shiftStartIndex, shiftEndIndex, shiftDelta));
                }
                OnIndexesChangedCore();
            }

            // Shift or clear the selected and anchor indexes according to the shift index/delta.
            var hadSelection = _selectedIndex != default;
            var selectedIndexChanged = false;
            if (!_selectedIndexMovedDuringSourceChange)
            {
                selectedIndexChanged = MapCollectionIndex(ref _selectedIndex);
            }

            var anchorIndexChanged = false;
            if (!_anchorIndexMovedDuringSourceChange)
            {
                anchorIndexChanged = MapCollectionIndex(ref _anchorIndex);
            }

            var rangeAnchorIndexChanged = false;
            if (!_rangeAnchorIndexMovedDuringSourceChange)
            {
                rangeAnchorIndexChanged = MapCollectionIndex(ref _rangeAnchorIndex);
            }

            bool MapCollectionIndex(ref IndexPath path) =>
                moveCount > 0 ?
                    MoveIndex(parentIndex, moveOldIndex, moveNewIndex, moveCount, ref path) :
                replaceOldIndex >= 0 ?
                    ReplaceIndex(parentIndex, replaceOldIndex, replaceOldCount, replaceNewCount, ref path) :
                    ShiftIndex(parentIndex, shiftStartIndex, shiftDelta, ref path);

            var selectedItemChanged = false;

            // Check that the selected index is still selected in the node. It can get
            // unselected as the result of a replace operation.
            if (hadSelection && !IsSelected(_selectedIndex))
            {
                _selectedIndex = GetFirstSelectedIndex(_root);
                selectedIndexChanged = selectedItemChanged = true;
            }

            if (removed?.Count > 0)
                Count -= removed.Count;

            if (_preserveSelectionOnSourceReset &&
                (removed?.Count > 0 || selectedItemChanged || (raiseIndexesChanged && _count > 0)))
            {
                CaptureTrackedSelection();
            }

            if (removed?.Count > 0)
            {
                if (SelectionChanged is not null || _untypedSelectionChanged is not null)
                {
                    var e = new TreeSelectionModelSelectionChangedEventArgs<T>(deselectedItems: removed);
                    SelectionChanged?.Invoke(this, e);
                    _untypedSelectionChanged?.Invoke(this, e);
                }
                OnSelectionChangedCore();
            }

            if (_selectedIndexMovedDuringSourceChange &&
                _oldSelectedIndexDuringSourceChange != _selectedIndex)
            {
                selectedIndexChanged = true;
            }

            if (_anchorIndexMovedDuringSourceChange &&
                _oldAnchorIndexDuringSourceChange != _anchorIndex)
            {
                anchorIndexChanged = true;
            }

            if (_rangeAnchorIndexMovedDuringSourceChange &&
                _oldRangeAnchorIndexDuringSourceChange != _rangeAnchorIndex)
            {
                rangeAnchorIndexChanged = true;
            }

            if (selectedIndexChanged)
                RaisePropertyChanged(nameof(SelectedIndex));
            if (selectedItemChanged)
                RaisePropertyChanged(nameof(SelectedItem));
            if (anchorIndexChanged)
                RaisePropertyChanged(nameof(AnchorIndex));
            if (rangeAnchorIndexChanged)
                RaisePropertyChanged(nameof(RangeAnchorIndex));
        }

        internal void OnNodeSelectionMoved(
            IndexPath parentIndex,
            IReadOnlyList<IndexRange> oldSelectedRanges,
            IReadOnlyList<IndexRange> newSelectedRanges,
            IReadOnlyList<T?> movedItems)
        {
            _ = movedItems;

            _selectedIndexMovedDuringSourceChange |= TryMoveIndex(parentIndex, oldSelectedRanges, newSelectedRanges, ref _selectedIndex);
            _anchorIndexMovedDuringSourceChange |= TryMoveIndex(parentIndex, oldSelectedRanges, newSelectedRanges, ref _anchorIndex);
            _rangeAnchorIndexMovedDuringSourceChange |= TryMoveIndex(parentIndex, oldSelectedRanges, newSelectedRanges, ref _rangeAnchorIndex);
        }

        internal void OnNodeCollectionChangeFinished()
        {
            if (--_collectionChanging == 0)
            {
                _oldSelectedIndexDuringSourceChange = default;
                _oldAnchorIndexDuringSourceChange = default;
                _oldRangeAnchorIndexDuringSourceChange = default;
                _selectedIndexMovedDuringSourceChange = false;
                _anchorIndexMovedDuringSourceChange = false;
                _rangeAnchorIndexMovedDuringSourceChange = false;
                OnSourceCollectionChangeFinished();
            }
        }

        protected internal virtual void OnNodeCollectionReset(IndexPath parentIndex, int removeCount)
        {
            if (_preserveSelectionOnSourceReset &&
                !_reconcilingReset &&
                _trackedSelectedItems is { Count: > 0 } tracked)
            {
                var previousItems = tracked.ToArray();
                var previousPrimary = _trackedSelectedItem;
                var oldCount = _count;
                var oldSelectedIndex = _selectedIndex;
                var oldAnchorIndex = _anchorIndex;
                var oldRangeAnchorIndex = _rangeAnchorIndex;
                _count -= removeCount;
                ReconcileTrackedSelection(
                    previousItems,
                    previousPrimary,
                    raiseSourceReset: true,
                    parentIndex: parentIndex,
                    oldCount: oldCount,
                    oldSelectedIndex: oldSelectedIndex,
                    oldAnchorIndex: oldAnchorIndex,
                    oldRangeAnchorIndex: oldRangeAnchorIndex);
                return;
            }

            var selectedIndexChanged = false;
            var anchorIndexChanged = false;
            var rangeAnchorIndexChanged = false;
            var selectedItemChanged = false;

            // Check that the selected index is still selected in the node. It can get
            // unselected as the result of a replace operation.
            if (_selectedIndex != default && !IsSelected(_selectedIndex))
            {
                _selectedIndex = GetFirstSelectedIndex(_root);
                selectedIndexChanged = selectedItemChanged = true;
            }

            // If the anchor index is invalid, clear it.
            if (_anchorIndex != default && !TryGetItemAt(_anchorIndex, out _))
            {
                _anchorIndex = default;
                anchorIndexChanged = true;
            }

            if (_rangeAnchorIndex != default && !TryGetItemAt(_rangeAnchorIndex, out _))
            {
                _rangeAnchorIndex = default;
                rangeAnchorIndexChanged = true;
            }

            Count -= removeCount;
            CaptureTrackedSelection();
            SourceReset?.Invoke(this, new TreeSelectionModelSourceResetEventArgs(parentIndex));
            OnSourceResetCore();

            if (selectedIndexChanged)
                RaisePropertyChanged(nameof(SelectedIndex));
            if (selectedItemChanged)
                RaisePropertyChanged(nameof(SelectedItem));
            if (anchorIndexChanged)
                RaisePropertyChanged(nameof(AnchorIndex));
            if (rangeAnchorIndexChanged)
                RaisePropertyChanged(nameof(RangeAnchorIndex));
        }

        private void CaptureTrackedSelection()
        {
            if (!_preserveSelectionOnSourceReset || _reconcilingReset)
                return;

            if (Source is null || Count == 0)
            {
                _trackedSelectedItems = null;
                _trackedSelectedItem = default;
                return;
            }

            var items = new List<(IndexPath Path, T? Item)>(Count);
            foreach (var index in SelectedIndexes)
            {
                TryGetItemAt(index, out var item);
                items.Add((index, item));
            }

            _trackedSelectedItems = items;
            _trackedSelectedItem = _selectedIndex != default ? SelectedItem : default;
        }

        internal virtual void OnSelectionChangedCore()
        {
        }

        internal virtual void OnIndexesChangedCore()
        {
        }

        internal virtual void OnSourceResetCore()
        {
        }

        internal virtual void OnSelectionReconciled()
        {
        }

        private void ReconcileTrackedSelection(
            (IndexPath Path, T? Item)[] previousItems,
            T? previousPrimary,
            bool raiseSourceReset,
            IndexPath parentIndex,
            int oldCount,
            IndexPath oldSelectedIndex,
            IndexPath oldAnchorIndex,
            IndexPath oldRangeAnchorIndex)
        {
            _reconcilingReset = true;
            try
            {
                var removedItems = new List<T?>();
                var restoredPrimary = default(IndexPath);
                var comparer = EqualityComparer<T>.Default;
                var isSubtreeReset = parentIndex != default;

                if (isSubtreeReset &&
                    oldSelectedIndex != default &&
                    !parentIndex.IsAncestorOf(oldSelectedIndex) &&
                    IsSelected(oldSelectedIndex))
                {
                    restoredPrimary = oldSelectedIndex;
                }

                foreach (var entry in previousItems)
                {
                    if (isSubtreeReset && !parentIndex.IsAncestorOf(entry.Path))
                        continue;

                    var item = entry.Item;
                    if (TryFindUnselectedItemPath(item, parentIndex, out var newPath))
                    {
                        if (SingleSelect && _count > 0)
                        {
                            removedItems.Add(item);
                            continue;
                        }

                        var node = GetOrCreateNode(newPath[..^1]);
                        if (node is not null)
                        {
                            _count += node.CommitSelect(new IndexRange(newPath[^1], newPath[^1]));
                        }

                        if (restoredPrimary == default &&
                            (ReferenceEquals(item, previousPrimary) || comparer.Equals(item!, previousPrimary!)))
                        {
                            restoredPrimary = newPath;
                        }
                    }
                    else
                    {
                        removedItems.Add(item);
                    }
                }

                _selectedIndex = restoredPrimary != default ? restoredPrimary : GetFirstSelectedIndex(_root);
                if (_anchorIndex == default || !IsSelected(_anchorIndex))
                    _anchorIndex = _selectedIndex;
                if (_rangeAnchorIndex == default || !IsSelected(_rangeAnchorIndex))
                    _rangeAnchorIndex = _selectedIndex;

                _root.PruneEmptyChildren();

                _reconcilingReset = false;
                CaptureTrackedSelection();

                if (oldCount != _count)
                    RaisePropertyChanged(nameof(Count));

                if (raiseSourceReset)
                {
                    SourceReset?.Invoke(this, new TreeSelectionModelSourceResetEventArgs(parentIndex));
                    OnSourceResetCore();
                }

                if (removedItems.Count > 0)
                {
                    if (SelectionChanged is not null || _untypedSelectionChanged is not null)
                    {
                        var e = new TreeSelectionModelSelectionChangedEventArgs<T>(deselectedItems: removedItems);
                        SelectionChanged?.Invoke(this, e);
                        _untypedSelectionChanged?.Invoke(this, e);
                    }
                    OnSelectionChangedCore();
                }
                else
                {
                    OnSelectionReconciled();
                }

                if (oldSelectedIndex != _selectedIndex)
                    RaisePropertyChanged(nameof(SelectedIndex));
                RaisePropertyChanged(nameof(SelectedItem));
                if (oldAnchorIndex != _anchorIndex)
                    RaisePropertyChanged(nameof(AnchorIndex));
                if (oldRangeAnchorIndex != _rangeAnchorIndex)
                    RaisePropertyChanged(nameof(RangeAnchorIndex));
                RaisePropertyChanged(nameof(SelectedIndexes));
                RaisePropertyChanged(nameof(SelectedItems));
            }
            finally
            {
                _reconcilingReset = false;
            }
        }

        private bool TryFindUnselectedItemPath(T? target, IndexPath scopeParent, out IndexPath result)
        {
            IEnumerable<T>? startLevel;
            if (scopeParent == default)
            {
                startLevel = _root.ItemsView as IEnumerable<T>;
            }
            else if (TryGetItemAt(scopeParent, out var parentItem) && parentItem is not null)
            {
                startLevel = GetChildren(parentItem);
            }
            else
            {
                startLevel = null;
            }

            if (startLevel is null)
            {
                result = default;
                return false;
            }

            if (target is not null && TrySearch(startLevel, scopeParent, target, byReference: true, out result))
                return true;

            return TrySearch(startLevel, scopeParent, target, byReference: false, out result);

            bool TrySearch(IEnumerable<T> level, IndexPath rootParent, T? item, bool byReference, out IndexPath found)
            {
                var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
                return SearchLevel(level, rootParent, item, byReference, visited, out found);
            }

            bool SearchLevel(
                IEnumerable<T> level,
                IndexPath parent,
                T? item,
                bool byReference,
                HashSet<object> visited,
                out IndexPath found)
            {
                var comparer = EqualityComparer<T>.Default;
                var idx = 0;
                foreach (var current in level)
                {
                    var path = parent.Append(idx++);
                    var isMatch = byReference
                        ? ReferenceEquals(current, item)
                        : comparer.Equals(current, item!);
                    if (isMatch && !IsSelected(path))
                    {
                        found = path;
                        return true;
                    }

                    if (current is not null && visited.Add(current))
                    {
                        var children = GetChildren(current);
                        if (children is not null && SearchLevel(children, path, item, byReference, visited, out found))
                            return true;
                    }
                }

                found = default;
                return false;
            }
        }

        private IndexPath GetFirstSelectedIndex(TreeSelectionNode<T> node, IndexRanges? except = null)
        {
            if (node.Ranges.Count > 0)
            {
                var count = IndexRange.GetCount(node.Ranges);
                var index = 0;

                while (index < count)
                {
                    var result = node.Path.Append(IndexRange.GetAt(node.Ranges, index++));
                    if (except?.Contains(result) != true)
                        return result;
                }
            }

            if (node.Children is object)
            {
                foreach (var child in node.Children)
                {
                    if (child is not null)
                    {
                        var i = GetFirstSelectedIndex(child, except);

                        if (i != default)
                            return i;
                    }
                }
            }

            return default;
        }

        private TreeSelectionNode<T>? GetNode(in IndexPath path)
        {
            var depth = path.Count;
            var node = _root;

            for (var i = 0; i < depth; ++i)
            {
                node = node!.GetChild(path[i]);
                if (node is null)
                    break;
            }

            return node;
        }

        private TreeSelectionNode<T>? GetOrCreateNode(in IndexPath path)
        {
            var depth = path.Count;
            var node = _root;

            for (var i = 0; i < depth; ++i)
            {
                node = node!.GetOrCreateChild(path[i]);
                if (node is null)
                    break;
            }

            return node;
        }

        private void Select(IndexPath index, bool updateRangeAnchorIndex)
        {
            if (index == default || !TryGetItemAt(index, out _))
                return;

            using var update = BatchUpdate();
            var o = update.Operation;

            if (SingleSelect)
                Clear();

            o.DeselectedRanges?.Remove(index);

            if (!IsSelected(index))
            {
                o.SelectedRanges ??= new();
                o.SelectedRanges.Add(index);
            }

            if (o.SelectedIndex == default)
                o.SelectedIndex = index;

            o.AnchorIndex = index;

            if (updateRangeAnchorIndex)
                o.RangeAnchorIndex = index;
        }

        private void CommitOperation(Operation operation)
        {
            var oldAnchorIndex = _anchorIndex;
            var oldRangeAnchorIndex = _rangeAnchorIndex;
            var oldSelectedIndex = _selectedIndex;
            var indexesChanged = false;

            _selectedIndex = operation.SelectedIndex;
            _anchorIndex = operation.AnchorIndex;
            _rangeAnchorIndex = operation.RangeAnchorIndex;

            if (operation.SelectedRanges is not null)
            {
                indexesChanged |= CommitSelect(operation.SelectedRanges) > 0;
            }

            if (operation.DeselectedRanges is not null)
            {
                indexesChanged |= CommitDeselect(operation.DeselectedRanges) > 0;
            }

            Count += (operation.SelectedRanges?.Count ?? 0) - (operation.DeselectedRanges?.Count ?? 0);
            _operation = null;
            CaptureTrackedSelection();

            var hasSelectionChange = operation.DeselectedRanges?.Count > 0 ||
                operation.SelectedRanges?.Count > 0 ||
                operation.DeselectedItems is object;

            ++_commitDepth;
            try
            {
                if (hasSelectionChange)
                {
                    if (SelectionChanged is not null || _untypedSelectionChanged is not null)
                    {
                        var deselectedIndexes = operation.DeselectedRanges;
                        var selectedIndexes = operation.SelectedRanges;
                        var deselectedItems = operation.DeselectedItems ??
                            TreeSelectionChangedItems<T>.Create(this, deselectedIndexes);

                        var e = new TreeSelectionModelSelectionChangedEventArgs<T>(
                            deselectedIndexes,
                            selectedIndexes,
                            deselectedItems,
                            TreeSelectionChangedItems<T>.Create(this, selectedIndexes));
                        SelectionChanged?.Invoke(this, e);
                        _untypedSelectionChanged?.Invoke(this, e);
                    }
                    OnSelectionChangedCore();
                }
            }
            finally
            {
                if (--_commitDepth == 0)
                    _root.PruneEmptyChildren();
            }

            if (oldSelectedIndex != _selectedIndex)
            {
                indexesChanged = true;
                RaisePropertyChanged(nameof(SelectedIndex));
                RaisePropertyChanged(nameof(SelectedItem));
            }

            if (oldAnchorIndex != _anchorIndex)
                RaisePropertyChanged(nameof(AnchorIndex));

            if (oldRangeAnchorIndex != _rangeAnchorIndex)
                RaisePropertyChanged(nameof(RangeAnchorIndex));

            if (indexesChanged)
            {
                RaisePropertyChanged(nameof(SelectedIndexes));
                RaisePropertyChanged(nameof(SelectedItems));
            }
        }

        private int CommitSelect(IndexRanges selectedRanges)
        {
            var result = 0;

            foreach (var (parent, ranges) in selectedRanges.Ranges)
            {
                var node = GetOrCreateNode(parent);

                if (node is not null)
                {
                    foreach (var range in ranges)
                        result += node.CommitSelect(range);
                }
            }

            return result;
        }

        private int CommitDeselect(IndexRanges selectedRanges)
        {
            var result = 0;

            foreach (var (parent, ranges) in selectedRanges.Ranges)
            {
                var node = GetOrCreateNode(parent);

                if (node is not null)
                {
                    foreach (var range in ranges)
                        result += node.CommitDeselect(range);
                }
            }

            return result;
        }

        private static bool TryMoveIndex(
            IndexPath parentIndex,
            IReadOnlyList<IndexRange> oldSelectedRanges,
            IReadOnlyList<IndexRange> newSelectedRanges,
            ref IndexPath path)
        {
            if (path == default)
                return false;

            var depth = parentIndex.Count;

            if (path.Count <= depth)
                return false;

            if (parentIndex.Count > 0 && !parentIndex.IsAncestorOf(path))
                return false;

            var indexAtDepth = path[depth];
            var rangeCount = Math.Min(oldSelectedRanges.Count, newSelectedRanges.Count);

            for (var i = 0; i < rangeCount; ++i)
            {
                var oldRange = oldSelectedRanges[i];
                var newRange = newSelectedRanges[i];

                if (indexAtDepth >= oldRange.Begin && indexAtDepth <= oldRange.End)
                {
                    var offset = indexAtDepth - oldRange.Begin;
                    var newIndex = newRange.Begin + offset;

                    if (newIndex == indexAtDepth)
                        return false;

                    var indexes = path.ToArray();
                    indexes[depth] = newIndex;
                    path = new IndexPath(indexes);
                    return true;
                }
            }

            return false;
        }

        internal static bool ShiftIndex(IndexPath parentIndex, int shiftIndex, int shiftDelta, ref IndexPath path)
        {
            if (parentIndex.IsAncestorOf(path) && path[parentIndex.Count] >= shiftIndex)
            {
                var changeDepth = parentIndex.Count;
                var pathIndex = path[changeDepth];

                if (shiftDelta < 0 && pathIndex >= shiftIndex && pathIndex < shiftIndex - shiftDelta)
                {
                    // Item was removed, clear the path.
                    path = default;
                    return true;
                }

                if (pathIndex >= shiftIndex)
                {
                    // Item remains, but index was shifted.
                    var indexes = path.ToArray();
                    indexes[changeDepth] += shiftDelta;
                    path = new IndexPath(indexes);
                    return true;
                }
            }

            return false;
        }

        private static bool ReplaceIndex(
            IndexPath parentIndex,
            int oldIndex,
            int oldCount,
            int newCount,
            ref IndexPath path)
        {
            if (path == default || !parentIndex.IsAncestorOf(path))
                return false;

            var depth = parentIndex.Count;
            var current = path[depth];
            if (current < oldIndex)
                return false;
            if (current < oldIndex + oldCount)
            {
                path = default;
                return true;
            }

            var delta = newCount - oldCount;
            if (delta == 0)
                return false;
            var indexes = path.ToArray();
            indexes[depth] += delta;
            path = new IndexPath(indexes);
            return true;
        }

        private static bool MoveIndex(
            IndexPath parentIndex,
            int oldIndex,
            int newIndex,
            int count,
            ref IndexPath path)
        {
            if (path == default || !parentIndex.IsAncestorOf(path) || count <= 0 || oldIndex == newIndex)
                return false;

            var depth = parentIndex.Count;
            var current = path[depth];
            var mapped = current;

            if (current >= oldIndex && current < oldIndex + count)
                mapped = newIndex + current - oldIndex;
            else if (oldIndex < newIndex && current >= oldIndex + count && current < newIndex + count)
                mapped = current - count;
            else if (oldIndex > newIndex && current >= newIndex && current < oldIndex)
                mapped = current + count;

            if (mapped == current)
                return false;

            var indexes = path.ToArray();
            indexes[depth] = mapped;
            path = new IndexPath(indexes);
            return true;
        }

        private static bool TryGetElementAt(IEnumerable<T> items, int index, [MaybeNullWhen(false)] out T result)
        {
            if (items is IList<T> list)
            {
                if (index < list.Count)
                {
                    result = list[index];
                    return true;
                }
            }
            else if (items is IReadOnlyList<T> ro)
            {
                if (index < ro.Count)
                {
                    result = ro[index];
                    return true;
                }
            }
            else
            {
                foreach (var item in items)
                {
                    if (index-- == 0)
                    {
                        result = item;
                        return true;
                    }
                }
            }

            result = default;
            return false;
        }

        public struct BatchUpdateOperation : IDisposable
        {
            private readonly TreeSelectionModelBase<T> _owner;
            private bool _isDisposed;

            public BatchUpdateOperation(TreeSelectionModelBase<T> owner)
            {
                _owner = owner;
                _isDisposed = false;
                owner.BeginBatchUpdate();
            }

            internal Operation Operation => _owner._operation!;

            public void Dispose()
            {
                if (!_isDisposed)
                {
                    _owner?.EndBatchUpdate();
                    _isDisposed = true;
                }
            }
        }

        internal class Operation
        {
            public Operation(TreeSelectionModelBase<T> owner)
            {
                AnchorIndex = owner.AnchorIndex;
                RangeAnchorIndex = owner.RangeAnchorIndex;
                SelectedIndex = owner.SelectedIndex;
            }

            public int UpdateCount { get; set; }
            public bool IsSourceUpdate { get; set; }
            public IndexPath AnchorIndex { get; set; }
            public IndexPath RangeAnchorIndex { get; set; }
            public IndexPath SelectedIndex { get; set; }
            public IndexRanges? SelectedRanges { get; set; }
            public IndexRanges? DeselectedRanges { get; set; }
            public IReadOnlyList<T?>? DeselectedItems { get; set; }
        }
    }
}
