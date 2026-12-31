---
title: "Engineering: Optimizations, Bug Fixes & Framework Findings"
---

# Engineering: Optimizations, Bug Fixes & Framework Findings

This section tracks the engineering history of the independent TreeDataGrid repository after it forked and detached from the archived upstream repository (final upstream commit `914572f49`, 2025-10-13; first independent commit `6766c6cdf` / PR #1, 2026-03-03).

Across **237+ non-merge commits** from `v11.3.12` through `v12.2.0`, `v1.0.0`, and `v1.0.1`, TreeDataGrid evolved from a single-framework control into a multi-framework, benchmark-verified control suite targeting **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.A`) over the shared framework-neutral **`TreeDataGrid.Abstractions`** core.

## Articles in This Section

| Article | Scope |
| --- | --- |
| [Optimizations: Virtualization & Layout](optimizations-virtualization-and-layout.md) | O(1) recycling pools, retained hidden rows across layout passes, synchronous cell rebinding, vertical/horizontal layout batching, first-layout auto/star column measurement caches, `IColumnLayoutBatch`, and binary-search column geometry (`139×` lookup speedup, `-56.5%` far-column scroll latency). |
| [Optimizations: Cells, Bindings & Core](optimizations-cells-bindings-and-core.md) | Zero-JIT expression bindings, bounded horizontal `CellModelPool` (`-41%` scroll allocations), managed `TreeDataGridTemplateCell` / `TreeDataGridTextCell` fast paths, native `TreeDataGrid.Abstractions` sorting (`8.3×` faster, `-99.9%` allocations), and Uno Platform / WinUI 3 hot-path & custom Skia cell optimizations. |
| [Bug Fixes: Virtualization, Layout & Templates](bug-fixes-virtualization-layout-and-templates.md) | Complete post-fork log of template-cell `DataContext` & recycling fixes (`#20`, `#27`, `#61`, `#68`), variable-height `BringIntoView` & scroll anchoring (`#17`), logical-tree / `DynamicResource` membership, Auto/Star column sizing & fitting, Fluent/Fluent2 validation tooltips, automation peers, and declarative binding fixes. |
| [Bug Fixes: Core, Selection & Cross-Platform](bug-fixes-core-selection-and-uno.md) | Complete post-fork log of re-entrant hierarchical selection (`#23` / `#63`), selection path/anchor reconciliation across moves & replacements, September 2026 Core hierarchy/move/aliasing hardening (35+ commits), lazy-subtree move recursion fixes, and Uno Platform / WinUI 3 / WebAssembly fixes (`#26`). |
| [Architectural Issues in Avalonia®](framework-issues-avalonia.md) | Deep technical analysis of ten structural issues and runtime constraints encountered in the Avalonia® UI framework (`ContentPresenter.UpdateChild()` clearing `DataContext`, non-recycling `DataTemplate`, logical/visual detach cost, skip-measure clipping, shared-width layout coordination, `EffectiveViewportChanged` deferral, `TemplateBinding` overhead, `Expression.Compile()` JIT/AOT friction, `WeakEventHandlerManager` concurrency, and theme/extensibility fragility). |

## Post-Fork Engineering Timeline

| Phase | Period | Release Track | Key Engineering Milestones |
| --- | --- | --- | --- |
| **1. Bootstrap, Avalonia® 12 & Automation** | Mar–Apr 2026 | `v11.3.12` → `v12.0.0` | Independent packaging & GitHub Actions CI (`#1`), DocFX → Lunet docs migration (`#2`, `#4`, `#9`), Avalonia® 12 migration (`#3`, `#10`, `#14`), full UI Automation peer hierarchy (`#7`), and declarative XAML v12 columns & AOT binding accessors (`#11`, `#13`). |
| **2. Virtualization, Recycling & First-Layout Overhaul** | Aug 2026 | `v12.0.0.1` → `v12.0.0.6` | BenchmarkDotNet suite, zero-JIT bindings (`ef582530b`), O(1) `RecyclePool`, logical-tree preservation, retained hidden rows across layout passes, direct cell rebinding, vertical/horizontal layout batching, `INaturalWidthMeasureCache` + `IColumnLayoutBatch`, variable-height `BringIntoView` anchoring (`#17`), and template recycling (`#20`). |
| **3. Framework-Neutral Core, Geometry & Model Pooling** | Sep 2026 | `v12.0.0.7` | Extracted framework-neutral core (now `TreeDataGrid.Abstractions`) with zero UI dependencies (`#24`), native `Model` rendering without wrappers, binary-search `ColumnListBase` geometry cache (`1d3668d32`), bounded horizontal `CellModelPool` (`ff4660db7`), and 35+ Core move/selection/replacement invariant hardening commits. |
| **4. Avalonia® 12.2, Epic #34 & Community Fixes** | Nov–Dec 2026 | `v12.1.5` → `v12.2.0` → `v1.0.0` | Avalonia® 12.2 + Fluent2 validation tooltip fix (`#30`), NuGet Trusted Publishing (`#31`), independent package/namespace identity (`TreeDataGrid.Abstractions` + `TreeDataGrid.A`, `#44`, `#47`), Epic `#34` (`#48`–`#61`: declarative metadata, multi-column & tri-state sorting, two-way selection & `SourceReset`, `ScrollIntoView`, narrow-viewport fitting, row numbering/activation, themes, high-density cell recycling), and community fixes (`#15`, `#23`, `#27`, `#33`). |
| **5. Uno Platform 7.0, WinUI 3 & `v1.0.1`** | Dec 2026 | `v1.0.0` → `v1.0.1` | Full Uno Platform 7.0 + WinUI 3 port (`#26`) with paired native parity benchmarks, unified docs & per-package READMEs (`#65`–`#67`), `TreeDataGridTemplateCell` managed presenter `DataContext` fix (`#68`), and opt-in `buildTransitive` global alias targets. |

## Companion Benchmark Reports & Profiling Logs

Detailed raw measurements and framework-specific profiling writeups live alongside the benchmark suites in the repository:

- [Column Geometry & Horizontal Cell Recycling Results](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/benchmarks/SCROLL_RECYCLING_RESULTS.md) — alternating revision runner (`baseline` vs `geometry` vs `combined`) and `ColumnGeometryBenchmarks`
- [Native Core API Results](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/benchmarks/NATIVE_CORE_RESULTS.md) — legacy `Source` vs native `Model` paired vertical scroll, move burst, detach/reattach, and creation/layout measurements
- [MVVM Split Results](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/benchmarks/MVVM_SPLIT_RESULTS.md) — source-only sorting (`8.3×` speedup) and virtualization regression matrix
- [Uno Platform Performance Findings](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/docs/uno-performance-findings.md) — 12 Uno Platform Skia/WinUI architectural performance findings, paired native parity numbers (`Uno 7.0.65` vs `Avalonia® 12.2`), and custom `SKCanvasElement` cell measurements

## Related Documentation

- [Performance, Virtualization, and Realization](../advanced/performance-virtualization-and-realization.md)
- [Uno Platform & WinUI 3](../uno/)
- [Breaking Changes & v1.0 Migration](../breaking-changes-v12.md)
- [Diagnostics and Testing](../advanced/diagnostics-and-testing.md)
