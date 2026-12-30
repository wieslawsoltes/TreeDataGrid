---
title: "Installation"
---

# Installation

This guide configures TreeDataGrid in an Avalonia® project and verifies that it renders correctly.

## 1. Add NuGet Package

```bash
dotnet add package TreeDataGrid.A
```

If you use `PackageReference` directly:

```xml
<ItemGroup>
  <PackageReference Include="TreeDataGrid.A" Version="*" />
</ItemGroup>
```

The UI package uses these distribution identities:

- NuGet package: `TreeDataGrid.A` (depends on `TreeDataGrid.Abstractions` for framework-neutral models)
- runtime assembly: `TreeDataGrid.A.dll`
- root namespace: `TreeDataGrid.Controls.A`
- XAML namespaces: `https://github.com/wieslawsoltes/TreeDataGrid` (`tdg`) and `https://github.com/avaloniaui`
- theme URI root: `avares://TreeDataGrid.A/`

In C#, because `TreeDataGrid` is also the top-level namespace segment, alias the control class when referencing it directly:

```csharp
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;
```

## 2. Add TreeDataGrid Theme

Add the style include after your app theme in `App.axaml`. New Avalonia 12.2 projects use Fluent2 by default.

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="AvaloniaApplication.App">
  <Application.Styles>
    <Fluent2Theme/>
    <StyleInclude Source="avares://TreeDataGrid.A/Themes/Fluent.axaml"/>
  </Application.Styles>
</Application>
```

If your project uses `Avalonia.Themes.Fluent`, use `<FluentTheme/>` with the same `StyleInclude`.

See [Package and Assembly](../reference/package-and-assembly/) for full package and namespace details.

## 3. Verify Rendering

Add a minimal control instance to any window:

```xml
<TreeDataGrid />
```

Run the app. If styling is loaded correctly, the control template is applied (not a plain empty rectangle).

## 4. Verify with a Bound Source

When available, bind `Source` to your view model:

```xml
<TreeDataGrid Source="{Binding Source}" />
```

Then proceed to:

- [Quickstart: Flat TreeDataGrid](quickstart-flat.md)
- [Quickstart: Hierarchical TreeDataGrid](quickstart-hierarchical.md)

## Troubleshooting

If setup still fails after installation, use the checks below.

### Control appears unstyled

Cause: missing `StyleInclude` in `App.axaml`.

Fix: ensure this exists:

```xml
<StyleInclude Source="avares://TreeDataGrid.A/Themes/Fluent.axaml"/>
```

### Build succeeds but control does not appear

Cause: `DataContext` or `Source` binding is null.

Fix: verify:

- view `DataContext` is set
- `Source` property exists and is initialized
- `TreeDataGrid Source="{Binding Source}"` path matches property name

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.A.TreeDataGrid>

## Related

- [Quickstart: Flat TreeDataGrid](quickstart-flat.md)
- [Quickstart: Hierarchical TreeDataGrid](quickstart-hierarchical.md)
- [Validation Snippets](../guides/validation-snippets.md)
- [Troubleshooting Guide](../guides/troubleshooting.md)
