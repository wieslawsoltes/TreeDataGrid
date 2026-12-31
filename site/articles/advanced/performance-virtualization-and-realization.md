---
title: "Performance, Virtualization, and Realization"
---

# Performance, Virtualization, and Realization

TreeDataGrid performance is driven by presenter virtualization and control recycling.

## Presenter Stack

The main pipeline is:

- [`TreeDataGridPresenterBase<TItem>`](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridPresenterBase`1): virtualized realization base.
- [`TreeDataGridColumnarPresenterBase<TItem>`](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridColumnarPresenterBase`1): column-aware layout and width commit.
- [TreeDataGridRowsPresenter](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridRowsPresenter): virtualized rows.
- [TreeDataGridCellsPresenter](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridCellsPresenter): per-row virtualized cells.
- [TreeDataGridColumnHeadersPresenter](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridColumnHeadersPresenter): virtualized headers.

## Realization Lifecycle

At runtime presenters:

1. compute visible range from effective viewport
2. recycle unrealized controls before/after visible range
3. create or reuse controls for needed indexes
4. realize model state onto controls
5. run arrange pass and keep scroll anchors stable

`BringIntoView(index)` can realize a non-visible target temporarily to force accurate scroll positioning.

## Two-Pass Measurement and Steady-State Scroll Fast Paths

Column presenters can run two measure passes when column widths change:

- pass 1: natural size discovery
- pass 2: constrained final width after column width commit

During steady-state vertical scrolling when committed column widths have not changed, `ColumnListBase<TColumn>.CommitActualWidths` skips redundant invalidation and layout passes with zero allocations.

## High-Density Cell Recycling Optimizations

For large flat and hierarchical datasets, built-in presenters and cell controls apply several fast paths to eliminate allocation and binding churn while scrolling:

- **`TreeDataGridTemplateCell`:** manages `PART_ContentPresenter` directly when `ContentTemplate` is unchanged across rebinds—mounting the cached XAML `DataTemplate` or `IRecyclingDataTemplate` child through `ManagedChildDataTemplate` while assigning `PART_ContentPresenter.Content` to the row value so Avalonia® 12 preserves `DataContext` across `UpdateChild()` and re-attachments without tearing down/rebuilding the template child or clobbering template-root `DataContext` bindings. Full fallback remains active when templates switch, content is a raw `Control`, or the cell enters `:editing`.
- **`TreeDataGridTextCell`:** updates the managed `PART_TextBlock` directly for read-only cells without per-property `TemplateBinding` subscriptions and skips `PART_Edit` template lookup until editing begins.
- **`TreeDataGridCell`:** tracks synchronous same-column rebinds (`IsRebinding`) so `CellClasses` and `CellTheme` stay intact without repeated string splitting or class-list churn.
- **`TreeDataGridCellsPresenter`:** caches the owning `TreeDataGrid` and parent `TreeDataGridRowsPresenter` references on attachment instead of walking visual ancestors per cell, and hoists selection model lookup outside `RebindRealizedCells` loops.
- **`TreeDataGridRow`:** defers `DataContext = null` on transient recycle (`Unrealize()`) until final pool retirement or detachment (`FinalizeUnrealize()` / `UnrealizeOnItemRemoved()`), avoiding wasted binding detach/reattach cycles when a row is immediately reused.

See `benchmarks/TreeDataGrid.Uno.Benchmarks/HighDensityScrollingBenchmarks.cs` (Uno Platform) and `benchmarks/TreeDataGrid.A.Benchmarks/HighDensityScrollingBenchmarks.cs` (Avalonia®) for steady-state scrolling benchmark coverage across mixed text, checkbox, and template columns.

## Practical Optimization Rules

- Prefer built-in source and column types unless profiling shows a bottleneck.
- Keep templates lightweight in high-cardinality columns.
- Avoid storing references to realized row/cell controls long-term.
- Use model state, not visual state, as the source of truth.

## Programmatic Navigation Example

```csharp
// Scroll to row 10_000 without forcing realization of all previous rows.
var row = grid.RowsPresenter?.BringIntoView(10_000) as TreeDataGridRow;
row?.Focus();

// Ensure a specific column is visible.
grid.ColumnHeadersPresenter?.BringIntoView(8);
```

## Diagnosing Virtualization Issues

Common symptoms and causes:

- high allocation while scrolling
Cause: custom templates/factory prevent effective recycle reuse.

- stale selection visuals on reused rows/cells
Cause: custom control keeps per-row state that is not reset on realize/unrealize.

- wrong column widths after dynamic updates
Cause: custom column implementation does not correctly implement layout update contract.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.Uno.Primitives.TreeDataGridPresenterBase`1>
- <xref:TreeDataGrid.Controls.Uno.Primitives.TreeDataGridColumnarPresenterBase`1>
- <xref:TreeDataGrid.Controls.Uno.Primitives.TreeDataGridRowsPresenter>
- <xref:TreeDataGrid.Controls.Uno.Primitives.TreeDataGridCellsPresenter>
- <xref:TreeDataGrid.Controls.Uno.Primitives.TreeDataGridColumnHeadersPresenter>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridPresenterBase`1>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridColumnarPresenterBase`1>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridRowsPresenter>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridCellsPresenter>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridColumnHeadersPresenter>

## Troubleshooting

- Feature behavior differs from expectations
Cause: one or more options in this scenario are configured differently (source type, column options, sort/selection/edit state).
Fix: compare your setup with the snippet in this article and verify runtime values on `Source`, `Columns`, and `Selection`.

- Data changes are not visible in UI
Cause: model or collection notifications are missing, or a replaced collection/source is not re-bound.
Fix: ensure `INotifyPropertyChanged`/`INotifyCollectionChanged` flow is active and reassign `Source` after replacing underlying collections.

## Related

- [Engineering: Optimizations & Fixes](../engineering/)
- [Optimizations: Virtualization & Layout](../engineering/optimizations-virtualization-and-layout.md)
- [Optimizations: Cells, Bindings & Core](../engineering/optimizations-cells-bindings-and-core.md)
- [Architectural Issues in Avalonia®](../engineering/framework-issues-avalonia.md)
- [Primitives Overview](primitives-overview.md)
- [Custom Element Factory](custom-element-factory.md)
- [Diagnostics and Testing](diagnostics-and-testing.md)
- [Troubleshooting Guide](../guides/troubleshooting.md)
- [Namespace: TreeDataGrid.Controls.A.Primitives](../reference/namespace-primitives.md)
