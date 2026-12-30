---
title: "Namespace: TreeDataGrid.Controls.A.Models.TreeDataGrid"
---

# Namespace: TreeDataGrid.Controls.A.Models.TreeDataGrid

This namespace contains the model-layer contracts and implementations for columns, cells, rows, hierarchy, sorting, and layout cooperation.

## Functional Groups

Use these groups to navigate the model-layer API by responsibility.

### Column Contracts and Bases

- [IColumn](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IColumn)
- [`IColumn<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IColumn`1)
- [`ColumnBase<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnBase`1)
- [`ColumnBase<TModel,TValue>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnBase`2)
- [IColumns](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IColumns)
- [`ColumnListBase<TColumn>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnListBase`1)
- [`ColumnList<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnList`1)
- [IColumnMeasurementOptions](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IColumnMeasurementOptions)
- [IUpdateColumnLayout](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IUpdateColumnLayout)

### Built-In Column Types and Options

- [`TextColumn<TModel,TValue>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TextColumn`2)
- [`TemplateColumn<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TemplateColumn`1)
- [`CheckBoxColumn<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.CheckBoxColumn`1)
- [`HierarchicalExpanderColumn<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalExpanderColumn`1)
- [`RowNumberColumn<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.RowNumberColumn`1)
- [`TextColumnOptions<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TextColumnOptions`1)
- [`TemplateColumnOptions<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TemplateColumnOptions`1)
- [`CheckBoxColumnOptions<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.CheckBoxColumnOptions`1)
- [`ColumnOptions<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnOptions`1)

### Cell Contracts and Implementations

- [ICell](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ICell)
- [ITextCell](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITextCell)
- [IExpanderCell](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderCell)
- [IExpanderCellPresentation](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderCellPresentation)
- [CheckBoxCell](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.CheckBoxCell)
- [`TextCell<T>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TextCell`1)
- [TemplateCell](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TemplateCell)
- [`ExpanderCell<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ExpanderCell`1)

### Row and Hierarchy Contracts

- [IRow](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IRow)
- [`IRow<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IRow`1)
- [IRows](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IRows)
- [ITreeDataGridRows](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITreeDataGridRows)
- [IIndentedRow](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IIndentedRow)
- [IModelIndexableRow](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IModelIndexableRow)
- [IExpander](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpander)
- [`IExpanderRow<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderRow`1)
- [`IExpanderRowController<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderRowController`1)
- [`IExpanderColumn<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderColumn`1)
- [`HierarchicalRow<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalRow`1)
- [`HierarchicalRows<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalRows`1)

### Selection/Search/Edit Helpers

- [BeginEditGestures](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.BeginEditGestures)
- [ICellOptions](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ICellOptions)
- [ITextCellOptions](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITextCellOptions)
- [ITemplateCellOptions](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITemplateCellOptions)
- [`ITextSearchableColumn<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITextSearchableColumn`1)

### Sorting, Drag, and Event Helpers

- [`SortableRowsBase<TModel,TRow>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.SortableRowsBase`2)
- [`AnonymousSortableRows<TModel>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.AnonymousSortableRows`1)
- [DragInfo](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.DragInfo)
- [RowEventArgs](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.RowEventArgs)
- [`RowEventArgs<TRow>`](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.RowEventArgs`1)

## Complete Type Index

| Type | Kind | Primary Article |
|---|---|---|
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.AnonymousSortableRows`1> | Class | [advanced/custom-rows-columns-pipeline.md](../advanced/custom-rows-columns-pipeline.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.BeginEditGestures> | Enum | [guides/editing-and-begin-edit-gestures.md](../guides/editing-and-begin-edit-gestures.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.CheckBoxCell> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.CheckBoxColumn`1> | Class | [guides/column-checkbox.md](../guides/column-checkbox.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.CheckBoxColumnOptions`1> | Class | [guides/column-checkbox.md](../guides/column-checkbox.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnBase`1> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnBase`2> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnListBase`1> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnList`1> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnOptions`1> | Class | [guides/sorting-and-column-widths.md](../guides/sorting-and-column-widths.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.DragInfo> | Class | [guides/drag-and-drop-rows.md](../guides/drag-and-drop-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ExpanderCell`1> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalExpanderColumn`1> | Class | [guides/column-expander.md](../guides/column-expander.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalRow`1> | Class | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalRows`1> | Class | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ICell> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ICellOptions> | Interface | [guides/editing-and-begin-edit-gestures.md](../guides/editing-and-begin-edit-gestures.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IColumn`1> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IColumn> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IColumnMeasurementOptions> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IColumns> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpander> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderCell> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderCellPresentation> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderColumn`1> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderRow`1> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderRowController`1> | Interface | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IIndentedRow> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IModelIndexableRow> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IRow`1> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IRow> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IRows> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITemplateCellOptions> | Interface | [guides/editing-and-begin-edit-gestures.md](../guides/editing-and-begin-edit-gestures.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITextCell> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITextCellOptions> | Interface | [guides/editing-and-begin-edit-gestures.md](../guides/editing-and-begin-edit-gestures.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITextSearchableColumn`1> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITreeDataGridRows> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IUpdateColumnLayout> | Interface | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.RowEventArgs`1> | Class | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.RowEventArgs> | Class | [guides/expansion-and-programmatic-navigation.md](../guides/expansion-and-programmatic-navigation.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.RowNumberColumn`1> | Class | [column-types.md](../column-types.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.SortableRowsBase`2> | Class | [advanced/custom-rows-columns-pipeline.md](../advanced/custom-rows-columns-pipeline.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TemplateCell> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TemplateColumn`1> | Class | [guides/column-template.md](../guides/column-template.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TemplateColumnOptions`1> | Class | [guides/column-template.md](../guides/column-template.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TextCell`1> | Class | [concepts/columns-cells-rows.md](../concepts/columns-cells-rows.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TextColumn`2> | Class | [guides/column-text.md](../guides/column-text.md) |
| <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.TextColumnOptions`1> | Class | [guides/column-text.md](../guides/column-text.md) |

## Related

- [Concepts: Columns, Cells, Rows](../concepts/columns-cells-rows.md)
- [Guides: Expansion and Programmatic Navigation](../guides/expansion-and-programmatic-navigation.md)
- [Advanced: Custom Rows and Columns Pipeline](../advanced/custom-rows-columns-pipeline.md)
- [API Coverage Index](api-coverage-index.md)
