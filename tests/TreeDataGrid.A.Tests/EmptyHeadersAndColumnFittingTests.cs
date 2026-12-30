using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class EmptyHeadersAndColumnFittingTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void Declarative_Grid_Renders_FullWidth_Star_Headers_When_ItemsSource_Is_Null_And_Preserves_Initial_SelectedItem()
        {
            var initialItem = new RowData("Alpha", "North", 10);
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(32),
                SelectedItem = initialItem,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("Name"),
                Width = new GridLength(1, GridUnitType.Star),
            });
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Region",
                Binding = new Binding("Region"),
                Width = new GridLength(2, GridUnitType.Star),
            });

            var window = CreateWindow(grid, new Size(600, 300));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Headers render even though ItemsSource is null!
                Assert.NotNull(grid.Columns);
                Assert.Equal(2, grid.Columns.Count);
                Assert.Empty(grid.Rows!);

                var headers = grid.ColumnHeadersPresenter!
                    .GetVisualChildren()
                    .OfType<TreeDataGridColumnHeader>()
                    .OrderBy(x => x.ColumnIndex)
                    .ToList();
                Assert.Equal(2, headers.Count);
                Assert.Equal("Name", headers[0].Header);
                Assert.Equal("Region", headers[1].Header);

                // Star headers fill the full 600px viewport width (1* = 200, 2* = 400).
                Assert.InRange(grid.Columns[0].ActualWidth, 195, 205);
                Assert.InRange(grid.Columns[1].ActualWidth, 395, 405);

                // Placeholder state did NOT overwrite initial SelectedItem before data arrived.
                Assert.Same(initialItem, grid.SelectedItem);

                // Once real ItemsSource arrives, initial SelectedItem reconciles cleanly.
                grid.ItemsSource = new[] { new RowData("Beta", "South", 20), initialItem };
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Same(initialItem, grid.SelectedItem);
                Assert.Same(initialItem, grid.RowSelection!.SelectedItem);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Iterative_Star_Resolution_Fits_Three_MinWidth_Constrained_Columns_Without_Overflow()
        {
            var columns = new ColumnList<RowData>
            {
                new TextColumn<RowData, string>("A", x => x.Name, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(140) }),
                new TextColumn<RowData, string>("B", x => x.Region, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(100) }),
                new TextColumn<RowData, int>("C", x => x.Count, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(30) }),
            };

            columns.ViewportChanged(new Rect(0, 0, 300, 400));
            columns.CellMeasured(0, 0, new Size(50, 20));
            columns.CellMeasured(1, 0, new Size(50, 20));
            columns.CellMeasured(2, 0, new Size(50, 20));
            columns.CommitActualWidths();

            // 140 + 100 + 60 == 300 exact fit (no overflow beyond 300px viewport!).
            Assert.Equal(140, columns[0].ActualWidth);
            Assert.Equal(100, columns[1].ActualWidth);
            Assert.Equal(60, columns[2].ActualWidth);
            Assert.Equal(300, columns[0].ActualWidth + columns[1].ActualWidth + columns[2].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Iterative_Star_Resolution_Fits_Multiple_MaxWidth_Constrained_Columns_To_Viewport()
        {
            var columns = new ColumnList<RowData>
            {
                new TextColumn<RowData, string>("A", x => x.Name, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MaxWidth = new GridLength(50) }),
                new TextColumn<RowData, string>("B", x => x.Region, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MaxWidth = new GridLength(100) }),
                new TextColumn<RowData, int>("C", x => x.Count, new GridLength(1, GridUnitType.Star)),
            };

            columns.ViewportChanged(new Rect(0, 0, 300, 400));
            columns.CellMeasured(0, 0, new Size(30, 20));
            columns.CellMeasured(1, 0, new Size(30, 20));
            columns.CellMeasured(2, 0, new Size(30, 20));
            columns.CommitActualWidths();

            Assert.Equal(50, columns[0].ActualWidth);
            Assert.Equal(100, columns[1].ActualWidth);
            Assert.Equal(150, columns[2].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void FitToViewport_Shrinks_Resizable_NonStar_Columns_From_Trailing_Edge_And_Preserves_Manual_Resize()
        {
            var columns = new ColumnList<RowData>
            {
                new TextColumn<RowData, string>("Primary", x => x.Name, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(100) }),
                new TextColumn<RowData, string>("Middle", x => x.Region, new GridLength(150, GridUnitType.Pixel),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(60), CanUserResizeColumn = true }),
                new TextColumn<RowData, int>("Trailing", x => x.Count, new GridLength(150, GridUnitType.Pixel),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(60), CanUserResizeColumn = true }),
            };
            columns.FittingMode = TreeDataGridColumnFittingMode.FitToViewport;

            // Wide viewport: natural pixel widths.
            columns.ViewportChanged(new Rect(0, 0, 450, 400));
            columns.CellMeasured(0, 0, new Size(60, 20));
            columns.CellMeasured(1, 0, new Size(60, 20));
            columns.CellMeasured(2, 0, new Size(60, 20));
            columns.CommitActualWidths();

            Assert.Equal(150, columns[0].ActualWidth);
            Assert.Equal(150, columns[1].ActualWidth);
            Assert.Equal(150, columns[2].ActualWidth);

            // Narrow viewport (300px): trailing shrinks 150->60, middle shrinks 150->140, star gets 100; configured Width stays 150px.
            columns.ViewportChanged(new Rect(0, 0, 300, 400));
            Assert.Equal(100, columns[0].ActualWidth);
            Assert.Equal(140, columns[1].ActualWidth);
            Assert.Equal(60, columns[2].ActualWidth);
            Assert.Equal(new GridLength(150, GridUnitType.Pixel), columns[1].Width);
            Assert.Equal(new GridLength(150, GridUnitType.Pixel), columns[2].Width);

            // Widening restores natural configured widths.
            columns.ViewportChanged(new Rect(0, 0, 450, 400));
            Assert.Equal(150, columns[0].ActualWidth);
            Assert.Equal(150, columns[1].ActualWidth);
            Assert.Equal(150, columns[2].ActualWidth);

            // Manually resizing trailing column protects it from auto-shrinking.
            ((IColumnFittingPolicy)columns).MarkUserResized(2);
            columns.SetColumnWidth(2, new GridLength(120, GridUnitType.Pixel));
            columns.ViewportChanged(new Rect(0, 0, 300, 400));

            Assert.Equal(120, columns[2].ActualWidth);
            Assert.Equal(80, columns[1].ActualWidth);
            Assert.Equal(100, columns[0].ActualWidth);
        }

        [Fact]
        public void Iterative_Star_Resolution_Handles_Simultaneous_Min_And_Max_Constraints()
        {
            var columns = new ColumnList<RowData>
            {
                new TextColumn<RowData, string>("A", x => x.Name, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(200) }),
                new TextColumn<RowData, string>("B", x => x.Region, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(20), MaxWidth = new GridLength(80) }),
                new TextColumn<RowData, int>("C", x => x.Count, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(20) }),
            };

            columns.ViewportChanged(new Rect(0, 0, 300, 400));
            columns.CommitActualWidths();

            // True water-filling solution for 300px: A=200 (clamped at min), B=50 (unconstrained), C=50 (unconstrained).
            Assert.Equal(200, columns[0].ActualWidth);
            Assert.Equal(50, columns[1].ActualWidth);
            Assert.Equal(50, columns[2].ActualWidth);
        }

        [Fact]
        public void FitToViewport_With_Auto_Column_Does_Not_Oscillate_On_Repeated_Measures()
        {
            var columns = new ColumnList<RowData>
            {
                new TextColumn<RowData, string>("Main", x => x.Name, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(200) }),
                new TextColumn<RowData, string>("AutoCol", x => x.Region, GridLength.Auto,
                    new TextColumnOptions<RowData> { MinWidth = new GridLength(80), CanUserResizeColumn = true }),
            };
            columns.FittingMode = TreeDataGridColumnFittingMode.FitToViewport;

            columns.CellMeasured(1, 0, new Size(160, 24));
            columns.ViewportChanged(new Rect(0, 0, 300, 400));
            columns.CommitActualWidths();

            // Main needs 200, AutoCol natural=160 -> shrinks to 100 to fit 300px viewport.
            Assert.Equal(200, columns[0].ActualWidth);
            Assert.Equal(100, columns[1].ActualWidth);

            var layoutInvalidations = 0;
            columns.LayoutInvalidated += (_, _) => ++layoutInvalidations;
            var updatesBefore = columns.UpdateColumnSizesCount;

            // Subsequent steady-state measures with the same 160px Auto natural width must NOT oscillate or invalidate.
            for (var i = 1; i <= 10; ++i)
            {
                columns.CellMeasured(1, i, new Size(160, 24));
                columns.CommitActualWidths();
            }

            Assert.Equal(0, layoutInvalidations);
            Assert.Equal(updatesBefore, columns.UpdateColumnSizesCount);
            Assert.Equal(100, columns[1].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void SteadyState_Vertical_Scrolling_Skips_Redundant_Column_Fitting_And_Allocations()
        {
            var items = Enumerable.Range(0, 200).Select(i => new RowData($"Row {i:D3}", "EU", i)).ToList();
            using var source = new FlatTreeDataGridSource<RowData>(items)
            {
                Columns =
                {
                    new TextColumn<RowData, string>("Name", x => x.Name, new GridLength(1, GridUnitType.Star)),
                    new TextColumn<RowData, string>("Region", x => x.Region, new GridLength(120, GridUnitType.Pixel)),
                    new TextColumn<RowData, int>("Count", x => x.Count, new GridLength(80, GridUnitType.Pixel)),
                },
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(28),
                Source = source,
                ColumnFittingMode = TreeDataGridColumnFittingMode.FitToViewport,
            };

            var window = CreateWindow(grid, new Size(500, 180));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var columns = source.Columns;
                var initialUpdates = columns.UpdateColumnSizesCount;
                var scroll = Assert.IsType<ScrollViewer>(grid.Scroll);

                // Perform several steady-state vertical scroll steps without resizing viewport.
                for (var step = 1; step <= 8; ++step)
                {
                    scroll.Offset = new Vector(0, step * 48);
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                }

                Assert.Equal(initialUpdates, columns.UpdateColumnSizesCount);

                // Direct clean CommitActualWidths & unchanged ViewportChanged allocate zero bytes.
                var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
                for (var i = 0; i < 100; ++i)
                {
                    columns.ViewportChanged(new Rect(0, i * 24, 500, 180));
                    columns.CommitActualWidths();
                }
                var allocated = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;
                Assert.Equal(0, allocated);
                Assert.Equal(initialUpdates, columns.UpdateColumnSizesCount);
            }
            finally
            {
                window.Close();
            }
        }

        private static TestWindow CreateWindow(TreeDataGridControl target, Size size)
        {
            var headerStyle = new Style(x => x.OfType<TreeDataGridColumnHeader>())
            {
                Setters =
                {
                    new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<TreeDataGridColumnHeader>((h, _) =>
                        new Border
                        {
                            Background = Brushes.Transparent,
                            Child = new TextBlock { Text = h.Header?.ToString() ?? string.Empty },
                        })),
                },
            };
            var rowHeightStyle = new Style(x => x.OfType<TreeDataGridRow>())
            {
                Setters = { new Setter(Layoutable.HeightProperty, 24.0) },
            };

            return new TestWindow(target, size)
            {
                Styles =
                {
                    TestTemplates.TreeDataGridRowStyle,
                    headerStyle,
                    rowHeightStyle,
                },
            };
        }

        private sealed record RowData(string Name, string Region, int Count);
    }
}
