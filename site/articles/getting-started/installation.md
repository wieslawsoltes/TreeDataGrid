---
title: "Installation"
---

# Installation

This guide configures TreeDataGrid in **Uno Platform**, **WinUI 3**, and **Avalonia®** projects and verifies that the control renders correctly.

> **Independent versioning:** TreeDataGrid `1.0.x` uses its own semantic version numbers separate from upstream UI frameworks: `TreeDataGrid.Uno` `1.0.x` targets **Uno Platform 7.0+** (`.NET 10`), `TreeDataGrid.WinUI` `1.0.x` targets **WinUI 3 / Windows App SDK 1.7+** (`.NET 10`), `TreeDataGrid.A` `1.0.x` targets **Avalonia® 12.2+** (`.NET 8+`), and `TreeDataGrid.Abstractions` `1.0.x` targets **`.NET 8+`**.

## 1. Uno Platform (`TreeDataGrid.Uno`)

Install the Uno Platform UI package (targets `net10.0`, `net10.0-desktop`, and `net10.0-windows10.0.26100`):

```bash
dotnet add package TreeDataGrid.Uno
```

```xml
<ItemGroup>
  <PackageReference Include="TreeDataGrid.Uno" Version="1.0.1" />
</ItemGroup>
```

Distribution identity:

- NuGet package: `TreeDataGrid.Uno` (depends on `TreeDataGrid.Abstractions`)
- Runtime assembly: `TreeDataGrid.Uno.dll`
- Root namespace: `TreeDataGrid.Controls.Uno`
- Default theme: bundled automatically in `Themes/Generic.xaml` (no manual `StyleInclude` needed)
- XAML namespaces: unprefixed `<TreeDataGrid>` and column elements work out of the box via `[XmlnsDefinition]` and `buildTransitive/TreeDataGrid.Uno.targets` (explicit `xmlns:tdg="using:TreeDataGrid.Controls.Uno"` also works)

In C#, avoid repeating per-file aliases for the `TreeDataGrid` control class (which shares a name with the top-level `TreeDataGrid` namespace) by either placing `using TreeDataGrid.Controls.Uno;` after your `namespace` declaration (zero aliases in C# 10+) or enabling the opt-in project-wide alias in `.csproj` / `Directory.Build.props`:

```xml
<PropertyGroup>
  <TreeDataGridImplicitControlAlias>true</TreeDataGridImplicitControlAlias>
</PropertyGroup>
```

Or define a custom name with `<TreeDataGridControlAlias>MyGrid</TreeDataGridControlAlias>` or `global using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;`.

See [Uno Installation & Setup](../uno/installation-and-setup.md) for WebAssembly trimming and `EmccInitialHeapSize` guidance.

## 2. WinUI 3 (`TreeDataGrid.WinUI`)

For standalone WinUI 3 (Windows App SDK) projects without Uno.Sdk:

```bash
dotnet add package TreeDataGrid.WinUI
```

`TreeDataGrid.WinUI` links the same sources, `TreeDataGrid.Controls.Uno` namespaces, `Themes/Generic.xaml`, and unprefixed XAML build targets as `TreeDataGrid.Uno`. See [WinUI 3, Targets & Validation](../uno/winui-and-platforms.md).

## 3. Avalonia® 12.2+ (`TreeDataGrid.A`)

Install the Avalonia® UI package:

```bash
dotnet add package TreeDataGrid.A
```

```xml
<ItemGroup>
  <PackageReference Include="TreeDataGrid.A" Version="1.0.1" />
</ItemGroup>
```

Distribution identity:

- NuGet package: `TreeDataGrid.A` (depends on `TreeDataGrid.Abstractions`)
- Runtime assembly: `TreeDataGrid.A.dll`
- Root namespace: `TreeDataGrid.Controls.A`
- XAML namespaces: `https://github.com/wieslawsoltes/TreeDataGrid` (`tdg`) and `https://github.com/avaloniaui`
- Theme URI root: `avares://TreeDataGrid.A/`

In C#, avoid repeating per-file aliases for the `TreeDataGrid` control class (which shares a name with the top-level `TreeDataGrid` namespace) by either placing `using TreeDataGrid.Controls.A;` after your `namespace` declaration (zero aliases in C# 10+) or enabling the opt-in project-wide alias in `.csproj` / `Directory.Build.props`:

```xml
<PropertyGroup>
  <TreeDataGridImplicitControlAlias>true</TreeDataGridImplicitControlAlias>
</PropertyGroup>
```

Or define a custom name with `<TreeDataGridControlAlias>MyGrid</TreeDataGridControlAlias>` or `global using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;`.

Add the style include after your app theme in `App.axaml`. New Avalonia 12.2 projects use Fluent2 by default:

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

If your project uses `Avalonia.Themes.Fluent`, use `<FluentTheme />` with the same `StyleInclude`.

## 4. Shared Framework-Neutral ViewModels (`TreeDataGrid.Abstractions`)

In class libraries that own ViewModels without a UI framework dependency, reference only `TreeDataGrid.Abstractions`:

```bash
dotnet add package TreeDataGrid.Abstractions
```

See [Package and Assembly](../reference/package-and-assembly.md) for the complete package and namespace map.

## 5. Verify Rendering

Add a minimal control instance to any page or window:

```xml
<TreeDataGrid />
```

Or bind a source / collection:

```xml
<TreeDataGrid Source="{Binding Source}" />
```

Then proceed to:

- [Quickstart: Flat TreeDataGrid](quickstart-flat.md)
- [Quickstart: Hierarchical TreeDataGrid](quickstart-hierarchical.md)

## Troubleshooting

### Control appears unstyled on Avalonia®

Cause: missing `StyleInclude` in `App.axaml`.

Fix: ensure `<StyleInclude Source="avares://TreeDataGrid.A/Themes/Fluent.axaml" />` appears after your app theme in `App.axaml`. (On Uno Platform and WinUI 3, `Themes/Generic.xaml` is loaded automatically.)

### Build succeeds but rows do not appear

Cause: `DataContext`, `ItemsSource`, or `Source`/`Model` binding is null.

Fix: verify that `DataContext` is assigned, the bound property is initialized, and at least one column is configured.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.Uno.TreeDataGrid>
- <xref:TreeDataGrid.Abstractions.ITreeDataGridSource>
- <xref:TreeDataGrid.Controls.A.TreeDataGrid>

## Related

- [Uno Installation & Setup](../uno/installation-and-setup.md)
- [Quickstart: Flat TreeDataGrid](quickstart-flat.md)
- [Quickstart: Hierarchical TreeDataGrid](quickstart-hierarchical.md)
- [Validation Snippets](../guides/validation-snippets.md)
- [Troubleshooting Guide](../guides/troubleshooting.md)
