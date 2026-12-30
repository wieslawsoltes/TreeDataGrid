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
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class RowNumberingAndActivationTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void RowIndex_DisplayIndex_And_RowNumberColumn_Stay_Accurate_Across_Sort_Insert_Delete_And_Scroll_Recycle()
        {
            var items = new ObservableCollection<TaskItem>(
                Enumerable.Range(0, 60).Select(i => new TaskItem($"Task {i:D2}", i % 2 == 0)));

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(24),
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridRowNumberColumn
            {
                Header = "#",
                Width = new GridLength(50),
            });
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Title",
                Binding = new Binding("Title"),
                Width = new GridLength(200),
            });

            var window = CreateWindow(grid, new Size(400, 144));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var row0 = grid.TryGetRow(0)!;
                Assert.Equal(0, row0.RowIndex);
                Assert.Equal(1, row0.DisplayIndex);
                var numCell0 = Assert.IsType<TreeDataGridTextCell>(row0.TryGetCell(0));
                Assert.Equal("1", numCell0.Value);

                // Insert item at top -> previously row 0 becomes row 1 and updates live!
                items.Insert(0, new TaskItem("Inserted", false));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var shiftedRow1 = grid.TryGetRow(1)!;
                Assert.Equal(1, shiftedRow1.RowIndex);
                Assert.Equal(2, shiftedRow1.DisplayIndex);
                Assert.Equal("2", Assert.IsType<TreeDataGridTextCell>(shiftedRow1.TryGetCell(0)).Value);

                // Delete item at index 0 -> shifts back to 1.
                items.RemoveAt(0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal("1", Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 0)).Value);

                // Sort descending -> displayed numbering stays 1, 2, 3...
                Assert.True(grid.Source!.SortBy(grid.Columns![1], ListSortDirection.Descending));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal("Task 59", ((TaskItem)grid.Rows![0].Model!).Title);
                Assert.Equal("1", Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 0)).Value);
                Assert.Equal("2", Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 1)).Value);

                // Scroll down to virtualized row 45 -> recycled row shows 46!
                var scrolledRow = Assert.IsType<TreeDataGridRow>(grid.ScrollIntoView(45));
                Assert.Equal(45, scrolledRow.RowIndex);
                Assert.Equal(46, scrolledRow.DisplayIndex);
                Assert.Equal("46", Assert.IsType<TreeDataGridTextCell>(scrolledRow.TryGetCell(0)).Value);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void RowActivation_Fires_For_Tap_DoubleTap_Enter_And_KeyboardNavigation_While_Isolating_Interactive_Descendants()
        {
            var items = new[]
            {
                new TaskItem("First", false),
                new TaskItem("Second", true),
                new TaskItem("Third", false),
            };

            var activatedEvents = new List<TreeDataGridRowActivatedEventArgs>();
            var commandItems = new List<object?>();

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(24),
                ItemsSource = items,
                RowActivationGestures = TreeDataGridRowActivationGestures.Tap |
                    TreeDataGridRowActivationGestures.DoubleTap |
                    TreeDataGridRowActivationGestures.Enter |
                    TreeDataGridRowActivationGestures.KeyboardNavigation,
                RowActivationCommand = new DelegateCommand(x => commandItems.Add(x)),
            };
            grid.RowActivated += (_, e) => activatedEvents.Add(e);

            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Title",
                Binding = new Binding("Title"),
                IsReadOnly = true,
                Width = new GridLength(140),
            });
            grid.ColumnDefinitions.Add(new TreeDataGridTemplateColumn
            {
                Header = "Controls",
                Width = new GridLength(240),
                CellTemplate = new FuncDataTemplate<TaskItem>((_, _) =>
                {
                    var customIgnored = new Border { Name = "CustomIgnored" };
                    TreeDataGridControl.SetIgnoreRowActivation(customIgnored, true);
                    customIgnored.Child = new TextBlock { Name = "IgnoredChildText", Text = "Ignore" };

                    return new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Children =
                        {
                            new CheckBox { Name = "RowCheck" },
                            new Button { Name = "RowAction", Content = "Go" },
                            customIgnored,
                        },
                    };
                }),
            });

            var window = CreateWindow(grid, new Size(500, 200));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var row0 = grid.TryGetRow(0)!;
                var textCell = row0.TryGetCell(0)!;
                var templateCell = row0.TryGetCell(1)!;
                var checkBox = templateCell.GetVisualDescendants().OfType<CheckBox>().Single();
                var actionButton = templateCell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "RowAction");
                var ignoredText = templateCell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "IgnoredChildText");

                // 1. Tapping interactive CheckBox, Button, or descendant of IgnoreRowActivation="True" is SUPPRESSED.
                RaiseTap(checkBox, InputElement.TappedEvent);
                RaiseTap(actionButton, InputElement.TappedEvent);
                RaiseTap(ignoredText, InputElement.TappedEvent);
                RaiseTap(actionButton, InputElement.DoubleTappedEvent);

                Assert.Empty(activatedEvents);
                Assert.Empty(commandItems);

                // 2. Tapping non-interactive cell fires Tap activation & command.
                RaiseTap(textCell, InputElement.TappedEvent);
                Assert.Single(activatedEvents);
                Assert.Equal(TreeDataGridRowActivationTrigger.Tap, activatedEvents[0].Trigger);
                Assert.Same(items[0], activatedEvents[0].Model);
                Assert.Equal(0, activatedEvents[0].RowIndex);
                Assert.Single(commandItems);
                Assert.Same(items[0], commandItems[0]);

                // 3. Double-tapping non-interactive cell fires DoubleTap activation.
                RaiseTap(textCell, InputElement.DoubleTappedEvent);
                Assert.Equal(2, activatedEvents.Count);
                Assert.Equal(TreeDataGridRowActivationTrigger.DoubleTap, activatedEvents[1].Trigger);

                // 4. Pressing Enter activates row.
                grid.RowSelection!.SelectedIndex = new IndexPath(1);
                var enterArgs = new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.Enter,
                    Source = grid.TryGetRow(1),
                };
                grid.RaiseEvent(enterArgs);
                Assert.True(enterArgs.Handled);
                Assert.Equal(3, activatedEvents.Count);
                Assert.Equal(TreeDataGridRowActivationTrigger.Enter, activatedEvents[2].Trigger);
                Assert.Same(items[1], activatedEvents[2].Model);

                // 5. Navigating with Down arrow fires KeyboardNavigation activation.
                var downArgs = new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.Down,
                    Source = grid.TryGetRow(1),
                };
                grid.RaiseEvent(downArgs);
                Assert.True(downArgs.Handled);
                Assert.Equal(4, activatedEvents.Count);
                Assert.Equal(TreeDataGridRowActivationTrigger.KeyboardNavigation, activatedEvents[3].Trigger);
                Assert.Same(items[2], activatedEvents[3].Model);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Transient_Row_Classes_And_RowClearing_RowPrepared_Clean_Up_Reliably_On_Recycle()
        {
            var items = Enumerable.Range(0, 50).Select(i => new TaskItem($"Item {i}", i == 0)).ToList();
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(24),
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Title",
                Binding = new Binding("Title"),
                Width = new GridLength(160),
            });

            var clearedRows = new List<int>();
            grid.RowPrepared += (_, e) =>
            {
                if (e.RowIndex == 0)
                    e.Row.AddTransientClass("newly-added");
            };
            grid.RowClearing += (_, e) => clearedRows.Add(e.RowIndex);

            var window = CreateWindow(grid, new Size(400, 144));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var row0 = grid.TryGetRow(0)!;
                Assert.Contains("newly-added", row0.Classes);

                // Scroll far away so row 0 is unrealized/recycled.
                grid.ScrollIntoView(45);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Contains(0, clearedRows);
                // Recycled row instances must NOT retain stale transient class.
                foreach (var realized in grid.RowsPresenter!.GetRealizedElements().OfType<TreeDataGridRow>())
                {
                    if (realized.RowIndex != 0)
                        Assert.DoesNotContain("newly-added", realized.Classes);
                }
            }
            finally
            {
                window.Close();
            }
        }

        private static void RaiseTap(Control target, Avalonia.Interactivity.RoutedEvent routedEvent)
        {
            var pointer = new Pointer(1, PointerType.Mouse, true);
            var props = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.Other);
            var pointerArgs = new PointerEventArgs(
                InputElement.PointerReleasedEvent,
                target,
                pointer,
                target,
                new Point(4, 4),
                0,
                props,
                KeyModifiers.None);
            target.RaiseEvent(new TappedEventArgs(routedEvent, pointerArgs));
            Dispatcher.UIThread.RunJobs();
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
                    TestTemplates.TreeDataGridTemplateCellStyle,
                    rowHeightStyle,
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

        private sealed record TaskItem(string Title, bool IsFlagged);
    }
}
