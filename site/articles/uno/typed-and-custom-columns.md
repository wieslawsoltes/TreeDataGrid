---
title: "Uno Platform Typed & Custom Columns"
---

# Uno Platform Typed & Custom Columns

`TreeDataGrid.Uno` and `TreeDataGrid.WinUI` run directly over `TreeDataGrid.Abstractions` sources while giving UI code strongly typed column classes and custom presentation hooks in `TreeDataGrid.Controls.Uno.Models.TreeDataGrid` and `TreeDataGrid.Controls.Uno.Presentation`.

## Core vs. UI-Typed Columns

You can build sources in three ways:

1. **Framework-neutral ViewModels (`TreeDataGrid.Abstractions.Models`)**: construct `TextColumn<TModel, TValue>`, `CheckBoxColumn<TModel>`, `TemplateColumn<TModel>`, and `HierarchicalExpanderColumn<TModel>` with zero UI references and bind to `<TreeDataGrid Model="{Binding Source}" />` (or `Source="{Binding Source}"`).
2. **Fluent UI builders (`TreeDataGrid.Controls.Uno`)**: call `.WithTextColumn(...)`, `.WithCheckBoxColumn(...)`, `.WithTemplateColumn(...)`, `.WithTemplateColumnFromResourceKeys(...)`, `.WithRowHeaderColumn(...)`, `.WithRowNumberColumn(...)`, and `.WithHierarchicalExpanderTextColumn(...)` on `FlatTreeDataGridSource<TModel>` or `HierarchicalTreeDataGridSource<TModel>`.
3. **UI-typed column classes (`TreeDataGrid.Controls.Uno.Models.TreeDataGrid`)**: instantiate `TextColumn<TModel, TValue>`, `CheckBoxColumn<TModel>`, `TemplateColumn<TModel>`, `RowNumberColumn<TModel>`, or `HierarchicalExpanderColumn<TModel>` directly when you need Uno/WinUI `GridLength`, `TextAlignment`, `TextWrapping`, `DataTemplate`, or `Binding` options.

```csharp
using Microsoft.UI.Xaml;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using GridLength = Microsoft.UI.Xaml.GridLength;
using GridUnitType = Microsoft.UI.Xaml.GridUnitType;

var source = new FlatTreeDataGridSource<Article>(articles)
{
    Columns =
    {
        new TemplateColumn<Article>("Image", "ArticleImageCell"),
        new TextColumn<Article, string?>("Title", x => x.Title),
        new TextColumn<Article, string?>(
            "Extract",
            x => x.Extract,
            new GridLength(1, GridUnitType.Star),
            new TextColumnOptions<Article>
            {
                TextWrapping = TextWrapping.Wrap,
                TextTrimming = TextTrimming.None,
            }),
    },
};
```

## Named Presentations for Framework-Neutral Models

When your ViewModel uses `TreeDataGrid.Abstractions.Models.TemplateColumn<TModel>("Header", "card-key")`, register the visual template on the view with `TreeDataGridPresentationOptions<TModel>`:

```csharp
using TreeDataGrid.Controls.Uno.Presentation;
using UnoModels = global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

var options = new TreeDataGridPresentationOptions<Person>();
options.Columns["card-key"] = column =>
    new UnoModels.TemplateColumn<Person>(column.Header, personDataTemplate);

grid.PresentationOptions = options;
grid.Model = viewModel.People;
```

## Custom Value Columns (`CellColumnBase<TModel>` and `ValueCellColumn<TModel, TValue>`)

To implement custom formatting, validation, or write-back behavior over `TreeDataGrid.Abstractions` rows:

- Derive from `CellColumnBase<TModel>` (`TreeDataGrid.Controls.Uno.Presentation`) and override `CreateCell(TreeDataGrid.Abstractions.Models.IRow<TModel>)` for full custom cell creation with pixel, auto, and star sizing preserved automatically.
- Derive from `ValueCellColumn<TModel, TValue>` (`TreeDataGrid.Controls.Uno.Presentation`) when your custom column projects a typed value with optional setter, `StringFormat`, culture conversion, and edit gestures.

See the in-repository deep dives for complete contracts:
- `docs/uno-typed-column-contract.md`
- `docs/uno-custom-value-columns.md`

## Tri-State and Multi-Column Sorting

Header clicks cycle `Ascending` -> `Descending` by default, or `Ascending` -> `Descending` -> `Unsorted` when `AllowTriStateSorting="True"` is set on `TreeDataGrid` or a column. Holding `Ctrl` or `Cmd` while clicking a header clears the active sort (`CanUserResetSort="True"`).

In code, pass multiple `SortDescription` entries to `source.SortBy(...)` or call `grid.ClearSort()` / `source.ClearSort()`. See `docs/uno-tristate-sorting.md` and [Sorting](../sorting.md).

## Related

- [Installation & Setup](installation-and-setup.md)
- [XAML, Themes & Custom Rendering](xaml-and-styling.md)
- [Column Types](../column-types.md)
- [Namespace: TreeDataGrid.Controls.Uno](../reference/namespace-controls-uno.md)
