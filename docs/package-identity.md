# Package and Assembly Identity

Starting with `1.0.0`, TreeDataGrid uses its own independent semantic versioning (`1.0.x`), separate from Uno Platform, Windows App SDK, and Avalonia® release numbers. Each package ships its own tailored `README.md` inside its `.nupkg`:

| Package | TreeDataGrid Version | Targeted Framework Version | .NET Target(s) | Assembly | Root Namespace |
|---|---|---|---|---|---|
| `TreeDataGrid.Uno` | `1.0.x` | **Uno Platform 7.0+** (`Uno.Sdk` `7.0.22` / `Uno.WinUI` `7.0.65`, Windows App SDK `1.7+`) | `net10.0`, `net10.0-desktop`, `net10.0-windows10.0.26100` | `TreeDataGrid.Uno.dll` | `TreeDataGrid.Controls.Uno` |
| `TreeDataGrid.WinUI` | `1.0.x` | **WinUI 3 / Windows App SDK 1.7+** (`1.7.250909003`, SDK `10.0.26100`) | `net10.0-windows10.0.26100.0` | `TreeDataGrid.WinUI.dll` | `TreeDataGrid.Controls.Uno` |
| `TreeDataGrid.A` | `1.0.x` | **Avalonia® 12.2+** (`Avalonia` `12.2.0`) | `net8.0` | `TreeDataGrid.A.dll` | `TreeDataGrid.Controls.A` |
| `TreeDataGrid.Abstractions` | `1.0.x` | Shared framework-neutral core (zero UI dependencies) | `net8.0` | `TreeDataGrid.Abstractions.dll` | `TreeDataGrid.Abstractions` |

Each UI package brings in the exact matching `TreeDataGrid.Abstractions` version transitively.

## Installation

### Uno Platform (`TreeDataGrid.Uno`)

Reference `TreeDataGrid.Uno` in your Uno Platform project:

```xml
<PackageReference Include="TreeDataGrid.Uno" Version="1.0.0" />
```

`TreeDataGrid.Uno` bundles three targets: `net10.0` (Uno Skia WebAssembly / reference builds), `net10.0-desktop` (Uno Skia Desktop on macOS, Linux, and Win32), and `net10.0-windows10.0.26100` (Windows App SDK).

- Default control templates and brushes are bundled automatically in `Themes/Generic.xaml`.
- Unprefixed `<TreeDataGrid>` and column elements work directly in XAML via `[XmlnsDefinition]` (Uno heads) and `buildTransitive/TreeDataGrid.Uno.targets` (Windows App SDK heads and `Style.TargetType`). Explicit prefixes (`xmlns:tdg="using:TreeDataGrid.Controls.Uno"`) also work.
- In C#, public UI types live under `TreeDataGrid.Controls.Uno` (and sub-namespaces such as `TreeDataGrid.Controls.Uno.Models.TreeDataGrid`, `TreeDataGrid.Controls.Uno.Primitives`, `TreeDataGrid.Controls.Uno.Selection`, and `TreeDataGrid.Controls.Uno.Presentation`). To avoid repeating per-file aliases with the top-level `TreeDataGrid` namespace, place `using TreeDataGrid.Controls.Uno;` after your `namespace` declaration (zero aliases in C# 10+), or opt into a project-wide global alias via `<TreeDataGridImplicitControlAlias>true</TreeDataGridImplicitControlAlias>` / `<TreeDataGridControlAlias>MyGrid</TreeDataGridControlAlias>` in `.csproj` or `Directory.Build.props` (or `global using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;`).

### WinUI 3 (`TreeDataGrid.WinUI`)

For standalone WinUI 3 (Windows App SDK) projects without Uno.Sdk, reference `TreeDataGrid.WinUI`:

```xml
<PackageReference Include="TreeDataGrid.WinUI" Version="1.0.0" />
```

`TreeDataGrid.WinUI` links the same sources, `Themes/Generic.xaml`, `TreeDataGrid.Controls.Uno` namespaces, and `buildTransitive` unprefixed-XAML support as `TreeDataGrid.Uno`. See [WinUI 3 port status](winui-port-status.md).

### Avalonia® 12.2+ (`TreeDataGrid.A`)

Reference `TreeDataGrid.A` in your Avalonia® UI project:

```xml
<PackageReference Include="TreeDataGrid.A" Version="1.0.0" />
```

Use its assembly name in theme resource URIs:

```xml
<StyleInclude Source="avares://TreeDataGrid.A/Themes/Fluent.axaml" />
```

In XAML, controls are available under both the project XML namespace (`xmlns:tdg="https://github.com/wieslawsoltes/TreeDataGrid"`) and the default Avalonia XML namespace (`https://github.com/avaloniaui`).

In C#, public UI types live under `TreeDataGrid.Controls.A` (and sub-namespaces such as `TreeDataGrid.Controls.A.Models.TreeDataGrid`, `TreeDataGrid.Controls.A.Primitives`, `TreeDataGrid.Controls.A.Selection`, and `TreeDataGrid.Controls.A.Presentation`). Because `TreeDataGrid` is also the top-level namespace segment, avoid repeating per-file aliases by placing `using TreeDataGrid.Controls.A;` after your `namespace` declaration (zero aliases in C# 10+), or opt into a project-wide global alias via `<TreeDataGridImplicitControlAlias>true</TreeDataGridImplicitControlAlias>` / `<TreeDataGridControlAlias>MyGrid</TreeDataGridControlAlias>` in `.csproj` or `Directory.Build.props` (or `global using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;`).

## Migration from Legacy Packages & 11.x Deprecation

- Legacy `11.x` releases are deprecated and no longer receive new releases; migrate to `TreeDataGrid.Uno` (Uno Platform 7.0+), `TreeDataGrid.WinUI` (WinUI 3), or `TreeDataGrid.A` (Avalonia® 12.2+) at version `1.0.0` (existing pinned `11.x` projects continue to restore from NuGet).
- Replace `TreeDataGrid` (<= 12.2.0) or deprecated `TreeDataGrid.Controls.Avalonia` package references with `TreeDataGrid.A` (or `TreeDataGrid.Uno` when porting to Uno Platform).
- Replace `TreeDataGrid.Core` package references with `TreeDataGrid.Abstractions` and update `using TreeDataGridCore;` to `using TreeDataGrid.Abstractions;`.
- For Avalonia®, replace `avares://Avalonia.Controls.TreeDataGrid/...` or `avares://TreeDataGrid.Avalonia/...` theme URIs with `avares://TreeDataGrid.A/...`, and update `Avalonia.Controls.*` TreeDataGrid namespaces to `TreeDataGrid.Controls.A.*`.

## Trademarks & Independence

TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by Uno Platform, Microsoft, or AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ. All other trademarks are the property of their respective owners.
