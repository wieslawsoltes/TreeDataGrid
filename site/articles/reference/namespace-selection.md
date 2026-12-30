---
title: "Namespace: TreeDataGrid.Controls.A.Selection"
---

# Namespace: TreeDataGrid.Controls.A.Selection

This namespace contains row/cell selection models, interaction adapters, and event payloads.

## Functional Groups

This grouping separates contracts, concrete models, and event payloads.

### Shared Selection Contracts

- [ITreeDataGridSelection](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridSelection)
- [ITreeSelectionModel](xref:TreeDataGrid.Controls.A.Selection.ITreeSelectionModel)
- [ITreeDataGridSelectionInteraction](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridSelectionInteraction)

### Row Selection

- [ITreeDataGridRowSelectionModel](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridRowSelectionModel)
- [`ITreeDataGridRowSelectionModel<T>`](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridRowSelectionModel`1)
- [`TreeDataGridRowSelectionModel<TModel>`](xref:TreeDataGrid.Controls.A.Selection.TreeDataGridRowSelectionModel`1)

### Cell and Column Selection

- [ITreeDataGridCellSelectionModel](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridCellSelectionModel)
- [`ITreeDataGridCellSelectionModel<T>`](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridCellSelectionModel`1)
- [`TreeDataGridCellSelectionModel<TModel>`](xref:TreeDataGrid.Controls.A.Selection.TreeDataGridCellSelectionModel`1)
- [ITreeDataGridColumnSelectionModel](xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridColumnSelectionModel)
- [TreeDataGridColumnSelectionModel](xref:TreeDataGrid.Controls.A.Selection.TreeDataGridColumnSelectionModel)

### Tree Selection Internals

- [`SelectionNodeBase<T>`](xref:TreeDataGrid.Controls.A.Selection.SelectionNodeBase`1)
- [`TreeSelectionModelBase<T>`](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1)
- [`TreeSelectionModelBase<T>.BatchUpdateOperation`](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1.BatchUpdateOperation)

### Selection Events

- [TreeDataGridCellSelectionChangedEventArgs](xref:TreeDataGrid.Controls.A.Selection.TreeDataGridCellSelectionChangedEventArgs)
- [`TreeDataGridCellSelectionChangedEventArgs<T>`](xref:TreeDataGrid.Controls.A.Selection.TreeDataGridCellSelectionChangedEventArgs`1)
- [TreeSelectionModelIndexesChangedEventArgs](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelIndexesChangedEventArgs)
- [TreeSelectionModelSelectionChangedEventArgs](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSelectionChangedEventArgs)
- [`TreeSelectionModelSelectionChangedEventArgs<T>`](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSelectionChangedEventArgs`1)
- [TreeSelectionModelSourceResetEventArgs](xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSourceResetEventArgs)

## Complete Type Index

| Type | Kind | Primary Article |
|---|---|---|
| <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridCellSelectionModel`1> | Interface | [guides/selection-cell.md](../guides/selection-cell.md) |
| <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridCellSelectionModel> | Interface | [guides/selection-cell.md](../guides/selection-cell.md) |
| <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridColumnSelectionModel> | Interface | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridRowSelectionModel`1> | Interface | [guides/selection-row.md](../guides/selection-row.md) |
| <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridRowSelectionModel> | Interface | [guides/selection-row.md](../guides/selection-row.md) |
| <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridSelection> | Interface | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.ITreeDataGridSelectionInteraction> | Interface | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.ITreeSelectionModel> | Interface | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.SelectionNodeBase`1> | Class | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeDataGridCellSelectionChangedEventArgs`1> | Class | [guides/selection-cell.md](../guides/selection-cell.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeDataGridCellSelectionChangedEventArgs> | Class | [guides/selection-cell.md](../guides/selection-cell.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeDataGridCellSelectionModel`1> | Class | [guides/selection-cell.md](../guides/selection-cell.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeDataGridColumnSelectionModel> | Class | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeDataGridRowSelectionModel`1> | Class | [guides/selection-row.md](../guides/selection-row.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1.BatchUpdateOperation> | Struct | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1> | Class | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelIndexesChangedEventArgs> | Class | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSelectionChangedEventArgs`1> | Class | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSelectionChangedEventArgs> | Class | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |
| <xref:TreeDataGrid.Controls.A.Selection.TreeSelectionModelSourceResetEventArgs> | Class | [advanced/selection-internals-and-batch-update.md](../advanced/selection-internals-and-batch-update.md) |

## Related

- [Guides: Selection Row](../guides/selection-row.md)
- [Guides: Selection Cell](../guides/selection-cell.md)
- [Advanced: Selection Internals and Batch Update](../advanced/selection-internals-and-batch-update.md)
- [API Coverage Index](api-coverage-index.md)
