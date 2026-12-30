using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Metadata;
using Avalonia.Threading;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;
using TreeDataGrid.Controls.A.Utils;

namespace TreeDataGrid.Controls.A
{
    public partial class TreeDataGrid
    {
        public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
            AvaloniaProperty.Register<TreeDataGrid, IEnumerable?>(nameof(ItemsSource));

        public static readonly StyledProperty<TreeDataGridSelectionMode> SelectionModeProperty =
            AvaloniaProperty.Register<TreeDataGrid, TreeDataGridSelectionMode>(
                nameof(SelectionMode),
                TreeDataGridSelectionMode.Row);

        public static readonly StyledProperty<object?> SelectedItemProperty =
            AvaloniaProperty.Register<TreeDataGrid, object?>(
                nameof(SelectedItem),
                defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<IList?> SelectedItemsProperty =
            AvaloniaProperty.Register<TreeDataGrid, IList?>(
                nameof(SelectedItems),
                defaultBindingMode: BindingMode.TwoWay);

        private static readonly IReadOnlyList<object> s_emptyPlaceholderItems = Array.Empty<object>();
        private ITreeDataGridSource? _explicitSource;
        private ITreeDataGridSource? _generatedSource;
        private ITreeSelectionModel? _rowSelectionModel;
        private ITreeDataGridCellSelectionModel? _cellSelectionModel;
        private INotifyCollectionChanged? _subscribedSelectedItems;
        private bool _updatingSelectionMode;
        private bool _selectionModelEventsSubscribed;
        private bool _syncingSelection;
        private bool _hasExternalSelectedItem;
        private List<TreeDataGridSelectionChangedEventArgs>? _deferredSelectionChangedEvents;
        private bool _deferredSelectedItemsSyncPending;
        private bool _isUsingPlaceholderItems;
        private TreeDataGridColumns? _columnDefinitions;
        private AvaloniaList<TreeDataGridSortDescription>? _sortDescriptions;
        private List<TreeDataGridColumn>? _trackedColumnDefinitions;
        private Dictionary<TreeDataGridColumn, IColumn<object>>? _generatedColumnMap;
        private Dictionary<IColumn<object>, TreeDataGridColumn>? _reverseGeneratedColumnMap;
        private Dictionary<TreeDataGridColumn, (GridLength Width, bool LockFit)>? _userResizedWidths;
        private Dictionary<TreeDataGridColumn, GridLength>? _lastConfiguredWidths;
        private List<TreeDataGridSortDescription>? _trackedSortDescriptions;
        private bool _applyingDefinitionWidth;
        private bool _hasAppliedSortDescriptions;

        [Content]
        public TreeDataGridColumns ColumnDefinitions => _columnDefinitions ??= CreateColumnDefinitions();

        public AvaloniaList<TreeDataGridSortDescription> SortDescriptions => _sortDescriptions ??= CreateSortDescriptions();

        internal bool HasSortDescriptions => _sortDescriptions is { Count: > 0 };
        internal bool HasColumnDefinitions => _columnDefinitions is { Count: > 0 };

        public IEnumerable? ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public TreeDataGridSelectionMode SelectionMode
        {
            get => GetValue(SelectionModeProperty);
            set => SetValue(SelectionModeProperty, value);
        }

        public object? SelectedItem
        {
            get => GetValue(SelectedItemProperty);
            set => SetValue(SelectedItemProperty, value);
        }

        public IList? SelectedItems
        {
            get => GetValue(SelectedItemsProperty);
            set => SetValue(SelectedItemsProperty, value);
        }

        public event EventHandler<TreeDataGridSelectionChangedEventArgs>? SelectionChanged;

        private void InitializeV12Support()
        {
        }

        private TreeDataGridColumns CreateColumnDefinitions()
        {
            var columns = new TreeDataGridColumns();
            columns.CollectionChanged += OnDeclarativeColumnsChanged;
            return columns;
        }

        private AvaloniaList<TreeDataGridSortDescription> CreateSortDescriptions()
        {
            var descriptions = new AvaloniaList<TreeDataGridSortDescription>();
            descriptions.CollectionChanged += OnSortDescriptionsChanged;
            return descriptions;
        }

        private void OnSortDescriptionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            SyncSortDescriptionTracking();
            ApplyDeclarativeSortDescriptions(clearWhenEmpty: _hasAppliedSortDescriptions);
        }

        private void SubscribeSortDescriptionTracking()
        {
            if (_sortDescriptions is { Count: > 0 })
                SyncSortDescriptionTracking();
        }

        private void UnsubscribeSortDescriptionTracking()
        {
            if (_trackedSortDescriptions is null || _trackedSortDescriptions.Count == 0)
                return;

            for (var i = 0; i < _trackedSortDescriptions.Count; ++i)
            {
                var desc = _trackedSortDescriptions[i];
                desc.PropertyChanged -= OnSortDescriptionPropertyChanged;
                desc.ColumnChanged -= OnSortDescriptionColumnChanged;
            }

            _trackedSortDescriptions.Clear();
        }

        private void SyncSortDescriptionTracking()
        {
            if (_sortDescriptions is null)
                return;

            if (_trackedSortDescriptions is not null)
            {
                for (var i = _trackedSortDescriptions.Count - 1; i >= 0; --i)
                {
                    var existing = _trackedSortDescriptions[i];
                    if (!_sortDescriptions.Contains(existing))
                    {
                        existing.PropertyChanged -= OnSortDescriptionPropertyChanged;
                        existing.ColumnChanged -= OnSortDescriptionColumnChanged;
                        _trackedSortDescriptions.RemoveAt(i);
                    }
                }
            }

            foreach (var desc in _sortDescriptions)
            {
                if (desc is null)
                    continue;

                _trackedSortDescriptions ??= new List<TreeDataGridSortDescription>();
                if (!_trackedSortDescriptions.Contains(desc))
                {
                    _trackedSortDescriptions.Add(desc);
                    desc.PropertyChanged += OnSortDescriptionPropertyChanged;
                    desc.ColumnChanged += OnSortDescriptionColumnChanged;
                }
            }
        }

        private void OnSortDescriptionPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == TreeDataGridSortDescription.SortMemberPathProperty ||
                e.Property == TreeDataGridSortDescription.ColumnHeaderProperty ||
                e.Property == TreeDataGridSortDescription.ColumnIndexProperty ||
                e.Property == TreeDataGridSortDescription.DirectionProperty)
            {
                ApplyDeclarativeSortDescriptions(clearWhenEmpty: _hasAppliedSortDescriptions);
            }
        }

        private void OnSortDescriptionColumnChanged(object? sender, EventArgs e)
        {
            ApplyDeclarativeSortDescriptions(clearWhenEmpty: _hasAppliedSortDescriptions);
        }

        private void ApplyDeclarativeSortDescriptions(bool clearWhenEmpty)
        {
            if (_presentation is null)
                return;

            if (_sortDescriptions is null || _sortDescriptions.Count == 0)
            {
                if (clearWhenEmpty)
                    ClearSort();
                return;
            }

            if (_presentation.SortBy(_sortDescriptions))
                _hasAppliedSortDescriptions = true;
        }

        private void OnDeclarativeColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            SyncColumnDefinitionParenting();
            RebuildGeneratedSource();
        }

        private void SyncColumnDefinitionParenting()
        {
            if (_columnDefinitions is null)
                return;

            if (_trackedColumnDefinitions is not null)
            {
                for (var i = _trackedColumnDefinitions.Count - 1; i >= 0; --i)
                {
                    var existing = _trackedColumnDefinitions[i];
                    if (!_columnDefinitions.Contains(existing))
                    {
                        existing.MetadataChanged -= OnColumnDefinitionMetadataChanged;
                        LogicalChildren.Remove(existing);
                        _userResizedWidths?.Remove(existing);
                        _lastConfiguredWidths?.Remove(existing);
                        _trackedColumnDefinitions.RemoveAt(i);
                    }
                }
            }

            foreach (var column in _columnDefinitions)
            {
                _trackedColumnDefinitions ??= new List<TreeDataGridColumn>();
                if (!_trackedColumnDefinitions.Contains(column))
                {
                    _trackedColumnDefinitions.Add(column);
                    if (!LogicalChildren.Contains(column))
                        LogicalChildren.Add(column);
                    column.MetadataChanged += OnColumnDefinitionMetadataChanged;
                }
            }
        }

        private void OnColumnDefinitionMetadataChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (sender is not TreeDataGridColumn definition)
                return;

            if (_generatedSource is null ||
                _generatedColumnMap is null ||
                !_generatedColumnMap.TryGetValue(definition, out var liveColumn))
                return;

            if (e.Property == TreeDataGridColumn.IsVisibleProperty)
            {
                ApplyColumnDefinitionVisibility(definition, liveColumn);
                return;
            }

            if (e.Property == TreeDataGridColumn.WidthProperty)
            {
                var newWidth = GetEffectiveDefinitionWidth(definition);
                if (_lastConfiguredWidths is not null &&
                    _lastConfiguredWidths.TryGetValue(definition, out var previousWidth) &&
                    previousWidth == newWidth)
                {
                    return;
                }

                (_lastConfiguredWidths ??= new())[definition] = newWidth;
                _userResizedWidths?.Remove(definition);
                if (GetGeneratedColumnList(_generatedSource) is { } cols && cols is IColumnFittingPolicy fittingPolicy)
                {
                    var idx = cols.IndexOf(liveColumn);
                    if (idx >= 0)
                        fittingPolicy.ClearUserResized(idx);
                }
                ApplyLiveColumnWidth(liveColumn, newWidth);
                return;
            }

            definition.ApplyMetadataToColumn(liveColumn, e.Property);

            if (e.Property == TreeDataGridColumn.MinWidthProperty ||
                e.Property == TreeDataGridColumn.MaxWidthProperty ||
                e.Property == TreeDataGridColumn.CanUserResizeProperty)
            {
                (_generatedSource.Columns as ColumnListBase<IColumn<object>>)?.InvalidateColumnLayout();
            }
        }

        private void ApplyColumnDefinitionVisibility(TreeDataGridColumn definition, IColumn<object> liveColumn)
        {
            if (_generatedSource is null)
                return;

            var columns = GetGeneratedColumnList(_generatedSource);
            if (columns is null)
                return;

            var isVisible = GetEffectiveDefinitionIsVisible(definition);
            var wasSorted = liveColumn.SortDirection is not null;
            var canSyncHidden = LegacyMultiColumnSortHelper.CanSyncSharedPath(liveColumn);

            if (!isVisible && liveColumn is IExpanderColumn<object>)
            {
                // Legacy hierarchical sources require the expander column to remain present in Columns.
                // Keeping liveColumn.IsVisible = true preserves sort indicator toggling while rendered.
                liveColumn.IsVisible = true;
                return;
            }

            liveColumn.IsVisible = isVisible;

            if (!isVisible)
            {
                liveColumn.SortDirection = null;

                var index = columns.IndexOf(liveColumn);
                if (index >= 0)
                    columns.RemoveAt(index);

                if (wasSorted)
                {
                    var hiddenPath = canSyncHidden ? LegacyMultiColumnSortHelper.NormalizePath(liveColumn.SortMemberPath) : null;
                    var hasRemainingSharedPeer = false;
                    List<TreeDataGridSortDescription>? remainingSorted = null;

                    foreach (var c in columns)
                    {
                        if (ReferenceEquals(c, liveColumn) || c.SortDirection is not { } dir)
                            continue;

                        if (hiddenPath is not null &&
                            LegacyMultiColumnSortHelper.CanSyncSharedPath(c) &&
                            string.Equals(LegacyMultiColumnSortHelper.NormalizePath(c.SortMemberPath), hiddenPath, StringComparison.Ordinal))
                        {
                            hasRemainingSharedPeer = true;
                            break;
                        }

                        remainingSorted ??= new List<TreeDataGridSortDescription>();
                        remainingSorted.Add(new TreeDataGridSortDescription(c, dir));
                    }

                    if (!hasRemainingSharedPeer)
                    {
                        if (remainingSorted is { Count: > 0 })
                        {
                            if (_generatedSource is FlatTreeDataGridSource<object> flat)
                                flat.SortBy(remainingSorted);
                            else if (_generatedSource is HierarchicalTreeDataGridSource<object> hierarchical)
                                hierarchical.SortBy(remainingSorted);
                        }
                        else
                        {
                            if (_generatedSource is FlatTreeDataGridSource<object> flat)
                                flat.ClearSort();
                            else if (_generatedSource is HierarchicalTreeDataGridSource<object> hierarchical)
                                hierarchical.ClearSort();
                        }
                    }
                }
            }
            else if (!columns.Contains(liveColumn))
            {
                var insertIndex = CalculateVisibleInsertIndex(definition, columns);
                columns.Insert(insertIndex, liveColumn);
                if (_userResizedWidths is not null &&
                    _userResizedWidths.TryGetValue(definition, out var preserved) &&
                    preserved.LockFit &&
                    columns is IColumnFittingPolicy fittingPolicy)
                {
                    fittingPolicy.MarkUserResized(insertIndex);
                }
                if (_generatedSource is FlatTreeDataGridSource<object> flat)
                    flat.SyncColumnDirection(liveColumn);
                else if (_generatedSource is HierarchicalTreeDataGridSource<object> hierarchical)
                    hierarchical.SyncColumnDirection(liveColumn);
                else
                    LegacyMultiColumnSortHelper.SyncSharedPathForColumn(columns, liveColumn);
            }
        }

        private int CalculateVisibleInsertIndex(TreeDataGridColumn targetDefinition, ColumnList<object> columns)
        {
            var insertIndex = 0;
            if (_columnDefinitions is null || _generatedColumnMap is null)
                return 0;

            foreach (var def in _columnDefinitions)
            {
                if (ReferenceEquals(def, targetDefinition))
                    break;

                if (_generatedColumnMap.TryGetValue(def, out var col) && columns.Contains(col))
                    ++insertIndex;
            }

            return Math.Min(insertIndex, columns.Count);
        }

        private void ApplyLiveColumnWidth(IColumn<object> liveColumn, GridLength width)
        {
            if (_generatedSource is null)
                return;

            var columns = GetGeneratedColumnList(_generatedSource);
            if (columns is null)
                return;

            _applyingDefinitionWidth = true;
            try
            {
                var index = columns.IndexOf(liveColumn);
                if (index >= 0)
                    columns.SetColumnWidth(index, width);
                else if (liveColumn is IUpdateColumnLayout layout)
                    layout.SetWidth(width);
            }
            finally
            {
                _applyingDefinitionWidth = false;
            }
        }

        private void OnGeneratedColumnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_applyingDefinitionWidth || sender is not IColumn<object> column)
                return;

            if (e.PropertyName == nameof(IColumn.Width) &&
                _reverseGeneratedColumnMap is not null &&
                _reverseGeneratedColumnMap.TryGetValue(column, out var definition))
            {
                var isUserResized = _generatedSource is not null &&
                    GetGeneratedColumnList(_generatedSource) is IColumnFittingPolicy fittingPolicy &&
                    fittingPolicy.IsUserResized(column);

                if (isUserResized)
                    (_userResizedWidths ??= new())[definition] = (column.Width, true);
                else if (column.Width.IsAbsolute)
                    (_userResizedWidths ??= new())[definition] = (column.Width, false);
                else
                    _userResizedWidths?.Remove(definition);
            }
        }

        private static GridLength GetEffectiveDefinitionWidth(TreeDataGridColumn definition)
        {
            if (definition is TreeDataGridHierarchicalExpanderColumn expander &&
                !expander.IsSet(TreeDataGridColumn.WidthProperty) &&
                expander.InnerColumn is not null)
            {
                return expander.InnerColumn.Width;
            }

            return definition.Width;
        }

        private static bool GetEffectiveDefinitionIsVisible(TreeDataGridColumn definition)
        {
            if (definition is TreeDataGridHierarchicalExpanderColumn expander &&
                !expander.IsSet(TreeDataGridColumn.IsVisibleProperty) &&
                expander.InnerColumn is not null)
            {
                return expander.InnerColumn.IsVisible;
            }

            return definition.IsVisible;
        }

        private void ReleaseGeneratedSource()
        {
            if (_generatedSource is null)
                return;

            var previousGenerated = _generatedSource;
            UnsubscribeGeneratedColumns();
            _generatedSource = null;
            DisposeGeneratedSource(previousGenerated);
        }

        private static ColumnList<object>? GetGeneratedColumnList(ITreeDataGridSource source)
        {
            return source switch
            {
                FlatTreeDataGridSource<object> flat => flat.Columns,
                HierarchicalTreeDataGridSource<object> hierarchical => hierarchical.Columns,
                _ => null,
            };
        }

        private void UnsubscribeGeneratedColumns()
        {
            if (_reverseGeneratedColumnMap is not null)
            {
                foreach (var col in _reverseGeneratedColumnMap.Keys)
                {
                    col.PropertyChanged -= OnGeneratedColumnPropertyChanged;
                    (col as IGeneratedColumnDisposable)?.DisposeGeneratedResources();
                    (col as IDisposable)?.Dispose();
                }

                _reverseGeneratedColumnMap.Clear();
            }

            _generatedColumnMap?.Clear();
        }

        private void ClearHiddenGeneratedColumnSortDirections()
        {
            if (_generatedColumnMap is null)
                return;

            foreach (var col in _generatedColumnMap.Values)
                col.SortDirection = null;
        }

        private void DisposeGeneratedSource(ITreeDataGridSource? source)
        {
            if (source is null)
                return;

            if (source.Selection is { } selection)
                selection.Source = null;

            if (source is IDisposable disposable)
                disposable.Dispose();
        }

        private void RebuildGeneratedSource()
        {
            var previousGenerated = _generatedSource;
            UnsubscribeGeneratedColumns();

            if (_columnDefinitions is null || _columnDefinitions.Count == 0 ||
                (ItemsSource is null && (_explicitSource is not null || Model is not null)))
            {
                if (_columnDefinitions is not null)
                {
                    foreach (var column in _columnDefinitions)
                        column.ClearSampleModel();
                }
                _isUsingPlaceholderItems = false;
                _generatedSource = null;
                UpdateActiveSource();
                if (!ReferenceEquals(previousGenerated, _generatedSource))
                    DisposeGeneratedSource(previousGenerated);
                return;
            }

            _isUsingPlaceholderItems = ItemsSource is null;
            var sample = ItemsSource is null ? null : TryGetSampleItem(ItemsSource);
            var modelType = sample?.GetType() ?? (ItemsSource is null ? null : TryGetItemType(ItemsSource));

            foreach (var column in _columnDefinitions)
                column.InitializeFromSample(sample, modelType);

            var items = ItemsSource is null ? s_emptyPlaceholderItems : GetSourceItems(ItemsSource);
            var isHierarchical = _columnDefinitions.Any(x => x is TreeDataGridHierarchicalExpanderColumn);

            ITreeDataGridSource nextSource;
            ColumnList<object> targetColumns;

            if (isHierarchical)
            {
                var source = new HierarchicalTreeDataGridSource<object>(items);
                nextSource = source;
                targetColumns = source.Columns;
            }
            else
            {
                var source = new FlatTreeDataGridSource<object>(items);
                nextSource = source;
                targetColumns = source.Columns;
            }

            var generatedMap = _generatedColumnMap ??= new();
            var reverseMap = _reverseGeneratedColumnMap ??= new();
            var lastConfigured = _lastConfiguredWidths ??= new();

            foreach (var definition in _columnDefinitions)
            {
                var configuredWidth = GetEffectiveDefinitionWidth(definition);
                var hadPreviousWidth = lastConfigured.TryGetValue(definition, out var previousConfiguredWidth);
                lastConfigured[definition] = configuredWidth;

                if (hadPreviousWidth && previousConfiguredWidth != configuredWidth)
                    _userResizedWidths?.Remove(definition);

                var created = definition.CreateUntypedColumn();

                var lockUserResized = false;
                if (_userResizedWidths is not null &&
                    _userResizedWidths.TryGetValue(definition, out var preserved) &&
                    created is IUpdateColumnLayout layout)
                {
                    layout.SetWidth(preserved.Width);
                    lockUserResized = preserved.LockFit;
                }

                generatedMap[definition] = created;
                reverseMap[created] = definition;
                created.PropertyChanged += OnGeneratedColumnPropertyChanged;

                if (GetEffectiveDefinitionIsVisible(definition) || created is IExpanderColumn<object>)
                {
                    if (created is IExpanderColumn<object>)
                        created.IsVisible = true;
                    targetColumns.Add(created);
                    if (lockUserResized && targetColumns is IColumnFittingPolicy fittingPolicy)
                        fittingPolicy.MarkUserResized(targetColumns.Count - 1);
                }
            }

            _generatedSource = nextSource;
            UpdateActiveSource();

            if (!ReferenceEquals(previousGenerated, _generatedSource))
                DisposeGeneratedSource(previousGenerated);
        }

        private void UpdateActiveSource()
        {
            if (Model is not null) return;
            var next = _explicitSource ?? _generatedSource;
            if (ReferenceEquals(_source, next) &&
                (next is null ? _presentation is null : _presentation is not null))
            {
                ApplySelectionMode();
                SelectionInteraction = _presentation?.SelectionInteraction;
                SubscribeSelectionModel();
                return;
            }
            var oldSource = _source;
            _source = next;
            ApplySelectionMode(_source);
            SetPresentation(next is null ? null : new Adapters.LegacySourcePresentation(next));
            RaisePropertyChanged(SourceProperty, oldSource, _source);
            RowsPresenter?.RecycleAllElements();
            RowsPresenter?.InvalidateMeasure();
        }

        private void ApplySelectionMode()
        {
            if (Model is null) ApplySelectionMode(_source);
            else if (!_updatingSelectionMode && IsSet(SelectionModeProperty))
            {
                _updatingSelectionMode = true;
                try { _presentation?.ApplySelectionMode(SelectionMode); }
                finally { _updatingSelectionMode = false; }
            }
        }

        private void OnNativeSelectionChanged(object? sender, TreeDataGridSelectionChangedEventArgs e)
        {
            if (_syncingSelection)
            {
                if (_isAttachedToVisualTree)
                    (_deferredSelectionChangedEvents ??= new()).Add(e);
                return;
            }

            SyncSelectionFromPresentation();
            if (_isAttachedToVisualTree) SelectionChanged?.Invoke(this, e);
        }

        private void OnSelectionSourceReset(object? sender, EventArgs e)
        {
            if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection)
                return;

            SyncSelectionFromPresentation();
        }

        private void OnSelectedItemPropertyChanged()
        {
            if (_syncingSelection)
                return;

            _hasExternalSelectedItem = IsSet(SelectedItemProperty);
            ApplySelectedItemToPresentation();
        }

        private void OnSelectedItemsPropertyChanged(IList? oldValue, IList? newValue)
        {
            UnsubscribeSelectedItemsCollection();
            SubscribeSelectedItemsCollection();

            if (_syncingSelection)
                return;

            if (oldValue is null &&
                newValue is { Count: 0 } &&
                (_presentation?.SelectedItems is { Count: > 0 } ||
                 (_hasExternalSelectedItem && SelectedItem is not null)))
            {
                SyncSelectionFromPresentation();
                return;
            }

            ApplySelectedItemsToPresentation();
        }

        private void SubscribeSelectedItemsCollection()
        {
            if (!_isAttachedToVisualTree || _subscribedSelectedItems is not null)
                return;

            if (SelectedItems is INotifyCollectionChanged incc)
            {
                incc.CollectionChanged += OnSelectedItemsCollectionChanged;
                _subscribedSelectedItems = incc;
            }
        }

        private void UnsubscribeSelectedItemsCollection()
        {
            if (_subscribedSelectedItems is null)
                return;

            _subscribedSelectedItems.CollectionChanged -= OnSelectedItemsCollectionChanged;
            _subscribedSelectedItems = null;
        }

        private void OnSelectedItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_syncingSelection)
                return;

            ApplySelectedItemsToPresentation(deferListWriteback: true);
        }

        private bool IsUsingPlaceholderItems =>
            _isUsingPlaceholderItems && Model is null && ReferenceEquals(_source, _generatedSource);

        private void ClearSelectionPropertiesOnPresentationRemoved()
        {
            if (_syncingSelection || IsUsingPlaceholderItems)
                return;

            _syncingSelection = true;
            try
            {
                if (SelectedItem is not null)
                    SetCurrentValue(SelectedItemProperty, null);

                if (SelectedItems is { Count: > 0 } target)
                {
                    if (!target.IsReadOnly && !target.IsFixedSize)
                        target.Clear();
                    else
                        SetCurrentValue(SelectedItemsProperty, new List<object?>());
                }
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        private void ReconcileSelectionOnPresentationChanged()
        {
            if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection || IsUsingPlaceholderItems)
                return;

            if (IsSet(SelectedItemsProperty) && SelectedItems is { Count: > 0 })
            {
                ApplySelectedItemsToPresentation();
            }
            else if (_hasExternalSelectedItem && SelectedItem is not null)
            {
                ApplySelectedItemToPresentation();
            }
            else if (_presentation.SelectedItems is { Count: > 0 } ||
                IsSet(SelectedItemProperty) ||
                IsSet(SelectedItemsProperty))
            {
                SyncSelectionFromPresentation();
            }
        }

        private void ApplySelectedItemToPresentation()
        {
            if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection || IsUsingPlaceholderItems)
                return;

            _syncingSelection = true;
            try
            {
                var target = SelectedItem;
                if (target is null)
                {
                    _presentation.ClearSelection();
                    SyncSelectedItemsListFromPresentationCore();
                    return;
                }

                var index = _presentation.FindModelIndex(target);
                if (index != default)
                {
                    _presentation.Select(index, replace: true);
                    SyncSelectedItemsListFromPresentationCore();
                }
                else
                {
                    _presentation.ClearSelection();
                    SetCurrentValue(SelectedItemProperty, null);
                    SyncSelectedItemsListFromPresentationCore();
                }
            }
            finally
            {
                _syncingSelection = false;
            }

            FlushDeferredSelectionChangedEvents();
        }

        private void ApplySelectedItemsToPresentation(bool deferListWriteback = false)
        {
            if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection || IsUsingPlaceholderItems)
                return;

            _syncingSelection = true;
            try
            {
                var requested = SelectedItems;
                if (requested is null || requested.Count == 0)
                {
                    _presentation.ClearSelection();
                    SetCurrentValue(SelectedItemProperty, null);
                    return;
                }

                var indexes = new List<IndexPath>(requested.Count);
                var seen = new HashSet<IndexPath>();
                for (var i = 0; i < requested.Count; ++i)
                {
                    var item = requested[i];
                    if (item is null)
                        continue;

                    var index = _presentation.FindModelIndex(item);
                    if (index != default && seen.Add(index))
                        indexes.Add(index);
                }

                _presentation.SelectBatch(indexes);
                SyncSelectedItemFromPresentationCore();
                if (deferListWriteback)
                    ScheduleDeferredSelectedItemsSync();
                else
                    SyncSelectedItemsListFromPresentationCore();
            }
            finally
            {
                _syncingSelection = false;
            }

            FlushDeferredSelectionChangedEvents();
        }

        private void FlushDeferredSelectionChangedEvents()
        {
            if (_deferredSelectionChangedEvents is null || _deferredSelectionChangedEvents.Count == 0)
                return;

            if (_deferredSelectionChangedEvents.Count == 1)
            {
                var single = _deferredSelectionChangedEvents[0];
                _deferredSelectionChangedEvents.Clear();
                SelectionChanged?.Invoke(this, single);
                return;
            }

            var events = _deferredSelectionChangedEvents.ToArray();
            _deferredSelectionChangedEvents.Clear();
            for (var i = 0; i < events.Length; ++i)
                SelectionChanged?.Invoke(this, events[i]);
        }

        private void ScheduleDeferredSelectedItemsSync()
        {
            if (_deferredSelectedItemsSyncPending)
                return;

            _deferredSelectedItemsSyncPending = true;
            Dispatcher.UIThread.Post(() =>
            {
                _deferredSelectedItemsSyncPending = false;
                SyncSelectionFromPresentation();
            }, DispatcherPriority.Send);
        }

        private void SyncSelectionFromPresentation()
        {
            if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection || IsUsingPlaceholderItems)
                return;

            _syncingSelection = true;
            try
            {
                SyncSelectedItemFromPresentationCore();
                SyncSelectedItemsListFromPresentationCore();
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        private void SyncSelectedItemFromPresentationCore()
        {
            var actual = _presentation?.SelectedItem;
            if (!Equals(SelectedItem, actual))
                SetCurrentValue(SelectedItemProperty, actual);
        }

        private void SyncSelectedItemsListFromPresentationCore()
        {
            var target = SelectedItems;
            if (target is null || _presentation is null)
                return;

            var actual = _presentation.SelectedItems;
            var actualCount = actual?.Count ?? 0;

            if (target.Count == actualCount)
            {
                var equal = true;
                for (var i = 0; i < actualCount; ++i)
                {
                    if (!Equals(target[i], actual![i]))
                    {
                        equal = false;
                        break;
                    }
                }

                if (equal)
                    return;
            }

            if (!target.IsReadOnly && !target.IsFixedSize)
            {
                target.Clear();
                for (var i = 0; i < actualCount; ++i)
                    target.Add(actual![i]);
            }
            else
            {
                var replacement = new List<object?>(actualCount);
                for (var i = 0; i < actualCount; ++i)
                    replacement.Add(actual![i]);
                SetCurrentValue(SelectedItemsProperty, replacement);
            }
        }

        private void ApplySelectionMode(ITreeDataGridSource? source)
        {
            if (source is null || _updatingSelectionMode || !ShouldApplySelectionMode(source))
                return;

            _updatingSelectionMode = true;

            try
            {
                var useCellSelection = (SelectionMode & TreeDataGridSelectionMode.Cell) == TreeDataGridSelectionMode.Cell;
                var singleSelect = (SelectionMode & TreeDataGridSelectionMode.Multiple) != TreeDataGridSelectionMode.Multiple;

                if (useCellSelection)
                {
                    if (source.Selection is not ITreeDataGridCellSelectionModel)
                        source.Selection = CreateCellSelectionModel(source);

                    SetSingleSelect(source.Selection, singleSelect);
                    if (ReferenceEquals(source, _generatedSource) && source.Selection is ITreeSelectionModel generatedSelection)
                        generatedSelection.PreserveSelectionOnSourceReset = true;
                }
                else
                {
                    if (source.Selection is ITreeDataGridCellSelectionModel || source.Selection is null)
                        source.Selection = CreateRowSelectionModel(source);

                    SetSingleSelect(source.Selection, singleSelect);
                    if (ReferenceEquals(source, _generatedSource) && source.Selection is ITreeSelectionModel generatedSelection)
                        generatedSelection.PreserveSelectionOnSourceReset = true;
                }
            }
            finally
            {
                _updatingSelectionMode = false;
            }
        }

        private bool ShouldApplySelectionMode(ITreeDataGridSource source)
        {
            return ReferenceEquals(source, _generatedSource) || IsSet(SelectionModeProperty);
        }

        private void SubscribeSelectionModel()
        {
            UnsubscribeSelectionModelEvents();

            _rowSelectionModel = _source?.Selection as ITreeSelectionModel;
            _cellSelectionModel = _source?.Selection as ITreeDataGridCellSelectionModel;

            if (_source?.Selection is ITreeSelectionModel rowSelection &&
                _source.Selection is not ITreeDataGridCellSelectionModel)
            {
                _rowSelectionModel = rowSelection;
            }
            else
            {
                _rowSelectionModel = null;
            }

            SubscribeSelectionModelEvents();
        }

        private void SubscribeSelectionModelEvents()
        {
            if (!_isAttachedToVisualTree || _selectionModelEventsSubscribed)
                return;

            if (_rowSelectionModel is not null)
            {
                _rowSelectionModel.SelectionChanged += OnRowSelectionChanged;
                _rowSelectionModel.SourceReset += OnSelectionSourceReset;
            }

            if (_cellSelectionModel is not null)
                _cellSelectionModel.SelectionChanged += OnCellSelectionChanged;

            _selectionModelEventsSubscribed = _rowSelectionModel is not null || _cellSelectionModel is not null;
        }

        private void UnsubscribeSelectionModelEvents()
        {
            if (!_selectionModelEventsSubscribed)
                return;

            if (_rowSelectionModel is not null)
            {
                _rowSelectionModel.SelectionChanged -= OnRowSelectionChanged;
                _rowSelectionModel.SourceReset -= OnSelectionSourceReset;
            }

            if (_cellSelectionModel is not null)
                _cellSelectionModel.SelectionChanged -= OnCellSelectionChanged;

            _selectionModelEventsSubscribed = false;
        }

        private void OnRowSelectionChanged(object? sender, TreeDataGridSelectionChangedEventArgs e)
        {
            if (_syncingSelection)
            {
                (_deferredSelectionChangedEvents ??= new()).Add(e);
                return;
            }

            SyncSelectionFromPresentation();
            SelectionChanged?.Invoke(this, e);
        }

        private void OnCellSelectionChanged(object? sender, TreeDataGridSelectionChangedEventArgs e)
        {
            SelectionChanged?.Invoke(this, e);
        }

        private static object? TryGetSampleItem(IEnumerable items)
        {
            if (items is IList list)
            {
                for (var i = 0; i < list.Count; ++i)
                {
                    if (list[i] is not null)
                        return list[i];
                }

                return null;
            }

            foreach (var item in items)
            {
                if (item is not null)
                    return item;
            }

            return null;
        }

        private static Type? TryGetItemType(IEnumerable items)
        {
            var type = items.GetType();

            if (type.IsArray)
                return type.GetElementType();

            if (type.IsGenericType &&
                type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                return type.GetGenericArguments()[0];
            }

            foreach (var iface in type.GetInterfaces())
            {
                if (iface.IsGenericType &&
                    iface.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                {
                    return iface.GetGenericArguments()[0];
                }
            }

            return null;
        }

        private static IEnumerable<object> GetSourceItems(IEnumerable items)
        {
            if ((items is IList || items is INotifyCollectionChanged) &&
                items is IEnumerable<object> typedItems)
            {
                return typedItems;
            }

            return EnumerateItems(items);
        }

        private static IEnumerable<object> EnumerateItems(IEnumerable items)
        {
            foreach (var item in items)
            {
                if (item is not null)
                    yield return item;
            }
        }

        private static ITreeDataGridSelection CreateRowSelectionModel(ITreeDataGridSource source)
        {
            if (source is ITreeDataGridSelectionFactory factory)
                return factory.CreateRowSelectionModel();

            throw new InvalidOperationException(
                $"Source '{source.GetType().FullName}' does not support automatic row selection model creation.");
        }

        private static ITreeDataGridSelection CreateCellSelectionModel(ITreeDataGridSource source)
        {
            if (source is ITreeDataGridSelectionFactory factory)
                return factory.CreateCellSelectionModel();

            throw new InvalidOperationException(
                $"Source '{source.GetType().FullName}' does not support automatic cell selection model creation.");
        }

        private static void SetSingleSelect(object? selection, bool singleSelect)
        {
            if (selection is ITreeSelectionModel treeSelection)
            {
                treeSelection.SingleSelect = singleSelect;
                return;
            }

            if (selection is ITreeDataGridSingleSelectSupport support)
                support.SingleSelect = singleSelect;
        }
    }
}
