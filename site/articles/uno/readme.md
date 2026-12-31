---
title: "Uno Platform & WinUI 3"
---

# Uno Platform & WinUI 3

`TreeDataGrid.Uno` brings the full TreeDataGrid feature set to **Uno Platform** (7.0+) using the WinUI XAML API, while `TreeDataGrid.WinUI` builds the exact same control sources as a standalone **WinUI 3** (Windows App SDK) library. Both run directly on top of **`TreeDataGrid.Abstractions`**, sharing the same data sources, sorting, filtering, expansion, and row/cell selection models as `TreeDataGrid.A` (Avalonia®).

## Supported Targets

| Package | Target | Notes |
|---|---|---|
| `TreeDataGrid.Uno` | `net10.0-desktop` | Uno Skia Desktop (macOS, Linux X11/framebuffer, Win32); validated by 70 isolated native suites and sequential smoke runs |
| `TreeDataGrid.Uno` | `net10.0` | Uno Skia WebAssembly (trimmed, reflection-disabled consumers verified across Chromium, Firefox, and WebKit with real input) |
| `TreeDataGrid.Uno` | `net10.0-windows10.0.26100` | Windows App SDK head within Uno.Sdk single-project apps |
| `TreeDataGrid.WinUI` | `net10.0-windows10.0.26100` | Standalone WinUI 3 library without Uno.Sdk; validated by WinUI UI-thread unit tests and all 70 native suites |

## Feature Highlights

`TreeDataGrid.Uno` and `TreeDataGrid.WinUI` deliver complete parity with `TreeDataGrid.A` 1.0.0:

- **Declarative XAML columns** (`ItemsSource`) with live metadata updates (`Header`, `Width`, `MinWidth`, `MaxWidth`, `IsVisible`, `HeaderTemplate`, `AutomationId`, `CellStyle`, `SortMemberPath`, `CanUserResize`, `CanUserSortColumn`, `AllowTriStateSorting`) without recreating the presentation.
- **Unprefixed XAML syntax**: `<TreeDataGrid>`, `<TreeDataGridTextColumn>`, `<TreeDataGridCheckBoxColumn>`, `<TreeDataGridTemplateColumn>`, `<TreeDataGridHierarchicalExpanderColumn>`, `<TreeDataGridRowHeaderColumn>`, and `<TreeDataGridRowNumberColumn>` work out of the box without manual `xmlns` prefixes.
- **Multi-column & tri-state sorting**: declarative `SortDescriptions`, dotted `SortMemberPath`, shared-path sort indicator sync, `AllowTriStateSorting`, `Ctrl/Cmd+Click` reset (`CanUserResetSort`), cancelable `ColumnSorting`, `SortCommand`, and `ResetSortCommand`.
- **Selection & navigation**: two-way `SelectedItem` / `SelectedItems`, `PreserveSelectionOnSourceReset`, `ScrollIntoView(item, ...)` with automatic ancestor expansion, incremental text search, and `SelectionChanged`.
- **Editing, cell disabling, activation, and drag/drop**: `F2`/`DoubleTap`/`Enter`/`Space` edit gestures, `IsEnabledSelector` and `IsEnabledBinding` with live INPC updates and active-edit cancellation, `RowActivated`/`RowActivationCommand`/`IgnoreRowActivation`, and native row drag-and-drop (`DataPackageOperation`).
- **Visual & layout options**: `ColumnFittingMode` (`Standard`, `FitToViewport`), `GridLinesVisibility` (`None`, `Horizontal`, `Vertical`, `All`), `AreAlternatingRowsEnabled`, `ShowSelectionHighlight`, UI Automation peers, and custom `SKCanvasElement` cell rendering via `TreeDataGridElementFactory`.

## Guides in This Section

- [Installation & Setup](installation-and-setup.md) — NuGet setup, target frameworks, implicit XAML namespaces, and WebAssembly trimming/heap configuration
- [XAML, Themes & Custom Rendering](xaml-and-styling.md) — declarative XAML, `Themes/Generic.xaml` resources, visual states, and Skia custom cell rendering
- [Typed & Custom Columns](typed-and-custom-columns.md) — `TreeDataGrid.Controls.Uno.Models.TreeDataGrid`, `CellColumnBase<TModel>`, `ValueCellColumn<TModel, TValue>`, and tri-state sorting
- [WinUI 3, Targets & Validation](winui-and-platforms.md) — standalone `TreeDataGrid.WinUI`, sample apps, native suites, and BenchmarkDotNet performance suite

## API Entry Points

- [Namespace: TreeDataGrid.Controls.Uno](../reference/namespace-controls-uno.md)
- [Namespace: TreeDataGrid.Abstractions](../reference/namespace-abstractions.md)
- [Package and Assembly Identity](../reference/package-and-assembly.md)
