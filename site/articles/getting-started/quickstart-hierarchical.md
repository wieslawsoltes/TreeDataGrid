---
title: "Quickstart: Hierarchical TreeDataGrid"
---

# Quickstart: Hierarchical TreeDataGrid

This quickstart shows both hierarchical setup styles across **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.A`). The key rule is identical on every platform: a hierarchical grid needs one expander column.

## Model

```csharp
using System.Collections.ObjectModel;

public class Person
{
    public string? Name { get; set; }
    public int Age { get; set; }
    public bool IsExpanded { get; set; }
    public ObservableCollection<Person> Children { get; } = new();
    public bool HasChildren => Children.Count > 0;
}
```

## XAML `ItemsSource` Setup (Uno Platform, WinUI 3, and Avalonia®)

```xml
<TreeDataGrid ItemsSource="{Binding People}">
  <TreeDataGridHierarchicalExpanderColumn Header="Name"
                                          ChildrenBinding="{Binding Children}"
                                          HasChildrenBinding="{Binding HasChildren}"
                                          IsExpandedBinding="{Binding IsExpanded}">
    <TreeDataGridTextColumn Binding="{Binding Name}" />
  </TreeDataGridHierarchicalExpanderColumn>
  <TreeDataGridTextColumn Header="Age"
                          Binding="{Binding Age}" />
</TreeDataGrid>
```

## Code `Source` Setup

Use the fluent source API (`TreeDataGrid.Abstractions` + `TreeDataGrid.Controls.Uno` or `TreeDataGrid.Controls.A`) when you need runtime features such as filtering or programmatic expand/collapse:

```csharp
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno; // or TreeDataGrid.Controls.A for Avalonia

Source = new HierarchicalTreeDataGridSource<Person>(People)
    .WithHierarchicalExpanderTextColumn(x => x.Name, x => x.Children, o =>
    {
        o.HasChildren = x => x.HasChildren;
        o.IsExpanded = x => x.IsExpanded;
    })
    .WithTextColumn(x => x.Age);

Source.Expand(new IndexPath(0));
```

## Next

- Explore Uno Platform specifics: [Uno Platform & WinUI 3](../uno/)
- Programmatically expand rows: [Expand and Collapse](../expand-and-collapse.md)
- Switch selection behavior: [Selection Modes](../selection-modes.md)
- Migrate older expander code: [Breaking Changes & v1.0 Migration](../breaking-changes-v12.md)
