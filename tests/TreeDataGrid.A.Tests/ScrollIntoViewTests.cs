using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using Core = global::TreeDataGrid.Abstractions;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class ScrollIntoViewTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void ScrollIntoView_Scrolls_To_OffScreen_Virtualized_Row_In_Flat_Source_And_After_Sort_And_Filter()
        {
            var items = Enumerable.Range(0, 120).Select(i => new RowItem($"Item {i:D3}", i)).ToList();
            using var source = new FlatTreeDataGridSource<RowItem>(items)
            {
                Columns = { new TextColumn<RowItem, string>("Name", x => x.Name, new GridLength(180)) },
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(24),
                Source = source,
            };

            var window = CreateWindow(grid, new Size(400, 160));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var targetItem = items[95];
                Assert.Null(grid.TryGetRow(95));

                var row = Assert.IsType<TreeDataGridRow>(grid.ScrollIntoView(targetItem));
                Assert.Equal(95, row.RowIndex);
                Assert.NotNull(grid.TryGetRow(95));

                // Sort descending -> Item 005 moves near the bottom (index 114).
                Assert.True(((ITreeDataGridSource)source).SortBy(source.Columns[0], ListSortDirection.Descending));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var sortedRow = Assert.IsType<TreeDataGridRow>(grid.ScrollIntoView(items[5]));
                Assert.Equal(114, sortedRow.RowIndex);

                // Filter to even items -> scroll to index 50 (Item 018 in descending order).
                source.Filter(x => x.Index % 2 == 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var filteredTarget = items[18];
                var filteredRow = Assert.IsType<TreeDataGridRow>(grid.ScrollIntoView(filteredTarget));
                Assert.Same(filteredTarget, grid.Rows![filteredRow.RowIndex].Model);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void ScrollIntoView_Expands_Ancestors_On_Demand_For_Hierarchical_Item_And_IndexPath()
        {
            var roots = new List<TreeNode>();
            for (var i = 0; i < 40; ++i)
            {
                var node = new TreeNode($"Root {i}");
                if (i == 30)
                {
                    var child = new TreeNode("Child 30.0");
                    child.Children.Add(new TreeNode("Leaf 30.0.0"));
                    child.Children.Add(new TreeNode("Leaf 30.0.1"));
                    node.Children.Add(child);
                }
                roots.Add(node);
            }

            var deepLeaf = roots[30].Children[0].Children[1];

            using var core = new Core.HierarchicalTreeDataGridSource<TreeNode>(roots);
            core.Columns.Add(new Core.Models.HierarchicalExpanderColumn<TreeNode>(
                new Core.Models.TextColumn<TreeNode, string>("Name", x => x.Name),
                x => x.Children));

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(24),
                Model = core,
            };

            var window = CreateWindow(grid, new Size(400, 160));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Leaf is collapsed initially.
                Assert.Equal(-1, grid.Rows!.FindRowIndex(deepLeaf));

                var realized = Assert.IsType<TreeDataGridRow>(grid.ScrollIntoView(deepLeaf));
                Assert.Same(deepLeaf, grid.Rows[realized.RowIndex].Model);

                // Also verify Core.IndexPath overload after collapsing all.
                core.CollapseAll();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var realizedByPath = Assert.IsType<TreeDataGridRow>(grid.ScrollIntoView(new Core.IndexPath(30, 0, 0)));
                Assert.Same(roots[30].Children[0].Children[0], grid.Rows[realizedByPath.RowIndex].Model);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void ScrollIntoView_Defers_When_Hidden_Or_Not_Yet_Populated_And_Supersedes_Earlier_Request()
        {
            var items = new ObservableCollection<RowItem>();
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(24),
                IsVisible = false,
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = new GridLength(160) });

            var firstTarget = new RowItem("Target First", 40);
            var secondTarget = new RowItem("Target Second", 90);

            // Called before window attach, while hidden and empty -> deferred.
            Assert.Null(grid.ScrollIntoView(firstTarget));
            // Subsequent call supersedes the earlier pending request.
            Assert.Null(grid.ScrollIntoView(secondTarget));

            var window = CreateWindow(grid, new Size(400, 160));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                for (var i = 0; i < 110; ++i)
                {
                    if (i == 40) items.Add(firstTarget);
                    else if (i == 90) items.Add(secondTarget);
                    else items.Add(new RowItem($"Row {i}", i));
                }

                // Make grid visible -> deferred scroll completes to secondTarget (row 90), NOT firstTarget (row 40).
                grid.IsVisible = true;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.NotNull(grid.TryGetRow(90));
                Assert.Null(grid.TryGetRow(40));
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void ScrollIntoView_FocusRow_Only_Focuses_When_Focus_Is_Within_Grid()
        {
            var items = Enumerable.Range(0, 60).Select(i => new RowItem($"Row {i}", i)).ToList();
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(24),
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = new GridLength(160) });

            var outsideButton = new Button { Content = "Outside" };
            var panel = new DockPanel();
            DockPanel.SetDock(outsideButton, Dock.Top);
            panel.Children.Add(outsideButton);
            panel.Children.Add(grid);

            var window = new TestWindow(panel, new Size(400, 200))
            {
                Styles =
                {
                    TestTemplates.TreeDataGridRowStyle,
                },
            };

            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Focus is outside the grid -> focusRow: true must NOT steal focus.
                outsideButton.Focus();
                Dispatcher.UIThread.RunJobs();
                Assert.True(outsideButton.IsFocused);

                var row50 = grid.ScrollIntoView(items[50], focusRow: true);
                Assert.NotNull(row50);
                Assert.True(outsideButton.IsFocused);

                // Focus is inside the grid -> focusRow: true moves focus to the scrolled row even across virtualized jumps.
                var cellInRow50 = grid.TryGetCell(0, 50)!;
                cellInRow50.Focusable = true;
                cellInRow50.Focus();
                Dispatcher.UIThread.RunJobs();
                Assert.True(grid.IsKeyboardFocusWithin);

                var row5 = Assert.IsType<TreeDataGridRow>(grid.ScrollIntoView(items[5], focusRow: true));
                Assert.Equal(5, row5.RowIndex);
                Assert.True(row5.IsKeyboardFocusWithin);

                // Scrolling to an absent item on a populated laid-out grid must not leave a perpetual pending request.
                Assert.Null(grid.ScrollIntoView(new RowItem("Missing", 999)));
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(5, row5.RowIndex);
            }
            finally
            {
                window.Close();
            }
        }

        private static TestWindow CreateWindow(TreeDataGridControl target, Size size)
        {
            var rowHeightStyle = new Style(x => x.OfType<TreeDataGridRow>())
            {
                Setters = { new Setter(Layoutable.HeightProperty, 24.0) },
            };

            return new TestWindow(target, size)
            {
                Styles =
                {
                    TestTemplates.TreeDataGridRowStyle,
                    TestTemplates.TreeDataGridExpanderCellStyle,
                    rowHeightStyle,
                },
            };
        }

        private sealed record RowItem(string Name, int Index);

        private sealed class TreeNode
        {
            public TreeNode(string name) => Name = name;
            public string Name { get; }
            public List<TreeNode> Children { get; } = new();
        }
    }
}
