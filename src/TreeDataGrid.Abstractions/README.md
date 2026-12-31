# `TreeDataGrid.Abstractions`

Shared framework-neutral core for **TreeDataGrid** (`.NET 8+`, zero UI framework dependencies). Owns flat and hierarchical data sources, column definitions, multi-column and tri-state sorting, filtering, expansion state, and row/cell selection models shared across **Uno Platform**, **WinUI 3**, and **Avalonia®**.

## Version Pairing & Framework Compatibility

TreeDataGrid uses its own independent semantic versioning (`1.0.x`), separate from upstream UI framework release numbers. Pair `TreeDataGrid.Abstractions` with the exact matching version of your target UI package:

| `TreeDataGrid.Abstractions` | Paired UI Package | Targeted UI Framework Version | .NET Target |
|---|---|---|---|
| `1.0.x` | [`TreeDataGrid.Uno`](https://www.nuget.org/packages/TreeDataGrid.Uno/) `1.0.x` | **Uno Platform 7.0+** (`Uno.Sdk` `7.0.22` / `Uno.WinUI` `7.0.65`) | `net10.0`, `net10.0-desktop`, `net10.0-windows10.0.26100` |
| `1.0.x` | [`TreeDataGrid.WinUI`](https://www.nuget.org/packages/TreeDataGrid.WinUI/) `1.0.x` | **WinUI 3 / Windows App SDK 1.7+** (`1.7.250909003`, SDK `10.0.26100`) | `net10.0-windows10.0.26100.0` |
| `1.0.x` | [`TreeDataGrid.A`](https://www.nuget.org/packages/TreeDataGrid.A/) `1.0.x` | **Avalonia® 12.2+** (`Avalonia` `12.2.0`) | `net8.0` |

> Replaces the deprecated `TreeDataGrid.Core` package (`TreeDataGridCore` namespace).

## Installation

Reference `TreeDataGrid.Abstractions` in ViewModel or domain class libraries with no UI dependency:

```bash
dotnet add package TreeDataGrid.Abstractions
```

In your UI head project, install the matching UI package (`TreeDataGrid.Uno`, `TreeDataGrid.WinUI`, or `TreeDataGrid.A`), which brings in `TreeDataGrid.Abstractions` transitively.

## Quick Start (Framework-Neutral ViewModel)

```csharp
using System.Collections.ObjectModel;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;

public class Person
{
    public string? Name { get; set; }
    public bool Enabled { get; set; }
}

public class MainViewModel
{
    public FlatTreeDataGridSource<Person> People { get; }

    public MainViewModel(ObservableCollection<Person> people)
    {
        People = new FlatTreeDataGridSource<Person>(people)
        {
            Columns =
            {
                new TextColumn<Person, string?>("Name", x => x.Name, (x, v) => x.Name = v),
                new CheckBoxColumn<Person>("Enabled", x => x.Enabled, (x, v) => x.Enabled = v),
            },
        };
    }
}
```

Bind directly in Uno Platform, WinUI 3, or Avalonia® views:

```xml
<TreeDataGrid Model="{Binding People}" />
```

On Uno Platform and WinUI 3, `Source="{Binding People}"` also accepts `TreeDataGrid.Abstractions` sources directly.

## Documentation & Source

- Online Docs: [wieslawsoltes.github.io/TreeDataGrid](https://wieslawsoltes.github.io/TreeDataGrid/)
- Framework-Neutral Core Guide: [github.com/wieslawsoltes/TreeDataGrid/blob/master/docs/framework-neutral-core.md](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/docs/framework-neutral-core.md)
- Repository & Issues: [github.com/wieslawsoltes/TreeDataGrid](https://github.com/wieslawsoltes/TreeDataGrid)

## License & Trademarks

Licensed under the [MIT License](https://github.com/wieslawsoltes/TreeDataGrid/blob/master/licence.md). TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by Uno Platform, Microsoft, or AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ. All other trademarks are the property of their respective owners.
