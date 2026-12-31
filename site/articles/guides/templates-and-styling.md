---
title: "Templates and Styling"
---

# Templates and Styling

TreeDataGrid supports native styling and templating across **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.A`).

## Data Templates for `TemplateColumn`

Define templates in `TreeDataGrid.Resources` and reference by key.

**Uno Platform & WinUI 3:**

```xml
<TreeDataGrid Source="{Binding Source}">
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

**Avalonia®:**

```xml
<TreeDataGrid Source="{Binding Source}">
  <TreeDataGrid.Resources>
    <DataTemplate x:Key="RegionCell" DataType="m:Country">
      <TextBlock Text="{Binding Region}" />
    </DataTemplate>

    <DataTemplate x:Key="RegionEditCell" DataType="m:Country">
      <ComboBox ItemsSource="{x:Static m:Countries.Regions}"
                SelectedItem="{Binding Region}" />
    </DataTemplate>
  </TreeDataGrid.Resources>
</TreeDataGrid>
```

## Built-In Visual Options (Alternating Rows, Gridlines, Selection)

Both Uno Platform / WinUI 3 (`Themes/Generic.xaml`) and Avalonia® (`Generic.axaml` / `Fluent.axaml`) provide built-in styling hooks controlled directly via `TreeDataGrid` properties:

```xml
<TreeDataGrid ItemsSource="{Binding People}"
              AreAlternatingRowsEnabled="True"
              GridLinesVisibility="Horizontal"
              ShowSelectionHighlight="True" />
```

- `AreAlternatingRowsEnabled`: toggles virtualization-safe alternating row striping driven by the logical `RowIndex` (backed by `AlternatingRowBackground` on Uno Platform / WinUI 3 and `:odd` / `:even` pseudo-classes on Avalonia® — never breaks under row recycling).
- `GridLinesVisibility` (`TreeDataGridGridLinesVisibility`): `None`, `Horizontal`, `Vertical`, or `All`.
- `ShowSelectionHighlight`: enables or suppresses the default selected row/cell highlight fill while keeping selection state active.

## Styling Rows, Cells, and Headers

- On **Uno Platform / WinUI 3**, override `TreeDataGrid*Brush` theme resources, set `CellStyle` on declarative columns, or define implicit `Style` resources (`<Style TargetType="TreeDataGridRow">`). See [Uno XAML, Themes & Custom Rendering](../uno/xaml-and-styling.md).
- On **Avalonia®**, declarative columns expose `HeaderTemplate`, `CellClasses`, and `CellTheme` alongside CSS-style selectors:

```xml
<TreeDataGrid.Styles>
  <Style Selector=":is(TreeDataGridCell).numeric-cell">
    <Setter Property="FontFamily" Value="Consolas, Menlo, monospace"/>
  </Style>

  <Style Selector="TreeDataGrid TreeDataGridRow:odd">
    <Setter Property="Background" Value="{DynamicResource TreeDataGridRowAlternateBackgroundBrush}"/>
  </Style>

  <Style Selector="TreeDataGrid :is(TreeDataGridCell):nth-last-child(1)">
    <Setter Property="TextBlock.FontWeight" Value="Bold"/>
  </Style>

  <Style Selector="TreeDataGrid TreeDataGridColumnHeader:nth-last-child(1)">
    <Setter Property="TextBlock.FontWeight" Value="Bold"/>
  </Style>
</TreeDataGrid.Styles>
```

## Template Column with Rich Cell Content

You can compose images, icons, and editors in template cells.

Pattern used in sample:

- display template for read mode
- edit template for edit mode
- multibinding converter for dynamic icon state

## Indentation and Hierarchy Visuals

`TreeDataGrid.Controls.A.Converters.IndentConverter` can be used when creating custom hierarchical templates that need indentation thickness from depth.

## Theme Requirement

- **Uno Platform & WinUI 3**: default templates and brushes load automatically from `Themes/Generic.xaml` inside `TreeDataGrid.Uno` / `TreeDataGrid.WinUI`.
- **Avalonia®**: include the TreeDataGrid style in `App.axaml`:

```xml
<StyleInclude Source="avares://TreeDataGrid.A/Themes/Fluent.axaml"/>
```

## Performance Tips

- keep templates shallow for large datasets
- avoid expensive bindings/converters in hot cells
- prefer built-in text/checkbox columns when rich templates are unnecessary

## Troubleshooting

- Feature behavior differs from expectations
Cause: one or more options in this scenario are configured differently (source type, column options, sort/selection/edit state).
Fix: compare your setup with the snippet in this article and verify runtime values on `Source`, `Columns`, and `Selection`.

- Data changes are not visible in UI
Cause: model or collection notifications are missing, or a replaced collection/source is not re-bound.
Fix: ensure `INotifyPropertyChanged`/`INotifyCollectionChanged` flow is active and reassign `Source` after replacing underlying collections.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.A.Converters.IndentConverter>
- <xref:TreeDataGrid.Controls.A.TreeDataGridGridLinesVisibility>

## Related

- [Template Column Guide](column-template.md)
- [Events and User Interaction](events-and-user-interaction.md)
- [Primitives Overview](../advanced/primitives-overview.md)
- [TreeDataGrid Glossary](../concepts/glossary.md)
- [Troubleshooting Guide](troubleshooting.md)
