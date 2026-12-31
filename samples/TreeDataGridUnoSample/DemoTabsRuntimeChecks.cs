using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Controls.Uno;
using TreeDataGrid.Controls.Uno.Primitives;
using TreeDataGridDemo.Models;
using TreeDataGridUnoSample.Demo;
using TreeDataGridUnoSample.Demo.Views;
using Windows.Foundation;
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;
#if TREEDATAGRID_SKIA
using Windows.UI.Input.Preview.Injection;
#endif

namespace TreeDataGridUnoSample;

/// <summary>End-to-end functional verification across all 11 tabs of Demo.MainWindow.</summary>
internal static class DemoTabsRuntimeChecks
{
    internal static async Task RunAsync(MainPage page)
    {
        var savedContent = page.Content;
        var demo = new MainWindow();
        try
        {
            page.Content = demo;
            await Settle(demo, 400);
            var tabs = demo.Tabs;
            var vm = demo.ViewModel;

            // === TAB 0: Declarative Showcase ===
            tabs.SelectedIndex = 0;
            await Settle(demo, 300);
            var showcasePage = FindDescendants<DeclarativeShowcasePage>(demo).First();
            var showcaseGrid = showcasePage.Grid;
            Check(showcaseGrid.Rows!.Count == 250, $"Tab 0 expected 250 rows, got {showcaseGrid.Rows.Count}");
            vm.DeclarativeShowcase.FilterText = "Ada";
            await Settle(demo, 150);
            Check(showcaseGrid.Rows.Count > 0 && showcaseGrid.Rows.Count < 250, $"Tab 0 filter failed: {showcaseGrid.Rows.Count}");
            vm.DeclarativeShowcase.FilterText = string.Empty;
            await Settle(demo, 150);
            Check(showcaseGrid.Rows.Count == 250, "Tab 0 filter clear failed");
            vm.DeclarativeShowcase.SelectTopThree();
            await Settle(demo, 150);
            Check(vm.DeclarativeShowcase.SelectedTasks.Count == 3, "Tab 0 SelectTopThree failed");
            vm.DeclarativeShowcase.ToggleOwnerHeader();
            await Settle(demo, 100);
            Check(vm.DeclarativeShowcase.OwnerColumnHeader == "Assigned Engineer", "Tab 0 ToggleOwnerHeader failed");
            vm.DeclarativeShowcase.ShowCategoryColumn = false;
            await Settle(demo, 100);
            vm.DeclarativeShowcase.ShowCategoryColumn = true;
            vm.DeclarativeShowcase.UseEmptyItemsSource = true;
            await Settle(demo, 150);
            Check(showcaseGrid.Rows.Count == 0, "Tab 0 EmptyItemsSource failed");
            vm.DeclarativeShowcase.UseEmptyItemsSource = false;
            await Settle(demo, 150);
            Check(showcaseGrid.Rows.Count == 250, "Tab 0 restore ItemsSource failed");
            var item200 = vm.DeclarativeShowcase.GetItemById(200)!;
            showcaseGrid.ScrollIntoView(item200, focusRow: true);
            await Settle(demo, 200);
            Check(showcaseGrid.RowsPresenter!.RealizedCells.Any(c => ReferenceEquals(c.RowModel, item200)), "Tab 0 Scroll #200 failed");

            // === TAB 1: Disabled Cells ===
            tabs.SelectedIndex = 1;
            await Settle(demo, 300);
            var disabledPage = FindDescendants<DisabledCellsPage>(demo).First();
            var cbGrid = disabledPage.CodeBehindTreeDataGrid;
            var declGrid = disabledPage.DeclarativeTreeDataGrid;
            Check(cbGrid.Rows!.Count == 8 && declGrid.Rows!.Count == 8, "Tab 1 row counts failed");
            Check(GetCell(cbGrid, 3, 0).IsEnabled, "Tab 1 Sample Marker should be enabled");
            Check(!GetCell(cbGrid, 3, 2).IsEnabled, "Tab 1 Control Marker should be disabled");
            Check(!GetCell(cbGrid, 5, 4).IsEnabled, "Tab 1 Blank QC should be disabled");
            Check(!GetCell(declGrid, 3, 2).IsEnabled, "Tab 1 Declarative Control Marker should be disabled");
            vm.DisabledCells.LockControlRows = true;
            await Settle(demo, 150);
            Check(!GetCell(cbGrid, 4, 2).IsEnabled && !GetCell(cbGrid, 5, 2).IsEnabled, "Tab 1 LockControlRows did not disable Control Threshold/QC");
            vm.DisabledCells.LockControlRows = false;
            await Settle(demo, 150);
            Check(GetCell(cbGrid, 4, 2).IsEnabled, "Tab 1 unlock Control rows did not re-enable Threshold");
            vm.DisabledCells.CycleRowType(vm.DisabledCells.Items[0]);
            await Settle(demo, 150);
            Check(!GetCell(cbGrid, 3, 0).IsEnabled, "Tab 1 CycleRowType to Control did not disable Marker");
            vm.DisabledCells.CycleRowType(vm.DisabledCells.Items[0]);
            vm.DisabledCells.CycleRowType(vm.DisabledCells.Items[0]);
            await Settle(demo, 150);

            // === TAB 2: Template Column Reuse ===
            tabs.SelectedIndex = 2;
            await Settle(demo, 300);
            var tplTab = (TabViewItem)tabs.TabItems[2];
            var tplGrid = FindDescendants<TreeDataGridControl>((DependencyObject)tplTab.Content!).First();
            Check(tplGrid.Rows!.Count == 200, $"Tab 2 expected 200 rows, got {tplGrid.Rows.Count}");
            tplGrid.Scroll!.ChangeView(200, 400, null, true);
            await Settle(demo, 200);
            tplGrid.Scroll.ChangeView(0, 0, null, true);
            await Settle(demo, 200);
            tplGrid.Source!.SortBy(tplGrid.Source.Columns[0], ListSortDirection.Descending);
            await Settle(demo, 150);
            Check(((TemplateColumnItem)tplGrid.Rows[0].Model!).IsFlagged, "Tab 2 sort by Status DESC failed");
            tplGrid.Source.ClearSort();

            // === TAB 3: People (v12 XAML) ===
            tabs.SelectedIndex = 3;
            await Settle(demo, 300);
            var peopleTab = (TabViewItem)tabs.TabItems[3];
            var peopleGrid = FindDescendants<TreeDataGridControl>((DependencyObject)peopleTab.Content!).First();
            Check(peopleGrid.Rows!.Count == 6, $"Tab 3 expected 6 rows, got {peopleGrid.Rows.Count}");
            ((IExpander)peopleGrid.Rows[0]).IsExpanded = false;
            await Settle(demo, 150);
            Check(peopleGrid.Rows.Count == 5, $"Tab 3 collapse expected 5 rows, got {peopleGrid.Rows.Count}");
            ((IExpander)peopleGrid.Rows[0]).IsExpanded = true;
            await Settle(demo, 150);
            Check(peopleGrid.Rows.Count == 6, "Tab 3 expand failed");
            peopleGrid.SelectCell(0, 1);
            await Settle(demo, 100);
            Check(peopleGrid.RowSelection!.SelectedItems.Count == 1, "Tab 3 selection failed");

            // === TAB 4: Countries ===
            tabs.SelectedIndex = 4;
            await Settle(demo, 300);
            var countriesTab = (TabViewItem)tabs.TabItems[4];
            var countriesGrid = FindDescendants<TreeDataGridControl>((DependencyObject)countriesTab.Content!).First();
            var initialCountries = countriesGrid.Rows!.Count;
            Check(initialCountries > 200, $"Tab 4 expected >200 countries, got {initialCountries}");
            vm.Countries.FilterText = "europe";
            await Settle(demo, 150);
            Check(countriesGrid.Rows.Count > 0 && countriesGrid.Rows.Count < initialCountries, "Tab 4 filter failed");
            vm.Countries.FilterText = string.Empty;
            await Settle(demo, 150);
            vm.Countries.CellSelection = true;
            await Settle(demo, 100);
            countriesGrid.SelectCell(0, 1);
            await Settle(demo, 100);
            vm.Countries.CellSelection = false;
            await Settle(demo, 100);
            Check(countriesGrid.BeginEdit(0, 1), "Tab 4 text BeginEdit failed");
            countriesGrid.CancelEdit();
            Check(countriesGrid.BeginEdit(0, 2), "Tab 4 Region template BeginEdit failed");
            countriesGrid.CancelEdit();

#if TREEDATAGRID_SKIA
            var injector = InputInjector.TryCreate();
            var curX = 0;
            var curY = 0;
            void MoveTo(Point p, uint dt = 16)
            {
                var tx = (int)Math.Round(p.X);
                var ty = (int)Math.Round(p.Y);
                injector!.InjectMouseInput([new InjectedInputMouseInfo
                {
                    DeltaX = tx - curX,
                    DeltaY = ty - curY,
                    TimeOffsetInMilliseconds = dt,
                    MouseOptions = InjectedInputMouseOptions.Move,
                }]);
                curX = tx;
                curY = ty;
            }
            void LeftDown(uint dt = 16) => injector!.InjectMouseInput([new InjectedInputMouseInfo { TimeOffsetInMilliseconds = dt, MouseOptions = InjectedInputMouseOptions.LeftDown }]);
            void LeftUp(uint dt = 16) => injector!.InjectMouseInput([new InjectedInputMouseInfo { TimeOffsetInMilliseconds = dt, MouseOptions = InjectedInputMouseOptions.LeftUp }]);

            if (injector is not null)
            {
                var c0Name = ((Country)countriesGrid.Rows[0].Model!).Name;
                var cr0 = countriesGrid.TryGetRow(0)!;
                var cr2 = countriesGrid.TryGetRow(2)!;
                var cp0 = cr0.TransformToVisual(demo.XamlRoot!.Content!).TransformPoint(new Point(80, cr0.ActualHeight / 2));
                var cp2 = cr2.TransformToVisual(demo.XamlRoot!.Content!).TransformPoint(new Point(80, cr2.ActualHeight * 0.85));
                MoveTo(cp0); await Task.Delay(50);
                LeftDown(); await Task.Delay(50);
                MoveTo(new Point(cp0.X, cp0.Y + 10)); await Task.Delay(120);
                MoveTo(cp2); await Task.Delay(120);
                LeftUp(); await Settle(demo, 300);
                Check(((Country)countriesGrid.Rows[2].Model!).Name == c0Name,
                    $"Tab 4 Countries drag failed: row0='{((Country)countriesGrid.Rows[0].Model!).Name}', row2='{((Country)countriesGrid.Rows[2].Model!).Name}'");
            }
#endif

            // === TAB 5: Find Displayed Row ===
            tabs.SelectedIndex = 5;
            await Settle(demo, 300);
            var findTab = (TabViewItem)tabs.TabItems[5];
            var findList = FindDescendants<ListView>((DependencyObject)findTab.Content!).First();
            var findStatus = FindDescendants<TextBlock>((DependencyObject)findTab.Content!).First(t => t.Name == "displayedRowStatus");
            findList.SelectedIndex = 150;
            await Settle(demo, 250);
            var picked = (Country)findList.SelectedItem!;
            Check(findStatus.Text.Contains(picked.Name!, StringComparison.Ordinal) && findStatus.Text.Contains("row index 150", StringComparison.Ordinal),
                $"Tab 5 status unexpected: '{findStatus.Text}'");
            vm.FindDisplayedRowIndex.Source.SortBy(vm.FindDisplayedRowIndex.Source.Columns[1], ListSortDirection.Descending);
            await Settle(demo, 250);
            Check(!findStatus.Text.Contains("row index 150", StringComparison.Ordinal), $"Tab 5 did not remap after sort: '{findStatus.Text}'");
            vm.FindDisplayedRowIndex.ClearSort();

            // === TAB 6: BringIntoView (Non-uniform rows) ===
            tabs.SelectedIndex = 6;
            await Settle(demo, 300);
            var bivTab = (TabViewItem)tabs.TabItems[6];
            var bivList = FindDescendants<ListView>((DependencyObject)bivTab.Content!).First();
            var bivGrid = FindDescendants<TreeDataGridControl>((DependencyObject)bivTab.Content!).First();
            Check(bivList.DisplayMemberPath == "Name", "Tab 6 bringIntoViewList missing DisplayMemberPath='Name'");
            bivList.SelectedIndex = 150;
            await Settle(demo, 300);
            Check(bivGrid.RowsPresenter!.RealizedCells.Any(c => c.RowIndex == 150), "Tab 6 BringIntoView did not realize row 150");

            // === TAB 7: Files ===
            tabs.SelectedIndex = 7;
            await Settle(demo, 300);
            var filesTab = (TabViewItem)tabs.TabItems[7];
            var fileGrid = FindDescendants<TreeDataGridControl>((DependencyObject)filesTab.Content!).First();
            Check(fileGrid.Rows!.Count >= 1, "Tab 7 Files has no rows");
            var dirRow = Enumerable.Range(1, fileGrid.Rows.Count - 1)
                .FirstOrDefault(r => fileGrid.Rows[r].Model is FileTreeNodeModel { IsDirectory: true, HasChildren: true }
                    && fileGrid.TryGetCell(1, r) is TreeDataGridExpanderCell, -1);
            if (dirRow >= 0)
            {
                var expCell = (TreeDataGridExpanderCell)fileGrid.TryGetCell(1, dirRow)!;
                var expBtn = FindDescendants<TreeDataGridExpanderButton>(expCell).First();
                var peer = FrameworkElementAutomationPeer.CreatePeerForElement(expBtn);
                var invoke = peer?.GetPattern(PatternInterface.Invoke) as IInvokeProvider;
                Check(invoke is not null, "Tab 7 expander button missing Invoke automation pattern");
                invoke!.Invoke();
                await Settle(demo, 250);
                Check(expCell.IsExpanded || !((FileTreeNodeModel)fileGrid.Rows[dirRow].Model!).HasChildren,
                    "Tab 7 expander button did not expand directory");
            }
            var samplePath = Enumerable.Range(0, fileGrid.Rows.Count)
                .Select(r => (fileGrid.Rows[r].Model as FileTreeNodeModel)?.Path)
                .FirstOrDefault(p => !string.IsNullOrEmpty(p) && (System.IO.Directory.Exists(p) || System.IO.File.Exists(p)))
                ?? ((FileTreeNodeModel)fileGrid.Rows[0].Model!).Path;
            vm.Files.CellSelection = true;
            await Settle(demo, 150);
            vm.Files.SelectedPath = samplePath;
            await Settle(demo, 150);
            Check(string.Equals(vm.Files.SelectedPath, samplePath, StringComparison.OrdinalIgnoreCase),
                $"Tab 7 CellSelection SelectedPath expected '{samplePath}', got '{vm.Files.SelectedPath}'");
            vm.Files.CellSelection = false;
            await Settle(demo, 150);
            fileGrid.SelectCell(0, 1);
            await Settle(demo, 150);
            Check(!string.IsNullOrEmpty(vm.Files.SelectedPath), "Tab 7 RowSelection lost SelectedPath sync after CellSelection toggle");
            vm.Files.FlatList = true;
            await Settle(demo, 200);
            vm.Files.SelectedPath = samplePath;
            await Settle(demo, 150);
            vm.Files.FlatList = false;
            await Settle(demo, 200);
            if (!OperatingSystem.IsBrowser())
            {
                var restricted = OperatingSystem.IsWindows() ? @"C:\System Volume Information"
                    : OperatingSystem.IsMacOS() ? "/private/var/root"
                    : "/root";
                using var restrictedNode = new FileTreeNodeModel(restricted, isDirectory: true, watchChanges: true);
                _ = restrictedNode.Children;
            }

            // === TAB 8: Wikipedia ===
            tabs.SelectedIndex = 8;
            await Settle(demo, 200);
            var wikiTab = (TabViewItem)tabs.TabItems[8];
            var wikiGrid = FindDescendants<TreeDataGridControl>((DependencyObject)wikiTab.Content!).First();
            // Always verify the Wikipedia cell image template decodes promptly when an <Image> is already subscribed
            // (regression test for the 15-second timeout hang on Skia).
            var pngBytes = await SampleAssets.ReadAllBytesAsync("Assets/file.png");
            using (var client = WikipediaViewModel.CreateClient(new StaticImageHandler(pngBytes)))
            {
                var synthetic = new OnThisDayArticle
                {
                    Titles = new() { Normalized = "Synthetic Wiki" },
                    Extract = "Verifies live-attached Image decoding without timeout.",
                    Thumbnail = new() { Source = "https://example.invalid/thumb.png" },
                    ImageHttpClient = client,
                };
                var prevSource = wikiGrid.Source;
                try
                {
                    using var localSource = new FlatTreeDataGridSource<OnThisDayArticle>([synthetic])
                        .WithTemplateColumnFromResourceKeys("Image", "WikipediaImageCell");
                    wikiGrid.Source = localSource;
                    await Settle(demo, 100);
                    await synthetic.ImageLoadingTask.WaitAsync(TimeSpan.FromSeconds(5));
                    Check(synthetic.ImageLoadError is null && synthetic.Image?.PixelWidth > 0 && synthetic.Image?.PixelHeight > 0,
                        $"Tab 8 attached-Image decode failed: px={synthetic.Image?.PixelWidth}x{synthetic.Image?.PixelHeight}, err={synthetic.ImageLoadError}");
                }
                finally
                {
                    wikiGrid.Source = prevSource;
                }
            }
            if (TreeDataGridUnoSamples.SampleRunContext.HasArgument("--wikipedia-live"))
            {
                await vm.Wikipedia.LoadingTask.WaitAsync(TimeSpan.FromSeconds(15));
                await Settle(demo, 300);
                if (wikiGrid.Rows!.Count > 0 && string.IsNullOrEmpty(vm.Wikipedia.LoadError))
                {
                    var liveArticles = Enumerable.Range(0, Math.Min(6, wikiGrid.Rows.Count))
                        .Select(r => (OnThisDayArticle)wikiGrid.Rows[r].Model!)
                        .Where(a => a.Thumbnail?.Source?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true)
                        .Take(3)
                        .ToArray();
                    await Task.WhenAll(liveArticles.Select(a => a.ImageLoadingTask)).WaitAsync(TimeSpan.FromSeconds(10));
                    foreach (var art in liveArticles)
                    {
                        Check(art.ImageLoadError is null && art.Image?.PixelWidth > 0 && art.Image?.PixelHeight > 0,
                            $"Tab 8 live Wikipedia image failed for '{art.Titles?.Normalized}': err={art.ImageLoadError}");
                    }
                }
            }

            // === TAB 9: Drag/Drop ===
            tabs.SelectedIndex = 9;
            await Settle(demo, 300);
            var ddTab = (TabViewItem)tabs.TabItems[9];
            var ddGrid = FindDescendants<TreeDataGridControl>((DependencyObject)ddTab.Content!).First();
            Check(ddGrid.Rows!.Count == 5, $"Tab 9 expected 5 rows, got {ddGrid.Rows.Count}");
#if TREEDATAGRID_SKIA
            if (injector is not null)
            {
                var d0 = (DragDropItem)ddGrid.Rows[0].Model!;
                var r0 = ddGrid.TryGetRow(0)!;
                var r3 = ddGrid.TryGetRow(3)!;
                var dp0 = r0.TransformToVisual(demo.XamlRoot!.Content!).TransformPoint(new Point(80, r0.ActualHeight / 2));
                var dp3 = r3.TransformToVisual(demo.XamlRoot!.Content!).TransformPoint(new Point(80, r3.ActualHeight * 0.85));
                MoveTo(dp0); await Task.Delay(50);
                LeftDown(); await Task.Delay(50);
                MoveTo(new Point(dp0.X, dp0.Y + 10)); await Task.Delay(120);
                MoveTo(dp3); await Task.Delay(180);
                LeftUp(); await Settle(demo, 300);
                Check(ReferenceEquals(ddGrid.Rows[3].Model, d0), "Tab 9 drag row0 after row3 failed");

                var noDrag = (DragDropItem)ddGrid.Rows[0].Model!;
                noDrag.AllowDrag = false;
                await Settle(demo, 100);
                r0 = ddGrid.TryGetRow(0)!;
                r3 = ddGrid.TryGetRow(3)!;
                dp0 = r0.TransformToVisual(demo.XamlRoot!.Content!).TransformPoint(new Point(80, r0.ActualHeight / 2));
                dp3 = r3.TransformToVisual(demo.XamlRoot!.Content!).TransformPoint(new Point(80, r3.ActualHeight * 0.85));
                MoveTo(dp0); await Task.Delay(50);
                LeftDown(); await Task.Delay(50);
                MoveTo(new Point(dp0.X, dp0.Y + 10)); await Task.Delay(120);
                MoveTo(dp3); await Task.Delay(120);
                LeftUp(); await Settle(demo, 300);
                Check(ReferenceEquals(ddGrid.Rows[0].Model, noDrag), "Tab 9 AllowDrag=false still moved row");
                noDrag.AllowDrag = true;

                var targetItem = (DragDropItem)ddGrid.Rows[1].Model!;
                var childCountBefore = targetItem.Children.Count;
                targetItem.AllowDrop = false;
                await Settle(demo, 100);
                var r1 = ddGrid.TryGetRow(1)!;
                var dp1Mid = r1.TransformToVisual(demo.XamlRoot!.Content!).TransformPoint(new Point(80, r1.ActualHeight * 0.5));
                MoveTo(dp0); await Task.Delay(50);
                LeftDown(); await Task.Delay(50);
                MoveTo(new Point(dp0.X, dp0.Y + 10)); await Task.Delay(120);
                MoveTo(dp1Mid); await Task.Delay(150);
                LeftUp(); await Settle(demo, 300);
                Check(targetItem.Children.Count == childCountBefore, "Tab 9 AllowDrop=false accepted Inside drop");
                targetItem.AllowDrop = true;

                MoveTo(dp0); await Task.Delay(50);
                LeftDown(); await Task.Delay(50);
                MoveTo(new Point(dp0.X, dp0.Y + 10)); await Task.Delay(120);
                MoveTo(dp1Mid); await Task.Delay(150);
                LeftUp(); await Settle(demo, 300);
                Check(targetItem.Children.Count == childCountBefore + 1, "Tab 9 Inside drop into AllowDrop=true row failed");
            }
#endif

            // === TAB 10: Custom Cell Rendering ===
            tabs.SelectedIndex = 10;
            await Settle(demo, 300);
            var customTab = (TabViewItem)tabs.TabItems[10];
            var customCombo = FindDescendants<ComboBox>((DependencyObject)customTab.Content!).First();
            var customGrid = FindDescendants<TreeDataGridControl>((DependencyObject)customTab.Content!).First();
            Check(customGrid.Rows!.Count == 10_000, $"Tab 10 expected 10000 rows, got {customGrid.Rows.Count}");
            if (customCombo.IsEnabled)
            {
                customCombo.SelectedIndex = 1;
                await Settle(demo, 250);
                Check(customGrid.RowsPresenter!.RealizedCells.Count > 0, "Tab 10 Skia cells mode realized 0 cells");
                customCombo.SelectedIndex = 0;
                await Settle(demo, 200);
            }

            Console.WriteLine("UNO_RUNTIME_DEMO_TABS_PASSED: all 11 demo tabs verified end-to-end");
        }
        finally
        {
            page.Content = savedContent;
        }
    }

    private sealed class StaticImageHandler(byte[] bytes) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) });
    }

    private static Control GetCell(TreeDataGridControl grid, int column, int row)
    {
        var cell = grid.TryGetCell(column, row);
        if (cell is null)
        {
            grid.BringCellIntoView(row, column);
            grid.UpdateLayout();
            cell = grid.TryGetCell(column, row);
        }
        return cell ?? throw new InvalidOperationException($"Cell ({column}, {row}) was not realized.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static async Task Settle(FrameworkElement element, int delayMs = 200)
    {
        element.UpdateLayout();
        await Task.Delay(delayMs);
        element.UpdateLayout();
    }

    private static IEnumerable<T> FindDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; ++i)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
                yield return match;
            foreach (var nested in FindDescendants<T>(child))
                yield return nested;
        }
    }
}
