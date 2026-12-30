using System;
using System.ComponentModel;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Avalonia;
using Avalonia.Controls;
using TreeDataGrid.Controls.A;

namespace TreeDataGrid.A.Tests
{
    internal class LayoutTestColumn<TModel> : ColumnBase<TModel>
    {
        public LayoutTestColumn(string header, GridLength? width = null, ColumnOptions<TModel>? options = null)
            : base(header, width, options ?? DefaultOptions())
        {
        }

        public override ICell CreateCell(IRow<TModel> row)
        {
            var indexable = (IModelIndexableRow)row;
            return new LayoutTestCell($"{Header} Row {indexable.ModelIndex}");
        }

        public override Comparison<TModel?>? GetComparison(ListSortDirection direction)
        {
            throw new NotImplementedException();
        }

        private static ColumnOptions<TModel> DefaultOptions()
        {
            return new ColumnOptions<TModel>
            {
                MinWidth = new GridLength(0, GridUnitType.Pixel)
            };
        }
    }
}
