using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq.Expressions;
using Avalonia.Controls;
using TreeDataGrid.Controls.A.Experimental.Data;
using TreeDataGrid.Controls.A.Experimental.Data.Core;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>
    /// Base class for columns which select cell values from a model.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    /// <typeparam name="TValue">The value type.</typeparam>
    public abstract class ColumnBase<TModel, TValue> : ColumnBase<TModel>
        where TModel : class
    {
        private readonly Comparison<TModel?>? _defaultSortAscending;
        private readonly Comparison<TModel?>? _defaultSortDescending;
        private readonly string? _inferredSortMemberPath;

        /// <summary>
        /// Initializes a new instance of the <see cref="ColumnBase{TModel, TValue}"/> class.
        /// </summary>
        /// <param name="header">The column header.</param>
        /// <param name="getter">
        /// An expression which given a row model, returns a cell value for the column.
        /// </param>
        /// <param name="setter">
        /// A method which given a row model and a cell value, writes the cell value to the
        /// row model. If null, the column will be read-only.
        /// </param>
        /// <param name="width">
        /// The column width. If null defaults to <see cref="GridLength.Auto"/>.
        /// </param>
        /// <param name="options">Additional column options.</param>
        public ColumnBase(
            object? header,
            Expression<Func<TModel, TValue?>> getter,
            Action<TModel, TValue?>? setter,
            GridLength? width,
            ColumnOptions<TModel> options)
            : base(header, width, options)
        {
            ValueSelector = getter.Compile(preferInterpretation: true);
            Binding = setter is null ? 
                TypedBinding<TModel>.OneWay(getter) :
                TypedBinding<TModel>.TwoWay(getter, setter);
            _defaultSortAscending = DefaultSortAscending;
            _defaultSortDescending = DefaultSortDescending;
            _inferredSortMemberPath = TryExtractPropertyPath(getter);
        }


        /// <summary>
        /// Initializes a new instance of the <see cref="ColumnBase{TModel, TValue}"/> class.
        /// </summary>
        /// <param name="header">The column header.</param>
        /// <param name="valueSelector">
        /// the function which selects the column value from the model..
        /// </param>
        /// <param name="binding">
        /// a binding which selects the column value from the model.
        /// </param>
        /// <param name="width">
        /// The column width. If null defaults to <see cref="GridLength.Auto"/>.
        /// </param>
        /// <param name="options">Additional column options.</param>
        public ColumnBase(
            object? header,
            Func<TModel, TValue?> valueSelector,
            TypedBinding<TModel, TValue?> binding,
            GridLength? width,
            ColumnOptions<TModel>? options)
            : this(header, valueSelector, binding, width, options, null)
        {
        }

        internal ColumnBase(
            object? header,
            Func<TModel, TValue?> valueSelector,
            TypedBinding<TModel, TValue?> binding,
            GridLength? width,
            ColumnOptions<TModel>? options,
            string? inferredSortMemberPath)
            : base(header, width, options ?? new())
        {
            ValueSelector = valueSelector;
            Binding = binding;
            _defaultSortAscending = DefaultSortAscending;
            _defaultSortDescending = DefaultSortDescending;
            _inferredSortMemberPath = string.IsNullOrWhiteSpace(inferredSortMemberPath) ? null : inferredSortMemberPath;
        }

        protected string? InferredSortMemberPath => _inferredSortMemberPath;

        public override string? SortMemberPath
        {
            get => Options.SortMemberPath ?? _inferredSortMemberPath;
            set => base.SortMemberPath = value;
        }

        internal static string? TryExtractPropertyPath(LambdaExpression expression)
        {
            var current = expression.Body;
            while (current is UnaryExpression unary &&
                (unary.NodeType == ExpressionType.Convert || unary.NodeType == ExpressionType.ConvertChecked))
            {
                current = unary.Operand;
            }

            if (current is not MemberExpression firstMember)
                return null;

            var parent = firstMember.Expression;
            while (parent is UnaryExpression parentUnary &&
                (parentUnary.NodeType == ExpressionType.Convert || parentUnary.NodeType == ExpressionType.ConvertChecked))
            {
                parent = parentUnary.Operand;
            }

            if (parent == expression.Parameters[0])
                return firstMember.Member.Name;

            var parts = new List<string> { firstMember.Member.Name };
            current = parent;
            while (current is MemberExpression m)
            {
                parts.Add(m.Member.Name);
                current = m.Expression;
                while (current is UnaryExpression u &&
                    (u.NodeType == ExpressionType.Convert || u.NodeType == ExpressionType.ConvertChecked))
                {
                    current = u.Operand;
                }
            }

            if (current != expression.Parameters[0])
                return null;

            parts.Reverse();
            return string.Join(".", parts);
        }

        /// <summary>
        /// Gets the function which selects the column value from the model.
        /// </summary>
        public Func<TModel, TValue?> ValueSelector { get; }

        /// <summary>
        /// Gets a binding which selects the column value from the model.
        /// </summary>
        public TypedBinding<TModel, TValue?> Binding { get; }

        public override Comparison<TModel?>? GetComparison(ListSortDirection direction)
        {
            if (Options.CanUserSortColumn == false)
                return null;

            var custom = direction switch
            {
                ListSortDirection.Ascending => Options.CompareAscending,
                ListSortDirection.Descending => Options.CompareDescending,
                _ => null,
            };
            if (custom is not null)
                return custom;

            if (!string.IsNullOrWhiteSpace(Options.SortMemberPath) &&
                (direction == ListSortDirection.Ascending || direction == ListSortDirection.Descending))
                return global::TreeDataGrid.Abstractions.Utils.PropertyPathComparer.Create<TModel>(Options.SortMemberPath!, direction);

            return direction switch
            {
                ListSortDirection.Ascending => _defaultSortAscending,
                ListSortDirection.Descending => _defaultSortDescending,
                _ => null,
            };
        }

        protected TypedBindingExpression<TModel, TValue?> CreateBindingExpression(TModel model)
        {
            return Binding.InstanceForCell(model);
        }

        private int DefaultSortAscending(TModel? x, TModel? y)
        {
            if (x is null || y is null)
                return Comparer<TModel>.Default.Compare(x, y);
            var a = ValueSelector(x);
            var b = ValueSelector(y);
            return Comparer<TValue>.Default.Compare(a, b);
        }

        private int DefaultSortDescending(TModel? x, TModel? y)
        {
            if (x is null || y is null)
                return -Comparer<TModel>.Default.Compare(x, y);
            var a = ValueSelector(x);
            var b = ValueSelector(y);
            return Comparer<TValue>.Default.Compare(b, a);
        }
    }
}
