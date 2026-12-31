# Package and Assembly Identity

Starting with `1.0.0`, TreeDataGrid ships a shared framework-neutral abstractions package alongside independent UI packages:

| Package | Assembly | Root Namespace | Purpose |
|---|---|---|---|
| `TreeDataGrid.Abstractions` | `TreeDataGrid.Abstractions.dll` | `TreeDataGrid.Abstractions` | Framework-neutral models, columns, sorting, selection and expansion |
| `TreeDataGrid.A` | `TreeDataGrid.A.dll` | `TreeDataGrid.Controls.A` | Independent UI controls, presentation, input and themes for Avalonia® 12.2+ |
| `TreeDataGrid.Uno` | `TreeDataGrid.Uno.dll` | `TreeDataGrid.Controls.Uno` | Independent UI controls, presentation, input and themes for Uno Platform 7.0+ |
| `TreeDataGrid.WinUI` | `TreeDataGrid.WinUI.dll` | `TreeDataGrid.Controls.Uno` | Independent UI controls, presentation, input and themes for WinUI 3 (Windows App SDK) |

## Installation

Reference `TreeDataGrid.A` in your UI project:

```xml
<PackageReference Include="TreeDataGrid.A" Version="1.0.0" />
```

`TreeDataGrid.A` brings in the exact matching `TreeDataGrid.Abstractions` version transitively.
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

- Legacy `11.x` releases are deprecated and no longer receive new releases; migrate to Avalonia® 12.2+ with `TreeDataGrid.A` `1.0.0` (existing pinned `11.x` projects continue to restore from NuGet).
- Replace `TreeDataGrid` (<= 12.2.0) or deprecated `TreeDataGrid.Controls.Avalonia` package references with `TreeDataGrid.A`.
- Replace `TreeDataGrid.Core` package references with `TreeDataGrid.Abstractions` and update `using TreeDataGridCore;` to `using TreeDataGrid.Abstractions;`.
- Replace `avares://Avalonia.Controls.TreeDataGrid/...` or `avares://TreeDataGrid.Avalonia/...` theme URIs with `avares://TreeDataGrid.A/...`.
- Update `using Avalonia.Controls.Models.TreeDataGrid;` (and related TreeDataGrid `Avalonia.Controls.*` namespaces) to `TreeDataGrid.Controls.A.*`.

## Trademarks & Independence

TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ.
