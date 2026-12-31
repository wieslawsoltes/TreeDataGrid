---
title: "Breaking Changes & v1.0 Migration"
---

# Breaking Changes & v1.0 Migration

TreeDataGrid `1.0.0` unifies **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.A`) over the shared framework-neutral **`TreeDataGrid.Abstractions`** core, introducing a XAML-first workflow and fluent source builders.

## Package & Namespace Changes

- **Uno Platform 7.0+**: install `TreeDataGrid.Uno` (`TreeDataGrid.Controls.Uno` root namespace).
- **WinUI 3 (Windows App SDK)**: install `TreeDataGrid.WinUI` (`TreeDataGrid.Controls.Uno` root namespace).
- **Avalonia® 12.2+**: replace legacy `11.x` / `12.x` packages with `TreeDataGrid.A` (`TreeDataGrid.Controls.A` root namespace, `avares://TreeDataGrid.A/Themes/Fluent.axaml`).
- **Shared Core**: replace the legacy `TreeDataGrid.Core` package with `TreeDataGrid.Abstractions` (`TreeDataGrid.Abstractions` namespace).

## API Changes

- Generic XAML column types were replaced by non-generic `TreeDataGrid*Column` types across both `TreeDataGrid.Controls.Uno` and `TreeDataGrid.Controls.A`.
- `ItemsSource` plus declarative columns is now a first-class setup path on Uno Platform, WinUI 3, and Avalonia®.
- Code-based sources support fluent builders such as `WithTextColumn`, `WithCheckBoxColumn`, `WithTemplateColumnFromResourceKeys`, and `WithHierarchicalExpanderTextColumn`.
- Column option classes moved to top-level `*CreateOptions` types and `CanUserResizeColumn` became `CanUserResize`.
- Text-column text search defaults to `true`.
- `SelectionMode`, two-way `SelectedItem`/`SelectedItems`, and control-level `SelectionChanged` were added directly on `TreeDataGrid`.
- Hierarchical row events use `TreeDataGridRowModelEventArgs`.
- Template-column text search uses `TextSearchBinding`.

## Typical Migrations

### Text columns

```csharp
source.WithTextColumn("Name", x => x.Name, o => o.Width = GridLength.Star);
```

### Check box columns

```csharp
source.WithCheckBoxColumn("Active", x => x.IsActive);
```

### Template columns

```csharp
// Uno Platform / WinUI 3
source.WithTemplateColumnFromResourceKeys("Status", "StatusCell", "StatusEditCell", o =>
{
    o.TextSearchBinding = new Microsoft.UI.Xaml.Data.Binding { Path = new Microsoft.UI.Xaml.PropertyPath("Name") };
});

// Avalonia
source.WithTemplateColumnFromResourceKeys("Status", "StatusCell", "StatusEditCell", o =>
{
    o.TextSearchBinding = new Avalonia.Data.Binding("Name");
});
```

### Hierarchical expander columns

```csharp
source.WithHierarchicalExpanderTextColumn(x => x.Name, x => x.Children, o =>
{
    o.HasChildren = x => x.HasChildren;
    o.IsExpanded = x => x.IsExpanded;
});
```

## XAML Migration

Declare columns directly on the control on Uno Platform, WinUI 3, and Avalonia®:

```xml
<TreeDataGrid ItemsSource="{Binding People}">
  <TreeDataGridTextColumn Header="Name"
                          Binding="{Binding Name}" />
</TreeDataGrid>
```

## Related

- [Uno Platform & WinUI 3](uno/)
- [Package and Assembly](reference/package-and-assembly.md)
- [Getting Started Overview](getting-started/overview.md)
- [Column Types](column-types.md)
- [Selection Modes](selection-modes.md)
