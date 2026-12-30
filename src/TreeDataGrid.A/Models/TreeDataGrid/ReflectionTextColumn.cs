using System;
using System.ComponentModel;
using Avalonia.Controls;
using TreeDataGrid.Abstractions.Utils;
using TreeDataGrid.Controls.A.Experimental.Data;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal class ReflectionTextColumn : ColumnBase<object, object?>,
        ITextSearchableColumn<object>, IReusableCellColumn<object>, IDisposable
    {
        private readonly Func<object, object?> _getter;
        private readonly bool _isTextSearchEnabled;
        private readonly IDisposable? _accessorLifetime;

        public ReflectionTextColumn(
            object? header,
            Func<object, object?> getter,
            Action<object, object?>? setter,
            Func<object, object>[] links,
            GridLength width,
            TextColumnOptions<object> options,
            string? inferredSortMemberPath = null,
            IDisposable? accessorLifetime = null)
            : base(header, getter, CreateBinding(getter, setter, links), width, options, inferredSortMemberPath)
        {
            _getter = getter;
            _isTextSearchEnabled = options.IsTextSearchEnabled;
            _accessorLifetime = accessorLifetime;
        }

        bool ITextSearchableColumn<object>.IsTextSearchEnabled => _isTextSearchEnabled;

        public new TextColumnOptions<object> Options => (TextColumnOptions<object>)base.Options;

        public override ICell CreateCell(IRow<object> row)
        {
            return new TextCell<object?>(CreateBindingExpression(row.Model), Binding.Write is null, Options);
        }

        public override Comparison<object?>? GetComparison(ListSortDirection direction)
        {
            if (Options.CanUserSortColumn == false)
                return null;

            var custom = direction == ListSortDirection.Ascending
                ? Options.CompareAscending
                : Options.CompareDescending;
            if (custom is not null)
                return custom;

            if (!string.IsNullOrWhiteSpace(Options.SortMemberPath))
                return PropertyPathComparer.Create<object>(Options.SortMemberPath!, direction);

            if (!string.IsNullOrWhiteSpace(InferredSortMemberPath))
                return PropertyPathComparer.Create<object>(InferredSortMemberPath!, direction);

            return base.GetComparison(direction);
        }

        public void Dispose()
        {
            _accessorLifetime?.Dispose();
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
