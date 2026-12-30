using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno.Presentation;
using TreeDataGrid.Controls.Uno.Primitives;
using Windows.Foundation;
using UI = TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using GridLength = Microsoft.UI.Xaml.GridLength;

namespace TreeDataGridUnoSample;

/// <summary>Checks that vertical range changes do not dirty unaffected cell subtrees.</summary>
internal static class ViewportMeasurementRuntimeChecks
{
    public static async Task RunAsync(TreeDataGrid.Controls.Uno.TreeDataGrid grid)
    {
        grid.Model = null;
        var previousFactory = grid.ElementFactory;
        var previousOptions = grid.PresentationOptions;
        var previousWidth = grid.Width;
        var previousHeight = grid.Height;
        var previousRowHeight = grid.RowHeight;
        var previousResize = grid.CanUserResizeColumns;
        var factory = new CountingFactory();
        var columnMeasurements = new Dictionary<int, int>();
        var presentationOptions = new TreeDataGridPresentationOptions();
        presentationOptions.Columns["MeasureCount"] = column => new MeasurementColumn(
            (TreeDataGrid.Abstractions.Models.ValueColumn<Item, string?>)column, columnMeasurements);
        var items = new ObservableCollection<Item>(
            Enumerable.Range(0, 1000).Select(index => new Item($"Row {index}")));
        using var source = new FlatTreeDataGridSource<Item>(items);
        for (var column = 0; column < 16; ++column)
            TreeDataGrid.Controls.Uno.TreeDataGridSourceExtensions.WithTextColumn(source, $"Column {column}", x => x.Name,
                options => { options.Width = new GridLength(100); options.IsReadOnly = true; });
        source.Columns[0].PresentationKey = "MeasureCount";
        try
        {
            grid.Width = 440;
            grid.Height = 260;
            grid.RowHeight = 28;
            grid.ElementFactory = factory;
            grid.PresentationOptions = presentationOptions;
            grid.Model = source;
            await Settle();
            grid.Scroll!.ChangeView(0, 280, null, true);
            await Settle();
            var retained = grid.RowsPresenter!.RealizedCells.OfType<CountingTextCell>()
                .ToDictionary(cell => cell, cell => (cell.RowModel, cell.ColumnIndex, cell.Measures));
            Check(retained.Count > 0, "The measurement fixture did not realize counting cells.");

            var previousMeasurements = new Dictionary<int, int>(columnMeasurements);
            grid.Scroll.ChangeView(null, 308, null, true);
            await Settle();
            var unchanged = grid.RowsPresenter.RealizedCells.OfType<CountingTextCell>()
                .Where(cell => retained.TryGetValue(cell, out var old) &&
                    ReferenceEquals(old.RowModel, cell.RowModel) && old.ColumnIndex == cell.ColumnIndex)
                .ToArray();
            Check(unchanged.Length > 0, "The vertical shift did not preserve any row/cell identities.");
            var unnecessary = unchanged.Sum(cell => cell.Measures - retained[cell].Measures);
            Check(unnecessary == 0,
                $"Vertical-only scrolling remeasured {unnecessary} unchanged fixed-width cell subtrees.");
            var unnecessaryColumnMeasures = unchanged.Where(cell => cell.ColumnIndex == 0)
                .Sum(cell => columnMeasurements.GetValueOrDefault(cell.RowIndex) - previousMeasurements.GetValueOrDefault(cell.RowIndex));
            Check(unnecessaryColumnMeasures == 0,
                $"Vertical-only scrolling repeated {unnecessaryColumnMeasures} unchanged column measurement callbacks.");
            VerifyValues();

            // Move inside the already-realized first/last column boundaries.
            // Counting column callbacks detects redundant presenter passes even
            // when native Measure correctly caches each child constraint.
            grid.Scroll.ChangeView(7, null, null, true);
            await Settle();
            var horizontalMeasurements = new Dictionary<int, int>(columnMeasurements);
            var horizontalCells = grid.RowsPresenter.RealizedCells.ToArray();
            var horizontalHeaders = grid.ColumnHeadersPresenter!.RealizedHeaders.ToArray();
            grid.Scroll.ChangeView(9, null, null, true);
            await Settle();
            Check(Math.Abs(grid.Scroll.HorizontalOffset - 9) < 0.1, "The covered horizontal move did not execute.");
            var repeatedHorizontal = columnMeasurements.Sum(entry =>
                entry.Value - horizontalMeasurements.GetValueOrDefault(entry.Key));
            Check(repeatedHorizontal == 0,
                $"Covered horizontal scrolling repeated {repeatedHorizontal} cell/header column measurement callbacks.");
            Check(horizontalCells.All(cell => ReferenceEquals(cell, grid.TryGetCell(cell.ColumnIndex, cell.RowIndex))),
                "Covered horizontal scrolling replaced a retained cell.");
            Check(horizontalHeaders.All(header => ReferenceEquals(header, grid.ColumnHeadersPresenter.TryGetElement(header.ColumnIndex))),
                "Covered horizontal scrolling replaced a retained header.");
            VerifyValues();

            // Owner policies must still refresh without geometry changes.
            grid.CanUserResizeColumns = false;
            await Settle();
            Check(grid.ColumnHeadersPresenter.RealizedHeaders.All(header => !header.CanUserResize),
                "Disabling header resize was lost by viewport update coalescing.");
            grid.CanUserResizeColumns = true;
            await Settle();
            Check(grid.ColumnHeadersPresenter.RealizedHeaders.All(header => header.CanUserResize),
                "Enabling header resize was lost by viewport update coalescing.");

            // No-change viewport updates must not hide genuine content invalidation.
            var live = unchanged.First(cell => cell.ColumnIndex == 0);
            var before = live.Measures;
            ((Item)live.RowModel!).Name = "Updated after vertical scroll";
            await Settle();
            Check(live.Measures > before, "A live value change did not remeasure its retained native cell.");
            VerifyValues();

            before = live.Measures;
            source.Columns[0].Width = new TreeDataGrid.Abstractions.GridLength(140);
            await Settle();
            Check(live.Measures > before && Math.Abs(live.ActualWidth - 140) < 1,
                "Column resizing failed to invalidate retained cell geometry.");

            grid.Scroll.ChangeView(600, null, null, true);
            await Settle();
            VerifyValues();
            Check(grid.RowsPresenter.RealizedCells.Any(cell => cell.ColumnIndex >= 6),
                "Horizontal scrolling failed to realize the new column range.");
            Check(grid.RowsPresenter.RealizedCells.Count < 180,
                "Viewport optimization disabled bounded two-axis realization.");
            Console.WriteLine($"UNO_RUNTIME_VIEWPORT_MEASUREMENT_PASSED: retained={unchanged.Length}; verticalOnlyMeasures={unnecessary}; columnMeasurements={unnecessaryColumnMeasures}; coveredHorizontalCallbacks={repeatedHorizontal}; retained headers/cells, resize-policy, live content/width/horizontal changes preserved");
        }
        finally
        {
            grid.Model = null;
            grid.ElementFactory = previousFactory;
            grid.PresentationOptions = previousOptions;
            grid.RowHeight = previousRowHeight;
            grid.CanUserResizeColumns = previousResize;
            grid.Width = previousWidth;
            grid.Height = previousHeight;
        }

        void VerifyValues()
        {
            foreach (var cell in grid.RowsPresenter!.RealizedCells)
            {
                var model = items[cell.RowIndex];
                Check(ReferenceEquals(cell.RowModel, model), "A cell retained the wrong shared Core model.");
                var text = ShowcaseRuntimeChecks.Descendants(cell).OfType<TextBlock>()
                    .FirstOrDefault(part => part.Name == "PART_Text");
                Check(text?.Text == model.Name, "A retained native TextBlock did not display the current model value.");
            }
        }
        async Task Settle() { await Task.Delay(100); grid.UpdateLayout(); }
    }

    private sealed class MeasurementColumn(
        TreeDataGrid.Abstractions.Models.ValueColumn<Item, string?> column, Dictionary<int, int> measurements)
        : UI.TextColumn<Item, string>(column)
    {
        public override double CellMeasured(double width, int rowIndex)
        {
            measurements[rowIndex] = measurements.GetValueOrDefault(rowIndex) + 1;
            return base.CellMeasured(width, rowIndex);
        }
    }
    private sealed partial class CountingTextCell : TreeDataGridTextCell
    {
        public int Measures { get; private set; }
        protected override Size MeasureOverride(Size availableSize)
        {
            ++Measures;
            return base.MeasureOverride(availableSize);
        }
    }
    private sealed class CountingFactory : TreeDataGridElementFactory
    {
        protected override Control CreateElement(object? data) =>
            data is UI.ITextCell ? new CountingTextCell() : base.CreateElement(data);
        protected override string GetDataRecycleKey(object? data) =>
            data is UI.ITextCell ? nameof(CountingTextCell) : base.GetDataRecycleKey(data);
        protected override string GetElementRecycleKey(Control element) =>
            element is CountingTextCell ? nameof(CountingTextCell) : base.GetElementRecycleKey(element);
    }
    private sealed class Item(string name) : INotifyPropertyChanged
    {
        private string _name = name;
        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                PropertyChanged?.Invoke(this, new(nameof(Name)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
