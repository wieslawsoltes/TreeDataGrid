[![NuGet TreeDataGrid.Uno](https://img.shields.io/nuget/v/TreeDataGrid.Uno.svg?label=TreeDataGrid.Uno)](https://www.nuget.org/packages/TreeDataGrid.Uno/)
[![Downloads TreeDataGrid.Uno](https://img.shields.io/nuget/dt/TreeDataGrid.Uno.svg?label=downloads)](https://www.nuget.org/packages/TreeDataGrid.Uno/)
[![NuGet TreeDataGrid.WinUI](https://img.shields.io/nuget/v/TreeDataGrid.WinUI.svg?label=TreeDataGrid.WinUI)](https://www.nuget.org/packages/TreeDataGrid.WinUI/)
[![Downloads TreeDataGrid.WinUI](https://img.shields.io/nuget/dt/TreeDataGrid.WinUI.svg?label=downloads)](https://www.nuget.org/packages/TreeDataGrid.WinUI/)
[![NuGet TreeDataGrid.A](https://img.shields.io/nuget/v/TreeDataGrid.A.svg?label=TreeDataGrid.A)](https://www.nuget.org/packages/TreeDataGrid.A/)
[![Downloads TreeDataGrid.A](https://img.shields.io/nuget/dt/TreeDataGrid.A.svg?label=downloads)](https://www.nuget.org/packages/TreeDataGrid.A/)
[![NuGet TreeDataGrid.Abstractions](https://img.shields.io/nuget/v/TreeDataGrid.Abstractions.svg?label=TreeDataGrid.Abstractions)](https://www.nuget.org/packages/TreeDataGrid.Abstractions/)
[![Downloads TreeDataGrid.Abstractions](https://img.shields.io/nuget/dt/TreeDataGrid.Abstractions.svg?label=downloads)](https://www.nuget.org/packages/TreeDataGrid.Abstractions/)

# `TreeDataGrid`

## Introduction

`TreeDataGrid` is an independent combined `TreeView` and `DataGrid` control for **[Uno Platform](https://platform.uno/)** (7.0+), **[WinUI 3](https://learn.microsoft.com/windows/apps/winui/winui3/)** (Windows App SDK), and **[Avalonia®](https://github.com/AvaloniaUI/Avalonia)** (12.2+), built on a shared framework-neutral core (`TreeDataGrid.Abstractions`). It displays hierarchical and tabular data together in a single virtualized view.

The control has two modes of operation:

- **Hierarchical**: data is displayed in a tree with optional columns
- **Flat**: data is displayed in a 2D table, similar to other `DataGrid` controls

Shared capabilities across Uno Platform, WinUI 3, and Avalonia® include:

- Declarative XAML columns (`ItemsSource`, live `Header`/`Width`/`IsVisible`/`HeaderTemplate`/`AutomationId` updates, `TreeDataGridRowNumberColumn`) and fluent code-behind sources (`Source` / `Model`)
- Multi-column and tri-state sorting (`SortDescriptions`, `SortMemberPath` including nested paths, `Ctrl/Cmd+Click` sort reset, `ColumnSorting`, `SortCommand`, `ResetSortCommand`)
- Row and cell selection with two-way `SelectedItem` / `SelectedItems`, `PreserveSelectionOnSourceReset`, and incremental text search
- Inline cell editing (`F2`, `DoubleTap`, `Enter`, `Space`), conditional per-cell disabling (`IsEnabledSelector` and `IsEnabledBinding`), row activation, and drag-and-drop row reordering
- Virtualized rows and cells, `ColumnFittingMode` (`Standard` / `FitToViewport`), alternating rows, gridlines, theming, and UI Automation peers

An example of `TreeDataGrid` displaying hierarchical data:

![TreeDataGrid in hierarchical mode](site/images/files.png)

An example of `TreeDataGrid` displaying flat data:

![TreeDataGrid in flat mode](site/images/countries.png)

## NuGet Packages

TreeDataGrid uses its own independent semantic versioning (`1.0.x`) rather than mirroring upstream UI framework release numbers. Always keep your UI package and `TreeDataGrid.Abstractions` on the same version (pulled transitively).

| Package | Targeted Framework Version | .NET Target(s) | Root Namespace | Version | Downloads |
|---|---|---|---|---|---|
| [`TreeDataGrid.Uno`](https://www.nuget.org/packages/TreeDataGrid.Uno/) | **Uno Platform 7.0+** (`Uno.Sdk` `7.0.22` / `Uno.WinUI` `7.0.65`, Windows App SDK `1.7+` on Windows head) | `net10.0`, `net10.0-desktop`, `net10.0-windows10.0.26100` | `TreeDataGrid.Controls.Uno` | [![NuGet](https://img.shields.io/nuget/v/TreeDataGrid.Uno.svg)](https://www.nuget.org/packages/TreeDataGrid.Uno/) | [![Downloads](https://img.shields.io/nuget/dt/TreeDataGrid.Uno.svg)](https://www.nuget.org/packages/TreeDataGrid.Uno/) |
| [`TreeDataGrid.WinUI`](https://www.nuget.org/packages/TreeDataGrid.WinUI/) | **WinUI 3 / Windows App SDK 1.7+** (`1.7.250909003`, Windows SDK `10.0.26100`) | `net10.0-windows10.0.26100.0` | `TreeDataGrid.Controls.Uno` | [![NuGet](https://img.shields.io/nuget/v/TreeDataGrid.WinUI.svg)](https://www.nuget.org/packages/TreeDataGrid.WinUI/) | [![Downloads](https://img.shields.io/nuget/dt/TreeDataGrid.WinUI.svg)](https://www.nuget.org/packages/TreeDataGrid.WinUI/) |
| [`TreeDataGrid.A`](https://www.nuget.org/packages/TreeDataGrid.A/) | **Avalonia® 12.2+** (`Avalonia` `12.2.0`) | `net8.0` | `TreeDataGrid.Controls.A` | [![NuGet](https://img.shields.io/nuget/v/TreeDataGrid.A.svg)](https://www.nuget.org/packages/TreeDataGrid.A/) | [![Downloads](https://img.shields.io/nuget/dt/TreeDataGrid.A.svg)](https://www.nuget.org/packages/TreeDataGrid.A/) |
| [`TreeDataGrid.Abstractions`](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) | **Framework-Neutral Core** (zero UI framework dependencies) | `net8.0` | `TreeDataGrid.Abstractions` | [![NuGet](https://img.shields.io/nuget/v/TreeDataGrid.Abstractions.svg)](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) | [![Downloads](https://img.shields.io/nuget/dt/TreeDataGrid.Abstractions.svg)](https://www.nuget.org/packages/TreeDataGrid.Abstractions/) |

### Release Version Pairing

| TreeDataGrid Release | `TreeDataGrid.Uno` (Uno Platform) | `TreeDataGrid.WinUI` (WinUI 3) | `TreeDataGrid.A` (Avalonia®) | `TreeDataGrid.Abstractions` |
|---|---|---|---|---|
| `1.0.x` | Uno Platform `7.0+` (`Uno.Sdk` `7.0.22` / `Uno.WinUI` `7.0.65`, `.NET 10`) | Windows App SDK `1.7+` (`1.7.250909003`, SDK `10.0.26100`, `.NET 10`) | Avalonia® `12.2+` (`12.2.0`, `.NET 8+`) | `.NET 8+` (pairs with matching `1.0.x` UI packages) |

Each package ships its own tailored NuGet README (`src/TreeDataGrid.Uno/README.md`, `src/TreeDataGrid.WinUI/README.md`, `src/TreeDataGrid.A/README.md`, `src/TreeDataGrid.Abstractions/README.md`). Legacy `11.x` and `12.x` `TreeDataGrid`, `TreeDataGrid.Controls.Avalonia`, and `TreeDataGrid.Core` packages are deprecated in favor of `TreeDataGrid.Uno`, `TreeDataGrid.WinUI`, `TreeDataGrid.A`, and `TreeDataGrid.Abstractions`. See [Package and assembly identity](docs/package-identity.md).

## Current Status

We accept all issues and pull requests, and we answer and review pull requests and issues that are high quality and align with project scope.

## Quick Start

### Uno Platform (and WinUI 3)

Install the Uno Platform UI package (or `TreeDataGrid.WinUI` for a standalone WinUI 3 / Windows App SDK project):

```bash
dotnet add package TreeDataGrid.Uno
```

Or add a package reference:

```xml
<ItemGroup>
  <PackageReference Include="TreeDataGrid.Uno" Version="1.0.1" />
</ItemGroup>
```

Default styles are bundled automatically in `Themes/Generic.xaml`, and `<TreeDataGrid>` plus its declarative column elements work without an explicit XAML namespace prefix via Uno's `[XmlnsDefinition]` and the package's `buildTransitive` targets:

```xml
<Page x:Class="MyApp.MainPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <TreeDataGrid ItemsSource="{Binding People}"
                SelectionMode="Row,Multiple"
                SelectedItem="{Binding SelectedPerson, Mode=TwoWay}"
                SelectedItems="{Binding SelectedPeople}"
                AreAlternatingRowsEnabled="True"
                GridLinesVisibility="Horizontal"
                AllowTriStateSorting="True"
                RowActivationCommand="{Binding OpenPersonCommand}">
    <TreeDataGrid.SortDescriptions>
      <TreeDataGridSortDescription SortMemberPath="LastName" Direction="Ascending" />
      <TreeDataGridSortDescription SortMemberPath="FirstName" Direction="Ascending" />
    </TreeDataGrid.SortDescriptions>
    <TreeDataGridRowNumberColumn Header="#" Width="48" />
    <TreeDataGridTextColumn Header="First Name" Binding="{Binding FirstName}" />
    <TreeDataGridTextColumn Header="Last Name" Binding="{Binding LastName}" />
    <TreeDataGridTextColumn Header="Age" IsVisible="{Binding ShowAgeColumn}" Binding="{Binding Age}" />
  </TreeDataGrid>
</Page>
```

See the [Uno Platform documentation](site/articles/uno/readme.md), [Uno port status](docs/uno-port-status.md), and [WinUI 3 port status](docs/winui-port-status.md) for Skia Desktop, WebAssembly trimming (`TreeDataGrid.Binding.ReflectionEnabled = false`), and Windows App SDK guidance.

### Avalonia® 12.2+

Install the UI package for Avalonia® 12.2+:

```bash
dotnet add package TreeDataGrid.A
```

Or add a package reference:

```xml
<ItemGroup>
  <PackageReference Include="TreeDataGrid.A" Version="1.0.1" />
</ItemGroup>
```

Add the TreeDataGrid styles after your app theme in `App.axaml`. New Avalonia 12.2 projects use Fluent2 by default:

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

## Basic Usage

### Flat Mode (Shared `TreeDataGrid.Abstractions` + Uno Platform / Avalonia®)

With `TreeDataGrid.Abstractions`, ViewModels stay completely framework-neutral and bind directly to Uno Platform (`TreeDataGrid.Uno`), WinUI 3 (`TreeDataGrid.WinUI`), or Avalonia® (`TreeDataGrid.A`):

```csharp
using System.Collections.ObjectModel;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;

public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int Age { get; set; }
}

public class MainViewModel
{
    private readonly ObservableCollection<Person> _people = new()
    {
        new() { FirstName = "Eleanor", LastName = "Pope", Age = 32 },
        new() { FirstName = "Jeremy", LastName = "Navarro", Age = 74 },
    };

    public FlatTreeDataGridSource<Person> Source { get; }

    public MainViewModel()
    {
        Source = new FlatTreeDataGridSource<Person>(_people)
        {
            Columns =
            {
                new TextColumn<Person, string?>("First Name", x => x.FirstName),
                new TextColumn<Person, string?>("Last Name", x => x.LastName),
                new TextColumn<Person, int>("Age", x => x.Age),
            },
        };
    }
}
```

Or use the fluent column helpers in `TreeDataGrid.Controls.Uno` (Uno Platform / WinUI 3) or `TreeDataGrid.Controls.A` (Avalonia®):

```csharp
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno; // or TreeDataGrid.Controls.A for Avalonia

Source = new FlatTreeDataGridSource<Person>(_people)
    .WithTextColumn("First Name", x => x.FirstName)
    .WithTextColumn("Last Name", x => x.LastName)
    .WithTextColumn("Age", x => x.Age);
```

### Hierarchical Mode

```csharp
using System.Collections.ObjectModel;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;

public class Person
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int Age { get; set; }
    public ObservableCollection<Person> Children { get; } = new();
}

public class MainViewModel
{
    private readonly ObservableCollection<Person> _people = new();

    public HierarchicalTreeDataGridSource<Person> Source { get; }

    public MainViewModel()
    {
        Source = new HierarchicalTreeDataGridSource<Person>(_people)
        {
            Columns =
            {
                new HierarchicalExpanderColumn<Person>(
                    new TextColumn<Person, string?>("First Name", x => x.FirstName),
                    x => x.Children),
                new TextColumn<Person, string?>("Last Name", x => x.LastName),
                new TextColumn<Person, int>("Age", x => x.Age),
            },
        };
    }
}
```

Bind a framework-neutral source in XAML (Uno Platform, WinUI 3, or Avalonia®):

```xml
<!-- Works in Uno Platform, WinUI 3, and Avalonia -->
<TreeDataGrid Model="{Binding Source}" />
<!-- Or Source="{Binding Source}" on UI-typed / Uno sources -->
<TreeDataGrid Source="{Binding Source}" />
```

Declarative XAML columns (`ItemsSource`) support dynamic bindings (`Header`, `Width`, `IsVisible`, `HeaderTemplate`, `AutomationProperties.AutomationId`), `SortMemberPath` (including dotted paths and shared-path sort indicator sync), `Ctrl/Cmd+Click` sort reset and `ClearSort()`, two-way `SelectedItem`/`SelectedItems`, `ScrollIntoView(item / IndexPath)`, empty-state header retention, `ColumnFittingMode`, row numbering/activation with interactive tap isolation, per-cell `IsEnabledBinding`, and high-throughput cell recycling.

## Running the Samples

**Uno Platform** (11 tabs — Declarative Showcase, Disabled Cells, Template Column Reuse, People, Countries, Find Displayed Row, BringIntoView, Files, Wikipedia, Drag/Drop, and Custom Skia Cell Rendering):

```bash
TreeDataGridUnoSampleTargetFrameworks=net10.0-desktop \
  dotnet run --project samples/TreeDataGridUnoSample/TreeDataGridUnoSample.csproj -c Release -f net10.0-desktop

# Activity Monitor sample
TreeDataGridUnoSampleTargetFrameworks=net10.0-desktop \
  dotnet run --project samples/TreeDataGridUnoActivityMonitor/TreeDataGridUnoActivityMonitor.csproj -c Release -f net10.0-desktop
```

**WinUI 3** (Windows):

```powershell
./build/validate-winui.ps1
```

**Avalonia®**:

```bash
dotnet run --project samples/TreeDataGridDemo/TreeDataGridDemo.csproj -c Release
dotnet run --project samples/TreeDataGridCoreDemo/TreeDataGridCoreDemo.csproj -c Release
```

## Build and Package

### Uno Platform & Shared Core

```bash
TreeDataGridUnoSampleTargetFrameworks=net10.0-desktop \
  dotnet build solutions/TreeDataGrid.Uno.slnx -c Release
dotnet test tests/TreeDataGrid.Abstractions.Tests/TreeDataGrid.Abstractions.Tests.csproj -c Release
dotnet test tests/TreeDataGrid.Uno.Tests/TreeDataGrid.Uno.Tests.csproj -c Release -p:TreeDataGridUnoTargetFrameworks=net10.0
dotnet test samples/TreeDataGridUnoSample.Tests/TreeDataGridUnoSample.Tests.csproj -c Release
dotnet test tests/TreeDataGrid.Parity.Tests/TreeDataGrid.Parity.Tests.csproj -c Release -p:TreeDataGridUnoTargetFrameworks=net10.0
python3 build/run-uno-native-suites.py --local --jobs 3
```

Pack `TreeDataGrid.Abstractions` and `TreeDataGrid.Uno`:

```bash
dotnet pack src/TreeDataGrid.Abstractions/TreeDataGrid.Abstractions.csproj -c Release -o artifacts/uno-pack
dotnet pack src/TreeDataGrid.Uno/TreeDataGrid.Uno.csproj -c Release -o artifacts/uno-pack
python3 build/verify-uno-package.py artifacts/uno-pack 1.0.0 --without-windows
```

### Avalonia® & Shared Core

```bash
dotnet restore TreeDataGrid.slnx
dotnet build TreeDataGrid.slnx -c Release --no-restore
dotnet test tests/TreeDataGrid.Abstractions.Tests/TreeDataGrid.Abstractions.Tests.csproj -c Release
dotnet test tests/TreeDataGrid.A.Tests/TreeDataGrid.A.Tests.csproj -c Release
dotnet pack TreeDataGrid.slnx -c Release --no-build -o artifacts/packages
python3 build/verify-package-layout.py artifacts/packages
```

## Documentation

Browse the online documentation at **[wieslawsoltes.github.io/TreeDataGrid](https://wieslawsoltes.github.io/TreeDataGrid/)** or start with these guides:

- [Uno Platform & WinUI 3 Documentation](site/articles/uno/readme.md)
- [Uno Port Status & Architecture](docs/uno-port-status.md)
- [WinUI 3 Port Status](docs/winui-port-status.md)
- [Framework-Neutral Core (`TreeDataGrid.Abstractions`)](docs/framework-neutral-core.md)
- [Package and Assembly Identity](docs/package-identity.md)
- [Articles Home](site/articles/readme.md)
- [Installation (Uno Platform, WinUI 3, and Avalonia®)](site/articles/getting-started/installation.md)
- [Quickstart: Flat](site/articles/getting-started/quickstart-flat.md)
- [Quickstart: Hierarchical](site/articles/getting-started/quickstart-hierarchical.md)
- [Columns, Cells, and Rows](site/articles/concepts/columns-cells-rows.md)
- [Selection Models](site/articles/concepts/selection-models.md)
- [Engineering: Post-Fork Optimizations, Bug Fixes & Avalonia® Architectural Findings](site/articles/engineering/readme.md)
- [Uno Platform Performance Findings](docs/uno-performance-findings.md)
- [Troubleshooting](site/articles/guides/troubleshooting.md)

### Build Documentation Locally

```bash
./build-docs.sh
./check-docs.sh
./serve-docs.sh
```

Default local URL: `http://127.0.0.1:8080` (override host/port with `DOCS_HOST` and `DOCS_PORT`). Generated output is written to `site/.lunet/build/www`.

## License & Trademarks

- Main project license: [licence.md](licence.md)
- Preserved original upstream license: [LICENSE-AVALONIA](LICENSE-AVALONIA)
- Independence and attribution notice: [NOTICE.md](NOTICE.md)
- Third-party notices: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)

TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by Uno Platform, Microsoft, or AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ. All other trademarks are the property of their respective owners.
