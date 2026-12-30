---
title: "Events and User Interaction"
---

# Events and User Interaction

`TreeDataGrid` exposes lifecycle and interaction hooks for advanced behaviors.

## Cell Lifecycle Events

- `CellPrepared`: realized and ready for customization
- `CellClearing`: being unrealized/recycled
- `CellValueChanged`: value committed from edit interaction

Example:

```csharp
grid.CellPrepared += (_, e) =>
{
    // e.Cell, e.ColumnIndex, e.RowIndex
};

grid.CellValueChanged += (_, e) =>
{
    // react to committed edits
};
```

## Row Lifecycle, Row Indexing, and Transient Classes

- `RowPrepared`
- `RowClearing`

Each realized `TreeDataGridRow` exposes:

- `RowIndex`: zero-based displayed row index (`DirectProperty<TreeDataGridRow, int>`)
- `DisplayIndex`: one-based displayed row index (`RowIndex + 1`, useful for row numbering)
- `AddTransientClass`, `SetTransientClass`, and `ClearTransientClasses`: attach per-row styling classes during `RowPrepared` that are automatically cleared when the row is recycled

## Row Activation and Interactive Cell Tap Isolation

React to row double-click, single tap, Enter key, or keyboard navigation without custom pointer handlers:

```xml
<TreeDataGrid ItemsSource="{Binding Tasks}"
              RowActivationGestures="DoubleTap,Enter"
              RowActivationCommand="{Binding OpenTaskCommand}"
              RowActivated="OnRowActivated"/>
```

- `RowActivationGestures` (`TreeDataGridRowActivationGestures`): flags enum combining `None`, `Tap`, `DoubleTap`, `Enter`, `KeyboardNavigation`, and `Default` (`DoubleTap | Enter`).
- `RowActivated` (`TreeDataGridRowActivatedEventArgs`): exposes `Row`, `RowIndex`, `ModelIndexPath`, `Model`, and `Trigger` (`TreeDataGridRowActivationTrigger`).
- `RowActivationCommand`: executes with the activated row model when `CanExecute` returns `true` and `RowActivated` was not marked `Handled`.
- **Interactive cell tap isolation:** pointer taps inside interactive descendants (`Button`, `CheckBox`, `ToggleButton`, `TextBox`, `ComboBox`, `Slider`, etc.) or actively editing cells automatically avoid triggering `RowActivated`. Set the inheritable attached property `TreeDataGrid.IgnoreRowActivation="True"` on any custom interactive element inside a template cell to opt out of row activation as well.

## Column Sorting Events and Commands

- `ColumnSorting` (`TreeDataGridColumnSortingEventArgs`): cancelable routed event raised before built-in column sorting or `Ctrl/Cmd+Click` sort reset.
- `SortCommand` and `ResetSortCommand`: delegate sorting/resetting to a ViewModel command.

## Selection Intercept Hook

`SelectionChanging` can cancel selection updates:

```csharp
grid.SelectionChanging += (_, e) =>
{
    if (ShouldBlockSelection())
        e.Cancel = true;
};
```

## Drag/Drop Events

- `RowDragStarted`
- `RowDragOver`
- `RowDrop`

See [Drag and Drop Rows](drag-and-drop-rows.md).

## Retrieval Helpers

Use these APIs to resolve TreeDataGrid visuals or models from controls and indexes.

## Resolve from Visual Element

- `TryGetRow(Control, out TreeDataGridRow?)`
- `TryGetCell(Control, out TreeDataGridCell?)`
- `TryGetRowModel<TModel>(Control, out TModel?)`

## Resolve by Visible Index

- `TryGetRow(int rowIndex)`
- `TryGetCell(int columnIndex, int rowIndex)`

Example:

```csharp
if (grid.TryGetRow(10) is { } row)
{
    row.Focus();
}
```

## Interaction Properties

Common behavior toggles:

- `CanUserSortColumns`
- `CanUserResetSort`
- `AllowTriStateSorting`
- `CanUserResizeColumns`
- `ColumnFittingMode`
- `ShowColumnHeaders`
- `AreAlternatingRowsEnabled`
- `GridLinesVisibility`
- `ShowSelectionHighlight`
- `RowActivationGestures`
- `AutoDragDropRows`

## Routed Events and Template Parts

Internally, control syncs row/header scroll viewers and delegates keyboard/pointer/text input to active selection interaction.

This means changing `Source.Selection` can materially change keyboard/pointer behavior without changing UI markup.

## Troubleshooting

- Feature behavior differs from expectations
Cause: one or more options in this scenario are configured differently (source type, column options, sort/selection/edit state).
Fix: compare your setup with the snippet in this article and verify runtime values on `Source`, `Columns`, and `Selection`.

- Data changes are not visible in UI
Cause: model or collection notifications are missing, or a replaced collection/source is not re-bound.
Fix: ensure `INotifyPropertyChanged`/`INotifyCollectionChanged` flow is active and reassign `Source` after replacing underlying collections.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.A.TreeDataGrid>
- <xref:TreeDataGrid.Controls.A.TreeDataGridCellEventArgs>
- <xref:TreeDataGrid.Controls.A.TreeDataGridRowEventArgs>
- <xref:TreeDataGrid.Controls.A.TreeDataGridRowActivatedEventArgs>
- <xref:TreeDataGrid.Controls.A.TreeDataGridRowActivationGestures>
- <xref:TreeDataGrid.Controls.A.TreeDataGridRowActivationTrigger>
- <xref:TreeDataGrid.Controls.A.TreeDataGridColumnSortingEventArgs>

## Related

- [Selection Row](selection-row.md)
- [Selection Cell](selection-cell.md)
- [Drag and Drop Rows](drag-and-drop-rows.md)
- [Troubleshooting Guide](troubleshooting.md)
