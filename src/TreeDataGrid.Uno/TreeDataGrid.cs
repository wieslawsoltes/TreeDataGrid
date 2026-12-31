using System;
using System.Buffers;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno.Presentation;
using TreeDataGrid.Controls.Uno.Primitives;

namespace TreeDataGrid.Controls.Uno;

/// <summary>Uno control presenting the shared framework-neutral TreeDataGrid model.</summary>
[TemplatePart(Name = "PART_ScrollViewer", Type = typeof(ScrollViewer))]
[TemplatePart(Name = "PART_HeaderScrollViewer", Type = typeof(ScrollViewer))]
[TemplatePart(Name = "PART_RowsPresenter", Type = typeof(TreeDataGridRowsPresenter))]
[TemplatePart(Name = "PART_ColumnHeadersPresenter", Type = typeof(TreeDataGridColumnHeadersPresenter))]
[ContentProperty(Name = nameof(ColumnDefinitions))]
public partial class TreeDataGrid : Control
{
    public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(
        nameof(Model), typeof(ITreeDataGridSource), typeof(TreeDataGrid), new PropertyMetadata(null, ModelChanged));
    public static readonly DependencyProperty PresentationOptionsProperty = DependencyProperty.Register(
        nameof(PresentationOptions), typeof(ITreeDataGridPresentationOptions), typeof(TreeDataGrid), new PropertyMetadata(null, ModelChanged));
    public static readonly DependencyProperty SelectionModeProperty = DependencyProperty.Register(
        nameof(SelectionMode), typeof(TreeDataGridSelectionMode), typeof(TreeDataGrid),
        new PropertyMetadata(TreeDataGridSelectionMode.Row, SelectionModeChanged));
    public static readonly DependencyProperty ShowColumnHeadersProperty = DependencyProperty.Register(
        nameof(ShowColumnHeaders), typeof(bool), typeof(TreeDataGrid), new PropertyMetadata(true, HeaderOptionsChanged));
    public static readonly DependencyProperty CanUserResizeColumnsProperty = DependencyProperty.Register(
        nameof(CanUserResizeColumns), typeof(bool), typeof(TreeDataGrid), new PropertyMetadata(false, HeaderOptionsChanged));
    public static readonly DependencyProperty CanUserSortColumnsProperty = DependencyProperty.Register(
        nameof(CanUserSortColumns), typeof(bool), typeof(TreeDataGrid), new PropertyMetadata(true, HeaderOptionsChanged));
    public static readonly DependencyProperty ColumnHeaderStyleProperty = DependencyProperty.Register(
        nameof(ColumnHeaderStyle), typeof(Style), typeof(TreeDataGrid), new PropertyMetadata(null, HeaderOptionsChanged));
    public static readonly DependencyProperty ColumnFittingModeProperty = DependencyProperty.Register(
        nameof(ColumnFittingMode), typeof(TreeDataGridColumnFittingMode), typeof(TreeDataGrid),
        new PropertyMetadata(TreeDataGridColumnFittingMode.Standard, ColumnFittingModeChanged));
    public static readonly DependencyProperty GridLinesVisibilityProperty = DependencyProperty.Register(
        nameof(GridLinesVisibility), typeof(TreeDataGridGridLinesVisibility), typeof(TreeDataGrid),
        new PropertyMetadata(TreeDataGridGridLinesVisibility.None, VisualOptionsChanged));
    public static readonly DependencyProperty AreAlternatingRowsEnabledProperty = DependencyProperty.Register(
        nameof(AreAlternatingRowsEnabled), typeof(bool), typeof(TreeDataGrid),
        new PropertyMetadata(false, AlternatingRowsChanged));
    public static readonly DependencyProperty ShowSelectionHighlightProperty = DependencyProperty.Register(
        nameof(ShowSelectionHighlight), typeof(bool), typeof(TreeDataGrid),
        new PropertyMetadata(true, VisualOptionsChanged));
    private TreeDataGridColumnHeadersPresenter? _headers;
    private ScrollViewer? _headerScroll;
    private ScrollViewer? _scroll;
    private TreeDataGridRowsPresenter? _presenter;
    private readonly ColumnGeometry _geometry = new();
    private HashSet<Models.TreeDataGrid.IColumn>? _userResizedColumns;
    private TreeDataGridPresentation? _presentation;
    private bool _loaded;
    private bool _selectionModeConfigured;
    private int _presentationRevision;
    public TreeDataGrid()
    {
        DefaultStyleKey = typeof(TreeDataGrid);
        InitializeRowDragDrop();
        InitializeDeclarative();
        InitializeTextInput();
        InitializeAppearance();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SizeChanged += (_, _) => UpdateColumns();
        LayoutUpdated += OnLayoutUpdated;
    }
    protected override void OnApplyTemplate()
    {
        CancelRowDrag();
        if (_headerScroll is not null) _headerScroll.ViewChanged -= OnHeaderViewChanged;
        if (_scroll is not null)
        {
            _scroll.ViewChanged -= OnViewChanged;
            _scroll.SizeChanged -= OnScrollSizeChanged;
        }
        if (_presenter is not null) { _presenter.Reset(); _presenter.Owner = null; }
        if (_headers is not null) { _headers.Update(null, _geometry, 0, 0); _headers.Owner = null; }
        base.OnApplyTemplate();
        _scroll = GetTemplateChild("PART_ScrollViewer") as ScrollViewer;
        _headerScroll = GetTemplateChild("PART_HeaderScrollViewer") as ScrollViewer;
        _presenter = GetTemplateChild("PART_RowsPresenter") as TreeDataGridRowsPresenter;
        _headers = GetTemplateChild("PART_ColumnHeadersPresenter") as TreeDataGridColumnHeadersPresenter;
        ApplyDragTemplate();
        if (_headerScroll is not null)
        {
            _headerScroll.ViewChanged += OnHeaderViewChanged;
            _headerScroll.Visibility = _cachedShowColumnHeaders ? Visibility.Visible : Visibility.Collapsed;
            _cachedHeaderMaxWidth = double.NaN;
        }
        if (_scroll is not null)
        {
            _scroll.ViewChanged += OnViewChanged;
            _scroll.SizeChanged += OnScrollSizeChanged;
        }
        if (_presenter is not null) { _presenter.Owner = this; _presenter.ConfigureRows(RowHeight, MinRowHeight); }
        if (_headers is not null) _headers.Owner = this;
        _presenter?.SetPresentation(_loaded ? _presentation : null, _geometry);
        UpdateColumns();
        SetValue(ScrollProperty, _scroll);
    }
    private void OnScrollSizeChanged(object sender, SizeChangedEventArgs e) => UpdateColumns();
    public ITreeDataGridSource? Model { get => (ITreeDataGridSource?)GetValue(ModelProperty); set => SetValue(ModelProperty, value); }
    public TreeDataGridSelectionMode SelectionMode
    {
        get => (TreeDataGridSelectionMode)GetValue(SelectionModeProperty);
        set
        {
            _selectionModeConfigured = true;
            var unchanged = SelectionMode == value;
            SetValue(SelectionModeProperty, value);
            if (unchanged) _presentation?.Selection.Configure(value);
        }
    }
    public bool ShowColumnHeaders { get => (bool)GetValue(ShowColumnHeadersProperty); set => SetValue(ShowColumnHeadersProperty, value); }
    public bool CanUserResizeColumns { get => (bool)GetValue(CanUserResizeColumnsProperty); set => SetValue(CanUserResizeColumnsProperty, value); }
    public bool CanUserSortColumns { get => (bool)GetValue(CanUserSortColumnsProperty); set => SetValue(CanUserSortColumnsProperty, value); }
    public Style? ColumnHeaderStyle { get => (Style?)GetValue(ColumnHeaderStyleProperty); set => SetValue(ColumnHeaderStyleProperty, value); }
    public TreeDataGridColumnFittingMode ColumnFittingMode
    {
        get => (TreeDataGridColumnFittingMode)GetValue(ColumnFittingModeProperty);
        set => SetValue(ColumnFittingModeProperty, value);
    }
    public TreeDataGridGridLinesVisibility GridLinesVisibility
    {
        get => (TreeDataGridGridLinesVisibility)GetValue(GridLinesVisibilityProperty);
        set => SetValue(GridLinesVisibilityProperty, value);
    }
    public bool AreAlternatingRowsEnabled
    {
        get => (bool)GetValue(AreAlternatingRowsEnabledProperty);
        set => SetValue(AreAlternatingRowsEnabledProperty, value);
    }
    public bool ShowSelectionHighlight
    {
        get => (bool)GetValue(ShowSelectionHighlightProperty);
        set => SetValue(ShowSelectionHighlightProperty, value);
    }
    public ITreeDataGridPresentationOptions? PresentationOptions
    {
        get => (ITreeDataGridPresentationOptions?)GetValue(PresentationOptionsProperty);
        set => SetValue(PresentationOptionsProperty, value);
    }
    public Dictionary<string, DataTemplate> CellTemplates { get; } = new();
    public Dictionary<string, DataTemplate> CellEditingTemplates { get; } = new();
    public TreeDataGridPresentation? Presentation => _presentation;
    public TreeDataGridRowsPresenter? RowsPresenter => _presenter;
    public TreeDataGridColumnHeadersPresenter? ColumnHeadersPresenter => _headers;
    public ScrollViewer? Scroll => _scroll;
    private static void ModelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        => ((TreeDataGrid)sender).OnPresentationConfigurationChanged(e);
    private static void SelectionModeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var grid = (TreeDataGrid)sender;
        grid.ResetTextSearch();
        grid._selectionModeConfigured = true;
        grid._presentation?.Selection.Configure((TreeDataGridSelectionMode)e.NewValue);
    }
    private bool _cachedShowColumnHeaders = true;
    internal bool CachedAreAlternatingRowsEnabled;
    internal TreeDataGridGridLinesVisibility CachedGridLinesVisibility;
    internal bool CachedShowSelectionHighlight = true;
    internal Microsoft.UI.Xaml.Media.Brush? CachedAlternatingRowBackground;
    private double _cachedHeaderMaxWidth = double.NaN;

    private static void HeaderOptionsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var grid = (TreeDataGrid)sender;
        if (e.Property == ShowColumnHeadersProperty)
            grid._cachedShowColumnHeaders = e.NewValue is true;
        if (e.Property == ColumnHeaderStyleProperty) grid.InvalidateAppearanceMeasurements();
        if (grid._headerScroll is not null)
        {
            grid._headerScroll.Visibility = grid._cachedShowColumnHeaders ? Visibility.Visible : Visibility.Collapsed;
            if (grid._cachedShowColumnHeaders && grid._scroll is not null &&
                Math.Abs(grid._headerScroll.HorizontalOffset - grid._scroll.HorizontalOffset) > 0.01)
                grid._headerScroll.ChangeView(grid._scroll.HorizontalOffset, null, null, true);
        }
        grid.UpdateViewport();
    }
    private static void ColumnFittingModeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) =>
        ((TreeDataGrid)sender).UpdateColumns();
    private static void VisualOptionsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var grid = (TreeDataGrid)sender;
        if (e.Property == GridLinesVisibilityProperty)
            grid.CachedGridLinesVisibility = (TreeDataGridGridLinesVisibility)e.NewValue;
        else if (e.Property == ShowSelectionHighlightProperty)
            grid.CachedShowSelectionHighlight = e.NewValue is true;
        grid._presenter?.RefreshVisualOptions();
    }
    private static void AlternatingRowsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var grid = (TreeDataGrid)sender;
        grid.CachedAreAlternatingRowsEnabled = e.NewValue is true;
        grid._presenter?.RefreshAlternation();
    }
    internal void MarkColumnUserResized(Models.TreeDataGrid.IColumn column)
    {
        _userResizedColumns ??= new HashSet<Models.TreeDataGrid.IColumn>(ReferenceEqualityComparer.Instance);
        if (_userResizedColumns.Add(column) && ColumnFittingMode == TreeDataGridColumnFittingMode.FitToViewport)
            UpdateColumns();
    }
    internal void ClearColumnUserResized(Models.TreeDataGrid.IColumn column)
    {
        if (_userResizedColumns is not null && _userResizedColumns.Remove(column) && ColumnFittingMode == TreeDataGridColumnFittingMode.FitToViewport)
            UpdateColumns();
    }
    private void ReplacePresentation()
    {
        ResetTextSearch();
        CancelRowDrag();
        _tapAllowed = false;
        _pendingVerticalAnchor = null;
        _userResizedColumns?.Clear();
        var revision = ++_presentationRevision;
        var model = ActiveSource;
        var next = model is not null ? TreeDataGridPresentation.Create(model, PresentationOptions) : null;
        try
        {
            // Match Avalonia: an untouched SelectionMode must not overwrite a
            // Core source's explicitly supplied row/cell selection model.
            if (ReferenceEquals(model, _generatedSource?.Source) || _selectionModeConfigured || ReadLocalValue(SelectionModeProperty) != DependencyProperty.UnsetValue)
                next?.Selection.Configure(SelectionMode);
            if (!_loaded) next?.Suspend();
            if (revision != _presentationRevision) return;
            CancelEdit();
            if (revision != _presentationRevision) return;
            _presenter?.Reset();
            if (revision != _presentationRevision) return;
            var previous = _presentation;
            _presentation = null;
            try
            {
                UpdateSelectionInteraction();
                if (previous is not null)
                {
                    previous.ColumnsChanged -= OnColumnsChanged;
                    previous.Columns.LayoutInvalidated -= OnColumnLayoutInvalidated;
                    previous.RowsChanged -= OnRowsChanged;
                    previous.PropertyChanged -= OnPresentationPropertyChanged;
                    ObserveDetailedSelection(previous, false);
                }
                if (revision != _presentationRevision) return;
                _presentation = next;
                next = null;
                if (_presentation is not null)
                {
                    _presentation.ColumnsChanged += OnColumnsChanged;
                    _presentation.Columns.LayoutInvalidated += OnColumnLayoutInvalidated;
                    _presentation.RowsChanged += OnRowsChanged;
                    _presentation.PropertyChanged += OnPresentationPropertyChanged;
                    if (_selectionChanged is not null)
                        ObserveDetailedSelection(_presentation, true);
                }
                if (!PublishPresentationProperties(revision)) return;
                UpdateSelectionInteraction();
                if (revision != _presentationRevision) return;
                ApplyDeclarativeSortDescriptions(clearWhenEmpty: false);
                if (revision != _presentationRevision) return;
                ReconcileSelectionOnPresentationChanged();
                if (revision != _presentationRevision) return;
                _presenter?.SetPresentation(_loaded ? _presentation : null, _geometry);
                UpdateColumns();
                TryFlushPendingScrollRequest();
                NotifyAutomationSelectionChanged();
            }
            // Publish the replacement before disposing the old view, as in the
            // reference. Disposal callbacks must not see public Rows pointing
            // at an already disposed facade. Finally still retires the old view
            // when a property callback installs a newer source and returns early.
            finally { previous?.Dispose(); }
        }
        finally { next?.Dispose(); }
    }
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _loaded = true;
        _presentation?.Resume();
        UpdateSelectionInteraction();
        SubscribeSelectedItemsCollection();
        ObserveSelectionSourceReset(_presentation is not null);
        ReconcileSelectionOnPresentationChanged();
        _presenter?.SetPresentation(_presentation, _geometry);
        UpdateColumns();
        TryFlushPendingScrollRequest();
        NotifyAutomationSelectionChanged();
    }
    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ResetTextSearch();
        CancelRowDrag();
        _pendingVerticalAnchor = null;
        _pressedPoint = null;
        _tapAllowed = false;
        CancelEdit();
        _loaded = false;
        UnsubscribeSelectedItemsCollection();
        ObserveSelectionSourceReset(false);
        UnsubscribeSortDescriptionTracking();
        UpdateSelectionInteraction();
        _presenter?.Reset();
        _headers?.Update(null, _geometry, 0, 0);
        _presentation?.Suspend();
        NotifyAutomationSelectionChanged();
    }
    private void OnColumnsChanged(object? sender, EventArgs e)
    {
        unchecked { ++_textSearchStructureRevision; }
        _presenter?.SetPresentation(_loaded ? _presentation : null, _geometry);
        UpdateColumns();
    }
    private void OnRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        unchecked { ++_textSearchStructureRevision; }
        _rowDragCandidate = null;
        _tapAllowed = false;
        // The presenter subscribes directly to Items, as in Avalonia. Forwarding
        // this event as well would shift/recycle each row twice.
        // Defer pending scroll execution until layout after the presenter has
        // applied this collection change to its geometry and realized elements.
        if (_pendingScrollRequest is not null) _presenter?.InvalidateMeasure();
    }
    private void OnColumnLayoutInvalidated(object? sender, EventArgs args)
    {
        if (ReferenceEquals(sender, _presentation?.Columns)) UpdateColumns(measurementsOnly: true);
    }
    private bool UpdateColumns(bool measurementsOnly = false)
    {
        if (_presentation is not { } presentation) { var cleared = _geometry.Commit([]); UpdateViewport(); return cleared; }
        var revision = _presentationRevision;
        var structure = _textSearchStructureRevision;
        var columns = presentation.NativeColumns;
        var count = columns.Count;
        var available = _scroll?.ViewportWidth > 0 ? _scroll.ViewportWidth : Math.Max(0, ActualWidth - BorderThickness.Left - BorderThickness.Right);
        var buffer = ArrayPool<double>.Shared.Rent(count);
        try
        {
            // Every nested update owns its own rental. No cached mutable buffer
            // can be overwritten by user code reentering layout or another grid.
            var widths = buffer.AsSpan(0, count);
            ColumnWidths.Calculate(columns, available, widths, ColumnFittingMode, _userResizedColumns);
            if (!IsCurrent()) return false;
            var changed = _geometry.CommitSpan(widths);
            for (var i = 0; i < count; ++i)
            {
                columns[i].SetActualWidth(widths[i]);
                if (!IsCurrent()) return changed;
            }
            if (presentation.Columns is Models.TreeDataGrid.ColumnListBase<CellColumn> layout) layout.AcceptNativeWidths(available);
            if (!IsCurrent()) return changed;
            if (changed) _presenter?.InvalidateRowMeasurements();
            if (measurementsOnly && !changed) return false;
            UpdateViewport();
            return changed;
        }
        finally { ArrayPool<double>.Shared.Return(buffer); }

        bool IsCurrent() => revision == _presentationRevision && structure == _textSearchStructureRevision &&
            ReferenceEquals(presentation, _presentation) && columns.Count == count;
    }
    internal bool CommitColumnMeasurements() => UpdateColumns(measurementsOnly: true);
    private void OnViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        _pendingVerticalAnchor = null;
        _presenter?.CancelPendingAnchor();
        if (_scroll is not null && _headerScroll is not null && _cachedShowColumnHeaders &&
            Math.Abs(_headerScroll.HorizontalOffset - _scroll.HorizontalOffset) > 0.01)
            _headerScroll.ChangeView(_scroll.HorizontalOffset, null, null, true);
        UpdateViewport();
    }
    private void OnHeaderViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        if (_scroll is not null && _headerScroll is not null &&
            Math.Abs(_scroll.HorizontalOffset - _headerScroll.HorizontalOffset) > 0.01)
            _scroll.ChangeView(_headerScroll.HorizontalOffset, null, null, true);
    }
    private void UpdateViewport()
    {
        if (_scroll is null) return;
        // Use the same fallback as UpdateColumns. Before the scroll viewer is
        // arranged, a different width would make the row presenter and the
        // column solver override each other's star widths indefinitely.
        var width = _scroll.ViewportWidth > 0 ? _scroll.ViewportWidth : Math.Max(0, ActualWidth - BorderThickness.Left - BorderThickness.Right);
        var height = _scroll.ViewportHeight > 0 ? _scroll.ViewportHeight : Math.Max(0, ActualHeight - 32);
        // The body can reserve space for a vertical scrollbar. Give the header
        // the same horizontal viewport or its smaller maximum scroll offset
        // would feed back into the body at the right edge.
        if (_cachedShowColumnHeaders && _headerScroll is not null &&
            (double.IsNaN(_cachedHeaderMaxWidth) || Math.Abs(_cachedHeaderMaxWidth - width) > 0.01))
        {
            _cachedHeaderMaxWidth = width;
            _headerScroll.MaxWidth = width;
        }
        var horizontal = _scroll.HorizontalOffset;
        _presenter?.UpdateViewport(horizontal, _pendingVerticalAnchor ?? _scroll.VerticalOffset, width, height);
        if (_headers is not null && (_cachedShowColumnHeaders || _headers.HasPresentation))
            _headers.Update(_loaded && _cachedShowColumnHeaders ? _presentation : null, _geometry, horizontal, width);
    }
}
