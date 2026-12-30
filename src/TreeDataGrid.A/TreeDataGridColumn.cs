using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Metadata;
using Avalonia.Styling;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;

namespace TreeDataGrid.Controls.A
{
    public abstract class TreeDataGridColumn : StyledElement
    {
        public static readonly StyledProperty<object?> HeaderProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, object?>(nameof(Header));

        public static readonly StyledProperty<GridLength> WidthProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, GridLength>(nameof(Width), GridLength.Auto);

        public static readonly StyledProperty<bool?> CanUserResizeProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, bool?>(nameof(CanUserResize));

        public static readonly StyledProperty<bool?> CanUserSortColumnProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, bool?>(nameof(CanUserSortColumn));

        public static readonly StyledProperty<bool> AllowTriStateSortingProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, bool>(nameof(AllowTriStateSorting));

        public static readonly StyledProperty<bool> IsVisibleProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, bool>(nameof(IsVisible), true);

        public static readonly StyledProperty<GridLength> MinWidthProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, GridLength>(nameof(MinWidth), new GridLength(30, GridUnitType.Pixel));

        public static readonly StyledProperty<GridLength?> MaxWidthProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, GridLength?>(nameof(MaxWidth));

        public static readonly StyledProperty<BeginEditGestures> BeginEditGesturesProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, BeginEditGestures>(nameof(BeginEditGestures), BeginEditGestures.Default);

        public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, IDataTemplate?>(nameof(HeaderTemplate));

        public static readonly StyledProperty<string?> CellClassesProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, string?>(nameof(CellClasses));

        public static readonly StyledProperty<ControlTheme?> CellThemeProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, ControlTheme?>(nameof(CellTheme));

        public static readonly StyledProperty<string?> SortMemberPathProperty =
            AvaloniaProperty.Register<TreeDataGridColumn, string?>(nameof(SortMemberPath));

        internal event EventHandler<AvaloniaPropertyChangedEventArgs>? MetadataChanged;

        public object? Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        public GridLength Width
        {
            get => GetValue(WidthProperty);
            set => SetValue(WidthProperty, value);
        }

        public bool? CanUserResize
        {
            get => GetValue(CanUserResizeProperty);
            set => SetValue(CanUserResizeProperty, value);
        }

        public bool? CanUserSortColumn
        {
            get => GetValue(CanUserSortColumnProperty);
            set => SetValue(CanUserSortColumnProperty, value);
        }

        public bool AllowTriStateSorting
        {
            get => GetValue(AllowTriStateSortingProperty);
            set => SetValue(AllowTriStateSortingProperty, value);
        }

        public bool IsVisible
        {
            get => GetValue(IsVisibleProperty);
            set => SetValue(IsVisibleProperty, value);
        }

        public GridLength MinWidth
        {
            get => GetValue(MinWidthProperty);
            set => SetValue(MinWidthProperty, value);
        }

        public GridLength? MaxWidth
        {
            get => GetValue(MaxWidthProperty);
            set => SetValue(MaxWidthProperty, value);
        }

        public Comparison<object?>? CompareAscending { get; set; }
        public Comparison<object?>? CompareDescending { get; set; }

        [AssignBinding]
        public BindingBase? IsEnabledBinding { get; set; }

        public BeginEditGestures BeginEditGestures
        {
            get => GetValue(BeginEditGesturesProperty);
            set => SetValue(BeginEditGesturesProperty, value);
        }

        public IDataTemplate? HeaderTemplate
        {
            get => GetValue(HeaderTemplateProperty);
            set => SetValue(HeaderTemplateProperty, value);
        }

        public string? CellClasses
        {
            get => GetValue(CellClassesProperty);
            set => SetValue(CellClassesProperty, value);
        }

        public ControlTheme? CellTheme
        {
            get => GetValue(CellThemeProperty);
            set => SetValue(CellThemeProperty, value);
        }

        public string? SortMemberPath
        {
            get => GetValue(SortMemberPathProperty);
            set => SetValue(SortMemberPathProperty, value);
        }

        internal abstract IColumn<object> CreateUntypedColumn();

        internal virtual void InitializeFromSample(object? sampleModel, Type? modelType)
        {
        }

        internal virtual void ClearSampleModel()
        {
        }

        internal virtual void ApplyMetadataToColumn(IColumn<object> column, AvaloniaProperty? changedProperty = null)
        {
            if (column is ColumnBase<object> columnBase)
                ApplyMetadataToColumnBase(columnBase, changedProperty);
        }

        protected void ApplyMetadataToColumnBase(ColumnBase<object> columnBase, AvaloniaProperty? changedProperty)
        {
            if (changedProperty is null || changedProperty == HeaderProperty)
                columnBase.Header = Header;
            if (changedProperty is null || changedProperty == CanUserResizeProperty)
                columnBase.SetCanUserResize(CanUserResize);
            if (changedProperty is null || changedProperty == CanUserSortColumnProperty)
                columnBase.Options.CanUserSortColumn = CanUserSortColumn;
            if (changedProperty is null || changedProperty == AllowTriStateSortingProperty)
                columnBase.AllowTriStateSorting = AllowTriStateSorting;
            if (changedProperty is null || changedProperty == MinWidthProperty || changedProperty == MaxWidthProperty)
                columnBase.SetWidthConstraints(MinWidth, MaxWidth);
            if (changedProperty is null || changedProperty == BeginEditGesturesProperty)
                columnBase.Options.BeginEditGestures = BeginEditGestures;
            if (changedProperty is null || changedProperty == HeaderTemplateProperty)
                columnBase.HeaderTemplate = HeaderTemplate;
            if (changedProperty is null || changedProperty == AutomationProperties.AutomationIdProperty)
                columnBase.AutomationId = AutomationProperties.GetAutomationId(this);
            if (changedProperty is null || changedProperty == CellClassesProperty)
                columnBase.CellClasses = CellClasses;
            if (changedProperty is null || changedProperty == CellThemeProperty)
                columnBase.CellTheme = CellTheme;
            if (changedProperty is null || changedProperty == SortMemberPathProperty)
                columnBase.SortMemberPath = SortMemberPath;
            if (changedProperty is null || changedProperty == IsVisibleProperty)
                columnBase.IsVisible = IsVisible;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == HeaderProperty ||
                change.Property == WidthProperty ||
                change.Property == CanUserResizeProperty ||
                change.Property == CanUserSortColumnProperty ||
                change.Property == AllowTriStateSortingProperty ||
                change.Property == IsVisibleProperty ||
                change.Property == MinWidthProperty ||
                change.Property == MaxWidthProperty ||
                change.Property == BeginEditGesturesProperty ||
                change.Property == HeaderTemplateProperty ||
                change.Property == CellClassesProperty ||
                change.Property == CellThemeProperty ||
                change.Property == SortMemberPathProperty ||
                change.Property == AutomationProperties.AutomationIdProperty)
            {
                RaiseMetadataChanged(change);
            }
        }

        protected void RaiseMetadataChanged(AvaloniaPropertyChangedEventArgs change)
        {
            MetadataChanged?.Invoke(this, change);
        }

        protected void PopulateCommonOptions<TModel>(ColumnOptions<TModel> options)
        {
            options.CanUserResizeColumn = CanUserResize;
            options.CanUserSortColumn = CanUserSortColumn;
            options.AllowTriStateSorting = AllowTriStateSorting;
            options.MinWidth = MinWidth;
            options.MaxWidth = MaxWidth;
            options.BeginEditGestures = BeginEditGestures;
            var compareAsc = CompareAscending;
            var compareDesc = CompareDescending;
            if (options is ColumnOptions<object> objectOptions)
            {
                objectOptions.CompareAscending = compareAsc;
                objectOptions.CompareDescending = compareDesc;
            }
            else
            {
                options.CompareAscending = compareAsc is null ? null : (a, b) => compareAsc(a, b);
                options.CompareDescending = compareDesc is null ? null : (a, b) => compareDesc(a, b);
            }
            options.HeaderTemplate = HeaderTemplate;
            options.AutomationId = AutomationProperties.GetAutomationId(this);
            options.CellClasses = CellClasses;
            options.CellTheme = CellTheme;
            options.SortMemberPath = SortMemberPath;
            options.IsEnabledBinding = IsEnabledBinding;
        }

        protected ColumnOptions<object> CreateCommonOptions()
        {
            var options = new ColumnOptions<object>();
            PopulateCommonOptions(options);
            return options;
        }
    }

    public class TreeDataGridTextColumn : TreeDataGridColumn
    {
        private object? _sampleModel;
        private Type? _sampleModelType;

        [AssignBinding]
        public BindingBase? Binding { get; set; }
        public bool IsReadOnly { get; set; }
        public bool IsTextSearchEnabled { get; set; } = true;
        public string StringFormat { get; set; } = "{0}";
        public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;
        public TextAlignment TextAlignment { get; set; } = TextAlignment.Left;
        public TextTrimming TextTrimming { get; set; } = TextTrimming.CharacterEllipsis;
        public TextWrapping TextWrapping { get; set; } = TextWrapping.NoWrap;

        internal override IColumn<object> CreateUntypedColumn()
        {
            var accessor = Binding is not null
                ? new TreeDataGridBindingAccessor(Binding, _sampleModel, _sampleModelType)
                : throw new InvalidOperationException("TreeDataGridTextColumn requires Binding.");
            Func<object, object?> getter = accessor.Read;
            Action<object, object?>? setter = null;

            if (!IsReadOnly && accessor.CanWrite)
                setter = accessor.Write;

            var options = new TextColumnOptions<object>
            {
                IsTextSearchEnabled = IsTextSearchEnabled,
                StringFormat = StringFormat,
                Culture = Culture,
                TextAlignment = TextAlignment,
                TextTrimming = TextTrimming,
                TextWrapping = TextWrapping,
            };
            PopulateCommonOptions(options);

            var column = new ReflectionTextColumn(Header, getter, setter, accessor.Links, Width, options, accessor.PropertyPath, accessor)
            {
                IsVisible = IsVisible,
            };
            _sampleModel = null;
            return column;
        }

        internal override void InitializeFromSample(object? sampleModel, Type? modelType)
        {
            _sampleModel = sampleModel;
            _sampleModelType = modelType;
        }

        internal override void ClearSampleModel()
        {
            _sampleModel = null;
        }
    }

    public class TreeDataGridCheckBoxColumn : TreeDataGridColumn
    {
        private object? _sampleModel;
        private Type? _sampleModelType;
        private bool _isThreeState;

        [AssignBinding]
        public BindingBase? Binding { get; set; }
        public bool IsReadOnly { get; set; }
        public bool? IsThreeState { get; set; }

        internal override IColumn<object> CreateUntypedColumn()
        {
            var accessor = Binding is not null
                ? new TreeDataGridBindingAccessor(Binding, _sampleModel, _sampleModelType)
                : throw new InvalidOperationException("TreeDataGridCheckBoxColumn requires Binding.");
            Func<object, bool?> getter = accessor.ReadAsNullableBoolean;
            Action<object, bool?>? setter = null;

            if (!IsReadOnly && accessor.CanWrite)
                setter = (model, value) => accessor.Write(model, value);

            _isThreeState = IsThreeState ?? accessor.ValueType is { } valueType && Nullable.GetUnderlyingType(valueType) == typeof(bool) || accessor.SampleValueWasNull;

            var options = new CheckBoxColumnOptions<object>();
            PopulateCommonOptions(options);

            var column = new ReflectionCheckBoxColumn(Header, getter, setter, accessor.Links, Width, options, _isThreeState, accessor.PropertyPath, accessor)
            {
                IsVisible = IsVisible,
            };
            _sampleModel = null;
            return column;
        }

        internal override void InitializeFromSample(object? sampleModel, Type? modelType)
        {
            _sampleModel = sampleModel;
            _sampleModelType = modelType;
            _isThreeState = false;
        }

        internal override void ClearSampleModel()
        {
            _sampleModel = null;
        }
    }

    public class TreeDataGridTemplateColumn : TreeDataGridColumn
    {
        public TreeDataGridTemplateColumn()
        {
        }

        public TreeDataGridTemplateColumn(object? header, object cellTemplateResourceKey, object? cellEditingTemplateResourceKey = null)
        {
            Header = header;
            CellTemplateResourceKey = cellTemplateResourceKey;
            CellEditingTemplateResourceKey = cellEditingTemplateResourceKey;
        }

        public IDataTemplate? CellTemplate { get; set; }
        public IDataTemplate? CellEditingTemplate { get; set; }
        public object? CellTemplateResourceKey { get; set; }
        public object? CellEditingTemplateResourceKey { get; set; }
        [AssignBinding]
        public BindingBase? TextSearchBinding { get; set; }

        internal override IColumn<object> CreateUntypedColumn()
        {
            var options = new TemplateColumnOptions<object>
            {
                TextSearchValueSelector = TreeDataGridBindingAccessor.TryCreateTextSelector<object>(TextSearchBinding, out var textSearchLifetime),
                IsTextSearchEnabled = TextSearchBinding is not null,
            };
            PopulateCommonOptions(options);

            TemplateColumn<object> column;
            if (CellTemplate is not null)
                column = new TemplateColumn<object>(Header, CellTemplate, CellEditingTemplate, Width, options);
            else if (CellTemplateResourceKey is not null)
                column = new TemplateColumn<object>(Header, CellTemplateResourceKey, CellEditingTemplateResourceKey, Width, options);
            else
            {
                textSearchLifetime?.Dispose();
                throw new InvalidOperationException("TreeDataGridTemplateColumn requires CellTemplate or CellTemplateResourceKey.");
            }

            column.TextSearchLifetime = textSearchLifetime;
            column.IsVisible = IsVisible;
            return column;
        }

        internal TemplateColumn<TModel> CreateTyped<TModel>() where TModel : class
        {
            var options = new TemplateColumnOptions<TModel>
            {
                TextSearchValueSelector = TreeDataGridBindingAccessor.TryCreateTextSelector<TModel>(TextSearchBinding, out var textSearchLifetime),
                IsTextSearchEnabled = TextSearchBinding is not null,
            };
            PopulateCommonOptions(options);

            TemplateColumn<TModel> column;
            if (CellTemplate is not null)
                column = new TemplateColumn<TModel>(Header, CellTemplate, CellEditingTemplate, Width, options);
            else if (CellTemplateResourceKey is not null)
                column = new TemplateColumn<TModel>(Header, CellTemplateResourceKey, CellEditingTemplateResourceKey, Width, options);
            else
            {
                textSearchLifetime?.Dispose();
                throw new InvalidOperationException("TreeDataGridTemplateColumn requires CellTemplate or CellTemplateResourceKey.");
            }

            column.TextSearchLifetime = textSearchLifetime;
            column.IsVisible = IsVisible;
            return column;
        }
    }

    public class TreeDataGridRowHeaderColumn : TreeDataGridColumn
    {
        internal override IColumn<object> CreateUntypedColumn()
        {
            var options = CreateCommonOptions();
            return new TreeDataGridRowHeaderColumnInternal<object>(Header, Width, options)
            {
                IsVisible = IsVisible,
            };
        }
    }

    public class TreeDataGridRowNumberColumn : TreeDataGridColumn
    {
        public int StartIndex { get; set; } = 1;
        public string StringFormat { get; set; } = "{0}";
        public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;
        public TextAlignment TextAlignment { get; set; } = TextAlignment.Right;
        public TextTrimming TextTrimming { get; set; } = TextTrimming.None;
        public TextWrapping TextWrapping { get; set; } = TextWrapping.NoWrap;

        internal override IColumn<object> CreateUntypedColumn()
        {
            var options = new TextColumnOptions<object>
            {
                StringFormat = StringFormat,
                Culture = Culture,
                TextAlignment = TextAlignment,
                TextTrimming = TextTrimming,
                TextWrapping = TextWrapping,
                IsTextSearchEnabled = false,
            };
            PopulateCommonOptions(options);
            options.CanUserSortColumn ??= false;

            return new RowNumberColumn<object>(Header ?? "#", Width, options, StartIndex)
            {
                IsVisible = IsVisible,
            };
        }
    }

    public class TreeDataGridHierarchicalExpanderColumn : TreeDataGridColumn
    {
        private object? _sampleModel;
        private Type? _sampleModelType;
        private TreeDataGridColumn? _innerColumn;

        [AssignBinding]
        public BindingBase? ChildrenBinding { get; set; }

        [AssignBinding]
        public BindingBase? HasChildrenBinding { get; set; }

        [AssignBinding]
        public BindingBase? IsExpandedBinding { get; set; }

        [Content]
        public TreeDataGridColumn? InnerColumn
        {
            get => _innerColumn;
            set
            {
                if (ReferenceEquals(_innerColumn, value))
                    return;

                if (_innerColumn is not null)
                {
                    _innerColumn.MetadataChanged -= OnInnerMetadataChanged;
                    LogicalChildren.Remove(_innerColumn);
                }

                _innerColumn = value;

                if (_innerColumn is not null)
                {
                    LogicalChildren.Add(_innerColumn);
                    _innerColumn.MetadataChanged += OnInnerMetadataChanged;
                }
            }
        }

        internal override IColumn<object> CreateUntypedColumn()
        {
            var childrenAccessor = ChildrenBinding is not null
                ? new TreeDataGridBindingAccessor(ChildrenBinding, _sampleModel, _sampleModelType)
                : throw new InvalidOperationException("TreeDataGridHierarchicalExpanderColumn requires ChildrenBinding.");
            var hasChildrenAccessor = HasChildrenBinding is null ? null : new TreeDataGridBindingAccessor(HasChildrenBinding, _sampleModel, _sampleModelType);
            var isExpandedAccessor = IsExpandedBinding is null ? null : new TreeDataGridBindingAccessor(IsExpandedBinding, _sampleModel, _sampleModelType);
            var inner = InnerColumn?.CreateUntypedColumn()
                ?? throw new InvalidOperationException("TreeDataGridHierarchicalExpanderColumn requires an inner column.");

            if (inner is ColumnBase<object> innerBase)
            {
                ApplyExpanderOverrides(innerBase, changedProperty: null);
            }

            var column = new ObjectHierarchicalExpanderColumn(
                inner,
                model => childrenAccessor.Read(model) is IEnumerable items
                    ? items.Cast<object>()
                    : null,
                hasChildrenAccessor is null ? null : model => hasChildrenAccessor.ReadAsBoolean(model),
                isExpandedAccessor is null ? null : model => isExpandedAccessor.ReadAsBoolean(model),
                isExpandedAccessor is null || !isExpandedAccessor.CanWrite
                    ? null
                    : (model, value) => isExpandedAccessor.Write(model, value),
                hasChildrenAccessor?.Links,
                isExpandedAccessor?.Links,
                childrenAccessor,
                hasChildrenAccessor,
                isExpandedAccessor);
            _sampleModel = null;
            return column;
        }

        internal override void ApplyMetadataToColumn(IColumn<object> column, AvaloniaProperty? changedProperty = null)
        {
            var inner = column is ObjectHierarchicalExpanderColumn expander ? expander.Inner : column;
            if (inner is ColumnBase<object> innerBase)
            {
                InnerColumn?.ApplyMetadataToColumn(inner, changedProperty);
                ApplyExpanderOverrides(innerBase, changedProperty);
            }
        }

        internal override void InitializeFromSample(object? sampleModel, Type? modelType)
        {
            _sampleModel = sampleModel;
            _sampleModelType = modelType;
            InnerColumn?.InitializeFromSample(sampleModel, modelType);
        }

        internal override void ClearSampleModel()
        {
            _sampleModel = null;
            InnerColumn?.ClearSampleModel();
        }

        private void ApplyExpanderOverrides(ColumnBase<object> innerBase, AvaloniaProperty? changedProperty)
        {
            if ((changedProperty is null || changedProperty == HeaderProperty) && IsSet(HeaderProperty))
                innerBase.Header = Header;
            if ((changedProperty is null || changedProperty == WidthProperty) && IsSet(WidthProperty))
                ((IUpdateColumnLayout)innerBase).SetWidth(Width);
            if ((changedProperty is null || changedProperty == CanUserResizeProperty) && IsSet(CanUserResizeProperty))
                innerBase.SetCanUserResize(CanUserResize);
            if ((changedProperty is null || changedProperty == CanUserSortColumnProperty) && IsSet(CanUserSortColumnProperty))
                innerBase.Options.CanUserSortColumn = CanUserSortColumn;
            if ((changedProperty is null || changedProperty == AllowTriStateSortingProperty) && IsSet(AllowTriStateSortingProperty))
                innerBase.AllowTriStateSorting = AllowTriStateSorting;
            if (changedProperty is null)
            {
                if (CompareAscending is { } compareAsc)
                    innerBase.Options.CompareAscending = compareAsc;
                if (CompareDescending is { } compareDesc)
                    innerBase.Options.CompareDescending = compareDesc;
                if (IsEnabledBinding is { } isEnabledBinding)
                    innerBase.Options.IsEnabledBinding = isEnabledBinding;
            }
            if ((changedProperty is null || changedProperty == MinWidthProperty || changedProperty == MaxWidthProperty) &&
                (IsSet(MinWidthProperty) || IsSet(MaxWidthProperty)))
            {
                innerBase.SetWidthConstraints(
                    IsSet(MinWidthProperty) ? MinWidth : InnerColumn?.MinWidth ?? MinWidth,
                    IsSet(MaxWidthProperty) ? MaxWidth : InnerColumn?.MaxWidth);
            }
            if ((changedProperty is null || changedProperty == BeginEditGesturesProperty) && IsSet(BeginEditGesturesProperty))
                innerBase.Options.BeginEditGestures = BeginEditGestures;
            if ((changedProperty is null || changedProperty == HeaderTemplateProperty) && IsSet(HeaderTemplateProperty))
                innerBase.HeaderTemplate = HeaderTemplate;
            if ((changedProperty is null || changedProperty == AutomationProperties.AutomationIdProperty) &&
                IsSet(AutomationProperties.AutomationIdProperty))
            {
                innerBase.AutomationId = AutomationProperties.GetAutomationId(this);
            }
            if ((changedProperty is null || changedProperty == CellClassesProperty) && IsSet(CellClassesProperty))
                innerBase.CellClasses = CellClasses;
            if ((changedProperty is null || changedProperty == CellThemeProperty) && IsSet(CellThemeProperty))
                innerBase.CellTheme = CellTheme;
            if ((changedProperty is null || changedProperty == SortMemberPathProperty) && IsSet(SortMemberPathProperty))
                innerBase.SortMemberPath = SortMemberPath;
            if ((changedProperty is null || changedProperty == IsVisibleProperty) && IsSet(IsVisibleProperty))
                innerBase.IsVisible = IsVisible;
        }

        private void OnInnerMetadataChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            RaiseMetadataChanged(e);
        }
    }
}
