using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;

namespace TreeDataGrid.Controls.A.Primitives
{
    public class TreeDataGridCellsPresenter : TreeDataGridColumnarPresenterBase<IColumn>, IChildIndexProvider
    {
        public static readonly DirectProperty<TreeDataGridCellsPresenter, ITreeDataGridRows?> RowsProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridCellsPresenter, ITreeDataGridRows?>(
                nameof(Rows),
                o => o.Rows,
                (o, v) => o.Rows = v);

        private ITreeDataGridRows? _rows;
        private bool _rebindRealizedCells;
        private TreeDataGrid? _ownerGrid;
        private TreeDataGridRowsPresenter? _parentRowsPresenter;

        public event EventHandler<ChildIndexChangedEventArgs>? ChildIndexChanged;

        public ITreeDataGridRows? Rows
        {
            get => _rows;
            set
            {
                if (!ReferenceEquals(_rows, value))
                {
                    RecycleDeferredCells();
                    SetAndRaise(RowsProperty, ref _rows, value);
                }
            }
        }

        public int RowIndex { get; private set; } = -1;

        protected override Orientation Orientation => Orientation.Horizontal;

        public void Realize(int index)
        {
            if (RowIndex != -1)
                throw new InvalidOperationException("Row is already realized.");

            RowIndex = index;

            if (_rebindRealizedCells)
            {
                _rebindRealizedCells = false;
                RebindRealizedCells();
            }

            InvalidateMeasure();
        }

        public void Unrealize()
        {
            if (RowIndex == -1)
                throw new InvalidOperationException("Row is not realized.");
            RowIndex = -1;

            // A row leaving one edge of the viewport is commonly reused at the other edge in
            // the same measure pass. Keep its cells realized until we know whether the row is
            // rebound or actually detached, avoiding a recycle/factory/re-realize round-trip
            // for every column.
            _rebindRealizedCells = true;
        }

        public void UpdateRowIndex(int index)
        {
            if (index < 0 || Rows is null || index >= Rows.Count)
                return;

            if (RowIndex == -1)
                return;

            RowIndex = index;

            var elements = RealizedElements;
            for (var i = 0; i < elements.Count; ++i)
            {
                if (elements[i] is TreeDataGridCell { RowIndex: >= 0, ColumnIndex: >= 0 } cell)
                    cell.UpdateRowIndex(index);
            }
        }

        protected override Rect? GetParentPresenterViewPort()
        {
            var parentRowPresenter = _parentRowsPresenter ?? this.FindAncestorOfType<TreeDataGridRowsPresenter>();
            return parentRowPresenter?.Viewport;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            return RowIndex == -1 ? default : base.MeasureOverride(availableSize);
        }

        protected override Size MeasureElement(int index, Control element, Size availableSize)
        {
            return MeasureColumnElement(index, RowIndex, element, availableSize);
        }

        protected override Control GetElementFromFactory(IColumn column, int index)
        {
            var model = _rows!.RealizeCell(column, index, RowIndex);
            var cell = (TreeDataGridCell)GetElementFromFactory(model, index, this);
            cell.RecyclingColumn = column;
            cell.Realize(ElementFactory!, GetSelection(), model, index, RowIndex);
            return cell;
        }

        protected override void RealizeElement(Control element, IColumn column, int index)
        {
            var cell = (TreeDataGridCell)element;
            cell.RecyclingColumn = column;

            if (cell.ColumnIndex == index && cell.RowIndex == RowIndex)
            {
                ChildIndexChanged?.Invoke(this, new ChildIndexChangedEventArgs(element, index));
            }
            else if (cell.ColumnIndex == -1 && cell.RowIndex == -1)
            {
                var model = _rows!.RealizeCell(column, index, RowIndex);
                ((TreeDataGridCell)element).Realize(ElementFactory!, GetSelection(), model, index, RowIndex);
                ChildIndexChanged?.Invoke(this, new ChildIndexChangedEventArgs(element, index));
            }
            else
            {
                throw new InvalidOperationException("Cell already realized");
            }
        }

        protected override void UnrealizeElement(Control element)
        {
            var cell = (TreeDataGridCell)element;
            var model = cell.Model!;
            var columnIndex = cell.ColumnIndex;
            var rowIndex = cell.RowIndex;
            var column = cell.RecyclingColumn;
            cell.Unrealize();
            if (RowIndex < 0 || column is null || _rows is not IRecyclingCellRows pool ||
                !pool.TryRecycleCell(column, model))
            {
                _rows!.UnrealizeCell(model, columnIndex, rowIndex);
            }
            ChildIndexChanged?.Invoke(this, new ChildIndexChangedEventArgs(element, cell.RowIndex));
        }

        protected override void UnrealizeElementOnItemRemoved(Control element)
        {
            // Collection changes have already replaced/removed the column at this index.
            // Dispose directly rather than associating its binding with a different column.
            var cell = (TreeDataGridCell)element;
            _rows!.UnrealizeCell(cell.Model!, cell.ColumnIndex, cell.RowIndex);
            cell.Unrealize();
            ChildIndexChanged?.Invoke(this, new ChildIndexChangedEventArgs(element, cell.RowIndex));
        }

        protected override void FinalizeRecycledElement(Control element)
        {
            if (element is TreeDataGridTemplateCell cell)
                cell.FinalizeUnrealize();
        }

        protected override void UpdateElementIndex(Control element, int oldIndex, int newIndex)
        {
            ChildIndexChanged?.Invoke(this, new ChildIndexChangedEventArgs(element, newIndex));
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == BackgroundProperty)
                InvalidateVisual();
        }

        internal void UpdateSelection(ITreeDataGridSelectionInteraction? selection)
        {
            var elements = RealizedElements;
            for (var i = 0; i < elements.Count; ++i)
            {
                if (elements[i] is TreeDataGridCell { RowIndex: >= 0, ColumnIndex: >= 0 } cell)
                    cell.UpdateSelection(selection);
            }
        }

        internal void UnrealizeOnRowRemoved()
        {
            if (RowIndex == -1)
                throw new InvalidOperationException("Row is not realized.");
            RowIndex = -1;
            _rebindRealizedCells = false;
            RecycleAllElementsOnItemRemoved(
                preserveVisualTreeMembership: true,
                preserveLogicalTreeMembership: true);
        }

        internal void FinalizeUnrealize()
        {
            RecycleDeferredCells();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            _parentRowsPresenter = this.FindAncestorOfType<TreeDataGridRowsPresenter>();
            _ownerGrid = this.FindAncestorOfType<TreeDataGrid>();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            // If the owning row was not reused during the layout pass, release the deferred cell
            // models while their controls are still parented to this presenter. The entire row is
            // already leaving the visual tree, so preserving the internal subtree avoids removing
            // and re-adding the same controls (and reapplying their styles) on reattachment.
            RecycleDeferredCells();
            _parentRowsPresenter = null;
            _ownerGrid = null;
            base.OnDetachedFromVisualTree(e);
        }

        private void RebindRealizedCells()
        {
            var items = Items;
            var elements = RealizedElements;
            var firstIndex = FirstIndex;

            if (items is null || _rows is null || ElementFactory is null ||
                firstIndex < 0 || firstIndex + elements.Count > items.Count)
            {
                RecycleAllElements(
                    preserveVisualTreeMembership: true,
                    preserveLogicalTreeMembership: true);
                return;
            }

            var selection = GetSelection();

            for (var i = 0; i < elements.Count; ++i)
            {
                if (elements[i] is not TreeDataGridCell cell)
                    continue;

                var columnIndex = firstIndex + i;
                var oldColumnIndex = cell.ColumnIndex;
                var oldRowIndex = cell.RowIndex;
                var model = cell.Model!;

                var realized = false;
                try
                {
                    cell.BeginRebind();
                    cell.Unrealize();
                    cell.RecyclingColumn = items[columnIndex];
                    ChildIndexChanged?.Invoke(this, new ChildIndexChangedEventArgs(cell, cell.RowIndex));

                    if (_rows is IReusableCellRows reusableRows &&
                        reusableRows.TryReuseCell(items[columnIndex], model, RowIndex))
                    {
                        cell.Realize(ElementFactory, selection, model, columnIndex, RowIndex);
                    }
                    else
                    {
                        _rows.UnrealizeCell(model, oldColumnIndex, oldRowIndex);
                        model = _rows.RealizeCell(items[columnIndex], columnIndex, RowIndex);
                        cell.Realize(ElementFactory, selection, model, columnIndex, RowIndex);
                    }

                    realized = true;
                    ChildIndexChanged?.Invoke(this, new ChildIndexChangedEventArgs(cell, columnIndex));
                }
                finally
                {
                    cell.EndRebind(realized);
                }
            }
        }

        private void RecycleDeferredCells()
        {
            if (!_rebindRealizedCells)
                return;

            _rebindRealizedCells = false;
            RecycleAllElements(
                preserveVisualTreeMembership: true,
                preserveLogicalTreeMembership: true);
        }

        private ITreeDataGridSelectionInteraction? GetSelection()
        {
            return (_ownerGrid ?? this.FindAncestorOfType<TreeDataGrid>())?.SelectionInteraction;
        }

        public int GetChildIndex(ILogical child)
        {
            if (child is TreeDataGridCell cell)
            {
                return cell.ColumnIndex;
            }

            return -1;
        }

        public bool TryGetTotalCount(out int count)
        {
            if (Items is null)
            {
                count = 0;
                return false;
            }

            count = Items.Count;
            return true;
        }
    }
}
