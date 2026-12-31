---
title: "Optimizations: Virtualization, Layout Batching & Column Geometry"
---

# Optimizations: Virtualization, Layout Batching & Column Geometry

This article documents every virtualization, element-recycling, layout-batching, first-layout column-measurement, and column-geometry optimization implemented in TreeDataGrid after the independent fork (`914572f49..HEAD`). Measurements come directly from `benchmarks/TreeDataGrid.A.Benchmarks` and `benchmarks/TreeDataGrid.Uno.Benchmarks`.

## Summary Table

| Area | Optimization | Key Commits / PRs | Primary Impact |
| --- | --- | --- | --- |
| Element Factory | O(1) parent-bucketed `RecyclePool` (plus Uno `EmptyStackPool`) | `c5cea09ce`, `ae07498ce` (#26) | Eliminated O(n) linear recycle-pool scan; Uno `SameParentReuse` `40 B/op` → `0 B/op` (`0.318 μs` → `0.151 μs`). |
| Row & Cell Retention | Keep recycled rows & cells parented and hidden across layout passes & reattach | `304fff1de`, `475331b08`, `eb4603963` | Avoided logical/visual tree detach/reattach and full style reapplication on steady-state scrolling and grid reattachment. |
| Row Recycle Path | Synchronous in-place cell rebinding & lifecycle bracketing | `3ffc33520`, `7b03171d6`, `a4f83df29` | Recycled rows rebind realized cells directly instead of returning every cell to the factory and rebuilding bindings. |
| Layout Batching | Stationary-viewport batching for vertical & horizontal presenters + cache buffer | `5b08adb0e`, `0f75f72f7`, `d9586793c`, `f0ddce99b` | Skipped full realization passes while scroll offsets stay inside realized bounds; smooth reversing scrolls via opt-in `CacheLength`. |
| Collection Edits | In-place `RealizedStackElements` updates on `Add`, `Remove`, and `Move` | `e155bd2dd`, `3fda15eee` | Preserved realized rows and cells across collection mutations instead of full reset/recycle cascades. |
| First-Layout Columns | Resolved-width measurement, `INaturalWidthMeasureCache`, `IColumnLayoutBatch` | `577a6847c`, `241964fc8`, `c9d8319c4` | Eliminated unconstrained probe passes on Pixel/Star columns and collapsed per-row width commits into one batch per layout pass. |
| Steady-State Columns | Zero-allocation `CommitActualWidths()` skip | `c555db92c`, `3f27fbba9` (#53) | Skipped `LayoutInvalidated` and second measure passes when committed widths and min/max constraints did not change. |
| Column Geometry | Cumulative prefix-sum width cache + binary search + weak subscriptions | `1d3668d32` (#24) | 1,000-column lookup `1,594.04 ns` → `11.44 ns` (**139×**); far-column native scroll `425.02 μs` → `185.00 μs` (**-56.5%**). |

---

## 1. Constant-Time Element Recycling Lookup (`c5cea09ce`, `ae07498ce`)

### Bottleneck Before the Change
Upstream `TreeDataGridElementFactory` stored recycled controls in `Dictionary<object, List<Control>>`. Every `GetOrCreateElement(data, parent)` call performed up to two linear O(n) scans over the `List<Control>` (first searching for `e.Parent == parent`, then searching for a detached or reparentable element) and called `elements.RemoveAt(i)` (shifting elements). Under wide grids with hundreds of pooled cells, pool lookup scaled linearly with pool depth.

### Implementation
- Replaced `List<Control>` with a dedicated `RecyclePool` indexed by parent reference (`ConditionalWeakTable` / parent-keyed stack buckets plus a detached stack), making same-parent lookup and pop **O(1)** (`TryTake(parent, out var element)`).
- Only invalidates `parent` measure when `parent.IsMeasureValid && !IsParentLayouting(parent)`.
- In the Uno Platform / WinUI 3 port (`ae07498ce`), added `EmptyStackPool` to pool empty per-parent stacks instead of allocating a new `Stack<UIElement>` when buckets empty and refill:
  - `ElementFactoryBenchmarks.SameParentReuse` (`pool=1000`): **`40 B/op` → `0 B/op`** and **`0.318 μs/op` → `0.151 μs/op`**.

---

## 2. Retaining Recycled Rows and Subtrees Across Layout Passes (`304fff1de`, `475331b08`, `eb4603963`)

### Bottleneck Before the Change
When rows scrolled out of the realized window in Avalonia®, removing recycled `TreeDataGridRow` and cell controls from `VisualChildren` and `LogicalChildren` forced Avalonia® to run full logical/visual detachment (`OnDetachedFromLogicalTree`, `OnDetachedFromVisualTree`), detach `DynamicResource` subscriptions, and then re-apply every `ControlTheme` and `Style` selector from scratch on the next scroll step when the control was reused.

### Implementation
- **`TreeDataGridPresenterBase<TItem>` (`304fff1de`):** During normal layout recycling, realized controls that scroll out of view remain parented in `LogicalChildren` and `VisualChildren` with `IsVisible = false`. At the end of layout, `FinalizeRecycledElement(control)` runs so deferred cell state releases row models (preventing memory leaks) without tearing down the visual/logical subtree. Retained hidden controls are only trimmed from `VisualChildren`/`LogicalChildren` when their total count exceeds `Items.Count` (e.g., after the source shrinks).
- **Row Lifecycle Hooks (`475331b08`):** Introduced `TreeDataGridRowUnrealizeReason` (`Recycle` vs `ItemRemoved`) and protected lifecycle hooks on `TreeDataGridRow` so subclasses and presenters distinguish transient recycling from permanent removal.
- **Preserving Cell Subtrees on Detach (`eb4603963`):** In `TreeDataGridCellsPresenter.OnDetachedFromVisualTree`, deferred cell models are released via `RecycleDeferredCells()` while keeping cell controls parented inside the detaching row, avoiding redundant add/remove and style reapplication when an entire `TreeDataGrid` is detached and re-attached (for example, when switching tabs).

---

## 3. Direct Synchronous Cell Rebinding & Lifecycle Bracketing (`3ffc33520`, `7b03171d6`, `a4f83df29`)

### Bottleneck Before the Change
Recycling a row previously called `CellsPresenter.RecycleAllElements()`, returning every realized cell in the row to `TreeDataGridElementFactory`, tearing down its `TypedBindingExpression` and cell model, and then immediately fetching the same cells back out of the factory and constructing fresh cell models for the newly visible row index.

### Implementation
- **Direct Cell Rebinding (`3ffc33520`):** `TreeDataGridCellsPresenter` marks realized cells for in-place rebind (`_rebindRealizedCells`) when a row is unrealized for recycle. When the row is realized at a new `rowIndex`, `RebindRealizedCells()` updates existing visible cell controls in place across the same column slots without factory round-trips or tree mutations.
- **Binding Expression Retargeting (`7b03171d6`):** Added in-place root retargeting on `TypedBindingExpression<TIn, TOut>` and `IRows.RealizeCell` reuse paths so `TextCell`, `CheckBoxCell`, and `TemplateCell` retarget their existing binding subscriptions directly to the new row model.
- **Presentation Lifecycle Bracketing (`a4f83df29`):** Bracketed synchronous cell rebinding with `BeginRebind()` / `EndRebind(bool realized)` on `TreeDataGridCell`, ensuring cell styles, `CellClasses`, `CellTheme`, and template presenters do not perform wasted teardown/re-initialization between `Unrealize()` and `Realize()`.

---

## 4. Vertical & Horizontal Layout Batching and Row Buffer (`5b08adb0e`, `0f75f72f7`, `d9586793c`, `f0ddce99b`)

### Bottleneck Before the Change
Sub-row vertical scrolls and sub-column horizontal scrolls repeatedly ran full realization/recycle bookkeeping even when the set of visible row or column indexes had not changed. Reversing scroll direction by a single pixel immediately re-realized a just-recycled boundary row.

### Implementation
- **Redundant Layout Reduction (`5b08adb0e`):** Cached layout estimates and avoided redundant `InvalidateMeasure()` / realization passes when viewport geometry had not crossed an element boundary.
- **Vertical & Horizontal Batching (`0f75f72f7`, `d9586793c`):** Added realized-range containment checks in `RealizedStackElements`, `TreeDataGridPresenterBase`, `TreeDataGridRowsPresenter`, and `TreeDataGridColumnarPresenterBase` so scroll updates that remain strictly within the already-realized row/column bounds skip full realization churn.
- **Opt-In Row Virtualization Buffer (`f0ddce99b`):** Added configurable buffer length (`CacheLength`) in `TreeDataGridRowsPresenter` to pre-realize extra viewport fractions above and below the visible window, smoothing small reversing scrolls without repeated boundary churn.

---

## 5. Preserving Realized Elements Across Collection Edits & Moves (`e155bd2dd`, `3fda15eee`)

### Bottleneck Before the Change
`NotifyCollectionChangedAction.Add`, `Remove`, and especially `Move` previously caused presenters to discard and re-realize large portions of the visible viewport.

### Implementation
- **`RealizedStackElements` Incremental Edits (`e155bd2dd`):** Preserved unaffected realized controls across insertions and removals by shifting element index slots and calling `UpdateElementIndex` instead of recycling and recreating visible rows.
- **Move Preservation (`3fda15eee`):** Handled `NotifyCollectionChangedAction.Move` by relocating existing realized controls within `RealizedStackElements` and updating their indexes in place rather than recycling them.
- In the Uno Platform benchmark port (`ae07498ce`), combining move preservation with hot-path state caching cut `Virtualization.CollectionMoveBurst` from **`103.3 μs/op` → `60.7 μs/op` (-41%)**.

---

## 6. First-Layout Column Width Discovery & Steady-State Commit Skipping (`577a6847c`, `241964fc8`, `c9d8319c4`, `c555db92c`, `3f27fbba9`)

### Bottleneck Before the Change
On first layout, `TreeDataGridColumnarPresenterBase` measured every cell with `double.PositiveInfinity` width to discover natural sizes—even for fixed-pixel (`GridLength(120)`) and already-resolved Star columns—and then ran a full second measure pass on every row. Worse, each row independently invoked `columns.CommitActualWidths()` as soon as it finished measuring, triggering repeated width recomputations and invalidating previously measured rows whenever a later row was wider.

### Implementation
1. **Resolved-Width First Measure (`577a6847c`):** Introduced `IColumnMeasurementOptions.RequiresUnconstrainedWidthMeasurement`, which is `true` only when `Width`, `MinWidth`, or `MaxWidth` uses `GridUnitType.Auto`. Pixel and Star columns skip the unconstrained natural-width probe and measure directly at their resolved width.
2. **Natural-Width Caching (`241964fc8`):** Introduced `INaturalWidthMeasureCache` (`NaturalDesiredSize`) on `TreeDataGridCell` and `TreeDataGridColumnHeader` (invalidated automatically in `OnMeasureInvalidated()` and `Realize()`/`Unrealize()`) plus `IFinalMeasureSelector.NeedsFinalMeasure(...)` so unchanged natural measurements are reused without re-running `Measure` when column widths resolve.
3. **Batched Auto-Width Discovery (`c9d8319c4`):** Introduced `IColumnLayoutBatch` (`BeginActualWidthBatch()`, `EndActualWidthBatch()`, `RequestFinalMeasure()`) coordinated by `TreeDataGridRowsPresenter` and `ColumnListBase<TColumn>`. All realized rows contribute their natural sizes first, and `UpdateColumnSizes()` executes **once** at the end of the batch rather than once per row.
4. **Zero-Allocation Steady-State Skip (`c555db92c`, `3f27fbba9` PR #53):** `ColumnListBase<TColumn>.CommitActualWidths()` tracks `_columnWidthsDirty` and committed `(min, max)` constraint tuples. During steady-state scrolling when no width or constraint changed, `CommitActualWidths()` returns immediately with zero allocations and zero `LayoutInvalidated` notifications.

---

## 7. Shared Column Geometry Cache & Binary-Search Viewport Lookup (`1d3668d32`)

### Bottleneck Before the Change
`ColumnListBase<TColumn>` computed horizontal scroll positions (`GetEstimatedElementSizeU` and column-at-offset lookups) by iterating linearly from column `0` on every horizontal scroll step and viewport query. For wide tables (200–1,000 columns), scrolling near column 900 spent most of its time summing `ActualWidth` from column `0` to `900`.

### Implementation
- Cached cumulative prefix sums of committed column `ActualWidth` values and the running measured-width average per view inside `ColumnListBase<TColumn>`.
- Replaced linear scans with an **upper-bound binary search** (`O(log C)`) while preserving exact behavior for unknown (`NaN`) widths and zero-width column boundaries.
- Invalidation hooks into width commits, collection changes, and weak per-column property subscriptions so columns do not leak views.

### Measured Benchmark Results
From [SCROLL_RECYCLING_RESULTS.md](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/benchmarks/SCROLL_RECYCLING_RESULTS.md) (Apple M4, macOS, `.NET 8.0.19` ARM64, BenchmarkDotNet 0.15.8 & alternating AssemblyLoadContext runner):

**Direct Lookup (`ColumnGeometryBenchmarks.LocateViewport`, 0 B/op allocated):**

| Column Count | Baseline (Linear Scan) | Geometry Cache (Binary Search) | Speedup |
| --- | ---: | ---: | ---: |
| 20 columns | `41.63 ns` | `6.34 ns` | **6.6×** |
| 200 columns | `321.91 ns` | `10.51 ns` | **30.6×** |
| 1,000 columns | `1,594.04 ns` | `11.44 ns` | **139.3×** |

**Alternating Native Horizontal Scrolling (`VirtualizationBenchmarks`, 21 realized rows):**

| Workload | Baseline | Geometry Cache Only | Reduction |
| --- | ---: | ---: | ---: |
| Horizontal column scroll, 200 columns | `231.54 ± 4.73 μs` | `216.49 ± 11.20 μs` | **-6.5%** |
| Horizontal column scroll near col 900 (1,000 cols) | `425.02 ± 8.63 μs` | `185.00 ± 2.41 μs` | **-56.5%** |

*(Combined with horizontal `CellModelPool` recycling in [Optimizations: Cells, Bindings & Core](optimizations-cells-bindings-and-core.md), those same workloads drop further to **`183.67 μs` (-20.7%)** and **`159.48 μs` (-62.5%)** with **-38.9% / -41.0% fewer allocations**.)*

## Related

- [Optimizations: Cells, Bindings & Core](optimizations-cells-bindings-and-core.md)
- [Bug Fixes: Virtualization, Layout & Templates](bug-fixes-virtualization-layout-and-templates.md)
- [Architectural Issues in Avalonia®](framework-issues-avalonia.md)
- [Performance, Virtualization, and Realization](../advanced/performance-virtualization-and-realization.md)
