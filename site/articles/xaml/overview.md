---
title: "XAML Usage Overview"
---

# XAML Usage Overview

TreeDataGrid can be configured directly in XAML with `ItemsSource` and declarative columns across **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.A`). This is the recommended path when your columns, templates, and bindings naturally belong in markup.

## Theme Setup

### Uno Platform & WinUI 3

Default styles and brushes (`Themes/Generic.xaml`) are loaded automatically, and `<TreeDataGrid>` plus declarative column elements work without an explicit XAML prefix via `[XmlnsDefinition]` and `buildTransitive/TreeDataGrid.Uno.targets`. See [Uno XAML, Themes & Custom Rendering](../uno/xaml-and-styling.md).

```xml
<Page x:Class="MyApp.MainPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <TreeDataGrid ItemsSource="{Binding People}">
    <TreeDataGridTextColumn Header="First Name"
                            Binding="{Binding FirstName}" />
    <TreeDataGridTextColumn Header="Last Name"
                            Binding="{Binding LastName}" />
  </TreeDataGrid>
</Page>
```

### Avalonia® 12.2+

Include `TreeDataGrid.A`'s theme in `App.axaml` after your application theme:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="MyApp.App">
  <Application.Styles>
    <Fluent2Theme />
    <StyleInclude Source="avares://TreeDataGrid.A/Themes/Fluent.axaml" />
  </Application.Styles>
</Application>
```

```xml
<TreeDataGrid ItemsSource="{Binding People}">
  <TreeDataGridTextColumn Header="First Name"
                          Binding="{Binding FirstName}" />
  <TreeDataGridTextColumn Header="Last Name"
                          Binding="{Binding LastName}" />
</TreeDataGrid>
```

## When to Use `Source` or `Model` Instead

Use the code-behind `Source` or framework-neutral `Model` approach when you need:

- `Filter` and `RefreshFilter`
- `Expand`, `Collapse`, `ExpandAll`, and `CollapseAll`
- shared cross-framework ViewModels (`TreeDataGrid.Abstractions`)
- dynamic runtime composition of columns

## Article Map

- [Uno Platform XAML, Themes & Custom Rendering](../uno/xaml-and-styling.md)
- [Getting Started Overview](../getting-started/overview.md)
- [Column Types](../column-types.md)
- [Selection Modes](../selection-modes.md)
- [Sorting](../sorting.md)
- [Theme Usage](theme-usage.md)
- [Theme Customization](theme-customization.md)
- [ControlTheme Overrides with BasedOn](control-theme-overrides-basedon.md)
- [ControlTheme Full Replacement](control-theme-full-replacement.md)
- [Template Resource Keys from Model](template-resource-keys-from-model.md)
- [Theme Resource Keys Reference](theme-resource-keys-reference.md)
