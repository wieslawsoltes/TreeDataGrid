---
title: "Namespace: TreeDataGrid.Abstractions.Models"
---

# Namespace: TreeDataGrid.Abstractions.Models

This framework-neutral namespace contains column definitions, row/expander contracts, sortable row collections, and notification base classes used by `TreeDataGrid.Abstractions` sources.

## Functional Groups

### Column Contracts and Built-In Columns

- [IColumn](xref:TreeDataGrid.Abstractions.Models.IColumn)
- [`IColumn<TModel>`](xref:TreeDataGrid.Abstractions.Models.IColumn`1)
- [`IColumnVisitor<TModel,TResult>`](xref:TreeDataGrid.Abstractions.Models.IColumnVisitor`2)
- [`ColumnBase<TModel>`](xref:TreeDataGrid.Abstractions.Models.ColumnBase`1)
- [`ColumnList<TModel>`](xref:TreeDataGrid.Abstractions.Models.ColumnList`1)
- [`ColumnOptions<TModel>`](xref:TreeDataGrid.Abstractions.Models.ColumnOptions`1)
- [`ValueColumn<TModel,TValue>`](xref:TreeDataGrid.Abstractions.Models.ValueColumn`2)
- [`TextColumn<TModel,TValue>`](xref:TreeDataGrid.Abstractions.Models.TextColumn`2)
- [`CheckBoxColumn<TModel>`](xref:TreeDataGrid.Abstractions.Models.CheckBoxColumn`1)
- [`TemplateColumn<TModel>`](xref:TreeDataGrid.Abstractions.Models.TemplateColumn`1)
- [`HierarchicalExpanderColumn<TModel>`](xref:TreeDataGrid.Abstractions.Models.HierarchicalExpanderColumn`1)

### Rows, Hierarchy, and Sorting

- [IRow](xref:TreeDataGrid.Abstractions.Models.IRow)
- [`IRow<TModel>`](xref:TreeDataGrid.Abstractions.Models.IRow`1)
- [IRows](xref:TreeDataGrid.Abstractions.Models.IRows)
- [IIndentedRow](xref:TreeDataGrid.Abstractions.Models.IIndentedRow)
- [IModelIndexableRow](xref:TreeDataGrid.Abstractions.Models.IModelIndexableRow)
- [IExpander](xref:TreeDataGrid.Abstractions.Models.IExpander)
- [`IExpanderColumn<TModel>`](xref:TreeDataGrid.Abstractions.Models.IExpanderColumn`1)
- [`IExpanderRow<TModel>`](xref:TreeDataGrid.Abstractions.Models.IExpanderRow`1)
- [`IExpanderRowController<TModel>`](xref:TreeDataGrid.Abstractions.Models.IExpanderRowController`1)
- [`HierarchicalRow<TModel>`](xref:TreeDataGrid.Abstractions.Models.HierarchicalRow`1)
- [`HierarchicalRows<TModel>`](xref:TreeDataGrid.Abstractions.Models.HierarchicalRows`1)
- [`SortableRowsBase<TModel,TRow>`](xref:TreeDataGrid.Abstractions.Models.SortableRowsBase`2)
- [`AnonymousSortableRows<TModel>`](xref:TreeDataGrid.Abstractions.Models.AnonymousSortableRows`1)
- [RowEventArgs](xref:TreeDataGrid.Abstractions.Models.RowEventArgs)
- [`RowEventArgs<TRow>`](xref:TreeDataGrid.Abstractions.Models.RowEventArgs`1)

### Notification Base Types

- [NotifyingBase](xref:TreeDataGrid.Abstractions.Models.NotifyingBase)
- [`NotifyingListBase<T>`](xref:TreeDataGrid.Abstractions.Models.NotifyingListBase`1)
- [`ReadOnlyListBase<T>`](xref:TreeDataGrid.Abstractions.Models.ReadOnlyListBase`1)

## Complete Type Index

| Type | Kind | Primary Article |
|---|---|---|
| <xref:TreeDataGrid.Abstractions.Models.AnonymousSortableRows`1> | Class | [advanced/custom-rows-columns-pipeline.md](../advanced/custom-rows-columns-pipeline.md) |
| <xref:TreeDataGrid.Abstractions.Models.CheckBoxColumn`1> | Class | [guides/column-checkbox.md](../guides/column-checkbox.md) |
| <xref:TreeDataGrid.Abstractions.Models.ColumnBase`1> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Abstractions.Models.ColumnList`1> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Abstractions.Models.ColumnOptions`1> | Class | [guides/sorting-and-column-widths.md](../guides/sorting-and-column-widths.md) |
| <xref:TreeDataGrid.Abstractions.Models.HierarchicalExpanderColumn`1> | Class | [guides/column-expander.md](../guides/column-expander.md) |
| <xref:TreeDataGrid.Abstractions.Models.HierarchicalRow`1> | Class | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Abstractions.Models.HierarchicalRows`1> | Class | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Abstractions.Models.IColumn> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Abstractions.Models.IColumn`1> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Abstractions.Models.IColumnVisitor`2> | Interface | [advanced/custom-rows-columns-pipeline.md](../advanced/custom-rows-columns-pipeline.md) |
| <xref:TreeDataGrid.Abstractions.Models.IExpander> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Abstractions.Models.IExpanderColumn`1> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Abstractions.Models.IExpanderRow`1> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Abstractions.Models.IExpanderRowController`1> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Abstractions.Models.IIndentedRow> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Abstractions.Models.IModelIndexableRow> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Abstractions.Models.IRow> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Abstractions.Models.IRow`1> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Abstractions.Models.IRows> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Abstractions.Models.NotifyingBase> | Class | [advanced/custom-rows-columns-pipeline.md](../advanced/custom-rows-columns-pipeline.md) |
| <xref:TreeDataGrid.Abstractions.Models.NotifyingListBase`1> | Class | [advanced/custom-rows-columns-pipeline.md](../advanced/custom-rows-columns-pipeline.md) |
| <xref:TreeDataGrid.Abstractions.Models.ReadOnlyListBase`1> | Class | [advanced/custom-rows-columns-pipeline.md](../advanced/custom-rows-columns-pipeline.md) |
| <xref:TreeDataGrid.Abstractions.Models.RowEventArgs> | Class | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Abstractions.Models.RowEventArgs`1> | Class | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Abstractions.Models.SortableRowsBase`2> | Class | [advanced/custom-rows-columns-pipeline.md](../advanced/custom-rows-columns-pipeline.md) |
| <xref:TreeDataGrid.Abstractions.Models.TemplateColumn`1> | Class | [guides/column-template.md](../guides/column-template.md) |
| <xref:TreeDataGrid.Abstractions.Models.TextColumn`2> | Class | [guides/column-text.md](../guides/column-text.md) |
| <xref:TreeDataGrid.Abstractions.Models.ValueColumn`2> | Class | [guides/column-text.md](../guides/column-text.md) |

## Related

- [Namespace: TreeDataGrid.Abstractions](namespace-abstractions.md)
- [Namespace: TreeDataGrid.Controls.A.Presentation](namespace-presentation.md)
- [API Coverage Index](api-coverage-index.md)
