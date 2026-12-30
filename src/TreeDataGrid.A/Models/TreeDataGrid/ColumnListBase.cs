using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Utilities;
using TreeDataGrid.Controls.A.Utils;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal interface IColumnFittingPolicy
    {
        TreeDataGridColumnFittingMode FittingMode { get; set; }
        bool IsUserResized(IColumn column);
        void MarkUserResized(int columnIndex);
        void ClearUserResized(int columnIndex);
    }

    internal interface IAutoWidthProvider
    {
        double MeasuredAutoWidth { get; }
    }

    internal interface IColumnMetadataNotifier
    {
        event Action<IColumn, string>? CellMetadataChanged;
    }

    internal interface IColumnViewportEstimator
    {
        (int index, double position) GetOrEstimateColumnAt(
            double viewportStart,
            double viewportEnd,
            int itemCount,
            double realizedStart,
            int firstRealizedIndex,
            ref double estimatedElementSize);

        double EstimateElementSize();
    }

    /// <summary>
    /// An implementation of <see cref="IColumns"/> that stores its columns in a list.
    /// </summary>
    public class ColumnListBase<TColumn> : NotifyingListBase<TColumn>, IColumns,
        IColumnLayoutBatch, IColumnViewportEstimator, IColumnFittingPolicy, IColumnMetadataNotifier where TColumn : class, IColumn
    {
        private int _actualWidthBatchDepth;
        private bool _actualWidthBatchNeedsFinalMeasure;
        private bool _initialized;
        private bool _columnWidthsDirty = true;
        private readonly List<(double min, double max)> _committedConstraints = new();
        private List<double>? _lastMeasuredWidths;
        private List<double>? _committedNaturalWidths;
        private double _viewportWidth;
        private readonly List<double> _columnEnds = new();
        private bool _geometryDirty = true;
        private double _estimatedElementSize = -1;
        private TreeDataGridColumnFittingMode _fittingMode;
        private bool[]? _starLocked;
        private double[]? _nonStarTargets;
        private bool[]? _nonStarReduced;
        private HashSet<IColumn>? _userResizedColumns;
        private Action<IColumn, string>? _cellMetadataChanged;

        event Action<IColumn, string>? IColumnMetadataNotifier.CellMetadataChanged
        {
            add => _cellMetadataChanged += value;
            remove => _cellMetadataChanged -= value;
        }

        internal int UpdateColumnSizesCount { get; private set; }

        public TreeDataGridColumnFittingMode FittingMode
        {
            get => _fittingMode;
            set
            {
                if (_fittingMode != value)
                {
                    _fittingMode = value;
                    if (_fittingMode == TreeDataGridColumnFittingMode.FitToViewport)
                        EnsureFitToViewportTracking();
                    _columnWidthsDirty = true;
                    _geometryDirty = true;
                    if (_initialized)
                        UpdateColumnSizes();
                }
            }
        }

        bool IColumnFittingPolicy.IsUserResized(IColumn column) =>
            _userResizedColumns is not null && _userResizedColumns.Contains(column);

        void IColumnFittingPolicy.MarkUserResized(int columnIndex)
        {
            if ((uint)columnIndex < (uint)Count)
            {
                _userResizedColumns ??= new HashSet<IColumn>(ReferenceEqualityComparer.Instance);
                if (_userResizedColumns.Add(this[columnIndex]))
                {
                    _columnWidthsDirty = true;
                    if (_fittingMode == TreeDataGridColumnFittingMode.FitToViewport && _initialized)
                        UpdateColumnSizes();
                }
            }
        }

        void IColumnFittingPolicy.ClearUserResized(int columnIndex)
        {
            if ((uint)columnIndex < (uint)Count &&
                _userResizedColumns is not null &&
                _userResizedColumns.Remove(this[columnIndex]))
            {
                _columnWidthsDirty = true;
                if (_fittingMode == TreeDataGridColumnFittingMode.FitToViewport && _initialized)
                    UpdateColumnSizes();
            }
        }

        private void EnsureFitToViewportTracking()
        {
            if (_lastMeasuredWidths is not null)
                return;

            _lastMeasuredWidths = new List<double>(Count);
            _committedNaturalWidths = new List<double>(Count);
            for (var i = 0; i < Count; ++i)
            {
                var column = this[i];
                var autoWidth = column.Width.IsAuto && column is IAutoWidthProvider provider
                    ? provider.MeasuredAutoWidth
                    : double.NaN;
                _lastMeasuredWidths.Add(autoWidth);
                _committedNaturalWidths.Add(double.NaN);
            }
        }

        public event EventHandler? LayoutInvalidated;

        public void AddRange(IEnumerable<TColumn> items)
        {
            foreach (var item in items)
                Add(item);
        }

        public Size CellMeasured(int columnIndex, int rowIndex, Size size)
        {
            var column = (IUpdateColumnLayout)this[columnIndex];
            _initialized = true;
            var measuredWidth = column.CellMeasured(size.Width, rowIndex);

            double baselineWidth;
            if (_fittingMode == TreeDataGridColumnFittingMode.FitToViewport &&
                column.Width.IsAuto &&
                _committedNaturalWidths is not null)
            {
                if (!double.IsNaN(measuredWidth))
                    _lastMeasuredWidths![columnIndex] = measuredWidth;

                var committedNatural = _committedNaturalWidths[columnIndex];
                baselineWidth = !double.IsNaN(committedNatural) ? committedNatural : column.ActualWidth;
            }
            else
            {
                baselineWidth = column.ActualWidth;
            }

            var committed = _committedConstraints[columnIndex];

            if (!WidthsEqual(measuredWidth, baselineWidth) ||
                !WidthsEqual(committed.min, column.MinActualWidth) ||
                !WidthsEqual(committed.max, column.MaxActualWidth))
            {
                _columnWidthsDirty = true;
            }

            return new Size(measuredWidth, size.Height);
        }

        public (int index, double x) GetColumnAt(double x)
        {
            EnsureGeometry();

            // Upper bound skips zero-width columns and preserves exclusive right edges.
            var low = 0;
            var high = _columnEnds.Count;
            while (low < high)
            {
                var middle = low + ((high - low) / 2);
                if (_columnEnds[middle] <= x)
                    low = middle + 1;
                else
                    high = middle;
            }

            if (x >= 0 && low < _columnEnds.Count && x < _columnEnds[low])
                return (low, low == 0 ? 0 : _columnEnds[low - 1]);

            return (-1, -1);
        }

        (int index, double position) IColumnViewportEstimator.GetOrEstimateColumnAt(
            double viewportStartU,
            double viewportEndU,
            int itemCount,
            double startU,
            int firstIndex,
            ref double estimatedElementSizeU)
        {
            // We have no elements, nothing to do here.
            if (itemCount <= 0)
                return (-1, 0);

            // If we're at 0 then display the first item.
            if (DoubleUtils.IsZero(viewportStartU))
                return (0, 0);

            var u = startU;

            for (var i = 0; i < Count; ++i)
            {
                var size = this[i].ActualWidth;

                // A zero-width Auto column has not provided a useful viewport anchor yet.
                // Falling back to the measured-width estimate keeps large horizontal jumps
                // accurate while still allowing zero to reserve its configured minimum width.
                if (double.IsNaN(size) || size <= 0)
                    break;

                var endU = u + size;

                if (endU > viewportStartU && u < viewportEndU)
                    return (firstIndex + i, u);

                u = endU;
            }

            // We don't have any realized elements in the requested viewport, or can't rely on
            // StartU being valid. Estimate the index using only the estimated size. First,
            // estimate the element size, using defaultElementSizeU if we don't have any realized
            // elements.
            var estimatedSize = ((IColumnViewportEstimator)this).EstimateElementSize() switch
            {
                -1 => estimatedElementSizeU,
                var v => v,
            };

            // Store the estimated size for the next layout pass.
            estimatedElementSizeU = estimatedSize;

            // Estimate the element at the start of the viewport.
            var index = Math.Min((int)(viewportStartU / estimatedSize), itemCount - 1);
            return (index, index * estimatedSize);
        }

        double IColumnViewportEstimator.EstimateElementSize()
        {
            EnsureGeometry();
            return _estimatedElementSize;
        }

        private void EnsureGeometry()
        {
            if (!_geometryDirty)
                return;

            _columnEnds.Clear();
            var end = 0.0;
            var total = 0.0;
            var measuredCount = 0;
            var knownPrefix = true;
            for (var i = 0; i < Count; ++i)
            {
                var width = this[i].ActualWidth;
                // Positions beyond an unmeasured column are unknown. The average still
                // includes measured columns beyond that point, as in the uncached estimator.
                knownPrefix &= !double.IsNaN(width) && width >= 0;
                if (knownPrefix)
                {
                    end += width;
                    _columnEnds.Add(end);
                }
                if (!double.IsNaN(width) && width > 0)
                {
                    total += width;
                    ++measuredCount;
                }
            }

            _estimatedElementSize = measuredCount > 0 ? total / measuredCount : -1;
            _geometryDirty = false;
        }

        private void SubscribeColumn(IColumn column) =>
            WeakEventHandlerManager.Subscribe<INotifyPropertyChanged, PropertyChangedEventArgs, ColumnListBase<TColumn>>(
                column, nameof(column.PropertyChanged), OnColumnPropertyChanged);

        private void UnsubscribeColumn(IColumn column) =>
            WeakEventHandlerManager.Unsubscribe<PropertyChangedEventArgs, ColumnListBase<TColumn>>(
                column, nameof(column.PropertyChanged), OnColumnPropertyChanged);

        private void OnColumnPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(IColumn.ActualWidth))
                _geometryDirty = true;

            if (_cellMetadataChanged is not null &&
                sender is IColumn column &&
                (string.IsNullOrEmpty(e.PropertyName) ||
                 e.PropertyName == nameof(IColumn.CellClasses) ||
                 e.PropertyName == nameof(IColumn.CellTheme)))
            {
                _cellMetadataChanged.Invoke(column, e.PropertyName ?? string.Empty);
            }
        }

        public double GetEstimatedWidth(double constraint)
        {
            var hasStar = false;
            var totalMeasured = 0.0;
            var measuredCount = 0;
            var unmeasuredCount = 0;

            for (var i = 0; i < Count; ++i)
            {
                var column = (IUpdateColumnLayout)this[i];

                if (column.Width.IsStar)
                {
                    hasStar = true;
                    totalMeasured += column.MinActualWidth;
                }
                else if (!double.IsNaN(column.ActualWidth))
                {
                    totalMeasured += column.ActualWidth;
                    ++measuredCount;
                }
                else
                    ++unmeasuredCount;
            }

            // If there are star columns, and all measured columns fit within the available space
            // then we will fill the available space.
            if (hasStar && !double.IsInfinity(constraint) && totalMeasured < constraint)
                return constraint;

            // If there are a mix of measured and unmeasured columns then use the measured columns
            // to estimate the size of the unmeasured columns.
            if (measuredCount > 0 && unmeasuredCount > 0)
            {
                var estimated = (totalMeasured / measuredCount) * unmeasuredCount;
                return totalMeasured + estimated;
            }

            return totalMeasured;
        }

        public void CommitActualWidths()
        {
            if (_actualWidthBatchDepth == 0 && _columnWidthsDirty)
                UpdateColumnSizes();
        }

        public void SetColumnWidth(int columnIndex, GridLength width)
        {
            var column = this[columnIndex];

            if (width != column.Width)
            {
                ((IUpdateColumnLayout)column).SetWidth(width);
                if (_lastMeasuredWidths is not null)
                {
                    _lastMeasuredWidths[columnIndex] = double.NaN;
                    _committedNaturalWidths![columnIndex] = double.NaN;
                }
                _columnWidthsDirty = true;
                LayoutInvalidated?.Invoke(this, EventArgs.Empty);
                UpdateColumnSizes();
            }
        }

        internal void InvalidateColumnLayout()
        {
            _columnWidthsDirty = true;
            _geometryDirty = true;
            LayoutInvalidated?.Invoke(this, EventArgs.Empty);
            UpdateColumnSizes();
        }

        public void ViewportChanged(Rect viewport)
        {
            if (!DoubleUtils.AreClose(_viewportWidth, viewport.Width))
            {
                _viewportWidth = viewport.Width;
                _columnWidthsDirty = true;
                if (_initialized)
                    UpdateColumnSizes();
            }
        }

        IColumn IReadOnlyList<IColumn>.this[int index] => this[index];
        IEnumerator<IColumn> IEnumerable<IColumn>.GetEnumerator() => GetEnumerator();

        bool IColumnLayoutBatch.IsActualWidthCommitDeferred => _actualWidthBatchDepth > 0;

        void IColumnLayoutBatch.BeginActualWidthBatch()
        {
            if (_actualWidthBatchDepth++ == 0)
                _actualWidthBatchNeedsFinalMeasure = false;
        }

        bool IColumnLayoutBatch.EndActualWidthBatch()
        {
            if (_actualWidthBatchDepth <= 0)
                throw new InvalidOperationException("No column width batch is active.");

            if (--_actualWidthBatchDepth > 0)
                return false;

            try
            {
                if (_columnWidthsDirty)
                    UpdateColumnSizes();
                return _actualWidthBatchNeedsFinalMeasure;
            }
            finally
            {
                _actualWidthBatchNeedsFinalMeasure = false;
            }
        }

        void IColumnLayoutBatch.RequestFinalMeasure() =>
            _actualWidthBatchNeedsFinalMeasure = true;

        protected override void ClearItems()
        {
            _columnWidthsDirty = true;
            _geometryDirty = true;
            foreach (var column in this)
                UnsubscribeColumn(column);
            _userResizedColumns?.Clear();
            _committedConstraints.Clear();
            _lastMeasuredWidths?.Clear();
            _committedNaturalWidths?.Clear();
            base.ClearItems();
        }

        protected override void InsertItem(int index, TColumn item)
        {
            _columnWidthsDirty = true;
            _geometryDirty = true;
            SubscribeColumn(item);
            _committedConstraints.Insert(index, (double.NaN, double.NaN));
            if (_lastMeasuredWidths is not null)
            {
                _lastMeasuredWidths.Insert(index, double.NaN);
                _committedNaturalWidths!.Insert(index, double.NaN);
            }
            base.InsertItem(index, item);
        }

        protected override void MoveItem(int oldIndex, int newIndex)
        {
            if ((uint)oldIndex >= (uint)Count)
                throw new ArgumentOutOfRangeException(nameof(oldIndex));
            if ((uint)newIndex >= (uint)Count)
                throw new ArgumentOutOfRangeException(nameof(newIndex));

            // Keep the constraint snapshots aligned before the collection-changed event is raised,
            // so synchronous listeners always observe a consistent column list.
            CheckReentrancy();
            _geometryDirty = true;
            var constraints = _committedConstraints[oldIndex];
            _committedConstraints.RemoveAt(oldIndex);
            _committedConstraints.Insert(newIndex, constraints);
            if (_lastMeasuredWidths is not null)
            {
                var measured = _lastMeasuredWidths[oldIndex];
                _lastMeasuredWidths.RemoveAt(oldIndex);
                _lastMeasuredWidths.Insert(newIndex, measured);
                var committedNatural = _committedNaturalWidths![oldIndex];
                _committedNaturalWidths.RemoveAt(oldIndex);
                _committedNaturalWidths.Insert(newIndex, committedNatural);
            }
            _columnWidthsDirty = true;
            base.MoveItem(oldIndex, newIndex);
        }

        protected override void RemoveItem(int index)
        {
            _columnWidthsDirty = true;
            _geometryDirty = true;
            _userResizedColumns?.Remove(this[index]);
            UnsubscribeColumn(this[index]);
            _committedConstraints.RemoveAt(index);
            if (_lastMeasuredWidths is not null)
            {
                _lastMeasuredWidths.RemoveAt(index);
                _committedNaturalWidths!.RemoveAt(index);
            }
            base.RemoveItem(index);
        }

        protected override void SetItem(int index, TColumn item)
        {
            _columnWidthsDirty = true;
            _geometryDirty = true;
            _userResizedColumns?.Remove(this[index]);
            UnsubscribeColumn(this[index]);
            SubscribeColumn(item);
            _committedConstraints[index] = (double.NaN, double.NaN);
            if (_lastMeasuredWidths is not null)
            {
                _lastMeasuredWidths[index] = double.NaN;
                _committedNaturalWidths![index] = double.NaN;
            }
            base.SetItem(index, item);
        }

        private void UpdateColumnSizes()
        {
            if (!_columnWidthsDirty)
                return;

            _columnWidthsDirty = false;
            ++UpdateColumnSizesCount;
            // Custom columns may commit widths without raising PropertyChanged.
            _geometryDirty = true;
            var totalStars = 0.0;
            var availableSpace = _viewportWidth;
            var invalidated = false;

            if (_fittingMode == TreeDataGridColumnFittingMode.FitToViewport)
            {
                UpdateFitToViewportNonStarColumns(ref availableSpace, out totalStars, ref invalidated);
            }
            else
            {
                // Standard mode: commit non-star columns in one pass without FitToViewport tracking arrays.
                for (var i = 0; i < Count; ++i)
                {
                    var column = (IUpdateColumnLayout)this[i];
                    if (!column.Width.IsStar)
                    {
                        invalidated |= column.CommitActualWidth();
                        availableSpace -= NotNaN(column.ActualWidth);
                    }
                    else
                    {
                        totalStars += column.Width.Value;
                    }
                }
            }

            if (totalStars > 0)
            {
                // Size the star columns using exact water-filling iterative min/max constraint resolution.
                var remainingSpace = Math.Max(0, availableSpace);
                var remainingStars = totalStars;
                var hasLocks = false;

                while (DoubleUtils.GreaterThan(remainingStars, 0))
                {
                    var iterationSpace = Math.Max(0, remainingSpace);
                    var iterationStars = remainingStars;
                    var newlyConstrained = false;
                    var clampedTotal = 0.0;

                    for (var i = 0; i < Count; ++i)
                    {
                        if (hasLocks && _starLocked![i])
                            continue;

                        var column = (IUpdateColumnLayout)this[i];
                        if (!column.Width.IsStar)
                            continue;

                        column.CalculateStarWidth(iterationSpace, iterationStars);
                        var candidate = GetConstrainedStarWidth(column, iterationSpace, iterationStars);
                        clampedTotal += candidate;
                        if (column.StarWidthWasConstrained)
                            newlyConstrained = true;
                    }

                    if (!newlyConstrained || !DoubleUtils.GreaterThan(iterationSpace, 0))
                        break;

                    var lockMinOnly = DoubleUtils.GreaterThan(clampedTotal, iterationSpace);
                    var lockMaxOnly = DoubleUtils.GreaterThan(iterationSpace, clampedTotal);
                    if (!lockMinOnly && !lockMaxOnly)
                        break;

                    if (!hasLocks)
                    {
                        if (_starLocked is null || _starLocked.Length < Count)
                            _starLocked = new bool[Count];
                        else
                            Array.Clear(_starLocked, 0, Count);
                        hasLocks = true;
                    }

                    var lockedAny = false;
                    for (var i = 0; i < Count; ++i)
                    {
                        if (_starLocked![i])
                            continue;

                        var column = (IUpdateColumnLayout)this[i];
                        if (!column.Width.IsStar || !column.StarWidthWasConstrained)
                            continue;

                        var candidate = GetConstrainedStarWidth(column, iterationSpace, iterationStars);
                        var unconstrained = (iterationSpace / iterationStars) * column.Width.Value;
                        var isClampedAtMin = DoubleUtils.GreaterThan(candidate, unconstrained);
                        var isClampedAtMax = DoubleUtils.GreaterThan(unconstrained, candidate);

                        if ((lockMinOnly && isClampedAtMin) || (lockMaxOnly && isClampedAtMax))
                        {
                            _starLocked[i] = true;
                            remainingSpace -= candidate;
                            remainingStars -= column.Width.Value;
                            lockedAny = true;
                        }
                    }

                    if (!lockedAny)
                        break;
                }

                // Finally commit the star column widths.
                for (var i = 0; i < Count; ++i)
                {
                    var column = (IUpdateColumnLayout)this[i];

                    if (column.Width.IsStar)
                    {
                        invalidated |= column.CommitActualWidth();
                        if (_committedNaturalWidths is not null)
                            _committedNaturalWidths[i] = column.ActualWidth;
                    }
                }
            }

            for (var i = 0; i < Count; ++i)
            {
                var column = (IUpdateColumnLayout)this[i];
                _committedConstraints[i] = (column.MinActualWidth, column.MaxActualWidth);
            }

            _geometryDirty = true;
            if (invalidated)
            {
                LayoutInvalidated?.Invoke(this, EventArgs.Empty);
            }
        }

        private void UpdateFitToViewportNonStarColumns(ref double availableSpace, out double totalStars, ref bool invalidated)
        {
            EnsureFitToViewportTracking();
            totalStars = 0.0;
            var starMinTotal = 0.0;

            if (_nonStarTargets is null || _nonStarTargets.Length < Count)
            {
                _nonStarTargets = new double[Count];
                _nonStarReduced = new bool[Count];
            }

            // First determine natural widths for all non-star columns without oscillating ActualWidth,
            // and accumulate star totals for star-width columns.
            for (var i = 0; i < Count; ++i)
            {
                var column = (IUpdateColumnLayout)this[i];
                _nonStarReduced![i] = false;

                if (!column.Width.IsStar)
                {
                    var naturalWidth = ResolveNaturalNonStarWidth(column, i);
                    _nonStarTargets[i] = naturalWidth;
                    _committedNaturalWidths![i] = naturalWidth;
                    availableSpace -= naturalWidth;
                }
                else
                {
                    _nonStarTargets[i] = double.NaN;
                    totalStars += column.Width.Value;
                    starMinTotal += NotNaN(column.MinActualWidth);
                }
            }

            if (totalStars > 0 &&
                DoubleUtils.GreaterThan(_viewportWidth, 0) &&
                DoubleUtils.GreaterThan(starMinTotal, availableSpace))
            {
                var deficit = starMinTotal - availableSpace;

                for (var i = Count - 1; i >= 0 && DoubleUtils.GreaterThan(deficit, 0); --i)
                {
                    var column = (IUpdateColumnLayout)this[i];
                    if (column.Width.IsStar ||
                        column.CanUserResize == false ||
                        (_userResizedColumns is not null && _userResizedColumns.Contains(column)))
                    {
                        continue;
                    }

                    var currentWidth = _nonStarTargets[i];
                    var minWidth = NotNaN(column.MinActualWidth);
                    var reducible = currentWidth - minWidth;

                    if (DoubleUtils.GreaterThan(reducible, 0))
                    {
                        var reduction = Math.Min(reducible, deficit);
                        _nonStarTargets[i] = currentWidth - reduction;
                        _nonStarReduced![i] = true;
                        availableSpace += reduction;
                        deficit -= reduction;
                    }
                }
            }

            // Commit each non-star column once at its final width (avoiding natural -> shrunk oscillation).
            for (var i = 0; i < Count; ++i)
            {
                var column = (IUpdateColumnLayout)this[i];
                if (!column.Width.IsStar)
                {
                    var previousActual = column.ActualWidth;
                    if (_nonStarReduced![i])
                    {
                        column.CommitActualWidth(_nonStarTargets[i]);
                    }
                    else
                    {
                        column.CommitActualWidth();
                    }

                    var committedActual = NotNaN(column.ActualWidth);
                    if (!WidthsEqual(committedActual, _nonStarTargets[i]))
                    {
                        // Reconcile available space if a custom column committed a width differing from target.
                        availableSpace += _nonStarTargets[i] - committedActual;
                        if (!_nonStarReduced[i])
                            _committedNaturalWidths![i] = committedActual;
                    }

                    if (!WidthsEqual(previousActual, column.ActualWidth))
                        invalidated = true;
                }
            }
        }

        private double ResolveNaturalNonStarWidth(IUpdateColumnLayout column, int index)
        {
            var min = NotNaN(column.MinActualWidth);
            var max = double.IsNaN(column.MaxActualWidth) ? double.PositiveInfinity : column.MaxActualWidth;
            if (max < min)
                max = min;

            if (column.Width.IsAbsolute)
                return Math.Clamp(column.Width.Value, min, max);

            if (_lastMeasuredWidths is not null)
            {
                var measured = _lastMeasuredWidths[index];
                if (!double.IsNaN(measured))
                    return Math.Clamp(measured, min, max);
            }

            if (column is IAutoWidthProvider autoWidthProvider)
            {
                var autoWidth = autoWidthProvider.MeasuredAutoWidth;
                if (!double.IsNaN(autoWidth))
                    return Math.Clamp(autoWidth, min, max);
                return min;
            }

            if (!double.IsNaN(column.ActualWidth))
                return Math.Clamp(column.ActualWidth, min, max);

            return min;
        }

        private static double NotNaN(double v) => double.IsNaN(v) ? 0 : v;

        private static double GetConstrainedStarWidth(
            IUpdateColumnLayout column,
            double availableSpace,
            double totalStars)
        {
            var min = NotNaN(column.MinActualWidth);
            var max = double.IsNaN(column.MaxActualWidth) ? double.PositiveInfinity : column.MaxActualWidth;
            if (max < min)
                max = min;

            var width = (availableSpace / totalStars) * column.Width.Value;
            return Math.Clamp(width, min, max);
        }

        private static bool WidthsEqual(double x, double y) =>
            x.Equals(y) || DoubleUtils.AreClose(x, y);
    }
}
