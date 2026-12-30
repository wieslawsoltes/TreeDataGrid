[![NuGet TreeDataGrid.A](https://img.shields.io/nuget/v/TreeDataGrid.A.svg)](https://www.nuget.org/packages/TreeDataGrid.A/)
[![NuGet TreeDataGrid.Abstractions](https://img.shields.io/nuget/v/TreeDataGrid.Abstractions.svg)](https://www.nuget.org/packages/TreeDataGrid.Abstractions/)

# `TreeDataGrid`

## Introduction

`TreeDataGrid` is an independent control for the [Avalonia®](https://github.com/AvaloniaUI/Avalonia) UI framework (requires Avalonia 12.2+) which displays hierarchical and tabular data together in a single view. It is a combination of a `TreeView` and `DataGrid` control.

The control has two modes of operation:

- Hierarchical: data is displayed in a tree with optional columns
- Flat: data is displayed in a 2D table, similar to other `DataGrid` controls

An example of `TreeDataGrid` displaying hierarchical data:

![TreeDataGrid in hierarchical mode](site/images/files.png)

An example of `TreeDataGrid` displaying flat data:

![TreeDataGrid in flat mode](site/images/countries.png)

## Current Status

We accept all issues and pull requests but we answer and review only pull requests and issues that are high quality and align with project scope.

## Quick Start

Install the UI package:

```bash
dotnet add package TreeDataGrid.A
```

Or add a package reference:

```xml
<ItemGroup>
  <PackageReference Include="TreeDataGrid.A" Version="x.y.z" />
</ItemGroup>
```

Add the TreeDataGrid styles after your app theme in `App.axaml`. New Avalonia 12.2 projects use Fluent2 by default.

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

## Basic Usage

### Flat mode

```csharp
using System.Collections.ObjectModel;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;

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

If you prefer to define columns in XAML in Avalonia 12, expose the raw collection instead:

```csharp
using System.Collections.ObjectModel;

public class MainWindowViewModel
{
    public ObservableCollection<Person> People { get; } = new()
    {
        new() { FirstName = "Eleanor", LastName = "Pope", Age = 32 },
        new() { FirstName = "Jeremy", LastName = "Navarro", Age = 74 },
    };
}
```

```xml
<TreeDataGrid ItemsSource="{Binding People}"
              SelectionMode="Row,Multiple"
              SelectedItem="{Binding SelectedPerson, Mode=TwoWay}"
              SelectedItems="{Binding SelectedPeople}"
              AreAlternatingRowsEnabled="True"
              GridLinesVisibility="Horizontal"
              AllowTriStateSorting="True"
              RowActivationCommand="{Binding OpenPersonCommand}">
  <TreeDataGrid.SortDescriptions>
    <TreeDataGridSortDescription SortMemberPath="LastName" Direction="Ascending"/>
    <TreeDataGridSortDescription SortMemberPath="FirstName" Direction="Ascending"/>
  </TreeDataGrid.SortDescriptions>
  <TreeDataGridRowNumberColumn Header="#" Width="48"/>
  <TreeDataGridTextColumn Header="First Name"
                          Binding="{Binding FirstName}"/>
  <TreeDataGridTextColumn Header="Last Name"
                          Binding="{Binding LastName}"/>
  <TreeDataGridTextColumn Header="Age"
                          IsVisible="{Binding ShowAgeColumn}"
                          Binding="{Binding Age}"/>
</TreeDataGrid>
```

Declarative XAML columns support dynamic bindings (`Header`, `Width`, `IsVisible`, `HeaderTemplate`, `CellClasses`, `CellTheme`, `AutomationProperties.AutomationId`), `SortMemberPath` (including dotted paths and shared-path sort indicator sync), `Ctrl/Cmd+Click` sort reset and `ClearSort()`, two-way `SelectedItem`/`SelectedItems`, `ScrollIntoView(item / IndexPath)`, empty-state header retention, `ColumnFittingMode`, row numbering/activation with interactive tap isolation, and high-throughput cell recycling.

### Hierarchical mode

```csharp
using System.Collections.ObjectModel;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;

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

Bind code-defined sources in XAML (both modes):

```xml
<TreeDataGrid Source="{Binding Source}" />
```

## Build and Package

Build, test, and pack the complete solution:

```bash
dotnet restore TreeDataGrid.slnx
dotnet build TreeDataGrid.slnx -c Release --no-restore
dotnet test tests/TreeDataGrid.A.Tests/TreeDataGrid.A.Tests.csproj -c Release
dotnet pack TreeDataGrid.slnx -c Release --no-build -o artifacts/packages
python3 build/verify-package-layout.py artifacts/packages
```

Packages are generated in `artifacts/packages` (`.nupkg` and `.snupkg`). The
solution produces `TreeDataGrid.Abstractions` and `TreeDataGrid.A` (version `1.0.0`,
shipping `TreeDataGrid.A.dll` and the `avares://TreeDataGrid.A/` theme URI under the
`TreeDataGrid.Controls.A` namespace for Avalonia 12.2+). Legacy `11.x` and `12.x`
`TreeDataGrid`, `TreeDataGrid.Controls.Avalonia`, and `TreeDataGrid.Core` packages are
deprecated in favor of `TreeDataGrid.A` and `TreeDataGrid.Abstractions`.
See [Package and assembly identity](docs/package-identity.md).

## Build Documentation

Build docs locally:

```bash
./build-docs.sh
```

Serve docs locally:

```bash
./serve-docs.sh
```

Default local URL: `http://127.0.0.1:8080`  
Override host/port with `DOCS_HOST` and `DOCS_PORT`.

Generated docs output is written to `site/.lunet/build/www`.

## Getting Started

- [Articles Home](site/articles/readme.md)
- [Installation](site/articles/getting-started/installation.md)
- [Quickstart Flat](site/articles/getting-started/quickstart-flat.md)
- [Quickstart Hierarchical](site/articles/getting-started/quickstart-hierarchical.md)
- [Columns, Cells, and Rows](site/articles/concepts/columns-cells-rows.md)
- [Selection Models](site/articles/concepts/selection-models.md)
- [Troubleshooting](site/articles/guides/troubleshooting.md)

## License & Trademarks

- Main project license: [licence.md](licence.md)
- Preserved original upstream license: [LICENSE-AVALONIA](LICENSE-AVALONIA)
- Independence and attribution notice: [NOTICE.md](NOTICE.md)

TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ. All other trademarks are the property of their respective owners.

## Framework-neutral ViewModels

Use `TreeDataGrid.Abstractions` for ViewModel-owned sources, columns, sorting, selection and expansion without an Avalonia dependency. Views should use the `TreeDataGrid.A` package. See [migration and ownership](docs/framework-neutral-core.md).
