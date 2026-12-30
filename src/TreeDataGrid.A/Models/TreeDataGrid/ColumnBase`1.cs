using System;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Styling;
using TreeDataGrid.Controls.A.Utils;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal interface IColumnCellClassesProvider
    {
        string[]? ParsedCellClasses { get; }
    }

    internal interface IColumnCellEnabledProvider
    {
        bool HasCellEnabledState { get; }
        bool HasCellEnabledSelector { get; }
        BindingBase? CellEnabledBinding { get; }
        bool EvaluateCellEnabled(object? rowModel);
    }

    internal interface IExpanderColumnInnerProvider
    {
        IColumn InnerColumn { get; }
    }

    /// <summary>
    /// Base class for columns which select cell values from a model.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    public abstract class ColumnBase<TModel> : NotifyingBase, IColumn<TModel>, IUpdateColumnLayout,
        IColumnMeasurementOptions, IColumnCellClassesProvider, IColumnCellEnabledProvider, IAutoWidthProvider
    {
        private double _actualWidth = double.NaN;
        private GridLength _width;
        private double _autoWidth = double.NaN;
        private double _starWidth = double.NaN;
        private bool _starWidthWasConstrained;
        private object? _header;
        private ListSortDirection? _sortDirection;
        private bool _isVisible = true;
        private string? _parsedCellClassesSource;
        private string[]? _parsedCellClasses;

        /// <summary>
        /// Initializes a new instance of the <see cref="ColumnBase{TModel, TValue}"/> class.
        /// </summary>
        /// <param name="header">The column header.</param>
        /// <param name="width">
        /// The column width. If null defaults to <see cref="GridLength.Auto"/>.
        /// </param>
        /// <param name="options">Additional column options.</param>
        public ColumnBase(
            object? header,
            GridLength? width,
            ColumnOptions<TModel> options)
        {
            _header = header;
            Options = options;
            SetWidth(width ?? GridLength.Auto);
        }

        /// <summary>
        /// Gets the actual width of the column after measurement.
        /// </summary>
        public double ActualWidth
        {
            get => _actualWidth;
            private set => RaiseAndSetIfChanged(ref _actualWidth, value);
        }

        /// <summary>
        /// Gets the width of the column.
        /// </summary>
        /// <remarks>
        /// To set the column width use <see cref="IColumns.SetColumnWidth(int, GridLength)"/>.
        /// </remarks>
        public GridLength Width
        {
            get => _width;
            private set => RaiseAndSetIfChanged(ref _width, value);
        }

        /// <summary>
        /// Gets or sets the column header.
        /// </summary>
        public object? Header
        {
            get => _header;
            set => RaiseAndSetIfChanged(ref _header, value);
        }

        /// <summary>
        /// Gets the column options.
        /// </summary>
        public ColumnOptions<TModel> Options { get; }

        bool IColumnCellEnabledProvider.HasCellEnabledState =>
            Options.IsEnabledSelector is not null || Options.IsEnabledBinding is not null;

        bool IColumnCellEnabledProvider.HasCellEnabledSelector =>
            Options.IsEnabledSelector is not null;

        BindingBase? IColumnCellEnabledProvider.CellEnabledBinding =>
            Options.IsEnabledBinding;

        bool IColumnCellEnabledProvider.EvaluateCellEnabled(object? rowModel)
        {
            var selector = Options.IsEnabledSelector;
            return selector is null || rowModel is not TModel model || selector(model);
        }

        /// <summary>
        /// Gets or sets the sort direction indicator that will be displayed on the column.
        /// </summary>
        /// <remarks>
        /// Note that changing this property does not change the sorting of the data, it is only
        /// used to display a sort direction indicator. To sort data according to a column use
        /// <see cref="ITreeDataGridSource.SortBy(IColumn, ListSortDirection)"/>.
        /// </remarks>
        public ListSortDirection? SortDirection
        {
            get => _sortDirection;
            set => RaiseAndSetIfChanged(ref _sortDirection, value);
        }

        /// <summary>
        /// Gets or sets a user-defined object attached to the column.
        /// </summary>
        public object? Tag { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the column is visible.
        /// </summary>
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (RaiseAndSetIfChanged(ref _isVisible, value) && !value)
                    SortDirection = null;
            }
        }

        /// <summary>
        /// Gets or sets the optional template used to render the column header content.
        /// </summary>
        public IDataTemplate? HeaderTemplate
        {
            get => Options.HeaderTemplate;
            set
            {
                if (!ReferenceEquals(Options.HeaderTemplate, value))
                {
                    Options.HeaderTemplate = value;
                    RaisePropertyChanged();
                }
            }
        }

        /// <summary>
        /// Gets or sets the optional UI automation identifier forwarded to the column header.
        /// </summary>
        public string? AutomationId
        {
            get => Options.AutomationId;
            set
            {
                if (!string.Equals(Options.AutomationId, value, StringComparison.Ordinal))
                {
                    Options.AutomationId = value;
                    RaisePropertyChanged();
                }
            }
        }

        /// <summary>
        /// Gets or sets the optional whitespace-separated style classes applied to cells in this column.
        /// </summary>
        public string? CellClasses
        {
            get => Options.CellClasses;
            set
            {
                if (!string.Equals(Options.CellClasses, value, StringComparison.Ordinal))
                {
                    Options.CellClasses = value;
                    _parsedCellClassesSource = null;
                    _parsedCellClasses = null;
                    RaisePropertyChanged();
                }
            }
        }

        string[]? IColumnCellClassesProvider.ParsedCellClasses
        {
            get
            {
                var raw = Options.CellClasses;
                if (string.IsNullOrWhiteSpace(raw))
                    return null;

                if (ReferenceEquals(_parsedCellClassesSource, raw))
                    return _parsedCellClasses;

                var parts = raw.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                _parsedCellClassesSource = raw;
                _parsedCellClasses = parts.Length > 0 ? parts : null;
                return _parsedCellClasses;
            }
        }

        /// <summary>
        /// Gets or sets the optional control theme applied to cells in this column.
        /// </summary>
        public ControlTheme? CellTheme
        {
            get => Options.CellTheme;
            set
            {
                if (!ReferenceEquals(Options.CellTheme, value))
                {
                    Options.CellTheme = value;
                    RaisePropertyChanged();
                }
            }
        }

        /// <summary>
        /// Gets or sets the optional property path used for sorting.
        /// </summary>
        public virtual string? SortMemberPath
        {
            get => Options.SortMemberPath;
            set
            {
                if (!string.Equals(Options.SortMemberPath, value, StringComparison.Ordinal))
                {
                    Options.SortMemberPath = value;
                    RaisePropertyChanged();
                }
            }
        }

        internal bool HasCustomComparison => Options.CompareAscending is not null || Options.CompareDescending is not null;

        /// <summary>
        /// Gets a value indicating whether the user can sort this column.
        /// </summary>
        public bool CanUserSort => Options.CanUserSortColumn == true ||
            (Options.CanUserSortColumn != false && GetComparison(ListSortDirection.Ascending) is not null);

        /// <summary>
        /// Gets or sets a value indicating whether clicking this column cycles through ascending, descending, and unsorted states.
        /// </summary>
        public bool AllowTriStateSorting
        {
            get => Options.AllowTriStateSorting;
            set
            {
                if (Options.AllowTriStateSorting != value)
                {
                    Options.AllowTriStateSorting = value;
                    RaisePropertyChanged();
                }
            }
        }

        internal void SetCanUserResize(bool? value)
        {
            if (Options.CanUserResizeColumn != value)
            {
                Options.CanUserResizeColumn = value;
                RaisePropertyChanged(nameof(IColumn.CanUserResize));
            }
        }

        internal void SetWidthConstraints(GridLength minWidth, GridLength? maxWidth)
        {
            Options.MinWidth = minWidth;
            Options.MaxWidth = maxWidth;
        }

        double IAutoWidthProvider.MeasuredAutoWidth => _autoWidth;
        bool? IColumn.CanUserResize => Options.CanUserResizeColumn;
        double IUpdateColumnLayout.MinActualWidth => CoerceActualWidth(0);
        double IUpdateColumnLayout.MaxActualWidth => CoerceActualWidth(double.PositiveInfinity);
        bool IUpdateColumnLayout.StarWidthWasConstrained => _starWidthWasConstrained;
        bool IColumnMeasurementOptions.RequiresUnconstrainedWidthMeasurement =>
            Width.GridUnitType == GridUnitType.Auto ||
            Options.MinWidth.GridUnitType == GridUnitType.Auto ||
            Options.MaxWidth?.GridUnitType == GridUnitType.Auto;

        /// <summary>
        /// Creates a cell for this column on the specified row.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <returns>The cell.</returns>
        public abstract ICell CreateCell(IRow<TModel> row);

        public abstract Comparison<TModel?>? GetComparison(ListSortDirection direction);

        double IUpdateColumnLayout.CellMeasured(double width, int rowIndex)
        {
            _autoWidth = Math.Max(NonNaN(_autoWidth), CoerceMeasuredWidth(width));

            if (Width.GridUnitType == GridUnitType.Auto)
                return _autoWidth;

            if (!double.IsNaN(ActualWidth))
                return ActualWidth;

            // If we're measuring a star column before its actual width has been calculated,
            // return the minimum width so we can continue measuring the remaining columns.
            if (Width.IsStar)
                return ((IUpdateColumnLayout)this).MinActualWidth;

            return _autoWidth;
        }

        void IUpdateColumnLayout.CalculateStarWidth(double availableWidth, double totalStars)
        {
            if (!Width.IsStar)
                throw new InvalidOperationException("Attempt to calculate star width on a non-star column.");

            var width = (availableWidth / totalStars) * Width.Value;
            _starWidth = CoerceActualWidth(width);
            _starWidthWasConstrained = !DoubleUtils.AreClose(_starWidth, width);
        }

        bool IUpdateColumnLayout.CommitActualWidth()
        {
            var width = Width.GridUnitType switch
            {
                GridUnitType.Auto => double.IsNaN(_autoWidth) ? CoerceActualWidth(0) : _autoWidth,
                GridUnitType.Pixel => CoerceActualWidth(Width.Value),
                GridUnitType.Star => _starWidth,
                _ => throw new NotSupportedException(),
            };

            var oldWidth = ActualWidth;
            ActualWidth = width;
            _starWidthWasConstrained = false;

            if (double.IsNaN(oldWidth) && double.IsNaN(ActualWidth))
                return false;

            return !DoubleUtils.AreClose(oldWidth, ActualWidth);
        }

        bool IUpdateColumnLayout.CommitActualWidth(double widthOverride)
        {
            var width = CoerceActualWidth(widthOverride);
            var oldWidth = ActualWidth;
            ActualWidth = width;
            _starWidthWasConstrained = false;

            if (double.IsNaN(oldWidth) && double.IsNaN(ActualWidth))
                return false;

            return !DoubleUtils.AreClose(oldWidth, ActualWidth);
        }

        void IUpdateColumnLayout.SetWidth(GridLength width) => SetWidth(width);

        private double CoerceActualWidth(double width)
        {
            width = Options.MinWidth.GridUnitType switch
            {
                GridUnitType.Auto => Math.Max(width, _autoWidth),
                GridUnitType.Pixel => Math.Max(width, Options.MinWidth.Value),
                GridUnitType.Star => throw new NotImplementedException(),
                _ => width
            };

            return Options.MaxWidth?.GridUnitType switch
            {
                GridUnitType.Auto => Math.Min(width, _autoWidth),
                GridUnitType.Pixel => Math.Min(width, Options.MaxWidth.Value.Value),
                GridUnitType.Star => throw new NotImplementedException(),
                _ => width
            };
        }

        private double CoerceMeasuredWidth(double width)
        {
            // Auto min/max constraints are derived from the measured width itself. Applying them
            // while _autoWidth is still NaN creates a circular NaN that can never initialize.
            width = Options.MinWidth.GridUnitType switch
            {
                GridUnitType.Auto => width,
                GridUnitType.Pixel => Math.Max(width, Options.MinWidth.Value),
                GridUnitType.Star => throw new NotImplementedException(),
                _ => width
            };

            return Options.MaxWidth?.GridUnitType switch
            {
                GridUnitType.Auto => width,
                GridUnitType.Pixel => Math.Min(width, Options.MaxWidth.Value.Value),
                GridUnitType.Star => throw new NotImplementedException(),
                _ => width
            };
        }

        private void SetWidth(GridLength width)
        {
            Width = width;

            if (width.IsAbsolute)
                ActualWidth = width.Value;
        }

        private static double NonNaN(double v) => double.IsNaN(v) ? 0 : v;
    }
}
