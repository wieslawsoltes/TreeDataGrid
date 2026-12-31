---
title: "Bug Fixes: Virtualization, Layout, Templates & Editing"
---

# Bug Fixes: Virtualization, Layout, Templates & Editing

This article catalogs all post-fork bug fixes (`914572f49..HEAD`) affecting template cells, virtualization, scroll anchoring, `BringIntoView`, column layout, editing, themes, declarative XAML bindings, and UI Automation across TreeDataGrid (`TreeDataGrid.A` for Avalonia® 12.2+ and shared presentation contracts).

---

## 1. Template Cell & Managed Presenter Fixes

### 1.1 `ContentPresenter.UpdateChild()` Clearing `DataContext` on Initial Layout and Re-Attachment (`1600e24b8`, PR #68, `v1.0.1`)
- **Symptom:** In `1.0.0`, template cells on initial render (before any scrolling) or after logical-tree re-attachment (e.g., switching tabs) or exiting `:editing` bound against `TemplateCell` instead of the row item, leaving template bindings blank or logging binding errors.
- **Root Cause:** `TreeDataGridTemplateCell.MountManagedChild` mounted a materialized `Control` directly as `PART_ContentPresenter.Content` with `ContentTemplate = null`, called `UpdateChild()`, and then set `presenter.DataContext = value`. In Avalonia® 12, `ContentPresenter.OnAttachedToLogicalTree()` resets `_createdChild = false`, causing the next `ApplyTemplate()` → `UpdateChild()` during initial layout to execute `ClearValue(StyledElement.DataContextProperty)` whenever `ContentTemplate == null && Content is Control`.
- **Fix:** Mount recycled template children through a lightweight per-cell `ManagedChildDataTemplate : IRecyclingDataTemplate` while assigning `PART_ContentPresenter.Content = value`. Because `ContentTemplate != null`, `ContentPresenter.UpdateChild()` sets `presenter.DataContext = value` before attaching the child and preserves it across initial layout, explicit `UpdateChild()` calls, detach/re-attach cycles, editing round-trips, and scrolling—while keeping zero template rebuilds and zero clobbering of template-root `DataContext` bindings.
- **Regression Coverage:** `TreeDataGridTemplateCellTests` (initial layout, explicit `UpdateChild()`, detach/re-attach, root `DataContext` binding, edit round-trip, retained unrealized managed cell) and `CellRecyclingPerformanceTests`.

### 1.2 Clipped Recycled Template Text Inside `TreeDataGridExpanderCell` (`f1594eb42`, PR #27)
- **Symptom:** When an expander row recycled a template child whose new row had longer text than the previous occupant, the reused text stayed clipped to the previous occupant's arrange bounds.
- **Root Cause:** Reusing the same `Control` instance inside an enclosing `TreeDataGridExpanderCell` did not invalidate that child's measure, allowing Avalonia® layout's skip-measure path to reuse the previous arrange rect.
- **Fix:** Explicitly call `InvalidateMeasure()` on reused template controls across all three template recycling paths: unmanaged `ContentPresenter` (`ReattachableRecyclingDataTemplate.Build`), managed `IRecyclingDataTemplate`, and managed XAML `DataTemplate` (`TryUpdateRecycledChild`), plus matching invalidation in `TreeDataGrid.Uno`.
- **Regression Coverage:** `TreeDataGridTests_Hierarchical` covering all three recycling paths.

### 1.3 Stale `ContentTemplate` When Recycling Detached Cells Across Different Columns (`449b39380`, PR #20)
- **Symptom:** A detached `TreeDataGridTemplateCell` recycled into a different `TemplateColumn` rendered with the previous column's `ContentTemplate`.
- **Root Cause:** `TreeDataGridTemplateCell.OnAttachedToLogicalTree` guarded template resolution behind `if (ContentTemplate is null && DataContext is TemplateCell cell)`, skipping template refresh when the cell still held the prior column's template.
- **Fix:** Always resolve `cell.GetCellTemplate(this)` and `cell.GetCellEditingTemplate?.Invoke(this)` when attaching a realized `TemplateCell` to the logical tree.
- **Regression Coverage:** `TreeDataGridTemplateCellTests.Recycled_Cell_Uses_New_Columns_Template_When_Realized_While_Detached` and `TemplateColumnBugPage` sample.

### 1.4 Retained Unrealized Cleanup, Non-Match Type Cache Poisoning & Subclass `Match()` (`bcd04ab21`, `53aaf55ec` PR #61)
- **Symptoms:**
  - Unrealized retained template cells could pin old row models or fail to clear state when detached or when parent rows were removed (including expander-nested template cells).
  - Non-matching `DataTemplate` values (`DataType` mismatch) could poison `_lastMatchedContentType`, causing later non-matching items to bypass `Match()`.
  - `DataTemplate` subclasses overriding `Match(object?)` with value-dependent predicates were bypassed by fast-path type equality checks.
  - Setting `child.DataContext = value` directly in the initial PR #56 fast path overwrote `DataContext` bindings declared on the root element of a `<DataTemplate>`.
- **Fixes:**
  - Added `FinalizeUnrealize()` hooks on `TreeDataGridCell`, `TreeDataGridTemplateCell`, and `TreeDataGridExpanderCell` so removed/retired rows release model references cleanly while retained hidden cells keep their visual subtrees parented (`bcd04ab21`, `53aaf55ec`).
  - Restricted the `DataTemplate` type-cache fast path strictly to exact `template.GetType() == typeof(DataTemplate)` and reset `_lastMatchedContentType = null` on fallback so non-matching types never poison the cache (`53aaf55ec`).
  - Moved `DataContext` assignment off the child element onto `PART_ContentPresenter` (subsequently completed with `ManagedChildDataTemplate` in `1600e24b8`).

---

## 2. Virtualization, Scroll Anchoring & `BringIntoView` Fixes

| Fix | Commits / PRs | Root Cause & Resolution |
| --- | --- | --- |
| **Non-uniform / variable-height `BringIntoView` anchor jumps** | `ddc8b4371` (#17), `150b33b31` | Jumping to a far-off row with variable heights anchored from stale estimated coordinates or returned stale `DesiredSize` while waiting for the effective viewport update. Fixed realization anchor selection and added `EstimateDesiredSize(Orientation, itemCount)` while `_isWaitingForViewportUpdate` is active. |
| **Virtualization sizing, anchor drift & dynamic row height changes** | `2ee2cc173`, `a27d393d9` | When a realized row's height changed after initial measurement, `RealizedStackElements` could arrange from stale start offsets or lose scroll anchor alignment. Added `EstimateElementSizeU(Orientation)` and stabilized anchor preservation in `TreeDataGridPresenterBase` and `RealizedStackElements`. |
| **Unrealized row position estimates & unstable arrange offsets** | `a5db3ca86`, `5f5cd103f`, `f80d87024` | Unrealized row estimates drifted without an explicit anchor; `ArrangeOverride` could arrange from an unstable `_startU`; viewport estimation dropped current scroll offsets. Anchored unrealized position estimates, guarded unstable arrange passes, and retained scroll offsets in viewport calculations. |
| **Horizontal column viewport estimation** | `08ffeeeba` | Horizontal virtualization misestimated visible column ranges when some columns had `NaN` or `0` widths. Added `IColumnViewportEstimator` in `ColumnList` and ignored `NaN`/`<= 0` widths when computing measured-width averages. |
| **Logical-tree membership & `DynamicResource` propagation** | `a96ac8809`, `7cf33bf63` | Virtualized rows, cells, and presenters (`ColumnHeadersPresenter`, `RowsPresenter`, `CellsPresenter`) were added to `VisualChildren` without consistent `LogicalChildren` membership, breaking `DynamicResource` updates and logical-ancestor lookups. Synchronized `LogicalChildren` on `TreeDataGrid`, `TreeDataGridRow`, and `TreeDataGridPresenterBase`. |
| **Visual-detach recycling, retained index sync & collection edit refresh** | `be9b8b2c3`, `af904c0e5`, `35a5ce4d5`, `fb4cb1a3d` | Detaching a presenter from the visual tree left realized elements active; retained recycled elements could drift out of sync with collection indexes; collection edits failed to refresh affected realized slots. Recycled elements on visual detach, separated visual/logical preservation flags for detach vs layout recycling, synchronized retained indexes, and refreshed realized elements on collection edits. |
| **Detaching subscriptions on visual detach** | `d497877fd` | `TreeDataGrid`, `TreeDataGridRowsPresenter`, `TreeDataGridColumnHeadersPresenter`, and `TreeDataGrid.V12` held live event subscriptions (`LayoutInvalidated`, source events) after leaving the visual tree, leaking views. Scoped subscriptions strictly to `OnAttachedToVisualTree` / `OnDetachedFromVisualTree`. |

---

## 3. Column Sizing, Auto/Star Layout & Narrow-Viewport Fitting Fixes

| Fix | Commits / PRs | Root Cause & Resolution |
| --- | --- | --- |
| **Auto columns prioritized before Star sizing & `NaN` layout cycle** | `5cde02e30`, `77e2dc003` | Measuring Star columns before Auto columns resolved widths caused Star columns to starve Auto columns or loop on `NaN` `ActualWidth`. Fixed `ColumnBase<TModel>.CellMeasured` to return `MinActualWidth` for unresolved Star columns, initialized auto-constrained widths cleanly (`CoerceActualWidth(0)`), and stabilized `CommitActualWidths()`. |
| **Constrained Star redistribution on first layout** | `8ccbfcd56` | When a Star column hit `MinWidth` or `MaxWidth` during first layout, remaining Star columns did not receive the redistributed delta on the first pass. Fixed multi-pass Star redistribution in `ColumnList`. |
| **Column constraint alignment across column moves** | `581fae8e5` | Moving columns in `ColumnList` did not move the parallel `_committedConstraints` entries, leaving stale `(min, max)` bounds paired with the wrong column index. Synchronized `_committedConstraints` on move/insert/remove. |
| **Empty-state headers, narrow-viewport fitting & scroll layout passes** | `3f27fbba9` (#53), `933bf8611` (#60) | Empty sources collapsed column headers or prevented horizontal scrolling; narrow viewports clipped columns without shrinking proportionally. Kept column headers rendered with 0 rows, added iterative `TreeDataGridColumnFittingMode.FitToViewport`, fixed min/max clamping edge cases in PR #60, and skipped redundant scroll layout commits. |

---

## 4. Editing, Themes, Validation, Accessibility & Declarative Binding Fixes

- **Fluent / Fluent2 Validation Tooltips (`24c76fb37`, PR #30):** Avalonia® 12.2 replaced `TooltipDataValidationContentTemplate` / `TooltipDataValidationErrorTemplate` resource keys in `FluentTheme` / `Fluent2Theme` with a `TooltipDataValidationErrors` `ControlTheme`, causing validation tooltips on editing `TreeDataGridTextCell` controls to disappear. Moved the `DataValidationErrors` `Theme` setter directly onto `TextBox#PART_Edit` in `Generic.axaml` and added regression coverage in `TreeDataGridTextCellTests`.
- **Declarative XAML v12 Binding & Metadata Fixes (`831087fb1`, `ef6dc9711` PR #11, `9a5ec8487` PR #59):**
  - Fixed reflection/accessor binding paths, read-only property setters (preventing write-back crashes on get-only properties), declarative source tracking & disposal on `ItemsSource` replacement, live column metadata synchronization (`Header`, `Width`, `IsVisible`, `SortMemberPath`, `CanUserSortColumn`, `AllowTriStateSorting`), and shared `SortMemberPath` indicator synchronization plus click-toggle order (`4d825c953` PR #49, `8d1a2de7b` PR #50, `9a5ec8487` PR #59).
- **Enter & Space Cell Edit Gestures (`c2d67e8a8`, PR #62 / port of #33):** Added keyboard `Enter` and `Space` cell edit triggers alongside `F2` and `DoubleTap`, respecting `BeginEditGestures`, focus transitions, and disabled cells.
- **Per-Cell Disabling (`32b2f8d61`, PR #64 / issue #15):** Added `IsEnabledSelector` and `IsEnabledBinding` with live INPC updates, `:disabled` styling, edit cancellation when a cell becomes disabled mid-edit, and interactive gesture blocking.
- **Row Activation & Interactive Tap Isolation (`2fe364830` PR #54, `53aaf55ec` PR #61):** Prevented clicks on interactive child controls inside template cells (`Button`, `CheckBox`, `TextBox`, `ComboBox`, etc. or elements marked with `TreeDataGrid.IgnoreRowActivation="True"`) from spuriously firing `RowActivated` / `RowActivationCommand`.
- **UI Automation Peer Semantics (`0e149768b`, `8eac5c108`, PR #7, `53aaf55ec` PR #61):** Fixed `TreeDataGridRowAutomationPeer` `IToggleProvider`/`IValueProvider` semantics, gated `ISelectionProvider` exposure accurately for row vs cell selection mode, and added `TreeDataGridColumnHeaderAutomationPeer` sort/header metadata.
- **Avalonia® 12 API Migration & Test Parallelization (`d2cfbb44f` PR #3, `e602f0b3e` PR #10, `da0aff2e3`):** Migrated `PlatformSettings` access, visual root lookups, drag-drop APIs, and xUnit v3; disabled test parallelization in `TreeDataGridDemo.Tests` (matching `TreeDataGrid.A.Tests`) to prevent intermittent concurrency crashes inside the static Avalonia® `WeakEventHandlerManager`.

## Related

- [Bug Fixes: Core, Selection & Cross-Platform](bug-fixes-core-selection-and-uno.md)
- [Optimizations: Virtualization & Layout](optimizations-virtualization-and-layout.md)
- [Optimizations: Cells, Bindings & Core](optimizations-cells-bindings-and-core.md)
- [Architectural Issues in Avalonia®](framework-issues-avalonia.md)
