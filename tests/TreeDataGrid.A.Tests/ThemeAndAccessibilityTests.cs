using System;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class ThemeAndAccessibilityTests
    {
        private static readonly string[] RequiredTokens =
        {
            "TreeDataGridGridLinesBrush",
            "TreeDataGridHorizontalGridLinesBrush",
            "TreeDataGridVerticalGridLinesBrush",
            "TreeDataGridHeaderForegroundBrush",
            "TreeDataGridHeaderSeparatorBrush",
            "TreeDataGridHeaderBackgroundPointerOverBrush",
            "TreeDataGridHeaderBackgroundPressedBrush",
            "TreeDataGridHeaderBorderBrushPointerOverBrush",
            "TreeDataGridHeaderBorderBrushPressedBrush",
            "TreeDataGridHeaderForegroundPointerOverBrush",
            "TreeDataGridHeaderForegroundPressedBrush",
            "TreeDataGridRowBackgroundBrush",
            "TreeDataGridRowAlternateBackgroundBrush",
            "TreeDataGridRowBackgroundPointerOverBrush",
            "TreeDataGridRowBackgroundSelectedBrush",
            "TreeDataGridRowBackgroundSelectedPointerOverBrush",
            "TreeDataGridSelectedCellBackgroundBrush",
        };

        [AvaloniaTheory(Timeout = 10000)]
        [InlineData("avares://TreeDataGrid.A/Themes/Generic.axaml", false)]
        [InlineData("avares://TreeDataGrid.A/Themes/Generic.axaml", true)]
        [InlineData("avares://TreeDataGrid.A/Themes/Fluent.axaml", false)]
        [InlineData("avares://TreeDataGrid.A/Themes/Fluent.axaml", true)]
        public void Generic_And_Fluent_Themes_Resolve_All_Light_And_Dark_Tokens(string themeUri, bool dark)
        {
            var variant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
            var app = Application.Current!;
            var fluentTheme = new FluentTheme();
            var tdgTheme = new StyleInclude(new Uri("avares://TreeDataGrid.A/")) { Source = new Uri(themeUri) };
            app.Styles.Add(fluentTheme);
            app.Styles.Add(tdgTheme);

            TestWindow? window = null;
            try
            {
                var grid = new TreeDataGridControl();
                window = new TestWindow(grid, new Size(500, 300))
                {
                    RequestedThemeVariant = variant,
                };
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                foreach (var key in RequiredTokens)
                {
                    Assert.True(
                        grid.TryFindResource(key, variant, out var value),
                        $"Missing token '{key}' in {themeUri} ({variant}).");
                    Assert.IsAssignableFrom<IBrush>(value);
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
        public void Generic_Theme_Applies_Clipping_FullWidth_Header_Separator_Trailing_Divider_Gridlines_AlternatingRows_And_Accessibility()
        {
            var items = new[]
            {
                new RowModel("Alpha", 10),
                new RowModel("Bravo", 20),
                new RowModel("Charlie", 30),
                new RowModel("Delta", 40),
            };

            var grid = new TreeDataGridControl
            {
                ItemsSource = items,
                AreAlternatingRowsEnabled = true,
                GridLinesVisibility = TreeDataGridGridLinesVisibility.All,
                CornerRadius = new CornerRadius(6),
            };
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Name",
                Binding = new Binding("Name"),
                Width = new GridLength(120),
            });
            grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
            {
                Header = "Score",
                Binding = new Binding("Score"),
                Width = new GridLength(100),
            });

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
                window = new TestWindow(grid, new Size(600, 300))
                {
                    RequestedThemeVariant = ThemeVariant.Light,
                };
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                // Root DockPanel clips content to rounded CornerRadius.
                var rootDock = grid.GetVisualDescendants().OfType<DockPanel>().First();
                Assert.True(rootDock.ClipToBounds);

                // Full-width header bottom separator spans the entire grid width even though columns sum to 220px < 600px.
                var headerBorder = grid.GetVisualDescendants()
                    .OfType<Border>()
                    .Single(b => b.Name == "ColumnHeadersPresenterBorder");
                Assert.True(headerBorder.Bounds.Width >= 590, $"Expected full-width header separator, got {headerBorder.Bounds.Width}");
                Assert.Equal(new Thickness(0, 0, 0, 1), headerBorder.BorderThickness);

                // Trailing column header hides its vertical divider; non-trailing keeps it visible.
                var headers = grid.ColumnHeadersPresenter!
                    .GetVisualChildren()
                    .OfType<TreeDataGridColumnHeader>()
                    .OrderBy(h => h.ColumnIndex)
                    .ToList();
                Assert.Equal(2, headers.Count);

                var firstSeparator = headers[0].GetVisualDescendants().OfType<Rectangle>().Single(r => r.Name == "VerticalSeparator");
                var lastSeparator = headers[1].GetVisualDescendants().OfType<Rectangle>().Single(r => r.Name == "VerticalSeparator");
                Assert.True(firstSeparator.IsVisible);
                Assert.False(lastSeparator.IsVisible);

                // String header default ToolTip, AutomationPeer Name, SortIcon visibility, and SortDirection HelpText.
                Assert.Equal("Name", ToolTip.GetTip(headers[0]));
                var sortIcon = headers[0].GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().Single(p => p.Name == "SortIcon");
                Assert.False(sortIcon.IsVisible);
                var peer = ControlAutomationPeer.CreatePeerForElement(headers[0]);
                Assert.Equal("Name", peer.GetName());
                Assert.Equal(string.Empty, peer.GetHelpText());

                Assert.True(grid.Source!.SortBy(grid.Columns![0], ListSortDirection.Ascending));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.True(sortIcon.IsVisible);
                Assert.Equal("Sorted ascending", peer.GetHelpText());

                Assert.True(grid.Source.SortBy(grid.Columns[0], ListSortDirection.Descending));
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.True(sortIcon.IsVisible);
                Assert.Equal("Sorted descending", peer.GetHelpText());

                grid.ClearSort();
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.False(sortIcon.IsVisible);

                // Alternating rows (:even / :odd) and Horizontal + Vertical gridlines.
                var row0 = grid.TryGetRow(0)!;
                var row1 = grid.TryGetRow(1)!;
                Assert.Contains(":even", row0.Classes);
                Assert.Contains(":odd", row1.Classes);
                Assert.Equal(new Thickness(0, 0, 0, 1), row0.BorderThickness);
                Assert.NotEqual(row0.Background, row1.Background);

                var cell0 = Assert.IsAssignableFrom<TreeDataGridCell>(row0.TryGetCell(0));
                var cell1 = Assert.IsAssignableFrom<TreeDataGridCell>(row0.TryGetCell(1));
                Assert.Equal(new Thickness(0, 0, 1, 0), cell0.BorderThickness);
                Assert.Equal(new Thickness(0), cell1.BorderThickness);

                // ShowSelectionHighlight=False suppresses visual highlight while preserving selection.
                grid.RowSelection!.SelectedIndex = grid.Rows!.RowIndexToModelIndex(0);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                Assert.True(row0.IsSelected);
                var row0Border = row0.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "RowBorder");
                var selectedBrush = row0Border.Background;
                Assert.NotNull(selectedBrush);
                Assert.NotEqual(row0.Background, selectedBrush);

                // ShowSelectionHighlight=False suppresses visual highlight while preserving selection and custom row Background.
                var customBg = Brushes.Orange;
                row0.Background = customBg;
                grid.ShowSelectionHighlight = false;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();

                Assert.True(row0.IsSelected);
                Assert.Same(customBg, row0Border.Background);
            }
            finally
            {
                window?.Close();
                app.Styles.Remove(tdgTheme);
                app.Styles.Remove(fluentTheme);
            }
        }

        private sealed record RowModel(string Name, int Score);
    }
}
