using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A.Automation.Peers;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;

namespace TreeDataGrid.Controls.A.Primitives
{
    [PseudoClasses(":editing", ":selected", ":vertical-gridline", ":no-selection-highlight")]
    public abstract class TreeDataGridCell : TemplatedControl, ITreeDataGridCell,
        INaturalWidthMeasureCache
    {
        public static readonly DirectProperty<TreeDataGridCell, bool> IsSelectedProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridCell, bool>(
                nameof(IsSelected),
                o => o.IsSelected);

        private static readonly Point s_invalidPoint = new Point(double.NaN, double.NaN);
        private bool _isSelected;
        private bool _hasVerticalGridLine;
        private bool _hideSelectionHighlight;
        private TreeDataGrid? _treeDataGrid;
        private Point _pressedPoint = s_invalidPoint;
        private List<string>? _appliedCellClasses;
        private ControlTheme? _appliedCellTheme;
        private IColumn? _appliedMetadataColumn;
        private IColumn? _subscribedMetadataColumn;
        private PropertyChangedEventHandler? _metadataPropertyChangedHandler;
        private bool _isRebinding;

        static TreeDataGridCell()
        {
            FocusableProperty.OverrideDefaultValue<TreeDataGridCell>(true);
            DoubleTappedEvent.AddClassHandler<TreeDataGridCell>((x, e) => x.OnDoubleTapped(e));
        }

        public int ColumnIndex { get; private set; } = -1;
        public int RowIndex { get; private set; } = -1;
        public bool IsEditing { get; private set; }
        protected bool IsRebinding => _isRebinding;
        public ICell? Model { get; private set; }
        internal IColumn? RecyclingColumn { get; set; }
        internal bool ManagedColumnMetadata { get; set; }
        Size? INaturalWidthMeasureCache.NaturalDesiredSize { get; set; }

        public bool IsSelected
        {
            get => _isSelected;
            private set => SetAndRaise(IsSelectedProperty, ref _isSelected, value);
        }

        public bool IsEffectivelySelected
        {
            get => IsSelected || this.FindAncestorOfType<TreeDataGridRow>()?.IsSelected == true;
        }

        /// <summary>
        /// Begins a synchronous replacement of this cell's row. The presenter still calls
        /// Unrealize and Realize, including their normal clearing/prepared events.
        /// This hook is not called when a cell is merely returned to the recycle pool.
        /// </summary>
        public virtual void BeginRebind()
        {
            _isRebinding = true;
        }

        /// <summary>
        /// Ends the synchronous replacement, including when a lifecycle callback throws.
        /// </summary>
        /// <param name="realized">True only when Realize completed successfully. On false,
        /// release any presentation state retained by BeginRebind. Do not assume the model
        /// or indexes were reset if a callback failed partway through.</param>
        public virtual void EndRebind(bool realized)
        {
            _isRebinding = false;
            if (!realized)
                DetachColumnMetadata();
        }

        public virtual void Realize(
            TreeDataGridElementFactory factory,
            ITreeDataGridSelectionInteraction? selection,
            ICell model,
            int columnIndex,
            int rowIndex)
        {
            if (ColumnIndex >= 0 || RowIndex >= 0)
                throw new InvalidOperationException("Cell is already realized.");
            if (columnIndex < 0)
                throw new IndexOutOfRangeException("Invalid column index.");
            if (rowIndex < 0)
                throw new IndexOutOfRangeException("Invalid row index.");

            ColumnIndex = columnIndex;
            RowIndex = rowIndex;
            Model = model;
            ((INaturalWidthMeasureCache)this).NaturalDesiredSize = null;
            IsSelected = selection?.IsCellSelected(columnIndex, rowIndex) ?? false;
            if (_appliedMetadataColumn is not null || RecyclingColumn is not null)
                AttachColumnMetadata(RecyclingColumn);

            _treeDataGrid?.RaiseCellPrepared(this, columnIndex, RowIndex);
        }

        public virtual void Unrealize()
        {
            _treeDataGrid?.RaiseCellClearing(this, ColumnIndex, RowIndex);
            if (!_isRebinding && _appliedMetadataColumn is not null)
                DetachColumnMetadata();
            ColumnIndex = RowIndex = -1;
            Model = null;
            RecyclingColumn = null;
            ((INaturalWidthMeasureCache)this).NaturalDesiredSize = null;
        }

        internal virtual void FinalizeUnrealize()
        {
        }

        internal void UpdateVisualOptions(bool showVerticalGridLine, bool hideSelectionHighlight)
        {
            if (_hasVerticalGridLine != showVerticalGridLine)
            {
                _hasVerticalGridLine = showVerticalGridLine;
                PseudoClasses.Set(":vertical-gridline", showVerticalGridLine);
            }

            if (_hideSelectionHighlight != hideSelectionHighlight)
            {
                _hideSelectionHighlight = hideSelectionHighlight;
                PseudoClasses.Set(":no-selection-highlight", hideSelectionHighlight);
            }
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new TreeDataGridCellAutomationPeer(this);
        }

        protected internal void BeginEdit()
        {
            if (!IsEditing)
            {
                IsEditing = true;
                (Model as IEditableObject)?.BeginEdit();
                PseudoClasses.Add(":editing");
            }
        }

        protected internal void CancelEdit()
        {
            if (EndEditCore() && Model is IEditableObject editable)
                editable.CancelEdit();
        }

        protected internal void EndEdit()
        {
            if (EndEditCore() && Model is IEditableObject editable)
            {
                editable.EndEdit();
                UpdateValue();
                RaiseCellValueChanged();
            }
        }

        protected void SubscribeToModelChanges()
        {
            if (Model is INotifyPropertyChanged inpc)
                inpc.PropertyChanged += OnModelPropertyChanged;
        }

        protected void UnsubscribeFromModelChanges()
        {
            if (Model is INotifyPropertyChanged inpc)
                inpc.PropertyChanged -= OnModelPropertyChanged;
        }

        protected virtual void UpdateValue()
        {
        }

        protected void RaiseCellValueChanged()
        {
            if (!IsEditing && ColumnIndex != -1 && RowIndex != -1)
                _treeDataGrid?.RaiseCellValueChanged(this, ColumnIndex, RowIndex);
        }

        protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
        {
            _treeDataGrid = this.FindLogicalAncestorOfType<TreeDataGrid>();
            base.OnAttachedToLogicalTree(e);
        }

        protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
        {
            _treeDataGrid = null;
            base.OnDetachedFromLogicalTree(e);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            // The cell may be realized before being parented. In this case raise the CellPrepared event here.
            if (_treeDataGrid is not null && ColumnIndex >= 0 && RowIndex >= 0)
                _treeDataGrid.RaiseCellPrepared(this, ColumnIndex, RowIndex);
        }

        protected override void OnLostFocus(FocusChangedEventArgs e)
        {
            base.OnLostFocus(e);

            if (!IsKeyboardFocusWithin && IsEditing)
                EndEdit();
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

        protected override void OnDoubleTapped(TappedEventArgs e)
        {
            base.OnDoubleTapped(e);

            if (Model is not null &&
                !e.Handled &&
                !IsEditing &&
                Model.CanEdit &&
                IsEnabledEditGesture(BeginEditGestures.DoubleTap, Model.EditGestures))
            {
                BeginEdit();
                e.Handled = true;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (Model is null || e.Handled)
                return;

            if (!IsEditing)
            {
                if (Model.CanEdit &&
                    e.KeyModifiers == KeyModifiers.None &&
                    TryGetKeyEditGesture(e.Key, out var gesture) &&
                    IsEnabledEditGesture(gesture, Model.EditGestures))
                {
                    BeginEdit();
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.Enter)
            {
                EndEdit();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                CancelEdit();
                e.Handled = true;
            }
        }

        private static bool TryGetKeyEditGesture(Key key, out BeginEditGestures gesture)
        {
            switch (key)
            {
                case Key.F2:
                    gesture = BeginEditGestures.F2;
                    return true;
                case Key.Enter:
                    gesture = BeginEditGestures.Enter;
                    return true;
                case Key.Space:
                    gesture = BeginEditGestures.Space;
                    return true;
                default:
                    gesture = BeginEditGestures.None;
                    return false;
            }
        }

        protected virtual void OnModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            if (Model is not null &&
                !e.Handled &&
                !IsEditing &&
                Model.CanEdit &&
                IsEnabledEditGesture(BeginEditGestures.Tap, Model.EditGestures))
            {
                _pressedPoint = e.GetCurrentPoint(null).Position;
                e.Handled = true;
            }
            else
            {
                _pressedPoint = s_invalidPoint;
            }
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);

            if (Model is not null &&
                !e.Handled &&
                !IsEditing &&
                !double.IsNaN(_pressedPoint.X) &&
                Model.CanEdit &&
                IsEnabledEditGesture(BeginEditGestures.Tap, Model.EditGestures))
            {
                var point = e.GetCurrentPoint(this);
                var settings = this.GetPlatformSettings();
                var tapSize = settings?.GetTapSize(point.Pointer.Type) ?? new Size(4, 4);
                var tapRect = new Rect(_pressedPoint, new Size())
                       .Inflate(new Thickness(tapSize.Width, tapSize.Height));

                if (new Rect(Bounds.Size).ContainsExclusive(point.Position) &&
                    tapRect.ContainsExclusive(e.GetCurrentPoint(null).Position))
                {
                    BeginEdit();
                    e.Handled = true;
                }
            }

            _pressedPoint = s_invalidPoint;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            if (change.Property == IsSelectedProperty)
            {
                PseudoClasses.Set(":selected", IsSelected);
            }

            base.OnPropertyChanged(change);
        }

        internal void UpdateRowIndex(int index)
        {
            if (RowIndex == -1)
                throw new InvalidOperationException("Cell is not realized.");
            var oldIndex = RowIndex;
            RowIndex = index;
            if (oldIndex != index)
                OnRowIndexChanged(oldIndex, index);
        }

        protected virtual void OnRowIndexChanged(int oldRowIndex, int newRowIndex)
        {
        }

        internal void UpdateSelection(ITreeDataGridSelectionInteraction? selection)
        {
            IsSelected = selection?.IsCellSelected(ColumnIndex, RowIndex) ?? false;
        }

        private bool EndEditCore()
        {
            if (IsEditing)
            {
                var restoreFocus = IsKeyboardFocusWithin;
                IsEditing = false;
                PseudoClasses.Remove(":editing");
                if (restoreFocus)
                    Focus();
                return true;
            }

            return false;
        }

        private bool IsEnabledEditGesture(BeginEditGestures gesture, BeginEditGestures enabledGestures)
        {
            if (!enabledGestures.HasFlag(gesture))
                return false;

            return enabledGestures.HasFlag(BeginEditGestures.WhenSelected) ?
                IsEffectivelySelected : true;
        }

        internal virtual void RefreshColumnMetadata(IColumn column, string propertyName)
        {
            if (_appliedMetadataColumn is null || !MatchesMetadataColumn(_appliedMetadataColumn, column))
                return;

            if (string.IsNullOrEmpty(propertyName) || propertyName == nameof(IColumn.CellClasses))
                ApplyCellClasses(_appliedMetadataColumn);
            if (string.IsNullOrEmpty(propertyName) || propertyName == nameof(IColumn.CellTheme))
                ApplyCellTheme(_appliedMetadataColumn.CellTheme);
        }

        private static bool MatchesMetadataColumn(IColumn cellColumn, IColumn changedColumn)
        {
            if (ReferenceEquals(cellColumn, changedColumn))
                return true;
            if (cellColumn is IExpanderColumnInnerProvider cellExpander &&
                ReferenceEquals(cellExpander.InnerColumn, changedColumn))
                return true;
            if (changedColumn is IExpanderColumnInnerProvider changedExpander &&
                ReferenceEquals(cellColumn, changedExpander.InnerColumn))
                return true;
            return false;
        }

        private void AttachColumnMetadata(IColumn? column)
        {
            if (ReferenceEquals(_appliedMetadataColumn, column))
                return;

            if (column is null)
            {
                DetachColumnMetadata();
                return;
            }

            if (ManagedColumnMetadata)
            {
                if (_subscribedMetadataColumn is not null)
                {
                    _subscribedMetadataColumn.PropertyChanged -= _metadataPropertyChangedHandler;
                    _subscribedMetadataColumn = null;
                }

                _appliedMetadataColumn = column;

                if (column.CellClasses is null &&
                    column.CellTheme is null &&
                    (_appliedCellClasses is null || _appliedCellClasses.Count == 0) &&
                    _appliedCellTheme is null)
                {
                    return;
                }

                ApplyCellClasses(column);
                ApplyCellTheme(column.CellTheme);
                return;
            }

            DetachColumnMetadata();

            _appliedMetadataColumn = column;
            _subscribedMetadataColumn = column;
            _metadataPropertyChangedHandler ??= OnMetadataColumnPropertyChanged;
            column.PropertyChanged += _metadataPropertyChangedHandler;
            ApplyCellClasses(column);
            ApplyCellTheme(column.CellTheme);
        }

        private void DetachColumnMetadata()
        {
            _appliedMetadataColumn = null;

            if (_subscribedMetadataColumn is not null)
            {
                _subscribedMetadataColumn.PropertyChanged -= _metadataPropertyChangedHandler;
                _subscribedMetadataColumn = null;
            }

            if (_appliedCellClasses is { Count: > 0 })
                ClearAppliedCellClasses();

            if (_appliedCellTheme is not null)
                ApplyCellTheme(null);
        }

        private void OnMetadataColumnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_subscribedMetadataColumn is null)
                return;

            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(IColumn.CellClasses))
                ApplyCellClasses(_subscribedMetadataColumn);
            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(IColumn.CellTheme))
                ApplyCellTheme(_subscribedMetadataColumn.CellTheme);
        }

        private void ApplyCellClasses(IColumn column)
        {
            ClearAppliedCellClasses();

            string[]? parts;
            if (column is IColumnCellClassesProvider provider)
            {
                parts = provider.ParsedCellClasses;
            }
            else
            {
                var cellClasses = column.CellClasses;
                if (string.IsNullOrWhiteSpace(cellClasses))
                    return;
                parts = cellClasses.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            }

            if (parts is null || parts.Length == 0)
                return;

            for (var i = 0; i < parts.Length; ++i)
            {
                var className = parts[i];
                if (!Classes.Contains(className))
                {
                    Classes.Add(className);
                    (_appliedCellClasses ??= new List<string>(parts.Length)).Add(className);
                }
            }
        }

        private void ClearAppliedCellClasses()
        {
            if (_appliedCellClasses is null || _appliedCellClasses.Count == 0)
                return;

            for (var i = 0; i < _appliedCellClasses.Count; ++i)
                Classes.Remove(_appliedCellClasses[i]);

            _appliedCellClasses.Clear();
        }

        private void ApplyCellTheme(ControlTheme? theme)
        {
            if (theme is not null &&
                theme.TargetType is not null &&
                !theme.TargetType.IsAssignableFrom(GetType()))
            {
                theme = null;
            }

            if (ReferenceEquals(_appliedCellTheme, theme))
                return;

            if (theme is not null)
            {
                SetCurrentValue(ThemeProperty, theme);
                _appliedCellTheme = theme;
            }
            else if (_appliedCellTheme is not null)
            {
                if (ReferenceEquals(Theme, _appliedCellTheme))
                    ClearValue(ThemeProperty);
                _appliedCellTheme = null;
            }
        }
    }
}
