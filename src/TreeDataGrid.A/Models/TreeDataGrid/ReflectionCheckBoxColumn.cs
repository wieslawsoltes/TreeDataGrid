using System;
using System.ComponentModel;
using Avalonia.Controls;
using TreeDataGrid.Abstractions.Utils;
using TreeDataGrid.Controls.A.Experimental.Data;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal class ReflectionCheckBoxColumn : ColumnBase<object, bool?>, IReusableCellColumn<object>, IDisposable
    {
        private readonly bool _isThreeState;
        private readonly IDisposable? _accessorLifetime;

        public ReflectionCheckBoxColumn(
            object? header,
            Func<object, bool?> getter,
            Action<object, bool?>? setter,
            Func<object, object>[] links,
            GridLength width,
            CheckBoxColumnOptions<object> options,
            bool isThreeState,
            string? inferredSortMemberPath = null,
            IDisposable? accessorLifetime = null)
            : base(header, getter, CreateBinding(getter, setter, links), width, options, inferredSortMemberPath)
        {
            _isThreeState = isThreeState;
            _accessorLifetime = accessorLifetime;
        }

        public override ICell CreateCell(IRow<object> row)
        {
            return new CheckBoxCell(CreateBindingExpression(row.Model), Binding.Write is null, _isThreeState);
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

        bool IReusableCellColumn<object>.TryReuseCell(ICell cell, IRow<object> row)
        {
            return cell is CheckBoxCell checkBoxCell && checkBoxCell.TrySetSource(row.Model);
        }

        private static TypedBinding<object, bool?> CreateBinding(
            Func<object, bool?> getter,
            Action<object, bool?>? setter,
            Func<object, object>[] links)
        {
            return new TypedBinding<object, bool?>
            {
                Read = getter,
                Write = setter,
                Links = links,
            };
        }
    }
}
