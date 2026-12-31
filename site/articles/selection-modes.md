---
title: "Selection Modes"
---

# Selection Modes

TreeDataGrid now exposes selection configuration directly on the control through `SelectionMode`.

## Values

- `Row`: single row selection
- `Row,Multiple`: multiple row selection
- `Cell`: single cell selection
- `Cell,Multiple`: multiple cell selection

## Example

```xml
<TreeDataGrid ItemsSource="{Binding People}"
              SelectionMode="Row,Multiple"
              SelectedItem="{Binding SelectedPerson, Mode=TwoWay}"
              SelectedItems="{Binding SelectedPeople}"/>
```

## Two-Way `SelectedItem` and `SelectedItems`

`TreeDataGrid` supports first-class two-way binding directly on the control across `ItemsSource`, `Source`, and `Model` modes:

- `SelectedItem`: synchronizes the active selected model item in both directions (including finding collapsed hierarchical descendants via `FindModelIndex`).
- `SelectedItems`: accepts an `IList` (including `ObservableCollection<T>`), observes `INotifyCollectionChanged`, applies changes atomically inside a batch update, and updates bound collections in place when the user changes selection.
- **Select All (`Ctrl+A` / `Cmd+A`):** selects all displayed rows when multi-row selection is active; ignored in single-select mode.
- **Selection reconciliation on reset:** set `PreserveSelectionOnSourceReset = true` on `TreeSelectionModelBase<T>` (enabled automatically on declarative sources and available on `TreeDataGrid.Abstractions`, `TreeDataGrid.Controls.Uno`, and `TreeDataGrid.Controls.A` selection models) to retain matching selected items across `CollectionChangedAction.Reset` and filter refreshes.

## Control-Level Event

You can listen to `TreeDataGrid.SelectionChanged` without reaching into the source selection model:

```csharp
private void OnSelectionChanged(object? sender, TreeDataGridSelectionChangedEventArgs e)
{
    foreach (var item in e.SelectedItems)
    {
        // ...
    }
}
```

The event args expose:

- `SelectedIndexes` and `DeselectedIndexes`
- `SelectedItems` and `DeselectedItems`
- `SelectedCellIndexes` and `DeselectedCellIndexes`

## Source-Based Selection

If you use the code `Source` path, the underlying row and cell selection models now raise `TreeDataGridSelectionChangedEventArgs` as well.
