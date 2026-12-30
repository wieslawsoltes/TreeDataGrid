using System;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using TreeDataGrid.Controls.Uno.Presentation;

namespace TreeDataGrid.Controls.Uno;

using Core = global::TreeDataGrid.Abstractions.Models;

public abstract class TreeDataGridColumn : ColumnCreateOptions
{
    private object? _header;
    private bool _headerSet;
    private bool _widthSet;
    private bool _isVisibleSet;
    private bool _canUserResizeSet;
    private bool _canUserSortSet;
    private bool _allowTriStateSortingSet;
    private bool _minWidthSet;
    private bool _maxWidthSet;
    private bool _beginEditGesturesSet;
    private bool _sortMemberPathSet;
    private bool _headerTemplateSet;
    private bool _automationIdSet;
    private bool _cellStyleSet;

    internal event EventHandler<string>? MetadataChanged;

    public object? Header
    {
        get => _header;
        set
        {
            _headerSet = true;
            if (!Equals(_header, value))
            {
                _header = value;
                RaiseMetadataChanged(nameof(Header));
            }
        }
    }

    /// <summary>Gets or sets the requested width in the existing shared policy store.</summary>
    public new GridLength Width
    {
        get => base.Width;
        set
        {
            _widthSet = true;
            if (base.Width != value)
            {
                base.Width = value;
                RaiseMetadataChanged(nameof(Width));
            }
        }
    }

    /// <summary>Gets or sets the minimum width without introducing a second layout policy.</summary>
    public new GridLength MinWidth
    {
        get => base.MinWidth;
        set
        {
            _minWidthSet = true;
            if (base.MinWidth != value)
            {
                base.MinWidth = value;
                RaiseMetadataChanged(nameof(MinWidth));
            }
        }
    }

    /// <summary>Gets or sets the optional maximum width in the existing policy store.</summary>
    public new GridLength? MaxWidth
    {
        get => base.MaxWidth;
        set
        {
            _maxWidthSet = true;
            if (base.MaxWidth != value)
            {
                base.MaxWidth = value;
                RaiseMetadataChanged(nameof(MaxWidth));
            }
        }
    }

    // Declare the native definition's portable policies on the same owner as
    // the reference API. ColumnCreateOptions still owns the one policy store;
    // base-typed configuration and XAML/derived-definition access cannot diverge.
    /// <summary>Gets or sets the nullable per-column resize policy.</summary>
    public new bool? CanUserResize
    {
        get => base.CanUserResize;
        set
        {
            _canUserResizeSet = true;
            if (base.CanUserResize != value)
            {
                base.CanUserResize = value;
                RaiseMetadataChanged(nameof(CanUserResize));
            }
        }
    }

    /// <summary>Gets or sets the nullable per-column sorting policy.</summary>
    public new bool? CanUserSortColumn
    {
        get => base.CanUserSortColumn;
        set
        {
            _canUserSortSet = true;
            if (base.CanUserSortColumn != value)
            {
                base.CanUserSortColumn = value;
                RaiseMetadataChanged(nameof(CanUserSortColumn));
            }
        }
    }

    /// <summary>Gets or sets whether header sorting can return to source order.</summary>
    public new bool AllowTriStateSorting
    {
        get => base.AllowTriStateSorting;
        set
        {
            _allowTriStateSortingSet = true;
            if (base.AllowTriStateSorting != value)
            {
                base.AllowTriStateSorting = value;
                RaiseMetadataChanged(nameof(AllowTriStateSorting));
            }
        }
    }

    /// <summary>Gets or sets whether this column is visible.</summary>
    public new bool IsVisible
    {
        get => base.IsVisible;
        set
        {
            _isVisibleSet = true;
            if (base.IsVisible != value)
            {
                base.IsVisible = value;
                RaiseMetadataChanged(nameof(IsVisible));
            }
        }
    }

    /// <summary>Gets or sets the caller's ascending comparison without changing delegate identity.</summary>
    public new Comparison<object?>? CompareAscending { get => base.CompareAscending; set => base.CompareAscending = value; }
    /// <summary>Gets or sets the caller's descending comparison without changing delegate identity.</summary>
    public new Comparison<object?>? CompareDescending { get => base.CompareDescending; set => base.CompareDescending = value; }
    /// <summary>Gets or sets the native gestures which begin editing.</summary>
    public new BeginEditGestures BeginEditGestures
    {
        get => base.BeginEditGestures;
        set
        {
            _beginEditGesturesSet = true;
            if (base.BeginEditGestures != value)
            {
                base.BeginEditGestures = value;
                RaiseMetadataChanged(nameof(BeginEditGestures));
            }
        }
    }

    /// <summary>Gets or sets the optional property path used for sorting.</summary>
    public new string? SortMemberPath
    {
        get => base.SortMemberPath;
        set
        {
            _sortMemberPathSet = true;
            if (!string.Equals(base.SortMemberPath, value, StringComparison.Ordinal))
            {
                base.SortMemberPath = value;
                RaiseMetadataChanged(nameof(SortMemberPath));
            }
        }
    }

    /// <summary>Gets or sets the optional header template.</summary>
    public new DataTemplate? HeaderTemplate
    {
        get => base.HeaderTemplate;
        set
        {
            _headerTemplateSet = true;
            if (!ReferenceEquals(base.HeaderTemplate, value))
            {
                base.HeaderTemplate = value;
                RaiseMetadataChanged(nameof(HeaderTemplate));
            }
        }
    }

    /// <summary>Gets or sets the optional automation identifier forwarded to the header.</summary>
    public new string? AutomationId
    {
        get => base.AutomationId;
        set
        {
            _automationIdSet = true;
            if (!string.Equals(base.AutomationId, value, StringComparison.Ordinal))
            {
                base.AutomationId = value;
                RaiseMetadataChanged(nameof(AutomationId));
            }
        }
    }

    /// <summary>Gets or sets the optional style applied to cells in this column.</summary>
    public new Style? CellStyle
    {
        get => base.CellStyle;
        set
        {
            _cellStyleSet = true;
            if (!ReferenceEquals(base.CellStyle, value))
            {
                base.CellStyle = value;
                RaiseMetadataChanged(nameof(CellStyle));
            }
        }
    }

    /// <summary>Gets or sets the optional binding determining whether individual cells are enabled.</summary>
    public new Binding? IsEnabledBinding
    {
        get => base.IsEnabledBinding;
        set => base.IsEnabledBinding = value;
    }

    internal bool HasExplicitHeader => _headerSet;
    internal bool HasExplicitWidth => _widthSet;
    internal bool HasExplicitIsVisible => _isVisibleSet;
    internal bool HasExplicitCanUserResize => _canUserResizeSet;
    internal bool HasExplicitCanUserSort => _canUserSortSet;
    internal bool HasExplicitAllowTriStateSorting => _allowTriStateSortingSet;
    internal bool HasExplicitMinWidth => _minWidthSet;
    internal bool HasExplicitMaxWidth => _maxWidthSet;
    internal bool HasExplicitBeginEditGestures => _beginEditGesturesSet;
    internal bool HasExplicitSortMemberPath => _sortMemberPathSet;
    internal bool HasExplicitHeaderTemplate => _headerTemplateSet;
    internal bool HasExplicitAutomationId => _automationIdSet;
    internal bool HasExplicitCellStyle => _cellStyleSet;

    protected void RaiseMetadataChanged(string propertyName) => MetadataChanged?.Invoke(this, propertyName);

    /// <summary>Creates the reference-compatible common options for a derived column.</summary>
    protected ColumnOptions<object> CreateCommonOptions()
    {
        var options = new ColumnOptions<object>();
        TreeDataGridSourceExtensions.ApplyCommonOptions(options, this);
        return options;
    }

    internal virtual bool IsHierarchical => false;
    internal abstract Core.IColumn<TModel> CreateCoreColumn<TModel>(object? header = null, ColumnCreateOptions? common = null,
        DeclarativeSourceContext? context = null)
        where TModel : class;

    internal virtual void ApplyLiveMetadata(Core.IColumn coreColumn, string propertyName)
    {
        if (propertyName == nameof(Header) && coreColumn is Core.ColumnBase<object> colBase)
            colBase.Header = Header;
        else if (propertyName == nameof(Width))
            coreColumn.Width = new global::TreeDataGrid.Abstractions.GridLength(Width.Value, (global::TreeDataGrid.Abstractions.GridUnitType)Width.GridUnitType);
        else if (propertyName == nameof(IsVisible))
            coreColumn.IsVisible = IsVisible;
        else if (propertyName == nameof(SortMemberPath))
            coreColumn.SortMemberPath = SortMemberPath;
        else if (propertyName == nameof(AllowTriStateSorting) && coreColumn is Core.ColumnBase<object> cb)
            cb.Options.AllowTriStateSorting = AllowTriStateSorting;
        else if (propertyName == nameof(CanUserSortColumn) && coreColumn is Core.ColumnBase<object> cbSort)
            cbSort.Options.CanUserSortColumn = CanUserSortColumn;
        else if (propertyName == nameof(CanUserResize) && coreColumn is Core.ColumnBase<object> cbResize)
            cbResize.Options.CanUserResizeColumn = CanUserResize;
    }
}

public class TreeDataGridTextColumn : TreeDataGridColumn
{
    public Binding? Binding { get; set; }
    public bool IsReadOnly { get; set; }
    public bool IsTextSearchEnabled { get; set; } = true;
    public string StringFormat { get; set; } = "{0}";
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;
    public TextAlignment TextAlignment { get; set; } = TextAlignment.Left;
    public TextTrimming TextTrimming { get; set; } = TextTrimming.CharacterEllipsis;
    public TextWrapping TextWrapping { get; set; } = TextWrapping.NoWrap;

    internal override Core.IColumn<TModel> CreateCoreColumn<TModel>(object? header = null, ColumnCreateOptions? common = null,
        DeclarativeSourceContext? context = null)
    {
        var binding = Binding ?? throw new InvalidOperationException("TreeDataGridTextColumn requires Binding.");
        var accessor = new NativeColumnBinding(binding, culture: Culture);
        context?.Own(accessor);
        var readOnly = IsReadOnly;
        var sourceOptions = common ?? this;
        var options = new TextColumnOptions<TModel>
        {
            IsTextSearchEnabled = IsTextSearchEnabled, StringFormat = StringFormat, Culture = Culture,
            TextAlignment = TextAlignment, TextTrimming = TextTrimming, TextWrapping = TextWrapping,
        };
        TreeDataGridSourceExtensions.ApplyCommonOptions(options, sourceOptions);
        var propertyName = string.IsNullOrWhiteSpace(binding.Path?.Path) ? null : binding.Path.Path;
        var column = Core.ValueColumn<TModel, object?>.FromDelegate(header ?? Header, model => accessor.ReadSnapshot(model),
            propertyName: propertyName,
            setter: readOnly || !accessor.CanWrite ? null : (model, value) => accessor.WriteSnapshot(model, value),
            width: ColumnOptions<TModel>.ToCore(common is not null && !HasExplicitWidth ? common.Width : Width),
            options: TreeDataGridSourceExtensions.ToCoreOptions(options));
        column.IsVisible = sourceOptions.IsVisible;
        return ColumnPresentationRegistry.Register(column, () => new DeclarativeCellColumn<TModel>(
            column, binding, readOnly, options, options.Snapshot()));
    }
}

public class TreeDataGridCheckBoxColumn : TreeDataGridColumn
{
    public Binding? Binding { get; set; }
    public bool IsReadOnly { get; set; }
    public bool? IsThreeState { get; set; }

    internal override Core.IColumn<TModel> CreateCoreColumn<TModel>(object? header = null, ColumnCreateOptions? common = null,
        DeclarativeSourceContext? context = null)
    {
        var binding = Binding ?? throw new InvalidOperationException("TreeDataGridCheckBoxColumn requires Binding.");
        var accessor = new NativeColumnBinding(binding);
        context?.Own(accessor);
        var readOnly = IsReadOnly;
        var valueType = GetValueType(binding, context?.ModelType);
        var threeState = IsThreeState ?? (valueType == typeof(bool?) ||
            (context?.Sample is { } sample && accessor.ReadSnapshot(sample) is null));
        var sourceOptions = common ?? this;
        var options = new CheckBoxColumnOptions<TModel>();
        TreeDataGridSourceExtensions.ApplyCommonOptions(options, sourceOptions);
        var propertyName = string.IsNullOrWhiteSpace(binding.Path?.Path) ? null : binding.Path.Path;
        var column = Core.ValueColumn<TModel, object?>.FromDelegate(header ?? Header, model => accessor.ReadSnapshot(model),
            propertyName: propertyName,
            setter: readOnly || !accessor.CanWrite ? null : (model, value) => accessor.WriteSnapshot(model, value),
            width: ColumnOptions<TModel>.ToCore(common is not null && !HasExplicitWidth ? common.Width : Width),
            options: TreeDataGridSourceExtensions.ToCoreOptions(options));
        column.IsVisible = sourceOptions.IsVisible;
        return ColumnPresentationRegistry.Register(column, () => new DeclarativeCellColumn<TModel>(
            column, binding, readOnly, options, checkBox: true, threeState: threeState));
    }

    private static Type? GetValueType(Binding binding, Type? type) =>
        // Use the same grammar as writeback, including indexers. Explicit Source
        // is not the row type. No getter is invoked merely to discover nullability.
        NativeBindingPathWriter.GetPathValueType(binding.Source?.GetType() ?? type, binding.Path?.Path ?? string.Empty);
}

public class TreeDataGridTemplateColumn : TreeDataGridColumn
{
    public TreeDataGridTemplateColumn() { }
    public TreeDataGridTemplateColumn(object? header, object cellTemplateResourceKey, object? cellEditingTemplateResourceKey = null)
    {
        Header = header;
        CellTemplateResourceKey = cellTemplateResourceKey;
        CellEditingTemplateResourceKey = cellEditingTemplateResourceKey;
    }
    public DataTemplate? CellTemplate { get; set; }
    public DataTemplate? CellEditingTemplate { get; set; }
    public object? CellTemplateResourceKey { get; set; }
    public object? CellEditingTemplateResourceKey { get; set; }
    public Binding? TextSearchBinding { get; set; }

    internal override Core.IColumn<TModel> CreateCoreColumn<TModel>(object? header = null, ColumnCreateOptions? common = null,
        DeclarativeSourceContext? context = null)
    {
        var display = CellTemplate;
        var editing = CellEditingTemplate;
        var displayKey = CellTemplateResourceKey;
        var editingKey = CellEditingTemplateResourceKey;
        if (display is null && displayKey is null)
            throw new InvalidOperationException("TreeDataGridTemplateColumn requires CellTemplate or CellTemplateResourceKey.");
        var searchBinding = TextSearchBinding;
        var sourceOptions = common ?? this;
        var options = new TemplateColumnOptions<TModel>();
        TreeDataGridSourceExtensions.ApplyCommonOptions(options, sourceOptions);
        var column = new Core.TemplateColumn<TModel>(header ?? Header, "Uno.Template",
            ColumnOptions<TModel>.ToCore(common is not null && !HasExplicitWidth ? common.Width : Width),
            TreeDataGridSourceExtensions.ToCoreOptions(options));
        column.IsVisible = sourceOptions.IsVisible;
        return ColumnPresentationRegistry.Register(column, () => display is not null
            ? new TemplateColumn<TModel>(column, display, editing, CreateViewOptions())
            : new TemplateColumn<TModel>(column, displayKey!, editingKey, CreateViewOptions()));

        TemplateColumnOptions<TModel> CreateViewOptions() => ColumnOptions<TModel>.CopyCore(options,
            new TemplateColumnOptions<TModel>
            {
                BeginEditGestures = options.BeginEditGestures,
                TextSearchValueSelector = TreeDataGridBindingAccessor.TryCreateTextSelector<TModel>(searchBinding),
                IsTextSearchEnabled = searchBinding is not null,
            });
    }
}

public class TreeDataGridRowHeaderColumn : TreeDataGridColumn
{
    internal override Core.IColumn<TModel> CreateCoreColumn<TModel>(object? header = null, ColumnCreateOptions? common = null,
        DeclarativeSourceContext? context = null) =>
        TreeDataGridSourceExtensions.CreateRowHeaderColumn<TModel>(header ?? Header, common ?? this);
}

public class TreeDataGridRowNumberColumn : TreeDataGridColumn
{
    public int StartIndex { get; set; } = 1;
    public string StringFormat { get; set; } = "{0}";
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;
    public TextAlignment TextAlignment { get; set; } = TextAlignment.Right;
    public TextTrimming TextTrimming { get; set; } = TextTrimming.None;
    public TextWrapping TextWrapping { get; set; } = TextWrapping.NoWrap;

    internal override Core.IColumn<TModel> CreateCoreColumn<TModel>(object? header = null, ColumnCreateOptions? common = null,
        DeclarativeSourceContext? context = null)
    {
        var sourceOptions = common ?? this;
        var textOptions = new TextColumnCreateOptions
        {
            Width = sourceOptions.Width,
            CanUserResize = sourceOptions.CanUserResize,
            CanUserSortColumn = sourceOptions.CanUserSortColumn ?? false,
            AllowTriStateSorting = sourceOptions.AllowTriStateSorting,
            IsVisible = sourceOptions.IsVisible,
            MinWidth = sourceOptions.MinWidth,
            MaxWidth = sourceOptions.MaxWidth,
            CompareAscending = sourceOptions.CompareAscending,
            CompareDescending = sourceOptions.CompareDescending,
            BeginEditGestures = sourceOptions.BeginEditGestures,
            SortMemberPath = sourceOptions.SortMemberPath,
            HeaderTemplate = sourceOptions.HeaderTemplate,
            AutomationId = sourceOptions.AutomationId,
            CellStyle = sourceOptions.CellStyle,
            IsEnabledBinding = sourceOptions.IsEnabledBinding,
            StringFormat = StringFormat,
            Culture = Culture,
            TextAlignment = TextAlignment,
            TextTrimming = TextTrimming,
            TextWrapping = TextWrapping,
            IsTextSearchEnabled = false,
        };
        return TreeDataGridSourceExtensions.CreateRowNumberColumn<TModel>(header ?? Header ?? "#", StartIndex, textOptions);
    }
}

[Microsoft.UI.Xaml.Markup.ContentProperty(Name = nameof(InnerColumn))]
public class TreeDataGridHierarchicalExpanderColumn : TreeDataGridColumn
{
    private TreeDataGridColumn? _innerColumn;

    public Binding? ChildrenBinding { get; set; }
    public Binding? HasChildrenBinding { get; set; }
    public Binding? IsExpandedBinding { get; set; }

    public TreeDataGridColumn? InnerColumn
    {
        get => _innerColumn;
        set
        {
            if (ReferenceEquals(_innerColumn, value)) return;
            if (_innerColumn is not null) _innerColumn.MetadataChanged -= OnInnerMetadataChanged;
            _innerColumn = value;
            if (_innerColumn is not null) _innerColumn.MetadataChanged += OnInnerMetadataChanged;
        }
    }

    internal override bool IsHierarchical => true;

    internal override Core.IColumn<TModel> CreateCoreColumn<TModel>(object? header = null, ColumnCreateOptions? common = null,
        DeclarativeSourceContext? context = null)
    {
        var children = ChildrenBinding ?? throw new InvalidOperationException("TreeDataGridHierarchicalExpanderColumn requires ChildrenBinding.");
        var innerDef = InnerColumn ?? throw new InvalidOperationException("TreeDataGridHierarchicalExpanderColumn requires an inner column.");
        var merged = BuildMergedInnerOptions(innerDef);
        var effectiveHeader = header ?? (HasExplicitHeader ? Header : innerDef.Header);
        var inner = innerDef.CreateCoreColumn<TModel>(effectiveHeader, merged, context);
        return new DeclarativeExpanderColumn<TModel>(inner, children, HasChildrenBinding, IsExpandedBinding, context);
    }

    internal override void ApplyLiveMetadata(Core.IColumn coreColumn, string propertyName)
    {
        var target = coreColumn is Core.HierarchicalExpanderColumn<object> exp ? exp.Inner : coreColumn;
        InnerColumn?.ApplyLiveMetadata(target, propertyName);
        if (propertyName == nameof(Header) && HasExplicitHeader && target is Core.ColumnBase<object> cb)
            cb.Header = Header;
        else if (propertyName == nameof(Width) && HasExplicitWidth)
            target.Width = new global::TreeDataGrid.Abstractions.GridLength(Width.Value, (global::TreeDataGrid.Abstractions.GridUnitType)Width.GridUnitType);
        else if (propertyName == nameof(IsVisible) && HasExplicitIsVisible)
            target.IsVisible = IsVisible;
        else if (propertyName == nameof(SortMemberPath) && HasExplicitSortMemberPath)
            target.SortMemberPath = SortMemberPath;
        else if (propertyName == nameof(AllowTriStateSorting) && HasExplicitAllowTriStateSorting && target is Core.ColumnBase<object> cbTri)
            cbTri.Options.AllowTriStateSorting = AllowTriStateSorting;
    }

    private ColumnCreateOptions BuildMergedInnerOptions(TreeDataGridColumn inner) => new()
    {
        Width = HasExplicitWidth ? Width : inner.Width,
        CanUserResize = HasExplicitCanUserResize ? CanUserResize : inner.CanUserResize,
        CanUserSortColumn = HasExplicitCanUserSort ? CanUserSortColumn : inner.CanUserSortColumn,
        AllowTriStateSorting = HasExplicitAllowTriStateSorting ? AllowTriStateSorting : inner.AllowTriStateSorting,
        IsVisible = HasExplicitIsVisible ? IsVisible : inner.IsVisible,
        MinWidth = HasExplicitMinWidth ? MinWidth : inner.MinWidth,
        MaxWidth = HasExplicitMaxWidth ? MaxWidth : inner.MaxWidth,
        CompareAscending = CompareAscending ?? inner.CompareAscending,
        CompareDescending = CompareDescending ?? inner.CompareDescending,
        BeginEditGestures = HasExplicitBeginEditGestures ? BeginEditGestures : inner.BeginEditGestures,
        SortMemberPath = HasExplicitSortMemberPath ? SortMemberPath : inner.SortMemberPath,
        HeaderTemplate = HasExplicitHeaderTemplate ? HeaderTemplate : inner.HeaderTemplate,
        AutomationId = HasExplicitAutomationId ? AutomationId : inner.AutomationId,
        CellStyle = HasExplicitCellStyle ? CellStyle : inner.CellStyle,
        IsEnabledBinding = IsEnabledBinding ?? inner.IsEnabledBinding,
    };

    private void OnInnerMetadataChanged(object? sender, string propertyName) => RaiseMetadataChanged(propertyName);
}
