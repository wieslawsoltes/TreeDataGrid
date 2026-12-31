---
title: "Namespace: TreeDataGrid.Controls.Uno"
---

# Namespace: TreeDataGrid.Controls.Uno

`TreeDataGrid.Uno` (and the linked `TreeDataGrid.WinUI` library) exposes **11** public namespaces and **132** public types implementing the Uno Platform and WinUI 3 presentation layer over `TreeDataGrid.Abstractions`.

## Namespace Overview

| Namespace | Public Types | Responsibility |
|---|---:|---|
| `TreeDataGrid.Controls.Uno` | 45 | `TreeDataGrid` control, declarative XAML columns, fluent source extensions, sorting/selection/drag-drop/activation event args |
| `TreeDataGrid.Controls.Uno.Models.TreeDataGrid` | 35 | UI-typed column definitions (`TextColumn`, `CheckBoxColumn`, `TemplateColumn`, `RowNumberColumn`, `HierarchicalExpanderColumn`), cell models, and options |
| `TreeDataGrid.Controls.Uno.Primitives` | 18 | Virtualizing presenters (`TreeDataGridRowsPresenter`, `TreeDataGridCellsPresenter`, `TreeDataGridColumnHeadersPresenter`), `TreeDataGridRow`, `TreeDataGridCell`, specialized cell controls, `TreeDataGridElementFactory` |
| `TreeDataGrid.Controls.Uno.Presentation` | 15 | `TreeDataGridPresentation`, `TreeDataGridPresentationOptions<TModel>`, `CellColumnBase<TModel>`, `ValueCellColumn<TModel, TValue>`, row drag state |
| `TreeDataGrid.Controls.Uno.Automation.Peers` | 6 | UI Automation peers for grid, rows, cells, checkbox cells, and column headers |
| `TreeDataGrid.Controls.Uno.Data` | 4 | Native binding helpers and compiled property-path descriptors |
| `TreeDataGrid.Controls.Uno.Selection` | 3 | Uno/WinUI selection helpers and column-selection contracts |
| `TreeDataGrid.Controls.Uno.Experimental.Data` | 2 | Typed binding builders |
| `TreeDataGrid.Controls.Uno.Experimental.Data.Core` | 2 | Typed binding expression and lightweight observable primitives |
| `TreeDataGrid.Controls.Uno.Converters` | 1 | `IndentConverter` for hierarchical indentation |
| `TreeDataGrid.Controls.Uno.Data.Core.Parsers` | 1 | `ExpressionChainVisitor<T>` for expression-path parsing |

## Key Entry-Point Types

### Control & Declarative XAML Columns

- <xref:TreeDataGrid.Controls.Uno.TreeDataGrid>
- <xref:TreeDataGrid.Controls.Uno.TreeDataGridColumn>
- <xref:TreeDataGrid.Controls.Uno.TreeDataGridTextColumn>
- <xref:TreeDataGrid.Controls.Uno.TreeDataGridCheckBoxColumn>
- <xref:TreeDataGrid.Controls.Uno.TreeDataGridTemplateColumn>
- <xref:TreeDataGrid.Controls.Uno.TreeDataGridHierarchicalExpanderColumn>
- <xref:TreeDataGrid.Controls.Uno.TreeDataGridRowHeaderColumn>
- <xref:TreeDataGrid.Controls.Uno.TreeDataGridRowNumberColumn>
- <xref:TreeDataGrid.Controls.Uno.TreeDataGridSortDescription>
- <xref:TreeDataGrid.Controls.Uno.TreeDataGridSourceExtensions>

### Presentation & Custom Columns

- <xref:TreeDataGrid.Controls.Uno.Presentation.TreeDataGridPresentation>
- <xref:TreeDataGrid.Controls.Uno.Presentation.TreeDataGridPresentationOptions`1>
- <xref:TreeDataGrid.Controls.Uno.Presentation.CellColumnBase`1>
- <xref:TreeDataGrid.Controls.Uno.Presentation.ValueCellColumn`2>

### Primitives & UI Automation

- <xref:TreeDataGrid.Controls.Uno.Primitives.TreeDataGridElementFactory>
- <xref:TreeDataGrid.Controls.Uno.Primitives.TreeDataGridRow>
- <xref:TreeDataGrid.Controls.Uno.Primitives.TreeDataGridCell>
- <xref:TreeDataGrid.Controls.Uno.Primitives.TreeDataGridColumnHeader>
- <xref:TreeDataGrid.Controls.Uno.Automation.Peers.TreeDataGridAutomationPeer>

## Related

- [Uno Platform & WinUI 3](../uno/)
- [Namespace: TreeDataGrid.Abstractions](namespace-abstractions.md)
- [Package and Assembly](package-and-assembly.md)
- [API Coverage Index](api-coverage-index.md)
