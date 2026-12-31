---
title: "Uno Platform Installation & Setup"
---

# Uno Platform Installation & Setup

This guide covers installing `TreeDataGrid.Uno` in an Uno Platform 7.0+ application (Skia Desktop, WebAssembly, or Windows App SDK) and `TreeDataGrid.WinUI` in a standalone WinUI 3 project.

## 1. Install the Package

For **Uno Platform** single-project or head projects:

```bash
dotnet add package TreeDataGrid.Uno
```

```xml
<ItemGroup>
  <PackageReference Include="TreeDataGrid.Uno" Version="1.0.0" />
</ItemGroup>
```

For standalone **WinUI 3** (Windows App SDK) projects without Uno.Sdk:

```bash
dotnet add package TreeDataGrid.WinUI
```

For **framework-neutral ViewModel libraries** shared across Uno Platform, WinUI 3, and Avalonia®:

```bash
dotnet add package TreeDataGrid.Abstractions
```

Both `TreeDataGrid.Uno` and `TreeDataGrid.WinUI` pull in the matching `TreeDataGrid.Abstractions` version transitively.

## 2. Theme Setup

On Uno Platform and WinUI 3, no manual `StyleInclude` is required (unlike `TreeDataGrid.A` on Avalonia®). Default control templates, visual states, and theme brushes are loaded automatically from `Themes/Generic.xaml` inside the package.

## 3. Unprefixed XAML Namespaces

`<TreeDataGrid>`, column elements, and primitives work directly in XAML without declaring an explicit prefix:

```xml
<Page x:Class="MyApp.MainPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <TreeDataGrid ItemsSource="{Binding People}"
                SelectionMode="Row,Multiple"
                AreAlternatingRowsEnabled="True"
                GridLinesVisibility="Horizontal">
    <TreeDataGridRowNumberColumn Header="#" Width="48" />
    <TreeDataGridTextColumn Header="Name" Binding="{Binding Name}" />
    <TreeDataGridCheckBoxColumn Header="Active" Binding="{Binding IsActive}" />
  </TreeDataGrid>
</Page>
```

How this works across Uno and Windows App SDK heads:

- On Uno heads (`net10.0-desktop`, `net10.0-browserwasm`), the package registers `TreeDataGrid.Controls.Uno` and `TreeDataGrid.Controls.Uno.Primitives` via `[XmlnsDefinition]` (used when `UnoEnableImplicitXamlNamespaces` is enabled, the Uno.Sdk default).
- For string-typed XAML attributes such as `Style TargetType="TreeDataGridRow"` and for Windows App SDK / WinUI 3 heads (which lack a global XAML namespace), the package's `buildTransitive/TreeDataGrid.Uno.targets` generates an intermediate rewritten XAML copy under `obj/` with explicit `using:` prefixes while preserving exact source line numbers.
- Explicit prefixes (`xmlns:tdg="using:TreeDataGrid.Controls.Uno"`) always work. Set `<TreeDataGridImplicitXamlNamespaces>false</TreeDataGridImplicitXamlNamespaces>` if you want to disable the build-time rewrite.
- XAML parsed dynamically at runtime via `XamlReader.Load` still requires explicit `using:` prefixes.

## 4. C# Namespace Aliasing

Because `TreeDataGrid` is both the top-level namespace segment (`TreeDataGrid.Controls.Uno`) and the control class name, alias the control class when referencing it directly in C#:

```csharp
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno;
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;
```

## 5. WebAssembly Trimming & Software Canvas Guidance

`TreeDataGrid.Uno` supports trimmed WebAssembly publishing with reflection fallback disabled:

```xml
<ItemGroup Condition="'$(TargetFramework)' == 'net10.0-browserwasm'">
  <RuntimeHostConfigurationOption Include="TreeDataGrid.Binding.ReflectionEnabled"
                                  Value="false"
                                  Trim="true" />
</ItemGroup>
```

Notes for WebAssembly apps:

- Keep ViewModel types `public` (or annotate internal ViewModels with `[DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(...))]`) so Uno's generated binding metadata and `SortMemberPath` typed resolvers can access properties without reflection.
- If your app targets browsers without WebGL (software canvas rendering), set `<EmccInitialHeapSize>268435456</EmccInitialHeapSize>` (256 MB) to prevent mid-frame WASM heap growth from detaching Uno's software blit buffer (`InvalidStateError` in `SoftwareBrowserRenderer.blitSoftware`).

## Related

- [XAML, Themes & Custom Rendering](xaml-and-styling.md)
- [Typed & Custom Columns](typed-and-custom-columns.md)
- [WinUI 3, Targets & Validation](winui-and-platforms.md)
- [Getting Started: Installation](../getting-started/installation.md)
