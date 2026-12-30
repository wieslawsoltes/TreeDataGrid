using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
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
    public class SortResetAndCommandTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void ITreeDataGridSource_ClearSort_Works_Polymorphically_For_Flat_And_Hierarchical()
        {
            var flatItems = new[] { new Item("C", 3), new Item("A", 1), new Item("B", 2) };
            using var flat = new FlatTreeDataGridSource<Item>(flatItems)
            {
                Columns = { new TextColumn<Item, string>("Name", x => x.Name) },
            };
            ITreeDataGridSource flatSource = flat;
            Assert.True(flatSource.SortBy(flatSource.Columns[0], ListSortDirection.Ascending));
            Assert.Equal(new[] { "A", "B", "C" }, Enumerable.Range(0, flat.Rows.Count).Select(i => ((Item)flat.Rows[i].Model!).Name).ToArray());

            flatSource.ClearSort();
            Assert.False(flatSource.IsSorted);
            Assert.Null(flatSource.Columns[0].SortDirection);
            Assert.Equal(new[] { "C", "A", "B" }, Enumerable.Range(0, flat.Rows.Count).Select(i => ((Item)flat.Rows[i].Model!).Name).ToArray());

            var treeItems = new[]
            {
                new TreeItem("Z", new[] { new TreeItem("B"), new TreeItem("A") }),
                new TreeItem("M"),
            };
            using var tree = new HierarchicalTreeDataGridSource<TreeItem>(treeItems)
            {
                Columns =
                {
                    new HierarchicalExpanderColumn<TreeItem>(
                        new TextColumn<TreeItem, string>("Name", x => x.Name),
                        x => x.Children),
                },
            };
            tree.ExpandAll();
            ITreeDataGridSource treeSource = tree;
            Assert.True(treeSource.SortBy(treeSource.Columns[0], ListSortDirection.Ascending));
            Assert.Equal(new[] { "M", "Z", "A", "B" }, Enumerable.Range(0, tree.Rows.Count).Select(i => ((TreeItem)tree.Rows[i].Model!).Name).ToArray());

            treeSource.ClearSort();
            Assert.False(treeSource.IsSorted);
            Assert.Null(treeSource.Columns[0].SortDirection);
            Assert.Equal(new[] { "Z", "B", "A", "M" }, Enumerable.Range(0, tree.Rows.Count).Select(i => ((TreeItem)tree.Rows[i].Model!).Name).ToArray());
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Ctrl_And_Cmd_Click_On_Sortable_Header_Resets_Sort_And_Next_Click_Starts_Ascending()
        {
            var items = new[] { new Item("Charlie", 3), new Item("Alpha", 1), new Item("Bravo", 2) };
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(32),
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("Name"),
                SortMemberPath = "Name",
                Width = new GridLength(140),
            });
            grid.ColumnDefinitions.Add(new TreeDataGridTemplateColumn
            {
                Header = "Alias",
                SortMemberPath = "Name",
                CellTemplate = new FuncDataTemplate<Item>((item, _) => new TextBlock { Text = item?.Name ?? "" }),
                Width = new GridLength(140),
            });

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var header0 = GetHeader(grid, 0);
                var header1 = GetHeader(grid, 1);

                // Sort ascending -> both shared-path headers show Ascending.
                PressAndReleaseHeader(window, header0, RawInputModifiers.None);
                Assert.True(grid.Source!.IsSorted);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns![0].SortDirection);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[1].SortDirection);

                // Ctrl+Click resets sort globally and clears both arrows.
                PressAndReleaseHeader(window, header0, RawInputModifiers.Control);
                Assert.False(grid.Source.IsSorted);
                Assert.Null(grid.Columns[0].SortDirection);
                Assert.Null(grid.Columns[1].SortDirection);
                Assert.Equal(new[] { "Charlie", "Alpha", "Bravo" }, GetRowNames(grid));

                // Next normal click starts Ascending again.
                PressAndReleaseHeader(window, header0, RawInputModifiers.None);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[0].SortDirection);

                // Cmd+Click (macOS Meta) on sibling header also resets sort globally.
                PressAndReleaseHeader(window, header1, RawInputModifiers.Meta);
                Assert.False(grid.Source.IsSorted);
                Assert.Null(grid.Columns[0].SortDirection);
                Assert.Null(grid.Columns[1].SortDirection);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Ctrl_Click_On_NonSortable_Column_Does_Not_Clear_Active_Sort()
        {
            var items = new[] { new Item("Charlie", 3), new Item("Alpha", 1), new Item("Bravo", 2) };
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(32),
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("Name"),
                Width = new GridLength(140),
            });
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "NoSort",
                Binding = new Binding("Score"),
                CanUserSortColumn = false,
                Width = new GridLength(100),
            });
            grid.ColumnDefinitions.Add(new TreeDataGridTemplateColumn
            {
                Header = "Actions",
                CellTemplate = new FuncDataTemplate<Item>((_, _) => new TextBlock { Text = "..." }),
                Width = new GridLength(100),
            });

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var nameHeader = GetHeader(grid, 0);
                var noSortHeader = GetHeader(grid, 1);
                var actionsHeader = GetHeader(grid, 2);

                PressAndReleaseHeader(window, nameHeader, RawInputModifiers.None);
                Assert.True(grid.Source!.IsSorted);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns![0].SortDirection);

                // Ctrl+Click on explicitly non-sortable column leaves active sort untouched.
                PressAndReleaseHeader(window, noSortHeader, RawInputModifiers.Control);
                Assert.True(grid.Source.IsSorted);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[0].SortDirection);
                Assert.Equal(new[] { "Alpha", "Bravo", "Charlie" }, GetRowNames(grid));

                // Ctrl+Click on template column without SortMemberPath/comparer also leaves sort untouched.
                PressAndReleaseHeader(window, actionsHeader, RawInputModifiers.Control);
                Assert.True(grid.Source.IsSorted);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[0].SortDirection);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void AllowTriStateSorting_Cycles_Ascending_Descending_Unsorted()
        {
            var items = new[] { new Item("Charlie", 3), new Item("Alpha", 1), new Item("Bravo", 2) };
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(32),
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("Name"),
                AllowTriStateSorting = true,
                Width = new GridLength(140),
            });

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var header = GetHeader(grid, 0);

                PressAndReleaseHeader(window, header, RawInputModifiers.None);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns![0].SortDirection);
                Assert.Equal(new[] { "Alpha", "Bravo", "Charlie" }, GetRowNames(grid));

                PressAndReleaseHeader(window, header, RawInputModifiers.None);
                Assert.Equal(ListSortDirection.Descending, grid.Columns[0].SortDirection);
                Assert.Equal(new[] { "Charlie", "Bravo", "Alpha" }, GetRowNames(grid));

                PressAndReleaseHeader(window, header, RawInputModifiers.None);
                Assert.Null(grid.Columns[0].SortDirection);
                Assert.False(grid.Source!.IsSorted);
                Assert.Equal(new[] { "Charlie", "Alpha", "Bravo" }, GetRowNames(grid));
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void ColumnSorting_Event_Cancel_And_SortCommand_ResetSortCommand_Support_External_Sorting()
        {
            var items = new[] { new Item("Charlie", 3), new Item("Alpha", 1), new Item("Bravo", 2) };
            var sortInvocations = new List<TreeDataGridColumnSortingEventArgs>();
            var resetInvocations = new List<TreeDataGridColumnSortingEventArgs>();
            var cancelNext = true;

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(32),
                ItemsSource = items,
                SortCommand = new DelegateCommand(p =>
                {
                    var args = Assert.IsType<TreeDataGridColumnSortingEventArgs>(p);
                    sortInvocations.Add(args);
                    args.Column.SortDirection = args.RequestedDirection;
                }),
                ResetSortCommand = new DelegateCommand(p =>
                {
                    var args = Assert.IsType<TreeDataGridColumnSortingEventArgs>(p);
                    resetInvocations.Add(args);
                    args.Column.SortDirection = null;
                }),
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("Name"),
                Width = new GridLength(140),
            });

            var seenEvents = new List<TreeDataGridColumnSortingEventArgs>();
            grid.ColumnSorting += (_, e) =>
            {
                seenEvents.Add(e);
                if (cancelNext)
                {
                    e.Cancel = true;
                    cancelNext = false;
                }
            };

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var header = GetHeader(grid, 0);

                // First click canceled by ColumnSorting event -> neither built-in sort nor command runs.
                PressAndReleaseHeader(window, header, RawInputModifiers.None);
                Assert.Single(seenEvents);
                Assert.Empty(sortInvocations);
                Assert.False(grid.Source!.IsSorted);
                Assert.Null(grid.Columns![0].SortDirection);

                // Second click flows to SortCommand (built-in source stays unsorted while VM updates indicator).
                PressAndReleaseHeader(window, header, RawInputModifiers.None);
                Assert.Single(sortInvocations);
                Assert.Equal(ListSortDirection.Ascending, sortInvocations[0].RequestedDirection);
                Assert.Equal("Name", sortInvocations[0].SortMemberPath);
                Assert.False(grid.Source.IsSorted);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[0].SortDirection);

                // Ctrl+Click flows to ResetSortCommand.
                PressAndReleaseHeader(window, header, RawInputModifiers.Control);
                Assert.Single(resetInvocations);
                Assert.True(resetInvocations[0].IsResetRequested);
                Assert.Null(resetInvocations[0].RequestedDirection);
                Assert.Null(grid.Columns[0].SortDirection);
            }
            finally
            {
                window.Close();
            }
        }

        private static string[] GetRowNames(TreeDataGridControl grid) =>
            Enumerable.Range(0, grid.Rows!.Count)
                .Select(i => ((Item)grid.Rows[i].Model!).Name)
                .ToArray();

        private static TreeDataGridColumnHeader GetHeader(TreeDataGridControl grid, int columnIndex) =>
            grid.ColumnHeadersPresenter!
                .GetVisualChildren()
                .OfType<TreeDataGridColumnHeader>()
                .Single(h => h.ColumnIndex == columnIndex);

        private static void PressAndReleaseHeader(Window window, TreeDataGridColumnHeader header, RawInputModifiers modifiers)
        {
            var point = header.TranslatePoint(new Point(header.Bounds.Width / 2, header.Bounds.Height / 2), window);
            Assert.NotNull(point);
            window.MouseDown(point.Value, MouseButton.Left, modifiers);
            window.MouseUp(point.Value, MouseButton.Left, modifiers);
            Dispatcher.UIThread.RunJobs();
        }

        private static TestWindow CreateWindow(TreeDataGridControl target)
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

            return new TestWindow(target, new Size(600, 400))
            {
                Styles =
                {
                    TestTemplates.TreeDataGridRowStyle,
                    headerStyle,
                },
            };
        }

        private sealed class DelegateCommand : ICommand
        {
            private readonly Action<object?> _execute;
            public DelegateCommand(Action<object?> execute) => _execute = execute;
            public event EventHandler? CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object? parameter) => true;
            public void Execute(object? parameter) => _execute(parameter);
        }

        private sealed record Item(string Name, int Score);
        private sealed class TreeItem
        {
            public TreeItem(string name, IReadOnlyList<TreeItem>? children = null)
            {
                Name = name;
                Children = children ?? Array.Empty<TreeItem>();
            }
            public string Name { get; }
            public IReadOnlyList<TreeItem> Children { get; }
        }
    }
}
