---
title: "Uno Platform XAML, Themes & Custom Rendering"
---

# Uno Platform XAML, Themes & Custom Rendering

This guide explains declarative XAML configuration, styling, resource keys, and custom Skia cell rendering in `TreeDataGrid.Uno` and `TreeDataGrid.WinUI`.

## Declarative Columns and Sorting

Bind a collection to `ItemsSource` and declare columns, initial sort criteria, selection bindings, and row activation directly in XAML:

```xml
<TreeDataGrid ItemsSource="{Binding Tasks}"
              SelectionMode="Row,Multiple"
              SelectedItem="{Binding SelectedTask, Mode=TwoWay}"
              SelectedItems="{Binding SelectedTasks}"
              AreAlternatingRowsEnabled="True"
              GridLinesVisibility="Horizontal"
              ShowSelectionHighlight="True"
              AllowTriStateSorting="True"
              ColumnFittingMode="FitToViewport"
              RowActivationCommand="{Binding OpenTaskCommand}">
  <TreeDataGrid.SortDescriptions>
    <TreeDataGridSortDescription SortMemberPath="IsPinned" Direction="Descending" />
    <TreeDataGridSortDescription SortMemberPath="Title" Direction="Ascending" />
  </TreeDataGrid.SortDescriptions>
  <TreeDataGridRowNumberColumn Header="#" Width="48" />
  <TreeDataGridTextColumn Header="{Binding OwnerColumnHeader}"
                          Width="160"
                          IsVisible="{Binding ShowOwnerColumn}"
                          Binding="{Binding Owner, Mode=TwoWay}"
                          BeginEditGestures="F2,DoubleTap,Enter"
                          IsEnabledBinding="{Binding CanEditOwner}" />
  <TreeDataGridTemplateColumn Header="Category"
                              Width="150"
                              SortMemberPath="Category.Name"
                              TextSearchBinding="{Binding Category.Name}">
    <TreeDataGridTemplateColumn.CellTemplate>
      <DataTemplate>
        <TextBlock Text="{Binding Category.Name}" VerticalAlignment="Center" />
      </DataTemplate>
    </TreeDataGridTemplateColumn.CellTemplate>
  </TreeDataGridTemplateColumn>
</TreeDataGrid>
```

## Theme Brushes and Styles

`Themes/Generic.xaml` ships default `Light` and `Dark` theme dictionaries and control templates for `TreeDataGrid`, `TreeDataGridColumnHeader`, `TreeDataGridRow`, `TreeDataGridTextCell`, `TreeDataGridCheckBoxCell`, `TreeDataGridTemplateCell`, `TreeDataGridExpanderCell`, and `TreeDataGridExpanderButton`.

Override theme brush resources in `Application.Resources` or page resources using the same `TreeDataGrid*Brush` keys as `TreeDataGrid.A` (for example `TreeDataGridGridLinesBrush`, `TreeDataGridHeaderBackgroundPointerOverBrush`, `TreeDataGridSelectedCellBackgroundBrush`, `TreeDataGridSelectedRowBackgroundBrush`).

For targeted row or cell styling on Uno Platform / WinUI 3:

```xml
<Page.Resources>
  <Style TargetType="TreeDataGridRow">
    <Setter Property="MinHeight" Value="28" />
  </Style>
</Page.Resources>
```

Use `AreAlternatingRowsEnabled="True"` (or `AlternatingRowBackground`) for virtualization-safe alternating row striping instead of index-dependent selectors.

> **VisualStateGroups note:** On Uno Platform, custom `ControlTemplate` overrides must declare `VisualStateManager.VisualStateGroups` directly on the template root element so Uno activates pointer, selection, and disabled visual states reliably.

## Template Resource Keys from Code Sources

Code-defined sources can reference keyed `DataTemplate` resources defined on the `TreeDataGrid` or ancestor resources:

```xml
<TreeDataGrid Source="{Binding Countries.Source}">
  <TreeDataGrid.Resources>
    <DataTemplate x:Key="RegionCell">
      <TextBlock Text="{Binding Region}" VerticalAlignment="Center" />
    </DataTemplate>
    <DataTemplate x:Key="RegionEditCell">
      <ComboBox ItemsSource="{StaticResource CountryRegions}"
                SelectedItem="{Binding Region, Mode=TwoWay}" />
    </DataTemplate>
  </TreeDataGrid.Resources>
</TreeDataGrid>
```

```csharp
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno;

var source = new FlatTreeDataGridSource<Country>(countries)
    .WithTemplateColumnFromResourceKeys("Region", "RegionCell", "RegionEditCell");
```

## Row Drag and Drop on Uno Platform & WinUI 3

Row drag-and-drop uses WinUI's `DataPackageOperation` (`Windows.ApplicationModel.DataTransfer`) and CLR events (`RowDragStarted`, `RowDragOver`, `RowDrop`):

```csharp
using TreeDataGrid.Controls.Uno;
using Windows.ApplicationModel.DataTransfer;

private void DragDrop_RowDragStarted(object? sender, TreeDataGridRowDragStartedEventArgs e)
{
    foreach (DragDropItem item in e.Models)
    {
        if (!item.AllowDrag)
            e.AllowedEffects = DataPackageOperation.None;
    }
}

private void DragDrop_RowDragOver(object? sender, TreeDataGridRowDragEventArgs e)
{
    if (e.Position == TreeDataGridRowDropPosition.Inside &&
        e.TargetRow?.Model is DragDropItem item &&
        !item.AllowDrop)
    {
        e.Inner.AcceptedOperation = DataPackageOperation.None;
    }
}
```

## Custom Skia Cell Rendering via `TreeDataGridElementFactory`

For high-density scenarios on Uno Skia targets, you can override `TreeDataGridElementFactory` to supply custom cell controls drawn directly with `SKCanvasElement` (using only public Uno APIs). See `samples/TreeDataGridUnoShared/SkiaTextCells.cs` and the **Custom Cell Rendering** tab in `samples/TreeDataGridUnoSample` for a complete working example.

## Related

- [Installation & Setup](installation-and-setup.md)
- [Typed & Custom Columns](typed-and-custom-columns.md)
- [XAML Usage Overview](../xaml/overview.md)
- [Templates and Styling](../guides/templates-and-styling.md)
