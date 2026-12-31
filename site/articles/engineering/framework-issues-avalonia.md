---
title: "Architectural Issues and Constraints in Avalonia®"
---

# Architectural Issues and Constraints in Avalonia®

While optimizing and maintaining `TreeDataGrid.A` across Avalonia® 11.x and Avalonia® 12.2+, ten concrete architectural issues and framework constraints in Avalonia® repeatedly surfaced in profiling, bug investigations, and regression suites.

This document records each issue objectively—citing the exact Avalonia® types, methods, and lifecycle behaviors observed (verified against `Avalonia.Controls` `12.2.0`)—alongside how TreeDataGrid mitigates it and what upstream changes in Avalonia® would eliminate the friction for all virtualized controls.

> **Companion Cross-Framework Report:** For the equivalent 12-item architectural analysis of **Uno Platform** (`UnicodeText` shaping, `TextBlock.ArrangeOverride` re-parsing, `Visual.InvalidatePaint` / `SetMatrixDirty`, `ScrollViewer.ChangeView`, macOS accessibility, `VisualTreeHelper.GetChild` O(n²), etc.), see [Uno Platform Performance Findings](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/docs/uno-performance-findings.md).

## Summary Matrix

| # | Architectural Issue in Avalonia® | Framework Surface | Impact on Virtualized Grids | TreeDataGrid Mitigation |
| --- | --- | --- | --- | --- |
| 1 | `ContentPresenter.UpdateChild()` clears `DataContext` when `ContentTemplate == null && Content is Control` and resets `_createdChild` on logical attach | `ContentPresenter.UpdateChild`, `OnAttachedToLogicalTree`, `ApplyTemplate` (`sealed`), `internal SetContentWithDataContext` | Broke managed template-cell recycling on initial layout, tab switches, and edit round-trips (`v1.0.0` → fixed in `v1.0.1` PR #68). | Mount recycled child through per-cell `ManagedChildDataTemplate : IRecyclingDataTemplate` with `presenter.Content = rowValue`. |
| 2 | XAML `DataTemplate` does not implement `IRecyclingDataTemplate` | `Avalonia.Markup.Xaml.Templates.DataTemplate`, `ContentPresenter.CreateChild` | Destroys and rebuilds entire template visual subtrees on every scroll recycle when bound via `ContentTemplate`. | Managed `TreeDataGridTemplateCell` fast path caches built XAML `DataTemplate` child and reuses it in place (`#56`, `#61`, `#68`). |
| 3 | No lightweight "parked / hidden visual slot" primitive without full logical/style teardown | `Visual.VisualChildren`, `LogicalChildren`, `DynamicResource`, `ControlTheme` styling | Detaching recycled rows/cells tears down `DynamicResource` and reapplies all styles on reuse; omitting `LogicalChildren` breaks `DynamicResource`. | Keep recycled rows/cells parented in both `LogicalChildren` and `VisualChildren` with `IsVisible = false`; finalize deferred models separately (`a96ac8809`, `304fff1de`, `eb4603963`). |
| 4 | Skip-measure optimization can clip text on reused nested template children | `Layoutable.Measure`, `TreeDataGridExpanderCell` → `TreeDataGridTemplateCell` | Longer text after a shorter recycled occupant remains clipped to the prior arrange rect inside expander cells (`#27`). | Call `_recycledChild.InvalidateMeasure()` explicitly on every template reuse path (`f1594eb42`). |
| 5 | No multi-pass shared-column-width coordination protocol across sibling presenters | `Layoutable.MeasureOverride`, `ColumnHeadersPresenter`, sibling `CellsPresenter`s | Per-row `CommitActualWidths()` causes quadratic re-measurement; Auto/Star interaction risks `NaN` layout cycles and double probes on fixed columns. | Custom `IColumnMeasurementOptions`, `INaturalWidthMeasureCache`, `IFinalMeasureSelector`, and `IColumnLayoutBatch` (`577a6847c`, `241964fc8`, `c9d8319c4`, `5cde02e30`). |
| 6 | Deferred `EffectiveViewportChanged` vs variable-height `BringIntoView` | `Layoutable.EffectiveViewportChanged`, `ScrollViewer`, `BringIntoView` | Jumping to unrealized variable-height rows loses anchor accuracy or stalls when desired extent shifts mid-jump (`#17`). | Two-phase `_isWaitingForViewportUpdate` handshake, `EstimateDesiredSize`, and `ValidateStartU` anchoring (`ddc8b4371`, `150b33b31`, `2ee2cc173`, `a27d393d9`). |
| 7 | Per-property `TemplateBinding` & `StyledProperty` event-arg overhead in dense cells | `TemplateBinding`, `AvaloniaObject.SetValue`, `AvaloniaPropertyChangedEventArgs<T>` | High per-cell subscription and allocation cost during 5,000-row / 64-column scrolling. | Manage `PART_TextBlock` and `PART_ContentPresenter` directly in code; skip unused `PART_Edit` lookups; defer `DataContext = null` on transient recycle (`#56`, `#61`). |
| 8 | `Expression.Compile()` dynamic IL JIT overhead and NativeAOT incompatibility | `System.Linq.Expressions.Expression.Compile()`, reflection bindings | Dynamic codegen stalls column startup and breaks under `PublishAot=true`. | Use `Compile(preferInterpretation: true)`, delegate factories (`TypedBinding<TIn>.OneWay(Func, Func[])`), and explicit binding accessors (`ef582530b`, `#11`). |
| 9 | Global static `WeakEventHandlerManager` concurrency hazard in parallel test runs | `Avalonia.Utilities.WeakEventHandlerManager` | Intermittent `InvalidOperationException` / collection-modified failures across parallel xUnit test collections. | Set `[assembly: CollectionBehavior(DisableTestParallelization = true)]` in headless test assemblies (`da0aff2e3`). |
| 10 | Silent `ControlTheme` resource key breaks across minor releases & non-extensible `ContentPresenter` | `FluentTheme` / `Fluent2Theme` `DataValidationErrors`, `ContentPresenter` | Avalonia® 12.2 broke editing validation tooltips by retiring `TooltipDataValidationContentTemplate` / `ErrorTemplate` (`24c76fb37`); `sealed ApplyTemplate()` blocks clean presenter subclassing. | Target `TooltipDataValidationErrors` `ControlTheme` directly on `PART_Edit`; rely on public `IRecyclingDataTemplate` contracts instead of subclassing `ContentPresenter`. |

---

## 1. `ContentPresenter.UpdateChild()` Unconditionally Clears `DataContext` for `Control` Content

### Observed Framework Behavior (`Avalonia.Controls` `12.2.0`)
In `Avalonia.Controls.Presenters.ContentPresenter`:
- `OnAttachedToLogicalTree` unconditionally resets `_createdChild = false` and calls `InvalidateMeasure()`.
- `ApplyTemplate()` is `public sealed override` and calls `UpdateChild()` whenever `!_createdChild && IsAttachedToLogicalTree`.
- Inside `UpdateChild(object? content)`:
  ```csharp
  if (overrideDataContext.Item1)
  {
      base.DataContext = overrideDataContext.Item2;
  }
  else if (contentTemplate != null || !(content is Control))
  {
      base.DataContext = content;
  }
  else
  {
      ClearValue(StyledElement.DataContextProperty);
  }
  ```
- Furthermore, `SetContentWithDataContext(object? content, object? dataContext)` is `internal`—and even if it were public, `_overrideDataContext` is one-shot and cleared immediately, so the subsequent `OnAttachedToLogicalTree()` → `ApplyTemplate()` → `UpdateChild()` still falls into `ClearValue(DataContextProperty)`.

### Why This Hurts Virtualized Controls
Any control that pre-builds or pools a `Control` child and mounts it directly into `PART_ContentPresenter.Content` (with `ContentTemplate = null`) while setting `presenter.DataContext = rowItem` will have `presenter.DataContext` silently wiped on initial layout, after tab switches, or after exiting edit mode—causing the child to inherit the cell control's own `DataContext` (`TemplateCell`) instead of the row model (`PR #68`, `v1.0.1`). Setting `child.DataContext = rowItem` directly is not a safe substitute because it overwrites `DataContext="{Binding ...}"` declared on the root element of a user's `<DataTemplate>`.

### TreeDataGrid Mitigation & Upstream Recommendation
- **Mitigation:** Mount the cached child via a lightweight `ManagedChildDataTemplate : IRecyclingDataTemplate` while assigning `presenter.Content = rowItem`, keeping `contentTemplate != null` so Avalonia® sets and preserves `presenter.DataContext = rowItem` on every `UpdateChild()` pass (`1600e24b8`).
- **Upstream Improvement:** Support a persistent explicit `DataContext` (or public recycling host API) on `ContentPresenter` that does not clear caller-assigned `DataContext` on logical re-attachment, or unseal child-hosting extension points.

---

## 2. XAML `DataTemplate` Does Not Implement `IRecyclingDataTemplate`

### Observed Framework Behavior
`Avalonia.Markup.Xaml.Templates.DataTemplate` implements `IDataTemplate`, not `IRecyclingDataTemplate`. In `ContentPresenter.CreateChild`, any template that does not implement `IRecyclingDataTemplate` unconditionally calls `dataTemplate.Build(content)` whenever `Content` changes, detaching the old visual subtree and instantiating a brand-new control tree.

### Impact & Mitigation
In virtualized lists and grids where a `<DataTemplate>` contains a `StackPanel`, icons, badges, or nested `Border`s, every single recycled scroll row pays full visual construction, style resolution, and binding creation costs. TreeDataGrid works around this in `TreeDataGridTemplateCell` by inspecting `template.GetType() == typeof(DataTemplate)` (excluding subclasses with custom `Match()` overrides), building the XAML subtree once, and reusing it across scroll recycles via `ManagedChildDataTemplate`.

---

## 3. No Built-In Lightweight Parking Mechanism for Virtualized Containers

### Observed Framework Behavior
In Avalonia®, removing a recycled row or cell from `VisualChildren` and `LogicalChildren` triggers full logical detachment (`OnDetachedFromLogicalTree`), tears down `DynamicResource` subscriptions, and forces complete `ControlTheme` / `Style` re-matching when re-added. Conversely, removing a control from `LogicalChildren` while keeping it in `VisualChildren` breaks `DynamicResource` propagation and logical-tree lookups (`a96ac8809`, `7cf33bf63`).

### Impact & Mitigation
To avoid severe scrolling and tab-switch stalls, `TreeDataGridPresenterBase` must retain recycled controls in **both** `LogicalChildren` and `VisualChildren` with `IsVisible = false`, then coordinate a separate `FinalizeRecycledElement` / `FinalizeUnrealize` phase to release row models without detaching the visual subtree (`304fff1de`, `eb4603963`). Downstream control authors also have to trim hidden controls manually when source counts shrink so pooled invisible children do not accumulate indefinitely.

---

## 4. Layout Skip-Measure on Reused Nested Template Children

### Observed Framework Behavior
When an already-measured template child (`TextBlock` or panel inside `TreeDataGridTemplateCell`, nested inside `TreeDataGridExpanderCell`) receives a new `DataContext` whose bound text is longer than the previous occupant, Avalonia® layout can skip re-measuring the reused control hierarchy if the enclosing expander cell's constraint appears unchanged, leaving the new text clipped to the previous occupant's arrange bounds (`f1594eb42` PR #27).

### Mitigation
TreeDataGrid explicitly invokes `InvalidateMeasure()` on every reused template child instance across all three recycling paths (`ReattachableRecyclingDataTemplate.Build` and both managed fast paths in `TreeDataGridTemplateCell`).

---

## 5. Missing Multi-Pass Shared-Column-Width Protocol Across Sibling Presenters

### Observed Framework Behavior
Avalonia® runs top-down `MeasureOverride` / `ArrangeOverride` per control without a built-in shared-column synchronization phase across a header presenter (`TreeDataGridColumnHeadersPresenter`) and `N` sibling row presenters (`TreeDataGridRowsPresenter` → `TreeDataGridCellsPresenter`).

### Impact & Mitigation
Without extra coordination:
- Every realized row independently calls `CommitActualWidths()`, causing O(rows × columns) width recomputations and invalidating earlier rows whenever a later row widens an `Auto` column.
- Unresolved `Auto` columns remaining `NaN` can trigger infinite layout cycles, and Star columns measured before Auto columns get starved (`5cde02e30`, `77e2dc003`, `8ccbfcd56`).
- Fixed-pixel and resolved Star columns pay an unnecessary unconstrained probe measure before their constrained pass.

TreeDataGrid mitigates this with four internal coordination contracts (`IColumnMeasurementOptions`, `INaturalWidthMeasureCache`, `IFinalMeasureSelector`, `IColumnLayoutBatch`) and zero-allocation dirty tracking in `ColumnListBase<TColumn>` (`577a6847c`, `241964fc8`, `c9d8319c4`, `c555db92c`).

---

## 6. Deferred `EffectiveViewportChanged` Handshake During Variable-Height `BringIntoView`

### Observed Framework Behavior
In Avalonia®, `ScrollViewer` delivers `EffectiveViewportChanged` asynchronously after layout/scroll updates rather than providing synchronous realized-bounds feedback when a virtualized presenter realizes an off-screen variable-height element whose actual height differs from the running estimate.

### Impact & Mitigation
Jumping directly to row `N` in a variable-height grid can overshoot, undershoot, or leave blank space until a second layout pass occurs. TreeDataGrid implements an explicit `_isWaitingForViewportUpdate` state machine, `EstimateDesiredSize(Orientation, itemCount)` during pending viewport updates, and `ValidateStartU` anchor reconciliation whenever realized row heights change (`ddc8b4371`, `150b33b31`, `2ee2cc173`, `a27d393d9`).

---

## 7. `TemplateBinding` Subscription and `StyledProperty` Notification Overhead in Dense Cells

### Observed Framework Behavior
Every `TemplateBinding` in a `ControlTemplate` allocates and maintains a property subscription per cell instance, and every `StyledProperty` mutation allocates an `AvaloniaPropertyChangedEventArgs<T>` object. In a 5,000-row or 64-column grid, multiplying 4–6 `TemplateBinding`s per cell across hundreds of realized cells adds measurable memory and CPU overhead during rapid scrolling.

### Mitigation
`TreeDataGridTextCell` and `TreeDataGridTemplateCell` manage `PART_TextBlock` and `PART_ContentPresenter` directly in C# when the default theme leaves those properties unbound, skip `PART_Edit` resolution until `:editing`, cache owning presenter references in `TreeDataGridCellsPresenter`, and defer `DataContext = null` on transient row recycles (`1b482c1e4` PR #56, `53aaf55ec` PR #61).

---

## 8. `Expression.Compile()` Runtime JIT Overhead and NativeAOT Friction

### Observed Framework Behavior
Traditional strongly-typed column APIs (`Expression<Func<TModel, TValue>>`) historically relied on `Expression.Compile()`, which emits dynamic IL via `Reflection.Emit` at runtime. This adds cold-start stalls on column construction and fails under NativeAOT (`PublishAot=true`).

### Mitigation
TreeDataGrid switched expression compilation to `Compile(preferInterpretation: true)`, added delegate-based `TypedBinding<TIn>.OneWay` overloads (`ef582530b`), compiled Core sorting accessors once per column (`8.3×` faster sorting), and supports explicit/trim-safe binding paths validated in `AotSmokeTest`.

---

## 9. Static `WeakEventHandlerManager` Concurrency Hazard in Parallel Tests

### Observed Framework Behavior
`Avalonia.Utilities.WeakEventHandlerManager` maintains process-wide static subscription state that is not safe under concurrent mutations from parallel xUnit test collections running in the same process, causing intermittent `InvalidOperationException` / collection-modified flakes during headless CI runs.

### Mitigation
Both `tests/TreeDataGrid.A.Tests` and `samples/TreeDataGridDemo.Tests` set `[assembly: CollectionBehavior(DisableTestParallelization = true)]` (`da0aff2e3`) to serialize headless UI tests within each assembly.

---

## 10. Silent `ControlTheme` Resource Key Breaks Across Minor Releases

### Observed Framework Behavior
When upgrading to Avalonia® `12.2.0`, `FluentTheme` and `Fluent2Theme` replaced the `TooltipDataValidationContentTemplate` and `TooltipDataValidationErrorTemplate` dynamic resource keys with a `TooltipDataValidationErrors` `ControlTheme`. Because `DynamicResource` lookups fail silently when a key is removed, editing cells lost validation tooltips with no compile-time or runtime error (`24c76fb37`, PR #30).

### Mitigation
TreeDataGrid migrated `TextBox#PART_Edit` in `Generic.axaml` to apply `Theme="{DynamicResource TooltipDataValidationErrors}"` directly on `DataValidationErrors` and added automated headless regression tests (`TreeDataGridTextCellTests`) that assert the validation tooltip theme resolves under live `FluentTheme` / `Fluent2Theme`.

---

## Cross-Framework Engineering Takeaway

Comparing the ten Avalonia® architectural findings above with the twelve Uno Platform findings in [Uno Platform Performance Findings](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/docs/uno-performance-findings.md) highlights why extracting **`TreeDataGrid.Abstractions`** paid off:

- **In Avalonia® (`TreeDataGrid.A`):** Rendering and text layout are already fast, so the primary friction points are container-recycling contracts (`ContentPresenter.UpdateChild()` clearing `DataContext`, non-recycling XAML `DataTemplate`, logical-tree retention vs style reapplication, skip-measure on reused children, and multi-pass width coordination).
- **In Uno Platform (`TreeDataGrid.Uno`):** The primary bottlenecks sit lower in the framework stack (`UnicodeText` per-value shaping, `TextBlock.ArrangeOverride` re-parsing, `Visual.InvalidatePaint` / `SetMatrixDirty` subtree invalidation on transform changes, `ScrollViewer.ChangeView` dispatcher locking, and always-on macOS accessibility).
- Keeping sorting, hierarchy, selection, and collection reconciliation inside zero-dependency **`TreeDataGrid.Abstractions`** lets every UI backend focus exclusively on its host framework's layout, composition, and recycling constraints.

## Related

- [Engineering: Optimizations & Fixes](./)
- [Optimizations: Virtualization & Layout](optimizations-virtualization-and-layout.md)
- [Optimizations: Cells, Bindings & Core](optimizations-cells-bindings-and-core.md)
- [Bug Fixes: Virtualization, Layout & Templates](bug-fixes-virtualization-layout-and-templates.md)
- [Bug Fixes: Core, Selection & Cross-Platform](bug-fixes-core-selection-and-uno.md)
- [Uno Platform Performance Findings](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/docs/uno-performance-findings.md)
