using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using TreeDataGrid.Controls.A.Selection;
using Xunit;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class ActivationThemesRecyclingReviewRegressionTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void TemplateCell_DataTemplate_NonMatch_Does_Not_Poison_TypeCache_And_Subclass_Match_Is_Respected()
        {
            using var themeScope = ThemeScope.Create();

            var personTemplate = new DataTemplate
            {
                DataType = typeof(PersonItem),
                Content = new Func<IServiceProvider, object>(_ => new TemplateResult<Control>(
                    new TextBlock { Name = "PersonView", Text = "MATCHED_PERSON" },
                    new NameScope())),
            };

            var customTemplate = new ParityDataTemplate();

            var cell = new TreeDataGridTemplateCell();
            var customCell = new TreeDataGridTemplateCell();
            var factory = new TreeDataGridElementFactory();
            var host = new StackPanel { Children = { cell, customCell } };
            var window = new TestWindow(host, new Size(400, 120));
            try
            {
                // 1. First realize with GroupHeader (does NOT match DataTemplate<PersonItem>).
                cell.Realize(factory, null, new TemplateCell(new GroupHeader("G1"), _ => personTemplate, null, null), 0, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.DoesNotContain(cell.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "PersonView");

                // Rebind to another GroupHeader -> must NOT match PersonView via poisoned _lastMatchedContentType!
                cell.BeginRebind();
                cell.Unrealize();
                cell.Realize(factory, null, new TemplateCell(new GroupHeader("G2"), _ => personTemplate, null, null), 0, 1);
                cell.EndRebind(true);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.DoesNotContain(cell.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "PersonView");

                // 2. DataTemplate subclass with custom value-dependent Match() must not have Match() bypassed.
                customCell.Realize(factory, null, new TemplateCell(new PersonItem("Even", 2), _ => customTemplate, null, null), 0, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Single(customCell.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "EvenOnly");

                customCell.BeginRebind();
                customCell.Unrealize();
                customCell.Realize(factory, null, new TemplateCell(new PersonItem("Odd", 3), _ => customTemplate, null, null), 0, 1);
                customCell.EndRebind(true);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.DoesNotContain(customCell.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "EvenOnly");
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void TemplateCell_Releases_Model_References_On_Removed_Row_And_ExpanderNested_Row()
        {
            using var themeScope = ThemeScope.Create();

            var node1 = new InpcNode("First");
            var node2 = new InpcNode("Second");
            var items = new ObservableCollection<InpcNode> { node1, node2 };

            var innerTemplate = new FuncDataTemplate<InpcNode>((_, _) =>
            {
                var tb = new TextBlock();
                tb.Bind(TextBlock.TextProperty, new Binding(nameof(InpcNode.Name)));
                return tb;
            }, supportsRecycling: true);

            using var source = new HierarchicalTreeDataGridSource<InpcNode>(items)
            {
                Columns =
                {
                    new HierarchicalExpanderColumn<InpcNode>(
                        new TemplateColumn<InpcNode>("Name", innerTemplate, width: new GridLength(160)),
                        x => x.Children),
                },
            };

            var grid = new TreeDataGridControl { Source = source };
            var window = new TestWindow(grid, new Size(400, 160));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var expanderCell = Assert.IsType<TreeDataGridExpanderCell>(grid.TryGetRow(0)!.TryGetCell(0));
                var nestedTemplateCell = expanderCell.GetVisualDescendants().OfType<TreeDataGridTemplateCell>().Single();
                Assert.Same(node1, nestedTemplateCell.Content);

                // Remove all rows -> nested TemplateCell must finalize and release node1/node2!
                items.Clear();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Null(nestedTemplateCell.Content);
                var presenter = nestedTemplateCell.GetVisualDescendants().OfType<ContentPresenter>()
                    .Single(p => p.Name == "PART_ContentPresenter");
                Assert.Null(presenter.DataContext);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void TemplateCell_Preserves_Template_Root_DataContext_Binding_And_Custom_FuncDataTemplate_DataContext()
        {
            using var themeScope = ThemeScope.Create();

            var rootBindingTemplate = new DataTemplate
            {
                DataType = typeof(OuterModel),
                Content = new Func<IServiceProvider, object>(_ =>
                {
                    var tb = new TextBlock { Name = "InnerText" };
                    tb.Bind(TextBlock.TextProperty, new Binding(nameof(InnerCategory.Label)));
                    var border = new Border { Child = tb };
                    border.Bind(StyledElement.DataContextProperty, new Binding(nameof(OuterModel.Category)));
                    return new TemplateResult<Control>(border, new NameScope());
                }),
            };

            var customVmTemplate = new FuncDataTemplate<OuterModel>((m, _) =>
            {
                var tb = new TextBlock { Name = "CustomVmText" };
                tb.Bind(TextBlock.TextProperty, new Binding(nameof(InnerCategory.Label)));
                return new Border
                {
                    DataContext = new InnerCategory($"Custom:{m?.Category.Label}"),
                    Child = tb,
                };
            });

            var item1 = new OuterModel(new InnerCategory("Alpha"));
            var item2 = new OuterModel(new InnerCategory("Beta"));

            var cell1 = new TreeDataGridTemplateCell();
            var cell2 = new TreeDataGridTemplateCell();
            var factory = new TreeDataGridElementFactory();
            var window = new TestWindow(new StackPanel { Children = { cell1, cell2 } }, new Size(400, 120));
            try
            {
                cell1.Realize(factory, null, new TemplateCell(item1, _ => rootBindingTemplate, null, null), 0, 0);
                cell2.Realize(factory, null, new TemplateCell(item1, _ => customVmTemplate, null, null), 1, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal("Alpha", cell1.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "InnerText").Text);
                Assert.Equal("Custom:Alpha", cell2.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "CustomVmText").Text);

                // Rebind cell1 to item2 -> root DataContext binding must stay alive and update to Beta!
                cell1.BeginRebind();
                cell1.Unrealize();
                cell1.Realize(factory, null, new TemplateCell(item2, _ => rootBindingTemplate, null, null), 0, 1);
                cell1.EndRebind(true);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal("Beta", cell1.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "InnerText").Text);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void TemplateCell_Direct_ContentTemplate_Setter_Updates_Rendered_Content()
        {
            using var themeScope = ThemeScope.Create();

            var initialTemplate = new FuncDataTemplate<PersonItem>((p, _) => new TextBlock { Name = "Initial", Text = p?.Name ?? "" });
            var overrideTemplate = new FuncDataTemplate<PersonItem>((p, _) => new TextBlock { Name = "Override", Text = $"OVR:{p?.Name}" });

            var cell = new TreeDataGridTemplateCell();
            var factory = new TreeDataGridElementFactory();
            var window = new TestWindow(cell, new Size(300, 60));
            try
            {
                cell.Realize(factory, null, new TemplateCell(new PersonItem("Ada", 1), _ => initialTemplate, null, null), 0, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Single(cell.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "Initial");

                // Setting ContentTemplate directly (e.g. in CellPrepared or style) must update the presenter!
                cell.ContentTemplate = overrideTemplate;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var rendered = cell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "Override");
                Assert.Equal("OVR:Ada", rendered.Text);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Generic_Theme_Vertical_Gridlines_And_SelectionHighlight_Do_Not_Double_On_Expander_Or_Leak_Into_Nested_Grid()
        {
            using var themeScope = ThemeScope.Create();

            var innerItems = new[] { new PersonItem("Inner0", 1), new PersonItem("Inner1", 2) };
            TreeDataGridControl? nestedGrid = null;

            var outerNodes = new[] { new InpcNode("Root0") };
            using var outerSource = new HierarchicalTreeDataGridSource<InpcNode>(outerNodes)
            {
                Columns =
                {
                    new HierarchicalExpanderColumn<InpcNode>(
                        new TextColumn<InpcNode, string>("Tree", x => x.Name, new GridLength(120)),
                        x => x.Children),
                    new TemplateColumn<InpcNode>(
                        "Nested",
                        new FuncDataTemplate<InpcNode>((_, _) =>
                        {
                            nestedGrid = new TreeDataGridControl
                            {
                                ItemsSource = innerItems,
                                GridLinesVisibility = TreeDataGridGridLinesVisibility.None,
                                ShowSelectionHighlight = false,
                                Height = 80,
                            };
                            nestedGrid.ColumnDefinitions.Add(new TreeDataGridTextColumn
                            {
                                Header = "A",
                                Binding = new Binding(nameof(PersonItem.Name)),
                                Width = new GridLength(80),
                            });
                            nestedGrid.ColumnDefinitions.Add(new TreeDataGridTextColumn
                            {
                                Header = "B",
                                Binding = new Binding(nameof(PersonItem.Age)),
                                Width = new GridLength(60),
                            });
                            return nestedGrid;
                        }),
                        width: new GridLength(220)),
                },
            };

            var outerGrid = new TreeDataGridControl
            {
                Source = outerSource,
                GridLinesVisibility = TreeDataGridGridLinesVisibility.All,
                ShowSelectionHighlight = true,
            };

            var window = new TestWindow(outerGrid, new Size(450, 220));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // 1. Outer expander cell has right border, but its INNER TextCell must NOT have a duplicate right border!
                var outerRow0 = outerGrid.TryGetRow(0)!;
                var expanderCell = Assert.IsType<TreeDataGridExpanderCell>(outerRow0.TryGetCell(0));
                var innerTextCell = expanderCell.GetVisualDescendants().OfType<TreeDataGridTextCell>().Single();
                Assert.Equal(new Thickness(0, 0, 1, 0), expanderCell.BorderThickness);
                Assert.Equal(new Thickness(0), innerTextCell.BorderThickness);

                // 2. Nested grid with GridLinesVisibility=None and ShowSelectionHighlight=False must NOT inherit outer gridlines or highlight!
                Assert.NotNull(nestedGrid);
                var nestedRow0 = nestedGrid!.TryGetRow(0)!;
                var nestedCell0 = Assert.IsAssignableFrom<TreeDataGridCell>(nestedRow0.TryGetCell(0));
                Assert.Equal(new Thickness(0), nestedRow0.BorderThickness);
                Assert.Equal(new Thickness(0), nestedCell0.BorderThickness);

                var customBg = Brushes.LightCyan;
                nestedRow0.Background = customBg;
                nestedGrid.RowSelection!.SelectedIndex = new IndexPath(0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                var nestedRowBorder = nestedRow0.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "RowBorder");
                Assert.True(nestedRow0.IsSelected);
                Assert.Same(customBg, nestedRowBorder.Background);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void ExpanderCell_Propagates_RowIndex_Updates_To_Inner_RowNumber_Cell()
        {
            using var themeScope = ThemeScope.Create();

            var items = new ObservableCollection<InpcNode>
            {
                new("RowA"),
                new("RowB"),
            };

            using var source = new HierarchicalTreeDataGridSource<InpcNode>(items)
            {
                Columns =
                {
                    new HierarchicalExpanderColumn<InpcNode>(
                        new RowNumberColumn<InpcNode>("#", new GridLength(80)),
                        x => x.Children),
                },
            };

            var grid = new TreeDataGridControl { Source = source };
            var window = new TestWindow(grid, new Size(300, 160));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var initialRow0Expander = Assert.IsType<TreeDataGridExpanderCell>(grid.TryGetRow(0)!.TryGetCell(0));
                var innerNumCell = initialRow0Expander.GetVisualDescendants().OfType<TreeDataGridTextCell>().Single();
                Assert.Equal(0, innerNumCell.RowIndex);
                Assert.Equal("1", innerNumCell.Value);

                // Insert at index 0 -> old row 0 shifts to row 1; inner cell RowIndex & text must update!
                items.Insert(0, new InpcNode("Inserted"));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal(1, initialRow0Expander.RowIndex);
                Assert.Equal(1, innerNumCell.RowIndex);
                Assert.Equal("2", innerNumCell.Value);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Nested_TreeDataGrid_Enter_EmptyArea_Tap_And_SplitButton_Do_Not_Activate_Outer_Row()
        {
            using var themeScope = ThemeScope.Create();

            TreeDataGridControl? nestedGrid = null;
            SplitButton? splitButton = null;
            var outerActivated = new List<TreeDataGridRowActivatedEventArgs>();

            var outerGrid = new TreeDataGridControl
            {
                ItemsSource = new[] { new PersonItem("Outer0", 1), new PersonItem("Outer1", 2) },
                RowActivationGestures = TreeDataGridRowActivationGestures.Tap |
                    TreeDataGridRowActivationGestures.DoubleTap |
                    TreeDataGridRowActivationGestures.Enter,
            };
            outerGrid.RowActivated += (_, e) => outerActivated.Add(e);
            outerGrid.ColumnDefinitions.Add(new TreeDataGridTemplateColumn
            {
                Header = "Content",
                Width = new GridLength(360),
                CellTemplate = new FuncDataTemplate<PersonItem>((p, _) =>
                {
                    if (p?.Name == "Outer0")
                    {
                        nestedGrid = new TreeDataGridControl
                        {
                            ItemsSource = new[] { new PersonItem("Inner0", 10), new PersonItem("Inner1", 20) },
                            RowActivationGestures = TreeDataGridRowActivationGestures.None,
                            Height = 90,
                        };
                        nestedGrid.ColumnDefinitions.Add(new TreeDataGridTextColumn
                        {
                            Header = "Inner",
                            Binding = new Binding(nameof(PersonItem.Name)),
                            Width = new GridLength(120),
                        });
                        splitButton = new SplitButton { Content = "Split" };
                        return new StackPanel { Children = { splitButton, nestedGrid } };
                    }

                    return new TextBlock { Text = p?.Name ?? "" };
                }),
            });

            var window = new TestWindow(outerGrid, new Size(420, 260));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.NotNull(nestedGrid);
                Assert.NotNull(splitButton);

                // 1. Enter on inner row #1 must NOT bubble to activate outer row #1!
                var innerRow1 = nestedGrid!.TryGetRow(1)!;
                innerRow1.RaiseEvent(new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.Enter,
                    Source = innerRow1,
                });
                Assert.Empty(outerActivated);

                // 2. Tapping nested grid's own empty area or a SplitButton must NOT activate outer row #0!
                RaiseTap(nestedGrid, InputElement.TappedEvent);
                RaiseTap(splitButton!, InputElement.TappedEvent);
                Assert.Empty(outerActivated);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Dynamic_Column_Visibility_Updates_Trailing_Header_Separator_And_Vertical_Gridlines()
        {
            using var themeScope = ThemeScope.Create();

            var col1 = new TreeDataGridTextColumn { Header = "A", Binding = new Binding(nameof(PersonItem.Name)), Width = new GridLength(100) };
            var col2 = new TreeDataGridTextColumn { Header = "B", Binding = new Binding(nameof(PersonItem.Age)), Width = new GridLength(100) };

            var grid = new TreeDataGridControl
            {
                ItemsSource = new[] { new PersonItem("Ada", 30) },
                GridLinesVisibility = TreeDataGridGridLinesVisibility.Vertical,
            };
            grid.ColumnDefinitions.Add(col1);
            grid.ColumnDefinitions.Add(col2);

            var window = new TestWindow(grid, new Size(400, 160));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var header0 = grid.ColumnHeadersPresenter!.GetVisualChildren().OfType<TreeDataGridColumnHeader>().Single(h => h.ColumnIndex == 0);
                var sep0 = header0.GetVisualDescendants().OfType<Rectangle>().Single(r => r.Name == "VerticalSeparator");
                var cell0 = Assert.IsAssignableFrom<TreeDataGridCell>(grid.TryGetRow(0)!.TryGetCell(0));

                Assert.True(sep0.IsVisible);
                Assert.Equal(new Thickness(0, 0, 1, 0), cell0.BorderThickness);

                // Hide trailing column B -> column A is now the last column, so its separator & vertical gridline hide!
                col2.IsVisible = false;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.False(sep0.IsVisible);
                Assert.Equal(new Thickness(0), cell0.BorderThickness);

                // Re-show column B -> column A is non-last again, so its separator & vertical gridline return!
                col2.IsVisible = true;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.True(sep0.IsVisible);
                Assert.Equal(new Thickness(0, 0, 1, 0), cell0.BorderThickness);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void KeyboardNavigation_Activation_Respects_Page_Boundaries_Cancel_And_IgnoreRowActivation()
        {
            using var themeScope = ThemeScope.Create();

            var activated = new List<int>();
            var cancelSelection = false;

            var grid = new TreeDataGridControl
            {
                ItemsSource = new[]
                {
                    new PersonItem("R0", 0),
                    new PersonItem("R1", 1),
                    new PersonItem("R2", 2),
                },
                SelectionMode = TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple,
                RowActivationGestures = TreeDataGridRowActivationGestures.KeyboardNavigation,
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding(nameof(PersonItem.Name)),
                Width = new GridLength(120),
            });
            grid.RowActivated += (_, e) => activated.Add(e.RowIndex);
            grid.SelectionChanging += (_, e) => e.Cancel = cancelSelection;

            var window = new TestWindow(grid, new Size(300, 200));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Select row 0 and press PageUp at top boundary -> must NOT fire RowActivated!
                grid.RowSelection!.SelectedIndex = new IndexPath(0);
                grid.RaiseEvent(new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.PageUp,
                    Source = grid.TryGetRow(0),
                });
                Assert.Empty(activated);

                // Select both row 0 and row 1, cancel SelectionChanging, press Down -> must NOT fire RowActivated!
                grid.RowSelection.Select(new IndexPath(1));
                cancelSelection = true;
                grid.RaiseEvent(new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.Down,
                    Source = grid.TryGetRow(0),
                });
                Assert.Empty(activated);

                // Set IgnoreRowActivation on grid -> Down must NOT fire RowActivated even when selection succeeds!
                cancelSelection = false;
                TreeDataGridControl.SetIgnoreRowActivation(grid, true);
                grid.RaiseEvent(new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = Key.Down,
                    Source = grid.TryGetRow(0),
                });
                Assert.Empty(activated);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void TextCell_Allows_StyleTrigger_To_Override_TextTrimming_Wrapping_And_Alignment()
        {
            using var themeScope = ThemeScope.Create();

            var cell = new TreeDataGridTextCell();
            cell.Classes.Add("wrap-override");
            var factory = new TreeDataGridElementFactory();
            var window = new TestWindow(cell, new Size(200, 60));
            window.Styles.Add(new Style(x => x.OfType<TreeDataGridTextCell>().Class("wrap-override").Template().OfType<TextBlock>().Name("PART_TextBlock"))
            {
                Setters =
                {
                    new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap),
                    new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Right),
                },
            });

            try
            {
                cell.Realize(factory, null, new TextCell<string>("Hello"), 0, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var textBlock = cell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_TextBlock");
                Assert.Equal(TextWrapping.Wrap, textBlock.TextWrapping);
                Assert.Equal(TextAlignment.Right, textBlock.TextAlignment);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void ColumnHeader_Recovers_Default_ToolTip_And_Extracts_Control_Header_AutomationName()
        {
            using var themeScope = ThemeScope.Create();

            var controlHeader = new StackPanel
            {
                Children = { new TextBlock { Text = "Status Column" } },
            };
            var columns = new ColumnList<PersonItem>
            {
                new TextColumn<PersonItem, string>("Name", x => x.Name),
                new TextColumn<PersonItem, int>(controlHeader, x => x.Age),
            };

            var header0 = new TreeDataGridColumnHeader();
            var header1 = new TreeDataGridColumnHeader();
            var window = new TestWindow(new StackPanel { Children = { header0, header1 } }, new Size(300, 80));
            try
            {
                header0.Realize(columns, 0);
                header1.Realize(columns, 1);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // 1. Custom ToolTip overrides default; clearing custom ToolTip and reusing header restores default!
                ToolTip.SetTip(header0, "Custom Tip");
                header0.Unrealize();
                header0.Realize(columns, 0);
                Assert.Equal("Custom Tip", ToolTip.GetTip(header0));

                header0.ClearValue(ToolTip.TipProperty);
                header0.Unrealize();
                header0.Realize(columns, 0);
                Assert.Equal("Name", ToolTip.GetTip(header0));

                // 2. Control header extracts descendant TextBlock text instead of CLR type name!
                var peer = ControlAutomationPeer.CreatePeerForElement(header1);
                Assert.Equal("Status Column", peer.GetName());
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void TemplateCell_IRecyclingDataTemplate_Null_And_Polymorphic_Returns_Do_Not_DoubleBuild_Or_Disable_Recycling()
        {
            using var themeScope = ThemeScope.Create();

            var template = new OptionalPolymorphicRecyclingTemplate();
            var cell = new TreeDataGridTemplateCell();
            var factory = new TreeDataGridElementFactory();
            var window = new TestWindow(cell, new Size(200, 60));
            try
            {
                // Row 0 -> TextBlock
                cell.Realize(factory, null, new TemplateCell(new PersonItem("A", 1), _ => template, null, null), 0, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(1, template.Calls);

                // Row 1 -> null (optional badge) -> must invoke Build ONCE (not double-build!)
                cell.BeginRebind();
                cell.Unrealize();
                cell.Realize(factory, null, new TemplateCell(new PersonItem("NONE", 0), _ => template, null, null), 0, 1);
                cell.EndRebind(true);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(2, template.Calls);

                // Row 2 -> Border (polymorphic subtype) -> Build called once
                cell.BeginRebind();
                cell.Unrealize();
                cell.Realize(factory, null, new TemplateCell(new PersonItem("BORDER", 2), _ => template, null, null), 0, 2);
                cell.EndRebind(true);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(3, template.Calls);
                var border = cell.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PolyBorder");

                // Row 3 -> Border again -> MUST recycle the SAME Border instance (fast path NOT permanently disabled)!
                cell.BeginRebind();
                cell.Unrealize();
                cell.Realize(factory, null, new TemplateCell(new PersonItem("BORDER", 3), _ => template, null, null), 0, 3);
                cell.EndRebind(true);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(4, template.Calls);
                Assert.Equal(1, template.RecycledHits);
                Assert.Same(border, cell.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "PolyBorder"));
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void Live_CellClasses_And_CellTheme_Updates_Propagate_Without_PerCell_Subscriptions()
        {
            using var themeScope = ThemeScope.Create();

            var col = new TextColumn<PersonItem, string>("Name", x => x.Name, new GridLength(120));
            using var source = new FlatTreeDataGridSource<PersonItem>(new[]
            {
                new PersonItem("Ada", 1),
                new PersonItem("Grace", 2),
            })
            {
                Columns = { col },
            };

            var grid = new TreeDataGridControl { Source = source };
            var window = new TestWindow(grid, new Size(300, 140));
            try
            {
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var cell0 = Assert.IsAssignableFrom<TreeDataGridCell>(grid.TryGetRow(0)!.TryGetCell(0));
                var cell1 = Assert.IsAssignableFrom<TreeDataGridCell>(grid.TryGetRow(1)!.TryGetCell(0));
                Assert.DoesNotContain("accent-cell", cell0.Classes);

                col.CellClasses = "accent-cell bold";
                Assert.Contains("accent-cell", cell0.Classes);
                Assert.Contains("bold", cell1.Classes);

                col.CellClasses = null;
                Assert.DoesNotContain("accent-cell", cell0.Classes);
                Assert.DoesNotContain("bold", cell1.Classes);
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

        private sealed class ThemeScope : IDisposable
        {
            private readonly Application _app;
            private readonly FluentTheme _fluent;
            private readonly StyleInclude _tdg;

            private ThemeScope()
            {
                _app = Application.Current!;
                _fluent = new FluentTheme();
                _tdg = new StyleInclude(new Uri("avares://TreeDataGrid.A/"))
                {
                    Source = new Uri("avares://TreeDataGrid.A/Themes/Fluent.axaml"),
                };
                _app.Styles.Add(_fluent);
                _app.Styles.Add(_tdg);
            }

            public static ThemeScope Create() => new();

            public void Dispose()
            {
                _app.Styles.Remove(_tdg);
                _app.Styles.Remove(_fluent);
            }
        }

        private sealed record PersonItem(string Name, int Age);
        private sealed record GroupHeader(string Title);
        private sealed record InnerCategory(string Label);
        private sealed record OuterModel(InnerCategory Category);

        private sealed class InpcNode : INotifyPropertyChanged
        {
            private string _name;
            public InpcNode(string name) => _name = name;
            public string Name
            {
                get => _name;
                set
                {
                    _name = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
                }
            }
            public ObservableCollection<InpcNode> Children { get; } = new();
            public event PropertyChangedEventHandler? PropertyChanged;
        }

        private sealed class ParityDataTemplate : DataTemplate, IDataTemplate
        {
            public ParityDataTemplate()
            {
                DataType = typeof(PersonItem);
                Content = new Func<IServiceProvider, object>(_ => new TemplateResult<Control>(
                    new TextBlock { Name = "EvenOnly", Text = "EVEN" },
                    new NameScope()));
            }

            bool IDataTemplate.Match(object? data) => data is PersonItem p && p.Age % 2 == 0;
        }

        private sealed class OptionalPolymorphicRecyclingTemplate : IRecyclingDataTemplate
        {
            public int Calls { get; private set; }
            public int RecycledHits { get; private set; }

            public Control? Build(object? param) => Build(param, null);

            public Control? Build(object? data, Control? existing)
            {
                ++Calls;
                if (data is not PersonItem p || p.Name == "NONE")
                    return null;

                if (p.Name == "BORDER")
                {
                    if (existing is Border existingBorder)
                    {
                        ++RecycledHits;
                        return existingBorder;
                    }
                    return new Border { Name = "PolyBorder" };
                }

                if (existing is TextBlock existingTb)
                {
                    ++RecycledHits;
                    existingTb.Text = p.Name;
                    return existingTb;
                }

                return new TextBlock { Text = p.Name };
            }

            public bool Match(object? data) => data is PersonItem;
        }
    }
}
