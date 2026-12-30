using System;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TreeDataGrid.Controls.Uno.Presentation;

namespace TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

public class TemplateColumn<TModel> : ValueCellColumn<TModel, TModel>, ITextSearchableColumn<TModel> where TModel : class
{
    private DataTemplate? _display;
    private DataTemplate? _editing;
    private readonly object? _displayKey;
    private readonly object? _editingKey;
    public TemplateColumn(object? header, DataTemplate cellTemplate, DataTemplate? cellEditingTemplate = null,
        GridLength? width = null, TemplateColumnOptions<TModel>? options = null)
        : this(header, width, options ?? new())
    {
        _display = cellTemplate ?? throw new ArgumentNullException(nameof(cellTemplate));
        _editing = cellEditingTemplate;
    }
    public TemplateColumn(object? header, object cellTemplateResourceKey, object? cellEditingTemplateResourceKey = null,
        GridLength? width = null, TemplateColumnOptions<TModel>? options = null)
        : this(header, width, options ?? new())
    {
        _displayKey = cellTemplateResourceKey ?? throw new ArgumentNullException(nameof(cellTemplateResourceKey));
        _editingKey = cellEditingTemplateResourceKey;
    }
    private TemplateColumn(object? header, GridLength? width, TemplateColumnOptions<TModel> options)
        : this(new global::TreeDataGrid.Abstractions.Models.TemplateColumn<TModel>(header, "Uno.Template", ColumnOptions<TModel>.ToCore(width), options), options)
    {
    }
    public TemplateColumn(global::TreeDataGrid.Abstractions.Models.TemplateColumn<TModel> column, DataTemplate cellTemplate,
        DataTemplate? cellEditingTemplate = null, TemplateColumnOptions<TModel>? options = null)
        : this(column, options ?? ColumnOptions<TModel>.CopyCore(column.Options, new TemplateColumnOptions<TModel>()))
    {
        _display = cellTemplate ?? throw new ArgumentNullException(nameof(cellTemplate));
        _editing = cellEditingTemplate;
    }
    public TemplateColumn(global::TreeDataGrid.Abstractions.Models.TemplateColumn<TModel> column, object cellTemplateResourceKey,
        object? cellEditingTemplateResourceKey = null, TemplateColumnOptions<TModel>? options = null)
        : this(column, options ?? ColumnOptions<TModel>.CopyCore(column.Options, new TemplateColumnOptions<TModel>()))
    {
        _displayKey = cellTemplateResourceKey ?? throw new ArgumentNullException(nameof(cellTemplateResourceKey));
        _editingKey = cellEditingTemplateResourceKey;
    }
    private readonly global::TreeDataGrid.Abstractions.Models.TemplateColumn<TModel> _definition;
    private TemplateColumn(global::TreeDataGrid.Abstractions.Models.TemplateColumn<TModel> column, TemplateColumnOptions<TModel> options)
        : base(column, CellKind.Template, viewOptions: options)
    {
        _definition = column;
        Options = options;
        Header = column.Header;
        BeginEditGestures = options.BeginEditGestures;
    }
    public TemplateColumnOptions<TModel> Options { get; }
    internal override CellColumn CreatePresentationCopy() => _displayKey is not null
        ? new TemplateColumn<TModel>(_definition, _displayKey, _editingKey, Options)
        : new TemplateColumn<TModel>(_definition, _display!, _editing, Options);

    /// <summary>Creates a native cell over the caller's actual shared Core row.</summary>
    /// <remarks>Preserves the existing typed virtual slot and disposable CellValue result.</remarks>
    public override CellValue CreateCell(global::TreeDataGrid.Abstractions.Models.IRow<TModel> row) => base.CreateCell(row);

    /// <summary>Retargets a compatible template cell using its existing binding owner.</summary>
    public new bool TryReuseCell(ICell cell, global::TreeDataGrid.Abstractions.Models.IRow<TModel> row) =>
        base.TryReuseCell(cell, row);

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
        {
            return global::TreeDataGrid.Abstractions.Utils.PropertyPathComparer.Create<TModel>(Options.SortMemberPath!, direction);
        }
        return null;
    }
    public override bool IsTextSearchEnabled => Options.IsTextSearchEnabled;
    public override string? GetSearchText(object? model) => model is TModel typed ? Options.TextSearchValueSelector?.Invoke(typed) : null;
    public override DataTemplate GetCellTemplate(Control anchor) => _display ??= FindTemplate(anchor, _displayKey!);
    public override DataTemplate? GetCellEditingTemplate(Control anchor) =>
        _editing ?? (_editingKey is null ? null : _editing = FindTemplate(anchor, _editingKey));
    private DataTemplate FindTemplate(Control anchor, object key)
    {
        for (DependencyObject? current = anchor; current is not null; current = VisualTreeHelper.GetParent(current))
            if (current is FrameworkElement element && element.Resources.TryGetValue(key, out var resource))
                return resource as DataTemplate ?? throw new InvalidOperationException($"Resource '{key}' for column '{Header}' is not a DataTemplate.");
        if (Application.Current?.Resources.TryGetValue(key, out var applicationResource) == true)
            return applicationResource as DataTemplate ?? throw new InvalidOperationException($"Resource '{key}' for column '{Header}' is not a DataTemplate.");
        throw new KeyNotFoundException($"No data template resource with key '{key}' was found for column '{Header}'.");
    }
    string? ITextSearchableColumn<TModel>.SelectValue(TModel model) => GetSearchText(model);
}
