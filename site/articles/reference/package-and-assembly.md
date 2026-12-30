---
title: "Package and Assembly"
---

# Package and Assembly

TreeDataGrid ships a framework-neutral abstractions package (`TreeDataGrid.Abstractions`) and the UI package (`TreeDataGrid.A`) for Avalonia® 12.2+. This page maps the install identities, assembly names, theme/resource URI root, and generated API route.

## Distribution Identity

- UI NuGet package: `TreeDataGrid.A`
- UI runtime assembly: `TreeDataGrid.A.dll`
- UI root namespace: `TreeDataGrid.Controls.A`
- Theme resource URI root: `avares://TreeDataGrid.A/`
- Framework-neutral package/assembly: `TreeDataGrid.Abstractions` (`TreeDataGrid.Abstractions` root namespace)
- Generated API route: `/api`

## What the Package Contains

The current generated API exposes `10` public namespaces and `105` public types.

| Namespace | Public Types | Reference Page |
|---|---:|---|
| `TreeDataGrid.Controls.A` | 14 | [namespace-controls-a.md](namespace-controls-a.md) |
| `TreeDataGrid.Controls.A.Automation.Peers` | 6 | [namespace-automation-peers.md](namespace-automation-peers.md) |
| `TreeDataGrid.Controls.A.Converters` | 1 | [namespace-converters.md](namespace-converters.md) |
| `TreeDataGrid.Controls.A.Models` | 3 | [namespace-models.md](namespace-models.md) |
| `TreeDataGrid.Controls.A.Models.TreeDataGrid` | 43 | [namespace-models-treedatagrid.md](namespace-models-treedatagrid.md) |
| `TreeDataGrid.Controls.A.Primitives` | 13 | [namespace-primitives.md](namespace-primitives.md) |
| `TreeDataGrid.Controls.A.Selection` | 20 | [namespace-selection.md](namespace-selection.md) |
| `TreeDataGrid.Controls.A.Data.Core.Parsers` | 1 | [namespace-data-core-parsers.md](namespace-data-core-parsers.md) |
| `TreeDataGrid.Controls.A.Experimental.Data` | 2 | [namespace-experimental-data.md](namespace-experimental-data.md) |
| `TreeDataGrid.Controls.A.Experimental.Data.Core` | 2 | [namespace-experimental-data-core.md](namespace-experimental-data-core.md) |

## Source and Docs Layout

- UI package source project: `src/TreeDataGrid.A/TreeDataGrid.A.csproj`
- Abstractions package source project: `src/TreeDataGrid.Abstractions/TreeDataGrid.Abstractions.csproj`
- authored guides and concepts: `site/articles/**`
- merged API namespace/type docs: `src/TreeDataGrid.A/apidocs/**`
- generated API reference: `site/.lunet/build/www/api/**`

## Guidance

- Use [Getting Started: Installation](../getting-started/installation/) for package installation and theme setup.
- Use the generated [API Documentation](../../api/) for member-level reference.
- Use the namespace pages in this section when you want the public surface grouped by responsibility rather than by type name.

## Related

- [API Coverage Index](api-coverage-index/)
- [Lunet Docs Pipeline](lunet-docs-pipeline/)
- [Compatibility page: Build and Package](../build-and-package/)
