using System;
using Avalonia.Controls;
using TreeDataGrid.Controls.A.Experimental.Data;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal class ReflectionTextColumn : ColumnBase<object, object?>,
        ITextSearchableColumn<object>, IReusableCellColumn<object>
    {
        private readonly Func<object, object?> _getter;
        private readonly bool _isTextSearchEnabled;

        public ReflectionTextColumn(
            object? header,
            Func<object, object?> getter,
            Action<object, object?>? setter,
            Func<object, object>[] links,
            GridLength width,
            TextColumnOptions<object> options,
            string? inferredSortMemberPath = null)
            : base(header, getter, CreateBinding(getter, setter, links), width, options, inferredSortMemberPath)
        {
            _getter = getter;
            _isTextSearchEnabled = options.IsTextSearchEnabled;
        }

        bool ITextSearchableColumn<object>.IsTextSearchEnabled => _isTextSearchEnabled;

        public new TextColumnOptions<object> Options => (TextColumnOptions<object>)base.Options;

        public override ICell CreateCell(IRow<object> row)
        {
            return new TextCell<object?>(CreateBindingExpression(row.Model), Binding.Write is null, Options);
        }

        string? ITextSearchableColumn<object>.SelectValue(object model)
        {
            return _getter(model)?.ToString();
        }

        bool IReusableCellColumn<object>.TryReuseCell(ICell cell, IRow<object> row)
        {
            return cell is TextCell<object?> textCell && textCell.TrySetSource(row.Model);
        }

        private static TypedBinding<object, object?> CreateBinding(
            Func<object, object?> getter,
            Action<object, object?>? setter,
            Func<object, object>[] links)
        {
            return new TypedBinding<object, object?>
            {
                Read = getter,
                Write = setter,
                Links = links,
            };
        }
    }
}
