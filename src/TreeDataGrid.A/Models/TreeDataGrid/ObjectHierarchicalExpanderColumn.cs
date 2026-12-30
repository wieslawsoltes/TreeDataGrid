using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Styling;
using TreeDataGrid.Controls.A.Experimental.Data;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal class ObjectHierarchicalExpanderColumn : NotifyingBase, IColumn<object>, IExpanderColumn<object>,
        IUpdateColumnLayout, IColumnMeasurementOptions, IExpanderColumnInnerProvider, IColumnCellClassesProvider, IAutoWidthProvider, IDisposable
    {
        private readonly IColumn<object> _inner;
        private readonly Func<object, IEnumerable<object>?> _childSelector;
        private readonly Func<object, bool>? _hasChildrenSelector;
        private readonly Func<object, object>[]? _hasChildrenLinks;
        private readonly Func<object, bool>? _isExpandedGetter;
        private readonly Action<object, bool>? _isExpandedSetter;
        private readonly Func<object, object>[]? _isExpandedLinks;
        private readonly IDisposable? _childrenAccessor;
        private readonly IDisposable? _hasChildrenAccessor;
        private readonly IDisposable? _isExpandedAccessor;
        private double _actualWidth = double.NaN;

        public ObjectHierarchicalExpanderColumn(
            IColumn<object> inner,
            Func<object, IEnumerable<object>?> childSelector,
            Func<object, bool>? hasChildrenSelector,
            Func<object, bool>? isExpandedGetter,
            Action<object, bool>? isExpandedSetter,
            Func<object, object>[]? hasChildrenLinks,
            Func<object, object>[]? isExpandedLinks,
            IDisposable? childrenAccessor = null,
            IDisposable? hasChildrenAccessor = null,
            IDisposable? isExpandedAccessor = null)
        {
            _inner = inner;
            _inner.PropertyChanged += OnInnerPropertyChanged;
            _childSelector = childSelector;
            _hasChildrenSelector = hasChildrenSelector;
            _hasChildrenLinks = hasChildrenLinks;
            _isExpandedGetter = isExpandedGetter;
            _isExpandedSetter = isExpandedSetter;
            _isExpandedLinks = isExpandedLinks;
            _childrenAccessor = childrenAccessor;
            _hasChildrenAccessor = hasChildrenAccessor;
            _isExpandedAccessor = isExpandedAccessor;
            _actualWidth = inner.ActualWidth;
        }

        public double ActualWidth
        {
            get => _actualWidth;
            private set => RaiseAndSetIfChanged(ref _actualWidth, value);
        }

        public bool? CanUserResize => _inner.CanUserResize;
        public object? Header => _inner.Header;
        public GridLength Width => _inner.Width;
        public bool IsVisible { get => _inner.IsVisible; set => _inner.IsVisible = value; }
        public IDataTemplate? HeaderTemplate => _inner.HeaderTemplate;
        public string? AutomationId => _inner.AutomationId;
        public string? CellClasses => _inner.CellClasses;
        public ControlTheme? CellTheme => _inner.CellTheme;
        public string? SortMemberPath => _inner.SortMemberPath;
        public bool AllowTriStateSorting => _inner.AllowTriStateSorting;
        public bool CanUserSort => _inner.CanUserSort;

        public ListSortDirection? SortDirection
        {
            get => _inner.SortDirection;
            set => _inner.SortDirection = value;
        }

        public object? Tag
        {
            get => _inner.Tag;
            set => _inner.Tag = value;
        }

        public IColumn<object> Inner => _inner;
        IColumn IExpanderColumnInnerProvider.InnerColumn => _inner;
        string[]? IColumnCellClassesProvider.ParsedCellClasses => (_inner as IColumnCellClassesProvider)?.ParsedCellClasses;
        double IAutoWidthProvider.MeasuredAutoWidth => (_inner as IAutoWidthProvider)?.MeasuredAutoWidth ?? double.NaN;

        public void Dispose()
        {
            _inner.PropertyChanged -= OnInnerPropertyChanged;
            _childrenAccessor?.Dispose();
            _hasChildrenAccessor?.Dispose();
            _isExpandedAccessor?.Dispose();
            (_inner as IDisposable)?.Dispose();
        }
        double IUpdateColumnLayout.MinActualWidth => ((IUpdateColumnLayout)_inner).MinActualWidth;
        double IUpdateColumnLayout.MaxActualWidth => ((IUpdateColumnLayout)_inner).MaxActualWidth;
        bool IUpdateColumnLayout.StarWidthWasConstrained => ((IUpdateColumnLayout)_inner).StarWidthWasConstrained;
        bool IColumnMeasurementOptions.RequiresUnconstrainedWidthMeasurement =>
            _inner is not IColumnMeasurementOptions options ||
            options.RequiresUnconstrainedWidthMeasurement;

        public ICell CreateCell(IRow<object> row)
        {
            if (row is HierarchicalRow<object> hierarchicalRow)
            {
                var showExpander = new ShowExpanderObservable<object>(
                    _childSelector,
                    _hasChildrenSelector is null ? null : CreateBinding(_hasChildrenSelector, null, _hasChildrenLinks),
                    hierarchicalRow.Model);
                var isExpanded = _isExpandedGetter is null
                    ? null
                    : CreateBinding(_isExpandedGetter, _isExpandedSetter, _isExpandedLinks).Instance(hierarchicalRow.Model);
                return new ExpanderCell<object>(_inner.CreateCell(hierarchicalRow), hierarchicalRow, showExpander, isExpanded);
            }

            throw new NotSupportedException();
        }

        public bool HasChildren(object model)
        {
            return _hasChildrenSelector?.Invoke(model) ?? _childSelector(model) is { } children && System.Linq.Enumerable.Any(children);
        }

        public IEnumerable<object>? GetChildModels(object model)
        {
            return _childSelector(model);
        }

        public Comparison<object?>? GetComparison(ListSortDirection direction)
        {
            return _inner.GetComparison(direction);
        }

        void IExpanderColumn<object>.SetModelIsExpanded(IExpanderRow<object> row)
        {
            _isExpandedSetter?.Invoke(row.Model, row.IsExpanded);
        }

        double IUpdateColumnLayout.CellMeasured(double width, int rowIndex)
        {
            return ((IUpdateColumnLayout)_inner).CellMeasured(width, rowIndex);
        }

        bool IUpdateColumnLayout.CommitActualWidth()
        {
            var result = ((IUpdateColumnLayout)_inner).CommitActualWidth();
            ActualWidth = _inner.ActualWidth;
            return result;
        }

        bool IUpdateColumnLayout.CommitActualWidth(double widthOverride)
        {
            var result = ((IUpdateColumnLayout)_inner).CommitActualWidth(widthOverride);
            ActualWidth = _inner.ActualWidth;
            return result;
        }

        void IUpdateColumnLayout.CalculateStarWidth(double availableWidth, double totalStars)
        {
            ((IUpdateColumnLayout)_inner).CalculateStarWidth(availableWidth, totalStars);
            ActualWidth = _inner.ActualWidth;
        }

        void IUpdateColumnLayout.SetWidth(GridLength width)
        {
            ((IUpdateColumnLayout)_inner).SetWidth(width);

            if (width.IsAbsolute)
                ActualWidth = width.Value;
        }

        private static TypedBinding<object, bool> CreateBinding(
            Func<object, bool> read,
            Action<object, bool>? write,
            Func<object, object>[]? links)
        {
            return new TypedBinding<object, bool>
            {
                Read = read,
                Write = write,
                Links = links is { Length: > 0 } ? links : new Func<object, object>[] { x => x },
            };
        }

        private void OnInnerPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(CanUserResize) ||
                e.PropertyName == nameof(Header) ||
                e.PropertyName == nameof(SortDirection) ||
                e.PropertyName == nameof(Width) ||
                e.PropertyName == nameof(IsVisible) ||
                e.PropertyName == nameof(HeaderTemplate) ||
                e.PropertyName == nameof(AutomationId) ||
                e.PropertyName == nameof(CellClasses) ||
                e.PropertyName == nameof(CellTheme) ||
                e.PropertyName == nameof(SortMemberPath))
            {
                RaisePropertyChanged(e);
            }
        }
    }
}
