---
title: "Package and Assembly"
---

# Package and Assembly

TreeDataGrid ships independent UI packages for **Uno Platform** (`TreeDataGrid.Uno`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia® 12.2+** (`TreeDataGrid.A`), built on top of the shared framework-neutral **`TreeDataGrid.Abstractions`** package. This page maps the install identities, assembly names, namespaces, theme roots, and generated API routes.

## Distribution Identity

| Package | Assembly | Root Namespace | Platform / Role |
|---|---|---|---|
| `TreeDataGrid.Uno` | `TreeDataGrid.Uno.dll` | `TreeDataGrid.Controls.Uno` | **Uno Platform** 7.0+ (`net10.0` Skia WebAssembly, `net10.0-desktop` Skia Desktop, `net10.0-windows10.0.26100` Windows App SDK); bundled `Themes/Generic.xaml` and implicit unprefixed XAML namespaces |
| `TreeDataGrid.WinUI` | `TreeDataGrid.WinUI.dll` | `TreeDataGrid.Controls.Uno` | **WinUI 3** (Windows App SDK), compiled from the same sources, `Themes/Generic.xaml`, and unprefixed XAML build targets as `TreeDataGrid.Uno` |
| `TreeDataGrid.A` | `TreeDataGrid.A.dll` | `TreeDataGrid.Controls.A` | **Avalonia®** 12.2+ (`net8.0`); theme URI root `avares://TreeDataGrid.A/`; XAML namespaces `https://github.com/wieslawsoltes/TreeDataGrid` and `https://github.com/avaloniaui` |
| `TreeDataGrid.Abstractions` | `TreeDataGrid.Abstractions.dll` | `TreeDataGrid.Abstractions` | Shared framework-neutral sources, columns, sorting, filtering, selection, and expansion (`net8.0`, zero UI framework dependencies) |

- Generated API route: `/api` (covering `TreeDataGrid.Uno`, `TreeDataGrid.Abstractions`, and `TreeDataGrid.A`)

## What the Packages Contain

The generated API documentation exposes **`25`** public namespaces and **`352`** public types across `TreeDataGrid.Uno`, `TreeDataGrid.Abstractions`, and `TreeDataGrid.A`.

### `TreeDataGrid.Uno` / `TreeDataGrid.WinUI` (`11` namespaces, `132` public types)

| Namespace | Public Types | Reference Page |
|---|---:|---|
| `TreeDataGrid.Controls.Uno` | 45 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Models.TreeDataGrid` | 35 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Primitives` | 18 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Presentation` | 15 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Automation.Peers` | 6 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Data` | 4 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Selection` | 3 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Experimental.Data` | 2 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Experimental.Data.Core` | 2 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Converters` | 1 | [namespace-controls-uno.md](namespace-controls-uno.md) |
| `TreeDataGrid.Controls.Uno.Data.Core.Parsers` | 1 | [namespace-controls-uno.md](namespace-controls-uno.md) |

### `TreeDataGrid.Abstractions` (`3` namespaces, `70` public types)

| Namespace | Public Types | Reference Page |
|---|---:|---|
| `TreeDataGrid.Abstractions` | 14 | [namespace-abstractions.md](namespace-abstractions.md) |
| `TreeDataGrid.Abstractions.Models` | 31 | [namespace-abstractions-models.md](namespace-abstractions-models.md) |
| `TreeDataGrid.Abstractions.Selection` | 25 | [namespace-abstractions-selection.md](namespace-abstractions-selection.md) |

### `TreeDataGrid.A` (`11` namespaces, `150` public types)

| Namespace | Public Types | Reference Page |
|---|---:|---|
| `TreeDataGrid.Controls.A` | 46 | [namespace-controls-a.md](namespace-controls-a.md) |
| `TreeDataGrid.Controls.A.Automation.Peers` | 6 | [namespace-automation-peers.md](namespace-automation-peers.md) |
| `TreeDataGrid.Controls.A.Converters` | 1 | [namespace-converters.md](namespace-converters.md) |
| `TreeDataGrid.Controls.A.Models` | 3 | [namespace-models.md](namespace-models.md) |
| `TreeDataGrid.Controls.A.Models.TreeDataGrid` | 48 | [namespace-models-treedatagrid.md](namespace-models-treedatagrid.md) |
| `TreeDataGrid.Controls.A.Presentation` | 7 | [namespace-presentation.md](namespace-presentation.md) |
| `TreeDataGrid.Controls.A.Primitives` | 14 | [namespace-primitives.md](namespace-primitives.md) |
| `TreeDataGrid.Controls.A.Selection` | 20 | [namespace-selection.md](namespace-selection.md) |
| `TreeDataGrid.Controls.A.Data.Core.Parsers` | 1 | [namespace-data-core-parsers.md](namespace-data-core-parsers.md) |
| `TreeDataGrid.Controls.A.Experimental.Data` | 2 | [namespace-experimental-data.md](namespace-experimental-data.md) |
| `TreeDataGrid.Controls.A.Experimental.Data.Core` | 2 | [namespace-experimental-data-core.md](namespace-experimental-data-core.md) |

## Source and Docs Layout

- Uno Platform package project: `src/TreeDataGrid.Uno/TreeDataGrid.Uno.csproj`
- WinUI 3 package project: `src/TreeDataGrid.WinUI/TreeDataGrid.WinUI.csproj`
- Avalonia® package project: `src/TreeDataGrid.A/TreeDataGrid.A.csproj`
- Shared Abstractions project: `src/TreeDataGrid.Abstractions/TreeDataGrid.Abstractions.csproj`
- Authored guides and concepts: `site/articles/**`
- Merged API namespace/type overlays: `src/TreeDataGrid.Uno/apidocs/**`, `src/TreeDataGrid.Abstractions/apidocs/**`, and `src/TreeDataGrid.A/apidocs/**`
- Generated API reference: `site/.lunet/build/www/api/**`

## Guidance

- Use [Uno Installation & Setup](../uno/installation-and-setup.md) or [Getting Started: Installation](../getting-started/installation/) for package installation and theme setup.
- Use the generated [API Documentation](../../api/) for member-level reference across all packages.
- Use the namespace pages in this section when you want the public surface grouped by responsibility rather than by type name.

## Related

- [Uno Platform & WinUI 3](../uno/)
- [API Coverage Index](api-coverage-index/)
- [Lunet Docs Pipeline](lunet-docs-pipeline/)
- [Compatibility page: Build and Package](../build-and-package/)
