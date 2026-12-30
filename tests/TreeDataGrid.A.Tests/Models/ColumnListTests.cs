using System;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Avalonia.Headless.XUnit;
using Xunit;
using Avalonia;
using Avalonia.Controls;
using TreeDataGrid.Controls.A;

namespace TreeDataGrid.A.Tests.Models
{
    public class ColumnListTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void Columns_Are_Sized_At_End_Of_Measure()
        {
            var target = new ColumnList<Model>
            {
                new TextColumn<Model, string?>(null, x => x.Name, new GridLength(100, GridUnitType.Pixel)),
                new TextColumn<Model, string?>(null, x => x.Name, GridLength.Auto),
                new TextColumn<Model, string?>(null, x => x.Name, new GridLength(1, GridUnitType.Star)),
                new TextColumn<Model, string?>(null, x => x.Name, new GridLength(3, GridUnitType.Star)),
            };

            target.ViewportChanged(new Rect(0, 0, 500, 500));

            for (var row = 0; row < 10; ++row)
            {
                for (var col = 0; col < target.Count; ++col)
                {
                    target.CellMeasured(col, row, new Size(51 + row, 10));
                }
            }

            target.CommitActualWidths();

            Assert.Equal(100, target[0].ActualWidth);
            Assert.Equal(60, target[1].ActualWidth);
            Assert.Equal(85, target[2].ActualWidth);
            Assert.Equal(255, target[3].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Star_Column_Leaves_Room_For_Unmeasured_Auto_Columns()
        {
            const int viewportWidth = 300;

            var target = new ColumnList<Model>
            {
                new TextColumn<Model, string?>(null, x => x.Name, GridLength.Auto),
                new TextColumn<Model, string?>(null, x => x.Name, new GridLength(1, GridUnitType.Star)),
                new TextColumn<Model, string?>(null, x => x.Country, GridLength.Auto),
            };

            target.ViewportChanged(new Rect(0, 0, viewportWidth, viewportWidth));

            var measured = new[] { 50d, 500d, 60d };
            var widthSoFar = 0d;

            for (var col = 0; col < target.Count && widthSoFar < viewportWidth; ++col)
            {
                var size = target.CellMeasured(col, 0, new Size(measured[col], 10));
                widthSoFar += size.Width;
            }

            target.CommitActualWidths();

            Assert.Equal(50, target[0].ActualWidth);
            Assert.Equal(viewportWidth - 50 - 60, target[1].ActualWidth);
            Assert.Equal(60, target[2].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Star_Column_Respects_Min_Width_Of_Unmeasured_Auto_Columns()
        {
            const int viewportWidth = 300;

            var target = new ColumnList<Model>
            {
                new TextColumn<Model, string?>(null, x => x.Name, GridLength.Auto),
                new TextColumn<Model, string?>(null, x => x.Name, new GridLength(1, GridUnitType.Star)),
                new TextColumn<Model, string?>(null, x => x.Country, GridLength.Auto),
            };

            target.ViewportChanged(new Rect(0, 0, viewportWidth, viewportWidth));

            target.CellMeasured(0, 0, new Size(50, 10));
            target.CellMeasured(1, 0, new Size(500, 10));

            target.CommitActualWidths();

            var unmeasuredAutoColumn = Assert.IsType<TextColumn<Model, string?>>(target[2]);

            Assert.Equal(50, target[0].ActualWidth);
            Assert.Equal(viewportWidth - 50 - unmeasuredAutoColumn.Options.MinWidth.Value, target[1].ActualWidth);
            Assert.Equal(unmeasuredAutoColumn.Options.MinWidth.Value, target[2].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Layout_Is_Invalidated_At_End_Of_Measure_If_AutoSized_Column_Changes_Width()
        {
            var target = new ColumnList<Model>
            {
                new TextColumn<Model, string?>(null, x => x.Name, GridLength.Auto),
                new TextColumn<Model, string?>(null, x => x.Country, GridLength.Auto),
            };


            target.ViewportChanged(new Rect(0, 0, 500, 500));

            for (var row = 0; row < 10; ++row)
            {
                for (var col = 0; col < target.Count; ++col)
                {
                    target.CellMeasured(col, row, new Size(40, 10));
                }
            }

            target.CommitActualWidths();

            target.CellMeasured(0, 1, new Size(50, 10));

            var raised = 0;
            target.LayoutInvalidated += (s, e) => ++raised;

            target.CommitActualWidths();

            Assert.Equal(1, raised);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Actual_Width_Batch_Commits_All_Auto_Measurements_Once()
        {
            var target = new ColumnList<Model>
            {
                new TextColumn<Model, string?>(null, x => x.Name, GridLength.Auto),
            };
            var batch = (IColumnLayoutBatch)target;
            var raised = 0;
            target.LayoutInvalidated += (_, _) => ++raised;

            batch.BeginActualWidthBatch();

            for (var row = 0; row < 100; ++row)
            {
                target.CellMeasured(0, row, new Size(20 + row, 10));
                target.CommitActualWidths();
            }

            Assert.True(double.IsNaN(target[0].ActualWidth));
            Assert.Equal(0, raised);

            var needsFinalMeasure = batch.EndActualWidthBatch();

            Assert.False(needsFinalMeasure);
            Assert.Equal(119, target[0].ActualWidth);
            Assert.Equal(1, raised);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Actual_Width_Batch_Propagates_Deferred_Final_Measure_Request()
        {
            var target = new ColumnList<Model>();
            var batch = (IColumnLayoutBatch)target;

            batch.BeginActualWidthBatch();
            batch.RequestFinalMeasure();

            Assert.True(batch.EndActualWidthBatch());

            batch.BeginActualWidthBatch();

            Assert.False(batch.EndActualWidthBatch());
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Nested_Actual_Width_Batch_Commits_Only_At_Outer_Scope()
        {
            var target = new ColumnList<Model>
            {
                new TextColumn<Model, string?>(null, x => x.Name, GridLength.Auto),
            };
            var batch = (IColumnLayoutBatch)target;
            var raised = 0;
            target.LayoutInvalidated += (_, _) => ++raised;

            batch.BeginActualWidthBatch();
            target.CellMeasured(0, 0, new Size(42, 10));
            batch.BeginActualWidthBatch();
            batch.RequestFinalMeasure();

            Assert.False(batch.EndActualWidthBatch());
            Assert.True(double.IsNaN(target[0].ActualWidth));
            Assert.Equal(0, raised);

            Assert.True(batch.EndActualWidthBatch());
            Assert.Equal(42, target[0].ActualWidth);
            Assert.Equal(1, raised);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Clean_Commit_Does_Not_Suppress_Later_Measurement_And_Viewport_Changes()
        {
            var starColumn = new TextColumn<Model, string?>(
                null,
                x => x.Country,
                new GridLength(1, GridUnitType.Star));
            var target = new ColumnList<Model>
            {
                new TextColumn<Model, string?>(
                    null,
                    x => x.Name,
                    new GridLength(50, GridUnitType.Pixel)),
                new TextColumn<Model, string?>(null, x => x.Country, GridLength.Auto),
                starColumn,
            };

            target.ViewportChanged(new Rect(0, 0, 300, 500));
            target.CellMeasured(0, 0, new Size(50, 10));
            target.CellMeasured(1, 0, new Size(80, 10));
            target.CellMeasured(2, 0, new Size(80, 10));
            target.CommitActualWidths();
            target.CommitActualWidths();

            Assert.Equal(50, target[0].ActualWidth);
            Assert.Equal(80, target[1].ActualWidth);
            Assert.Equal(170, target[2].ActualWidth);

            target.CellMeasured(1, 1, new Size(100, 10));
            target.CommitActualWidths();

            Assert.Equal(100, target[1].ActualWidth);
            Assert.Equal(150, target[2].ActualWidth);

            target.CommitActualWidths();
            target.ViewportChanged(new Rect(0, 0, 400, 500));

            Assert.Equal(250, target[2].ActualWidth);

            starColumn.Options.MinWidth = new GridLength(300, GridUnitType.Pixel);
            target.CellMeasured(2, 1, new Size(100, 10));
            target.CommitActualWidths();

            Assert.Equal(300, target[2].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Clean_Commit_Does_Not_Suppress_Later_Column_Collection_Changes()
        {
            var target = new ColumnList<Model>
            {
                new TextColumn<Model, string?>(
                    null,
                    x => x.Name,
                    new GridLength(50, GridUnitType.Pixel)),
                new TextColumn<Model, string?>(
                    null,
                    x => x.Country,
                    new GridLength(1, GridUnitType.Star)),
            };

            target.ViewportChanged(new Rect(0, 0, 200, 500));
            target.CellMeasured(0, 0, new Size(50, 10));
            target.CellMeasured(1, 0, new Size(100, 10));
            target.CommitActualWidths();
            target.CommitActualWidths();

            target.RemoveAt(0);
            target.CommitActualWidths();
            Assert.Equal(200, target[0].ActualWidth);

            target.Insert(
                0,
                new TextColumn<Model, string?>(
                    null,
                    x => x.Name,
                    new GridLength(100, GridUnitType.Pixel)));
            target.CommitActualWidths();

            Assert.Equal(100, target[0].ActualWidth);
            Assert.Equal(100, target[1].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Star_Column_With_Auto_MinWidth_Initializes_From_First_Measurement()
        {
            var options = new TextColumnOptions<Model> { MinWidth = GridLength.Auto };
            var target = CreateFixedAndStarColumns(options);

            target.ViewportChanged(new Rect(0, 0, 200, 500));
            var measured = target.CellMeasured(1, 0, new Size(80, 10));
            target.CommitActualWidths();

            Assert.Equal(80, measured.Width);
            Assert.Equal(150, target[1].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Star_Column_With_Auto_MaxWidth_Initializes_From_First_Measurement()
        {
            var options = new TextColumnOptions<Model> { MaxWidth = GridLength.Auto };
            var target = CreateFixedAndStarColumns(options);

            target.ViewportChanged(new Rect(0, 0, 200, 500));
            target.CellMeasured(1, 0, new Size(80, 10));
            target.CommitActualWidths();

            Assert.Equal(80, target[1].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Star_Columns_Redistribute_Around_MinWidth_On_First_Layout()
        {
            var target = CreateConstrainedStarColumns(
                new TextColumnOptions<Model> { MinWidth = new GridLength(200) });

            target.ViewportChanged(new Rect(0, 0, 300, 500));
            target.CommitActualWidths();

            Assert.Equal(200, target[0].ActualWidth);
            Assert.Equal(100, target[1].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Star_Columns_Redistribute_Around_MaxWidth_On_First_Layout()
        {
            var target = CreateConstrainedStarColumns(
                new TextColumnOptions<Model> { MaxWidth = new GridLength(100) });

            target.ViewportChanged(new Rect(0, 0, 300, 500));
            target.CommitActualWidths();

            Assert.Equal(100, target[0].ActualWidth);
            Assert.Equal(200, target[1].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Moving_Columns_Does_Not_Hide_A_Later_Constraint_Change()
        {
            var movedOptions = new TextColumnOptions<Model> { MinWidth = new GridLength(30) };
            var otherOptions = new TextColumnOptions<Model> { MinWidth = new GridLength(100) };
            var moved = new TextColumn<Model, string?>(
                null,
                x => x.Name,
                new GridLength(50),
                movedOptions);
            var target = new MovableColumnList<Model>
            {
                moved,
                new TextColumn<Model, string?>(
                    null,
                    x => x.Country,
                    new GridLength(50),
                    otherOptions),
            };

            target.CommitActualWidths();
            movedOptions.MinWidth = new GridLength(100);
            var observedMove = false;
            target.CollectionChanged += (_, e) =>
            {
                if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Move)
                {
                    observedMove = true;
                    Assert.Same(moved, target[1]);
                    target.CellMeasured(1, 0, new Size(50, 10));
                    target.CommitActualWidths();
                }
            };

            target.Move(0, 1);

            Assert.True(observedMove);
            Assert.Equal(100, moved.ActualWidth);
        }

        private static ColumnList<Model> CreateFixedAndStarColumns(TextColumnOptions<Model> options)
        {
            return new ColumnList<Model>
            {
                new TextColumn<Model, string?>(
                    null,
                    x => x.Name,
                    new GridLength(50, GridUnitType.Pixel)),
                new TextColumn<Model, string?>(
                    null,
                    x => x.Country,
                    new GridLength(1, GridUnitType.Star),
                    options),
            };
        }

        private static ColumnList<Model> CreateConstrainedStarColumns(TextColumnOptions<Model> options)
        {
            return new ColumnList<Model>
            {
                new TextColumn<Model, string?>(
                    null,
                    x => x.Name,
                    new GridLength(1, GridUnitType.Star),
                    options),
                new TextColumn<Model, string?>(
                    null,
                    x => x.Country,
                    new GridLength(1, GridUnitType.Star)),
            };
        }

        private sealed class MovableColumnList<T> : ColumnList<T>
        {
            public void Move(int oldIndex, int newIndex) => MoveItem(oldIndex, newIndex);
        }

        private class Model
        {
            public string? Name { get; set; }
            public string? Country { get; set; }
        }
    }
}
