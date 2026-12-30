using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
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
    public class ColumnAndSortingReviewRegressionTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void HierarchicalExpanderColumn_Applies_Own_Width_Compare_And_Inner_CellTheme_Without_Breaking_Expander_Template()
        {
            var items = new[]
            {
                new TreeNode("Beta", 2),
                new TreeNode("Alpha", 1),
            };
            var textCellTheme = new ControlTheme(typeof(TreeDataGridTextCell));

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                ItemsSource = items,
            };
            var inner = new TreeDataGridTextColumn
            {
                Binding = new Binding(nameof(TreeNode.Name)),
                CellTheme = textCellTheme,
            };
            var expander = new TreeDataGridHierarchicalExpanderColumn
            {
                Header = "Name",
                Width = new GridLength(2, GridUnitType.Star),
                ChildrenBinding = new Binding(nameof(TreeNode.Children)),
                CompareAscending = (a, b) => string.Compare(((TreeNode?)b)?.Name, ((TreeNode?)a)?.Name, StringComparison.Ordinal),
                InnerColumn = inner,
            };
            grid.ColumnDefinitions.Add(expander);

            var window = CreateThemedWindow(grid);
            try
            {
                window.Show();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Own Width="2*" is applied (not overwritten by inner's default Auto).
                Assert.Equal(new GridLength(2, GridUnitType.Star), grid.Columns![0].Width);

                // Own CompareAscending is snapshotted (clearing later does not throw NRE).
                expander.CompareAscending = null;
                Assert.True(grid.Source!.SortBy(grid.Columns[0], ListSortDirection.Ascending));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(new[] { "Beta", "Alpha" }, grid.Rows!.Cast<Core.Models.IRow>().Select(r => ((TreeNode)r.Model!).Name).ToArray());

                // Inner TextCell receives TextCell-targeted CellTheme while outer TreeDataGridExpanderCell keeps its own template.
                var expanderCell = Assert.IsType<TreeDataGridExpanderCell>(grid.TryGetCell(0, 0));
                Assert.NotSame(textCellTheme, expanderCell.Theme);
                var innerTextCell = expanderCell.GetVisualDescendants().OfType<TreeDataGridTextCell>().FirstOrDefault();
                Assert.NotNull(innerTextCell);
                Assert.Same(textCellTheme, innerTextCell!.Theme);

                // Expander column with IsVisible=False remains sortable & toggleable while present in Columns.
                expander.IsVisible = false;
                Assert.True(grid.Columns[0].IsVisible);
                Assert.True(grid.Source.SortBy(grid.Columns[0], ListSortDirection.Descending));
                Assert.Equal(ListSortDirection.Descending, grid.Columns[0].SortDirection);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void CoreModel_Presentation_Isolates_Foreign_Column_Resyncs_On_Resume_And_Clears_External_SortCommand_Arrows()
        {
            var items = new[] { new FlatItem("Bravo", 2), new FlatItem("Alpha", 1) };
            var model = new Core.FlatTreeDataGridSource<FlatItem>(items);
            var nameCol = new Core.Models.TextColumn<FlatItem, string>(
                "Name",
                x => x.Name,
                options: new Core.Models.ColumnOptions<FlatItem> { AllowTriStateSorting = true, SortMemberPath = "Name" });
            model.Columns.Add(nameCol);

            var foreignGrid = new TreeDataGridControl();
            var foreignCol = new TextColumn<FlatItem, string>("Foreign", x => x.Name,
                options: new TextColumnOptions<FlatItem> { SortMemberPath = "Name" });

            var commandCalls = new List<TreeDataGridColumnSortingEventArgs>();
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                Model = model,
                SortCommand = new SimpleCommand(arg =>
                {
                    var e = (TreeDataGridColumnSortingEventArgs)arg!;
                    commandCalls.Add(e);
                    e.Column.SortDirection = e.RequestedDirection;
                }),
            };

            // Mutate Core Header & SortMemberPath while detached (suspended).
            nameCol.Header = "Renamed Name";
            nameCol.SortMemberPath = "Score";

            var window = new Window { Width = 500, Height = 300, Content = grid };
            try
            {
                window.Show();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Resume() resynced Header and SortMemberPath changed while suspended.
                Assert.Equal("Renamed Name", grid.Columns![0].Header);
                Assert.Equal("Score", grid.Columns[0].SortMemberPath);

                // CellColumnFactory mirrored AllowTriStateSorting & CanUserSort onto presentation column.
                Assert.True(grid.Columns[0].AllowTriStateSorting);
                Assert.True(grid.Columns[0].CanUserSort);

                // Foreign column must NOT fall through to SortMemberPath.
                Assert.False(grid.Presentation!.SortBy(new[] { new TreeDataGridSortDescription(foreignCol, ListSortDirection.Ascending) }));
                Assert.False(model.IsSorted);

                // Simulate external SortCommand click -> sets arrow on presentation column.
                var header = grid.ColumnHeadersPresenter!.GetVisualChildren().OfType<TreeDataGridColumnHeader>().First();
                header.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, header));
                Assert.Single(commandCalls);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[0].SortDirection);

                // Temporary detach/reattach must NOT erase external SortCommand indicator.
                window.Content = null;
                window.Content = grid;
                window.UpdateLayout();
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[0].SortDirection);

                // ClearSort() clears external presentation sort arrows even when Core Model itself wasn't sorted.
                grid.ClearSort();
                Assert.Null(grid.Columns[0].SortDirection);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Nested_Grid_Header_Click_Does_Not_Hijack_Outer_Grid_Sort_And_ColumnSorting_Clearing_Source_Does_Not_Throw()
        {
            var outerItems = new[] { new FlatItem("Bravo", 2), new FlatItem("Alpha", 1) };
            var innerItems = new[] { new FlatItem("Zeta", 10), new FlatItem("Eta", 5) };

            TreeDataGridControl? nestedGrid = null;
            var outerGrid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                ItemsSource = outerItems,
            };
            outerGrid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "OuterName",
                Binding = new Binding(nameof(FlatItem.Name)),
            });
            outerGrid.ColumnDefinitions.Add(new TreeDataGridTemplateColumn
            {
                Header = "Nested",
                CellTemplate = new FuncDataTemplate<object?>((_, _) =>
                {
                    var inner = new TreeDataGridControl
                    {
                        Template = TestTemplates.TreeDataGridTemplate(),
                        CanUserSortColumns = false,
                        ItemsSource = innerItems,
                        Height = 80,
                    };
                    inner.ColumnDefinitions.Add(new TreeDataGridTextColumn
                    {
                        Header = "InnerName",
                        Binding = new Binding(nameof(FlatItem.Name)),
                    });
                    nestedGrid ??= inner;
                    return inner;
                }),
            });

            var window = CreateThemedWindow(outerGrid);
            try
            {
                window.Show();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.NotNull(nestedGrid);
                var innerHeader = nestedGrid!.ColumnHeadersPresenter!
                    .GetVisualChildren()
                    .OfType<TreeDataGridColumnHeader>()
                    .First();
                innerHeader.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, innerHeader));

                // Outer grid must NOT have sorted from nested grid's unhandled header click.
                Assert.False(outerGrid.Source!.IsSorted);
                Assert.Null(outerGrid.Columns![0].SortDirection);

                // Clearing Source/ItemsSource inside ColumnSorting without setting Cancel=true must not throw NRE.
                outerGrid.ColumnSorting += (_, _) =>
                {
                    outerGrid.ItemsSource = null;
                    outerGrid.ColumnDefinitions.Clear();
                };
                var outerHeader = outerGrid.ColumnHeadersPresenter!
                    .GetVisualChildren()
                    .OfType<TreeDataGridColumnHeader>()
                    .First();
                outerHeader.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, outerHeader));
                Assert.Null(outerGrid.Source);
                Assert.Null(outerGrid.Presentation);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Hiding_One_Column_Of_MultiColumn_Sort_Preserves_Other_Sorted_Columns_And_ClearSort_Is_NoOp_When_Unsorted()
        {
            var items = new[]
            {
                new FlatItem("Beta", 1),
                new FlatItem("Alpha", 2),
                new FlatItem("Alpha", 1),
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                ItemsSource = items,
            };
            var nameCol = new TreeDataGridTextColumn { Header = "Name", Binding = new Binding(nameof(FlatItem.Name)) };
            var scoreCol = new TreeDataGridTextColumn { Header = "Score", Binding = new Binding(nameof(FlatItem.Score)) };
            grid.ColumnDefinitions.Add(nameCol);
            grid.ColumnDefinitions.Add(scoreCol);

            var window = new Window { Width = 500, Height = 300, Content = grid };
            try
            {
                window.Show();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var sortedCount = 0;
                grid.Source!.Sorted += () => ++sortedCount;

                // ClearSort when already unsorted must be a no-op (does not fire Sorted).
                grid.ClearSort();
                Assert.Equal(0, sortedCount);

                // Multi-column sort by Name ASC then Score DESC.
                grid.SortDescriptions.Add(new TreeDataGridSortDescription("Name", ListSortDirection.Ascending));
                grid.SortDescriptions.Add(new TreeDataGridSortDescription("Score", ListSortDirection.Descending));
                Assert.Equal(ListSortDirection.Ascending, grid.Columns![0].SortDirection);
                Assert.Equal(ListSortDirection.Descending, grid.Columns[1].SortDirection);

                // Hide Score -> Name remains sorted Ascending!
                scoreCol.IsVisible = false;
                Assert.True(grid.Source.IsSorted);
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[0].SortDirection);

                // ClearSort resets _hasAppliedSortDescriptions so clearing SortDescriptions later does not clear a manual click sort.
                grid.ClearSort();
                Assert.False(grid.Source.IsSorted);
                var header = grid.ColumnHeadersPresenter!.GetVisualChildren().OfType<TreeDataGridColumnHeader>().First();
                header.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, header));
                Assert.True(grid.Source.IsSorted);
                grid.SortDescriptions.Clear();
                Assert.True(grid.Source.IsSorted);
            }
            finally
            {
                window.Close();
            }
        }

        [Fact]
        public void SourceExtensions_Preserve_AllowTriStateSorting_And_BindingAccessor_Rejects_Formatted_Or_Stream_Paths()
        {
            var source = new FlatTreeDataGridSource<FlatItem>(Array.Empty<FlatItem>());
            source.WithTextColumn("Name", x => x.Name, o => o.AllowTriStateSorting = true);
            Assert.True(source.Columns[0].AllowTriStateSorting);

            var tree = new HierarchicalTreeDataGridSource<TreeNode>(Array.Empty<TreeNode>());
            tree.WithHierarchicalExpanderTextColumn("Name", x => x.Name, x => x.Children, o =>
            {
                o.AllowTriStateSorting = true;
                o.CanUserResize = false;
            });
            Assert.True(tree.Columns[0].AllowTriStateSorting);
            Assert.False(tree.Columns[0].CanUserResize);

            Assert.Null(TreeDataGridBindingAccessor.TryGetPropertyPath(new Binding("Value^")));
            Assert.Null(TreeDataGridBindingAccessor.TryGetPropertyPath(new Binding("Score") { StringFormat = "{0}%" }));
            Assert.Null(TreeDataGridBindingAccessor.TryGetPropertyPath(new Binding("Name") { TargetNullValue = "N/A" }));
        }

        private static Window CreateThemedWindow(Control content)
        {
            var window = new Window { Width = 600, Height = 300, Content = content };
            window.Styles.Add(new StyleInclude(new Uri("avares://TreeDataGrid.A/"))
            {
                Source = new Uri("avares://TreeDataGrid.A/Themes/Generic.axaml"),
            });
            return window;
        }

        private sealed record FlatItem(string Name, int Score);
        private sealed class TreeNode
        {
            public TreeNode(string name, int score)
            {
                Name = name;
                Score = score;
            }
            public string Name { get; }
            public int Score { get; }
            public ObservableCollection<TreeNode> Children { get; } = new();
        }

        private sealed class SimpleCommand : ICommand
        {
            private readonly Action<object?> _execute;
            public SimpleCommand(Action<object?> execute) => _execute = execute;
            public event EventHandler? CanExecuteChanged { add { } remove { } }
            public bool CanExecute(object? parameter) => true;
            public void Execute(object? parameter) => _execute(parameter);
        }
    }
}
