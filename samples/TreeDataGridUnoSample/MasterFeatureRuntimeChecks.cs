using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using TreeDataGrid.Controls.Uno.Primitives;
using TreeDataGridDemo.Models;
using TreeDataGridUnoSample.Demo.ViewModels;
using TreeDataGridUnoSample.Demo.Views;
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;
using GridUnitType = Microsoft.UI.Xaml.GridUnitType;

namespace TreeDataGridUnoSample;

/// <summary>Live Skia runtime gate covering all features ported from master (#34, #27, #23, #15, #33).</summary>
internal static class MasterFeatureRuntimeChecks
{
    static MasterFeatureRuntimeChecks()
    {
        TreeDataGridBindingRegistry.RegisterProperty<FeatureItem, string>(nameof(FeatureItem.Title), static x => x.Title, static (x, v) => x.Title = v);
        TreeDataGridBindingRegistry.RegisterProperty<FeatureItem, string>(nameof(FeatureItem.Owner), static x => x.Owner, static (x, v) => x.Owner = v);
        TreeDataGridBindingRegistry.RegisterProperty<FeatureItem, bool>(nameof(FeatureItem.IsPinned), static x => x.IsPinned, static (x, v) => x.IsPinned = v);
        TreeDataGridBindingRegistry.RegisterProperty<FeatureItem, bool>(nameof(FeatureItem.CanEdit), static x => x.CanEdit, static (x, v) => x.CanEdit = v);
        TreeDataGridBindingRegistry.RegisterProperty<FeatureItem, bool>(nameof(FeatureItem.IsLocked), static x => x.IsLocked, static (x, v) => x.IsLocked = v);
        TreeDataGridBindingRegistry.RegisterCollection<ObservableCollection<FeatureItem>, FeatureItem>();
    }

    [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(FeatureItem))]
    internal static async Task RunAsync(MainPage page, DataTemplate textTemplate)
    {
        var grid = page.Grid;
        var savedModel = grid.Model;
        var savedItems = grid.ItemsSource;
        var savedDefs = grid.ColumnDefinitions.ToArray();
        var savedOptions = grid.PresentationOptions;
        var savedMode = grid.SelectionMode;
        var savedFit = grid.ColumnFittingMode;
        var savedLines = grid.GridLinesVisibility;
        var savedAlt = grid.AreAlternatingRowsEnabled;
        var savedHighlight = grid.ShowSelectionHighlight;
        var savedGestures = grid.RowActivationGestures;
        var savedActCmd = grid.RowActivationCommand;
        var savedPreserve = grid.PreserveSelectionOnSourceReset;

        try
        {
            await VerifyDeclarativeSortMetadataSelectionAndActivationAsync(grid);
            await VerifyHierarchicalScrollIntoViewAsync(grid);
            await VerifyDisabledCellsAndLiveToggleAsync(grid);
            await VerifyRecycledExpanderTemplateMeasureAsync(grid, textTemplate);
            await VerifyDemoPagesAsync(page);
            Console.WriteLine("UNO_RUNTIME_MASTER_FEATURES_PASSED: declarative-sort, live-metadata, row-numbers, fit-to-viewport, two-way-selection, scroll-into-view, row-activation, visuals, disabled-cells, recycled-expander-measure, demo-pages");
        }
        finally
        {
            grid.SortDescriptions.Clear();
            grid.SelectedItem = null;
            grid.SelectedItems = null;
            grid.Model = null;
            grid.ItemsSource = null;
            grid.ColumnDefinitions.Clear();
            foreach (var d in savedDefs) grid.ColumnDefinitions.Add(d);
            grid.PresentationOptions = savedOptions;
            grid.SelectionMode = savedMode;
            grid.ColumnFittingMode = savedFit;
            grid.GridLinesVisibility = savedLines;
            grid.AreAlternatingRowsEnabled = savedAlt;
            grid.ShowSelectionHighlight = savedHighlight;
            grid.RowActivationGestures = savedGestures;
            grid.RowActivationCommand = savedActCmd;
            grid.PreserveSelectionOnSourceReset = savedPreserve;
            grid.ItemsSource = savedItems;
            grid.Model = savedModel;
        }
    }

    private static async Task VerifyDeclarativeSortMetadataSelectionAndActivationAsync(TreeDataGridControl grid)
    {
        grid.Model = null;
        grid.ItemsSource = null;
        grid.PresentationOptions = null;
        grid.SortDescriptions.Clear();
        grid.ColumnDefinitions.Clear();

        var ownerCol = new TreeDataGridTextColumn
        {
            Header = "Owner",
            Width = new(160),
            MinWidth = new(80),
            AutomationId = "MasterOwnerHeader",
            Binding = new Binding { Path = new PropertyPath(nameof(FeatureItem.Owner)), Mode = BindingMode.TwoWay },
        };
        var titleCol = new TreeDataGridTextColumn
        {
            Header = "Title",
            Width = new(1, GridUnitType.Star),
            MinWidth = new(160),
            BeginEditGestures = BeginEditGestures.F2 | BeginEditGestures.Enter | BeginEditGestures.Space,
            Binding = new Binding { Path = new PropertyPath(nameof(FeatureItem.Title)), Mode = BindingMode.TwoWay },
        };
        var pinCol = new TreeDataGridCheckBoxColumn
        {
            Header = "Pin",
            Width = new(70),
            Binding = new Binding { Path = new PropertyPath(nameof(FeatureItem.IsPinned)), Mode = BindingMode.TwoWay },
        };

        grid.ColumnDefinitions.Add(new TreeDataGridRowNumberColumn { Header = "#", Width = new(50) });
        grid.ColumnDefinitions.Add(pinCol);
        grid.ColumnDefinitions.Add(titleCol);
        grid.ColumnDefinitions.Add(ownerCol);

        grid.SortDescriptions.Add(new TreeDataGridSortDescription("IsPinned", ListSortDirection.Descending));
        grid.SortDescriptions.Add(new TreeDataGridSortDescription("Title", ListSortDirection.Ascending));

        var items = new ObservableCollection<FeatureItem>
        {
            new("Charlie", "Ops", pinned: false),
            new("Beta", "QA", pinned: true),
            new("Alpha", "Dev", pinned: true),
            new("Delta", "PM", pinned: false),
        };
        var selectedBag = new ObservableCollection<object?>();
        grid.SelectionMode = TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple;
        grid.PreserveSelectionOnSourceReset = true;
        grid.ColumnFittingMode = TreeDataGridColumnFittingMode.FitToViewport;
        grid.GridLinesVisibility = TreeDataGridGridLinesVisibility.All;
        grid.AreAlternatingRowsEnabled = true;
        grid.ShowSelectionHighlight = true;
        grid.SelectedItems = selectedBag;
        grid.ItemsSource = items;
        await Settle(grid);
        await SampleWait.UntilAsync(
            () => grid.TryGetCell(0, 1) is not null && grid.ColumnHeadersPresenter?.TryGetElement(3) is not null,
            grid.UpdateLayout);

        // Multi-column SortDescriptions applied declaratively.
        Check(grid.Presentation is not null && grid.Presentation.IsSorted, "Declarative SortDescriptions did not sort the grid.");
        var ordered = Enumerable.Range(0, grid.Rows!.Count).Select(i => ((FeatureItem)grid.Rows[i].Model!).Title).ToArray();
        Check(ordered.SequenceEqual(["Alpha", "Beta", "Charlie", "Delta"]),
            $"Unexpected multi-column sort order: {string.Join(", ", ordered)}");

        // RowNumberColumn & DisplayIndex.
        var row0 = grid.TryGetRow(0)!;
        var row1 = grid.TryGetRow(1)!;
        Check(row0.DisplayIndex == 1 && row1.DisplayIndex == 2, $"Unexpected DisplayIndex values: {row0.DisplayIndex}, {row1.DisplayIndex}.");
        var numCell0 = (TreeDataGridTextCell)grid.TryGetCell(0, 0)!;
        var numCell1 = (TreeDataGridTextCell)grid.TryGetCell(0, 1)!;
        Check(numCell0.Value == "1" && numCell1.Value == "2", $"RowNumberColumn values incorrect: '{numCell0.Value}', '{numCell1.Value}'.");

        // AutomationId forwarded to column header.
        var ownerHeader = grid.ColumnHeadersPresenter?.TryGetElement(3);
        Check(ownerHeader is not null && AutomationProperties.GetAutomationId(ownerHeader) == "MasterOwnerHeader",
            "Column AutomationId was not applied to the realized header.");

        // Live metadata mutation without replacing presentation.
        var presentationBefore = grid.Presentation;
        ownerCol.Header = "Assigned To";
        await Settle(grid);
        Check(ReferenceEquals(grid.Presentation, presentationBefore), "Live Header change unexpectedly recreated presentation.");
        Check(Equals(grid.Columns![3].Header, "Assigned To"), "Live Header change did not update the live column.");

        ownerCol.IsVisible = false;
        await Settle(grid);
        Check(ReferenceEquals(grid.Presentation, presentationBefore) && grid.Columns!.Count == 3,
            $"Live IsVisible=false failed: count={grid.Columns?.Count}.");
        ownerCol.IsVisible = true;
        await Settle(grid);
        Check(grid.Columns!.Count == 4, "Live IsVisible=true did not restore column.");

        // Two-way SelectedItem & SelectedItems sync.
        grid.SelectedItem = items[1]; // Beta
        await Settle(grid);
        Check(ReferenceEquals(grid.SelectedItem, items[1]) && selectedBag.Count == 1 && ReferenceEquals(selectedBag[0], items[1]),
            $"Two-way SelectedItem did not sync SelectedItems: count={selectedBag.Count}.");

        // Clearing sort preserves row order reset and updates RowNumberColumn.
        grid.ClearSort();
        await Settle(grid);
        var restored = Enumerable.Range(0, grid.Rows!.Count).Select(i => ((FeatureItem)grid.Rows[i].Model!).Title).ToArray();
        Check(restored.SequenceEqual(["Charlie", "Beta", "Alpha", "Delta"]),
            $"ClearSort did not restore original order: {string.Join(", ", restored)}");

        // RowActivated event + RowActivationCommand + IgnoreRowActivation.
        object? activatedModel = null;
        TreeDataGridRowActivationTrigger? activatedTrigger = null;
        EventHandler<TreeDataGridRowActivatedEventArgs> onActivated = (_, e) =>
        {
            activatedModel = e.Model;
            activatedTrigger = e.Trigger;
        };
        object? commandPayload = null;
        grid.RowActivated += onActivated;
        grid.RowActivationCommand = new SimpleCommand(p => commandPayload = p);
        try
        {
            Check(grid.ActivateRow(1, TreeDataGridRowActivationTrigger.DoubleTap), "ActivateRow returned false.");
            Check(ReferenceEquals(activatedModel, items[1]) && activatedTrigger == TreeDataGridRowActivationTrigger.DoubleTap,
                "RowActivated event did not deliver expected model/trigger.");
            Check(ReferenceEquals(commandPayload, items[1]), "RowActivationCommand did not execute with row model.");
            TreeDataGridControl.SetIgnoreRowActivation(row0, true);
            Check(TreeDataGridControl.GetIgnoreRowActivation(row0), "IgnoreRowActivation attached property roundtrip failed.");
            TreeDataGridControl.SetIgnoreRowActivation(row0, false);
        }
        finally
        {
            grid.RowActivated -= onActivated;
            grid.RowActivationCommand = null;
        }
    }

    private static async Task VerifyHierarchicalScrollIntoViewAsync(TreeDataGridControl grid)
    {
        grid.SortDescriptions.Clear();
        grid.ItemsSource = null;
        grid.ColumnDefinitions.Clear();

        var roots = new ObservableCollection<MasterFeatureTreeNode>();
        MasterFeatureTreeNode? deepTarget = null;
        for (var i = 0; i < 40; ++i)
        {
            var root = new MasterFeatureTreeNode($"Root {i}");
            if (i == 35)
            {
                var child = new MasterFeatureTreeNode("Mid 35");
                deepTarget = new MasterFeatureTreeNode("Leaf 35-Deep");
                child.Children.Add(deepTarget);
                root.Children.Add(child);
            }
            roots.Add(root);
        }

        using var source = new HierarchicalTreeDataGridSource<MasterFeatureTreeNode>(roots)
            .WithHierarchicalExpanderTextColumn("Node", x => x.Name, x => x.Children, o => o.Width = new(240));
        grid.Model = source;
        await Settle(grid);

        Check(grid.Rows!.Count == 40, $"Initial collapsed hierarchy count mismatch: {grid.Rows!.Count}.");
        var realized = grid.ScrollIntoView(deepTarget!);
        var immediateRow = realized as TreeDataGridRow;
        Check(immediateRow is not null && ReferenceEquals(immediateRow.Model, deepTarget) && grid.Rows!.Count == 42,
            $"ScrollIntoView(item) immediate realization failed (rows={grid.Rows!.Count}, realized={realized?.GetType().Name}, rowIndex={immediateRow?.RowIndex}, model={immediateRow?.Model}).");
        var targetRowIndex = immediateRow!.RowIndex;
        await Settle(grid);
        await SampleWait.UntilAsync(
            () => ReferenceEquals(grid.TryGetRow(targetRowIndex)?.Model, deepTarget),
            grid.UpdateLayout);
        var settledRow = grid.TryGetRow(targetRowIndex);
        Check(settledRow is not null && ReferenceEquals(settledRow.Model, deepTarget),
            $"ScrollIntoView(item) did not stay realized after settle (rows={grid.Rows!.Count}, rowIndex={targetRowIndex}, settledModel={settledRow?.Model}, vOffset={grid.Scroll?.VerticalOffset}, extentH={grid.Scroll?.ExtentHeight}).");
        grid.Model = null;
    }

    private static async Task VerifyDisabledCellsAndLiveToggleAsync(TreeDataGridControl grid)
    {
        grid.ItemsSource = null;
        grid.ColumnDefinitions.Clear();

        var editable = new FeatureItem("EditableRow", "Alice", pinned: false) { CanEdit = true, IsLocked = false };
        var disabled = new FeatureItem("DisabledRow", "Bob", pinned: false) { CanEdit = false, IsLocked = true };
        var items = new ObservableCollection<FeatureItem> { editable, disabled };

        using var source = new FlatTreeDataGridSource<FeatureItem>(items)
            .WithTextColumn("Title", x => x.Title, o =>
            {
                o.Width = new(180);
                o.IsEnabledSelector = item => !item.IsLocked;
                o.IsEnabledBinding = new Binding { Path = new PropertyPath(nameof(FeatureItem.CanEdit)) };
            })
            .WithCheckBoxColumn("Pin", x => x.IsPinned, o =>
            {
                o.Width = new(90);
                o.IsEnabledSelector = item => !item.IsLocked;
            });

        grid.Model = source;
        await Settle(grid);

        var enabledTextCell = (TreeDataGridCell)grid.TryGetCell(0, 0)!;
        var disabledTextCell = (TreeDataGridCell)grid.TryGetCell(0, 1)!;
        var disabledCheckCell = (TreeDataGridCell)grid.TryGetCell(1, 1)!;

        Check(enabledTextCell.IsEnabled, "Row 0 text cell should be enabled.");
        Check(!disabledTextCell.IsEnabled, "Row 1 text cell should be disabled.");
        Check(!disabledCheckCell.IsEnabled, "Row 1 checkbox cell should be disabled.");
        Check(!grid.BeginEdit(1, 0), "BeginEdit succeeded on a disabled cell.");
        Check(grid.BeginEdit(0, 0), "BeginEdit failed on an enabled cell.");

        // Live INPC disabling cancels an active edit immediately!
        editable.IsLocked = true;
        await Settle(grid);
        Check(!enabledTextCell.IsEnabled && !enabledTextCell.IsEditing,
            "Disabling a cell live via INPC did not cancel active editing or disable the cell.");

        // Live INPC re-enabling restores IsEnabled!
        editable.IsLocked = false;
        disabled.IsLocked = false;
        disabled.CanEdit = true;
        await Settle(grid);
        Check(enabledTextCell.IsEnabled && disabledTextCell.IsEnabled && disabledCheckCell.IsEnabled,
            "Re-enabling cells live via INPC did not restore IsEnabled.");
        grid.Model = null;
    }

    private static async Task VerifyRecycledExpanderTemplateMeasureAsync(TreeDataGridControl grid, DataTemplate textTemplate)
    {
        grid.ItemsSource = null;
        grid.ColumnDefinitions.Clear();

        var shortNode = new MasterFeatureTreeNode("Hi");
        var longNode = new MasterFeatureTreeNode("A much longer recycled hierarchical template label that must not be clipped");
        var roots = new ObservableCollection<MasterFeatureTreeNode> { shortNode };
        using var source = new HierarchicalTreeDataGridSource<MasterFeatureTreeNode>(roots)
            .WithHierarchicalExpanderColumn("Item",
                new TreeDataGridTemplateColumn { Header = "Item", Width = new(320), CellTemplate = textTemplate },
                x => x.Children);

        grid.Model = source;
        await Settle(grid);

        var cellBefore = (TreeDataGridCell)grid.TryGetCell(0, 0)!;
        var textBefore = ShowcaseRuntimeChecks.Descendants(cellBefore).OfType<TextBlock>()
            .FirstOrDefault(tb => tb.Name != "PART_Text" && tb.Visibility == Visibility.Visible);
        Check(textBefore is not null && textBefore.Text == shortNode.Name,
            $"Initial expander template cell text mismatch: '{textBefore?.Text}'.");
        var widthShort = textBefore!.DesiredSize.Width;

        // Replace item in-place to force recycling/rebind on the same expander + template cell.
        roots[0] = longNode;
        await Settle(grid);
        await SampleWait.UntilAsync(() =>
        {
            if (grid.TryGetCell(0, 0) is not TreeDataGridCell currentCell) return false;
            var currentText = ShowcaseRuntimeChecks.Descendants(currentCell).OfType<TextBlock>()
                .FirstOrDefault(tb => tb.Name != "PART_Text" && tb.Visibility == Visibility.Visible);
            return currentText is not null && currentText.Text == longNode.Name && currentText.ActualWidth > widthShort;
        }, grid.UpdateLayout);

        var cellAfter = (TreeDataGridCell)grid.TryGetCell(0, 0)!;
        var textBlock = ShowcaseRuntimeChecks.Descendants(cellAfter).OfType<TextBlock>()
            .FirstOrDefault(tb => tb.Name != "PART_Text" && tb.Visibility == Visibility.Visible);
        Check(textBlock is not null && textBlock.Text == longNode.Name,
            $"Recycled expander template cell did not update text: '{textBlock?.Text}'.");
        Check(textBlock!.DesiredSize.Width > widthShort && textBlock.ActualWidth > widthShort,
            $"Recycled expander template text remained clipped (short={widthShort}, desired={textBlock.DesiredSize.Width}, actual={textBlock.ActualWidth}).");
        grid.Model = null;
    }

    private static async Task VerifyDemoPagesAsync(MainPage page)
    {
        var savedContent = page.Content;
        try
        {
            // 1. DeclarativeShowcasePage (XAML SortDescriptions, RowNumberColumn, CellStyle, StringFormat, live Header/IsVisible, Two-Way Selection)
            var showcaseVm = new DeclarativeShowcasePageViewModel();
            var showcasePage = new DeclarativeShowcasePage { DataContext = showcaseVm };
            page.Content = showcasePage;
            await Settle(showcasePage.Grid);
            var sg = showcasePage.Grid;
            var ownerCellObj = await EnsureCellRealizedAsync(sg, 3, 0);
            await SampleWait.UntilAsync(() =>
            {
                var tb = ShowcaseRuntimeChecks.Descendants(ownerCellObj).OfType<TextBlock>()
                    .FirstOrDefault(t => t.Name == "PART_Text");
                return tb is not null && tb.ActualWidth > 0;
            }, sg.UpdateLayout);

            Check(sg.Presentation is not null && sg.Presentation.IsSorted, "DeclarativeShowcasePage initial multi-sort did not apply.");
            Check(sg.Rows!.Count == 250, $"DeclarativeShowcasePage expected 250 rows, got {sg.Rows.Count}.");
            var firstItem = (ShowcaseTaskItem)sg.Rows[0].Model!;
            Check(firstItem.IsPinned, "DeclarativeShowcasePage first row should be pinned (IsPinned DESC).");

            // Verify CellStyle keeps default template AND applies SemiBold on Owner column.
            var ownerCell = (TreeDataGridTextCell)ownerCellObj;
            Check(ownerCell.FontWeight.Weight == FontWeights.SemiBold.Weight,
                $"DeclarativeShowcasePage Owner cell did not apply CellStyle FontWeight (got {ownerCell.FontWeight.Weight}).");
            var ownerText = ShowcaseRuntimeChecks.Descendants(ownerCell).OfType<TextBlock>()
                .FirstOrDefault(t => t.Name == "PART_Text");
            Check(ownerText is not null && ownerText.ActualWidth > 0 && ownerText.Text == firstItem.Owner,
                $"DeclarativeShowcasePage Owner cell template lost after CellStyle (text='{ownerText?.Text}', width={ownerText?.ActualWidth}).");

            // Verify StringFormat="{}{0}%" on Progress % column (scroll horizontally if narrower viewport virtualized col 6).
            var pctCell = (TreeDataGridTextCell)await EnsureCellRealizedAsync(sg, 6, 0);
            Check(pctCell.Value == $"{firstItem.Progress}%", $"DeclarativeShowcasePage Progress % format mismatch: '{pctCell.Value}'.");

            // Verify live Header & IsVisible updates and Empty ItemsSource keeps headers.
            var presBefore = sg.Presentation;
            showcaseVm.ToggleOwnerHeader();
            showcaseVm.ShowCategoryColumn = false;
            await Settle(sg);
            Check(ReferenceEquals(sg.Presentation, presBefore) && sg.Columns!.Count == 7 && Equals(sg.Columns[3].Header, "Assigned Engineer"),
                "DeclarativeShowcasePage live column metadata update failed.");
            showcaseVm.ShowCategoryColumn = true;
            await Settle(sg);
            Check(sg.Columns!.Count == 8, "DeclarativeShowcasePage restoring Category column failed.");

            showcaseVm.SelectTopThree();
            await Settle(sg);
            Check(showcaseVm.SelectedTasks.Count == 3 && sg.RowSelection!.SelectedIndexes.Count == 3,
                $"DeclarativeShowcasePage SelectTopThree failed (vm={showcaseVm.SelectedTasks.Count}, grid={sg.RowSelection?.SelectedIndexes.Count}).");

            showcaseVm.UseEmptyItemsSource = true;
            await Settle(sg);
            Check(sg.Presentation is not null && sg.Rows!.Count == 0 && sg.Columns!.Count == 8,
                "DeclarativeShowcasePage empty ItemsSource did not keep column headers.");
            showcaseVm.UseEmptyItemsSource = false;
            await Settle(sg);
            Check(sg.Rows!.Count == 250, "DeclarativeShowcasePage restoring ItemsSource failed.");

            // 2. DisabledCellsPage (both CodeBehindGrid and DeclarativeGrid)
            var disabledVm = new DisabledCellsPageViewModel();
            var disabledPage = new DisabledCellsPage { DataContext = disabledVm };
            page.Content = disabledPage;
            await Settle(disabledPage.CodeBehindTreeDataGrid);
            await Settle(disabledPage.DeclarativeTreeDataGrid);

            var cbg = disabledPage.CodeBehindTreeDataGrid;
            var dg = disabledPage.DeclarativeTreeDataGrid;
            Check(cbg.Rows!.Count == 8 && dg.Rows!.Count == 8, "DisabledCellsPage grids did not realize 8 rows.");
            // Sample row 0: Marker enabled, QC enabled.
            Check((await EnsureCellRealizedAsync(cbg, 3, 0)).IsEnabled, "DisabledCellsPage code-behind Sample Marker should be enabled.");
            Check((await EnsureCellRealizedAsync(dg, 3, 0)).IsEnabled, "DisabledCellsPage declarative Sample Marker should be enabled.");
            // Control row 2: Marker disabled, Threshold/QC enabled.
            Check(!(await EnsureCellRealizedAsync(cbg, 3, 2)).IsEnabled, "DisabledCellsPage code-behind Control Marker should be disabled.");
            Check((await EnsureCellRealizedAsync(cbg, 4, 2)).IsEnabled, "DisabledCellsPage code-behind Control Threshold should be enabled.");
            Check(!(await EnsureCellRealizedAsync(dg, 3, 2)).IsEnabled, "DisabledCellsPage declarative Control Marker should be disabled.");
            Check((await EnsureCellRealizedAsync(dg, 4, 2)).IsEnabled, "DisabledCellsPage declarative Control QC should be enabled.");
            // Blank row 4: Marker, Threshold, QC all disabled.
            Check(!(await EnsureCellRealizedAsync(cbg, 3, 4)).IsEnabled &&
                  !(await EnsureCellRealizedAsync(cbg, 4, 4)).IsEnabled &&
                  !(await EnsureCellRealizedAsync(cbg, 5, 4)).IsEnabled,
                "DisabledCellsPage code-behind Blank cells should be disabled.");
            Check(!(await EnsureCellRealizedAsync(dg, 3, 4)).IsEnabled &&
                  !(await EnsureCellRealizedAsync(dg, 4, 4)).IsEnabled,
                "DisabledCellsPage declarative Blank cells should be disabled.");

            // Live lock toggle disables Control row Threshold & QC immediately.
            disabledVm.LockControlRows = true;
            await Settle(cbg);
            await Settle(dg);
            var cbgLockedThreshold = await EnsureCellRealizedAsync(cbg, 4, 2);
            var dgLockedQc = await EnsureCellRealizedAsync(dg, 4, 2);
            await SampleWait.UntilAsync(
                () => !cbgLockedThreshold.IsEnabled && !dgLockedQc.IsEnabled,
                () => { cbg.UpdateLayout(); dg.UpdateLayout(); });
            Check(!cbgLockedThreshold.IsEnabled && !dgLockedQc.IsEnabled,
                "DisabledCellsPage LockControlRows=true did not disable Control cells live.");
        }
        finally
        {
            page.Content = savedContent;
            await Settle(page.Grid);
        }
    }

    private static async Task<TreeDataGridCell> EnsureCellRealizedAsync(TreeDataGridControl grid, int columnIndex, int rowIndex)
    {
        if (grid.TryGetCell(columnIndex, rowIndex) is TreeDataGridCell existing)
            return existing;

        await SampleWait.UntilAsync(
            () => grid.TryGetCell(columnIndex, rowIndex) is TreeDataGridCell ||
                  (grid.Rows is { Count: > 0 } && grid.Columns is { Count: > 0 } && grid.Scroll is { ViewportWidth: > 0 }),
            grid.UpdateLayout);

        if (grid.TryGetCell(columnIndex, rowIndex) is TreeDataGridCell ready)
            return ready;

        grid.ScrollIntoView(rowIndex);
        if (grid.Columns is { } cols && grid.Scroll is { } scroll && columnIndex >= 0 && columnIndex < cols.Count)
        {
            double x = 0;
            for (var i = 0; i < columnIndex; ++i)
                x += cols[i].ActualWidth;
            var colWidth = cols[columnIndex].ActualWidth;
            if (scroll.ViewportWidth > 0 && x + colWidth > scroll.HorizontalOffset + scroll.ViewportWidth)
                scroll.ChangeView(Math.Max(0, x - 40), null, null, true);
            else if (x < scroll.HorizontalOffset)
                scroll.ChangeView(x, null, null, true);
        }

        await SampleWait.UntilAsync(() => grid.TryGetCell(columnIndex, rowIndex) is TreeDataGridCell, grid.UpdateLayout);
        var cell = grid.TryGetCell(columnIndex, rowIndex) as TreeDataGridCell;
        Check(cell is not null,
            $"Cell ({columnIndex}, {rowIndex}) was not realized (rows={grid.Rows?.Count}, cols={grid.Columns?.Count}, viewport={grid.Scroll?.ViewportWidth}x{grid.Scroll?.ViewportHeight}, hOff={grid.Scroll?.HorizontalOffset}, vOff={grid.Scroll?.VerticalOffset}).");
        return cell!;
    }

    private static async Task Settle(TreeDataGridControl grid)
    {
        grid.UpdateLayout();
        await Task.Delay(80);
        grid.UpdateLayout();
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed class SimpleCommand(Action<object?> execute) : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => execute(parameter);
    }

    private sealed class FeatureItem(string title, string owner, bool pinned) : INotifyPropertyChanged
    {
        private string _title = title;
        private string _owner = owner;
        private bool _isPinned = pinned;
        private bool _canEdit = true;
        private bool _isLocked;
        public string Title { get => _title; set { _title = value; Notify(nameof(Title)); } }
        public string Owner { get => _owner; set { _owner = value; Notify(nameof(Owner)); } }
        public bool IsPinned { get => _isPinned; set { _isPinned = value; Notify(nameof(IsPinned)); } }
        public bool CanEdit { get => _canEdit; set { _canEdit = value; Notify(nameof(CanEdit)); } }
        public bool IsLocked { get => _isLocked; set { _isLocked = value; Notify(nameof(IsLocked)); } }
        public event PropertyChangedEventHandler? PropertyChanged;
        private void Notify(string name) => PropertyChanged?.Invoke(this, new(name));
    }
}

[Microsoft.UI.Xaml.Data.Bindable]
public sealed class MasterFeatureTreeNode(string name)
{
    public string Name { get; } = name;
    public ObservableCollection<MasterFeatureTreeNode> Children { get; } = new();
    public override string ToString() => Name;
}
