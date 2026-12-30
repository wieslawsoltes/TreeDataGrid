---
title: "Selection Internals and Batch Update"
---

# Selection Internals and Batch Update

This article explains TreeDataGrid selection contracts below the basic row/cell usage layer.

## Selection Stack

The internal stack has three levels:

1. Data model contracts:
   - [ITreeDataGridSelection](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridSelection)
   - [ITreeSelectionModel](xref:TreeDataGrid.Controls.A.Selection.ITreeSelectionModel)
2. Interaction adapter between control input and selection state:
   - [ITreeDataGridSelectionInteraction](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridSelectionInteraction)
3. Concrete models:
   - [`TreeSelectionModelBase<T>`](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1)
   - [TreeDataGridColumnSelectionModel](xref:TreeDataGrid.Controls.A.Selection.TreeDataGridColumnSelectionModel)

## Batch Update Semantics

Use batching when applying many selection changes.

Two public patterns:

- `BeginBatchUpdate()` / `EndBatchUpdate()` on [ITreeSelectionModel](xref:TreeDataGrid.Controls.A.Selection.ITreeSelectionModel)
- disposable [`TreeSelectionModelBase<T>.BatchUpdateOperation`](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1.BatchUpdateOperation) from `BatchUpdate()` on concrete model

### Example: Bulk Row Selection

```csharp
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Selection;

if (source.RowSelection is TreeDataGridRowSelectionModel<Person> rows)
{
    using var update = rows.BatchUpdate();

    rows.Clear();
    rows.Select(new IndexPath(0));
    rows.Select(new IndexPath(2));
    rows.Select(new IndexPath(4));
}
```

Batching delays expensive notifications and keeps selection-change events coherent.

## Index and Source Change Events

Key event args:

- [TreeSelectionModelIndexesChangedEventArgs](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelIndexesChangedEventArgs)
- [TreeSelectionModelSelectionChangedEventArgs](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSelectionChangedEventArgs)
- [`TreeSelectionModelSelectionChangedEventArgs<T>`](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSelectionChangedEventArgs`1)
- [TreeSelectionModelSourceResetEventArgs](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSourceResetEventArgs)

Important behavior:

- `SelectionChanged` can be skipped by source `Reset` semantics in `INotifyCollectionChanged` providers.
- Always pair `SelectionChanged` handling with `SourceReset` when you need durable consistency.

## Node-Level Infrastructure

[`SelectionNodeBase<T>`](xref:TreeDataGrid.Controls.A.Selection.SelectionNodeBase`1) manages range state for each tree level and updates selection ranges on source changes.

You usually do not instantiate it directly, but it is the core reason hierarchical selection remains stable across add/remove/replace operations.

## Column Selection Model

[ITreeDataGridColumnSelectionModel](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridColumnSelectionModel) and [TreeDataGridColumnSelectionModel](xref:TreeDataGrid.Controls.A.Selection.TreeDataGridColumnSelectionModel) represent selected columns and are composed by cell-selection logic.

## Troubleshooting

- Duplicate or noisy selection events
Cause: batch boundaries are missing during grouped updates.

- Selection disappears after source reset
Cause: consumer listens only to `SelectionChanged` and ignores `SourceReset`.

- Keyboard/pointer behavior differs after custom selection assignment
Cause: assigned selection does not implement [ITreeDataGridSelectionInteraction](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridSelectionInteraction).

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridColumnSelectionModel>
- <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridSelection>
- <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridSelectionInteraction>
- <xref:TreeDataGrid.Controls.A.Selection.ITreeSelectionModel>
- <xref:TreeDataGrid.Controls.A.Selection.SelectionNodeBase`1>
- <xref:TreeDataGrid.Controls.A.Selection.TreeDataGridColumnSelectionModel>
- <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1>
- <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1.BatchUpdateOperation>
- <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelIndexesChangedEventArgs>
- <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSelectionChangedEventArgs>
- <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSelectionChangedEventArgs`1>
- <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSourceResetEventArgs>

## Related

- [Selection Row](../guides/selection-row.md)
- [Selection Cell](../guides/selection-cell.md)
- [Selection Models](../concepts/selection-models.md)
- [Troubleshooting Guide](../guides/troubleshooting.md)
- [Namespace: TreeDataGrid.Controls.A.Selection](../reference/namespace-selection.md)
