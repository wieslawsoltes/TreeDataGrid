using System;
using System.Text;
using Avalonia.Automation.Peers;
using Avalonia.Controls.Automation.Peers;
using TreeDataGrid.Controls.A.Automation.Peers;
using Avalonia.Controls.Metadata;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Avalonia.Controls.Selection;
using TreeDataGrid.Controls.A.Selection;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace TreeDataGrid.Controls.A.Primitives
{
    [PseudoClasses(":selected")]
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

        private IColumns? _columns;
        private TreeDataGridElementFactory? _elementFactory;
        private bool _isSelected;
        private ITreeDataGridRows? _rows;
        private Point _mouseDownPosition = s_InvalidPoint;
        private PointerPressedEventArgs? _pressedEventArgs;
        private TreeDataGrid? _treeDataGrid;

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
        public int RowIndex { get; private set; }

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
            UpdateSelection(selection);
            CellsPresenter?.Realize(rowIndex);
            OnRealized(rowIndex);
            _treeDataGrid?.RaiseRowPrepared(this, RowIndex);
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
            _treeDataGrid?.RaiseRowClearing(this, RowIndex);
            OnUnrealizing(RowIndex, TreeDataGridRowUnrealizeReason.Recycle);
            RowIndex = -1;
            DataContext = null;
            IsSelected = false;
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
            CellsPresenter?.FinalizeUnrealize();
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
            _treeDataGrid = null;
            base.OnDetachedFromLogicalTree(e);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            // The row may be realized before being parented. In this case raise the RowPrepared event here.
            if (_treeDataGrid is not null && RowIndex >= 0)
                _treeDataGrid.RaiseRowPrepared(this, RowIndex);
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

        public void UnrealizeOnItemRemoved()
        {
            _treeDataGrid?.RaiseRowClearing(this, RowIndex);
            OnUnrealizing(RowIndex, TreeDataGridRowUnrealizeReason.ItemRemoved);
            RowIndex = -1;
            DataContext = null;
            IsSelected = false;
            CellsPresenter?.UnrealizeOnRowRemoved();
        }
    }
}
