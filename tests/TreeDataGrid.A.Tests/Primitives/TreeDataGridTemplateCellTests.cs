using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests.Primitives
{
    public class TreeDataGridTemplateCellTests
    {
        [AvaloniaFact]
        public void Recycled_Cell_Uses_New_Columns_Template_When_Realized_While_Detached()
        {
            var firstTemplate = new FuncDataTemplate<object>((_, _) => new TextBlock());
            var secondTemplate = new FuncDataTemplate<object>((_, _) => new Border());
            var firstEditingTemplate = new FuncDataTemplate<object>((_, _) => new TextBox());
            var secondEditingTemplate = new FuncDataTemplate<object>((_, _) => new CheckBox());
            var firstModel = new TemplateCell(
                new object(),
                _ => firstTemplate,
                _ => firstEditingTemplate,
                null);
            var secondModel = new TemplateCell(
                new object(),
                _ => secondTemplate,
                _ => secondEditingTemplate,
                null);
            var factory = new TreeDataGridElementFactory();
            var cell = new TreeDataGridTemplateCell();
            var panel = new StackPanel();
            var window = new Window { Content = panel };

            try
            {
                cell.Realize(factory, null, firstModel, 0, 0);
                panel.Children.Add(cell);
                window.Show();

                Assert.IsType<TextBlock>(cell.ContentTemplate!.Build(firstModel.Value));
                Assert.IsType<TextBox>(cell.EditingTemplate!.Build(firstModel.Value));

                panel.Children.Remove(cell);
                cell.Unrealize();

                Assert.Null(cell.Content);

                cell.Realize(factory, null, secondModel, 3, 0);
                panel.Children.Add(cell);

                Assert.IsType<Border>(cell.ContentTemplate!.Build(secondModel.Value));
                Assert.IsType<CheckBox>(cell.EditingTemplate!.Build(secondModel.Value));
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact]
        public void Retained_Unrealized_Cell_Keeps_Its_Templated_Control_Parented()
        {
            var template = new TrackingDataTemplate();
            var firstModel = new TemplateCell(new object(), _ => template, null, null);
            var secondModel = new TemplateCell(new object(), _ => template, null, null);
            var factory = new TreeDataGridElementFactory();
            var cell = new TreeDataGridTemplateCell
            {
                Template = TestTemplates.TreeDataGridTemplateCellTemplate(),
            };
            var panel = new StackPanel { Children = { cell } };
            var window = new TestWindow(panel);

            try
            {
                cell.Realize(factory, null, firstModel, 0, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var content = Assert.IsType<TrackingControl>(
                    cell.GetVisualDescendants().Single(x => x is TrackingControl));
                var logicalParent = content.Parent;
                var visualParent = content.GetVisualParent();
                var logicalAttaches = 0;
                var logicalDetaches = 0;
                var visualAttaches = 0;
                var visualDetaches = 0;

                content.AttachedToLogicalTree += (_, _) => ++logicalAttaches;
                content.DetachedFromLogicalTree += (_, _) => ++logicalDetaches;
                content.AttachedToVisualTree += (_, _) => ++visualAttaches;
                content.DetachedFromVisualTree += (_, _) => ++visualDetaches;

                // TreeDataGridPresenterBase retains recyclable controls by hiding them while
                // leaving their logical and visual parents intact.
                cell.Unrealize();
                cell.IsVisible = false;
                Dispatcher.UIThread.RunJobs();

                Assert.Same(firstModel.Value, cell.Content);
                Assert.Same(logicalParent, content.Parent);
                Assert.Same(visualParent, content.GetVisualParent());
                Assert.Same(content, cell.GetVisualDescendants().Single(x => x is TrackingControl));

                cell.FinalizeUnrealize();

                Assert.Null(cell.Content);
                Assert.Same(logicalParent, content.Parent);
                Assert.Same(visualParent, content.GetVisualParent());
                Assert.Same(content, cell.GetVisualDescendants().Single(x => x is TrackingControl));

                cell.IsVisible = true;
                cell.Realize(factory, null, secondModel, 0, 1);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Same(content, cell.GetVisualDescendants().Single(x => x is TrackingControl));
                Assert.Equal(1, content.ApplyTemplateCount);
                Assert.Equal(0, logicalAttaches);
                Assert.Equal(0, logicalDetaches);
                Assert.Equal(0, visualAttaches);
                Assert.Equal(0, visualDetaches);

                cell.Unrealize();
                cell.IsVisible = false;
                panel.Children.Remove(cell);

                Assert.Null(cell.Content);
            }
            finally
            {
                window.Close();
            }
        }

        [AvaloniaFact]
        public void Managed_Presenter_Initial_Layout_UpdateChild_And_Reattach_Preserve_Row_DataContext_For_Xaml_DataTemplate()
        {
            var xamlTemplate = new DataTemplate
            {
                DataType = typeof(TemplateRow),
                Content = new Func<IServiceProvider, object>(_ =>
                {
                    var label = new TextBlock { Name = "ItemLabel" };
                    label.Bind(TextBlock.TextProperty, new Binding(nameof(TemplateRow.Name)));
                    var panel = new StackPanel
                    {
                        Orientation = Avalonia.Layout.Orientation.Horizontal,
                        Children = { label },
                    };
                    return new TemplateResult<Control>(panel, new NameScope());
                }),
            };

            var recyclingBuilds = 0;
            var templateCellSeenCount = 0;
            var recyclingTemplate = new FuncDataTemplate<TemplateRow>(
                (_, _) =>
                {
                    ++recyclingBuilds;
                    var tb = new TextBlock { Name = "RecycledLabel" };
                    tb.Bind(TextBlock.TextProperty, new Binding(nameof(TemplateRow.Name)));
                    tb.DataContextChanged += (_, _) =>
                    {
                        if (tb.DataContext is TemplateCell)
                            ++templateCellSeenCount;
                    };
                    return tb;
                },
                supportsRecycling: true);

            var items = Enumerable.Range(0, 12)
                .Select(i => new TemplateRow($"Row {i}", new NestedDetails($"Tag {i}")))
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
                using var source = new FlatTreeDataGridSource<TemplateRow>(items)
                {
                    Columns =
                    {
                        new TemplateColumn<TemplateRow>("XAML", xamlTemplate, width: new GridLength(160)),
                        new TemplateColumn<TemplateRow>("Recycled", recyclingTemplate, width: new GridLength(160)),
                    },
                };

                var grid = new TreeDataGridControl { Source = source };
                var host = new ContentControl { Content = grid };
                window = new TestWindow(host, new Size(420, 260));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                void AssertVisibleRowsBound()
                {
                    var rows = grid.RowsPresenter!.GetRealizedElements()
                        .OfType<TreeDataGridRow>()
                        .Where(r => r.RowIndex >= 0)
                        .ToList();
                    Assert.NotEmpty(rows);

                    foreach (var row in rows)
                    {
                        var expected = items[row.RowIndex];

                        var xamlCell = Assert.IsType<TreeDataGridTemplateCell>(row.TryGetCell(0));
                        var xamlPresenter = xamlCell.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_ContentPresenter");
                        Assert.Same(expected, xamlPresenter.Content);
                        Assert.Same(expected, xamlPresenter.DataContext);
                        var xamlLabel = xamlCell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "ItemLabel");
                        Assert.Same(expected, xamlLabel.DataContext);
                        Assert.Equal(expected.Name, xamlLabel.Text);

                        var recCell = Assert.IsType<TreeDataGridTemplateCell>(row.TryGetCell(1));
                        var recPresenter = recCell.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_ContentPresenter");
                        Assert.Same(expected, recPresenter.Content);
                        Assert.Same(expected, recPresenter.DataContext);
                        var recLabel = recCell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "RecycledLabel");
                        Assert.Same(expected, recLabel.DataContext);
                        Assert.Equal(expected.Name, recLabel.Text);
                    }
                }

                // 1. Initial layout (zero scrolling) must bind directly to each row item.
                AssertVisibleRowsBound();
                Assert.Equal(0, templateCellSeenCount);

                var buildsAfterInitial = recyclingBuilds;

                // 2. Explicit ContentPresenter.UpdateChild() must NOT clear DataContext back to TemplateCell.
                foreach (var presenter in grid.GetVisualDescendants().OfType<ContentPresenter>().Where(p => p.Name == "PART_ContentPresenter"))
                    presenter.UpdateChild();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                AssertVisibleRowsBound();
                Assert.Equal(0, templateCellSeenCount);
                Assert.Equal(buildsAfterInitial, recyclingBuilds);

                // 3. Detaching and re-attaching the grid (e.g., TabControl switch) must preserve DataContext without rebuilding.
                host.Content = null;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                host.Content = grid;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                AssertVisibleRowsBound();
                Assert.Equal(0, templateCellSeenCount);
                Assert.Equal(buildsAfterInitial, recyclingBuilds);
            }
            finally
            {
                window?.Close();
                app.Styles.Remove(tdgTheme);
                app.Styles.Remove(fluentTheme);
            }
        }

        [AvaloniaFact]
        public void Managed_Presenter_Preserves_Template_Root_Own_DataContext_Binding()
        {
            var xamlTemplate = new DataTemplate
            {
                DataType = typeof(TemplateRow),
                Content = new Func<IServiceProvider, object>(_ =>
                {
                    var text = new TextBlock { Name = "DetailText" };
                    text.Bind(TextBlock.TextProperty, new Binding(nameof(NestedDetails.Tag)));
                    var border = new Border { Name = "RootBorder", Child = text };
                    border.Bind(StyledElement.DataContextProperty, new Binding(nameof(TemplateRow.Details)));
                    return new TemplateResult<Control>(border, new NameScope());
                }),
            };

            var items = Enumerable.Range(0, 60)
                .Select(i => new TemplateRow($"Row {i}", new NestedDetails($"Detail-{i:D3}")))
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
                using var source = new FlatTreeDataGridSource<TemplateRow>(items)
                {
                    Columns =
                    {
                        new TemplateColumn<TemplateRow>("Details", xamlTemplate, width: new GridLength(180)),
                    },
                };

                var grid = new TreeDataGridControl { Source = source };
                window = new TestWindow(grid, new Size(260, 160));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                void AssertDetailsBound()
                {
                    var rows = grid.RowsPresenter!.GetRealizedElements()
                        .OfType<TreeDataGridRow>()
                        .Where(r => r.RowIndex >= 0)
                        .ToList();
                    Assert.NotEmpty(rows);

                    foreach (var row in rows)
                    {
                        var expected = items[row.RowIndex];
                        var cell = Assert.IsType<TreeDataGridTemplateCell>(row.TryGetCell(0));
                        var border = cell.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "RootBorder");
                        var text = cell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "DetailText");
                        Assert.Same(expected.Details, border.DataContext);
                        Assert.Equal(expected.Details.Tag, text.Text);
                    }
                }

                AssertDetailsBound();

                var scroll = Assert.IsType<ScrollViewer>(grid.Scroll);
                scroll.Offset = new Vector(0, 400);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                AssertDetailsBound();

                foreach (var presenter in grid.GetVisualDescendants().OfType<ContentPresenter>().Where(p => p.Name == "PART_ContentPresenter"))
                    presenter.UpdateChild();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                AssertDetailsBound();
            }
            finally
            {
                window?.Close();
                app.Styles.Remove(tdgTheme);
                app.Styles.Remove(fluentTheme);
            }
        }

        [AvaloniaFact]
        public void Managed_Presenter_Edit_RoundTrip_Preserves_Display_DataContext()
        {
            var displayTemplate = new DataTemplate
            {
                DataType = typeof(TemplateRow),
                Content = new Func<IServiceProvider, object>(_ =>
                {
                    var tb = new TextBlock { Name = "DisplayText" };
                    tb.Bind(TextBlock.TextProperty, new Binding(nameof(TemplateRow.Name)));
                    return new TemplateResult<Control>(tb, new NameScope());
                }),
            };
            var editingTemplate = new DataTemplate
            {
                DataType = typeof(TemplateRow),
                Content = new Func<IServiceProvider, object>(_ =>
                {
                    var tb = new TextBox { Name = "EditText" };
                    tb.Bind(TextBox.TextProperty, new Binding(nameof(TemplateRow.Name)));
                    return new TemplateResult<Control>(tb, new NameScope());
                }),
            };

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
                var row = new TemplateRow("Alpha", new NestedDetails("D1"));
                var model = new TemplateCell(row, _ => displayTemplate, _ => editingTemplate, null);
                var cell = new TreeDataGridTemplateCell();
                var factory = new TreeDataGridElementFactory();
                var panel = new StackPanel { Children = { cell } };
                window = new TestWindow(panel, new Size(300, 120));

                cell.Realize(factory, null, model, 0, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var display = cell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "DisplayText");
                Assert.Same(row, display.DataContext);
                Assert.Equal("Alpha", display.Text);

                cell.BeginEdit();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var editor = cell.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "EditText");
                Assert.Same(row, editor.DataContext);
                Assert.Equal("Alpha", editor.Text);

                cell.EndEdit();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var presenter = cell.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_ContentPresenter");
                var restored = cell.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "DisplayText");
                Assert.Same(row, presenter.Content);
                Assert.Same(row, presenter.DataContext);
                Assert.Same(row, restored.DataContext);
                Assert.Equal("Alpha", restored.Text);

                presenter.UpdateChild();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Same(row, presenter.DataContext);
                Assert.Same(row, restored.DataContext);
                Assert.Equal("Alpha", restored.Text);
            }
            finally
            {
                window?.Close();
                app.Styles.Remove(tdgTheme);
                app.Styles.Remove(fluentTheme);
            }
        }

        [AvaloniaFact]
        public void Retained_Unrealized_Managed_Cell_Releases_Model_While_Keeping_Child_Parented()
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
                var template = new TrackingDataTemplate();
                var firstItem = new TemplateRow("First", new NestedDetails("D1"));
                var secondItem = new TemplateRow("Second", new NestedDetails("D2"));
                var firstModel = new TemplateCell(firstItem, _ => template, null, null);
                var secondModel = new TemplateCell(secondItem, _ => template, null, null);
                var factory = new TreeDataGridElementFactory();
                var cell = new TreeDataGridTemplateCell();
                var panel = new StackPanel { Children = { cell } };
                window = new TestWindow(panel, new Size(300, 120));

                cell.Realize(factory, null, firstModel, 0, 0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                var presenter = cell.GetVisualDescendants().OfType<ContentPresenter>().Single(p => p.Name == "PART_ContentPresenter");
                var content = Assert.IsType<TrackingControl>(presenter.Child);
                Assert.Same(firstItem, presenter.Content);
                Assert.Same(firstItem, presenter.DataContext);
                Assert.Same(firstItem, content.DataContext);

                var logicalAttaches = 0;
                var logicalDetaches = 0;
                var visualAttaches = 0;
                var visualDetaches = 0;
                content.AttachedToLogicalTree += (_, _) => ++logicalAttaches;
                content.DetachedFromLogicalTree += (_, _) => ++logicalDetaches;
                content.AttachedToVisualTree += (_, _) => ++visualAttaches;
                content.DetachedFromVisualTree += (_, _) => ++visualDetaches;

                cell.Unrealize();
                cell.IsVisible = false;
                cell.FinalizeUnrealize();
                Dispatcher.UIThread.RunJobs();

                Assert.Null(cell.Content);
                Assert.Null(presenter.Content);
                Assert.Null(presenter.DataContext);
                Assert.Same(content, presenter.Child);
                Assert.Equal(0, logicalDetaches);
                Assert.Equal(0, visualDetaches);

                cell.IsVisible = true;
                cell.Realize(factory, null, secondModel, 0, 1);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.Same(content, presenter.Child);
                Assert.Same(secondItem, presenter.Content);
                Assert.Same(secondItem, presenter.DataContext);
                Assert.Same(secondItem, content.DataContext);
                Assert.Equal(1, content.ApplyTemplateCount);
                Assert.Equal(0, logicalAttaches);
                Assert.Equal(0, logicalDetaches);
                Assert.Equal(0, visualAttaches);
                Assert.Equal(0, visualDetaches);
            }
            finally
            {
                window?.Close();
                app.Styles.Remove(tdgTheme);
                app.Styles.Remove(fluentTheme);
            }
        }

        private sealed record NestedDetails(string Tag);

        private sealed record TemplateRow(string Name, NestedDetails Details);

        private sealed class TrackingDataTemplate : IRecyclingDataTemplate
        {
            public Control? Build(object? data) => Build(data, null);

            public Control? Build(object? data, Control? existing) =>
                existing ?? new TrackingControl();

            public bool Match(object? data) => true;
        }

        private sealed class TrackingControl : TemplatedControl
        {
            public TrackingControl()
            {
                Template = new FuncControlTemplate<TrackingControl>((_, _) => new Border());
            }

            public int ApplyTemplateCount { get; private set; }

            protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
            {
                ++ApplyTemplateCount;
                base.OnApplyTemplate(e);
            }
        }
    }
}
