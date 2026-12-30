---
title: "Expansion and Programmatic Navigation"
---

# Expansion and Programmatic Navigation

This guide focuses on hierarchical navigation and expansion control APIs.

## Expand/Collapse APIs

`HierarchicalTreeDataGridSource<TModel>` provides:

- `Expand(IndexPath)`
- `Collapse(IndexPath)`
- `ExpandAll()`
- `CollapseAll()`
- `ExpandCollapseRecursive(Func<TModel, bool>)`
- `ExpandCollapseRecursive(HierarchicalRow<TModel>, Func<TModel, bool>)`

Example:

```csharp
Source.Expand(new IndexPath(0));
Source.Expand(new IndexPath(0, 2));
Source.Collapse(new IndexPath(0, 1));
```

## Predicate Expansion

```csharp
Source.ExpandCollapseRecursive(model => model.Name.StartsWith("A"));
```

This is useful for search/filter style expansion.

## Expansion Events

Lifecycle events on source:

- `RowExpanding`
- `RowExpanded`
- `RowCollapsing`
- `RowCollapsed`

Use them for telemetry, lazy loading markers, or command state updates.

## Resolve Model by Path

```csharp
if (Source.TryGetModelAt(new IndexPath(0, 1, 3), out var model))
{
    // model found
}
```

Use this for actions driven from saved `IndexPath` values.

## Scroll Into View

`TreeDataGrid` exposes first-class `ScrollIntoView` overloads that work across `ItemsSource`, `Source`, and `Model` modes—even before the visual tree has completed its initial layout pass:

```csharp
// Scroll by model instance (automatically expands collapsed ancestors in hierarchical sources)
grid.ScrollIntoView(targetItem, focusRow: true);

// Scroll by model IndexPath
grid.ScrollIntoView(new IndexPath(0, 1, 3), focusRow: false);

// Scroll by displayed row index
grid.ScrollIntoView(displayedRowIndex);
```

Key guarantees:

- **Automatic ancestor expansion:** in hierarchical sources, `ScrollIntoView(item)` and `ScrollIntoView(IndexPath)` expand collapsed parent nodes on demand before computing the displayed row index.
- **Deferred realization:** if `RowsPresenter` is not yet realized or `ItemsSource` is still populating, the latest request supersedes any earlier pending request and retries automatically once layout, rows, or visual-tree attachment completes.
- **Safe focus behavior:** when `focusRow: true`, row focus is applied only if keyboard focus is already within the `TreeDataGrid` (preventing unwanted focus stealing from filter boxes or toolbars).

Low-level presenter navigation remains available when you already have a displayed index:

```csharp
var path = new IndexPath(0, 1, 3);
Source.Expand(path[..^1]);

var rowIndex = Source.Rows.ModelIndexToRowIndex(path);
if (rowIndex >= 0)
    grid.RowsPresenter?.BringIntoView(rowIndex);
```

## Parent/Child Navigation Helpers

`IndexPath` helpers:

- parent: `path[..^1]`
- child append: `path.Append(childIndex)`
- relationships: `IsAncestorOf`, `IsParentOf`

## Persist Expanded State

With `HierarchicalExpanderColumn<TModel>` use `isExpandedSelector` to bind expansion state to model property.

This is recommended when tree state should survive rebind/reload.

## Troubleshooting

- Feature behavior differs from expectations
Cause: one or more options in this scenario are configured differently (source type, column options, sort/selection/edit state).
Fix: compare your setup with the snippet in this article and verify runtime values on `Source`, `Columns`, and `Selection`.

- Data changes are not visible in UI
Cause: model or collection notifications are missing, or a replaced collection/source is not re-bound.
Fix: ensure `INotifyPropertyChanged`/`INotifyCollectionChanged` flow is active and reassign `Source` after replacing underlying collections.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalRow`1>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalRows`1>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpander>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderCell>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderColumn`1>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderRow`1>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderRowController`1>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.RowEventArgs`1>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.RowEventArgs>

## Related

- [Hierarchical Source Guide](sources-hierarchical.md)
- [Hierarchical Expander Column Guide](column-expander.md)
- [Indexing and Addressing](../concepts/indexing-and-addressing.md)
- [Troubleshooting Guide](troubleshooting.md)
