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
        private bool _deferredSelectedItemsSyncPending;
        private bool _isUsingPlaceholderItems;
        private readonly List<TreeDataGridColumn> _trackedColumnDefinitions = new();
        private readonly Dictionary<TreeDataGridColumn, IColumn<object>> _generatedColumnMap = new();
        private readonly Dictionary<IColumn<object>, TreeDataGridColumn> _reverseGeneratedColumnMap = new();
        private readonly Dictionary<TreeDataGridColumn, GridLength> _userResizedWidths = new();
        private readonly Dictionary<TreeDataGridColumn, GridLength> _lastConfiguredWidths = new();
        private readonly List<TreeDataGridSortDescription> _trackedSortDescriptions = new();
        private bool _applyingDefinitionWidth;
        private bool _hasAppliedSortDescriptions;

        [Content]
        public TreeDataGridColumns ColumnDefinitions { get; } = new();

        public AvaloniaList<TreeDataGridSortDescription> SortDescriptions { get; } = new();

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
            ColumnDefinitions.CollectionChanged += OnDeclarativeColumnsChanged;
            SortDescriptions.CollectionChanged += OnSortDescriptionsChanged;
        }

        private void OnSortDescriptionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            SyncSortDescriptionTracking();
            ApplyDeclarativeSortDescriptions(clearWhenEmpty: _hasAppliedSortDescriptions);
        }

        private void SyncSortDescriptionTracking()
        {
            for (var i = _trackedSortDescriptions.Count - 1; i >= 0; --i)
            {
                var existing = _trackedSortDescriptions[i];
                if (!SortDescriptions.Contains(existing))
                {
                    existing.PropertyChanged -= OnSortDescriptionPropertyChanged;
                    _trackedSortDescriptions.RemoveAt(i);
                }
            }

            foreach (var desc in SortDescriptions)
            {
                if (!_trackedSortDescriptions.Contains(desc))
                {
                    _trackedSortDescriptions.Add(desc);
                    desc.PropertyChanged += OnSortDescriptionPropertyChanged;
                }
            }
        }

        private void OnSortDescriptionPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            ApplyDeclarativeSortDescriptions(clearWhenEmpty: _hasAppliedSortDescriptions);
        }

        private void ApplyDeclarativeSortDescriptions(bool clearWhenEmpty)
        {
            if (_presentation is null)
                return;

            if (SortDescriptions.Count == 0)
            {
                if (clearWhenEmpty)
                {
                    _hasAppliedSortDescriptions = false;
                    _presentation.SortBy(Array.Empty<TreeDataGridSortDescription>());
                }
                return;
            }

            if (_presentation.SortBy(SortDescriptions))
                _hasAppliedSortDescriptions = true;
        }

        private void OnDeclarativeColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            SyncColumnDefinitionParenting();
            RebuildGeneratedSource();
        }

        private void SyncColumnDefinitionParenting()
        {
            for (var i = _trackedColumnDefinitions.Count - 1; i >= 0; --i)
            {
                var existing = _trackedColumnDefinitions[i];
                if (!ColumnDefinitions.Contains(existing))
                {
                    existing.MetadataChanged -= OnColumnDefinitionMetadataChanged;
                    LogicalChildren.Remove(existing);
                    _userResizedWidths.Remove(existing);
                    _lastConfiguredWidths.Remove(existing);
                    _trackedColumnDefinitions.RemoveAt(i);
                }
            }

            foreach (var column in ColumnDefinitions)
            {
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

            if (_generatedSource is null || !_generatedColumnMap.TryGetValue(definition, out var liveColumn))
                return;

            if (e.Property == TreeDataGridColumn.IsVisibleProperty)
            {
                ApplyColumnDefinitionVisibility(definition, liveColumn);
                return;
            }

            if (e.Property == TreeDataGridColumn.WidthProperty)
            {
                var newWidth = GetEffectiveDefinitionWidth(definition);
                _lastConfiguredWidths[definition] = newWidth;
                _userResizedWidths.Remove(definition);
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
                e.Property == TreeDataGridColumn.MaxWidthProperty)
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
            liveColumn.IsVisible = isVisible;

            if (!isVisible)
            {
                liveColumn.SortDirection = null;

                if (liveColumn is not IExpanderColumn<object>)
                {
                    var index = columns.IndexOf(liveColumn);
                    if (index >= 0)
                        columns.RemoveAt(index);
                }

                if (wasSorted)
                {
                    var hasRemainingSharedPeer = false;
                    if (canSyncHidden && !string.IsNullOrWhiteSpace(liveColumn.SortMemberPath))
                    {
                        foreach (var c in columns)
                        {
                            if (!ReferenceEquals(c, liveColumn) &&
                                c.SortDirection is not null &&
                                LegacyMultiColumnSortHelper.CanSyncSharedPath(c) &&
                                string.Equals(c.SortMemberPath, liveColumn.SortMemberPath, StringComparison.Ordinal))
                            {
                                hasRemainingSharedPeer = true;
                                break;
                            }
                        }
                    }

                    if (!hasRemainingSharedPeer)
                    {
                        if (_generatedSource is FlatTreeDataGridSource<object> flat)
                            flat.ClearSort();
                        else if (_generatedSource is HierarchicalTreeDataGridSource<object> hierarchical)
                            hierarchical.ClearSort();
                    }
                }
            }
            else if (!columns.Contains(liveColumn))
            {
                var insertIndex = CalculateVisibleInsertIndex(definition, columns);
                columns.Insert(insertIndex, liveColumn);
                LegacyMultiColumnSortHelper.SyncSharedPathForColumn(columns, liveColumn);
            }
        }

        private int CalculateVisibleInsertIndex(TreeDataGridColumn targetDefinition, ColumnList<object> columns)
        {
            var insertIndex = 0;
            foreach (var def in ColumnDefinitions)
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
                _reverseGeneratedColumnMap.TryGetValue(column, out var definition))
            {
                _userResizedWidths[definition] = column.Width;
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
            foreach (var col in _reverseGeneratedColumnMap.Keys)
                col.PropertyChanged -= OnGeneratedColumnPropertyChanged;

            _generatedColumnMap.Clear();
            _reverseGeneratedColumnMap.Clear();
        }

        private void ClearHiddenGeneratedColumnSortDirections()
        {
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

            if (ColumnDefinitions.Count == 0 ||
                (ItemsSource is null && (_explicitSource is not null || Model is not null)))
            {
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

            foreach (var column in ColumnDefinitions)
                column.InitializeFromSample(sample, modelType);

            var items = ItemsSource is null ? s_emptyPlaceholderItems : GetSourceItems(ItemsSource);
            var isHierarchical = ColumnDefinitions.Any(x => x is TreeDataGridHierarchicalExpanderColumn);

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

            foreach (var definition in ColumnDefinitions)
            {
                var configuredWidth = GetEffectiveDefinitionWidth(definition);
                var hadPreviousWidth = _lastConfiguredWidths.TryGetValue(definition, out var previousConfiguredWidth);
                _lastConfiguredWidths[definition] = configuredWidth;

                if (hadPreviousWidth && previousConfiguredWidth != configuredWidth)
                    _userResizedWidths.Remove(definition);

                var created = definition.CreateUntypedColumn();

                var hasPreservedUserWidth = false;
                if (_userResizedWidths.TryGetValue(definition, out var preservedWidth) &&
                    created is IUpdateColumnLayout layout)
                {
                    layout.SetWidth(preservedWidth);
                    hasPreservedUserWidth = true;
                }

                _generatedColumnMap[definition] = created;
                _reverseGeneratedColumnMap[created] = definition;
                created.PropertyChanged += OnGeneratedColumnPropertyChanged;

                if (GetEffectiveDefinitionIsVisible(definition) || created is IExpanderColumn<object>)
                {
                    targetColumns.Add(created);
                    if (hasPreservedUserWidth && targetColumns is IColumnFittingPolicy fittingPolicy)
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
            SyncSelectionFromPresentation();
            if (_isAttachedToVisualTree) SelectionChanged?.Invoke(this, e);
        }

        private void OnSelectionSourceReset(object? sender, EventArgs e)
        {
            if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection)
                return;

            if (_presentation.PreservesSelectionOnSourceReset)
            {
                SyncSelectionFromPresentation();
                return;
            }

            if (IsSet(SelectedItemsProperty) && SelectedItems is { Count: > 0 })
            {
                ApplySelectedItemsToPresentation();
            }
            else if (IsSet(SelectedItemProperty) && SelectedItem is not null)
            {
                ApplySelectedItemToPresentation();
            }
            else
            {
                SyncSelectionFromPresentation();
            }
        }

        private void OnSelectedItemPropertyChanged()
        {
            if (_syncingSelection)
                return;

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
                 (IsSet(SelectedItemProperty) && SelectedItem is not null)))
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

        private void ReconcileSelectionOnPresentationChanged()
        {
            if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection || IsUsingPlaceholderItems)
                return;

            if (IsSet(SelectedItemsProperty) && SelectedItems is { Count: > 0 })
            {
                ApplySelectedItemsToPresentation();
            }
            else if (IsSet(SelectedItemProperty) && SelectedItem is not null)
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
            if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection)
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
