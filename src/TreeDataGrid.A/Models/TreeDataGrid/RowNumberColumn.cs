using System;
using System.ComponentModel;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Media;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal interface IRowNumberCell : ITextCell
    {
        int StartIndex { get; }
        string? StringFormat { get; }
        CultureInfo Culture { get; }
        string FormatRowIndex(int rowIndex);
    }

    internal sealed class RowNumberCell : IRowNumberCell
    {
        public RowNumberCell(
            int startIndex,
            string? stringFormat,
            CultureInfo culture,
            TextAlignment textAlignment,
            TextTrimming textTrimming,
            TextWrapping textWrapping)
        {
            StartIndex = startIndex;
            StringFormat = stringFormat;
            Culture = culture;
            TextAlignment = textAlignment;
            TextTrimming = textTrimming;
            TextWrapping = textWrapping;
        }

        public int StartIndex { get; }
        public string? StringFormat { get; }
        public CultureInfo Culture { get; }
        public bool CanEdit => false;
        public BeginEditGestures EditGestures => BeginEditGestures.None;
        public TextTrimming TextTrimming { get; }
        public TextWrapping TextWrapping { get; }
        public TextAlignment TextAlignment { get; }
        public string? Text
        {
            get => null;
            set { }
        }
        public object? Value => Text;

        public string FormatRowIndex(int rowIndex)
        {
            if (rowIndex < 0)
                return string.Empty;

            var number = rowIndex + StartIndex;
            if (string.IsNullOrEmpty(StringFormat) || StringFormat == "{0}")
                return number.ToString(Culture);

            return string.Format(Culture, StringFormat, number);
        }
    }

    /// <summary>
    /// A lightweight column that displays live-updating row numbers directly from the realized row index
    /// without visual-tree traversal or <see cref="Avalonia.LogicalTree.IChildIndexProvider"/> subscriptions.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    public class RowNumberColumn<TModel> : ColumnBase<TModel>, IReusableCellColumn<TModel>
        where TModel : class
    {
        private readonly RowNumberCell _sharedCell;

        public RowNumberColumn(
            object? header = null,
            GridLength? width = null,
            TextColumnOptions<TModel>? options = null,
            int startIndex = 1)
            : base(header ?? "#", width ?? GridLength.Auto, options ?? new TextColumnOptions<TModel>
            {
                CanUserSortColumn = false,
                TextAlignment = TextAlignment.Right,
            })
        {
            StartIndex = startIndex;
            var textOptions = Options;
            _sharedCell = new RowNumberCell(
                startIndex,
                textOptions.StringFormat,
                textOptions.Culture,
                textOptions.TextAlignment,
                textOptions.TextTrimming,
                textOptions.TextWrapping);
        }

        public int StartIndex { get; }
        public new TextColumnOptions<TModel> Options => (TextColumnOptions<TModel>)base.Options;

        public override ICell CreateCell(IRow<TModel> row) => _sharedCell;

        public override Comparison<TModel?>? GetComparison(ListSortDirection direction) => null;

        bool IReusableCellColumn<TModel>.TryReuseCell(ICell cell, IRow<TModel> row) =>
            ReferenceEquals(cell, _sharedCell);
    }
}
