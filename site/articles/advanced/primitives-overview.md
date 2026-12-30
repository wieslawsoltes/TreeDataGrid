---
title: "Primitives Overview"
---

# Primitives Overview

This article covers the low-level visual primitives used by TreeDataGrid templates.

## Primitive Roles

- [TreeDataGridRow](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridRow): row container and row-level interaction surface.
- [TreeDataGridCell](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridCell): base for all cell visuals and edit lifecycle.
- [TreeDataGridTextCell](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridTextCell): text rendering and text edit presentation.
- [TreeDataGridCheckBoxCell](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridCheckBoxCell): bool/tri-state cell UI.
- [TreeDataGridTemplateCell](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridTemplateCell): template-driven cell with editing template support.
- [TreeDataGridExpanderCell](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridExpanderCell): indentation and expand/collapse affordance.
- [TreeDataGridColumnHeader](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridColumnHeader): header visual with sorting/resizing behavior.

## Important State and Pseudoclasses

- `TreeDataGridRow`: `:selected`
- `TreeDataGridCell`: `:selected`, `:editing`
- `TreeDataGridColumnHeader`: `:resizable`

These are the key hooks for high-performance styling.

## Editing Lifecycle at Cell Level

`TreeDataGridCell` manages:

- begin edit (gesture-dependent)
- commit (`EndEdit`) and cancel (`CancelEdit`)
- value synchronization to cell model
- `CellValueChanged` signal through owner grid

Begin-edit behavior is controlled by [BeginEditGestures](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.BeginEditGestures).

## Styling Example

```xml
<Style Selector="TreeDataGridRow:selected">
  <Setter Property="Background" Value="#1F3A5F"/>
</Style>

<Style Selector="TreeDataGridCell:editing">
  <Setter Property="Background" Value="#FFF6D5"/>
</Style>

<Style Selector="TreeDataGridColumnHeader:resizable">
  <Setter Property="Cursor" Value="SizeWestEast"/>
</Style>
```

## Interaction Notes

- [TreeDataGridRow](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridRow) detects pointer movement threshold and can start row drag.
- [TreeDataGridExpanderCell](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridExpanderCell) mirrors expansion state from [IExpanderCell](xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderCell).
- [TreeDataGridTemplateCell](xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridTemplateCell) manages focus transitions for editing content.

## Troubleshooting

- Editing template loses focus too early
Cause: editing content is hosted in popup or descendant focus chain not tracked by custom template.

- Checkbox cell value appears stale
Cause: model does not implement expected property change notifications.

- Row drag starts unexpectedly
Cause: pointer movement exceeds drag threshold while selection gestures are active.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridRow>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridCell>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridTextCell>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridCheckBoxCell>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridTemplateCell>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridExpanderCell>
- <xref:TreeDataGrid.Controls.A.Primitives.TreeDataGridColumnHeader>

## Related

- [Performance, Virtualization, and Realization](performance-virtualization-and-realization.md)
- [Templates and Styling](../guides/templates-and-styling.md)
- [Editing and Begin Edit Gestures](../guides/editing-and-begin-edit-gestures.md)
- [TreeDataGrid Glossary](../concepts/glossary.md)
- [Namespace: TreeDataGrid.Controls.A.Primitives](../reference/namespace-primitives.md)
