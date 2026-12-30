---
title: "Namespace: TreeDataGrid.Abstractions"
---

# Namespace: TreeDataGrid.Abstractions

This framework-neutral namespace provides the primary data sources, indexing primitives, grid length definitions, and row-move enums with no UI framework dependency.

## Functional Groups

### Data Sources and Visitors

- [ITreeDataGridSource](xref:TreeDataGrid.Abstractions.ITreeDataGridSource)
- [`ITreeDataGridSource<TModel>`](xref:TreeDataGrid.Abstractions.ITreeDataGridSource`1)
- [`ITreeDataGridSourceVisitor<TResult>`](xref:TreeDataGrid.Abstractions.ITreeDataGridSourceVisitor`1)
- [`FlatTreeDataGridSource<TModel>`](xref:TreeDataGrid.Abstractions.FlatTreeDataGridSource`1)
- [`HierarchicalTreeDataGridSource<TModel>`](xref:TreeDataGrid.Abstractions.HierarchicalTreeDataGridSource`1)

### Indexing, Sizing, and View Adaptation

- [IndexPath](xref:TreeDataGrid.Abstractions.IndexPath)
- [CellIndex](xref:TreeDataGrid.Abstractions.CellIndex)
- [GridLength](xref:TreeDataGrid.Abstractions.GridLength)
- [GridUnitType](xref:TreeDataGrid.Abstractions.GridUnitType)
- [TreeDataGridItemsSourceView](xref:TreeDataGrid.Abstractions.TreeDataGridItemsSourceView)
- [`TreeDataGridItemsSourceView<T>`](xref:TreeDataGrid.Abstractions.TreeDataGridItemsSourceView`1)

### Row Move and Sorting Contracts

- [RowDropPosition](xref:TreeDataGrid.Abstractions.RowDropPosition)
- [RowMoveEffects](xref:TreeDataGrid.Abstractions.RowMoveEffects)
- [SortDescription](xref:TreeDataGrid.Abstractions.SortDescription)

## Complete Type Index

| Type | Kind | Primary Article |
|---|---|---|
| <xref:TreeDataGrid.Abstractions.CellIndex> | Struct | [concepts/indexing-and-addressing.md](../concepts/indexing-and-addressing.md) |
| <xref:TreeDataGrid.Abstractions.FlatTreeDataGridSource`1> | Class | [guides/sources-flat.md](../guides/sources-flat.md) |
| <xref:TreeDataGrid.Abstractions.GridLength> | Struct | [guides/sorting-and-column-widths.md](../guides/sorting-and-column-widths.md) |
| <xref:TreeDataGrid.Abstractions.GridUnitType> | Enum | [guides/sorting-and-column-widths.md](../guides/sorting-and-column-widths.md) |
| <xref:TreeDataGrid.Abstractions.HierarchicalTreeDataGridSource`1> | Class | [guides/sources-hierarchical.md](../guides/sources-hierarchical.md) |
| <xref:TreeDataGrid.Abstractions.ITreeDataGridSource> | Interface | [guides/sources-flat.md](../guides/sources-flat.md) |
| <xref:TreeDataGrid.Abstractions.ITreeDataGridSource`1> | Interface | [guides/sources-flat.md](../guides/sources-flat.md) |
| <xref:TreeDataGrid.Abstractions.ITreeDataGridSourceVisitor`1> | Interface | [advanced/custom-rows-columns-pipeline.md](../advanced/custom-rows-columns-pipeline.md) |
| <xref:TreeDataGrid.Abstractions.IndexPath> | Struct | [concepts/indexing-and-addressing.md](../concepts/indexing-and-addressing.md) |
| <xref:TreeDataGrid.Abstractions.RowDropPosition> | Enum | [guides/drag-and-drop-rows.md](../guides/drag-and-drop-rows.md) |
| <xref:TreeDataGrid.Abstractions.RowMoveEffects> | Enum | [guides/drag-and-drop-rows.md](../guides/drag-and-drop-rows.md) |
| <xref:TreeDataGrid.Abstractions.SortDescription> | Struct | [guides/sorting-and-column-widths.md](../guides/sorting-and-column-widths.md) |
| <xref:TreeDataGrid.Abstractions.TreeDataGridItemsSourceView> | Class | [guides/working-with-itemssourceview.md](../guides/working-with-itemssourceview.md) |
| <xref:TreeDataGrid.Abstractions.TreeDataGridItemsSourceView`1> | Class | [guides/working-with-itemssourceview.md](../guides/working-with-itemssourceview.md) |

## Related

- [Namespace: TreeDataGrid.Abstractions.Models](namespace-abstractions-models.md)
- [Namespace: TreeDataGrid.Abstractions.Selection](namespace-abstractions-selection.md)
- [Namespace: TreeDataGrid.Controls.A.Presentation](namespace-presentation.md)
- [Package and Assembly](package-and-assembly.md)
- [API Coverage Index](api-coverage-index.md)
