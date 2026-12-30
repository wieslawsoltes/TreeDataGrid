# Package and Assembly Identity

TreeDataGrid ships two packages:

| Package | Assembly | Root Namespace | Purpose |
|---|---|---|---|
| `TreeDataGrid.Core` | `TreeDataGrid.Core.dll` | `TreeDataGridCore` | Framework-neutral models, columns, sorting, selection and expansion |
| `TreeDataGrid.A` | `TreeDataGrid.A.dll` | `TreeDataGrid.Controls.A` | Independent UI controls, presentation, input and themes for Avalonia® 11 |

## Installation

Reference `TreeDataGrid.A` in your UI project:

```xml
<PackageReference Include="TreeDataGrid.A" Version="x.y.z" />
```

`TreeDataGrid.A` brings in the exact matching `TreeDataGrid.Core` version transitively.
Use its assembly name in theme resource URIs:

```xml
<StyleInclude Source="avares://TreeDataGrid.A/Themes/Fluent.axaml" />
```

In XAML, controls are available under both the project XML namespace (`xmlns:tdg="https://github.com/wieslawsoltes/TreeDataGrid"`) and the default Avalonia XML namespace (`https://github.com/avaloniaui`).

In C#, public UI types live under `TreeDataGrid.Controls.A` (and sub-namespaces such as `TreeDataGrid.Controls.A.Models.TreeDataGrid`, `TreeDataGrid.Controls.A.Primitives`, `TreeDataGrid.Controls.A.Selection`, and `TreeDataGrid.Controls.A.Presentation`). Because `TreeDataGrid` is also the top-level namespace segment, alias the control class when referencing it directly in C#:

```csharp
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;
```

## Migration from Legacy Packages

- Replace `TreeDataGrid` (<= 11.3.12.9) or deprecated `TreeDataGrid.Controls.Avalonia` package references with `TreeDataGrid.A`.
- Replace `avares://Avalonia.Controls.TreeDataGrid/...` or `avares://TreeDataGrid.Avalonia/...` theme URIs with `avares://TreeDataGrid.A/...`.
- Update `using Avalonia.Controls.Models.TreeDataGrid;` (and related TreeDataGrid `Avalonia.Controls.*` namespaces) to `TreeDataGrid.Controls.A.*`.

## Trademarks & Independence

TreeDataGrid is an independent project maintained by Wiesław Šoltés and is not affiliated with, sponsored by, or endorsed by AvaloniaUI OÜ. Avalonia is a registered trademark of AvaloniaUI OÜ.
