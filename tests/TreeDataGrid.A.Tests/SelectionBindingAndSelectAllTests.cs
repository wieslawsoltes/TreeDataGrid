using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Xunit;
using Core = global::TreeDataGrid.Abstractions;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class SelectionBindingAndSelectAllTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void TwoWay_SelectedItem_And_SelectedItems_Work_With_Declarative_ItemsSource_Sorting_And_SourceReset()
        {
            var a = new Entry("Alpha", 1);
            var b = new Entry("Bravo", 2);
            var c = new Entry("Charlie", 3);
            var missing = new Entry("Missing", 99);

            var vm = new SelectionViewModel(new[] { a, b, c });
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                DataContext = vm,
                SelectionMode = TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = new GridLength(140) });
            grid.Bind(TreeDataGridControl.ItemsSourceProperty, new Binding(nameof(SelectionViewModel.Items)));
            grid.Bind(TreeDataGridControl.SelectedItemProperty, new Binding(nameof(SelectionViewModel.Selected)));
            grid.Bind(TreeDataGridControl.SelectedItemsProperty, new Binding(nameof(SelectionViewModel.SelectedItems)));

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Programmatic ViewModel -> Grid (single item)
                vm.Selected = b;
                Dispatcher.UIThread.RunJobs();
                Assert.Same(b, grid.RowSelection!.SelectedItem);
                Assert.Equal(new[] { b }, vm.SelectedItems.ToArray());

                // Programmatic ViewModel -> Grid (batch SelectedItems including an item not in current view)
                vm.SelectedItems.Clear();
                vm.SelectedItems.Add(c);
                vm.SelectedItems.Add(missing);
                vm.SelectedItems.Add(a);
                Dispatcher.UIThread.RunJobs();

                // Missing item is pruned and actual selection is published back.
                Assert.Equal(2, grid.RowSelection.Count);
                Assert.Contains(a, grid.RowSelection.SelectedItems);
                Assert.Contains(c, grid.RowSelection.SelectedItems);
                Assert.DoesNotContain(missing, vm.SelectedItems);
                Assert.Equal(2, vm.SelectedItems.Count);

                // Sort descending -> selection stays synchronized.
                Assert.True(grid.Source!.SortBy(grid.Columns![0], ListSortDirection.Descending));
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(2, grid.RowSelection.Count);
                Assert.Contains(a, vm.SelectedItems);
                Assert.Contains(c, vm.SelectedItems);

                // SourceReset reordering and removing 'a' -> 'c' survives at its new index, 'a' removed.
                vm.Items.ReplaceAll(new[] { b, c });
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(1, grid.RowSelection.Count);
                Assert.Same(c, grid.RowSelection.SelectedItem);
                Assert.Same(c, vm.Selected);
                Assert.Equal(new[] { c }, vm.SelectedItems.ToArray());

                // User selection change in grid -> updates ViewModel SelectedItem & SelectedItems.
                grid.RowSelection.SelectedIndex = new IndexPath(0);
                Dispatcher.UIThread.RunJobs();
                Assert.Same(b, vm.Selected);
                Assert.Equal(new[] { b }, vm.SelectedItems.ToArray());
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void TwoWay_SelectedItem_Works_With_Explicit_Source_Filter_And_Core_Model()
        {
            var a = new Entry("Alpha", 1);
            var b = new Entry("Bravo", 2);
            var c = new Entry("Charlie", 3);

            using var source = new FlatTreeDataGridSource<Entry>(new[] { a, b, c })
            {
                Columns = { new TextColumn<Entry, string>("Name", x => x.Name, new GridLength(140)) },
            };
            source.RowSelection!.SingleSelect = false;
            source.RowSelection.PreserveSelectionOnSourceReset = true;

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                Source = source,
                SelectedItems = new ObservableCollection<Entry> { a, b },
            };

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(2, source.RowSelection.Count);

                // Filter out 'a' -> 'b' remains selected and SelectedItems/SelectedItem update.
                source.Filter(x => x != a);
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(1, source.RowSelection.Count);
                Assert.Same(b, source.RowSelection.SelectedItem);
                Assert.Same(b, grid.SelectedItem);
                Assert.Equal(new object[] { b }, grid.SelectedItems!.Cast<object>().ToArray());

                // Switch to Core Model with initial SelectedItem.
                using var core = new Core.FlatTreeDataGridSource<Entry>(new[] { a, b, c });
                core.Columns.Add(new Core.Models.TextColumn<Entry, string>("Name", x => x.Name));
                grid.SelectedItems = null;
                grid.SelectedItem = c;
                grid.Model = core;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Same(c, core.RowSelection!.SelectedItem);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void CtrlA_And_CmdA_Select_All_In_MultiSelect_And_Are_Ignored_In_SingleSelect()
        {
            var items = new[]
            {
                new Entry("One", 1),
                new Entry("Two", 2),
                new Entry("Three", 3),
                new Entry("Four", 4),
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                ItemsSource = items,
                SelectionMode = TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = new GridLength(140) });

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var selectionChangedEvents = 0;
                grid.SelectionChanged += (_, _) => ++selectionChangedEvents;

                var ctrlA = new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.A,
                    KeyModifiers = KeyModifiers.Control,
                    Source = grid,
                };
                grid.RaiseEvent(ctrlA);
                Dispatcher.UIThread.RunJobs();

                Assert.True(ctrlA.Handled);
                Assert.Equal(4, grid.RowSelection!.Count);
                Assert.Equal(1, selectionChangedEvents);

                // Clear and test Cmd+A (macOS Meta modifier).
                grid.RowSelection.Clear();
                var cmdA = new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.A,
                    KeyModifiers = KeyModifiers.Meta,
                    Source = grid,
                };
                grid.RaiseEvent(cmdA);
                Dispatcher.UIThread.RunJobs();

                Assert.True(cmdA.Handled);
                Assert.Equal(4, grid.RowSelection.Count);

                // Switch to SingleSelect -> Ctrl+A is ignored.
                grid.SelectionMode = TreeDataGridSelectionMode.Row;
                grid.RowSelection.SelectedIndex = new IndexPath(0);

                var singleCtrlA = new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.A,
                    KeyModifiers = KeyModifiers.Control,
                    Source = grid,
                };
                grid.RaiseEvent(singleCtrlA);
                Dispatcher.UIThread.RunJobs();

                Assert.False(singleCtrlA.Handled);
                Assert.Equal(1, grid.RowSelection.Count);
                Assert.Equal(new IndexPath(0), grid.RowSelection.SelectedIndex);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void SelectedItems_With_Multiple_Subscribers_And_Absent_Item_Does_Not_Throw_Reentrancy()
        {
            var items = new ObservableCollection<Entry>
            {
                new("Alpha", 1),
                new("Beta", 2),
            };
            var selected = new ObservableCollection<Entry>();
            var subscriberEvents = 0;
            selected.CollectionChanged += (_, _) => ++subscriberEvents;

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                SelectionMode = TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple,
                SelectedItems = selected,
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding(nameof(Entry.Name)),
            });

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Adding an absent item while a second subscriber is attached must not throw InvalidOperationException.
                selected.Add(items[0]);
                selected.Add(new Entry("Ghost", 999));
                Dispatcher.UIThread.RunJobs();

                Assert.True(subscriberEvents > 0);
                Assert.Single(selected);
                Assert.Same(items[0], selected[0]);
                Assert.Same(items[0], grid.SelectedItem);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Binding_Empty_SelectedItems_Does_Not_Clear_Already_Bound_SelectedItem()
        {
            var items = new ObservableCollection<Entry>
            {
                new("Alpha", 1),
                new("Beta", 2),
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                SelectionMode = TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple,
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding(nameof(Entry.Name)),
            });

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                grid.SelectedItem = items[1];
                Dispatcher.UIThread.RunJobs();

                var emptyList = new ObservableCollection<Entry>();
                grid.SelectedItems = emptyList;
                Dispatcher.UIThread.RunJobs();

                Assert.Same(items[1], grid.SelectedItem);
                Assert.Single(emptyList);
                Assert.Same(items[1], emptyList[0]);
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

        private sealed record Entry(string Name, int Value);

        private sealed class ResettableObservableCollection<T> : ObservableCollection<T>
        {
            public ResettableObservableCollection(IEnumerable<T> items) : base(items) { }
            public void ReplaceAll(IEnumerable<T> items)
            {
                Items.Clear();
                foreach (var item in items)
                    Items.Add(item);
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }

        private sealed class SelectionViewModel : INotifyPropertyChanged
        {
            private Entry? _selected;

            public SelectionViewModel(IEnumerable<Entry> items)
            {
                Items = new ResettableObservableCollection<Entry>(items);
            }

            public ResettableObservableCollection<Entry> Items { get; }
            public ObservableCollection<Entry> SelectedItems { get; } = new();

            public Entry? Selected
            {
                get => _selected;
                set
                {
                    if (!Equals(_selected, value))
                    {
                        _selected = value;
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
                    }
                }
            }

            public event PropertyChangedEventHandler? PropertyChanged;
        }
    }
}
