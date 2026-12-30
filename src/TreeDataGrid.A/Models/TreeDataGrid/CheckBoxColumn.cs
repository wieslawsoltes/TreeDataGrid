using System;
using System.Linq.Expressions;
using Avalonia;
using Avalonia.Controls;
using TreeDataGrid.Controls.A.Experimental.Data;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>
    /// A column in an <see cref="ITreeDataGridSource"/> which displays a check box.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    public class CheckBoxColumn<TModel> : ColumnBase<TModel, bool?>, IReusableCellColumn<TModel>, global::TreeDataGrid.Controls.A.Presentation.ICellColumn<TModel>
        where TModel : class
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CheckBoxColumn{TModel}"/> class.
        /// </summary>
        /// <param name="header">The column header.</param>
        /// <param name="getter">
        /// An expression which given a row model, returns a boolean cell value for the column.
        /// </param>
        /// <param name="setter">
        /// A method which given a row model and a cell value, writes the cell value to the
        /// row model. If not supplied then the column will be read-only.
        /// </param>
        /// <param name="width">
        /// The column width. If null defaults to <see cref="GridLength.Auto"/>.
        /// </param>
        /// <param name="options">Additional column options.</param>
        public CheckBoxColumn(
            object? header,
            Expression<Func<TModel, bool>> getter,
            Action<TModel, bool>? setter = null,
            GridLength? width = null,
            CheckBoxColumnOptions<TModel>? options = null)
            : base(header, ToNullable(getter), ToNullable(getter, setter), width, options, TryExtractPropertyPath(getter))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CheckBoxColumn{TModel}"/> class that
        /// displays a three-state check box.
        /// </summary>
        /// <param name="header">The column header.</param>
        /// <param name="getter">
        /// An expression which given a row model, returns a nullable boolean cell value for the
        /// column.
        /// </param>
        /// <param name="setter">
        /// A method which given a row model and a cell value, writes the cell value to the
        /// row model. If not supplied then the column will be read-only.
        /// </param>
        /// <param name="width">
        /// The column width. If null defaults to <see cref="GridLength.Auto"/>.
        /// </param>
        /// <param name="options">Additional column options.</param>
        public CheckBoxColumn(
            object? header,
            Expression<Func<TModel, bool?>> getter,
            Action<TModel, bool?>? setter = null,
            GridLength? width = null,
            CheckBoxColumnOptions<TModel>? options = null)
            : base(header, getter, setter, width, options ?? new())
        {
            IsThreeState = true;
        }

        internal CheckBoxColumn(global::TreeDataGrid.Abstractions.Models.CheckBoxColumn<TModel> column, CheckBoxColumnOptions<TModel> options)
            : base(column.Header, column.GetValue, global::TreeDataGrid.Controls.A.Presentation.CellBinding.Create(column),
                new GridLength(column.Width.Value, (GridUnitType)column.Width.GridUnitType), options)
        { IsThreeState = column.IsThreeState; }

        public bool IsThreeState { get; }

        public override ICell CreateCell(IRow<TModel> row)
        {
            return new CheckBoxCell(CreateBindingExpression(row.Model), Binding.Write is null, IsThreeState);
        }
        public ICell CreateCell(global::TreeDataGrid.Abstractions.Models.IRow<TModel> row)
        {
            return new CheckBoxCell(CreateBindingExpression(row.Model), Binding.Write is null, IsThreeState);
        }
        public bool TryReuseCell(ICell cell, global::TreeDataGrid.Abstractions.Models.IRow<TModel> row) => cell is CheckBoxCell typed && typed.TrySetSource(row.Model);


        bool IReusableCellColumn<TModel>.TryReuseCell(ICell cell, IRow<TModel> row)
        {
            return cell is CheckBoxCell checkBoxCell && checkBoxCell.TrySetSource(row.Model);
        }

        private static Func<TModel, bool?> ToNullable(Expression<Func<TModel, bool>> getter)
        {
            var c = getter.Compile(preferInterpretation: true);
            return x => c(x);
        }

        private static TypedBinding<TModel, bool?> ToNullable(
            Expression<Func<TModel, bool>> getter,
            Action<TModel, bool>? setter)
        {
            var g = Expression.Lambda<Func<TModel, bool?>>(
                Expression.Convert(getter.Body, typeof(bool?)),
                getter.Parameters);

            return setter is null ?
                TypedBinding<TModel>.OneWay(g) :
                TypedBinding<TModel>.TwoWay(g, (m, v) => setter(m, v ?? false));
        }
    }
}
