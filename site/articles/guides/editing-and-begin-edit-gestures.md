---
title: "Editing and Begin Edit Gestures"
---

# Editing and Begin Edit Gestures

Editing in TreeDataGrid is controlled by:

- column/cell edit capability (`CanEdit`)
- configured gesture flags (`BeginEditGestures`)
- current selection context (`WhenSelected` flag)

## Gesture Flags

`BeginEditGestures` values:

- `None`
- `F2`
- `Tap`
- `DoubleTap`
- `Enter`
- `Space`
- `WhenSelected`
- `Default` (`F2 | DoubleTap`)

`WhenSelected` acts as a modifier: gesture only begins edit when row/cell is selected.

## Configure Gestures per Column

```csharp
new TextColumn<Person, string>(
    "Name",
    x => x.FirstName,
    (m, v) => m.FirstName = v,
    options: new TextColumnOptions<Person>
    {
        BeginEditGestures = BeginEditGestures.F2 |
                            BeginEditGestures.Tap |
                            BeginEditGestures.WhenSelected,
    })
```

Works similarly for `TemplateColumnOptions<TModel>` and `CheckBoxColumnOptions<TModel>`.

## Disabling Individual Cells

Individual cells can be conditionally disabled per row without custom templates or ViewModel setter interception across **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.A`):

- `ColumnOptions<TModel>.IsEnabledSelector` (`Func<TModel, bool>`, available in `TreeDataGrid.Abstractions`, `TreeDataGrid.Uno`, `TreeDataGrid.WinUI`, and `TreeDataGrid.A`): evaluated on realize/recycle and reactively re-evaluated when the row model raises `INotifyPropertyChanged`.
- `ColumnOptions<TModel>.IsEnabledBinding`: `Microsoft.UI.Xaml.Data.Binding` (`TreeDataGrid.Uno` / `TreeDataGrid.WinUI`) or `BindingBase` (`TreeDataGrid.A`) evaluated against the row model.
- Declarative XAML `TreeDataGridColumn.IsEnabledBinding`: works on `TreeDataGridTextColumn`, `TreeDataGridCheckBoxColumn`, `TreeDataGridTemplateColumn`, and `TreeDataGridHierarchicalExpanderColumn` (disabling the inner cell while keeping the expand/collapse chevron interactive).

```csharp
new TextColumn<AssaySample, string>(
    "Marker",
    x => x.Marker,
    (m, v) => m.Marker = v ?? string.Empty,
    options: new TextColumnOptions<AssaySample>
    {
        IsEnabledSelector = x => x.CanEditMarker,
        // Uno Platform / WinUI 3: IsEnabledBinding = new Binding { Path = new PropertyPath(nameof(AssaySample.CanEditMarker)) },
        // Avalonia:               IsEnabledBinding = new Binding(nameof(AssaySample.CanEditMarker)),
    })
```

```xml
<!-- Uno Platform / WinUI 3 (and Avalonia) -->
<TreeDataGridTextColumn Header="Marker"
                        Binding="{Binding Marker, Mode=TwoWay}"
                        IsEnabledBinding="{Binding CanEditMarker}" />
```

When disabled, `TreeDataGridCell.IsEnabled` is set to `false` (entering the `Disabled` visual state on Uno Platform / WinUI 3 or applying `:disabled` and `TreeDataGridCellDisabledOpacity` on Avalonia®), blocking hit-testing, checkbox toggles, and edit gestures, and canceling any active edit if the cell becomes disabled live. Recycled cells automatically restore `IsEnabled` and release previous row listeners.

## Editing Lifecycle

For editable cells:

1. begin edit (gesture)
2. update value in editor
3. commit (`Enter` / focus lost) or cancel (`Escape`)
4. model value update propagated through binding/setter
5. `CellValueChanged` may be raised by grid

## Column-Specific Notes

- `TextColumn`: editable only with setter constructor overload
- `TemplateColumn`: editable only when editing template exists
- `CheckBoxColumn`: value changes immediately when not read-only

## Keyboard Behavior

- `F2`: begin edit when enabled (included in `Default`)
- `Enter`: begin edit when `BeginEditGestures.Enter` is enabled; commit current edit when already editing
- `Space`: begin edit when `BeginEditGestures.Space` is enabled
- `Escape`: cancel current edit

## Common Pitfalls

- expecting edit on tap when `Tap` not in gesture flags
- expecting edit when column is read-only (no setter / no edit template)
- using `WhenSelected` without ensuring proper selection mode/state

## Troubleshooting

- Feature behavior differs from expectations
Cause: one or more options in this scenario are configured differently (source type, column options, sort/selection/edit state).
Fix: compare your setup with the snippet in this article and verify runtime values on `Source`, `Columns`, and `Selection`.

- Data changes are not visible in UI
Cause: model or collection notifications are missing, or a replaced collection/source is not re-bound.
Fix: ensure `INotifyPropertyChanged`/`INotifyCollectionChanged` flow is active and reassign `Source` after replacing underlying collections.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.BeginEditGestures>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ICellOptions>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITemplateCellOptions>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.ITextCellOptions>

## Related

- [Text Column Guide](column-text.md)
- [Template Column Guide](column-template.md)
- [Events and User Interaction](events-and-user-interaction.md)
- [Troubleshooting Guide](troubleshooting.md)
