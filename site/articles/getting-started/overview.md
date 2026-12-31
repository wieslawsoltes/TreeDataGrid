---
title: "Getting Started with TreeDataGrid"
---

# Getting Started with TreeDataGrid

TreeDataGrid combines tree navigation and tabular columns in a single virtualized control for **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.A`), sharing the framework-neutral **`TreeDataGrid.Abstractions`** core.

There are three supported ways to configure the control:

- **`ItemsSource` plus declarative `TreeDataGrid*Column` elements in XAML** — keep column definitions, templates, sorting, and selection bindings in markup.
- **`Source` plus a `FlatTreeDataGridSource<TModel>` or `HierarchicalTreeDataGridSource<TModel>` built in code** — use fluent builders (`WithTextColumn`, `WithCheckBoxColumn`, `WithHierarchicalExpanderTextColumn`) when you need filtering, programmatic expand/collapse, or dynamic composition.
- **`Model` bound to a framework-neutral `TreeDataGrid.Abstractions` source** — share one ViewModel library across Uno Platform, WinUI 3, and Avalonia® with zero UI dependencies (on Uno Platform and WinUI 3, `Source` accepts `TreeDataGrid.Abstractions` sources directly too).

## Choose a Package

| Target Framework | Package | Root Namespace |
|---|---|---|
| **Uno Platform 7.0+** (Skia Desktop, WebAssembly, Windows App SDK) | `TreeDataGrid.Uno` | `TreeDataGrid.Controls.Uno` |
| **WinUI 3** (Windows App SDK) | `TreeDataGrid.WinUI` | `TreeDataGrid.Controls.Uno` |
| **Avalonia® 12.2+** | `TreeDataGrid.A` | `TreeDataGrid.Controls.A` |
| **Shared ViewModels / Core** | `TreeDataGrid.Abstractions` | `TreeDataGrid.Abstractions` |

## Useful Properties

- `ItemsSource`: binds a collection for declarative XAML columns
- `Source` / `Model`: binds a `FlatTreeDataGridSource<TModel>` or `HierarchicalTreeDataGridSource<TModel>`
- `SelectionMode`: chooses row or cell selection, with optional multiple selection
- `SelectedItem` / `SelectedItems`: two-way selection bindings directly on the control
- `CanUserResizeColumns`: controls column resizing
- `CanUserSortColumns` / `AllowTriStateSorting`: controls header-click sorting and tri-state sort cycling
- `AreAlternatingRowsEnabled` / `GridLinesVisibility` / `ColumnFittingMode`: built-in presentation options

## Recommended Path

1. [Uno Platform & WinUI 3](../uno/) *(for Uno Platform / WinUI 3 apps)*
2. [Installation](installation.md)
3. [Quickstart: Flat](quickstart-flat.md)
4. [Quickstart: Hierarchical](quickstart-hierarchical.md)
5. [Breaking Changes & v1.0 Migration](../breaking-changes-v12.md)
6. [Column Types](../column-types.md)

## Next

- If you are building for Uno Platform or WinUI 3, read [Uno Installation & Setup](../uno/installation-and-setup.md).
- If you are migrating older `11.x`/`12.x` packages, read [Breaking Changes & v1.0 Migration](../breaking-changes-v12.md) and [Package and Assembly](../reference/package-and-assembly.md).
- If you need filtering or programmatic tree operations, continue with [Filtering](../filtering.md) and [Expand and Collapse](../expand-and-collapse.md).
