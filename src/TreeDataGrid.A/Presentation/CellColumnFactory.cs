using System;
using TreeDataGrid.Controls.A.Adapters;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Core = global::TreeDataGrid.Abstractions;
namespace TreeDataGrid.Controls.A.Presentation
{
    internal sealed class CellColumnFactory<TModel> : Core.Models.IColumnVisitor<TModel, ICellColumn<TModel>> where TModel : class
    {
        private readonly TreeDataGridPresentationOptions<TModel> _options;
        public CellColumnFactory(TreeDataGridPresentationOptions<TModel> options) => _options = options;
        public ICellColumn<TModel> Visit<TValue>(Core.Models.ValueColumn<TModel, TValue> column)
        {
            if (column.PresentationKey is { } key && _options.Columns.TryGetValue(key, out var factory))
            {
                var created = factory(column);
                if (created is ColumnBase<TModel> columnBase &&
                    columnBase.Options.IsEnabledSelector is null &&
                    column.Options.IsEnabledSelector is { } selector)
                {
                    columnBase.Options.IsEnabledSelector = selector;
                }
                return created;
            }
            if (column is Core.Models.CheckBoxColumn<TModel> checkBox)
                return new CheckBoxColumn<TModel>(checkBox, CopyOptions(column, new CheckBoxColumnOptions<TModel>()));
            if (column.PresentationKey is { } missing) throw new InvalidOperationException($"No TreeDataGrid column presentation is registered for '{missing}'.");
            return new TextColumn<TModel, TValue>(column!, CopyOptions(column, new TextColumnOptions<TModel>()));
        }
        public ICellColumn<TModel> Visit(Core.Models.HierarchicalExpanderColumn<TModel> column) =>
            new ExpanderColumnPresentation<TModel>(column, column.Inner.Accept(this));
        private static TOptions CopyOptions<TValue, TOptions>(Core.Models.ValueColumn<TModel, TValue> column, TOptions options) where TOptions : ColumnOptions<TModel>
        {
            options.CanUserResizeColumn = column.Options.CanUserResizeColumn;
            options.CanUserSortColumn = column.Options.CanUserSortColumn ?? IsValueColumnSortable(column);
            options.AllowTriStateSorting = column.Options.AllowTriStateSorting;
            options.SortMemberPath = column.SortMemberPath;
            options.MinWidth = column.Options.MinWidth.ToAvalonia();
            options.MaxWidth = column.Options.MaxWidth?.ToAvalonia();
            options.IsEnabledSelector = column.Options.IsEnabledSelector;
            // Sorting execution belongs to Core; these options mirror sort metadata for UI/events/commands.
            return options;
        }

        private static bool IsValueColumnSortable<TValue>(Core.Models.ValueColumn<TModel, TValue> column)
        {
            if (column.Options.CompareAscending is not null || column.Options.CompareDescending is not null)
                return true;

            if (typeof(IComparable<TValue>).IsAssignableFrom(typeof(TValue)) ||
                typeof(IComparable).IsAssignableFrom(typeof(TValue)))
            {
                return true;
            }

            return column.GetComparison(System.ComponentModel.ListSortDirection.Ascending) is not null;
        }
    }

}
