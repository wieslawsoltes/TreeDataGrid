using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class CellRecyclingPerformanceTests
    {
        [AvaloniaFact(Timeout = 10000)]
        public void TemplateCell_FastPath_Updates_Child_DataContext_Directly_Without_Rebuilding_Or_Null_Cascades()
        {
            var buildCount = 0;
            var nullDataContextTransitions = 0;
            var templateCellDataContextTransitions = 0;
            var dataContextTransitions = 0;

            var template = new CountingDataTemplate(() =>
            {
                ++buildCount;
                var tb = new TextBlock();
                tb.Bind(TextBlock.TextProperty, new Binding(nameof(PerfRow.Name)));
                tb.DataContextChanged += (_, _) =>
                {
                    ++dataContextTransitions;
                    if (tb.DataContext is null)
                        ++nullDataContextTransitions;
                    else if (tb.DataContext is TemplateCell)
                        ++templateCellDataContextTransitions;
                };
                return tb;
            });

            var items = Enumerable.Range(0, 500)
                .Select(i => new PerfRow(i, $"Item {i:D4}", $"Cat {i % 10}", i * 1.5))
                .ToList();

            var app = Application.Current!;
            var fluentTheme = new FluentTheme();
            var tdgTheme = new StyleInclude(new Uri("avares://TreeDataGrid.A/"))
            {
                Source = new Uri("avares://TreeDataGrid.A/Themes/Fluent.axaml"),
            };
            app.Styles.Add(fluentTheme);
            app.Styles.Add(tdgTheme);

            TestWindow? window = null;
            try
            {
                using var source = new FlatTreeDataGridSource<PerfRow>(items)
                {
                    Columns =
                    {
                        new TextColumn<PerfRow, string>("Name", x => x.Name, new GridLength(140)),
                        new TemplateColumn<PerfRow>("Badge", template, width: new GridLength(160)),
                    },
                };

                var grid = new TreeDataGridControl
                {
                    Source = source,
                };

                window = new TestWindow(grid, new Size(400, 180));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var initialBuilds = buildCount;
                Assert.True(initialBuilds > 0);
                Assert.Equal(0, templateCellDataContextTransitions);

                // Initial visible cells (before any scrolling) must already bind against row models,
                // never inheriting TemplateCell after ContentPresenter.UpdateChild().
                foreach (var row in grid.RowsPresenter!.GetRealizedElements().OfType<TreeDataGridRow>())
                {
                    if (row.RowIndex < 0)
                        continue;

                    var expected = items[row.RowIndex];
                    var templateCell = Assert.IsType<TreeDataGridTemplateCell>(row.TryGetCell(1));
                    var presenter = templateCell.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_ContentPresenter");
                    var childText = Assert.IsType<TextBlock>(presenter.Child);
                    Assert.Same(expected, presenter.Content);
                    Assert.Same(expected, presenter.DataContext);
                    Assert.Same(expected, childText.DataContext);
                    Assert.Equal(expected.Name, childText.Text);
                }

                nullDataContextTransitions = 0;
                dataContextTransitions = 0;

                var scroll = Assert.IsType<ScrollViewer>(grid.Scroll);
                for (var step = 1; step <= 20; ++step)
                {
                    scroll.Offset = new Vector(0, step * 50);
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                }

                // Scrolling through recycled rows must NOT rebuild template controls or fire intermediate null/TemplateCell cascades.
                Assert.True(buildCount <= initialBuilds + 4, $"Unexpected template rebuilds: initial={initialBuilds}, final={buildCount}");
                Assert.Equal(0, nullDataContextTransitions);
                Assert.Equal(0, templateCellDataContextTransitions);
                Assert.True(dataContextTransitions > 0);

                // Verify visible recycled cells reflect their exact current row models.
                foreach (var row in grid.RowsPresenter!.GetRealizedElements().OfType<TreeDataGridRow>())
                {
                    if (row.RowIndex < 0)
                        continue;

                    var expected = items[row.RowIndex];
                    var textCell = Assert.IsType<TreeDataGridTextCell>(row.TryGetCell(0));
                    var textBlock = textCell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PART_TextBlock");
                    Assert.Equal(expected.Name, textBlock.Text);

                    var templateCell = Assert.IsType<TreeDataGridTemplateCell>(row.TryGetCell(1));
                    Assert.Same(expected, templateCell.Content);
                    var presenter = templateCell.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_ContentPresenter");
                    var childText = Assert.IsType<TextBlock>(presenter.Child);
                    Assert.Same(expected, presenter.Content);
                    Assert.Same(expected, presenter.DataContext);
                    Assert.Same(expected, childText.DataContext);
                    Assert.Equal(expected.Name, childText.Text);
                    // ContentPresenter.Content must track the current row model, NOT pin an earlier row model (items[0]).
                    Assert.NotSame(items[0], presenter.Content);
                }
            }
            finally
            {
                window?.Close();
                app.Styles.Remove(tdgTheme);
                app.Styles.Remove(fluentTheme);
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void TemplateCell_Dynamic_Template_Switch_Control_Content_And_Editing_Still_Work_With_FastPath()
        {
            var app = Application.Current!;
            var fluentTheme = new FluentTheme();
            var tdgTheme = new StyleInclude(new Uri("avares://TreeDataGrid.A/"))
            {
                Source = new Uri("avares://TreeDataGrid.A/Themes/Fluent.axaml"),
            };
            app.Styles.Add(fluentTheme);
            app.Styles.Add(tdgTheme);

            TestWindow? window = null;
            try
            {
                var templateA = new FuncDataTemplate<PerfRow>((row, _) => new TextBlock { Name = "ViewA", Text = row?.Name ?? "" });
                var templateB = new FuncDataTemplate<PerfRow>((row, _) => new Border { Name = "ViewB", Child = new TextBlock { Text = row?.Category ?? "" } });
                var editTemplate = new FuncDataTemplate<PerfRow>((row, _) => new TextBox { Name = "EditBox", Text = row?.Name ?? "" });

                var item1 = new PerfRow(1, "Alpha", "CatA", 10);
                var item2 = new PerfRow(2, "Beta", "CatB", 20);
                var model1 = new TemplateCell(item1, _ => templateA, _ => editTemplate, null);
                var model2 = new TemplateCell(item2, _ => templateB, _ => editTemplate, null);
                var controlModel = new TemplateCell(new Button { Name = "RawControl", Content = "Click" }, _ => null!, null, null);

                var cell = new TreeDataGridTemplateCell();
                var factory = new TreeDataGridElementFactory();
                var host = new StackPanel { Children = { cell } };
                window = new TestWindow(host, new Size(300, 120));

                cell.Realize(factory, null, model1, 0, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Single(cell.GetVisualDescendants().OfType<TextBlock>(), t => t.Name == "ViewA");

                // Enter edit mode -> PART_EditingContentPresenter activates EditBox.
                cell.BeginEdit();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Single(cell.GetVisualDescendants().OfType<TextBox>(), t => t.Name == "EditBox");

                cell.EndEdit();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Switch to different template B -> falls back cleanly and builds ViewB.
                cell.BeginRebind();
                cell.Unrealize();
                cell.Realize(factory, null, model2, 0, 1);
                cell.EndRebind(true);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Single(cell.GetVisualDescendants().OfType<Border>(), b => b.Name == "ViewB");

                // Switch to Control-typed content -> renders raw Button directly.
                cell.BeginRebind();
                cell.Unrealize();
                cell.Realize(factory, null, controlModel, 0, 2);
                cell.EndRebind(true);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Single(cell.GetVisualDescendants().OfType<Button>(), b => b.Name == "RawControl");
            }
            finally
            {
                window?.Close();
                app.Styles.Remove(tdgTheme);
                app.Styles.Remove(fluentTheme);
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void HighDensity_5000_Row_Mixed_Scrolling_Maintains_Accurate_Recycled_Values()
        {
            var items = Enumerable.Range(0, 5000)
                .Select(i => new PerfRow(i, $"Row {i:D4}", $"Group {i % 25}", i * 2.5))
                .ToList();

            var app = Application.Current!;
            var fluentTheme = new FluentTheme();
            var tdgTheme = new StyleInclude(new Uri("avares://TreeDataGrid.A/"))
            {
                Source = new Uri("avares://TreeDataGrid.A/Themes/Fluent.axaml"),
            };
            app.Styles.Add(fluentTheme);
            app.Styles.Add(tdgTheme);

            TestWindow? window = null;
            try
            {
                using var source = new FlatTreeDataGridSource<PerfRow>(items)
                {
                    Columns =
                    {
                        new RowNumberColumn<PerfRow>("#", new GridLength(60)),
                        new TextColumn<PerfRow, string>("Name", x => x.Name, new GridLength(140)),
                        new TextColumn<PerfRow, string>("Group", x => x.Category, new GridLength(120)),
                        new TemplateColumn<PerfRow>(
                            "Metric",
                            new FuncDataTemplate<PerfRow>((_, _) =>
                            {
                                var tb = new TextBlock();
                                tb.Bind(TextBlock.TextProperty, new Binding(nameof(PerfRow.Score)));
                                return tb;
                            }),
                            width: new GridLength(100)),
                    },
                };

                var grid = new TreeDataGridControl { Source = source };
                window = new TestWindow(grid, new Size(500, 260));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var scroll = Assert.IsType<ScrollViewer>(grid.Scroll);
                for (var step = 1; step <= 10; ++step)
                {
                    scroll.Offset = new Vector(0, step * 5000);
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                }

                // Scroll to near bottom and confirm last realized rows match exact items.
                var lastRow = Assert.IsType<TreeDataGridRow>(grid.ScrollIntoView(4999));
                Assert.Equal(4999, lastRow.RowIndex);
                Assert.Equal("5000", Assert.IsType<TreeDataGridTextCell>(lastRow.TryGetCell(0)).Value);
                Assert.Equal("Row 4999", Assert.IsType<TreeDataGridTextCell>(lastRow.TryGetCell(1)).Value);
            }
            finally
            {
                window?.Close();
                app.Styles.Remove(tdgTheme);
                app.Styles.Remove(fluentTheme);
            }
        }

        [AvaloniaFact(Timeout = 10000)]
        public void TemplateCell_Preserves_NonRecycling_FuncDataTemplate_Custom_IRecycling_And_ValuePredicate_Semantics()
        {
            var app = Application.Current!;
            var fluentTheme = new FluentTheme();
            var tdgTheme = new StyleInclude(new Uri("avares://TreeDataGrid.A/"))
            {
                Source = new Uri("avares://TreeDataGrid.A/Themes/Fluent.axaml"),
            };
            app.Styles.Add(fluentTheme);
            app.Styles.Add(tdgTheme);

            TestWindow? window = null;
            try
            {
                // 1. Non-recycling FuncDataTemplate (default supportsRecycling: false) capturing row.Name directly.
                var nonRecyclingTemplate = new FuncDataTemplate<PerfRow>((row, _) => new TextBlock { Text = $"NR:{row?.Name}" });

                // 2. Custom IRecyclingDataTemplate imperatively updating existing control.
                var imperativeTemplate = new ImperativeRecyclingTemplate();

                // 3. Value-dependent Match(data) predicate.
                var evenOnlyTemplate = new FuncDataTemplate<PerfRow>(
                    row => row is not null && row.Id % 2 == 0,
                    (row, _) => new TextBlock { Text = $"EVEN:{row?.Id}" },
                    supportsRecycling: true);

                var item0 = new PerfRow(0, "Zero", "A", 0);
                var item1 = new PerfRow(1, "One", "B", 1);
                var item2 = new PerfRow(2, "Two", "C", 2);

                var factory = new TreeDataGridElementFactory();
                var cell1 = new TreeDataGridTemplateCell();
                var cell2 = new TreeDataGridTemplateCell();
                var cell3 = new TreeDataGridTemplateCell();
                var host = new StackPanel { Children = { cell1, cell2, cell3 } };
                window = new TestWindow(host, new Size(400, 150));

                cell1.Realize(factory, null, new TemplateCell(item0, _ => nonRecyclingTemplate, null, null), 0, 0);
                cell2.Realize(factory, null, new TemplateCell(item0, _ => imperativeTemplate, null, null), 1, 0);
                cell3.Realize(factory, null, new TemplateCell(item0, _ => evenOnlyTemplate, null, null), 2, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal("NR:Zero", cell1.GetVisualDescendants().OfType<TextBlock>().Single().Text);
                Assert.Equal("IMP:Zero", cell2.GetVisualDescendants().OfType<TextBlock>().Single().Text);
                Assert.Equal("EVEN:0", cell3.GetVisualDescendants().OfType<TextBlock>().Single().Text);

                // Rebind all three cells to item1 (Id = 1, odd).
                void Rebind(TreeDataGridTemplateCell c, TemplateCell m, int col)
                {
                    c.BeginRebind();
                    c.Unrealize();
                    c.Realize(factory, null, m, col, 1);
                    c.EndRebind(true);
                }

                Rebind(cell1, new TemplateCell(item1, _ => nonRecyclingTemplate, null, null), 0);
                Rebind(cell2, new TemplateCell(item1, _ => imperativeTemplate, null, null), 1);
                Rebind(cell3, new TemplateCell(item1, _ => evenOnlyTemplate, null, null), 2);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Equal("NR:One", cell1.GetVisualDescendants().OfType<TextBlock>().Single().Text);
                Assert.Equal("IMP:One", cell2.GetVisualDescendants().OfType<TextBlock>().Single().Text);
                Assert.Equal(1, imperativeTemplate.BuildCount);
                Assert.DoesNotContain("EVEN:", cell3.GetVisualDescendants().OfType<TextBlock>().Single().Text);

                // Rebind cell1 again to item2 to verify subsequent non-recycling rebuilds stay fresh too.
                Rebind(cell1, new TemplateCell(item2, _ => nonRecyclingTemplate, null, null), 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.Equal("NR:Two", cell1.GetVisualDescendants().OfType<TextBlock>().Single().Text);
            }
            finally
            {
                window?.Close();
                app.Styles.Remove(tdgTheme);
                app.Styles.Remove(fluentTheme);
            }
        }

        private sealed class ImperativeRecyclingTemplate : IRecyclingDataTemplate
        {
            public int BuildCount { get; private set; }
            public Control Build(object? param) => Build(param, null);
            public Control Build(object? data, Control? existing)
            {
                var tb = existing as TextBlock;
                if (tb is null)
                {
                    ++BuildCount;
                    tb = new TextBlock();
                }
                tb.Text = $"IMP:{(data as PerfRow)?.Name}";
                return tb;
            }
            public bool Match(object? data) => data is PerfRow;
        }

        private sealed class CountingDataTemplate : IRecyclingDataTemplate
        {
            private readonly Func<Control> _factory;
            public CountingDataTemplate(Func<Control> factory) => _factory = factory;
            public Control Build(object? param) => _factory();
            public Control Build(object? data, Control? existing) => existing ?? _factory();
            public bool Match(object? data) => data is PerfRow;
        }

        private sealed record PerfRow(int Id, string Name, string Category, double Score);
    }
}
