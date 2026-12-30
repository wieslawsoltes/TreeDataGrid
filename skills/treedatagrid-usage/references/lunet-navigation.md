# TreeDataGrid Lunet Navigation

## Table of Contents
- [Preflight](#preflight)
- [Primary Entry Points](#primary-entry-points)
- [Task Routing Matrix](#task-routing-matrix)
- [Namespace Reference Pages](#namespace-reference-pages)
- [API UID Lookup Workflow](#api-uid-lookup-workflow)
- [Fast Search Commands](#fast-search-commands)

## Preflight

Before opening docs, ensure they are available and export the docs root:

```bash
eval "$(python3 skills/treedatagrid-usage/scripts/ensure_lunet_docs.py --print-export)"
```

If the skill is installed in `$CODEX_HOME`:

```bash
eval "$(python3 "${CODEX_HOME:-$HOME/.codex}/skills/treedatagrid-usage/scripts/ensure_lunet_docs.py" --print-export)"
```

All `site/...` and `src/...` paths in this file are relative to `$TREE_DATAGRID_DOCS_ROOT`.

## Primary Entry Points

- `site/readme.md`
- `site/articles/readme.md`
- `site/articles/reference/api-coverage-index.md`
- `src/TreeDataGrid.A/obj/Release/*/TreeDataGrid.A.api.json`
- `src/TreeDataGrid.Abstractions/obj/Release/*/TreeDataGrid.Abstractions.api.json`

Start from these files before opening lower-level pages.

## Task Routing Matrix

Use this matrix to choose article sources before coding.

| User task | Start with these articles | Add these supporting UIDs |
|---|---|---|
| Install and first setup | `site/articles/getting-started/installation.md`, `site/articles/getting-started/overview.md` | `TreeDataGrid.Controls.A.TreeDataGrid` |
| Flat source configuration | `site/articles/getting-started/quickstart-flat.md`, `site/articles/guides/sources-flat.md` | ``TreeDataGrid.Controls.A.FlatTreeDataGridSource`1``, ``TreeDataGrid.Controls.A.ITreeDataGridSource`1`` |
| Hierarchical source configuration | `site/articles/getting-started/quickstart-hierarchical.md`, `site/articles/guides/sources-hierarchical.md` | ``TreeDataGrid.Controls.A.HierarchicalTreeDataGridSource`1``, ``TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalExpanderColumn`1`` |
| Text columns | `site/articles/guides/column-text.md`, `site/articles/concepts/columns-cells-rows.md` | ``TreeDataGrid.Controls.A.Models.TreeDataGrid.TextColumn`2``, ``TreeDataGrid.Controls.A.Models.TreeDataGrid.TextColumnOptions`1`` |
| CheckBox columns | `site/articles/guides/column-checkbox.md`, `site/articles/concepts/columns-cells-rows.md` | ``TreeDataGrid.Controls.A.Models.TreeDataGrid.CheckBoxColumn`1``, ``TreeDataGrid.Controls.A.Models.TreeDataGrid.CheckBoxColumnOptions`1`` |
| Template columns | `site/articles/guides/column-template.md`, `site/articles/guides/templates-and-styling.md` | ``TreeDataGrid.Controls.A.Models.TreeDataGrid.TemplateColumn`1``, ``TreeDataGrid.Controls.A.Models.TreeDataGrid.TemplateColumnOptions`1`` |
| Expander/hierarchy columns | `site/articles/guides/column-expander.md`, `site/articles/guides/expansion-and-programmatic-navigation.md` | ``TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalExpanderColumn`1``, ``TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderColumn`1`` |
| Sorting and widths | `site/articles/guides/sorting-and-column-widths.md`, `site/articles/sorting.md` | ``TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnOptions`1``, `TreeDataGrid.Controls.A.TreeDataGridSortDescription`, `TreeDataGrid.Controls.A.TreeDataGridColumnSortingEventArgs`, `TreeDataGrid.Controls.A.TreeDataGridColumnFittingMode`, `TreeDataGrid.Abstractions.SortDescription` |
| Declarative columns and row numbers | `site/articles/column-types.md`, `site/articles/xaml/samples-walkthrough.md` | `TreeDataGrid.Controls.A.TreeDataGridColumn`, `TreeDataGrid.Controls.A.TreeDataGridRowNumberColumn`, ``TreeDataGrid.Controls.A.Models.TreeDataGrid.RowNumberColumn`1`` |
| Editing gestures | `site/articles/guides/editing-and-begin-edit-gestures.md` | `TreeDataGrid.Controls.A.Models.TreeDataGrid.BeginEditGestures`, `TreeDataGrid.Controls.A.Models.TreeDataGrid.ICellOptions` |
| Row selection and two-way bindings | `site/articles/guides/selection-row.md`, `site/articles/selection-modes.md`, `site/articles/concepts/selection-models.md` | ``TreeDataGrid.Controls.A.Selection.TreeDataGridRowSelectionModel`1``, ``TreeDataGrid.Controls.A.Selection.ITreeDataGridRowSelectionModel`1`` |
| Cell selection | `site/articles/guides/selection-cell.md`, `site/articles/concepts/selection-models.md` | ``TreeDataGrid.Controls.A.Selection.TreeDataGridCellSelectionModel`1``, ``TreeDataGrid.Controls.A.Selection.ITreeDataGridCellSelectionModel`1`` |
| Selection internals and batching | `site/articles/advanced/selection-internals-and-batch-update.md` | ``TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1``, ``TreeDataGrid.Controls.A.Selection.TreeSelectionModelBase`1.BatchUpdateOperation`` |
| Programmatic expansion and `ScrollIntoView` | `site/articles/guides/expansion-and-programmatic-navigation.md` | ``TreeDataGrid.Controls.A.Models.TreeDataGrid.HierarchicalRows`1``, `TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpander`, `TreeDataGrid.Controls.A.TreeDataGrid` |
| Drag and drop rows | `site/articles/guides/drag-and-drop-rows.md` | `TreeDataGrid.Controls.A.TreeDataGridRowDragEventArgs`, `TreeDataGrid.Controls.A.TreeDataGridRowDropPosition` |
| TreeDataGrid events and row activation | `site/articles/guides/events-and-user-interaction.md` | `TreeDataGrid.Controls.A.TreeDataGrid`, `TreeDataGrid.Controls.A.TreeDataGridRowActivatedEventArgs`, `TreeDataGrid.Controls.A.TreeDataGridRowActivationGestures`, `TreeDataGrid.Controls.A.TreeDataGridRowActivationTrigger` |
| ItemsSourceView integration | `site/articles/guides/working-with-itemssourceview.md` | ``TreeDataGrid.Controls.A.TreeDataGridItemsSourceView`1``, `TreeDataGrid.Controls.A.TreeDataGridItemsSourceView` |
| Templates, gridlines, and styling | `site/articles/guides/templates-and-styling.md`, `site/articles/xaml/theme-resource-keys-reference.md` | `TreeDataGrid.Controls.A.Converters.IndentConverter`, `TreeDataGrid.Controls.A.TreeDataGridGridLinesVisibility`, `TreeDataGrid.Controls.A.Primitives.TreeDataGridTemplateCell` |
| XAML usage patterns | `site/articles/xaml/overview.md`, `site/articles/xaml/samples-walkthrough.md` | `TreeDataGrid.Controls.A.TreeDataGrid` |
| Theme usage and customization | `site/articles/xaml/theme-usage.md`, `site/articles/xaml/theme-customization.md`, `site/articles/xaml/theme-resource-keys-reference.md` | `TreeDataGrid.Controls.A.Primitives.TreeDataGridCell`, `TreeDataGrid.Controls.A.Primitives.TreeDataGridColumnHeader` |
| ControlTheme overrides/replacement | `site/articles/xaml/control-theme-overrides-basedon.md`, `site/articles/xaml/control-theme-full-replacement.md` | `TreeDataGrid.Controls.A.Primitives.TreeDataGridRowsPresenter`, `TreeDataGrid.Controls.A.Primitives.TreeDataGridCellsPresenter` |
| Performance and virtualization | `site/articles/advanced/performance-virtualization-and-realization.md` | `TreeDataGrid.Controls.A.Primitives.TreeDataGridRowsPresenter`, `TreeDataGrid.Controls.A.Primitives.TreeDataGridColumnHeadersPresenter` |
| Primitive control internals | `site/articles/advanced/primitives-overview.md` | `TreeDataGrid.Controls.A.Primitives.TreeDataGridElementFactory` |
| Custom element factory | `site/articles/advanced/custom-element-factory.md` | `TreeDataGrid.Controls.A.Primitives.TreeDataGridElementFactory` |
| Custom rows/columns pipeline | `site/articles/advanced/custom-rows-columns-pipeline.md` | ``TreeDataGrid.Controls.A.Models.TreeDataGrid.SortableRowsBase`2``, ``TreeDataGrid.Controls.A.Models.TreeDataGrid.AnonymousSortableRows`1`` |
| Typed binding internals | `site/articles/advanced/typed-binding.md` | ``TreeDataGrid.Controls.A.Experimental.Data.TypedBinding`1``, ``TreeDataGrid.Controls.A.Experimental.Data.Core.TypedBindingExpression`2`` |
| Diagnostics/testing strategy | `site/articles/advanced/diagnostics-and-testing.md`, `site/articles/guides/troubleshooting.md` | `TreeDataGrid.Controls.A.TreeDataGrid`, `TreeDataGrid.Controls.A.ITreeDataGridSource` |
| Framework-neutral `Model` and presentation | `docs/framework-neutral-core.md`, `site/articles/reference/namespace-abstractions.md`, `site/articles/reference/namespace-presentation.md` | ``TreeDataGrid.Abstractions.FlatTreeDataGridSource`1``, ``TreeDataGrid.Controls.A.Presentation.TreeDataGridPresentation`1`` |

## Namespace Reference Pages

Load namespace reference pages when the task spans many related symbols:

- `site/articles/reference/namespace-controls-a.md`
- `site/articles/reference/namespace-models-treedatagrid.md`
- `site/articles/reference/namespace-presentation.md`
- `site/articles/reference/namespace-selection.md`
- `site/articles/reference/namespace-primitives.md`
- `site/articles/reference/namespace-converters.md`
- `site/articles/reference/namespace-models.md`
- `site/articles/reference/namespace-data-core-parsers.md`
- `site/articles/reference/namespace-experimental-data.md`
- `site/articles/reference/namespace-experimental-data-core.md`
- `site/articles/reference/namespace-abstractions.md`
- `site/articles/reference/namespace-abstractions-models.md`
- `site/articles/reference/namespace-abstractions-selection.md`

Use `site/articles/reference/api-coverage-index.md` to map any public type to a primary article.

## API UID Lookup Workflow

1. Run the UID finder script:

   ```bash
   python3 skills/treedatagrid-usage/scripts/find_lunet_api.py <query>
   ```

   If the skill is installed in `$CODEX_HOME`:

   ```bash
   python3 "${CODEX_HOME:-$HOME/.codex}/skills/treedatagrid-usage/scripts/find_lunet_api.py" <query>
   ```

   For generic UIDs containing backticks, quote the value:

   ```bash
   python3 "${CODEX_HOME:-$HOME/.codex}/skills/treedatagrid-usage/scripts/find_lunet_api.py" 'TreeDataGrid.Controls.A.Models.TreeDataGrid.TextColumn`2' --exact
   ```

2. Confirm `uid`, `name`, `fullName`, and `type` in script output.
3. Open generated HTML page under `site/.lunet/build/www/api/` when visual inspection is needed.
4. Cross-link to the narrative article from `api-coverage-index.md`.

## Fast Search Commands

Use these when you need ad-hoc discovery:

```bash
rg -n "TreeDataGrid|FlatTreeDataGridSource|HierarchicalTreeDataGridSource" "$TREE_DATAGRID_DOCS_ROOT/site/articles"
rg -n "^# " "$TREE_DATAGRID_DOCS_ROOT/site/articles/guides" "$TREE_DATAGRID_DOCS_ROOT/site/articles/advanced" "$TREE_DATAGRID_DOCS_ROOT/site/articles/xaml"
python3 "$TREE_DATAGRID_DOCS_ROOT/skills/treedatagrid-usage/scripts/find_lunet_api.py" TreeDataGrid
python3 "$TREE_DATAGRID_DOCS_ROOT/skills/treedatagrid-usage/scripts/find_lunet_api.py" 'TreeSelectionModelBase`1'
```
