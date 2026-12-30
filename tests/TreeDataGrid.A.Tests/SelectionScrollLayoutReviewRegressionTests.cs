using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using TreeDataGrid.Controls.A.Selection;
using Xunit;
using Core = global::TreeDataGrid.Abstractions;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class SelectionScrollLayoutReviewRegressionTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void SingleSelect_SelectedItems_Batch_Does_Not_Corrupt_Count_Or_Duplicate_Items()
        {
            var a = new Entry("Alpha", 1);
            var b = new Entry("Bravo", 2);
            var selected = new ObservableCollection<Entry> { a, b };

            using var source = new FlatTreeDataGridSource<Entry>(new[] { a, b })
            {
                Columns = { new TextColumn<Entry, string>("Name", x => x.Name, new GridLength(140)) },
            };
            Assert.True(source.RowSelection!.SingleSelect);

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                Source = source,
                SelectedItems = selected,
            };

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(1, source.RowSelection.Count);
                Assert.Single(selected);
                Assert.Same(b, source.RowSelection.SelectedItem);
                Assert.Same(b, selected[0]);
                Assert.False(source.RowSelection.IsSelected(new IndexPath(0)));
                Assert.True(source.RowSelection.IsSelected(new IndexPath(1)));
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Mirrored_SelectedItem_Respects_PreserveSelectionOnSourceReset_False_Sibling_Branches_And_Source_Switching()
        {
            var a = new Entry("Alpha", 1);
            var b = new Entry("Bravo", 2);
            var c = new Entry("Charlie", 3);
            var items1 = new ResettableCollection<Entry> { a, b };

            using var source1 = new FlatTreeDataGridSource<Entry>(items1)
            {
                Columns = { new TextColumn<Entry, string>("Name", x => x.Name, new GridLength(140)) },
            };
            Assert.False(source1.RowSelection!.PreserveSelectionOnSourceReset);

            using var source2 = new FlatTreeDataGridSource<Entry>(new[] { a, b, c })
            {
                Columns = { new TextColumn<Entry, string>("Name", x => x.Name, new GridLength(140)) },
            };
            source2.RowSelection!.SelectedIndex = new IndexPath(2); // pre-selected Charlie

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                Source = source1,
            };

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // User selects Alpha via grid selection model (SelectedItem was never set externally).
                source1.RowSelection.SelectedIndex = new IndexPath(0);
                Dispatcher.UIThread.RunJobs();
                Assert.Same(a, grid.SelectedItem);

                // 1. Resetting source1 with PreserveSelectionOnSourceReset == false must NOT resurrect Alpha.
                items1.ReplaceAll(new[] { b, a });
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(0, source1.RowSelection.Count);
                Assert.Null(grid.SelectedItem);

                // 2. Selecting Alpha then switching to source2 (pre-selected Charlie) must NOT clobber source2.
                source1.RowSelection.SelectedIndex = new IndexPath(1); // a
                Dispatcher.UIThread.RunJobs();
                Assert.Same(a, grid.SelectedItem);

                grid.Source = source2;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Same(c, source2.RowSelection.SelectedItem);
                Assert.Same(c, grid.SelectedItem);

                // 3. Clearing Source to null must clear mirrored SelectedItem instead of leaking it.
                grid.Source = null;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Null(grid.SelectedItem);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Partial_Subtree_Reset_With_PreserveSelectionOnSourceReset_False_Keeps_Untouched_Sibling_Branch_Selected()
        {
            var childA = new TreeNode("ChildA");
            var childB = new TreeNode("ChildB");
            var parentA = new TreeNode("ParentA");
            parentA.Children.Add(childA);
            var parentB = new TreeNode("ParentB");
            parentB.Children.Add(childB);

            using var source = new HierarchicalTreeDataGridSource<TreeNode>(new[] { parentA, parentB })
            {
                Columns =
                {
                    new HierarchicalExpanderColumn<TreeNode>(
                        new TextColumn<TreeNode, string>("Name", x => x.Name, new GridLength(160)),
                        x => x.Children),
                },
            };
            source.ExpandAll();
            source.RowSelection!.SingleSelect = false;
            Assert.False(source.RowSelection.PreserveSelectionOnSourceReset);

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

                source.RowSelection.Select(new IndexPath(0, 0)); // ChildA (SelectedItem == ChildA)
                source.RowSelection.Select(new IndexPath(1, 0)); // ChildB
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(2, source.RowSelection.Count);
                Assert.Same(childA, grid.SelectedItem);

                parentA.Children.ReplaceAll(Array.Empty<TreeNode>());
                Dispatcher.UIThread.RunJobs();

                // ChildB in untouched ParentB branch must remain selected!
                Assert.Equal(1, source.RowSelection.Count);
                Assert.True(source.RowSelection.IsSelected(new IndexPath(1, 0)));
                Assert.Same(childB, source.RowSelection.SelectedItem);
                Assert.Same(childB, grid.SelectedItem);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Binding_Empty_SelectedItems_While_ItemsSource_Null_Preserves_Initial_SelectedItem()
        {
            var initialItem = new Entry("Beta", 2);
            var selectedItems = new ObservableCollection<Entry>();

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                SelectionMode = TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding(nameof(Entry.Name)),
                Width = new GridLength(140),
            });

            // Bind/set SelectedItem, then bind empty SelectedItems while ItemsSource is still null (placeholder mode).
            grid.SelectedItem = initialItem;
            grid.SelectedItems = selectedItems;

            Assert.Same(initialItem, grid.SelectedItem);

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Same(initialItem, grid.SelectedItem);

                grid.ItemsSource = new[] { new Entry("Alpha", 1), initialItem };
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Same(initialItem, grid.SelectedItem);
                Assert.Same(initialItem, grid.RowSelection!.SelectedItem);
                Assert.Single(selectedItems);
                Assert.Same(initialItem, selectedItems[0]);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Core_Model_With_Preconfigured_MultiSelect_And_SelectedItems_Selects_All_Items()
        {
            var a = new Entry("Alpha", 1);
            var b = new Entry("Bravo", 2);
            var c = new Entry("Charlie", 3);
            var selected = new ObservableCollection<Entry> { a, c };

            using var core = new Core.FlatTreeDataGridSource<Entry>(new[] { a, b, c });
            core.Columns.Add(new Core.Models.TextColumn<Entry, string>("Name", x => x.Name));

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                SelectionMode = TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple,
                SelectedItems = selected,
                Model = core,
            };

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.False(core.RowSelection!.SingleSelect);
                Assert.Equal(2, core.RowSelection.Count);
                Assert.Contains(a, core.RowSelection.SelectedItems);
                Assert.Contains(c, core.RowSelection.SelectedItems);
                Assert.Equal(2, selected.Count);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void SelectionChanged_Listeners_Observe_Synchronized_SelectedItem_And_SelectedItems()
        {
            var a = new Entry("Alpha", 1);
            var b = new Entry("Bravo", 2);
            var missing = new Entry("Missing", 99);
            var selectedList = new ObservableCollection<Entry>();

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                SelectionMode = TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple,
                ItemsSource = new[] { a, b },
                SelectedItems = selectedList,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding(nameof(Entry.Name)),
                Width = new GridLength(140),
            });

            var window = CreateWindow(grid);
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                object? observedItem = null;
                object?[]? observedItems = null;
                var eventCount = 0;
                grid.SelectionChanged += (_, _) =>
                {
                    ++eventCount;
                    observedItem = grid.SelectedItem;
                    observedItems = grid.SelectedItems?.Cast<object?>().ToArray();
                };

                grid.SelectedItem = a;
                Assert.Equal(1, eventCount);
                Assert.Same(a, observedItem);
                Assert.Equal(new object?[] { a }, observedItems);

                // Setting missing item must expose cleared SelectedItem & SelectedItems inside SelectionChanged.
                grid.SelectedItem = missing;
                Assert.Equal(2, eventCount);
                Assert.Null(observedItem);
                Assert.Empty(observedItems!);

                // Batch SelectedItems with a missing entry must expose pruned SelectedItems inside SelectionChanged.
                grid.SelectedItems = new ObservableCollection<Entry> { b, missing };
                Assert.Equal(3, eventCount);
                Assert.Same(b, observedItem);
                Assert.Equal(new object?[] { b }, observedItems);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void FitToViewport_Shrunk_Pixel_Column_Does_Not_Redirty_On_Steady_State_Scrolling()
        {
            var items = Enumerable.Range(0, 120).Select(i => new Entry($"Row {i:D3}", i)).ToList();
            using var source = new FlatTreeDataGridSource<Entry>(items)
            {
                Columns =
                {
                    new TextColumn<Entry, string>("Primary", x => x.Name, new GridLength(1, GridUnitType.Star),
                        new TextColumnOptions<Entry> { MinWidth = new GridLength(150) }),
                    new TextColumn<Entry, int>("Middle", x => x.Value, new GridLength(150, GridUnitType.Pixel),
                        new TextColumnOptions<Entry> { MinWidth = new GridLength(60), CanUserResizeColumn = true }),
                    new TextColumn<Entry, int>("Trailing", x => x.Value, new GridLength(150, GridUnitType.Pixel),
                        new TextColumnOptions<Entry> { MinWidth = new GridLength(60), CanUserResizeColumn = true }),
                },
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(28),
                Source = source,
                ColumnFittingMode = TreeDataGridColumnFittingMode.FitToViewport,
            };

            var window = CreateWindow(grid, new Size(320, 180));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Verify trailing pixel column actually shrank below its 150px configured width.
                Assert.True(source.Columns[2].ActualWidth < 150);

                var updatesBefore = source.Columns.UpdateColumnSizesCount;
                var scroll = Assert.IsType<ScrollViewer>(grid.Scroll);

                for (var step = 1; step <= 6; ++step)
                {
                    scroll.Offset = new Vector(0, step * 48);
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                }

                Assert.Equal(updatesBefore, source.Columns.UpdateColumnSizesCount);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void ScrollIntoView_Empty_To_Populated_Transition_Does_Not_Drop_Pending_Request()
        {
            var items = new ObservableCollection<Entry>();
            using var source = new FlatTreeDataGridSource<Entry>(items)
            {
                Columns = { new TextColumn<Entry, string>("Name", x => x.Name, new GridLength(140)) },
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                Source = source,
            };

            var window = CreateWindow(grid, new Size(400, 120));
            try
            {
                // Initial layout while empty -> RowsPresenter has no _realizedElements yet.
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                for (var i = 0; i < 60; ++i)
                    items.Add(new Entry($"Item {i}", i));

                var target = items[50];
                // Call ScrollIntoView synchronously before layout runs on newly populated rows.
                var immediate = grid.ScrollIntoView(target);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var realized = immediate ?? grid.TryGetRow(50);
                Assert.NotNull(realized);
                Assert.NotNull(grid.TryGetRow(50));
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Empty_State_Star_Headers_Stay_Full_Width_Inside_StackPanel_With_Zero_Rows_Height()
        {
            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(32),
                VerticalAlignment = VerticalAlignment.Top,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding(nameof(Entry.Name)),
                Width = new GridLength(1, GridUnitType.Star),
            });
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Value",
                Binding = new Binding(nameof(Entry.Value)),
                Width = new GridLength(1, GridUnitType.Star),
            });

            var host = new StackPanel { Children = { grid } };
            var window = CreateWindow(host, new Size(500, 300));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.InRange(grid.Columns![0].ActualWidth, 240, 260);
                Assert.InRange(grid.Columns[1].ActualWidth, 240, 260);
            }
            finally
            {
                window.Close();
            }
        }

        [Fact]
        public void Star_Column_With_Unmeasured_Auto_MinWidth_Does_Not_Poison_Solver_Or_Cause_Layout_Loop()
        {
            var columns = new ColumnList<Entry>
            {
                new TextColumn<Entry, string>("AutoMin", x => x.Name, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<Entry> { MinWidth = GridLength.Auto }),
                new TextColumn<Entry, int>("Constrained", x => x.Value, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<Entry> { MinWidth = new GridLength(200) }),
            };

            columns.ViewportChanged(new Rect(0, 0, 300, 400));
            columns.CommitActualWidths();

            // Constrained star column must still resolve cleanly to 200 without being poisoned by NaN.
            Assert.Equal(200, columns[1].ActualWidth);

            var layoutInvalidations = 0;
            columns.LayoutInvalidated += (_, _) => ++layoutInvalidations;

            // Repeating CommitActualWidth on unmeasured AutoMin column must not loop (NaN -> NaN returns false).
            var col0Layout = (IUpdateColumnLayout)columns[0];
            Assert.False(col0Layout.CommitActualWidth());
            Assert.False(col0Layout.CommitActualWidth(double.NaN));
            Assert.Equal(0, layoutInvalidations);
        }

        [AvaloniaFact(Timeout = 10000)]
        public void ColumnHeader_ResizerDragDelta_Starts_From_Shrunk_ActualWidth_Not_Configured_Pixel_Width()
        {
            var columns = new ColumnList<Entry>
            {
                new TextColumn<Entry, string>("Primary", x => x.Name, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<Entry> { MinWidth = new GridLength(180) }),
                new TextColumn<Entry, int>("Trailing", x => x.Value, new GridLength(150, GridUnitType.Pixel),
                    new TextColumnOptions<Entry> { MinWidth = new GridLength(60), CanUserResizeColumn = true }),
            };
            columns.FittingMode = TreeDataGridColumnFittingMode.FitToViewport;
            columns.ViewportChanged(new Rect(0, 0, 260, 200));
            columns.CellMeasured(0, 0, new Size(60, 20));
            columns.CellMeasured(1, 0, new Size(60, 20));
            columns.CommitActualWidths();

            Assert.Equal(80, columns[1].ActualWidth);

            var header = new TreeDataGridColumnHeader
            {
                Template = new FuncControlTemplate<TreeDataGridColumnHeader>((h, scope) =>
                {
                    var thumb = new Thumb { Name = "PART_Resizer" }.RegisterInNameScope(scope);
                    return new Grid { Children = { thumb } };
                }),
            };
            header.Realize(columns, 1);

            var window = new TestWindow(header, new Size(200, 40));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var thumb = header.GetVisualDescendants().OfType<Thumb>().Single();
                thumb.RaiseEvent(new VectorEventArgs
                {
                    RoutedEvent = Thumb.DragDeltaEvent,
                    Vector = new Vector(-5, 0),
                });

                // Dragging -5px from shrunk 80px must yield 75px (not jump to 145px!).
                Assert.Equal(75, columns[1].Width.Value);
                Assert.Equal(75, columns[1].ActualWidth);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void CtrlA_Inside_TextBox_Or_Editing_Cell_Does_Not_Select_All_Rows()
        {
            var items = new[] { new Entry("One", 1), new Entry("Two", 2), new Entry("Three", 3) };
            var templateColumn = new TemplateColumn<Entry>(
                "Edit",
                new FuncDataTemplate<Entry>((_, _) => new TextBox { Text = "hello" }),
                new FuncDataTemplate<Entry>((_, _) => new Border()),
                width: new GridLength(140));

            using var source = new FlatTreeDataGridSource<Entry>(items)
            {
                Columns = { templateColumn },
            };
            source.RowSelection!.SingleSelect = false;

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(),
                Source = source,
            };

            var window = CreateWindow(grid);
            window.Styles.Add(new Style(x => x.OfType<TreeDataGridTemplateCell>())
            {
                Setters =
                {
                    new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<TreeDataGridTemplateCell>((cell, scope) =>
                        new Avalonia.Controls.Presenters.ContentPresenter
                        {
                            Name = "PART_ContentPresenter",
                            [!Avalonia.Controls.Presenters.ContentPresenter.ContentProperty] = cell[!TreeDataGridTemplateCell.ContentProperty],
                            [!Avalonia.Controls.Presenters.ContentPresenter.ContentTemplateProperty] = cell[!TreeDataGridTemplateCell.ContentTemplateProperty],
                        }.RegisterInNameScope(scope))),
                },
            });
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var cellTextBox = grid.GetVisualDescendants().OfType<TextBox>().First();
                var ctrlA = new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.A,
                    KeyModifiers = KeyModifiers.Control,
                    Source = cellTextBox,
                };
                cellTextBox.RaiseEvent(ctrlA);

                Assert.Equal(0, source.RowSelection.Count);

                // Also verify a non-TextBox control inside an editing TreeDataGridCell does not trigger select-all.
                var editingCell = grid.GetVisualDescendants().OfType<TreeDataGridTemplateCell>().First();
                editingCell.BeginEdit();
                Assert.True(editingCell.IsEditing);
                var ctrlAEditing = new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.A,
                    KeyModifiers = KeyModifiers.Control,
                    Source = editingCell,
                };
                editingCell.RaiseEvent(ctrlAEditing);

                Assert.False(ctrlAEditing.Handled);
                Assert.Equal(0, source.RowSelection.Count);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void ScrollIntoView_Prefers_Collapsed_Exact_Reference_Over_Visible_Equal_Record()
        {
            var visibleA1 = new EqualTreeNode("Dup");
            var collapsedA2 = new EqualTreeNode("Dup");
            Assert.Equal(visibleA1, collapsedA2);
            Assert.NotSame(visibleA1, collapsedA2);

            var parent = new EqualTreeNode("Parent");
            parent.Children.Add(collapsedA2);

            using var source = new HierarchicalTreeDataGridSource<EqualTreeNode>(new[] { visibleA1, parent })
            {
                Columns =
                {
                    new HierarchicalExpanderColumn<EqualTreeNode>(
                        new TextColumn<EqualTreeNode, string>("Name", x => x.Name, new GridLength(140)),
                        x => x.Children),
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

                var realized = grid.ScrollIntoView(collapsedA2);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.NotNull(realized);
                Assert.Equal(3, source.Rows.Count);
                Assert.Same(collapsedA2, source.Rows[2].Model);
                Assert.Equal(2, Assert.IsType<TreeDataGridRow>(realized).RowIndex);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Declarative_DoubleTap_Reset_HideShow_And_Model_Null_Lifecycle_Work_Cleanly()
        {
            var items = new ObservableCollection<Entry> { new("Alpha", 1), new("Beta", 2) };
            var col1 = new TreeDataGridTextColumn
            {
                Header = "Primary",
                Binding = new Binding(nameof(Entry.Name)),
                Width = new GridLength(1, GridUnitType.Star),
                MinWidth = new GridLength(180),
            };
            var col2 = new TreeDataGridTextColumn
            {
                Header = "Trailing",
                Binding = new Binding(nameof(Entry.Value)),
                Width = new GridLength(150, GridUnitType.Pixel),
                MinWidth = new GridLength(60),
                CanUserResize = true,
            };

            var grid = new TreeDataGridControl
            {
                Template = TestTemplates.TreeDataGridTemplate(28),
                ColumnFittingMode = TreeDataGridColumnFittingMode.FitToViewport,
                ItemsSource = items,
            };
            grid.ColumnDefinitions.Add(col1);
            grid.ColumnDefinitions.Add(col2);

            var window = CreateWindow(grid, new Size(280, 200));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var policy = (IColumnFittingPolicy)grid.Columns!;

                // 1. User drags col2 -> locked against FitToViewport shrinking; survives hide & show!
                policy.MarkUserResized(1);
                grid.Columns!.SetColumnWidth(1, new GridLength(140, GridUnitType.Pixel));
                Assert.True(policy.IsUserResized(grid.Columns![1]));

                col2.IsVisible = false;
                Assert.Single(grid.Columns!);
                col2.IsVisible = true;
                Assert.Equal(2, grid.Columns!.Count);
                Assert.True(policy.IsUserResized(grid.Columns![1]));

                // 2. Simulate double-tap reset (ClearUserResized + Auto) -> refresh must NOT re-lock col2!
                policy.ClearUserResized(1);
                grid.Columns!.SetColumnWidth(1, GridLength.Auto);

                grid.ItemsSource = new ObservableCollection<Entry> { new("Gamma", 3) };
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var newPolicy = (IColumnFittingPolicy)grid.Columns!;
                Assert.False(newPolicy.IsUserResized(grid.Columns[1]));

                // 3. Setting Model then clearing Model = null must restore declarative generated source!
                using var core = new Core.FlatTreeDataGridSource<Entry>(items);
                core.Columns.Add(new Core.Models.TextColumn<Entry, string>("Core", x => x.Name));
                grid.Model = core;
                window.UpdateLayout();
                Assert.Single(grid.Columns);

                grid.Model = null;
                window.UpdateLayout();
                Assert.Equal(2, grid.Columns!.Count);
            }
            finally
            {
                window.Close();
            }
        }

        [Fact]
        public void Switching_Pixel_Column_To_Auto_In_FitToViewport_Uses_Measured_AutoWidth_Not_Stale_ActualWidth()
        {
            var columns = new ColumnList<Entry>
            {
                new TextColumn<Entry, string>("Primary", x => x.Name, new GridLength(1, GridUnitType.Star),
                    new TextColumnOptions<Entry> { MinWidth = new GridLength(180) }),
                new TextColumn<Entry, int>("Second", x => x.Value, new GridLength(200, GridUnitType.Pixel),
                    new TextColumnOptions<Entry> { MinWidth = new GridLength(50), CanUserResizeColumn = true }),
            };
            columns.FittingMode = TreeDataGridColumnFittingMode.FitToViewport;
            columns.ViewportChanged(new Rect(0, 0, 300, 200));

            // Measure cell content at 80px while column is Pixel(200).
            columns.CellMeasured(0, 0, new Size(60, 20));
            columns.CellMeasured(1, 0, new Size(80, 20));
            columns.CommitActualWidths();

            // Switch Second column from Pixel(200) to Auto -> must immediately use measured 80px, not stale 120/200px!
            columns.SetColumnWidth(1, GridLength.Auto);
            Assert.Equal(80, columns[1].ActualWidth);
            Assert.Equal(220, columns[0].ActualWidth);
        }

        [Fact]
        public void TreeSelectionModel_Source_Null_Unsubscribes_Child_Collections()
        {
            var children = new TrackingCollection<TrackingTreeNode> { new("Child") };
            var root = new TrackingTreeNode("Root", children);
            using var source = new HierarchicalTreeDataGridSource<TrackingTreeNode>(new[] { root })
            {
                Columns =
                {
                    new HierarchicalExpanderColumn<TrackingTreeNode>(
                        new TextColumn<TrackingTreeNode, string>("Name", x => x.Name),
                        x => x.Children),
                },
            };

            var selection = source.RowSelection!;
            selection.PreserveSelectionOnSourceReset = true;
            selection.Select(new IndexPath(0, 0));
            Assert.True(children.SubscriberCount > 0);

            ((ITreeDataGridSelection)selection).Source = null;
            Assert.Equal(0, children.SubscriberCount);
            Assert.Equal(0, selection.Count);
        }

        private static TestWindow CreateWindow(Control target, Size? size = null)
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

            return new TestWindow(target, size ?? new Size(600, 400))
            {
                Styles =
                {
                    TestTemplates.TreeDataGridRowStyle,
                    headerStyle,
                    rowHeightStyle,
                },
            };
        }

        private sealed record Entry(string Name, int Value);

        private sealed class ResettableCollection<T> : ObservableCollection<T>
        {
            public void ReplaceAll(IEnumerable<T> items)
            {
                Items.Clear();
                foreach (var item in items)
                    Items.Add(item);
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }

        private sealed class TreeNode
        {
            public TreeNode(string name) => Name = name;
            public string Name { get; }
            public ResettableCollection<TreeNode> Children { get; } = new();
        }

        private sealed class EqualTreeNode : IEquatable<EqualTreeNode>
        {
            public EqualTreeNode(string name) => Name = name;
            public string Name { get; }
            public ResettableCollection<EqualTreeNode> Children { get; } = new();
            public bool Equals(EqualTreeNode? other) => other is not null && Name == other.Name;
            public override bool Equals(object? obj) => Equals(obj as EqualTreeNode);
            public override int GetHashCode() => Name.GetHashCode();
        }

        private sealed class TrackingTreeNode
        {
            public TrackingTreeNode(string name, TrackingCollection<TrackingTreeNode>? children = null)
            {
                Name = name;
                Children = children ?? new TrackingCollection<TrackingTreeNode>();
            }

            public string Name { get; }
            public TrackingCollection<TrackingTreeNode> Children { get; }
        }

        private sealed class TrackingCollection<T> : ObservableCollection<T>
        {
            public int SubscriberCount { get; private set; }

            public override event NotifyCollectionChangedEventHandler? CollectionChanged
            {
                add { ++SubscriberCount; base.CollectionChanged += value; }
                remove { --SubscriberCount; base.CollectionChanged -= value; }
            }
        }
    }
}
