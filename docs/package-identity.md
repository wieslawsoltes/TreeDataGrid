# Package and Assembly Identity

Starting with `1.0.0`, TreeDataGrid ships independent UI packages for **Uno Platform**, **WinUI 3**, and **Avalonia®** alongside a shared framework-neutral abstractions package:

| Package | Assembly | Root Namespace | Purpose |
|---|---|---|---|
| `TreeDataGrid.Uno` | `TreeDataGrid.Uno.dll` | `TreeDataGrid.Controls.Uno` | Independent UI controls, presentation, input, and themes for **Uno Platform** 7.0+ (Skia Desktop, WebAssembly, Windows App SDK) |
| `TreeDataGrid.WinUI` | `TreeDataGrid.WinUI.dll` | `TreeDataGrid.Controls.Uno` | Independent UI controls, presentation, input, and themes for **WinUI 3** (Windows App SDK), built from the same sources as `TreeDataGrid.Uno` |
| `TreeDataGrid.A` | `TreeDataGrid.A.dll` | `TreeDataGrid.Controls.A` | Independent UI controls, presentation, input, and themes for **Avalonia®** 12.2+ |
| `TreeDataGrid.Abstractions` | `TreeDataGrid.Abstractions.dll` | `TreeDataGrid.Abstractions` | Shared framework-neutral models, columns, sorting, filtering, selection, and expansion (zero UI framework dependencies) |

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
- In C#, public UI types live under `TreeDataGrid.Controls.Uno` (and sub-namespaces such as `TreeDataGrid.Controls.Uno.Models.TreeDataGrid`, `TreeDataGrid.Controls.Uno.Primitives`, `TreeDataGrid.Controls.Uno.Selection`, and `TreeDataGrid.Controls.Uno.Presentation`). Alias the control class when referencing it directly in C#:

```csharp
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;
```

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

In C#, public UI types live under `TreeDataGrid.Controls.A` (and sub-namespaces such as `TreeDataGrid.Controls.A.Models.TreeDataGrid`, `TreeDataGrid.Controls.A.Primitives`, `TreeDataGrid.Controls.A.Selection`, and `TreeDataGrid.Controls.A.Presentation`). Because `TreeDataGrid` is also the top-level namespace segment, alias the control class when referencing it directly in C#:

```csharp
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;
```

## Migration from Legacy Packages & 11.x Deprecation

- Legacy `11.x` releases are deprecated and no longer receive new releases; migrate to `TreeDataGrid.Uno` (Uno Platform 7.0+), `TreeDataGrid.WinUI` (WinUI 3), or `TreeDataGrid.A` (Avalonia® 12.2+) at version `1.0.0` (existing pinned `11.x` projects continue to restore from NuGet).
- Replace `TreeDataGrid` (<= 12.2.0) or deprecated `TreeDataGrid.Controls.Avalonia` package references with `TreeDataGrid.A` (or `TreeDataGrid.Uno` when porting to Uno Platform).
- Replace `TreeDataGrid.Core` package references with `TreeDataGrid.Abstractions` and update `using TreeDataGridCore;` to `using TreeDataGrid.Abstractions;`.
- For Avalonia®, replace `avares://Avalonia.Controls.TreeDataGrid/...` or `avares://TreeDataGrid.Avalonia/...` theme URIs with `avares://TreeDataGrid.A/...`, and update `Avalonia.Controls.*` TreeDataGrid namespaces to `TreeDataGrid.Controls.A.*`.

## Trademarks & Independence

TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by Uno Platform, Microsoft, or AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ. All other trademarks are the property of their respective owners.
