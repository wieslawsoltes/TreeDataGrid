using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using Core = global::TreeDataGrid.Abstractions;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class SortMemberPathAndMultiSortTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void TemplateColumn_With_Dotted_SortMemberPath_Sorts_On_Header_Click_Without_Custom_Comparers()
        {
            var items = new[]
            {
                new OrderItem("Order3", new Category("Zebra"), 2, false),
                new OrderItem("Order1", null, 1, false),
                new OrderItem("Order2", new Category("Alpha"), 3, false),
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTemplateColumn
            {
                Header = "Category",
                SortMemberPath = "Category.Name",
                CellTemplate = new FuncDataTemplate<OrderItem>((item, _) => new TextBlock { Text = item?.Category?.Name ?? "" }),
                Width = new GridLength(160),
            });

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var header = GetHeader(grid, 0);
                ClickHeader(header);

                var asc = Enumerable.Range(0, grid.Rows!.Count)
                    .Select(i => ((OrderItem)grid.Rows[i].Model!).Name)
                    .ToArray();
                Assert.Equal(new[] { "Order1", "Order2", "Order3" }, asc);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns![0].SortDirection);

                ClickHeader(header);

                var desc = Enumerable.Range(0, grid.Rows.Count)
                    .Select(i => ((OrderItem)grid.Rows[i].Model!).Name)
                    .ToArray();
                Assert.Equal(new[] { "Order3", "Order2", "Order1" }, desc);
                Assert.Equal(ListSortDirection.Descending, grid.Columns[0].SortDirection);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Shared_SortMemberPath_Synchronizes_Headers_And_Toggles_Consistently_Including_Hidden_To_Visible()
        {
            var items = new[]
            {
                new OrderItem("Second", null, 20, false),
                new OrderItem("First", null, 10, false),
                new OrderItem("Third", null, 30, false),
            };

            var statusCol = new TreeDataGridTextColumn
            {
                Header = "Status",
                Binding = new Binding("Status"),
                SortMemberPath = "Status",
                Width = new GridLength(100),
            };
            var progressCol = new TreeDataGridTemplateColumn
            {
                Header = "Progress",
                SortMemberPath = "Status",
                CellTemplate = new FuncDataTemplate<OrderItem>((item, _) => new TextBlock { Text = $"{item?.Status}%" }),
                Width = new GridLength(100),
            };
            var extraProgressCol = new TreeDataGridTemplateColumn
            {
                Header = "Extra",
                SortMemberPath = "Status",
                IsVisible = false,
                CellTemplate = new FuncDataTemplate<OrderItem>((item, _) => new TextBlock { Text = $"{item?.Status}" }),
                Width = new GridLength(100),
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(statusCol);
            grid.ColumnDefinitions.Add(progressCol);
            grid.ColumnDefinitions.Add(extraProgressCol);

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                ClickHeader(GetHeader(grid, 1));
                Assert.Equal(ListSortDirection.Ascending, grid.Columns![0].SortDirection);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[1].SortDirection);

                // Clicking the sibling header immediately toggles both to Descending.
                ClickHeader(GetHeader(grid, 0));
                Assert.Equal(ListSortDirection.Descending, grid.Columns[0].SortDirection);
                Assert.Equal(ListSortDirection.Descending, grid.Columns[1].SortDirection);

                // Revealing the hidden sibling picks up Descending immediately.
                extraProgressCol.IsVisible = true;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(3, grid.Columns.Count);
                Assert.Equal(ListSortDirection.Descending, grid.Columns[2].SortDirection);

                // Hiding one shared-path column keeps the active sort on remaining visible peers.
                statusCol.IsVisible = false;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.True(grid.Source!.IsSorted);
                Assert.Equal(ListSortDirection.Descending, grid.Columns[0].SortDirection);
                Assert.Equal(ListSortDirection.Descending, grid.Columns[1].SortDirection);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Programmatic_SortBy_Followed_By_Header_Click_Immediately_Toggles_Direction()
        {
            var items = new[]
            {
                new OrderItem("Bravo", null, 2, false),
                new OrderItem("Alpha", null, 1, false),
                new OrderItem("Charlie", null, 3, false),
            };

            var source = new FlatTreeDataGridSource<OrderItem>(items)
            {
                Columns =
                {
                    new TextColumn<OrderItem, string>("Name", x => x.Name, new GridLength(160)),
                    new TextColumn<OrderItem, int>("Status", x => x.Status, new GridLength(100)),
                },
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                Source = source,
            };

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.True(((ITreeDataGridSource)source).SortBy(source.Columns[0], ListSortDirection.Ascending));
                Assert.Equal(ListSortDirection.Ascending, source.Columns[0].SortDirection);

                // First user click must immediately flip Ascending -> Descending (Issue #29).
                ClickHeader(GetHeader(grid, 0));

                Assert.Equal(ListSortDirection.Descending, source.Columns[0].SortDirection);
                var names = Enumerable.Range(0, grid.Rows!.Count)
                    .Select(i => ((OrderItem)grid.Rows[i].Model!).Name)
                    .ToArray();
                Assert.Equal(new[] { "Charlie", "Bravo", "Alpha" }, names);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Declarative_SortDescriptions_Apply_MultiColumn_Initial_Sort_For_ItemsSource_And_Core_Model()
        {
            var items = new[]
            {
                new OrderItem("Charlie", null, 1, false),
                new OrderItem("Delta", null, 2, true),
                new OrderItem("Alpha", null, 3, false),
                new OrderItem("Bravo", null, 4, true),
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
            };
            grid.ColumnDefinitions.Add(new TreeDataGridCheckBoxColumn { Header = "Pinned", Binding = new Binding("IsPinned"), Width = new GridLength(80) });
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = new GridLength(160) });
            grid.SortDescriptions.Add(new TreeDataGridSortDescription("IsPinned", ListSortDirection.Descending));
            grid.SortDescriptions.Add(new TreeDataGridSortDescription("Name", ListSortDirection.Ascending));
            grid.ItemsSource = items;

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var ordered = Enumerable.Range(0, grid.Rows!.Count)
                    .Select(i => ((OrderItem)grid.Rows[i].Model!).Name)
                    .ToArray();
                Assert.Equal(new[] { "Bravo", "Delta", "Alpha", "Charlie" }, ordered);
                Assert.Equal(ListSortDirection.Descending, grid.Columns![0].SortDirection);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[1].SortDirection);

                // Also verify declarative SortDescriptions against a Core Model source.
                using var coreSource = new Core.FlatTreeDataGridSource<OrderItem>(items);
                coreSource.Columns.Add(new Core.Models.CheckBoxColumn<OrderItem>("Pinned", x => x.IsPinned));
                coreSource.Columns.Add(new Core.Models.TextColumn<OrderItem, string>("Name", x => x.Name));

                grid.Model = coreSource;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var coreOrdered = Enumerable.Range(0, grid.Rows.Count)
                    .Select(i => ((OrderItem)grid.Rows[i].Model!).Name)
                    .ToArray();
                Assert.Equal(new[] { "Bravo", "Delta", "Alpha", "Charlie" }, coreOrdered);
                Assert.Equal(ListSortDirection.Descending, coreSource.Columns[0].SortDirection);
                Assert.Equal(ListSortDirection.Ascending, coreSource.Columns[1].SortDirection);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Hierarchical_Legacy_Source_Supports_MultiColumn_SortBy()
        {
            var rootB = new TreeNode("B", true, new[]
            {
                new TreeNode("Z", false),
                new TreeNode("A", true),
                new TreeNode("B", true),
            });
            var rootA = new TreeNode("A", false);
            var rootC = new TreeNode("A", true);

            using var source = new HierarchicalTreeDataGridSource<TreeNode>(new[] { rootB, rootA, rootC })
            {
                Columns =
                {
                    new HierarchicalExpanderColumn<TreeNode>(
                        new TextColumn<TreeNode, string>("Name", x => x.Name),
                        x => x.Children),
                    new CheckBoxColumn<TreeNode>("Pinned", x => x.IsPinned),
                },
            };
            source.ExpandAll();

            Assert.True(source.SortBy(new[]
            {
                new TreeDataGridSortDescription("IsPinned", ListSortDirection.Descending),
                new TreeDataGridSortDescription("Name", ListSortDirection.Ascending),
            }));

            var ordered = Enumerable.Range(0, source.Rows.Count)
                .Select(i => (TreeNode)source.Rows[i].Model!)
                .Select(n => $"{(n.IsPinned ? "*" : "")}{n.Name}")
                .ToArray();
            Assert.Equal(new[] { "*A", "*B", "*A", "*B", "Z", "A" }, ordered);
            Assert.Equal(ListSortDirection.Descending, source.Columns[1].SortDirection);
            Assert.Equal(ListSortDirection.Ascending, source.Columns[0].SortDirection);
        }

        private static TreeDataGridColumnHeader GetHeader(TreeDataGridControl grid, int columnIndex)
        {
            return grid.ColumnHeadersPresenter!
                .GetVisualChildren()
                .OfType<TreeDataGridColumnHeader>()
                .Single(h => h.ColumnIndex == columnIndex);
        }

        private static void ClickHeader(TreeDataGridColumnHeader header)
        {
            header.RaiseEvent(new RoutedEventArgs(TreeDataGridColumnHeader.ClickEvent, header));
            Dispatcher.UIThread.RunJobs();
        }

        private static TestWindow CreateWindow(TreeDataGridControl target)
        {
            return new TestWindow(target, new Size(600, 400))
            {
                Styles =
                {
                    TestTemplates.TreeDataGridRowStyle,
                },
            };
        }

        private sealed record Category(string Name);
        private sealed record OrderItem(string Name, Category? Category, int Status, bool IsPinned);
        private sealed class TreeNode
        {
            public TreeNode(string name, bool isPinned, IReadOnlyList<TreeNode>? children = null)
            {
                Name = name;
                IsPinned = isPinned;
                Children = children ?? Array.Empty<TreeNode>();
            }
            public string Name { get; }
            public bool IsPinned { get; }
            public IReadOnlyList<TreeNode> Children { get; }
        }
    }
}
