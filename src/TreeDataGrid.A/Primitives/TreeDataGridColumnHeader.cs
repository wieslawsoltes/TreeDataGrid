using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using TreeDataGrid.Controls.A.Automation.Peers;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Utils;

namespace TreeDataGrid.Controls.A.Primitives
{
    public class TreeDataGridColumnHeader : Button, INaturalWidthMeasureCache
    {
        public static readonly DirectProperty<TreeDataGridColumnHeader, bool> CanUserResizeProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridColumnHeader, bool>(
                nameof(CanUserResize),
                x => x.CanUserResize);

        public static readonly DirectProperty<TreeDataGridColumnHeader, object?> HeaderProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridColumnHeader, object?>(
                nameof(Header),
                o => o.Header);

        public static readonly DirectProperty<TreeDataGridColumnHeader, ListSortDirection?> SortDirectionProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridColumnHeader, ListSortDirection?>(
                nameof(SortDirection),
                o => o.SortDirection);

        private bool _canUserResize;
        private IColumns? _columns;
        private object? _header;
        private IColumn? _model;
        private ListSortDirection? _sortDirection;
        private TreeDataGrid? _owner;
        private Thumb? _resizer;
        private IDataTemplate? _appliedHeaderTemplate;
        private string? _appliedAutomationId;
        private string? _appliedHeaderToolTip;

        public bool CanUserResize
        {
            get => _canUserResize;
            private set => SetAndRaise(CanUserResizeProperty, ref _canUserResize, value);
        }

        public int ColumnIndex { get; private set; }
        internal IColumns? OwnerColumns => _columns;
        internal TreeDataGrid? Owner => _owner;
        internal KeyModifiers LastClickKeyModifiers { get; private set; }
        Size? INaturalWidthMeasureCache.NaturalDesiredSize { get; set; }

        public object? Header
        {
            get => _header;
            private set => SetAndRaise(HeaderProperty, ref _header, value);
        }

        public ListSortDirection? SortDirection
        {
            get => _sortDirection;
            private set => SetAndRaise(SortDirectionProperty, ref _sortDirection, value);
        }

        public void Realize(IColumns columns, int columnIndex)
        {
            if (_model is object)
                throw new InvalidOperationException("Column header is already realized.");

            _columns = columns;
            _model = columns[columnIndex];
            ColumnIndex = columnIndex;
            ((INaturalWidthMeasureCache)this).NaturalDesiredSize = null;
            UpdatePropertiesFromModel();

            if (_model is INotifyPropertyChanged newInpc)
                newInpc.PropertyChanged += OnModelPropertyChanged;
        }

        public void UpdateColumnIndex(int columnIndex)
        {
            ColumnIndex = columnIndex;
            UpdatePropertiesFromModel();
        }

        public void Unrealize()
        {
            if (_model is INotifyPropertyChanged oldInpc)
                oldInpc.PropertyChanged -= OnModelPropertyChanged;

            _columns = null;
            _model = null;
            ColumnIndex = -1;
            LastClickKeyModifiers = KeyModifiers.None;
            ((INaturalWidthMeasureCache)this).NaturalDesiredSize = null;
            UpdatePropertiesFromModel();
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new TreeDataGridColumnHeaderAutomationPeer(this);
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            LastClickKeyModifiers = e.KeyModifiers;
            try
            {
                base.OnPointerPressed(e);
            }
            finally
            {
                LastClickKeyModifiers = KeyModifiers.None;
            }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            LastClickKeyModifiers = e.KeyModifiers;
            try
            {
                base.OnPointerReleased(e);
            }
            finally
            {
                LastClickKeyModifiers = KeyModifiers.None;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            LastClickKeyModifiers = e.KeyModifiers;
            try
            {
                base.OnKeyDown(e);
            }
            finally
            {
                LastClickKeyModifiers = KeyModifiers.None;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            LastClickKeyModifiers = e.KeyModifiers;
            try
            {
                base.OnKeyUp(e);
            }
            finally
            {
                LastClickKeyModifiers = KeyModifiers.None;
            }
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            _resizer = e.NameScope.Find<Thumb>("PART_Resizer");

            if (_resizer is not null)
            {
                _resizer.DragDelta += ResizerDragDelta;
                _resizer.DoubleTapped += ResizerDoubleTapped;
            }
        }

        private void ResizerDoubleTapped(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            (_columns as IColumnFittingPolicy)?.ClearUserResized(ColumnIndex);
            _columns?.SetColumnWidth(ColumnIndex, GridLength.Auto);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var result = base.MeasureOverride(availableSize);

            // HACKFIX for #83. Seems that cells are getting truncated at times due to DPI scaling.
            // New text stack in Avalonia 11.0 should fix this but until then a hack to add a pixel
            // to cell size seems to fix it.
            result = result.Inflate(new Thickness(1, 0));

            return result;
        }

        protected override void OnMeasureInvalidated()
        {
            ((INaturalWidthMeasureCache)this).NaturalDesiredSize = null;
            base.OnMeasureInvalidated();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            if (change.Property == CanUserResizeProperty)
            {
                PseudoClasses.Set(":resizable", change.GetNewValue<bool>());
            }
            else if (change.Property == DataContextProperty)
            {
                var oldModel = change.GetOldValue<object?>() as IColumn;
                var newModel = change.GetNewValue<object?>() as IColumn;

                if (oldModel is INotifyPropertyChanged oldInpc)
                    oldInpc.PropertyChanged -= OnModelPropertyChanged;
                if (newModel is INotifyPropertyChanged newInpc)
                    newInpc.PropertyChanged += OnModelPropertyChanged;

                UpdatePropertiesFromModel();
            }
            else if (change.Property == ParentProperty)
            {
                if (_owner is not null)
                    _owner.PropertyChanged -= OnOwnerPropertyChanged;
                _owner = change.GetNewValue<StyledElement>()?.TemplatedParent as TreeDataGrid;
                if (_owner is not null)
                    _owner.PropertyChanged += OnOwnerPropertyChanged;
                UpdatePropertiesFromModel();
            }

            base.OnPropertyChanged(change);
        }

        private void OnModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(IColumn.CanUserResize) ||
                e.PropertyName == nameof(IColumn.Header) ||
                e.PropertyName == nameof(IColumn.SortDirection) ||
                e.PropertyName == nameof(IColumn.HeaderTemplate) ||
                e.PropertyName == nameof(IColumn.AutomationId))
                UpdatePropertiesFromModel();
        }

        private void OnOwnerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (_owner is null)
                return;
            if (e.Property == TreeDataGrid.CanUserResizeColumnsProperty)
                CanUserResize = _model?.CanUserResize ?? _owner.CanUserResizeColumns;
        }

        private void ResizerDragDelta(object? sender, VectorEventArgs e)
        {
            if (_columns is not { } columns || _model is not { } model || DoubleUtils.IsZero(e.Vector.X))
                return;

            var pixelWidth = double.IsFinite(model.ActualWidth) && model.ActualWidth > 0
                ? model.ActualWidth
                : (model.Width.IsAbsolute ? model.Width.Value : Bounds.Width);

            if (double.IsNaN(pixelWidth) || double.IsInfinity(pixelWidth) || pixelWidth + e.Vector.X < 0)
                return;

            var width = new GridLength(pixelWidth + e.Vector.X, GridUnitType.Pixel);
            (_columns as IColumnFittingPolicy)?.MarkUserResized(ColumnIndex);
            columns.SetColumnWidth(ColumnIndex, width);
        }

        private void UpdatePropertiesFromModel()
        {
            CanUserResize = _model?.CanUserResize ?? _owner?.CanUserResizeColumns ?? false;
            Header = _model?.Header;
            SortDirection = _model?.SortDirection;
            UpdateHeaderTemplate(_model?.HeaderTemplate);
            UpdateAutomationId(_model?.AutomationId);
            UpdateHeaderToolTip(_model?.Header as string);
        }

        private void UpdateHeaderToolTip(string? headerText)
        {
            var normalized = string.IsNullOrWhiteSpace(headerText) ? null : headerText;
            if (string.Equals(_appliedHeaderToolTip, normalized, StringComparison.Ordinal))
                return;

            var currentTip = ToolTip.GetTip(this);
            var canUpdate = currentTip is null ||
                (_appliedHeaderToolTip is not null && Equals(currentTip, _appliedHeaderToolTip));

            if (!canUpdate)
            {
                _appliedHeaderToolTip = null;
                return;
            }

            if (normalized is not null)
            {
                ToolTip.SetTip(this, normalized);
                _appliedHeaderToolTip = normalized;
            }
            else if (_appliedHeaderToolTip is not null)
            {
                ClearValue(ToolTip.TipProperty);
                _appliedHeaderToolTip = null;
            }
        }

        private void UpdateHeaderTemplate(IDataTemplate? template)
        {
            if (ReferenceEquals(_appliedHeaderTemplate, template))
                return;

            if (template is not null)
            {
                SetCurrentValue(ContentTemplateProperty, template);
                _appliedHeaderTemplate = template;
            }
            else if (_appliedHeaderTemplate is not null)
            {
                if (ReferenceEquals(ContentTemplate, _appliedHeaderTemplate))
                    ClearValue(ContentTemplateProperty);
                _appliedHeaderTemplate = null;
            }
        }

        private void UpdateAutomationId(string? automationId)
        {
            if (string.Equals(_appliedAutomationId, automationId, StringComparison.Ordinal))
                return;

            if (!string.IsNullOrEmpty(automationId))
            {
                AutomationProperties.SetAutomationId(this, automationId);
                _appliedAutomationId = automationId;
            }
            else if (_appliedAutomationId is not null)
            {
                if (string.Equals(AutomationProperties.GetAutomationId(this), _appliedAutomationId, StringComparison.Ordinal))
                    ClearValue(AutomationProperties.AutomationIdProperty);
                _appliedAutomationId = null;
            }
        }
    }
}
