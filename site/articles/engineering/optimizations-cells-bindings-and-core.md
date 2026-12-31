---
title: "Optimizations: Cells, Bindings, Core Engine & Cross-Platform"
---

# Optimizations: Cells, Bindings, Core Engine & Cross-Platform

This article documents every binding, cell-model pooling, high-density cell-control recycling, framework-neutral Core (`TreeDataGrid.Abstractions`), and Uno Platform / WinUI 3 optimization implemented since the independent fork (`914572f49..HEAD`).

## Summary Table

| Area | Optimization | Key Commits / PRs | Primary Impact |
| --- | --- | --- | --- |
| Bindings / AOT | `Compile(preferInterpretation: true)` & delegate `TypedBinding` factories | `ef582530b` | Eliminated runtime IL JIT emission during binding creation; unblocked NativeAOT & trimmed builds. |
| Horizontal Scrolling | Bounded `CellModelPool` (256 models, 32 LRU column buckets) | `ff4660db7` (#24) | Additional **-15.2% / -13.8%** latency on top of geometry cache (**-20.7% / -62.5%** combined); **-38.9% / -41.0%** managed allocations. |
| High-Density Cells (Avalonia®) | Managed `TreeDataGridTemplateCell` (`ManagedChildDataTemplate`), direct `TreeDataGridTextCell`, cached presenter refs, deferred `TreeDataGridRow` clear | `1b482c1e4` (#56), `53aaf55ec` (#61), `1600e24b8` (#68) | Zero XAML `DataTemplate` rebuilds & zero null `DataContext` cascades during scroll; `5,000`-row mixed scroll at `312.0 μs` / `163.95 KB`. |
| Core Engine (`TreeDataGrid.Abstractions`) | Compiled Core sorting accessors, retained view-owned columns across detach, `PropertyPathSubscription` & same-list move fast paths | `c7e35c21b`, `7db684b14`, `8a270d5b3`, `173891b94` | 1,000-row sort **`683.8 μs` / `3,145.9 KiB` → `82.61 μs` / `4.16 KiB` (8.3× faster, -99.87% allocs)**; detach/reattach regression eliminated (`1,099 μs` → `867 μs`). |
| Uno Platform & WinUI 3 | Uno 7.0.65 hot-path caching, `TreeDataGridCellContentPanel`, deferred reset visibility, `SkiaTextCell`, trim-safe binding plans | `ae07498ce` (#26) | `CollectionMoveBurst` **-41%** (`103.3 μs` → `60.7 μs`); Uno sorting **1.5–1.8×** faster; custom `SkiaTextCell` up to **5×** faster vertical scroll on auto-height rows. |

---

## 1. Eliminating Runtime Expression JIT in Bindings (`ef582530b`)

### Bottleneck Before the Change
`TypedBinding<TIn>`, `ExpressionChainVisitor<TIn>`, `ColumnBase<TModel, TValue>`, `CheckBoxColumn`, and `TreeDataGridExpressionHelper` compiled lambda expressions via `Expression.Compile()`. That invoked `System.Reflection.Emit` dynamic IL generation on the UI thread at startup / column creation and failed under NativeAOT (`PublishAot=true`) where dynamic codegen is unavailable.

### Implementation
- Switched expression compilation across `TypedBinding<TIn>`, `ExpressionChainVisitor<TIn>`, `CheckBoxColumn`, `ColumnBase<TModel, TValue>`, and `TreeDataGridExpressionHelper` to `Compile(preferInterpretation: true)`.
- Added `TypedBinding<TIn>.OneWay<TOut>(Func<TIn, TOut> read, Func<TIn, object>[] links)` so generated or hand-written delegate factories bypass expression trees altogether.
- Validated with `samples/TreeDataGridDemo/AotSmokeTest.cs` and `TypedBindingTests`.

---

## 2. Bounded Horizontal Cell-Model Pooling (`ff4660db7`)

### Bottleneck Before the Change
Even with O(log C) column geometry caching, scrolling horizontally across wide grids (200–1,000 columns) created and disposed a new `TextCell` or `CheckBoxCell` model—and its entire `TypedBindingExpression` subscription graph—for every realized row every time a column entered or left the horizontal viewport.

### Implementation
- Added `CellModelPool` and `IRecyclableCell` in `TreeDataGrid.Controls.A.Presentation` (native `Model` presentation path).
- Pools suspended `TextCell` and `CheckBoxCell` models per view, keyed by **column identity** (not column index, so insertions and reorders stay isolated).
- Enforces strict bounds: at most **256 pooled models** across at most **32 column buckets**, evicting least-recently-used buckets automatically and clearing the pool on presentation suspension, disposal, or column removal.
- While idle in the pool, `IRecyclableCell` disconnects property-path subscriptions and clears row/value references so removed rows are never pinned in memory; retargeting reuses the existing `TypedBindingExpression` and subscription objects.

### Measured Benchmark Results
From [SCROLL_RECYCLING_RESULTS.md](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/benchmarks/SCROLL_RECYCLING_RESULTS.md) (Apple M4, `.NET 8.0.19` ARM64):

| Workload | Baseline | Geometry Only | Geometry + `CellModelPool` | Combined Improvement |
| --- | ---: | ---: | ---: | ---: |
| Horizontal scroll, 200 cols (time) | `231.54 ± 4.73 μs` | `216.49 ± 11.20 μs` | `183.67 ± 3.22 μs` | **-20.7%** |
| Horizontal scroll, 200 cols (alloc) | `168.19 KiB` | `167.37 KiB` | `102.69 KiB` | **-38.9%** |
| Far-column scroll near col 900 (time) | `425.02 ± 8.63 μs` | `185.00 ± 2.41 μs` | `159.48 ± 1.44 μs` | **-62.5%** |
| Far-column scroll near col 900 (alloc) | `159.90 KiB` | `159.08 KiB` | `94.29 KiB` | **-41.0%** |

---

## 3. High-Density Cell Recycling Fast Paths (`1b482c1e4` PR #56, `53aaf55ec` PR #61, `1600e24b8` PR #68)

### Bottleneck Before the Change
Under dense grids mixing text, row-number, checkbox, and template columns, four hot-path costs dominated scroll frames in Avalonia®:
1. Avalonia® XAML `<DataTemplate>` does not implement `IRecyclingDataTemplate`, so `ContentPresenter` tore down and reconstructed template cell visual subtrees on every scroll recycle.
2. `TreeDataGridTextCell` wired multiple `TemplateBinding` subscriptions (`Text`, `TextTrimming`, `TextWrapping`, `TextAlignment`) on `PART_TextBlock` and looked up `PART_Edit` even on non-editing cells.
3. `TreeDataGridCell` re-parsed `CellClasses` strings and toggled CSS classes during synchronous same-column rebinds, while `TreeDataGridCellsPresenter` walked the visual tree to locate the owning `TreeDataGrid` and parent `TreeDataGridRowsPresenter` per cell.
4. `TreeDataGridRow.Unrealize()` cleared `DataContext = null` eagerly during transient recycle, firing an unnecessary `null` `DataContext` cascade right before the row was re-realized on the next line.

### Implementation
- **`TreeDataGridTemplateCell` (`ManagedChildDataTemplate` in `v1.0.1`):**
  - Removes default `Content`/`ContentTemplate` `TemplateBinding`s in [Generic.axaml](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/src/TreeDataGrid.A/Themes/Generic.axaml) so `TreeDataGridTemplateCell` manages `PART_ContentPresenter` directly (while automatically opting out if a custom `ControlTheme` sets `Content` explicitly).
  - Builds XAML `DataTemplate` and `IRecyclingDataTemplate` controls once, caches `_recycledChild`, and mounts it through a lightweight per-cell `ManagedChildDataTemplate : IRecyclingDataTemplate` while assigning `PART_ContentPresenter.Content = value`.
  - On scroll recycle, updating `presenter.Content = newValue` updates `presenter.DataContext` directly with **zero template rebuilds**, **zero visual/logical tree detach/reattach**, **zero null `DataContext` cascades**, and **full immunity** to Avalonia® 12 `ContentPresenter.UpdateChild()` clearing `DataContext`.
  - Preserves full fallback behavior for non-matching `DataType` predicates, `DataTemplate` subclasses with custom `Match()`, raw `Control` values, and `:editing` mode.
- **`TreeDataGridTextCell`:** Updates `PART_TextBlock` directly from `TreeDataGridTextCell` without per-property `TemplateBinding` subscriptions and resolves `PART_Edit` lazily only when entering `:editing`.
- **`TreeDataGridCell`:** Uses `IsRebinding` (bracketed by `BeginRebind()` / `EndRebind()`) to avoid redundant `CellClasses` string splitting/class toggling and `CellTheme` churn on same-column rebinds.
- **`TreeDataGridCellsPresenter`:** Caches owning `TreeDataGrid` and parent `TreeDataGridRowsPresenter` references on tree attachment and hoists selection model lookup outside `RebindRealizedCells` loops.
- **`TreeDataGridRow`:** Defers `DataContext = null` on transient `Unrealize()` until `FinalizeUnrealize()` or `UnrealizeOnItemRemoved()`.

### Measured Benchmark Results (`v1.0.1`, Apple M3 Pro, `.NET 8.0.33` ARM64)
- **`HighDensityScrollingBenchmarks.Scroll_5000_Mixed_Rows`** (5,000 rows, 5 mixed columns including `RowNumberColumn`, `TextColumn`, `TemplateColumn`, `CheckBoxColumn`, 40 scroll steps): **`312.0 μs/step`**, **`163.95 KB`**, `Gen0 19.9219`, `Gen1 6.2500`.
- **`TemplateCellRecyclingBenchmarks`**: `SameTemplateProvider` **`3.25 KB/op`** (`Gen0 0.3906`), `AlternatingTemplateProviders` **`3.36 KB/op`** (`Gen0 0.4063`).

---

## 4. Framework-Neutral Core (`TreeDataGrid.Abstractions`) & Native `Model` Optimizations (`c7e35c21b`, `7db684b14`, `8a270d5b3`, `173891b94`)

### Key Optimizations
1. **Compiled Core Sorting Accessors (`c7e35c21b`, `7db684b14`):**
   - Replaced interpreted reflection/expression per-comparison overhead with cached compiled Core accessors inside `TreeDataGrid.Abstractions`.
   - Measured in [MVVM_SPLIT_RESULTS.md](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/benchmarks/MVVM_SPLIT_RESULTS.md) (`NeutralSourceBenchmarks.SortThousandRows`):
     - Legacy source sort (1,000 rows): **`683.8 μs` / `3,145.9 KiB`**
     - Neutral Core sort (1,000 rows): **`82.61 μs` / `4.16 KiB`** — **8.3× faster** and **99.87% less memory allocated**!
2. **Retained View-Owned Columns & Cached Delegates Across Detach/Reattach (`7db684b14`):**
   - The initial native `Model` prototype recreated UI column presentations and binding delegates on every detach/reattach (`1,099 μs` / `908.75 KB` vs `858 μs` / `724.5 KB` legacy).
   - Caching compiled expression delegates reduced this to `944 μs` / `762.44 KB`; retaining view-owned column/layout objects across detach while suspending and resynchronizing Core subscriptions brought detach/reattach to parity (**`867 μs` vs `863 μs` (+0.4%)**, [NATIVE_CORE_RESULTS.md](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/benchmarks/NATIVE_CORE_RESULTS.md)).
   - Paired single-process vertical scroll confirmed steady-state parity (`34.977 μs` native vs `34.527 μs` legacy, identical `7,368.4 B` allocations).
3. **Subscription Overhead & Same-List Move Short-Circuit (`8a270d5b3`, `173891b94`):**
   - Streamlined `PropertyPathSubscription` in `TreeDataGrid.Abstractions` to reduce per-cell subscription allocations and detach overhead.
   - Short-circuited same-list hierarchical row moves in `HierarchicalTreeDataGridSource` to avoid full subtree scans when moving rows within the same parent collection.

---

## 5. Uno Platform & WinUI 3 Optimizations (`ae07498ce` PR #26)

Bringing the full control surface to **Uno Platform 7.0** (`Uno.WinUI 7.0.65`, `SkiaSharp 4.156.0`) and **WinUI 3** (`Windows App SDK 1.7+`) required dedicated UI-framework optimizations verified by both `benchmarks/TreeDataGrid.Uno.Benchmarks` and the paired `build/run-native-parity.py` harness:

- **`TreeDataGridCellContentPanel`:** Stretches `PART_Text` to its measured size and centers it directly in arrange so Uno `TextBlock.ArrangeOverride` does not re-parse `UnicodeText` on every vertically centered cell (avoiding double text layout on every recycled cell).
- **Deferred Row Visibility Collapse on `Reset`/`Replace` (`_deferResetVisibility`):** Keeping visible rows uncollapsed until layout rebinds them avoided Uno compositor damage-path (`SKPath.Op`) and `Visual` opacity/visibility invalidation cascades, speeding up Uno sorting by **1.5–1.8×**.
- **Hot-Path Caching & Header Sync Guard:** Cached hot visual, selection, and text `DependencyProperty` values, fast-pathed `VisualStateManager.GoToState` transitions, skipped redundant collapsed header `ScrollViewer.ChangeView` calls during vertical scrolls, and added `EmptyStackPool` to `TreeDataGridElementFactory`.
- **Eager Column Getter Compilation & Trim-Safe Binding Plans:** Compiles value getters when column presentations are created (reducing cold-JIT stalls during first scrolls) and supports zero-reflection trimmed WebAssembly builds (`TreeDataGrid.Binding.ReflectionEnabled = false`, trim-safe `PropertyPathComparer`).
- **Opt-In Custom Skia Cell Rendering (`SkiaTextCell`):** Demonstrated through the public `TreeDataGridElementFactory` extension point (`samples/TreeDataGridUnoShared/SkiaTextCells.cs`), reducing Uno vertical scroll time from `1.587 ms` → `0.738 ms` (allocation ratio `0.14×` vs Avalonia®) on fixed-height parity workloads, and up to `0.19×` template-cell time on auto-height rows.

For the full 12-item Uno Platform profiling report and suggested upstream Uno fixes, see [Uno Platform Performance Findings](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/docs/uno-performance-findings.md).

## Related

- [Optimizations: Virtualization & Layout](optimizations-virtualization-and-layout.md)
- [Bug Fixes: Virtualization, Layout & Templates](bug-fixes-virtualization-layout-and-templates.md)
- [Bug Fixes: Core, Selection & Cross-Platform](bug-fixes-core-selection-and-uno.md)
- [Architectural Issues in Avalonia®](framework-issues-avalonia.md)
