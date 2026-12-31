# `TreeDataGrid.Uno`

Independent combined `TreeView` and `DataGrid` control for **Uno Platform** (`7.0+`), built over the shared framework-neutral [`TreeDataGrid.Abstractions`](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) core.

## Version Pairing & Framework Compatibility

TreeDataGrid uses its own independent semantic versioning (`1.0.x`), separate from Uno Platform, Windows App SDK, and Avalonia® release numbers. Always keep `TreeDataGrid.Uno` and `TreeDataGrid.Abstractions` on matching versions (pulled transitively).

| `TreeDataGrid.Uno` | Targeted Uno Platform / UI Framework | .NET Target Frameworks | Matching Core |
|---|---|---|---|
| `1.0.x` | **Uno Platform 7.0+** (`Uno.Sdk` `7.0.22`, `Uno.WinUI` `7.0.65`; Windows App SDK `1.7+` on Windows head) | `net10.0` (WebAssembly / ref), `net10.0-desktop` (Skia macOS/Linux/Win32), `net10.0-windows10.0.26100` | `TreeDataGrid.Abstractions` `1.0.x` |

## Installation

```bash
dotnet add package TreeDataGrid.Uno
```

Default templates and brushes load automatically from `Themes/Generic.xaml` (no manual `StyleInclude` needed), and `<TreeDataGrid>` plus declarative column elements work without an explicit XAML prefix via `[XmlnsDefinition]` and `buildTransitive` targets.

## Quick Start

### Declarative XAML

```xml
<Page x:Class="MyApp.MainPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <TreeDataGrid ItemsSource="{Binding People}"
                SelectionMode="Row,Multiple"
                AreAlternatingRowsEnabled="True"
                GridLinesVisibility="Horizontal"
                AllowTriStateSorting="True">
    <TreeDataGridRowNumberColumn Header="#" Width="48" />
    <TreeDataGridTextColumn Header="First Name" Binding="{Binding FirstName}" />
    <TreeDataGridTextColumn Header="Last Name" Binding="{Binding LastName}" />
    <TreeDataGridCheckBoxColumn Header="Active" Binding="{Binding IsActive}" />
  </TreeDataGrid>
</Page>
```

### Code-Behind / Shared Core Source

```csharp
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno;

var source = new FlatTreeDataGridSource<Person>(people)
    .WithTextColumn("First Name", x => x.FirstName)
    .WithTextColumn("Last Name", x => x.LastName)
    .WithCheckBoxColumn("Active", x => x.IsActive);

grid.Source = source; // or grid.Model = source;
```

In C#, `TreeDataGrid` is also the top-level namespace segment (`TreeDataGrid.Controls.Uno`). To avoid repeating per-file aliases:

- **Zero aliases (C# 10+):** Place `using TreeDataGrid.Controls.Uno;` **after** your `namespace` declaration (or inside `namespace MyApp { ... }`) so `TreeDataGrid` resolves directly to the control class.
- **One-line project-wide alias (opt-in MSBuild property):** Set `<TreeDataGridImplicitControlAlias>true</TreeDataGridImplicitControlAlias>` (defines global `TreeDataGridControl`) or `<TreeDataGridControlAlias>MyGrid</TreeDataGridControlAlias>` in `.csproj` or `Directory.Build.props`.
- **Per-file or `GlobalUsings.cs` alias:** `global using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;`

### WebAssembly Trimming Note

`TreeDataGrid.Uno` supports trimmed WebAssembly publishing with reflection disabled:

```xml
<ItemGroup Condition="'$(TargetFramework)' == 'net10.0-browserwasm'">
  <RuntimeHostConfigurationOption Include="TreeDataGrid.Binding.ReflectionEnabled" Value="false" Trim="true" />
</ItemGroup>
```

## Related Packages

- [`TreeDataGrid.Uno`](https://www.nuget.org/packages/TreeDataGrid.Uno/) — **Uno Platform** `7.0+` (`TreeDataGrid.Controls.Uno`)
- [`TreeDataGrid.WinUI`](https://www.nuget.org/packages/TreeDataGrid.WinUI/) — **WinUI 3** / Windows App SDK `1.7+` (`TreeDataGrid.Controls.Uno`)
- [`TreeDataGrid.A`](https://www.nuget.org/packages/TreeDataGrid.A/) — **Avalonia®** `12.2+` (`TreeDataGrid.Controls.A`)
- [`TreeDataGrid.Abstractions`](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) — Shared framework-neutral core (`.NET 8+`, zero UI dependencies)

## Documentation & Source

- Online Docs: [wieslawsoltes.github.io/TreeDataGrid](https://wieslawsoltes.github.io/TreeDataGrid/)
- Uno Platform Guide: [wieslawsoltes.github.io/TreeDataGrid/articles/uno/](https://wieslawsoltes.github.io/TreeDataGrid/articles/uno/)
- Repository & Issues: [github.com/wieslawsoltes/TreeDataGrid](https://github.com/wieslawsoltes/TreeDataGrid)

## License & Trademarks

Licensed under the [MIT License](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/licence.md). TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by Uno Platform, Microsoft, or AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ. All other trademarks are the property of their respective owners.
