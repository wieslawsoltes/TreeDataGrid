---
title: "Package and Assembly"
---

# Package and Assembly

TreeDataGrid ships a framework-neutral abstractions package (`TreeDataGrid.Abstractions`) and the UI package (`TreeDataGrid.A`) for Avalonia® 12.2+. This page maps the install identities, assembly names, theme/resource URI root, and generated API route.

## Distribution Identity

- UI NuGet package: `TreeDataGrid.A`
- UI runtime assembly: `TreeDataGrid.A.dll`
- UI root namespace: `TreeDataGrid.Controls.A`
- UI XAML namespaces: `https://github.com/wieslawsoltes/TreeDataGrid` (`tdg`) and `https://github.com/avaloniaui`
- Theme resource URI root: `avares://TreeDataGrid.A/`
- Framework-neutral package/assembly: `TreeDataGrid.Abstractions` (`TreeDataGrid.Abstractions` root namespace)
- Generated API route: `/api`

## What the Packages Contain

The generated API exposes `14` public namespaces and `200` public types across both packages (`11` namespaces / `141` types in `TreeDataGrid.A`, and `3` namespaces / `59` types in `TreeDataGrid.Abstractions`).

### `TreeDataGrid.A` (`11` namespaces, `141` public types)

| Namespace | Public Types | Reference Page |
|---|---:|---|
| `TreeDataGrid.Controls.A` | 38 | [namespace-controls-a.md](namespace-controls-a.md) |
| `TreeDataGrid.Controls.A.Automation.Peers` | 6 | [namespace-automation-peers.md](namespace-automation-peers.md) |
| `TreeDataGrid.Controls.A.Converters` | 1 | [namespace-converters.md](namespace-converters.md) |
| `TreeDataGrid.Controls.A.Models` | 3 | [namespace-models.md](namespace-models.md) |
| `TreeDataGrid.Controls.A.Models.TreeDataGrid` | 47 | [namespace-models-treedatagrid.md](namespace-models-treedatagrid.md) |
| `TreeDataGrid.Controls.A.Presentation` | 7 | [namespace-presentation.md](namespace-presentation.md) |
| `TreeDataGrid.Controls.A.Primitives` | 14 | [namespace-primitives.md](namespace-primitives.md) |
| `TreeDataGrid.Controls.A.Selection` | 20 | [namespace-selection.md](namespace-selection.md) |
| `TreeDataGrid.Controls.A.Data.Core.Parsers` | 1 | [namespace-data-core-parsers.md](namespace-data-core-parsers.md) |
| `TreeDataGrid.Controls.A.Experimental.Data` | 2 | [namespace-experimental-data.md](namespace-experimental-data.md) |
| `TreeDataGrid.Controls.A.Experimental.Data.Core` | 2 | [namespace-experimental-data-core.md](namespace-experimental-data-core.md) |

### `TreeDataGrid.Abstractions` (`3` namespaces, `59` public types)

| Namespace | Public Types | Reference Page |
|---|---:|---|
| `TreeDataGrid.Abstractions` | 13 | [namespace-abstractions.md](namespace-abstractions.md) |
| `TreeDataGrid.Abstractions.Models` | 29 | [namespace-abstractions-models.md](namespace-abstractions-models.md) |
| `TreeDataGrid.Abstractions.Selection` | 17 | [namespace-abstractions-selection.md](namespace-abstractions-selection.md) |

## Source and Docs Layout

- UI package source project: `src/TreeDataGrid.A/TreeDataGrid.A.csproj`
- Abstractions package source project: `src/TreeDataGrid.Abstractions/TreeDataGrid.Abstractions.csproj`
- authored guides and concepts: `site/articles/**`
- merged API namespace/type docs: `src/TreeDataGrid.A/apidocs/**` and `src/TreeDataGrid.Abstractions/apidocs/**`
- generated API reference: `site/.lunet/build/www/api/**`

## Guidance

- Use [Getting Started: Installation](../getting-started/installation/) for package installation and theme setup.
- Use the generated [API Documentation](../../api/) for member-level reference.
- Use the namespace pages in this section when you want the public surface grouped by responsibility rather than by type name.

## Related

- [API Coverage Index](api-coverage-index/)
- [Lunet Docs Pipeline](lunet-docs-pipeline/)
- [Compatibility page: Build and Package](../build-and-package/)
