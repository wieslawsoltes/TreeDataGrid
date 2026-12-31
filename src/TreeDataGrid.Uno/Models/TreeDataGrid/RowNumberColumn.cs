using System;
using System.ComponentModel;
using System.Globalization;
using Microsoft.UI.Xaml;
using TreeDataGrid.Controls.Uno.Presentation;
using Core = global::TreeDataGrid.Abstractions.Models;

namespace TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

internal interface IRowNumberCell : ITextCell
{
    int StartIndex { get; }
    string? StringFormat { get; }
    CultureInfo Culture { get; }
    string FormatRowIndex(int rowIndex);
}

internal sealed class RowNumberCell : CellValue, IRowNumberCell
{
    private readonly TextCellOptions _options;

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
        _options = new TextCellOptions
        {
            StringFormat = stringFormat ?? "{0}",
            Culture = culture,
            TextAlignment = textAlignment,
            TextTrimming = textTrimming,
            TextWrapping = textWrapping,
            IsTextSearchEnabled = false,
        };
        Kind = CellKind.Text;
        EditGestures = BeginEditGestures.None;
    }

    public int StartIndex { get; }
    public string? StringFormat { get; }
    public CultureInfo Culture { get; }
    public override bool CanEdit => false;
    public override object? Value => null;
    public override TextCellOptions TextOptions => _options;
    public TextTrimming TextTrimming => _options.TextTrimming;
    public TextWrapping TextWrapping => _options.TextWrapping;
    public TextAlignment TextAlignment => _options.TextAlignment;
    public string? Text
    {
        get => null;
        set { }
    }

    public override void Write(object? value) { }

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

internal sealed class RowNumberCellColumn<TModel> : ValueCellColumn<TModel, string>
    where TModel : class
{
    private readonly RowNumberCell _sharedCell;
    private readonly TextColumnOptions<TModel> _textOptions;
    private readonly Core.ValueColumn<TModel, string> _definition;
    private readonly int _startIndex;

    public RowNumberCellColumn(Core.ValueColumn<TModel, string> column, TextColumnOptions<TModel> options, int startIndex)
        : base(column, CellKind.Text, options.Snapshot(), options)
    {
        _definition = column;
        _textOptions = options;
        _startIndex = startIndex;
        _sharedCell = new RowNumberCell(
            startIndex,
            options.StringFormat,
            options.Culture,
            options.TextAlignment,
            options.TextTrimming,
            options.TextWrapping);
    }

    public override CellValue CreateCell(Core.IRow row) => _sharedCell;
    internal override bool SupportsRetainedCellReuse => true;
    internal override bool TryReuseCell(CellValue value, Core.IRow row) => ReferenceEquals(value, _sharedCell);
    public override Comparison<TModel?>? GetComparison(ListSortDirection direction) => null;
    internal override CellColumn CreatePresentationCopy() =>
        new RowNumberCellColumn<TModel>(_definition, _textOptions, _startIndex);
}

/// <summary>
/// A lightweight column that displays live-updating row numbers directly from the realized row index.
/// </summary>
public class RowNumberColumn<TModel> : ColumnBase<TModel>
    where TModel : class
{
    private readonly RowNumberCell _sharedCell;
    private readonly TextColumnOptions<TModel> _textOptions;

    public RowNumberColumn(
        object? header = null,
        GridLength? width = null,
        TextColumnOptions<TModel>? options = null,
        int startIndex = 1)
        : base(header ?? "#", width ?? GridLength.Auto, NormalizeOptions(options, out var normalized))
    {
        StartIndex = startIndex;
        _textOptions = normalized;
        _sharedCell = new RowNumberCell(
            startIndex,
            normalized.StringFormat,
            normalized.Culture,
            normalized.TextAlignment,
            normalized.TextTrimming,
            normalized.TextWrapping);
    }

    public int StartIndex { get; }
    public new TextColumnOptions<TModel> Options => _textOptions;
    internal TextCellOptions TextOptions => _sharedCell.TextOptions;

    public override ICell CreateCell(Core.IRow<TModel> row) => _sharedCell;

    public override Comparison<TModel?>? GetComparison(ListSortDirection direction) => null;

    private static TextColumnOptions<TModel> NormalizeOptions(TextColumnOptions<TModel>? options, out TextColumnOptions<TModel> normalized)
    {
        normalized = options ?? new TextColumnOptions<TModel>
        {
            CanUserSortColumn = false,
            TextAlignment = TextAlignment.Right,
        };
        normalized.CanUserSortColumn ??= false;
        return normalized;
    }
}
