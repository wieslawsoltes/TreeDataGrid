using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A.Automation.Peers;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;

namespace TreeDataGrid.Controls.A.Primitives
{
    [PseudoClasses(":selected", ":odd", ":even", ":alternating", ":horizontal-gridline", ":no-selection-highlight")]
    public class TreeDataGridRow : TemplatedControl
    {
        private const double DragDistance = 3;
        private static readonly Point s_InvalidPoint = new(double.NegativeInfinity, double.NegativeInfinity);

        public static readonly DirectProperty<TreeDataGridRow, IColumns?> ColumnsProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridRow, IColumns?>(
                nameof(Columns),
                o => o.Columns);

        public static readonly DirectProperty<TreeDataGridRow, TreeDataGridElementFactory?> ElementFactoryProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridRow, TreeDataGridElementFactory?>(
                nameof(ElementFactory),
                o => o.ElementFactory,
                (o, v) => o.ElementFactory = v);

        public static readonly DirectProperty<TreeDataGridRow, bool> IsSelectedProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridRow, bool>(
                nameof(IsSelected),
                o => o.IsSelected);

        public static readonly DirectProperty<TreeDataGridRow, ITreeDataGridRows?> RowsProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridRow, ITreeDataGridRows?>(
                nameof(Rows),
                o => o.Rows);

        public static readonly DirectProperty<TreeDataGridRow, int> RowIndexProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridRow, int>(
                nameof(RowIndex),
                o => o.RowIndex);

        public static readonly DirectProperty<TreeDataGridRow, int> DisplayIndexProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridRow, int>(
                nameof(DisplayIndex),
                o => o.DisplayIndex);

        private IColumns? _columns;
        private TreeDataGridElementFactory? _elementFactory;
        private bool _isSelected;
        private ITreeDataGridRows? _rows;
        private int _rowIndex = -1;
        private int _displayIndex;
        private sbyte _parity;
        private bool _rowPreparedRaised;
        private List<string>? _transientClasses;
        private Point _mouseDownPosition = s_InvalidPoint;
        private PointerPressedEventArgs? _pressedEventArgs;
        private TreeDataGrid? _treeDataGrid;
        private bool _alternatingRowsEnabled;
        private bool _showHorizontalGridLines;
        private bool _showVerticalGridLines;
        private bool _hideSelectionHighlight;

        public IColumns? Columns
        {
            get => _columns;
            private set => SetAndRaise(ColumnsProperty, ref _columns, value);
        }

        public TreeDataGridElementFactory? ElementFactory
        {
            get => _elementFactory;
            set => SetAndRaise(ElementFactoryProperty, ref _elementFactory, value);
        }

        public bool IsSelected
        {
            get => _isSelected;
            private set => SetAndRaise(IsSelectedProperty, ref _isSelected, value);
        }

        public object? Model => DataContext;

        public ITreeDataGridRows? Rows
        {
            get => _rows;
            private set => SetAndRaise(RowsProperty, ref _rows, value);
        }

        public TreeDataGridCellsPresenter? CellsPresenter { get; private set; }
        internal bool HasDeferredCells => CellsPresenter?.HasDeferredCells == true;

        public int RowIndex
        {
            get => _rowIndex;
            private set
            {
                if (SetAndRaise(RowIndexProperty, ref _rowIndex, value))
                {
                    var nextDisplay = value >= 0 ? value + 1 : 0;
                    SetAndRaise(DisplayIndexProperty, ref _displayIndex, nextDisplay);
                    var nextParity = value < 0 ? (sbyte)0 : ((value & 1) == 1 ? (sbyte)2 : (sbyte)1);
                    if (_parity != nextParity)
                    {
                        var oldParity = _parity;
                        _parity = nextParity;
                        if (oldParity == 1)
                            PseudoClasses.Set(":even", false);
                        else if (oldParity == 2)
                            PseudoClasses.Set(":odd", false);

                        if (nextParity == 1)
                            PseudoClasses.Set(":even", true);
                        else if (nextParity == 2)
                            PseudoClasses.Set(":odd", true);
                    }
                }
            }
        }

        /// <summary>
        /// Gets the 1-based displayed row index, or 0 when the row is unrealized.
        /// </summary>
        public int DisplayIndex => _displayIndex;

        /// <summary>
        /// Adds a transient style class to this row that will be automatically removed when the row is unrealized/recycled.
        /// </summary>
        public void AddTransientClass(string className)
        {
            if (string.IsNullOrWhiteSpace(className))
                return;

            if (!Classes.Contains(className))
                Classes.Add(className);

            _transientClasses ??= new List<string>(2);
            if (!_transientClasses.Contains(className))
                _transientClasses.Add(className);
        }

        /// <summary>
        /// Adds or removes a transient style class on this row. Transient classes are cleared automatically on recycle.
        /// </summary>
        public void SetTransientClass(string className, bool value)
        {
            if (string.IsNullOrWhiteSpace(className))
                return;

            if (value)
            {
                AddTransientClass(className);
            }
            else
            {
                Classes.Remove(className);
                _transientClasses?.Remove(className);
            }
        }

        /// <summary>
        /// Removes all transient style classes previously added via <see cref="AddTransientClass"/> or <see cref="SetTransientClass"/>.
        /// </summary>
        public void ClearTransientClasses()
        {
            if (_transientClasses is null || _transientClasses.Count == 0)
                return;

            for (var i = 0; i < _transientClasses.Count; ++i)
                Classes.Remove(_transientClasses[i]);

            _transientClasses.Clear();
        }

        public void Realize(
            TreeDataGridElementFactory? elementFactory,
            ITreeDataGridSelectionInteraction? selection,
            IColumns? columns,
            ITreeDataGridRows? rows,
            int rowIndex)
        {
            ElementFactory = elementFactory;
            Columns = columns;
            Rows = rows;
            DataContext = rows?[rowIndex].Model;
            IsSelected = selection?.IsRowSelected(rowIndex) ?? false;
            RowIndex = rowIndex;
            CellsPresenter?.Realize(rowIndex);
            OnRealized(rowIndex);
            _rowPreparedRaised = false;
            if (_treeDataGrid is not null)
            {
                _rowPreparedRaised = true;
                _treeDataGrid.RaiseRowPrepared(this, RowIndex);
            }
        }

        public Control? TryGetCell(int columnIndex)
        {
            return CellsPresenter?.TryGetElement(columnIndex);
        }

        public void UpdateIndex(int index)
        {
            if (RowIndex == -1)
                throw new InvalidOperationException("Row is not realized.");

            var oldIndex = RowIndex;
            RowIndex = index;
            CellsPresenter?.UpdateRowIndex(index);
            OnRowIndexChanged(oldIndex, index);
        }

        public void Unrealize()
        {
            if (RowIndex >= 0)
                _treeDataGrid?.RaiseRowClearing(this, RowIndex);
            _rowPreparedRaised = false;
            ClearTransientClasses();
            OnUnrealizing(RowIndex, TreeDataGridRowUnrealizeReason.Recycle);
            RowIndex = -1;
            IsSelected = false;
            if (this.GetVisualParent() is null)
                DataContext = null;
            CellsPresenter?.Unrealize();
        }

        /// <summary>
        /// Called after this row has been realized and its primary cells presenter has been
        /// updated.
        /// </summary>
        /// <param name="rowIndex">The realized row index.</param>
        protected virtual void OnRealized(int rowIndex)
        {
        }

        /// <summary>
        /// Called after the index of this realized row and its primary cells has changed.
        /// </summary>
        /// <param name="oldRowIndex">The previous row index.</param>
        /// <param name="newRowIndex">The new row index.</param>
        protected virtual void OnRowIndexChanged(int oldRowIndex, int newRowIndex)
        {
        }

        /// <summary>
        /// Called before this row and its primary cells presenter are unrealized.
        /// </summary>
        /// <param name="rowIndex">The row index that is about to be cleared.</param>
        /// <param name="reason">The reason the row is being unrealized.</param>
        protected virtual void OnUnrealizing(
            int rowIndex,
            TreeDataGridRowUnrealizeReason reason)
        {
        }

        internal void FinalizeUnrealize()
        {
            if (RowIndex < 0 && DataContext is not null)
                DataContext = null;
            CellsPresenter?.FinalizeUnrealize();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            if (RowIndex < 0)
                DataContext = null;
            base.OnDetachedFromVisualTree(e);
        }

        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new TreeDataGridRowAutomationPeer(this);
        }

        protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
        {
            _treeDataGrid = this.FindLogicalAncestorOfType<TreeDataGrid>();
            base.OnAttachedToLogicalTree(e);
        }

        protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
        {
            if (RowIndex < 0)
                DataContext = null;
            _treeDataGrid = null;
            base.OnDetachedFromLogicalTree(e);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            // The row may be realized before being parented. In this case raise the RowPrepared event here.
            if (_treeDataGrid is not null && RowIndex >= 0 && !_rowPreparedRaised)
            {
                _rowPreparedRaised = true;
                _treeDataGrid.RaiseRowPrepared(this, RowIndex);
            }
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            if (CellsPresenter is { } oldCellsPresenter)
                LogicalChildren.Remove(oldCellsPresenter);

            base.OnApplyTemplate(e);
            CellsPresenter = e.NameScope.Find<TreeDataGridCellsPresenter>("PART_CellsPresenter");

            if (CellsPresenter is { })
            {
                LogicalChildren.Add(CellsPresenter);
                CellsPresenter.UpdateVisualOptions(_showVerticalGridLines, _hideSelectionHighlight);
            }

            if (RowIndex >= 0)
                CellsPresenter?.Realize(RowIndex);
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            _mouseDownPosition = !e.Handled ? e.GetPosition(this) : s_InvalidPoint;
            _pressedEventArgs = !e.Handled ? e : null;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            var currentPoint = e.GetCurrentPoint(this);
            var delta = currentPoint.Position - _mouseDownPosition;

            var pointerSupportsDrag = currentPoint.Pointer.Type switch
            {
                PointerType.Mouse => currentPoint.Properties.IsLeftButtonPressed,
                PointerType.Pen => currentPoint.Properties.IsRightButtonPressed,
                _ => false
            };

            if (!pointerSupportsDrag ||
                e.Handled ||
                Math.Abs(delta.X) < DragDistance && Math.Abs(delta.Y) < DragDistance ||
                _mouseDownPosition == s_InvalidPoint ||
                _pressedEventArgs is null)
                return;

            var pressedEventArgs = _pressedEventArgs;
            _mouseDownPosition = s_InvalidPoint;
            _pressedEventArgs = null;

            var presenter = Parent as TreeDataGridRowsPresenter;
            var owner = presenter?.TemplatedParent as TreeDataGrid;
            owner?.RaiseRowDragStarted(pressedEventArgs);
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            _mouseDownPosition = s_InvalidPoint;
            _pressedEventArgs = null;
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            _mouseDownPosition = s_InvalidPoint;
            _pressedEventArgs = null;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            if (change.Property == IsSelectedProperty)
            {
                PseudoClasses.Set(":selected", IsSelected);
            }

            base.OnPropertyChanged(change);
        }

        internal void UpdateSelection(ITreeDataGridSelectionInteraction? selection)
        {
            IsSelected = selection?.IsRowSelected(RowIndex) ?? false;
            CellsPresenter?.UpdateSelection(selection);
        }

        internal void UpdateVisualOptions(
            bool alternatingRowsEnabled,
            bool showHorizontalGridLines,
            bool showVerticalGridLines,
            bool hideSelectionHighlight)
        {
            if (_alternatingRowsEnabled != alternatingRowsEnabled)
            {
                _alternatingRowsEnabled = alternatingRowsEnabled;
                PseudoClasses.Set(":alternating", alternatingRowsEnabled);
            }

            if (_showHorizontalGridLines != showHorizontalGridLines)
            {
                _showHorizontalGridLines = showHorizontalGridLines;
                PseudoClasses.Set(":horizontal-gridline", showHorizontalGridLines);
            }

            if (_hideSelectionHighlight != hideSelectionHighlight)
            {
                _hideSelectionHighlight = hideSelectionHighlight;
                PseudoClasses.Set(":no-selection-highlight", hideSelectionHighlight);
            }

            _showVerticalGridLines = showVerticalGridLines;
            CellsPresenter?.UpdateVisualOptions(showVerticalGridLines, hideSelectionHighlight);
        }

        internal void RefreshColumnMetadata(IColumn column, string propertyName)
        {
            CellsPresenter?.RefreshColumnMetadata(column, propertyName);
        }

        public void UnrealizeOnItemRemoved()
        {
            if (RowIndex >= 0)
                _treeDataGrid?.RaiseRowClearing(this, RowIndex);
            _rowPreparedRaised = false;
            ClearTransientClasses();
            OnUnrealizing(RowIndex, TreeDataGridRowUnrealizeReason.ItemRemoved);
            RowIndex = -1;
            DataContext = null;
            IsSelected = false;
            CellsPresenter?.UnrealizeOnRowRemoved();
        }
    }
}
