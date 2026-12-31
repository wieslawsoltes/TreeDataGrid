---
title: "Documentation"
---

# Documentation

TreeDataGrid targets **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.A`) on top of the shared framework-neutral **`TreeDataGrid.Abstractions`** core.

All UI packages support three complementary setup styles:

- `ItemsSource` plus declarative columns in XAML
- `Source` plus fluent column builders in code
- `Model` bound directly to a framework-neutral `TreeDataGrid.Abstractions` source (also accepted by `Source` on Uno Platform and WinUI 3)

Use the declarative XAML path when you want column definitions to live in markup. Use the `Source` or `Model` path when you need filtering, programmatic expand/collapse, or shared cross-framework ViewModels.

## Start Here

1. [Uno Platform & WinUI 3](uno/)
2. [Getting Started](getting-started/)
3. [Breaking Changes & v1.0 Migration](breaking-changes-v12.md)
4. [Column Types](column-types.md)
5. [Selection Modes](selection-modes.md)
6. [Sorting](sorting.md)
7. [Filtering](filtering.md)
8. [Expand and Collapse](expand-and-collapse.md)

## Common Tasks

- Set up Uno Platform or WinUI 3: [Uno Installation & Setup](uno/installation-and-setup.md)
- Install for Uno Platform, WinUI 3, or Avalonia®: [Installation](getting-started/installation/)
- Build a flat grid: [Quickstart: Flat](getting-started/quickstart-flat/)
- Build a hierarchical grid: [Quickstart: Hierarchical](getting-started/quickstart-hierarchical/)
- Learn declarative XAML usage: [XAML Overview](xaml/overview.md)
- Learn the shared architecture: [Concepts](concepts/)
- Read post-fork optimizations, bug fixes & Avalonia® architectural findings: [Engineering: Optimizations & Fixes](engineering/)
- Troubleshoot runtime behavior: [Guides](guides/)
