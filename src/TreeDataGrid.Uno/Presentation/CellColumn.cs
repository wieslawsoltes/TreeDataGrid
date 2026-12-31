using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using TreeDataGrid.Abstractions.Models;
using BeginEditGestures = TreeDataGrid.Controls.Uno.Models.TreeDataGrid.BeginEditGestures;
using ICell = TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ICell;

namespace TreeDataGrid.Controls.Uno.Presentation;

public enum CellKind { Text, CheckBox, Template, Expander }

/// <summary>Immutable Uno text presentation, separate from framework-neutral column definitions.</summary>
public sealed record TextCellOptions
{
    public TextAlignment TextAlignment { get; init; } = TextAlignment.Left;
    public TextWrapping TextWrapping { get; init; } = TextWrapping.NoWrap;
    public TextTrimming TextTrimming { get; init; } = TextTrimming.CharacterEllipsis;
    public TextAlignment Alignment { get => TextAlignment; init => TextAlignment = value; }
    public TextWrapping Wrapping { get => TextWrapping; init => TextWrapping = value; }
    public TextTrimming Trimming { get => TextTrimming; init => TextTrimming = value; }
    public string StringFormat { get; init; } = "{0}";
    public CultureInfo Culture { get; init; } = CultureInfo.CurrentCulture;
    public bool IsTextSearchEnabled { get; init; }
}

/// <summary>A view-owned column over a shared Core definition.</summary>
public abstract partial class CellColumn : NotifyingBase, IDisposable
{
    private double _measuredWidth;
    internal bool HasWidthMeasurement { get; private set; }
    protected double MeasuredWidth => _measuredWidth;
    protected CellColumn(IColumn model) => Model = model;
    public IColumn Model { get; private set; }
    internal void AttachModel(IColumn model) => Model = model;
    /// <summary>
    /// Creates the view-owned column used when this column was added to a shared Core source.
    /// Each view receives its own layout state; the default reuses this instance.
    /// </summary>
    internal virtual CellColumn CreatePresentationCopy() => this;
    public virtual double MinimumWidth => 30;
    public virtual double MaximumWidth => double.PositiveInfinity;
    public virtual bool RequiresUnconstrainedWidthMeasurement => Model.Width.IsAuto;
    internal double AutoWidth => _measuredWidth;
    internal virtual void ResetWidthMeasurement()
    {
        _measuredWidth = 0;
        HasWidthMeasurement = false;
    }
    internal virtual bool RecordWidth(double width, int rowIndex = -1)
    {
        if (!double.IsFinite(width) || width < 0) return false;
        var changed = !HasWidthMeasurement || width > _measuredWidth;
        HasWidthMeasurement = true;
        _measuredWidth = Math.Max(_measuredWidth, width);
        return changed;
    }
    public virtual CellKind Kind => CellKind.Text;
    public virtual CellKind ContentKind => Kind;
    internal virtual CellColumn? InnerColumn => null;
    public virtual bool IsThreeState => false;
    public virtual bool? CanUserResize => null;
    public virtual bool? CanUserSort => null;
    /// <summary>Whether descending header activation restores the shared source's original order.</summary>
    public virtual bool AllowTriStateSorting => Model.AllowTriStateSorting;
    public virtual string? SortMemberPath { get => Model.SortMemberPath; set => Model.SortMemberPath = value; }
    public virtual bool IsVisible { get => Model.IsVisible; set => Model.IsVisible = value; }
    private DataTemplate? _headerTemplate;
    private string? _automationId;
    private Style? _cellStyle;
    public Microsoft.UI.Xaml.Controls.DataTemplateSelector? HeaderTemplateSelector { get; init; }
    public virtual DataTemplate? HeaderTemplate { get => _headerTemplate; set => RaiseAndSetIfChanged(ref _headerTemplate, value); }
    public virtual string? AutomationId { get => _automationId; set => RaiseAndSetIfChanged(ref _automationId, value); }
    public virtual Style? CellStyle { get => _cellStyle; set => RaiseAndSetIfChanged(ref _cellStyle, value); }
    internal virtual bool HasCellEnabledState => (this as global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumnCellEnabledProvider)?.HasCellEnabledState == true;
    public BeginEditGestures BeginEditGestures { get; init; } = BeginEditGestures.Default;
    public BeginEditGestures EditGestures { get => BeginEditGestures; init => BeginEditGestures = value; }
    /// <summary>Optional model-to-text selector for template-column incremental search.</summary>
    public Func<object?, string?>? TextSearchValueSelector { get; init; }
    public virtual string? GetSearchText(object? model) => TextSearchValueSelector?.Invoke(model);
    public virtual bool IsTextSearchEnabled => TextSearchValueSelector is not null;
    public virtual string FormatValue(object? value) => TextOptions is { StringFormat: { } format } options
        ? CellTextFormatting.Format(options.Culture, format, value) : value?.ToString() ?? string.Empty;
    public virtual TextCellOptions? TextOptions => null;
    public virtual DataTemplate? GetCellTemplate(Microsoft.UI.Xaml.Controls.Control anchor) => null;
    public virtual DataTemplate? GetCellEditingTemplate(Microsoft.UI.Xaml.Controls.Control anchor) => null;
    public abstract CellValue CreateCell(IRow row);
    internal virtual ICell CreateCellModel(IRow row)
    {
        var cell = CreateCell(row);
        try { ConfigureCell(cell); return cell; }
        catch { cell.Dispose(); throw; }
    }
    internal virtual bool SupportsRetainedCellReuse => false;
    internal virtual bool TryReuseCell(CellValue value, IRow row) => value.TryRetarget(row);
    internal virtual void ConfigureCell(CellValue value) => value.Kind = Kind;
    public virtual void Dispose() { }
}

/// <summary>A realized view value. The Core source never owns this object.</summary>
public abstract class CellValue : NotifyingBase, ICell, IDisposable
{
    /// <summary>The native presentation kind assigned by the owning view column.</summary>
    public CellKind Kind { get; internal set; }
    public virtual CellKind ContentKind => Kind;
    public virtual ICell PresentationModel => this;
    public virtual bool CanWrite => CanEdit;
    public virtual bool? IsThreeState => null;
    public virtual object? EditTarget => null;
    public virtual DataTemplate? GetCellTemplate(Microsoft.UI.Xaml.Controls.Control anchor) => null;
    public virtual DataTemplate? GetCellEditingTemplate(Microsoft.UI.Xaml.Controls.Control anchor) => null;
    public abstract object? Value { get; }
    public abstract bool CanEdit { get; }
    public virtual string? DisplayText => null;
    public virtual TextCellOptions? TextOptions => null;
    public virtual BeginEditGestures EditGestures { get; internal set; } = BeginEditGestures.Default;
    public virtual Exception? Error => null;
    public abstract void Write(object? value);
    public virtual void Dispose() { }
    internal virtual bool TryRetarget(IRow row) => false;
    internal virtual bool TrySuspend() => false;
}

public partial class ValueCellColumn<TModel, TValue> : CellColumn, ICellColumn<TModel>,
    global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumnCellEnabledProvider where TModel : class
{
    private readonly ValueColumn<TModel, TValue> _column;
    private readonly ColumnOptions<TModel> _options;
    private readonly CellKind _kind;
    public ValueCellColumn(ValueColumn<TModel, TValue> column, CellKind kind, TextCellOptions? textOptions = null,
        ColumnOptions<TModel>? viewOptions = null) : base(column)
    {
        _options = viewOptions ?? column.Options;
        if (_options.MinWidth.IsStar || _options.MaxWidth?.IsStar == true)
            throw new ArgumentException("Column minimum and maximum widths must use pixels or Auto.", nameof(column));
        _column = column;
        _kind = kind;
        TextOptions = textOptions;
        // As Avalonia's ColumnBase, compile the value getter when the column is created, so
        // the first realization of the column (for example while scrolling horizontally)
        // does not compile an expression tree.
        GC.KeepAlive(column.Getter);
    }
    public override TextCellOptions? TextOptions { get; }
    public override CellKind Kind => _kind;
    public override bool? CanUserResize => _options.CanUserResizeColumn;
    public override bool? CanUserSort => _options.CanUserSortColumn;
    public override bool AllowTriStateSorting => _options.AllowTriStateSorting || _column.AllowTriStateSorting;
    public override string? SortMemberPath
    {
        get => _options.SortMemberPath ?? _column.SortMemberPath;
        set
        {
            _options.SortMemberPath = value;
            _column.SortMemberPath = value;
            RaisePropertyChanged();
        }
    }
    public override DataTemplate? HeaderTemplate
    {
        get => (_options as global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ColumnOptions<TModel>)?.HeaderTemplate ?? base.HeaderTemplate;
        set
        {
            if (_options is global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ColumnOptions<TModel> uiOptions)
            {
                uiOptions.HeaderTemplate = value;
                RaisePropertyChanged();
            }
            else base.HeaderTemplate = value;
        }
    }
    public override string? AutomationId
    {
        get => (_options as global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ColumnOptions<TModel>)?.AutomationId ?? base.AutomationId;
        set
        {
            if (_options is global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ColumnOptions<TModel> uiOptions)
            {
                uiOptions.AutomationId = value;
                RaisePropertyChanged();
            }
            else base.AutomationId = value;
        }
    }
    public override Style? CellStyle
    {
        get => (_options as global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ColumnOptions<TModel>)?.CellStyle ?? base.CellStyle;
        set
        {
            if (_options is global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ColumnOptions<TModel> uiOptions)
            {
                uiOptions.CellStyle = value;
                RaisePropertyChanged();
            }
            else base.CellStyle = value;
        }
    }
    internal override bool HasCellEnabledState =>
        _options.IsEnabledSelector is not null ||
        _column.Options.IsEnabledSelector is not null ||
        (_options as global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ColumnOptions<TModel>)?.IsEnabledBinding is not null;
    bool global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumnCellEnabledProvider.HasCellEnabledState => HasCellEnabledState;
    bool global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumnCellEnabledProvider.HasCellEnabledSelector =>
        _options.IsEnabledSelector is not null || _column.Options.IsEnabledSelector is not null;
    Microsoft.UI.Xaml.Data.Binding? global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumnCellEnabledProvider.CellEnabledBinding =>
        (_options as global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ColumnOptions<TModel>)?.IsEnabledBinding;
    bool global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumnCellEnabledProvider.EvaluateCellEnabled(object? rowModel)
    {
        var selector = _options.IsEnabledSelector ?? _column.Options.IsEnabledSelector;
        return selector is null || rowModel is not TModel model || selector(model);
    }
    public override bool IsThreeState => _column is CheckBoxColumn<TModel> check && check.IsThreeState;
    public override double MinimumWidth => _options.MinWidth.IsAuto ? MeasuredWidth : _options.MinWidth.Value;
    public override double MaximumWidth => _options.MaxWidth is { } maximum ? maximum.IsAuto ? MeasuredWidth : maximum.Value : double.PositiveInfinity;
    public override bool RequiresUnconstrainedWidthMeasurement => base.RequiresUnconstrainedWidthMeasurement ||
        _options.MinWidth.IsAuto || _options.MaxWidth?.IsAuto == true;
    internal override bool RecordWidth(double width, int rowIndex = -1)
    {
        if (!double.IsFinite(width) || width < 0) return false;
        if (!_options.MinWidth.IsAuto) width = Math.Max(width, _options.MinWidth.Value);
        if (_options.MaxWidth is { IsAuto: false } maximum) width = Math.Min(width, maximum.Value);
        return base.RecordWidth(width, rowIndex);
    }
    public override bool IsTextSearchEnabled => base.IsTextSearchEnabled || TextOptions?.IsTextSearchEnabled == true;
    public override string? GetSearchText(object? model) => TextSearchValueSelector is not null
        ? base.GetSearchText(model) : model is TModel typed ? FormatValue(_column.GetValue(typed)) : null;
    public override CellValue CreateCell(IRow row)
    {
        var binding = CaptureBindingSnapshot();
        CellValue cell = Kind == CellKind.Text
            ? new TextBoundCell<TModel, TValue>(_column, row, TextOptions, binding)
            : new BoundCell<TModel, TValue>(_column, row, canPool: true, TextOptions?.Culture, binding);
        cell.EditGestures = Kind == CellKind.CheckBox ? BeginEditGestures.None : EditGestures;
        cell.Kind = Kind;
        return cell;
    }
    ICell ICellColumn<TModel>.CreateCell(IRow<TModel> row) => CreateCell(row);
    public bool TryReuseCell(ICell cell, IRow<TModel> row) => cell is BoundCell<TModel, TValue> bound &&
        bound.UsesColumn(_column) && bound.TryRetarget(row);
}

internal sealed class TextBoundCell<TModel, TValue> : BoundCell<TModel, TValue>, global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ITextCell where TModel : class
{
    private readonly TextCellOptions? _options;
    public override TextCellOptions? TextOptions => _options;
    public TextBoundCell(ValueColumn<TModel, TValue> column, IRow row, TextCellOptions? options,
        ColumnBindingSnapshot<TModel, TValue>? bindingSnapshot = null)
        : base(column, row, canPool: true, options?.Culture, bindingSnapshot) => _options = options;
    public string? Text
    {
        // Null format follows the scalar/reference contract, including null
        // values and parameterless ToString. Reading a copy avoids an object box.
        get => _options is { StringFormat: { } format } options
            ? CellTextFormatting.Format(options.Culture, format, TypedValue) : TypedValue?.ToString();
        set => Write(value);
    }
    public TextTrimming TextTrimming => _options?.TextTrimming ?? TextTrimming.CharacterEllipsis;
    public TextWrapping TextWrapping => _options?.TextWrapping ?? TextWrapping.NoWrap;
    public TextAlignment TextAlignment => _options?.TextAlignment ?? TextAlignment.Left;
}

internal sealed class ExpanderCellColumn<TModel> : CellColumn where TModel : class
{
    private readonly HierarchicalExpanderColumn<TModel> _model;
    private readonly CellColumn _inner;
    private bool _disposed;
    public ExpanderCellColumn(HierarchicalExpanderColumn<TModel> model, CellColumn inner) : base(model)
    {
        _model = model;
        _inner = inner;
        HeaderTemplate = inner.HeaderTemplate;
        HeaderTemplateSelector = inner.HeaderTemplateSelector;
        EditGestures = inner.EditGestures;
    }
    public override CellKind Kind => CellKind.Expander;
    public override object? Header { get => _inner.Header; set => _inner.Header = value; }
    public override CellKind ContentKind => _inner.ContentKind;
    public override bool IsThreeState => _inner.IsThreeState;
    public override bool? CanUserResize => _inner.CanUserResize;
    public override bool? CanUserSort => _inner.CanUserSort;
    public override bool AllowTriStateSorting => _inner.AllowTriStateSorting;
    public override string? SortMemberPath { get => _inner.SortMemberPath; set => _inner.SortMemberPath = value; }
    public override DataTemplate? HeaderTemplate { get => _inner.HeaderTemplate ?? base.HeaderTemplate; set => _inner.HeaderTemplate = value; }
    public override string? AutomationId { get => _inner.AutomationId ?? base.AutomationId; set => _inner.AutomationId = value; }
    public override Style? CellStyle { get => _inner.CellStyle ?? base.CellStyle; set => _inner.CellStyle = value; }
    public override TextCellOptions? TextOptions => _inner.TextOptions;
    public override bool IsTextSearchEnabled => _inner.IsTextSearchEnabled;
    public override string? GetSearchText(object? model) => _inner.GetSearchText(model);
    public override string FormatValue(object? value) => _inner.FormatValue(value);
    public override DataTemplate? GetCellTemplate(Microsoft.UI.Xaml.Controls.Control anchor) => _inner.GetCellTemplate(anchor);
    public override DataTemplate? GetCellEditingTemplate(Microsoft.UI.Xaml.Controls.Control anchor) => _inner.GetCellEditingTemplate(anchor);
    public CellColumn Inner => _inner;
    internal override CellColumn InnerColumn => _inner;
    public override double MinimumWidth => _inner.MinimumWidth;
    public override double MaximumWidth => _inner.MaximumWidth;
    public override bool RequiresUnconstrainedWidthMeasurement => _inner.RequiresUnconstrainedWidthMeasurement;
    internal override bool RecordWidth(double width, int rowIndex = -1) => _inner.RecordWidth(width, rowIndex) | base.RecordWidth(width, rowIndex);
    internal override void ResetWidthMeasurement() { _inner.ResetWidthMeasurement(); base.ResetWidthMeasurement(); }
    internal override bool SetActualWidth(double width) => _inner.SetActualWidth(width) | base.SetActualWidth(width);
    internal override void ModelChanged(PropertyChangedEventArgs e) { _inner.ModelChanged(e); base.ModelChanged(e); }
    public override CellValue CreateCell(IRow row)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var expanderRow = (IExpanderRow<TModel>)row;
        var inner = _inner.CreateCell(row);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _inner.ConfigureCell(inner);
            ObjectDisposedException.ThrowIf(_disposed, this);
        }
        catch (Exception error)
        {
            try { inner.Dispose(); }
            catch (Exception cleanup) { throw new AggregateException(error, cleanup); }
            throw;
        }
        // Ownership transfers at construction. The expander releases the inner
        // value even if installing a subscription or reading metadata fails.
        return new ExpanderCellValue<TModel>(_model, inner, expanderRow);
    }
    public override void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _inner.Dispose();
    }
}

public abstract class ExpanderCellValue : CellValue, global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IExpanderCell
{
    public abstract CellValue Inner { get; }
    internal virtual bool HasContent => true;
    public virtual object? Content => Inner;
    public abstract IRow Row { get; }
    public override CellKind ContentKind => Inner.ContentKind;
    public override bool CanWrite => Inner.CanWrite;
    public override bool? IsThreeState => Inner.IsThreeState;
    public override object? EditTarget => Inner.EditTarget;
    public abstract bool IsExpanded { get; set; }
    public abstract bool ShowExpander { get; }
}