# `TreeDataGrid` (`release/11.x` — End of Life / Deprecated)

> **Deprecated:** The `11.x` release line (legacy `TreeDataGrid`, `TreeDataGrid.Controls.Avalonia`, and `TreeDataGrid.Core` packages) is end-of-life and no longer publishes releases.
> Migrate to [`TreeDataGrid.A`](https://www.nuget.org/packages/TreeDataGrid.A/) and [`TreeDataGrid.Abstractions`](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) (`1.0.0`, targeting Avalonia® 12.2+) on the [`master`](https://github.com/wieslawsoltes/TreeDataGrid/tree/master) branch.
>
> TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ.

---

## Introduction

`TreeDataGrid` is a control for the [Avalonia](https://github.com/AvaloniaUI/Avalonia) UI framework which displays hierarchical and tabular data together in a single view. It is a combination of a `TreeView` and `DataGrid` control.

The control has two modes of operation:

- Hierarchical: data is displayed in a tree with optional columns
- Flat: data is displayed in a 2D table, similar to other `DataGrid` controls

An example of `TreeDataGrid` displaying hierarchical data:

![TreeDataGrid in hierarchical mode](docfx/images/files.png)

An example of `TreeDataGrid` displaying flat data:

![TreeDataGrid in flat mode](docfx/images/countries.png)

## Current Status

We accept all issues and pull requests but we answer and review only pull requests and issues that are high quality and align with project scope.

## Quick Start

For new Avalonia applications, install the platform-specific package:

```bash
dotnet add package TreeDataGrid.Controls.Avalonia
```

Or add a package reference:

```xml
<ItemGroup>
  <PackageReference Include="TreeDataGrid.Controls.Avalonia" Version="x.y.z" />
</ItemGroup>
```

Add the theme to `App.axaml`:

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="AvaloniaApplication.App">
  <Application.Styles>
    <FluentTheme/>
    <StyleInclude Source="avares://TreeDataGrid.Avalonia/Themes/Fluent.axaml"/>
  </Application.Styles>
</Application>
```

## Basic Usage

### Flat mode

```csharp
using System.Collections.ObjectModel;
using Avalonia.Controls.Models.TreeDataGrid;

public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int Age { get; set; }
}

public class MainWindowViewModel
{
    private readonly ObservableCollection<Person> _people = new()
    {
        new() { FirstName = "Eleanor", LastName = "Pope", Age = 32 },
        new() { FirstName = "Jeremy", LastName = "Navarro", Age = 74 },
    };

    public FlatTreeDataGridSource<Person> Source { get; }

    public MainWindowViewModel()
    {
        Source = new FlatTreeDataGridSource<Person>(_people)
        {
            Columns =
            {
                new TextColumn<Person, string>("First Name", x => x.FirstName),
                new TextColumn<Person, string>("Last Name", x => x.LastName),
                new TextColumn<Person, int>("Age", x => x.Age),
            },
        };
    }
}
```

### Hierarchical mode

```csharp
using System.Collections.ObjectModel;
using Avalonia.Controls.Models.TreeDataGrid;

public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int Age { get; set; }
    public ObservableCollection<Person> Children { get; } = new();
}

public class MainWindowViewModel
{
    private readonly ObservableCollection<Person> _people = new();

    public HierarchicalTreeDataGridSource<Person> Source { get; }

    public MainWindowViewModel()
    {
        Source = new HierarchicalTreeDataGridSource<Person>(_people)
        {
            Columns =
            {
                new HierarchicalExpanderColumn<Person>(
                    new TextColumn<Person, string>("First Name", x => x.FirstName),
                    x => x.Children),
                new TextColumn<Person, string>("Last Name", x => x.LastName),
                new TextColumn<Person, int>("Age", x => x.Age),
            },
        };
    }
}
```

Bind in XAML (both modes):

```xml
<TreeDataGrid Source="{Binding Source}" />
```

## Build and Package

Build, test, and pack the complete solution:

```bash
dotnet restore Avalonia.Controls.TreeDataGrid.slnx
dotnet build Avalonia.Controls.TreeDataGrid.slnx -c Release --no-restore
dotnet test tests/Avalonia.Controls.TreeDataGrid.Tests/Avalonia.Controls.TreeDataGrid.Tests.csproj -c Release
dotnet pack Avalonia.Controls.TreeDataGrid.slnx -c Release --no-build -o artifacts/packages
python3 build/verify-package-layout.py artifacts/packages
```

Packages are generated in `artifacts/packages` (`.nupkg` and `.snupkg`). The
solution produces `TreeDataGrid.Core`, `TreeDataGrid.Controls.Avalonia`, and the compatibility
`TreeDataGrid` package. Existing applications may keep `TreeDataGrid` and its
`avares://Avalonia.Controls.TreeDataGrid/` theme URI. Do not reference both UI
packages in one application. See [Avalonia package identity](docs/avalonia-package.md).

## Build Documentation

Build docs locally:

```bash
./build-docs.sh
```

Serve docs locally:

```bash
./serve-docs.sh
```

Generated docs output is written to `_site`.

## Getting Started

- [Installation](docfx/articles/installation.md)
- [Creating a flat `TreeDataGrid`](docfx/articles/get-started-flat.md)
- [Creating a hierarchical `TreeDataGrid`](docfx/articles/get-started-hierarchical.md)
- [Supported column types](docfx/articles/column-types.md)
- [Selection](docfx/articles/selection.md)

## License

- Main project license: [licence.md](licence.md)
- Preserved original upstream license: [LICENSE-AVALONIA](LICENSE-AVALONIA)

## Framework-neutral ViewModels

Use `TreeDataGrid.Core` for ViewModel-owned sources, columns, sorting, selection and expansion without an Avalonia dependency. New views should use the `TreeDataGrid.Controls.Avalonia` package; existing `TreeDataGrid` consumers remain supported. See [migration and ownership](docs/framework-neutral-core.md).
