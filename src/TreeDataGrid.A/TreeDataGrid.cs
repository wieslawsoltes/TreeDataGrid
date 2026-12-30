using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A.Automation.Peers;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Presentation;
using TreeDataGrid.Controls.A.Primitives;
using TreeDataGrid.Controls.A.Selection;
using TreeDataGrid.Controls.A.Utils;

namespace TreeDataGrid.Controls.A
{
    public partial class TreeDataGrid : TemplatedControl
    {
        public static readonly StyledProperty<bool> AutoDragDropRowsProperty =
            AvaloniaProperty.Register<TreeDataGrid, bool>(nameof(AutoDragDropRows));

        public static readonly StyledProperty<bool> CanUserResizeColumnsProperty =
            AvaloniaProperty.Register<TreeDataGrid, bool>(nameof(CanUserResizeColumns), false);

        public static readonly StyledProperty<bool> CanUserSortColumnsProperty =
            AvaloniaProperty.Register<TreeDataGrid, bool>(nameof(CanUserSortColumns), true);

        public static readonly StyledProperty<bool> CanUserResetSortProperty =
            AvaloniaProperty.Register<TreeDataGrid, bool>(nameof(CanUserResetSort), true);

        public static readonly StyledProperty<bool> AllowTriStateSortingProperty =
            AvaloniaProperty.Register<TreeDataGrid, bool>(nameof(AllowTriStateSorting), false);

        public static readonly StyledProperty<ICommand?> SortCommandProperty =
            AvaloniaProperty.Register<TreeDataGrid, ICommand?>(nameof(SortCommand));

        public static readonly StyledProperty<ICommand?> ResetSortCommandProperty =
            AvaloniaProperty.Register<TreeDataGrid, ICommand?>(nameof(ResetSortCommand));

        public static readonly AttachedProperty<bool> IgnoreRowActivationProperty =
            AvaloniaProperty.RegisterAttached<TreeDataGrid, AvaloniaObject, bool>(
                "IgnoreRowActivation",
                defaultValue: false,
                inherits: true);

        public static readonly StyledProperty<TreeDataGridRowActivationGestures> RowActivationGesturesProperty =
            AvaloniaProperty.Register<TreeDataGrid, TreeDataGridRowActivationGestures>(
                nameof(RowActivationGestures),
                TreeDataGridRowActivationGestures.Default);

        public static readonly StyledProperty<ICommand?> RowActivationCommandProperty =
            AvaloniaProperty.Register<TreeDataGrid, ICommand?>(nameof(RowActivationCommand));

        public static readonly RoutedEvent<TreeDataGridRowActivatedEventArgs> RowActivatedEvent =
            RoutedEvent.Register<TreeDataGrid, TreeDataGridRowActivatedEventArgs>(
                nameof(RowActivated),
                RoutingStrategies.Bubble);

        public static readonly RoutedEvent<TreeDataGridColumnSortingEventArgs> ColumnSortingEvent =
            RoutedEvent.Register<TreeDataGrid, TreeDataGridColumnSortingEventArgs>(
                nameof(ColumnSorting),
                RoutingStrategies.Bubble);

        public static readonly DirectProperty<TreeDataGrid, IColumns?> ColumnsProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGrid, IColumns?>(
                nameof(Columns),
                o => o.Columns);

        public static readonly DirectProperty<TreeDataGrid, TreeDataGridElementFactory> ElementFactoryProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGrid, TreeDataGridElementFactory>(
                nameof(ElementFactory),
                o => o.ElementFactory,
                (o, v) => o.ElementFactory = v);

        public static readonly DirectProperty<TreeDataGrid, ITreeDataGridRows?> RowsProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGrid, ITreeDataGridRows?>(
                nameof(Rows),
                o => o.Rows,
                (o, v) => o.Rows = v);

        public static readonly DirectProperty<TreeDataGrid, IScrollable?> ScrollProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGrid, IScrollable?>(
                nameof(Scroll),
                o => o.Scroll);

        public static readonly StyledProperty<bool> ShowColumnHeadersProperty =
            AvaloniaProperty.Register<TreeDataGrid, bool>(nameof(ShowColumnHeaders), true);

        public static readonly StyledProperty<TreeDataGridColumnFittingMode> ColumnFittingModeProperty =
            AvaloniaProperty.Register<TreeDataGrid, TreeDataGridColumnFittingMode>(
                nameof(ColumnFittingMode),
                TreeDataGridColumnFittingMode.Standard);

        public static readonly StyledProperty<TreeDataGridGridLinesVisibility> GridLinesVisibilityProperty =
            AvaloniaProperty.Register<TreeDataGrid, TreeDataGridGridLinesVisibility>(
                nameof(GridLinesVisibility),
                TreeDataGridGridLinesVisibility.None);

        public static readonly StyledProperty<bool> AreAlternatingRowsEnabledProperty =
            AvaloniaProperty.Register<TreeDataGrid, bool>(nameof(AreAlternatingRowsEnabled), false);

        public static readonly StyledProperty<bool> ShowSelectionHighlightProperty =
            AvaloniaProperty.Register<TreeDataGrid, bool>(nameof(ShowSelectionHighlight), true);

        public static readonly DirectProperty<TreeDataGrid, ITreeDataGridSource?> SourceProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGrid, ITreeDataGridSource?>(
                nameof(Source),
                o => o.Source,
                (o, v) => o.Source = v);

        public static readonly RoutedEvent<TreeDataGridRowDragStartedEventArgs> RowDragStartedEvent =
            RoutedEvent.Register<TreeDataGrid, TreeDataGridRowDragStartedEventArgs>(
                nameof(RowDragStarted),
                RoutingStrategies.Bubble);

        public static readonly RoutedEvent<TreeDataGridRowDragEventArgs> RowDragOverEvent =
            RoutedEvent.Register<TreeDataGrid, TreeDataGridRowDragEventArgs>(
                nameof(RowDragOver),
                RoutingStrategies.Bubble);

        public static readonly RoutedEvent<TreeDataGridRowDragEventArgs> RowDropEvent =
            RoutedEvent.Register<TreeDataGrid, TreeDataGridRowDragEventArgs>(
                nameof(RowDrop),
                RoutingStrategies.Bubble);

        private const double AutoScrollMargin = 60;
        private const int AutoScrollSpeed = 50;
        private static readonly Dictionary<string, DragInfo> s_autoDragData = new();
        private TreeDataGridElementFactory? _elementFactory;
        private ITreeDataGridSource? _source;
        private IColumns? _columns;
        private ITreeDataGridRows? _rows;
        private IScrollable? _scroll;
        private IScrollable? _headerScroll;
        private ITreeDataGridSelectionInteraction? _selection;
        private TreeDataGridCellEventArgs? _cellArgs;
        private TreeDataGridRowEventArgs? _rowArgs;
        private Canvas? _dragAdorner;
        private bool _hideDragAdorner;
        private DispatcherTimer? _autoScrollTimer;
        private bool _autoScrollDirection;
        private bool _isAttachedToVisualTree;
        private bool _sourceEventsSubscribed;
        private bool _selectionInteractionSubscribed;
        private double _lastEmptyHeaderViewportWidth = double.NaN;
        private bool _lastEmptyHeaderState;

        public TreeDataGrid()
        {
            AddHandler(TreeDataGridColumnHeader.ClickEvent, OnClick);
            AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
            InitializeV12Support();
        }

        static TreeDataGrid()
        {
            TappedEvent.AddClassHandler<TreeDataGrid>((x, e) => x.OnRowTapped(x, e));
            DoubleTappedEvent.AddClassHandler<TreeDataGrid>((x, e) => x.OnRowDoubleTapped(x, e));
            DragDrop.DragOverEvent.AddClassHandler<TreeDataGrid>((x, e) => x.OnDragOver(e));
            DragDrop.DragLeaveEvent.AddClassHandler<TreeDataGrid>((x, e) => x.OnDragLeave(e));
            DragDrop.DropEvent.AddClassHandler<TreeDataGrid>((x, e) => x.OnDrop(e));
        }

        public bool AutoDragDropRows
        {
            get => GetValue(AutoDragDropRowsProperty);
            set => SetValue(AutoDragDropRowsProperty, value);
        }

        public bool CanUserResizeColumns
        {
            get => GetValue(CanUserResizeColumnsProperty);
            set => SetValue(CanUserResizeColumnsProperty, value);
        }

        public bool CanUserSortColumns
        {
            get => GetValue(CanUserSortColumnsProperty);
            set => SetValue(CanUserSortColumnsProperty, value);
        }

        public bool CanUserResetSort
        {
            get => GetValue(CanUserResetSortProperty);
            set => SetValue(CanUserResetSortProperty, value);
        }

        public bool AllowTriStateSorting
        {
            get => GetValue(AllowTriStateSortingProperty);
            set => SetValue(AllowTriStateSortingProperty, value);
        }

        public ICommand? SortCommand
        {
            get => GetValue(SortCommandProperty);
            set => SetValue(SortCommandProperty, value);
        }

        public ICommand? ResetSortCommand
        {
            get => GetValue(ResetSortCommandProperty);
            set => SetValue(ResetSortCommandProperty, value);
        }

        public TreeDataGridRowActivationGestures RowActivationGestures
        {
            get => GetValue(RowActivationGesturesProperty);
            set => SetValue(RowActivationGesturesProperty, value);
        }

        public ICommand? RowActivationCommand
        {
            get => GetValue(RowActivationCommandProperty);
            set => SetValue(RowActivationCommandProperty, value);
        }

        public static bool GetIgnoreRowActivation(AvaloniaObject element)
        {
            if (element is null)
                throw new ArgumentNullException(nameof(element));
            return element.GetValue(IgnoreRowActivationProperty);
        }

        public static void SetIgnoreRowActivation(AvaloniaObject element, bool value)
        {
            if (element is null)
                throw new ArgumentNullException(nameof(element));
            element.SetValue(IgnoreRowActivationProperty, value);
        }

        public IColumns? Columns
        {
            get => _columns;
            private set
            {
                if (SetAndRaise(ColumnsProperty, ref _columns, value))
                    SubscribeColumnMetadata();
            }
        }

        public TreeDataGridElementFactory ElementFactory
        {
            get => _elementFactory ??= CreateDefaultElementFactory();
            set
            {
                _ = value ?? throw new ArgumentNullException(nameof(value));
                SetAndRaise(ElementFactoryProperty, ref _elementFactory!, value);
            }
        }

        public ITreeDataGridRows? Rows
        {
            get => _rows;
            private set => SetAndRaise(RowsProperty, ref _rows, value);
        }

        public TreeDataGridColumnHeadersPresenter? ColumnHeadersPresenter { get; private set; }
        public TreeDataGridRowsPresenter? RowsPresenter { get; private set; }

        public IScrollable? Scroll
        {
            get => _scroll;
            private set => SetAndRaise(ScrollProperty, ref _scroll, value);
        }

        public bool ShowColumnHeaders
        {
            get => GetValue(ShowColumnHeadersProperty);
            set => SetValue(ShowColumnHeadersProperty, value);
        }

        public TreeDataGridColumnFittingMode ColumnFittingMode
        {
            get => GetValue(ColumnFittingModeProperty);
            set => SetValue(ColumnFittingModeProperty, value);
        }

        public TreeDataGridGridLinesVisibility GridLinesVisibility
        {
            get => GetValue(GridLinesVisibilityProperty);
            set => SetValue(GridLinesVisibilityProperty, value);
        }

        public bool AreAlternatingRowsEnabled
        {
            get => GetValue(AreAlternatingRowsEnabledProperty);
            set => SetValue(AreAlternatingRowsEnabledProperty, value);
        }

        public bool ShowSelectionHighlight
        {
            get => GetValue(ShowSelectionHighlightProperty);
            set => SetValue(ShowSelectionHighlightProperty, value);
        }

        public ITreeDataGridCellSelectionModel? ColumnSelection => Source?.Selection as ITreeDataGridCellSelectionModel;
        public ITreeDataGridRowSelectionModel? RowSelection => Source?.Selection as ITreeDataGridRowSelectionModel;

        /// <summary>Compatibility source API. New consumers bind the framework-neutral Model.</summary>
        public ITreeDataGridSource? Source
        {
            get => _source;
            set
            {
                if (!ReferenceEquals(_explicitSource, value) || Model is not null)
                {
                    _explicitSource = value;
                    if (value is not null)
                        ReleaseGeneratedSource();

                    if (Model is not null)
                    {
                        SetCurrentValue(ModelProperty, null);
                        return;
                    }

                    if (value is null && HasColumnDefinitions)
                        RebuildGeneratedSource();
                    else
                        UpdateActiveSource();
                }
            }
        }

        internal ITreeDataGridSelectionInteraction? SelectionInteraction
        {
            get => _selection;
            set
            {
                if (_selection != value)
                {
                    UnsubscribeSelectionInteraction();
                    _selection = value;
                    SubscribeSelectionInteraction();
                }
            }
        }

        public event EventHandler<TreeDataGridCellEventArgs>? CellClearing;
        public event EventHandler<TreeDataGridCellEventArgs>? CellPrepared;
        public event EventHandler<TreeDataGridCellEventArgs>? CellValueChanged;
        public event EventHandler<TreeDataGridRowEventArgs>? RowClearing;
        public event EventHandler<TreeDataGridRowEventArgs>? RowPrepared;

        public event EventHandler<TreeDataGridRowDragStartedEventArgs>? RowDragStarted
        {
            add => AddHandler(RowDragStartedEvent, value!);
            remove => RemoveHandler(RowDragStartedEvent, value!);
        }

        public event EventHandler<TreeDataGridRowDragEventArgs>? RowDragOver
        {
            add => AddHandler(RowDragOverEvent, value!);
            remove => RemoveHandler(RowDragOverEvent, value!);
        }

        public event EventHandler<TreeDataGridRowDragEventArgs>? RowDrop
        {
            add => AddHandler(RowDropEvent, value!);
            remove => RemoveHandler(RowDropEvent, value!);
        }

        public event EventHandler<TreeDataGridColumnSortingEventArgs>? ColumnSorting
        {
            add => AddHandler(ColumnSortingEvent, value!);
            remove => RemoveHandler(ColumnSortingEvent, value!);
        }

        public event EventHandler<TreeDataGridRowActivatedEventArgs>? RowActivated
        {
            add => AddHandler(RowActivatedEvent, value!);
            remove => RemoveHandler(RowActivatedEvent, value!);
        }

        public event CancelEventHandler? SelectionChanging;

        public void ClearSort()
        {
            _hasAppliedSortDescriptions = false;
            _presentation?.ClearSort();
            ClearHiddenGeneratedColumnSortDirections();
        }

        public Control? TryGetCell(int columnIndex, int rowIndex)
        {
            if (TryGetRow(rowIndex) is TreeDataGridRow row &&
                row.TryGetCell(columnIndex) is Control cell)
            {
                return cell;
            }

            return null;
        }

        public TreeDataGridRow? TryGetRow(int rowIndex)
        {
            return RowsPresenter?.TryGetElement(rowIndex) as TreeDataGridRow;
        }

        public bool TryGetCell(Control? element, [NotNullWhen(true)] out TreeDataGridCell? result)
        {
            if (element.FindAncestorOfType<TreeDataGridCell>(true) is { } cell &&
                cell.ColumnIndex >= 0 &&
                cell.RowIndex >= 0)
            {
                result = cell;
                return true;
            }

            result = null;
            return false;
        }

        public bool TryGetRow(Control? element, [NotNullWhen(true)] out TreeDataGridRow? result)
        {
            if (element is TreeDataGridRow row && row.RowIndex >= 0)
            {
                result = row;
                return true;
            }

            do
            {
                result = element?.FindAncestorOfType<TreeDataGridRow>();
                if (result?.RowIndex >= 0)
                    break;
                element = result;
            } while (result is not null);

            return result is not null;
        }

        public bool TryGetRowModel<TModel>(Control element, [NotNullWhen(true)] out TModel? result)
            where TModel : notnull
        {
            if (_presentation is object &&
                TryGetRow(element, out var row) &&
                row.RowIndex < _presentation.Rows.Count &&
                _presentation.Rows[row.RowIndex] is global::TreeDataGrid.Abstractions.Models.IRow<TModel> rowWithModel)
            {
                result = rowWithModel.Model;
                return true;
            }

            result = default;
            return false;
        }

        public bool QueryCancelSelection()
        {
            if (SelectionChanging is null)
                return false;
            var e = new CancelEventArgs();
            SelectionChanging(this, e);
            return e.Cancel;
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new TreeDataGridAutomationPeer(this);
        }

        protected virtual TreeDataGridElementFactory CreateDefaultElementFactory() => new TreeDataGridElementFactory();

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _isAttachedToVisualTree = true;
            if (Model is not null && _presentation is null) UpdateCorePresentation();
            _presentation?.Resume();
            SelectionInteraction = _presentation?.SelectionInteraction;
            SubscribeSourceEvents();
            SubscribeColumnMetadata();
            SubscribeSelectionInteraction();
            SubscribeSelectionModel();
            SubscribeSelectedItemsCollection();
            SubscribeSortDescriptionTracking();
            ReconcileSelectionOnPresentationChanged();
            SyncRowVisualOptions();
            RowsPresenter?.UpdateSelection(SelectionInteraction);
            RowsPresenter?.RecycleAllElements();
            RowsPresenter?.InvalidateMeasure();
            OnPendingScrollAttached();
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            if (ColumnHeadersPresenter is { } oldColumnHeadersPresenter)
                LogicalChildren.Remove(oldColumnHeadersPresenter);

            if (RowsPresenter is { } oldRowsPresenter)
                LogicalChildren.Remove(oldRowsPresenter);

            if (Scroll is ScrollViewer s && _headerScroll is ScrollViewer h)
            {
                s.ScrollChanged -= OnScrollChanged;
                h.ScrollChanged -= OnHeaderScrollChanged;
            }

            base.OnApplyTemplate(e);
            ColumnHeadersPresenter =
                e.NameScope.Find<TreeDataGridColumnHeadersPresenter>("PART_ColumnHeadersPresenter");
            RowsPresenter = e.NameScope.Find<TreeDataGridRowsPresenter>("PART_RowsPresenter");

            if (ColumnHeadersPresenter is { })
                LogicalChildren.Add(ColumnHeadersPresenter);

            if (RowsPresenter is { })
                LogicalChildren.Add(RowsPresenter);

            Scroll = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");
            _headerScroll = e.NameScope.Find<ScrollViewer>("PART_HeaderScrollViewer");

            if (Scroll is ScrollViewer s1 && _headerScroll is ScrollViewer h1)
            {
                s1.ScrollChanged += OnScrollChanged;
                h1.ScrollChanged += OnHeaderScrollChanged;
            }

            _lastEmptyHeaderState = false;
            _lastEmptyHeaderViewportWidth = double.NaN;
            SyncEmptyStateHeaderViewport();
            SyncRowVisualOptions();
            OnPendingScrollContextChanged();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            UnsubscribeSourceEvents();
            UnsubscribeColumnMetadata();
            UnsubscribeSelectionInteraction();
            UnsubscribeSelectionModelEvents();
            UnsubscribeSelectedItemsCollection();
            UnsubscribeSortDescriptionTracking();
            OnPendingScrollDetached();
            _isAttachedToVisualTree = false;
            base.OnDetachedFromVisualTree(e);
            StopDrag();
            ReleaseCorePresentation();
        }

        private void SubscribeSourceEvents()
        {
            if (!_isAttachedToVisualTree || _presentation is null || _sourceEventsSubscribed)
                return;

            _presentation.PropertyChanged += OnSourcePropertyChanged;
            _presentation.Sorted += OnSourceSorted;
            _sourceEventsSubscribed = true;
        }

        private void UnsubscribeSourceEvents()
        {
            if (_presentation is null || !_sourceEventsSubscribed)
                return;

            _presentation.PropertyChanged -= OnSourcePropertyChanged;
            _presentation.Sorted -= OnSourceSorted;
            _sourceEventsSubscribed = false;
        }

        private void SubscribeSelectionInteraction()
        {
            if (!_isAttachedToVisualTree || _selection is null || _selectionInteractionSubscribed)
                return;

            _selection.SelectionChanged += OnSelectionInteractionChanged;
            _selectionInteractionSubscribed = true;
        }

        private void UnsubscribeSelectionInteraction()
        {
            if (_selection is null || !_selectionInteractionSubscribed)
                return;

            _selection.SelectionChanged -= OnSelectionInteractionChanged;
            _selectionInteractionSubscribed = false;
        }

        protected void OnPreviewKeyDown(object? o, KeyEventArgs e)
        {
            _selection?.OnPreviewKeyDown(this, e);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == ModelProperty || change.Property == PresentationOptionsProperty) UpdateCorePresentation();

            if (change.Property == AutoDragDropRowsProperty)
            {
                DragDrop.SetAllowDrop(this, change.GetNewValue<bool>());
            }
            else if (change.Property == ItemsSourceProperty)
            {
                RebuildGeneratedSource();
            }
            else if (change.Property == SelectionModeProperty)
            {
                ApplySelectionMode();
            }
            else if (change.Property == SelectedItemProperty)
            {
                OnSelectedItemPropertyChanged();
            }
            else if (change.Property == SelectedItemsProperty)
            {
                OnSelectedItemsPropertyChanged(
                    change.GetOldValue<System.Collections.IList?>(),
                    change.GetNewValue<System.Collections.IList?>());
            }
            else if (change.Property == ColumnFittingModeProperty)
            {
                ApplyColumnFittingMode();
            }
            else if (change.Property == AreAlternatingRowsEnabledProperty ||
                     change.Property == GridLinesVisibilityProperty ||
                     change.Property == ShowSelectionHighlightProperty)
            {
                SyncRowVisualOptions();
            }
        }

        private IColumnMetadataNotifier? _subscribedMetadataColumns;

        private void SubscribeColumnMetadata()
        {
            var next = _isAttachedToVisualTree ? Columns as IColumnMetadataNotifier : null;
            if (ReferenceEquals(_subscribedMetadataColumns, next))
                return;

            if (_subscribedMetadataColumns is not null)
                _subscribedMetadataColumns.CellMetadataChanged -= OnColumnCellMetadataChanged;

            _subscribedMetadataColumns = next;
            if (_subscribedMetadataColumns is not null)
                _subscribedMetadataColumns.CellMetadataChanged += OnColumnCellMetadataChanged;
        }

        private void UnsubscribeColumnMetadata()
        {
            if (_subscribedMetadataColumns is not null)
            {
                _subscribedMetadataColumns.CellMetadataChanged -= OnColumnCellMetadataChanged;
                _subscribedMetadataColumns = null;
            }
        }

        private void OnColumnCellMetadataChanged(IColumn column, string propertyName)
        {
            RowsPresenter?.RefreshColumnMetadata(column, propertyName);
        }

        private void SyncRowVisualOptions()
        {
            var gridLines = GridLinesVisibility;
            RowsPresenter?.UpdateVisualOptions(
                areAlternatingRowsEnabled: AreAlternatingRowsEnabled,
                showHorizontalGridLines: gridLines is TreeDataGridGridLinesVisibility.Horizontal or TreeDataGridGridLinesVisibility.All,
                showVerticalGridLines: gridLines is TreeDataGridGridLinesVisibility.Vertical or TreeDataGridGridLinesVisibility.All,
                hideSelectionHighlight: !ShowSelectionHighlight);
        }

        private void ApplyColumnFittingMode()
        {
            if (Columns is IColumnFittingPolicy policy)
                policy.FittingMode = ColumnFittingMode;
        }

        private void SyncEmptyStateHeaderViewport()
        {
            var isEmpty = Rows is null || Rows.Count == 0;
            if (!isEmpty)
            {
                _lastEmptyHeaderState = false;
                return;
            }

            if (Columns is null || _headerScroll is not ScrollViewer headerScroll)
                return;

            var margin = ColumnHeadersPresenter?.Margin ?? default;
            var width = Math.Max(0, headerScroll.Viewport.Width - margin.Left - margin.Right);
            if (width <= 0)
                return;

            if (_lastEmptyHeaderState && DoubleUtils.AreClose(_lastEmptyHeaderViewportWidth, width))
                return;

            _lastEmptyHeaderState = true;
            _lastEmptyHeaderViewportWidth = width;
            Columns.ViewportChanged(new Rect(0, 0, width, headerScroll.Viewport.Height));
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            _selection?.OnKeyDown(this, e);

            if (!e.Handled &&
                e.Key == Key.Enter &&
                RowActivationGestures.HasFlag(TreeDataGridRowActivationGestures.Enter) &&
                _presentation is not null)
            {
                if (IsInsideDescendantTreeDataGrid(e.Source))
                    return;

                TryGetRow(e.Source as Control, out var row);
                if (row is not null &&
                    (!ReferenceEquals(row.Rows, Rows) || !ReferenceEquals(row.FindAncestorOfType<TreeDataGrid>(), this)))
                {
                    return;
                }

                if (GetIgnoreRowActivation(this) || ShouldSuppressRowActivation(e.Source, row))
                    return;

                var rowIndex = row?.RowIndex ??
                    (_presentation.SelectedIndexes is { Count: > 0 } selected
                        ? _presentation.Rows.ModelIndexToRowIndex(selected[0])
                        : -1);

                if (rowIndex >= 0 &&
                    RaiseRowActivated(rowIndex, row ?? TryGetRow(rowIndex), TreeDataGridRowActivationTrigger.Enter))
                {
                    e.Handled = true;
                }
            }
        }

        internal void OnKeyboardNavigationRowChanged(int rowIndex)
        {
            if (RowActivationGestures.HasFlag(TreeDataGridRowActivationGestures.KeyboardNavigation) &&
                rowIndex >= 0 &&
                !GetIgnoreRowActivation(this))
            {
                var row = TryGetRow(rowIndex);
                if (row is not null && GetIgnoreRowActivation(row))
                    return;

                RaiseRowActivated(rowIndex, row, TreeDataGridRowActivationTrigger.KeyboardNavigation);
            }
        }

        private void OnRowTapped(object? sender, TappedEventArgs e)
        {
            if (e.Handled || !RowActivationGestures.HasFlag(TreeDataGridRowActivationGestures.Tap))
                return;

            TryActivateRowFromPointerEvent(e, TreeDataGridRowActivationTrigger.Tap);
        }

        private void OnRowDoubleTapped(object? sender, TappedEventArgs e)
        {
            if (e.Handled || !RowActivationGestures.HasFlag(TreeDataGridRowActivationGestures.DoubleTap))
                return;

            TryActivateRowFromPointerEvent(e, TreeDataGridRowActivationTrigger.DoubleTap);
        }

        private void TryActivateRowFromPointerEvent(RoutedEventArgs e, TreeDataGridRowActivationTrigger trigger)
        {
            if (_presentation is null ||
                e.Source is not Control sourceControl ||
                !TryGetRow(sourceControl, out var row) ||
                !ReferenceEquals(row.Rows, Rows) ||
                !ReferenceEquals(row.FindAncestorOfType<TreeDataGrid>(), this))
            {
                return;
            }

            if (ShouldSuppressRowActivation(e.Source, row))
                return;

            if (RaiseRowActivated(row.RowIndex, row, trigger))
                e.Handled = true;
        }

        private bool RaiseRowActivated(int rowIndex, TreeDataGridRow? row, TreeDataGridRowActivationTrigger trigger)
        {
            if (_presentation is null || rowIndex < 0 || rowIndex >= _presentation.Rows.Count)
                return false;

            var model = _presentation.Rows[rowIndex].Model;
            var modelIndex = _presentation.Rows.RowIndexToModelIndex(rowIndex);
            var route = BuildEventRoute(RowActivatedEvent);
            var command = RowActivationCommand;

            if (!route.HasHandlers && command is null)
                return false;

            var args = new TreeDataGridRowActivatedEventArgs(
                RowActivatedEvent,
                row ?? (object)this,
                row,
                rowIndex,
                modelIndex,
                model,
                trigger);

            if (route.HasHandlers)
                RaiseEvent(args);

            if (!args.Handled && command is not null && command.CanExecute(model))
            {
                command.Execute(model);
                return true;
            }

            return route.HasHandlers || args.Handled;
        }

        private bool IsInsideDescendantTreeDataGrid(object? eventSource)
        {
            for (var current = eventSource as Visual;
                current is not null && !ReferenceEquals(current, this);
                current = current.GetVisualParent())
            {
                if (current is TreeDataGrid)
                    return true;
            }

            return false;
        }

        private bool ShouldSuppressRowActivation(object? eventSource, TreeDataGridRow? row)
        {
            if (GetIgnoreRowActivation(this))
                return true;

            if (row is not null && GetIgnoreRowActivation(row))
                return true;

            for (var current = eventSource as Visual;
                current is not null && !ReferenceEquals(current, row) && !ReferenceEquals(current, this);
                current = current.GetVisualParent())
            {
                if (GetIgnoreRowActivation(current))
                    return true;

                if (current is TreeDataGridCell { IsEditing: true })
                    return true;

                if (IsInteractiveCellDescendant(current))
                    return true;
            }

            return false;
        }

        private static bool IsInteractiveCellDescendant(Visual visual)
        {
            return visual is Button or
                SplitButton or
                TreeDataGrid or
                TextBox or
                SelectingItemsControl or
                Slider or
                ScrollBar or
                NumericUpDown or
                DatePicker or
                TimePicker or
                CalendarDatePicker or
                AutoCompleteBox or
                MenuBase or
                Thumb;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            _selection?.OnKeyUp(this, e);
        }

        protected override void OnTextInput(TextInputEventArgs e)
        {
            base.OnTextInput(e);

            if (e.Text is { Length: > 0 } && char.IsControl(e.Text[0]))
                return;

            _selection?.OnTextInput(this, e);
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            _selection?.OnPointerPressed(this, e);
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            _selection?.OnPointerMoved(this, e);
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            _selection?.OnPointerReleased(this, e);
        }

        internal void RaiseCellClearing(TreeDataGridCell cell, int columnIndex, int rowIndex)
        {
            if (CellClearing is not null)
            {
                _cellArgs ??= new TreeDataGridCellEventArgs();
                _cellArgs.Update(cell, columnIndex, rowIndex);
                CellClearing(this, _cellArgs);
                _cellArgs.Update(null, -1, -1);
            }
        }

        internal void RaiseCellPrepared(TreeDataGridCell cell, int columnIndex, int rowIndex)
        {
            if (CellPrepared is not null)
            {
                _cellArgs ??= new TreeDataGridCellEventArgs();
                _cellArgs.Update(cell, columnIndex, rowIndex);
                CellPrepared(this, _cellArgs);
                _cellArgs.Update(null, -1, -1);
            }
        }

        internal void RaiseCellValueChanged(TreeDataGridCell cell, int columnIndex, int rowIndex)
        {
            if (CellValueChanged is not null)
            {
                _cellArgs ??= new TreeDataGridCellEventArgs();
                _cellArgs.Update(cell, columnIndex, rowIndex);
                CellValueChanged(this, _cellArgs);
                _cellArgs.Update(null, -1, -1);
            }
        }

        internal void RaiseRowClearing(TreeDataGridRow row, int rowIndex)
        {
            if (RowClearing is not null)
            {
                _rowArgs ??= new TreeDataGridRowEventArgs();
                _rowArgs.Update(row, rowIndex);
                RowClearing(this, _rowArgs);
                _rowArgs.Update(null, -1);
            }
        }

        internal void RaiseRowPrepared(TreeDataGridRow row, int rowIndex)
        {
            if (RowPrepared is not null)
            {
                _rowArgs ??= new TreeDataGridRowEventArgs();
                _rowArgs.Update(row, rowIndex);
                RowPrepared(this, _rowArgs);
                _rowArgs.Update(null, -1);
            }
        }

        internal void RaiseRowDragStarted(PointerPressedEventArgs trigger)
        {
            if (_presentation is null || _presentation.SelectedIndexes is null)
                return;

            var allowedEffects = AutoDragDropRows && !_presentation.IsSorted ?
                DragDropEffects.Move :
                DragDropEffects.None;
            var route = BuildEventRoute(RowDragStartedEvent);

            if (route.HasHandlers)
            {
                var e = new TreeDataGridRowDragStartedEventArgs(_presentation.SelectedItems!);
                e.AllowedEffects = allowedEffects;
                RaiseEvent(e);
                allowedEffects = e.AllowedEffects;
            }

            if (allowedEffects != DragDropEffects.None)
            {
                var info = new DragInfo(_presentation, _presentation.SelectedIndexes.ToList());
                _ = DoDragDropAsync(trigger, info, allowedEffects);
            }
        }

        private static async System.Threading.Tasks.Task DoDragDropAsync(
            PointerPressedEventArgs trigger,
            DragInfo info,
            DragDropEffects allowedEffects)
        {
            var token = Guid.NewGuid().ToString("N");

            lock (s_autoDragData)
            {
                s_autoDragData[token] = info;
            }

            try
            {
                var item = DataTransferItem.Create(DragInfo.DataFormat, token);
                var transfer = new DataTransfer();
                transfer.Add(item);
                await DragDrop.DoDragDropAsync(trigger, transfer, allowedEffects);
            }
            finally
            {
                lock (s_autoDragData)
                {
                    s_autoDragData.Remove(token);
                }
            }
        }

        private void OnClick(object? sender, RoutedEventArgs e)
        {
            if (_presentation is { } presentation &&
                e.Source is TreeDataGridColumnHeader columnHeader &&
                ReferenceEquals(columnHeader.OwnerColumns, Columns) &&
                ReferenceEquals(columnHeader.Owner ?? columnHeader.FindAncestorOfType<TreeDataGrid>(), this) &&
                columnHeader.ColumnIndex >= 0 &&
                columnHeader.ColumnIndex < presentation.Columns.Count &&
                CanUserSortColumns)
            {
                var column = presentation.Columns[columnHeader.ColumnIndex];
                if (!presentation.CanSortColumn(column))
                    return;

                var modifiers = columnHeader.LastClickKeyModifiers;
                var commandModifiers = this.GetPlatformSettings()?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.None;
                var isResetGesture = CanUserResetSort &&
                    ((modifiers & KeyModifiers.Control) != 0 ||
                     (modifiers & KeyModifiers.Meta) != 0 ||
                     (commandModifiers != KeyModifiers.None && (modifiers & commandModifiers) != 0));

                var currentDirection = column.SortDirection;
                ListSortDirection? requestedDirection;
                if (isResetGesture)
                {
                    requestedDirection = null;
                }
                else if (currentDirection == ListSortDirection.Ascending)
                {
                    requestedDirection = ListSortDirection.Descending;
                }
                else if (currentDirection == ListSortDirection.Descending &&
                    (AllowTriStateSorting || presentation.AllowTriStateSortingForColumn(column)))
                {
                    requestedDirection = null;
                }
                else
                {
                    requestedDirection = ListSortDirection.Ascending;
                }

                var args = new TreeDataGridColumnSortingEventArgs(
                    ColumnSortingEvent,
                    columnHeader,
                    column,
                    columnHeader.ColumnIndex,
                    presentation.GetSortMemberPath(column),
                    currentDirection,
                    requestedDirection,
                    modifiers);
                RaiseEvent(args);

                if (args.Handled || args.Cancel)
                {
                    e.Handled = true;
                    return;
                }

                if (args.IsResetRequested)
                {
                    if (ResetSortCommand is { } resetCommand)
                    {
                        if (resetCommand.CanExecute(args))
                            resetCommand.Execute(args);
                        e.Handled = true;
                        return;
                    }

                    if (SortCommand is { } fallbackSortCommand)
                    {
                        if (fallbackSortCommand.CanExecute(args))
                            fallbackSortCommand.Execute(args);
                        e.Handled = true;
                        return;
                    }

                    ClearSort();
                    e.Handled = true;
                    return;
                }

                if (SortCommand is { } sortCommand)
                {
                    if (sortCommand.CanExecute(args))
                        sortCommand.Execute(args);
                    e.Handled = true;
                    return;
                }

                if (ReferenceEquals(_presentation, presentation) && args.RequestedDirection is { } dir)
                {
                    _hasAppliedSortDescriptions = false;
                    presentation.SortBy(column, dir);
                }
                e.Handled = true;
            }
        }

        private Canvas? GetOrCreateDragAdorner()
        {
            _hideDragAdorner = false;

            if (_dragAdorner is not null)
                return _dragAdorner;

            var adornerLayer = AdornerLayer.GetAdornerLayer(this);

            if (adornerLayer is null)
                return null;

            _dragAdorner ??= new Canvas
            {
                Children =
                {
                    new Rectangle
                    {
                        Stroke = TextElement.GetForeground(this),
                        StrokeThickness = 2,
                    },
                },
                IsHitTestVisible = false,
            };

            adornerLayer.Children.Add(_dragAdorner);
            AdornerLayer.SetAdornedElement(_dragAdorner, this);
            return _dragAdorner;
        }

        private void ShowDragAdorner(TreeDataGridRow row, TreeDataGridRowDropPosition position)
        {
            if (position == TreeDataGridRowDropPosition.None ||
                row.TransformToVisual(this) is not { } transform)
            {
                HideDragAdorner();
                return;
            }

            var adorner = GetOrCreateDragAdorner();
            if (adorner is null)
                return;

            var rectangle = (Rectangle)adorner.Children[0];
            var rowBounds = new Rect(row.Bounds.Size).TransformToAABB(transform);

            Canvas.SetLeft(rectangle, rowBounds.Left);
            rectangle.Width = rowBounds.Width;

            switch (position)
            {
                case TreeDataGridRowDropPosition.Before:
                    Canvas.SetTop(rectangle, rowBounds.Top);
                    rectangle.Height = 0;
                    break;
                case TreeDataGridRowDropPosition.After:
                    Canvas.SetTop(rectangle, rowBounds.Bottom);
                    rectangle.Height = 0;
                    break;
                case TreeDataGridRowDropPosition.Inside:
                    Canvas.SetTop(rectangle, rowBounds.Top);
                    rectangle.Height = rowBounds.Height;
                    break;
            }
        }

        private void HideDragAdorner()
        {
            _hideDragAdorner = true;

            DispatcherTimer.RunOnce(() =>
            {
                if (_hideDragAdorner && _dragAdorner?.Parent is AdornerLayer layer)
                {
                    layer.Children.Remove(_dragAdorner);
                    _dragAdorner = null;
                }
            }, TimeSpan.FromMilliseconds(50));
        }

        private void StopDrag()
        {
            HideDragAdorner();
            _autoScrollTimer?.Stop();
        }

        private void AutoScroll(bool direction)
        {
            if (_autoScrollTimer is null)
            {
                _autoScrollTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(AutoScrollSpeed),
                };
                _autoScrollTimer.Tick += OnAutoScrollTick;
            }

            _autoScrollDirection = direction;

            if (!_autoScrollTimer.IsEnabled)
                OnAutoScrollTick(null, EventArgs.Empty);

            _autoScrollTimer.Start();
        }

        [MemberNotNullWhen(true, nameof(_presentation))]
        private bool CalculateAutoDragDrop(
            TreeDataGridRow? targetRow,
            DragEventArgs e,
            [NotNullWhen(true)] out DragInfo? data,
            out TreeDataGridRowDropPosition position)
        {
            if (!AutoDragDropRows ||
                !TryGetDragInfo(e, out var di) ||
                _presentation is null ||
                _presentation.IsSorted ||
                targetRow is null ||
                !ReferenceEquals(di.SourceIdentity, _presentation.SourceIdentity))
            {
                data = null;
                position = TreeDataGridRowDropPosition.None;
                return false;
            }

            var targetIndex = _presentation.Rows.RowIndexToModelIndex(targetRow.RowIndex);
            position = GetDropPosition(_presentation, e, targetRow);

            // We can't drop rows into themselves or their descendents.
            foreach (var sourceIndex in di.Indexes)
            {
                if (sourceIndex.IsAncestorOf(targetIndex) ||
                    (sourceIndex == targetIndex && position == TreeDataGridRowDropPosition.Inside))
                {
                    data = null;
                    position = TreeDataGridRowDropPosition.None;
                    return false;
                }
            }

            data = di;
            return true;
        }

        private static bool TryGetDragInfo(DragEventArgs e, [NotNullWhen(true)] out DragInfo? info)
        {
            info = null;

            if (e.DataTransfer.TryGetValue(DragInfo.DataFormat) is not { } token)
                return false;

            lock (s_autoDragData)
            {
                return s_autoDragData.TryGetValue(token, out info);
            }
        }

        private void OnDragOver(DragEventArgs e)
        {
            if (!TryGetRow(e.Source as Control, out var row))
            {
                e.DragEffects = DragDropEffects.None;
            }

            if (!CalculateAutoDragDrop(row, e, out _, out var adorner))
                e.DragEffects = DragDropEffects.None;

            var route = BuildEventRoute(RowDragOverEvent);

            if (route.HasHandlers)
            {
                var ev = new TreeDataGridRowDragEventArgs(RowDragOverEvent, row, e);
                ev.Position = adorner;
                RaiseEvent(ev);
                adorner = ev.Position;
            }

            if (row != null)
            {
                ShowDragAdorner(row, adorner);
            }

            if (Scroll is ScrollViewer scroller)
            {
                var rowsPosition = e.GetPosition(scroller);

                if (rowsPosition.Y < AutoScrollMargin)
                    AutoScroll(false);
                else if (rowsPosition.Y > Bounds.Height - AutoScrollMargin)
                    AutoScroll(true);
                else
                    _autoScrollTimer?.Stop();
            }
        }

        private void OnDragLeave(RoutedEventArgs e)
        {
            StopDrag();
        }

        private void OnDrop(DragEventArgs e)
        {
            StopDrag();

            TryGetRow(e.Source as Control, out var row);

            var autoDrop = CalculateAutoDragDrop(row, e, out var data, out var position);
            var route = BuildEventRoute(RowDropEvent);

            if (route.HasHandlers)
            {
                var ev = new TreeDataGridRowDragEventArgs(RowDropEvent, row, e);
                ev.Position = position;
                RaiseEvent(ev);

                if (ev.Handled || e.DragEffects != DragDropEffects.Move)
                    return;

                position = ev.Position;
            }

            if (autoDrop &&
                _presentation is not null &&
                row is not null &&
                position != TreeDataGridRowDropPosition.None)
            {
                var targetIndex = _presentation.Rows.RowIndexToModelIndex(row.RowIndex);
                _presentation.MoveRows(data!.Indexes, targetIndex, position, e.DragEffects);
            }
        }

        private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            if (Scroll is { } scroll && _headerScroll is { } headerScroll && !DoubleUtils.IsZero(e.OffsetDelta.X))
                headerScroll.Offset = headerScroll.Offset.WithX(scroll.Offset.X);
        }

        private void OnHeaderScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            if (Scroll is { } scroll && _headerScroll is { } headerScroll && !DoubleUtils.IsZero(e.OffsetDelta.X))
                scroll.Offset = scroll.Offset.WithX(headerScroll.Offset.X);

            if (!DoubleUtils.IsZero(e.ViewportDelta.X) || (Rows is null || Rows.Count == 0))
                SyncEmptyStateHeaderViewport();
        }

        private void OnAutoScrollTick(object? sender, EventArgs e)
        {
            if (Scroll is ScrollViewer scroll)
            {
                if (!_autoScrollDirection)
                    scroll.LineUp();
                else
                    scroll.LineDown();
            }
        }

        private void OnSelectionInteractionChanged(object? sender, EventArgs e)
        {
            RowsPresenter?.UpdateSelection(SelectionInteraction);
        }

        private void OnSourcePropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ITreeDataGridSource.Selection) || e.PropertyName == nameof(TreeDataGridPresentation.SelectionInteraction))
            {
                SelectionInteraction = _presentation?.SelectionInteraction;
                RowsPresenter?.UpdateSelection(SelectionInteraction);
                SubscribeSelectionModel();
                ApplySelectionMode();
            }
            else if (e.PropertyName == nameof(ITreeDataGridSource.Rows))
            {
                Rows = _presentation?.Rows;
                _lastEmptyHeaderState = false;
                SyncEmptyStateHeaderViewport();
                RowsPresenter?.RecycleAllElements();
                RowsPresenter?.InvalidateMeasure();
                OnPendingScrollContextChanged();
            }
            else if (e.PropertyName == nameof(ITreeDataGridSource.Columns))
            {
                Columns = _presentation?.Columns;
                ApplyColumnFittingMode();
                _lastEmptyHeaderState = false;
                _lastEmptyHeaderViewportWidth = double.NaN;
                SyncEmptyStateHeaderViewport();
                RowsPresenter?.RecycleAllElements();
                RowsPresenter?.InvalidateMeasure();
            }
        }

        private void OnSourceSorted()
        {
            RowsPresenter?.RecycleAllElements();
            RowsPresenter?.InvalidateMeasure();
            OnPendingScrollContextChanged();
        }

        private static TreeDataGridRowDropPosition GetDropPosition(
            TreeDataGridPresentation source,
            DragEventArgs e,
            TreeDataGridRow row)
        {
            var rowY = e.GetPosition(row).Y / row.Bounds.Height;

            if (source.IsHierarchical)
            {
                if (rowY < 0.33)
                    return TreeDataGridRowDropPosition.Before;
                else if (rowY > 0.66)
                    return TreeDataGridRowDropPosition.After;
                else
                    return TreeDataGridRowDropPosition.Inside;
            }
            else
            {
                if (rowY < 0.5)
                    return TreeDataGridRowDropPosition.Before;
                else
                    return TreeDataGridRowDropPosition.After;
            }
        }
    }
}
