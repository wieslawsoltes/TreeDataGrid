using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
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
    public class DeclarativeColumnMetadataTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void Declarative_Column_Supports_Dynamic_Bindings_For_Header_Width_Visibility_And_Metadata()
        {
            var vm = new MetadataViewModel();
            var headerTemplate = new FuncDataTemplate<object?>((value, _) => new TextBlock { Text = $"T:{value}" });
            var customCellTheme = new ControlTheme(typeof(TreeDataGridTextCell));

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                DataContext = vm,
            };

            var nameColumn = new TreeDataGridTextColumn
            {
                Binding = new Binding("Name"),
                HeaderTemplate = headerTemplate,
                CellClasses = "PrimaryCell HighlightCell",
                CellTheme = customCellTheme,
            };
            nameColumn.Bind(TreeDataGridColumn.HeaderProperty, new Binding(nameof(MetadataViewModel.NameHeader)));
            nameColumn.Bind(TreeDataGridColumn.WidthProperty, new Binding(nameof(MetadataViewModel.NameWidth)));
            nameColumn.Bind(TreeDataGridColumn.IsVisibleProperty, new Binding(nameof(MetadataViewModel.ShowNameColumn)));
            nameColumn.Bind(TreeDataGridColumn.CanUserResizeProperty, new Binding(nameof(MetadataViewModel.CanResizeName)));
            nameColumn.Bind(TreeDataGridColumn.CanUserSortColumnProperty, new Binding(nameof(MetadataViewModel.CanSortName)));
            AutomationProperties.SetAutomationId(nameColumn, "NameColumnHeader");

            var ageColumn = new TreeDataGridTextColumn
            {
                Header = "Age",
                Binding = new Binding("Age"),
                Width = new GridLength(80),
            };
            AutomationProperties.SetAutomationId(ageColumn, "AgeColumnHeader");

            var scoreColumn = new TreeDataGridTextColumn
            {
                Header = "Score",
                Binding = new Binding("Score"),
                Width = new GridLength(90),
            };

            grid.ColumnDefinitions.Add(nameColumn);
            grid.ColumnDefinitions.Add(ageColumn);
            grid.ColumnDefinitions.Add(scoreColumn);
            grid.ItemsSource = vm.Items;

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(3, grid.Columns!.Count);
                Assert.Equal("Full Name", grid.Columns[0].Header);
                Assert.Equal(new GridLength(150), grid.Columns[0].Width);
                Assert.True(grid.Columns[0].CanUserResize);

                var initialSource = grid.Source;

                // Verify HeaderTemplate and AutomationId on realized column headers.
                var headers = grid.ColumnHeadersPresenter!
                    .GetVisualChildren()
                    .OfType<TreeDataGridColumnHeader>()
                    .OrderBy(x => x.ColumnIndex)
                    .ToList();
                Assert.Equal(3, headers.Count);
                Assert.Same(headerTemplate, headers[0].ContentTemplate);
                Assert.Equal("NameColumnHeader", AutomationProperties.GetAutomationId(headers[0]));
                Assert.Equal("AgeColumnHeader", AutomationProperties.GetAutomationId(headers[1]));

                // Verify CellClasses and CellTheme on realized cells.
                var row0 = grid.TryGetRow(0)!;
                var cell0 = Assert.IsAssignableFrom<TreeDataGridCell>(row0.TryGetCell(0));
                Assert.Contains("PrimaryCell", cell0.Classes);
                Assert.Contains("HighlightCell", cell0.Classes);
                Assert.Same(customCellTheme, cell0.Theme);

                // Dynamically update bound Header, Width, CanUserResize, CanUserSortColumn without rebuilding Source.
                vm.NameHeader = "Display Name";
                vm.NameWidth = new GridLength(220);
                vm.CanResizeName = false;
                vm.CanSortName = false;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Same(initialSource, grid.Source);
                Assert.Equal("Display Name", grid.Columns[0].Header);
                Assert.Equal("Display Name", headers[0].Header);
                Assert.Equal(new GridLength(220), grid.Columns[0].Width);
                Assert.False(grid.Columns[0].CanUserResize);
                Assert.False(headers[0].CanUserResize);
                Assert.Null(((IColumn<object>)grid.Columns[0]).GetComparison(ListSortDirection.Ascending));

                // Re-enable sorting and sort by column 0, then toggle IsVisible=false -> clears sort & removes column in-place.
                vm.CanSortName = true;
                Assert.True(grid.Source!.SortBy(grid.Columns[0], ListSortDirection.Ascending));
                Assert.Equal(ListSortDirection.Ascending, grid.Columns[0].SortDirection);

                vm.ShowNameColumn = false;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Same(initialSource, grid.Source);
                Assert.Equal(2, grid.Columns.Count);
                Assert.Equal("Age", grid.Columns[0].Header);
                Assert.Equal("Score", grid.Columns[1].Header);
                Assert.False(grid.Source.IsSorted);

                // Toggle IsVisible=true -> reinserts column at exact original XAML declaration index (0) without rebuilding Source.
                vm.ShowNameColumn = true;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Same(initialSource, grid.Source);
                Assert.Equal(3, grid.Columns.Count);
                Assert.Equal("Display Name", grid.Columns[0].Header);
                Assert.Null(grid.Columns[0].SortDirection);
                Assert.Equal("Age", grid.Columns[1].Header);
                Assert.Equal("Score", grid.Columns[2].Header);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void CellClasses_Are_Removed_On_Unrealize_And_Do_Not_Leak_Across_Recycled_Cells()
        {
            var items = new AvaloniaList<Item>(Enumerable.Range(0, 60).Select(i => new Item($"Item {i}", i, i * 10)));
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Styled",
                Binding = new Binding("Name"),
                CellClasses = "StyledOnly",
                Width = new GridLength(100),
            });
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Plain",
                Binding = new Binding("Age"),
                Width = new GridLength(100),
            });

            var preparedHasClass = false;
            var clearingStillHasClass = false;
            grid.CellPrepared += (_, e) =>
            {
                if (e.ColumnIndex == 0 && e.Cell.Classes.Contains("StyledOnly"))
                    preparedHasClass = true;
            };
            grid.CellClearing += (_, e) =>
            {
                if (e.ColumnIndex == 0 && e.Cell.Classes.Contains("StyledOnly"))
                    clearingStillHasClass = true;
            };

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.True(preparedHasClass);
                var styledCell = Assert.IsAssignableFrom<TreeDataGridCell>(grid.TryGetCell(0, 0));
                var plainCell = Assert.IsAssignableFrom<TreeDataGridCell>(grid.TryGetCell(1, 0));
                Assert.Contains("StyledOnly", styledCell.Classes);
                Assert.DoesNotContain("StyledOnly", plainCell.Classes);

                // Unrealize styledCell directly and confirm class is stripped.
                styledCell.Unrealize();
                Assert.True(clearingStillHasClass);
                Assert.DoesNotContain("StyledOnly", styledCell.Classes);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Previous_Generated_Source_Is_Disposed_When_ItemsSource_Changes()
        {
            var firstItems = new TrackingObservableCollection<Item> { new("One", 1, 10) };
            var secondItems = new TrackingObservableCollection<Item> { new("Two", 2, 20) };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("Name"),
            });
            grid.ItemsSource = firstItems;

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.True(firstItems.SubscriberCount > 0);

                grid.ItemsSource = secondItems;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(0, firstItems.SubscriberCount);
                Assert.True(secondItems.SubscriberCount > 0);

                grid.ItemsSource = null;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(0, secondItems.SubscriberCount);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Generated_Source_Is_Disposed_When_Replaced_By_Model_And_Preserved_Across_Temporary_Detach()
        {
            var items = new TrackingObservableCollection<Item> { new("One", 1, 10) };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("Name"),
            });
            grid.ItemsSource = items;

            var window1 = CreateWindow(grid);
            try
            {
                window1.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.True(items.SubscriberCount > 0);
                var originalSource = grid.Source;

                // Temporary visual detach/reattach preserves the generated source & selection instance.
                window1.Content = null;
                window1.Content = grid;
                window1.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Same(originalSource, grid.Source);

                // Switching to a framework-neutral Model disposes the previous generated source.
                grid.Model = new global::TreeDataGrid.Abstractions.FlatTreeDataGridSource<Item>(Array.Empty<Item>());
                window1.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(0, items.SubscriberCount);
                Assert.Null(grid.Source);
            }
            finally
            {
                window1.Close();
                Dispatcher.UIThread.RunJobs();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void User_Resized_Width_Is_Preserved_Across_ItemsSource_Refresh_Until_Bound_Width_Changes()
        {
            var vm = new MetadataViewModel();
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                DataContext = vm,
            };
            var nameColumn = new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("Name"),
            };
            nameColumn.Bind(TreeDataGridColumn.WidthProperty, new Binding(nameof(MetadataViewModel.NameWidth)));
            grid.ColumnDefinitions.Add(nameColumn);
            grid.ItemsSource = vm.Items;

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Simulate user resizing the column header.
                grid.Columns!.SetColumnWidth(0, new GridLength(310, GridUnitType.Pixel));
                Assert.Equal(new GridLength(310, GridUnitType.Pixel), grid.Columns[0].Width);

                // Refresh ItemsSource without changing bound NameWidth -> user-resized width is preserved.
                grid.ItemsSource = new ObservableCollection<Item> { new("Charlie", 40, 300) };
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(new GridLength(310, GridUnitType.Pixel), grid.Columns[0].Width);

                // Explicitly change bound NameWidth -> overrides user-resized width.
                vm.NameWidth = new GridLength(195, GridUnitType.Pixel);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(new GridLength(195, GridUnitType.Pixel), grid.Columns[0].Width);
            }
            finally
            {
                window.Close();
            }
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

        private sealed class TrackingObservableCollection<T> : ObservableCollection<T>
        {
            public int SubscriberCount { get; private set; }

            public override event NotifyCollectionChangedEventHandler? CollectionChanged
            {
                add
                {
                    base.CollectionChanged += value;
                    ++SubscriberCount;
                }
                remove
                {
                    base.CollectionChanged -= value;
                    --SubscriberCount;
                }
            }
        }

        private sealed class MetadataViewModel : INotifyPropertyChanged
        {
            private string _nameHeader = "Full Name";
            private GridLength _nameWidth = new(150);
            private bool _showNameColumn = true;
            private bool _canResizeName = true;
            private bool _canSortName = true;

            public ObservableCollection<Item> Items { get; } = new()
            {
                new("Beta", 30, 200),
                new("Alpha", 25, 100),
            };

            public string NameHeader
            {
                get => _nameHeader;
                set => SetField(ref _nameHeader, value);
            }

            public GridLength NameWidth
            {
                get => _nameWidth;
                set => SetField(ref _nameWidth, value);
            }

            public bool ShowNameColumn
            {
                get => _showNameColumn;
                set => SetField(ref _showNameColumn, value);
            }

            public bool CanResizeName
            {
                get => _canResizeName;
                set => SetField(ref _canResizeName, value);
            }

            public bool CanSortName
            {
                get => _canSortName;
                set => SetField(ref _canSortName, value);
            }

            public event PropertyChangedEventHandler? PropertyChanged;

            private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
            {
                if (Equals(field, value))
                    return;
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        private sealed record Item(string Name, int Age, int Score);
    }
}
