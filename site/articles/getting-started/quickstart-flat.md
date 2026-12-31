---
title: "Quickstart: Flat TreeDataGrid"
---

# Quickstart: Flat TreeDataGrid

This quickstart works identically on **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.A`): bind a collection to `ItemsSource` and declare columns directly in XAML, or build a shared `FlatTreeDataGridSource<TModel>` in code.

## Model

```csharp
public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int Age { get; set; }
    public bool IsActive { get; set; }
}
```

## View Model

```csharp
using System.Collections.ObjectModel;

public class MainViewModel
{
    public ObservableCollection<Person> People { get; } = new()
    {
        new Person { FirstName = "Eleanor", LastName = "Pope", Age = 32, IsActive = true },
        new Person { FirstName = "Jeremy", LastName = "Navarro", Age = 47, IsActive = true },
        new Person { FirstName = "Lailah", LastName = "Velazquez", Age = 28, IsActive = false },
    };
}
```

## XAML (Uno Platform, WinUI 3, and Avalonia®)

```xml
<TreeDataGrid ItemsSource="{Binding People}"
              SelectionMode="Row,Multiple"
              AreAlternatingRowsEnabled="True"
              GridLinesVisibility="Horizontal">
  <TreeDataGridTextColumn Header="First Name"
                          Binding="{Binding FirstName}" />
  <TreeDataGridTextColumn Header="Last Name"
                          Binding="{Binding LastName}" />
  <TreeDataGridTextColumn Header="Age"
                          Binding="{Binding Age}" />
  <TreeDataGridCheckBoxColumn Header="Active"
                              Binding="{Binding IsActive}" />
</TreeDataGrid>
```

## Code-Behind Alternative

If you prefer to build the grid in code, create a `FlatTreeDataGridSource<Person>` from `TreeDataGrid.Abstractions` and use the fluent helpers from `TreeDataGrid.Controls.Uno` (Uno Platform / WinUI 3) or `TreeDataGrid.Controls.A` (Avalonia®):

```csharp
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno; // or TreeDataGrid.Controls.A for Avalonia

Source = new FlatTreeDataGridSource<Person>(People)
    .WithTextColumn("First Name", x => x.FirstName)
    .WithTextColumn("Last Name", x => x.LastName)
    .WithTextColumn(x => x.Age)
    .WithCheckBoxColumn("Active", x => x.IsActive);
```

Or keep the ViewModel completely framework-neutral with `TreeDataGrid.Abstractions.Models` only and bind `<TreeDataGrid Model="{Binding Source}" />` (or `Source="{Binding Source}"` on Uno Platform / WinUI 3).

## Next

- Explore Uno Platform specifics: [Uno Platform & WinUI 3](../uno/)
- Add a template column: [Column Types](../column-types.md)
- Switch to cell selection: [Selection Modes](../selection-modes.md)
- Add filtering: [Filtering](../filtering.md)
