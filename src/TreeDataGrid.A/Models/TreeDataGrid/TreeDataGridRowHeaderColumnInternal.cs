using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal class TreeDataGridRowHeaderColumnInternal<TModel> : ColumnBase<TModel>
    {
        public TreeDataGridRowHeaderColumnInternal(
            object? header = null,
            GridLength? width = null,
            ColumnOptions<TModel>? options = null)
            : base(header, width, options ?? new())
        {
        }

        public override ICell CreateCell(IRow<TModel> row)
        {
            if (row is IModelIndexableRow indexable)
                return new TextCell<string>((indexable.ModelIndexPath[^1] + 1).ToString());

            return new TextCell<string>(string.Empty);
        }

        public override Comparison<TModel?>? GetComparison(ListSortDirection direction)
        {
            return null;
        }
    }
}
