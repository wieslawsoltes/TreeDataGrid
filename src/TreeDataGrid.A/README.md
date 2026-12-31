# `TreeDataGrid.A`

Independent combined `TreeView` and `DataGrid` control for **Avalonia®** (`12.2+`), built over the shared framework-neutral [`TreeDataGrid.Abstractions`](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) core.

## Version Pairing & Framework Compatibility

TreeDataGrid uses its own independent semantic versioning (`1.0.x`), separate from Avalonia®, Uno Platform, and Windows App SDK release numbers. Always keep `TreeDataGrid.A` and `TreeDataGrid.Abstractions` on matching versions (pulled transitively).

| `TreeDataGrid.A` | Targeted Avalonia® Version | .NET Target Framework | Matching Core |
|---|---|---|---|
| `1.0.x` | **Avalonia® 12.2+** (`Avalonia` `12.2.0`) | `net8.0` (`.NET 8+`) | `TreeDataGrid.Abstractions` `1.0.x` |

> Legacy `11.x` and `12.x` `TreeDataGrid`, `TreeDataGrid.Controls.Avalonia`, and `TreeDataGrid.Core` packages are deprecated in favor of `TreeDataGrid.A` and `TreeDataGrid.Abstractions` (`1.0.0+`). See [Package and Assembly Identity](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/docs/package-identity.md).

## Installation

```bash
dotnet add package TreeDataGrid.A
```

Include the TreeDataGrid styles after your application theme in `App.axaml` (Avalonia 12.2 uses `Fluent2Theme` by default; `FluentTheme` is also supported):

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

## Quick Start

### Declarative XAML

```xml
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
```

### Code-Behind / Shared Core Source

```csharp
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;

var source = new FlatTreeDataGridSource<Person>(people)
    .WithTextColumn("First Name", x => x.FirstName)
    .WithTextColumn("Last Name", x => x.LastName)
    .WithCheckBoxColumn("Active", x => x.IsActive);
```

Or bind a framework-neutral `TreeDataGrid.Abstractions` source directly via `<TreeDataGrid Model="{Binding Source}" />`.

In C#, `TreeDataGrid` is also the top-level namespace segment (`TreeDataGrid.Controls.A`). To avoid repeating per-file aliases:

- **Zero aliases (C# 10+):** Place `using TreeDataGrid.Controls.A;` **after** your `namespace` declaration (or inside `namespace MyApp { ... }`) so `TreeDataGrid` resolves directly to the control class.
- **One-line project-wide alias (opt-in MSBuild property):** Set `<TreeDataGridImplicitControlAlias>true</TreeDataGridImplicitControlAlias>` (defines global `TreeDataGridControl`) or `<TreeDataGridControlAlias>MyGrid</TreeDataGridControlAlias>` in `.csproj` or `Directory.Build.props`.
- **Per-file or `GlobalUsings.cs` alias:** `global using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;`

## Related Packages

- [`TreeDataGrid.Uno`](https://www.nuget.org/packages/TreeDataGrid.Uno/) — **Uno Platform** `7.0+` (`TreeDataGrid.Controls.Uno`)
- [`TreeDataGrid.WinUI`](https://www.nuget.org/packages/TreeDataGrid.WinUI/) — **WinUI 3** / Windows App SDK `1.7+` (`TreeDataGrid.Controls.Uno`)
- [`TreeDataGrid.A`](https://www.nuget.org/packages/TreeDataGrid.A/) — **Avalonia®** `12.2+` (`TreeDataGrid.Controls.A`)
- [`TreeDataGrid.Abstractions`](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) — Shared framework-neutral core (`.NET 8+`, zero UI dependencies)

## Documentation & Source

- Online Docs: [wieslawsoltes.github.io/TreeDataGrid](https://wieslawsoltes.github.io/TreeDataGrid/)
- Installation Guide: [wieslawsoltes.github.io/TreeDataGrid/articles/getting-started/installation/](https://wieslawsoltes.github.io/TreeDataGrid/articles/getting-started/installation/)
- Repository & Issues: [github.com/wieslawsoltes/TreeDataGrid](https://github.com/wieslawsoltes/TreeDataGrid)

## License & Trademarks

Licensed under the [MIT License](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/licence.md). TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by Uno Platform, Microsoft, or AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ. All other trademarks are the property of their respective owners.
