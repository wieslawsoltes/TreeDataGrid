using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia.Collections;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Avalonia.Controls.Primitives;
using TreeDataGrid.Controls.A.Primitives;
using Avalonia.Controls.Selection;
using TreeDataGrid.Controls.A.Selection;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;
using Enumerable = System.Linq.Enumerable;
using Avalonia;
using Avalonia.Controls;
using TreeDataGrid.Controls.A;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class TreeDataGridTests_Flat
    {
        private static readonly StyledProperty<IBrush?> TestResourceProperty =
            AvaloniaProperty.RegisterAttached<ResourcePropertyOwner, StyledElement, IBrush?>(
                "TestResource");

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Display_Initial_Rows_And_Cells()
        {
            var (target, _) = CreateTarget();

            Assert.NotNull(target.RowsPresenter);

            var rows = target.RowsPresenter!
                .GetVisualChildren()
                .Cast<TreeDataGridRow>()
                .ToList();

            Assert.Equal(10, rows.Count);

            foreach (var row in rows)
            {
                var cells = row.CellsPresenter!
                    .GetVisualChildren()
                    .Cast<TreeDataGridCell>()
                    .ToList();
                Assert.Equal(2, cells.Count);
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Dynamic_Resources_Propagate_Through_Virtualized_Control_Trees()
        {
            const string resourceKey = "TreeDataGridTestBrush";
            var firstBrush = new SolidColorBrush(Colors.Red);
            var secondBrush = new SolidColorBrush(Colors.Blue);
            var (target, _) = CreateTarget();
            var headersPresenter = Assert.IsType<TreeDataGridColumnHeadersPresenter>(
                target.ColumnHeadersPresenter);
            var rowsPresenter = Assert.IsType<TreeDataGridRowsPresenter>(target.RowsPresenter);
            var header = Assert.IsType<TreeDataGridColumnHeader>(headersPresenter.RealizedElements[0]);
            var row = Assert.IsType<TreeDataGridRow>(rowsPresenter.TryGetElement(0));
            var cellsPresenter = Assert.IsType<TreeDataGridCellsPresenter>(row.CellsPresenter);
            var cell = Assert.IsAssignableFrom<TreeDataGridCell>(cellsPresenter.RealizedElements[0]);
            var elements = new StyledElement[]
            {
                target,
                headersPresenter,
                header,
                rowsPresenter,
                row,
                cellsPresenter,
                cell,
            };

            target.Resources[resourceKey] = firstBrush;

            foreach (var element in elements)
                element[!TestResourceProperty] = new DynamicResourceExtension(resourceKey);

            Assert.All(elements, element => Assert.Same(firstBrush, element[TestResourceProperty]));

            target.Scroll!.Offset = new Vector(0, 10);
            Layout(target);

            Assert.Same(row, rowsPresenter.TryGetElement(10));
            Assert.Same(cell, row.CellsPresenter!.RealizedElements[0]);
            Assert.All(elements, element => Assert.Same(firstBrush, element[TestResourceProperty]));

            target.Resources[resourceKey] = secondBrush;
            Dispatcher.UIThread.RunJobs();

            Assert.All(elements, element => Assert.Same(secondBrush, element[TestResourceProperty]));
        }

        [AvaloniaFact(Timeout = 10000)]
        public void AutoDragDropRows_Should_Raise_RowDragStarted_From_Recycled_Row()
        {
            var (target, _) = CreateTarget();
            var row = Assert.IsType<TreeDataGridRow>(target.RowsPresenter!.TryGetElement(0));
            var pointer = new Pointer(0, PointerType.Mouse, true);
            DragDropEffects? initialEffects = null;

            target.Scroll!.Offset = new Vector(0, 10);
            Layout(target);

            Assert.Same(row, target.RowsPresenter.TryGetElement(10));

            target.AutoDragDropRows = true;
            target.RowSelection!.Select(10);
            target.RowDragStarted += (_, e) =>
            {
                initialEffects = e.AllowedEffects;
                e.AllowedEffects = DragDropEffects.None;
            };

            row.RaiseEvent(new PointerPressedEventArgs(
                row,
                pointer,
                row,
                new Point(1, 1),
                0,
                new PointerPointProperties(
                    RawInputModifiers.LeftMouseButton,
                    PointerUpdateKind.LeftButtonPressed),
                KeyModifiers.None));

            row.RaiseEvent(new PointerEventArgs(
                InputElement.PointerMovedEvent,
                row,
                pointer,
                row,
                new Point(10, 10),
                1,
                new PointerPointProperties(
                    RawInputModifiers.LeftMouseButton,
                    PointerUpdateKind.Other),
                KeyModifiers.None));

            Assert.Equal(DragDropEffects.Move, initialEffects);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void MultiSelection_Should_Work_Correctly_With_Duplicates()
        {
            var items = new List<Model>
            {
                new Model(){ Id=0, Title="Item 0"},
                new Model(){ Id=1, Title="Item 1"},
                new Model(){ Id=2, Title="Item 2"}
            };
            items.Add(items[0]);
            items.Add(items[0]);
            items.Add(items[0]);

            var (target, aaa) = CreateTarget(items);

            target.RowSelection!.Select(3);
            target.RowSelection.Select(4);
            target.RowSelection.Select(5);

            AssertInteractionSelection(target, 3, 4, 5);

            target.Source!.SortBy(target.Columns![0], ListSortDirection.Ascending);

            AssertInteractionSelection(target, 1, 2, 3);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Selection_Should_Be_Preserved_After_Sorting()
        {
            var (target, aaa) = CreateTarget();

            target.RowSelection!.Select(0);
            target.RowSelection.Select(5);

            AssertInteractionSelection(target, 0, 5);

            target.Source!.SortBy(target.Columns![0], ListSortDirection.Descending);

            ///There are 100 items in the collection.
            ///Their IDs are in range 0..99 so when we order IDs column in Descending order the latest element of the collection would be with
            ///ID 0(index 99 in collection),first with ID 99
            AssertInteractionSelection(target, 94, 99);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Collection_Edit_Preserves_Selected_Row_Control_With_Its_Item()
        {
            var (target, items) = CreateTarget();
            var selectedItem = items[5];
            var selectedRow = Assert.IsType<TreeDataGridRow>(target.RowsPresenter!.TryGetElement(5));

            target.RowSelection!.Select(5);
            Assert.True(selectedRow.IsSelected);

            items.Insert(2, new Model { Id = -1, Title = "Inserted" });
            Layout(target);

            Assert.Same(selectedItem, items[6]);
            Assert.Equal(6, target.RowSelection.SelectedIndex);
            Assert.Same(selectedRow, target.RowsPresenter.TryGetElement(6));
            Assert.True(selectedRow.IsSelected);
            AssertModelSubscriptions(items);

            items.RemoveAt(2);
            Layout(target);

            Assert.Same(selectedItem, items[5]);
            Assert.Equal(5, target.RowSelection.SelectedIndex);
            Assert.Same(selectedRow, target.RowsPresenter.TryGetElement(5));
            Assert.True(selectedRow.IsSelected);
            AssertModelSubscriptions(items);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Subscribe_To_Models_For_Initial_Rows()
        {
            var (target, items) = CreateTarget();

            for (var i = 0; i < items.Count; ++i)
            {
                var expected = i < 10 ? 2 : 0;
                Assert.Equal(expected, items[i].PropertyChangedSubscriberCount());
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Subscribe_To_Correct_Models_After_Scrolling_Down_One_Row()
        {
            var (target, items) = CreateTarget();

            target.Scroll!.Offset = new Vector(0, 10);
            Layout(target);

            for (var i = 0; i < items.Count; ++i)
            {
                var expected = i > 0 && i <= 10 ? 2 : 0;
                Assert.Equal(expected, items[i].PropertyChangedSubscriberCount());
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Full_Row_Scroll_Reuses_Row_Cell_And_Binding_Instances()
        {
            var (target, items) = CreateTarget();
            var row = Assert.IsType<TreeDataGridRow>(target.RowsPresenter!.TryGetElement(0));
            var cells = row.CellsPresenter!.RealizedElements.Cast<TreeDataGridCell>().ToList();
            var models = cells.Select(x => x.Model).ToList();

            target.Scroll!.Offset = new Vector(0, 10);
            Layout(target);

            var rebound = Assert.IsType<TreeDataGridRow>(target.RowsPresenter.TryGetElement(10));
            Assert.Same(row, rebound);
            Assert.Same(items[10], rebound.DataContext);
            Assert.Equal(cells, rebound.CellsPresenter!.RealizedElements);
            Assert.All(cells, cell => Assert.Equal(10, cell.RowIndex));
            Assert.All(cells.Zip(models), pair => Assert.Same(pair.Second, pair.First.Model));

            var titleCell = Assert.IsAssignableFrom<ITextCell>(cells[1].Model);
            items[0].Title = "Old row changed";
            Assert.Equal("Item 10", titleCell.Text);
            items[10].Title = "Rebound row changed";
            Assert.Equal("Rebound row changed", titleCell.Text);
            titleCell.Text = "Written through rebound cell";
            Assert.Equal("Written through rebound cell", items[10].Title);

            for (var i = 0; i < items.Count; ++i)
            {
                var expected = i > 0 && i <= 10 ? 2 : 0;
                Assert.Equal(expected, items[i].PropertyChangedSubscriberCount());
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Full_Row_Scroll_Reuses_CheckBox_And_Template_Cell_Models()
        {
            var columns = new IColumn<Model>[]
            {
                new CheckBoxColumn<Model>("Active", x => x.IsActive, (x, v) => x.IsActive = v),
                new TemplateColumn<Model>(
                    "Template",
                    new FuncDataTemplate<Model>((_, _) => new Border(), supportsRecycling: true)),
            };
            var (target, items) = CreateTarget(columns: columns);
            var row = Assert.IsType<TreeDataGridRow>(target.RowsPresenter!.TryGetElement(0));
            var cells = row.CellsPresenter!.RealizedElements.Cast<TreeDataGridCell>().ToList();
            var checkBoxModel = Assert.IsType<CheckBoxCell>(cells[0].Model);
            var templateModel = Assert.IsType<TemplateCell>(cells[1].Model);

            target.Scroll!.Offset = new Vector(0, 10);
            Layout(target);

            var rebound = Assert.IsType<TreeDataGridRow>(target.RowsPresenter.TryGetElement(10));
            Assert.Same(row, rebound);
            Assert.Same(checkBoxModel, Assert.IsType<TreeDataGridCheckBoxCell>(
                rebound.CellsPresenter!.RealizedElements[0]).Model);
            Assert.Same(templateModel, Assert.IsType<TreeDataGridTemplateCell>(
                rebound.CellsPresenter.RealizedElements[1]).Model);
            Assert.Same(items[10], templateModel.Value);
            Assert.Same(items[10], Assert.IsType<TreeDataGridTemplateCell>(
                rebound.CellsPresenter.RealizedElements[1]).Content);

            items[0].IsActive = true;
            Assert.False(checkBoxModel.Value);
            items[10].IsActive = true;
            Assert.True(checkBoxModel.Value);
            checkBoxModel.Value = false;
            Assert.False(items[10].IsActive);
            Assert.True(items[0].IsActive);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Detach_Reattach_Preserves_Cell_Control_Subtrees()
        {
            var (target, items) = CreateTarget();
            var window = Assert.IsType<TestWindow>(target.Parent);
            var cells = target.RowsPresenter!.RealizedElements
                .Cast<TreeDataGridRow>()
                .SelectMany(x => x.CellsPresenter!.RealizedElements.Cast<TreeDataGridCell>())
                .ToList();
            var models = cells.Select(x => x.Model).ToList();
            var logicalParents = cells.Select(x => x.Parent).ToList();
            var visualParents = cells.Select(x => x.GetVisualParent()).ToList();
            var clearingRaised = 0;
            var preparedRaised = 0;

            target.CellClearing += (_, _) => ++clearingRaised;
            target.CellPrepared += (_, _) => ++preparedRaised;

            window.Content = null;
            window.UpdateLayout();

            Assert.All(cells.Zip(logicalParents), pair => Assert.Same(pair.Second, pair.First.Parent));
            Assert.All(cells.Zip(visualParents), pair => Assert.Same(pair.Second, pair.First.GetVisualParent()));

            window.Content = target;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            var reboundCells = target.RowsPresenter!.RealizedElements
                .Cast<TreeDataGridRow>()
                .SelectMany(x => x.CellsPresenter!.RealizedElements.Cast<TreeDataGridCell>())
                .ToList();

            Assert.Equal(cells, reboundCells);
            Assert.Equal(cells.Count, clearingRaised);
            Assert.Equal(cells.Count, preparedRaised);
            Assert.All(models.Zip(reboundCells), pair => Assert.NotSame(pair.First, pair.Second.Model));
            AssertModelSubscriptions(items);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Subscribe_To_Correct_Models_After_Scrolling_Down_One_Page()
        {
            var (target, items) = CreateTarget();

            target.Scroll!.Offset = new Vector(0, 100);
            Layout(target);

            for (var i = 0; i < items.Count; ++i)
            {
                var expected = i >= 10 && i < 20 ? 2 : 0;
                Assert.Equal(expected, items[i].PropertyChangedSubscriberCount());
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Unsubscribe_From_Models_When_Detached_From_Logical_Tree()
        {
            var (target, items) = CreateTarget();

            ((Window)target.Parent!).Content = null;

            for (var i = 0; i < items.Count; ++i)
            {
                Assert.Equal(0, items[i].PropertyChangedSubscriberCount());
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Release_Source_Subscriptions_When_Detached_From_Visual_Tree()
        {
            var (target, _) = CreateTarget();
            var source = target.Source!;
            var columns = source.Columns;
            var window = (Window)target.Parent!;

            Assert.Equal(1, EventSubscriberCount(source, typeof(TreeDataGrid.Controls.A.Models.NotifyingBase), "PropertyChanged"));
            Assert.Equal(1, EventSubscriberCount(source, source.GetType(), "Sorted"));
            Assert.Equal(2, EventSubscriberCount(columns, columns.GetType(), "LayoutInvalidated"));

            for (var i = 0; i < 3; ++i)
            {
                window.Content = null;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(0, EventSubscriberCount(source, typeof(TreeDataGrid.Controls.A.Models.NotifyingBase), "PropertyChanged"));
                Assert.Equal(0, EventSubscriberCount(source, source.GetType(), "Sorted"));
                Assert.Equal(0, EventSubscriberCount(columns, columns.GetType(), "LayoutInvalidated"));

                window.Content = target;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(1, EventSubscriberCount(source, typeof(TreeDataGrid.Controls.A.Models.NotifyingBase), "PropertyChanged"));
                Assert.Equal(1, EventSubscriberCount(source, source.GetType(), "Sorted"));
                Assert.Equal(2, EventSubscriberCount(columns, columns.GetType(), "LayoutInvalidated"));
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Desired_Width_Should_Be_Total_Of_Fixed_Width_Columns()
        {
            var (target, items) = CreateTarget(
                columns: new IColumn<Model>[]
                {
                    new TextColumn<Model, int>("ID", x => x.Id, new GridLength(10, GridUnitType.Pixel), MinWidth(0)),
                    new TextColumn<Model, string?>("Title", x => x.Title, new GridLength(14, GridUnitType.Pixel), MinWidth(0))
                }
            );

            Assert.Equal(24, target.DesiredSize.Width);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Size_Star_Columns()
        {
            var (target, items) = CreateTarget(
                columns: new IColumn<Model>[]
                {
                    new TextColumn<Model, int>("ID", x => x.Id, new GridLength(1, GridUnitType.Star), MinWidth(0)),
                    new TextColumn<Model, string?>("Title", x => x.Title, new GridLength(3, GridUnitType.Star), MinWidth(0))
                }
            );

            var rows = target.RowsPresenter!
                .GetVisualChildren()
                .Cast<TreeDataGridRow>()
                .ToList();

            Assert.Equal(10, rows.Count);

            foreach (var row in rows)
            {
                var cells = row.CellsPresenter!
                    .GetVisualChildren()
                    .Cast<TreeDataGridCell>()
                    .ToList();
                Assert.Equal(2, cells.Count);
                Assert.Equal(25, cells[0].Bounds.Width);
                Assert.Equal(75, cells[1].Bounds.Width);
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Size_Star_Columns_With_Min_Width()
        {
            var (target, items) = CreateTarget(
                columns: new IColumn<Model>[]
                {
                    new TextColumn<Model, int>("ID", x => x.Id, new GridLength(1, GridUnitType.Star), MinWidth(50)),
                    new TextColumn<Model, string?>("Title", x => x.Title, new GridLength(3, GridUnitType.Star))
                }
            );

            var rows = target.RowsPresenter!
                .GetVisualChildren()
                .Cast<TreeDataGridRow>()
                .ToList();

            Assert.Equal(10, rows.Count);

            foreach (var row in rows)
            {
                var cells = row.CellsPresenter!
                    .GetVisualChildren()
                    .Cast<TreeDataGridCell>()
                    .ToList();
                Assert.Equal(2, cells.Count);
                Assert.Equal(50, cells[0].Bounds.Width);
                Assert.Equal(50, cells[1].Bounds.Width);
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Size_Star_Columns_With_Max_Width()
        {
            var (target, items) = CreateTarget(
                columns: new IColumn<Model>[]
                {
                    new TextColumn<Model, int>("ID", x => x.Id, new GridLength(1, GridUnitType.Star)),
                    new TextColumn<Model, string?>("Title", x => x.Title, new GridLength(1, GridUnitType.Star), MaxWidth(25))
                }
            );

            var rows = target.RowsPresenter!
                .GetVisualChildren()
                .Cast<TreeDataGridRow>()
                .ToList();

            Assert.Equal(10, rows.Count);

            foreach (var row in rows)
            {
                var cells = row?.CellsPresenter!
                    .GetVisualChildren()
                    .Cast<TreeDataGridCell>()
                    .ToList();
                Assert.Equal(2, cells!.Count);
                Assert.Equal(75, cells[0].Bounds.Width);
                Assert.Equal(25, cells[1].Bounds.Width);
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Raises_CellPrepared_Events_On_Initial_Layout()
        {
            var (target, items) = CreateTarget(runLayout: false);
            var raised = 0;

            target.CellPrepared += (s, e) =>
            {
                ++raised;
            };

            target.UpdateLayout();

            Assert.Equal(20, raised);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Raises_CellClearing_CellPrepared_Events_On_Scroll()
        {
            var (target, items) = CreateTarget();
            var clearingRaised = 0;
            var preparedRaised = 0;

            target.CellClearing += (s, e) =>
            {
                Assert.Equal(clearingRaised % 2, e.ColumnIndex);
                Assert.Equal(0, e.RowIndex);
                ++clearingRaised;
            };

            target.CellPrepared += (s, e) =>
            {
                Assert.Equal(preparedRaised % 2, e.ColumnIndex);
                Assert.Equal(10, e.RowIndex);
                ++preparedRaised;
            };

            target.Scroll!.Offset = new Vector(0, 10);
            Layout(target);

            Assert.Equal(2, clearingRaised);
            Assert.Equal(2, preparedRaised);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Raises_CellValueChanged_When_Model_Value_Changed()
        {
            var (target, items) = CreateTarget();
            var raised = 0;

            target.CellValueChanged += (s, e) =>
            {
                Assert.Equal(1, e.ColumnIndex);
                Assert.Equal(1, e.RowIndex);
                ++raised;
            };

            items[1].Title = "Changed";

            Assert.Equal(1, raised);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Raises_CellValueChanged_After_Cell_Edit()
        {
            var (target, items) = CreateTarget();
            var raised = 0;

            target.CellValueChanged += (s, e) =>
            {
                Assert.Equal(1, e.ColumnIndex);
                Assert.Equal(1, e.RowIndex);
                ++raised;
            };

            var cell = Assert.IsType<TreeDataGridTextCell>(target.TryGetRow(1)?.TryGetCell(1));
            cell.BeginEdit();
            cell.Value = "Changed";

            Assert.Equal(0, raised);
            Assert.Equal("Item 1", items[1].Title);

            cell.EndEdit();

            Assert.Equal("Changed", items[1].Title);
            Assert.Equal(1, raised);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Does_Not_Raise_CellValueChanged_Events_On_Initial_Layout()
        {
            var (target, items) = CreateTarget(runLayout: false);
            var raised = 0;

            target.CellValueChanged += (s, e) => ++raised;

            target.UpdateLayout();

            Assert.Equal(0, raised);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Does_Not_Raise_CellValueChanged_Events_On_Scroll()
        {
            var (target, items) = CreateTarget();
            var raised = 0;

            target.CellValueChanged += (s, e) => ++raised;

            target.Scroll!.Offset = new Vector(0, 10);
            Layout(target);

            Assert.Equal(0, raised);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Does_Not_Realize_Columns_Outside_Viewport()
        {
            var (target, items) = CreateTarget(columns: new IColumn<Model>[]
            {
                new TextColumn<Model, int>("ID", x => x.Id, width: new GridLength(1, GridUnitType.Star)),
                new TextColumn<Model, string?>("Title1", x => x.Title, options: MinWidth(50)),
                new TextColumn<Model, string?>("Title2", x => x.Title, options: MinWidth(50)),
                new TextColumn<Model, string?>("Title3", x => x.Title, options: MinWidth(50)),
            });

            AssertColumnIndexes(target, 0, 3);

            var columns = (ColumnList<Model>)target.Columns!;
            Assert.Equal(30, columns[0].ActualWidth);
            Assert.Equal(50, columns[1].ActualWidth);
            Assert.Equal(50, columns[2].ActualWidth);
            Assert.Equal(50, columns[3].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Header_Column_Indexes_Are_Updated_When_Columns_Are_Updated()
        {
            var (target, items) = CreateTarget(columns: new IColumn<Model>[]
            {
                new TextColumn<Model, int>("ID", x => x.Id, width: new GridLength(1, GridUnitType.Star)),
                new TextColumn<Model, string?>("Title1", x => x.Title,  width: new GridLength(1, GridUnitType.Star)),
                new TextColumn<Model, string?>("Title2", x => x.Title,  width: new GridLength(1, GridUnitType.Star)),
                new TextColumn<Model, string?>("Title3", x => x.Title,  width: new GridLength(1, GridUnitType.Star)),
            });

            AssertColumnIndexes(target, 0, 4);

            var source =(FlatTreeDataGridSource<Model>)target.Source!;

            var movedColumn = source.Columns[1];
            source.Columns.Remove(movedColumn);

            var root = (TestWindow)target.GetVisualRoot()!;
            root.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            AssertColumnIndexes(target, 0, 3);

            source.Columns.Add(movedColumn);

            root.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            AssertColumnIndexes(target, 0, 4);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Columns_Are_Correctly_Sized_After_Changing_Source()
        {
            // Create the initial target with 2 columns and make sure our preconditions are correct.
            var (target, items) = CreateTarget(columns: new IColumn<Model>[]
            {
                new TextColumn<Model, int>("ID", x => x.Id, width: new GridLength(1, GridUnitType.Star)),
                new TextColumn<Model, string?>("Title1", x => x.Title, options: MinWidth(50)),
            });

            AssertColumnIndexes(target, 0, 2);

            // Create a new source and assign it to the TreeDataGrid.
            var newSource = new FlatTreeDataGridSource<Model>(items)
            {
                Columns =
                {
                    new TextColumn<Model, int>("ID", x => x.Id, width: new GridLength(1, GridUnitType.Star)),
                    new TextColumn<Model, string?>("Title1", x => x.Title, options: MinWidth(20)),
                    new TextColumn<Model, string?>("Title2", x => x.Title, options: MinWidth(20)),
                }
            };

            target.Source = newSource;

            // The columns should not have an ActualWidth yet.
            Assert.True(double.IsNaN(newSource.Columns[0].ActualWidth));
            Assert.True(double.IsNaN(newSource.Columns[1].ActualWidth));
            Assert.True(double.IsNaN(newSource.Columns[2].ActualWidth));

            // Do a layout pass and check that the columns have been correctly sized.
            target.UpdateLayout();
            AssertColumnIndexes(target, 0, 3);

            var columns = (ColumnList<Model>)target.Columns!;
            Assert.Equal(60, columns[0].ActualWidth);
            Assert.Equal(20, columns[1].ActualWidth);
            Assert.Equal(20, columns[2].ActualWidth);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Correctly_Align_Columns_When_Vertically_Scrolling_With_First_Column_Unrealized()
        {
            // Issue #298
            static void AssertRealizedCells(TreeDataGridControl target)
            {
                var rows = target.RowsPresenter!.GetVisualChildren().Cast<TreeDataGridRow>();

                foreach (var row in rows)
                {
                    var cells = row.CellsPresenter!.GetRealizedElements()
                        .Cast<TreeDataGridCell>()
                        .OrderBy(x => x.ColumnIndex)
                        .ToList();

                    Assert.Equal(3, cells.Count);
                    Assert.Equal(1, cells[0].ColumnIndex);
                    Assert.Equal(100, cells[0].Bounds.Left);
                    Assert.Equal(150, cells[1].Bounds.Left);
                    Assert.Equal(200, cells[2].Bounds.Left);
                }
            }

            var (target, items) = CreateTarget(columns:
            [
                new TextColumn<Model, int>("ID", x => x.Id, width: new GridLength(100, GridUnitType.Pixel)),
                new TextColumn<Model, string?>("Title1", x => x.Title, width: new GridLength(50, GridUnitType.Pixel)),
                new TextColumn<Model, string?>("Title2", x => x.Title, width: new GridLength(50, GridUnitType.Pixel)),
                new TextColumn<Model, string?>("Title3", x => x.Title, width: new GridLength(50, GridUnitType.Pixel)),
            ]);

            // Scroll horizontally and check that the realized cells are positioned correctly.
            target.Scroll!.Offset = new Vector(120, 0);
            target.UpdateLayout();
            AssertRealizedCells(target);

            // Scroll down a row and check that the realized cells are positioned correctly.
            target.Scroll!.Offset = new Vector(120, 10);
            target.UpdateLayout();
            AssertRealizedCells(target);

            // Now scroll back vertically and check once more.
            target.Scroll!.Offset = new Vector(120, 0);
            target.UpdateLayout();
            AssertRealizedCells(target);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Uses_Row_Presenter_Viewport_When_Replacing_Source_While_Scrolled()
        {
            var (target, items) = CreateTarget(headerPresenterSize: 10, columns:
            [
                new TextColumn<Model, int>("ID", x => x.Id),
                new TextColumn<Model, string?>("Title1", x => x.Title),
                new TextColumn<Model, string?>("Title2", x => x.Title),
                new TextColumn<Model, string?>("Title3", x => x.Title),
                new TextColumn<Model, string?>("Title4", x => x.Title),
                new TextColumn<Model, string?>("Title5", x => x.Title),
                new TextColumn<Model, string?>("Title6", x => x.Title),
                new TextColumn<Model, string?>("Title7", x => x.Title),
                new TextColumn<Model, string?>("Title8", x => x.Title),
                new TextColumn<Model, string?>("Title9", x => x.Title),
                new TextColumn<Model, string?>("Title10", x => x.Title),
                new TextColumn<Model, string?>("Title11", x => x.Title),
                new TextColumn<Model, string?>("Title12", x => x.Title),
                new TextColumn<Model, string?>("Title13", x => x.Title),
                new TextColumn<Model, string?>("Title14", x => x.Title),
                new TextColumn<Model, string?>("Title15", x => x.Title),
            ]);

            // Scroll all the way to the right.
            target.Scroll!.Offset = target.Scroll.Offset.WithX(target.Scroll.Extent.Width);
            target.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            // Replace the source. Unmeasured Auto columns reserve their minimum width while the
            // retained row viewport keeps the realized controls at the scrolled position.
            var newSource = new FlatTreeDataGridSource<Model>(items)
            {
                Columns =
                {
                    new TextColumn<Model, int>("ID", x => x.Id),
                    new TextColumn<Model, string?>("Title1", x => x.Title),
                    new TextColumn<Model, string?>("Title2", x => x.Title),
                    new TextColumn<Model, string?>("Title3", x => x.Title),
                    new TextColumn<Model, string?>("Title4", x => x.Title),
                    new TextColumn<Model, string?>("Title5", x => x.Title),
                    new TextColumn<Model, string?>("Title6", x => x.Title),
                    new TextColumn<Model, string?>("Title7", x => x.Title),
                    new TextColumn<Model, string?>("Title8", x => x.Title),
                    new TextColumn<Model, string?>("Title9", x => x.Title),
                    new TextColumn<Model, string?>("Title10", x => x.Title),
                    new TextColumn<Model, string?>("Title11", x => x.Title),
                    new TextColumn<Model, string?>("Title12", x => x.Title),
                    new TextColumn<Model, string?>("Title13", x => x.Title),
                    new TextColumn<Model, string?>("Title14", x => x.Title),
                    new TextColumn<Model, string?>("Title15", x => x.Title),
                }
            };

            target.Source = newSource;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(30, newSource.Columns[1].ActualWidth);
            Assert.Equal(30, newSource.Columns[2].ActualWidth);
            Assert.Equal(30, newSource.Columns[3].ActualWidth);
            Assert.Equal(30, newSource.Columns[4].ActualWidth);

            for (var i = 5; i < 12; ++i)
                Assert.Equal(30, newSource.Columns[i].ActualWidth);

            AssertRealizedCells(target, (columnHeaders, cells) =>
            {
                Assert.Equal(4, cells.Count);
                Assert.Equal(12, cells[0].ColumnIndex);
                Assert.Equal(13, cells[1].ColumnIndex);
                Assert.Equal(14, cells[2].ColumnIndex);
                Assert.Equal(15, cells[3].ColumnIndex);

                Assert.Equal(12, columnHeaders[0].ColumnIndex);
                Assert.Equal(13, columnHeaders[1].ColumnIndex);
                Assert.Equal(14, columnHeaders[2].ColumnIndex);
                Assert.Equal(15, columnHeaders[3].ColumnIndex);

                Assert.Equal(columnHeaders[0].Bounds.Left, cells[0].Bounds.Left);
                Assert.Equal(columnHeaders[1].Bounds.Left, cells[1].Bounds.Left);
                Assert.Equal(columnHeaders[2].Bounds.Left, cells[2].Bounds.Left);
                Assert.Equal(columnHeaders[3].Bounds.Left, cells[3].Bounds.Left);
            });
            return;

            static void AssertRealizedCells(TreeDataGridControl target, Action<List<TreeDataGridColumnHeader>, List<TreeDataGridCell>> assert)
            {
                var columnHeaders = target.ColumnHeadersPresenter!.GetRealizedElements()
                    .Cast<TreeDataGridColumnHeader>()
                    .OrderBy(x=>x.ColumnIndex)
                    .ToList();

                var rows = target.RowsPresenter!.GetRealizedElements().Cast<TreeDataGridRow>();

                foreach (var row in rows)
                {
                    var cells = row.CellsPresenter!.GetRealizedElements()
                        .Cast<TreeDataGridCell>()
                        .OrderBy(x => x.ColumnIndex)
                        .ToList();

                    assert(columnHeaders, cells);
                }
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Use_TextCell_StringFormat()
        {
            var (target, items) = CreateTarget(columns: new IColumn<Model>[]
            {
                new TextColumn<Model, string?>("Title", x => x.Title, options: new()
                {
                    StringFormat = "Hello {0}"
                }),
            });

            var rows = target.RowsPresenter!
                .GetVisualChildren()
                .Cast<TreeDataGridRow>()
                .ToList();

            Assert.Equal(10, rows.Count);

            for (var i = 0; i < rows.Count; i++)
            {
                var cell = Assert.IsType<TreeDataGridTextCell>(
                    Assert.Single(rows[i].CellsPresenter!.GetVisualChildren().Cast<TreeDataGridCell>()));
                Assert.Equal($"Hello Item {i}", cell.Value);
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Use_TextCell_StringFormat_When_Model_Is_Updated()
        {
            var (target, items) = CreateTarget(columns: new IColumn<Model>[]
            {
                new TextColumn<Model, string?>("Title", x => x.Title, options: new()
                {
                    StringFormat = "Hello {0}"
                }),
            });

            var rows = target.RowsPresenter!
                .GetVisualChildren()
                .Cast<TreeDataGridRow>()
                .ToList();

            Assert.Equal(10, rows.Count);
            items[1].Title = "World";
            var cell = Assert.IsType<TreeDataGridTextCell>(target.TryGetCell(0, 1));

            Assert.Equal("Hello World", cell.Value);
        }

        public class RemoveItems
        {
            [AvaloniaFact(Timeout = 10000)]
            public void Can_Remove_Range_Within_Realized_Elements()
            {
                var (target, items) = CreateTarget();

                target.Scroll!.Offset = new Vector(0, 100);
                Layout(target);

                AssertRowIndexes(target, 10, 10);

                items.RemoveRange(12, 4);
                Layout(target);

                AssertRowIndexes(target, 10, 10);
                Assert.Equal(new Vector(0, 100), target.Scroll.Offset);
            }

            [AvaloniaFact(Timeout = 10000)]
            public void Can_Remove_Range_Within_Realized_Elements_When_Scrolled_To_End()
            {
                var (target, items) = CreateTarget(itemCount: 20);

                target.Scroll!.Offset = new Vector(0, 100);
                Layout(target);

                AssertRowIndexes(target, 10, 10);

                items.RemoveRange(12, 4);
                Layout(target);

                AssertRowIndexes(target, 6, 10);
                Assert.Equal(new Vector(0, 60), target.Scroll.Offset);
            }

            [AvaloniaFact(Timeout = 10000)]
            public void Can_Remove_Range_Of_All_Realized_Elements()
            {
                var (target, items) = CreateTarget();

                target.Scroll!.Offset = new Vector(0, 100);
                Layout(target);

                AssertRowIndexes(target, 10, 10);

                items.RemoveRange(10, 10);
                Layout(target);

                AssertRowIndexes(target, 10, 10);
                Assert.Equal(new Vector(0, 100), target.Scroll.Offset);
            }

            [AvaloniaFact(Timeout = 10000)]
            public void Can_Remove_Range_Of_All_Realized_Elements_When_Scrolled_To_End()
            {
                var (target, items) = CreateTarget(itemCount: 20);

                target.Scroll!.Offset = new Vector(0, 100);
                Layout(target);

                AssertRowIndexes(target, 10, 10);

                items.RemoveRange(10, 10);
                Layout(target);

                AssertRowIndexes(target, 0, 10);
                Assert.Equal(new Vector(0, 0), target.Scroll.Offset);
            }

            [AvaloniaFact(Timeout = 10000)]
            public void Can_Remove_Range_Spanning_Beginning_Of_Realized_Elements_When_Scrolled_To_End()
            {
                var (target, items) = CreateTarget(itemCount: 20);

                target.Scroll!.Offset = new Vector(0, 100);
                Layout(target);

                AssertRowIndexes(target, 10, 10);

                items.RemoveRange(5, 10);
                Layout(target);

                AssertRowIndexes(target, 0, 10);
                Assert.Equal(new Vector(0, 0), target.Scroll.Offset);
            }

            [AvaloniaFact(Timeout = 10000)]
            public void Can_Remove_Range_Spanning_End_Of_Realized_Elements()
            {
                var (target, items) = CreateTarget();

                target.Scroll!.Offset = new Vector(0, 100);
                Layout(target);

                AssertRowIndexes(target, 10, 10);

                items.RemoveRange(15, 10);
                Layout(target);

                AssertRowIndexes(target, 10, 10);
                Assert.Equal(new Vector(0, 100), target.Scroll.Offset);
            }

            [AvaloniaFact(Timeout = 10000)]
            public void Can_Remove_Selected_Item()
            {
                var (target, items) = CreateTarget();

                Layout(target);
                target.RowSelection!.Select(3);

                Assert.Equal(3, target.RowSelection.SelectedIndex);

                items.RemoveAt(3);

                Assert.Equal(-1, target.RowSelection.SelectedIndex);
            }

            [AvaloniaFact(Timeout = 10000)]
            public void Can_Remove_Selected_Item_Sorted()
            {
                var (target, items) = CreateTarget();
                target.Source!.SortBy(target.Columns![0], ListSortDirection.Descending);

                Layout(target);
                target.RowSelection!.Select(3);

                Assert.Equal(3, target.RowSelection.SelectedIndex);

                items.RemoveAt(3);

                Assert.Equal(-1, target.RowSelection.SelectedIndex);
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Show_Horizontal_ScrollBar()
        {
            var (target, items) = CreateTarget(columns:
            [
                new TextColumn<Model, int>("ID", x => x.Id, width: new GridLength(100, GridUnitType.Pixel)),
                new TextColumn<Model, string?>("Title1", x => x.Title,  width: new GridLength(100, GridUnitType.Pixel)),
            ]);
            var scroll = Assert.IsType<ScrollViewer>(target.Scroll);
            var headerScroll = Assert.IsType<ScrollViewer>(
                target.GetVisualDescendants().Single(x => x.Name == "PART_HeaderScrollViewer"));

            Assert.Equal(new(100, 100), scroll.Viewport);
            Assert.Equal(new(200, 1000), scroll.Extent);
            Assert.Equal(new(100, 0), headerScroll.Viewport);
            Assert.Equal(new(200, 0), headerScroll.Extent);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Show_Horizontal_ScrollBar_With_No_Initial_Rows()
        {
            var (target, items) = CreateTarget(columns:
            [
                new TextColumn<Model, int>("ID", x => x.Id, width: new GridLength(100, GridUnitType.Pixel)),
                new TextColumn<Model, string?>("Title1", x => x.Title,  width: new GridLength(100, GridUnitType.Pixel)),
            ], itemCount: 0);
            var scroll = Assert.IsType<ScrollViewer>(target.Scroll);
            var headerScroll = Assert.IsType<ScrollViewer>(
                target.GetVisualDescendants().Single(x => x.Name == "PART_HeaderScrollViewer"));

            Assert.Equal(new(100, 100), scroll.Viewport);
            Assert.Equal(new(200, 100), scroll.Extent);
            Assert.Equal(new(100, 0), headerScroll.Viewport);
            Assert.Equal(new(200, 0), headerScroll.Extent);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Should_Preserve_Horizontal_ScrollBar_When_Rows_Removed()
        {
            var (target, items) = CreateTarget(columns:
            [
                new TextColumn<Model, int>("ID", x => x.Id, width: new GridLength(100, GridUnitType.Pixel)),
                new TextColumn<Model, string?>("Title1", x => x.Title,  width: new GridLength(100, GridUnitType.Pixel)),
            ]);
            var scroll = Assert.IsType<ScrollViewer>(target.Scroll);
            var headerScroll = Assert.IsType<ScrollViewer>(
                target.GetVisualDescendants().Single(x => x.Name == "PART_HeaderScrollViewer"));

            scroll.PropertyChanged += (s, e) =>
            {
                if (e.Property == ScrollViewer.ExtentProperty)
                {
                }
            };
            items.Clear();
            target.UpdateLayout();

            Assert.Equal(new(100, 100), scroll.Viewport);
            Assert.Equal(new(200, 100), scroll.Extent);
            Assert.Equal(new(100, 0), headerScroll.Viewport);
            Assert.Equal(new(200, 0), headerScroll.Extent);
        }

        private static void AssertRowIndexes(TreeDataGridControl target, int firstRowIndex, int rowCount)
        {
            var presenter = target.RowsPresenter;

            Assert.NotNull(presenter);

            var rowIndexes = presenter?.GetVisualChildren()
                .Cast<TreeDataGridRow>()
                .Where(x => x.IsVisible)
                .Select(x => x.RowIndex)
                .OrderBy(x => x)
                .ToList();

            Assert.Equal(
                Enumerable.Range(firstRowIndex, rowCount),
                rowIndexes);

            rowIndexes = presenter!.RealizedElements
                .Cast<TreeDataGridRow>()
                .Where(x => x.IsVisible)
                .Select(x => x.RowIndex)
                .OrderBy(x => x)
                .ToList();

            Assert.Equal(
                Enumerable.Range(firstRowIndex, rowCount),
                rowIndexes);
        }

        private static void AssertColumnIndexes(TreeDataGridControl target, int firstColumnIndex, int columnCount)
        {
            var presenter = target.ColumnHeadersPresenter;

            Assert.NotNull(presenter);

            var columnIndexes = presenter?.GetVisualChildren()
                .Cast<TreeDataGridColumnHeader>()
                .Where(x => x.IsVisible)
                .Select(x => x.ColumnIndex)
                .OrderBy(x => x)
                .ToList();

            Assert.Equal(
                Enumerable.Range(firstColumnIndex, columnCount),
                columnIndexes);

            columnIndexes = presenter!.RealizedElements
                .Cast<TreeDataGridColumnHeader>()
                .Where(x => x.IsVisible)
                .Select(x => x.ColumnIndex)
                .OrderBy(x => x)
                .ToList();

            Assert.Equal(
                Enumerable.Range(firstColumnIndex, columnCount),
                columnIndexes);
        }

        private static void AssertInteractionSelection(TreeDataGridControl target, params int[] selected)
        {
            var selection = (ITreeDataGridSelectionInteraction)target.RowSelection!;

            for (var i = 0; i < target.Rows!.Count; ++i)
            {
                Assert.Equal(selected.Contains(i), selection.IsRowSelected(i));
            }
        }

        private static void AssertModelSubscriptions(IReadOnlyList<Model> items)
        {
            for (var i = 0; i < items.Count; ++i)
                Assert.Equal(i < 10 ? 2 : 0, items[i].PropertyChangedSubscriberCount());
        }

        private static (TreeDataGridControl, AvaloniaList<Model>) CreateTarget(IEnumerable<Model>? models = null,
            IEnumerable<IColumn<Model>>? columns = null,
            int itemCount = 100,
            bool runLayout = true,
            double headerPresenterSize = 0)
        {
            AvaloniaList<Model>? items = null;
            if (models == null)
            {
                items = new AvaloniaList<Model>(Enumerable.Range(0, itemCount).Select(x =>
                    new Model
                    {
                        Id = x,
                        Title = "Item " + x,
                    }));
            }
            else
            {
                items = new AvaloniaList<Model>(models);
            }


            var source = new FlatTreeDataGridSource<Model>(items);
            source.RowSelection!.SingleSelect = false;

            if (columns is object)
            {
                foreach (var column in columns)
                    source.Columns.Add(column);
            }
            else
            {
                source.Columns.Add(new TextColumn<Model, int>("ID", x => x.Id));
                source.Columns.Add(new TextColumn<Model, string?>("Title", x => x.Title, (o, v) => o.Title = v));
            }

            var target = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(headerPresenterSize),
                Source = source,
            };

            var root = new TestWindow(target)
            {
                Styles =
                {
                    new Style(x => x.Is<TreeDataGridRow>())
                    {
                        Setters =
                        {
                            new Setter(TreeDataGridRow.TemplateProperty, TestTemplates.TreeDataGridRowTemplate()),
                        }
                    },
                    new Style(x => x.Is<TreeDataGridCell>())
                    {
                        Setters =
                        {
                            new Setter(TreeDataGridCell.HeightProperty, 10.0),
                        }
                    }
                }
            };

            if (runLayout)
            {
                root.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
            }

            return (target, items);
        }

        private static int EventSubscriberCount(object target, Type declaringType, string eventName)
        {
            while (declaringType is not null)
            {
                var field = declaringType.GetField(eventName,
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly);
                if (field is not null) return (field.GetValue(target) as Delegate)?.GetInvocationList().Length ?? 0;
                declaringType = declaringType.BaseType!;
            }
            return 0;
        }

        private static void Layout(TreeDataGridControl target)
        {
            target.UpdateLayout();
        }

        private static TextColumnOptions<Model> MinWidth(double min)
        {
            return new TextColumnOptions<Model>
            {
                MinWidth = new GridLength(min, GridUnitType.Pixel),
            };
        }

        private static TextColumnOptions<Model> MaxWidth(double max)
        {
            return new TextColumnOptions<Model>
            {
                MaxWidth = new GridLength(max, GridUnitType.Pixel),
            };
        }

        private sealed class ResourcePropertyOwner : AvaloniaObject
        {
        }

        private class Model : NotifyingBase
        {
            private bool _isActive;
            private string? _title;

            public int Id { get; set; }
            public bool IsActive
            {
                get => _isActive;
                set => RaiseAndSetIfChanged(ref _isActive, value);
            }

            public string? Title
            {
                get => _title;
                set => RaiseAndSetIfChanged(ref _title, value);
            }
        }
    }
}
