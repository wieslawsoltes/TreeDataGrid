---
title: "Bug Fixes: Core Data Engine, Selection & Cross-Platform"
---

# Bug Fixes: Core Data Engine, Selection & Cross-Platform

This article catalogs all post-fork bug fixes (`914572f49..HEAD`) in the shared framework-neutral **`TreeDataGrid.Abstractions`** data engine, selection models, hierarchical mutation invariants, and the **Uno Platform** / **WinUI 3** (`TreeDataGrid.Uno` / `TreeDataGrid.WinUI`) port.

---

## 1. Re-Entrant Hierarchical Selection & Event Snapshotting (`c3d033a42`, Issue #23 / PR #63)

### Symptom
Switching selection between hierarchical tree nodes when a `SelectionChanged` subscriber mutated selection re-entrantly (or read `DeselectedItems` asynchronously after commit) threw `ArgumentOutOfRangeException` inside `TreeSelectionModelBase`.

### Root Cause
1. `TreeSelectionModelBase.CommitOperation` called `_root.PruneEmptyChildren()` before nested re-entrant commits unwound, pruning child `TreeSelectionNode` entries out from under outer `SelectionChanged` listeners still reading `DeselectedItems` / `SelectedItems`.
2. In `TreeDataGrid.A`, invoking typed `SelectionChanged` before snapshotting untyped selection event args allowed a re-entrant typed handler to mutate selection or source items before untyped subscribers observed the transition.
3. `GetSelectedItemAt` indexed directly into child selection nodes without a fallback when a node had already been pruned post-commit.

### Fix (Applied to Both `TreeDataGrid.Abstractions` and `TreeDataGrid.A`)
- Tracked `_commitDepth` in `TreeSelectionModelBase.CommitOperation` and deferred `_root.PruneEmptyChildren()` until the outermost commit finishes (`_commitDepth == 0`).
- Snapshotted untyped selection event args before invoking typed `SelectionChanged` handlers in `TreeDataGrid.A`.
- Added a `TryGetItemAt` fallback in `GetSelectedItemAt` when a child selection node was already pruned.
- Added full regression coverage (`SelectionNodeSwitchRegressionTests` in both `TreeDataGrid.A.Tests` and `TreeDataGrid.Abstractions.Tests`) covering legacy `Source`, Core `Model`, re-entrant restore/cancel, and post-commit `DeselectedItems` access.

---

## 2. Selection Reconciliation, Moves, Replacements & Disabled Mode

| Fix | Commits / PRs | Root Cause & Resolution |
| --- | --- | --- |
| **Preserving selection & deep paths across collection moves** | `de9a3fedb`, `4b61968be`, `9849cbd40`, `b1dd567c8`, `b37c48856` | Collection `Move` operations (single-item and range moves, flat and hierarchical) previously dropped or mis-indexed selected descendants and primary selection. Fixed index remapping in `SelectionNodeBase`, `TreeSelectionNode`, and `TreeSelectionModelBase` across both single and multi-item moves and deep descendant paths. |
| **Selection anchors across moves and resets** | `c32670fa3`, `12568a90c`, `83a494608` | `AnchorIndex` could point to a stale index after a move or remain non-empty after a reset, corrupting subsequent `Shift+Click` range selections. Updated move remapping to preserve anchor identity, allowed explicit clearing of anchors, and cleared stale anchors on `Reset`. |
| **Selection updates on replacements** | `f93e335bb`, `2416bcaf4`, `5da9dec48` | Replacing items in a tree could leave stale child selection subtrees attached to the replaced parent index or fail to shift trailing selections when replacement counts differed (`oldCount != newCount`). Reset replaced subtrees, shifted trailing selections on unequal replacements, and reconciled replace anchors. |
| **Explicitly disabled selection (`SelectionMode.None`)** | `00ba3aa9d` | Setting selection to `null` / `None` caused sources to lazily recreate a default selection model on access. Preserved explicit disabled selection state in `FlatTreeDataGridSource` and `HierarchicalTreeDataGridSource`. |
| **Two-way `SelectedItem`/`SelectedItems`, `Ctrl/Cmd+A`, and `SourceReset` reconciliation** | `be37a4785` (#51), `933bf8611` (#60) | Re-binding or resetting a source lost selection or desynchronized two-way bound `SelectedItem`/`SelectedItems` collections. Implemented `PreserveSelectionOnSourceReset` reconciliation, re-entrancy guards, and `SelectionReconciliationTests` / `SelectionScrollLayoutReviewRegressionTests`. |

---

## 3. Framework-Neutral Core (`TreeDataGrid.Abstractions`) Hierarchy & Move Hardening Wave

During September 2026 (`4af6bc8a3` through `a981d8b48`, 35+ targeted commits), the shared framework-neutral data engine underwent exhaustive edge-case hardening so both Avalonia® (`TreeDataGrid.A`) and Uno Platform / WinUI 3 (`TreeDataGrid.Uno`, `TreeDataGrid.WinUI`) share identical, crash-free collection and hierarchy semantics:

### 3.1 Atomic Hierarchical Moves & Aliasing Safety
- **Atomic ordered moves (`fd33663c0`, `b93782c67`):** Guaranteed multi-row hierarchical moves validate all preconditions before mutating any collection (`29f325764`) and preserve relative row order.
- **Recursive / cyclic move rejection (`3474bf535`):** Rejected moving a parent row into one of its own descendants before mutating source collections.
- **Read-only, empty, and no-op moves (`189e7bccf`, `263884149`, `49f0cf9cf`):** Rejected read-only target/source collections cleanly without partial mutation; made empty and flat no-op moves completely side-effect free.
- **Aliased collections & shared row instances (`cb8d65da7`, `ebabeb1ae`, `f2f2d15cc`):** Handled trees where multiple parent nodes reference the same child collection instance or duplicate model references—tracking aliased row identity and rejecting cyclic aliased subtree destinations.
- **Unbounded lazy-subtree move recursion (`ae07498ce` PR #26):** Fixed `HierarchicalTreeDataGridSource.MoveRows` (`ContainsTargetCollection`), which previously walked unexpanded lazy child selectors recursively (e.g., an infinite or filesystem tree) and hung indefinitely when dropping `Inside` a lazy node. Added regression coverage in `TreeDataGrid.Abstractions.Tests`.

### 3.2 Collection Notifications, Replacements & Observer Lifetimes
- **Indexless `NotifyCollectionChangedEventArgs` (`a981d8b48`):** Collections emitting `Add`/`Remove`/`Replace` with `-1` starting indexes now degrade safely to `Reset` instead of throwing `ArgumentOutOfRangeException`.
- **Equal-size and unequal-size range replacements (`baa106715`, `cb773ab85`, `f2656709d`):** Forwarded equal-size replacements cleanly, refreshed replacement observers and identity maps, and hardened child collection refresh during range replacements.
- **Expander lifecycle & observer disposal (`fcf2831ff`, `92b94a923`, `8ccba9ded`, `b1377623a`, `7e6a829e8`, `fcef439e5`):** Fixed nested expansion observation, ensured expander column disposal detaches child observers, rebound child collections when a row's child collection property changes, rolled back cleanly when an expansion callback throws, and rejected invalid expander column replacements before mutation.
- **Row state & presentation recovery (`39766f469`, `7ff873747`, `4ba48e16a`, `b26105854`, `360c5d60a`, `681fefd30`, `4af6bc8a3`, `49da20c69`):** Preserved Core row identity and expansion state across moves (including plain `IList` flat-list moves), hardened projection edge cases, and fixed presentation recovery after rebinding or failed column operations (`5da9dec48`).

---

## 4. Uno Platform, WinUI 3 & WebAssembly Platform Fixes (`ae07498ce` PR #26)

Porting TreeDataGrid to Uno Platform 7.0 (`net10.0-desktop`, `net10.0-browserwasm`, `net10.0-windows10.0.26100`) and standalone WinUI 3 (`TreeDataGrid.WinUI`) surfaced and resolved several platform-specific bugs:

- **macOS Trackpad / AppKit Drag-and-Drop:** AppKit can report `IsLeftButtonPressed = false` during active drag-move pointer events; updated drag initiation to accept `IsInContact` and pass `PressedPoint` to `StartDragAsync` so row drag-and-drop works reliably on macOS desktop.
- **Wikipedia Image Decoding & Template Attachment:** Replaced a detached Skia `ImageBrush.SetSource` workaround in `OnThisDayArticle.Uno.cs` with unified `ImageOpened`/`ImageFailed` + `SetSourceAsync` handling so live-attached template images decode promptly instead of timing out after 15 seconds, and avoided destructive `Source` resets in `ArticleImage`.
- **WebAssembly Software Canvas Heap Growth (`EmccInitialHeapSize`):** Uno's software canvas renderer (used when a browser lacks WebGL) blits through a typed-array view of the WASM linear heap; heap growth mid-frame detaches the buffer and throws `InvalidStateError` (`SoftwareBrowserRenderer.blitSoftware`). Configured `EmccInitialHeapSize` to `268435456` (256 MB) in WASM sample apps and documented the requirement in [Uno Installation & Setup](../uno/installation-and-setup.md).
- **Trimmed WebAssembly Reflection-Free Sorting & Binding:** Made `PropertyPathComparer` trim-safe for `SortMemberPath` under `PublishTrimmed=true` with `TreeDataGrid.Binding.ReflectionEnabled=false` (verified by `TreeDataGrid.Uno.TrimTests` and browser Playwright runs across Chromium, Firefox, and WebKit).
- **WinUI / Uno XAML & `VisualStateManager`:** Moved `VisualStateManager.VisualStateGroups` to template roots in `Themes/Generic.xaml` because Uno's `VisualStateManager.GoToState` only resolves groups declared on the template root; added `buildTransitive/TreeDataGrid.Uno.targets` (and `TreeDataGrid.WinUI.targets`) to rewrite unprefixed XAML elements and `Style.TargetType` values cleanly for WinUI 3 and Uno markup compilers.
- **Files Sample & Platform Resilience:** Fixed `FilesPageViewModel` toggling between `CellSelection` and `FlatList` without invalid row-selection casts, kept `SelectionChanged` attached across mode toggles, disposed prior `FileSystemWatcher` instances on drive switch, and guarded inaccessible directories cleanly.
- **Security & Sample Fixes (`7e50241c5`, `548d5a23a`):** Upgraded vulnerable `Tmds.DBus.Protocol` dependency and restored Wikipedia API sample loading with compliant non-impersonating `User-Agent` headers.

## Related

- [Bug Fixes: Virtualization, Layout & Templates](bug-fixes-virtualization-layout-and-templates.md)
- [Optimizations: Cells, Bindings & Core](optimizations-cells-bindings-and-core.md)
- [Architectural Issues in Avalonia®](framework-issues-avalonia.md)
- [Uno Platform Performance Findings](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/docs/uno-performance-findings.md)
