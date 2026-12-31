---
title: "Sorting"
---

# Sorting

Users can sort by clicking a column header when both of these allow it:

- `TreeDataGrid.CanUserSortColumns`
- the column's own `CanUserSortColumn`

Clicking a header computes the next sort direction directly from the column's current `SortDirection`, so programmatic sorting and subsequent user header clicks stay synchronized.

## `SortMemberPath` and Shared-Path Sync

Set `SortMemberPath` on any declarative column (including `TreeDataGridTemplateColumn`) or on `ColumnOptions<TModel>.SortMemberPath` to sort by a property path—including nested dotted paths such as `Category.Name`—without writing custom comparers:

```xml
<TreeDataGridTemplateColumn Header="Category"
                            SortMemberPath="Category.Name">
  <TreeDataGridTemplateColumn.CellTemplate>
    <DataTemplate x:DataType="m:TaskItem">
      <TextBlock Text="{Binding Category.Name}"/>
    </DataTemplate>
  </TreeDataGridTemplateColumn.CellTemplate>
</TreeDataGridTemplateColumn>
```

When multiple sortable columns share the same `SortMemberPath` (for example, a visual progress bar column and a numeric percentage column both using `SortMemberPath="Progress"`), sorting or clearing one synchronizes `SortDirection` across all matching columns, including sibling columns that become visible later.

## Declarative Initial and Multi-Column Sorting

Declare primary and secondary sort criteria directly on `TreeDataGrid.SortDescriptions`:

```xml
<TreeDataGrid ItemsSource="{Binding Tasks}">
  <TreeDataGrid.SortDescriptions>
    <TreeDataGridSortDescription SortMemberPath="IsPinned" Direction="Descending"/>
    <TreeDataGridSortDescription SortMemberPath="Title" Direction="Ascending"/>
  </TreeDataGrid.SortDescriptions>
</TreeDataGrid>
```

In code, pass multiple descriptors to `SortBy` using `SortDescription` (`TreeDataGrid.Abstractions`, used directly by Uno Platform, WinUI 3, and framework-neutral ViewModels) or `TreeDataGridSortDescription` (`TreeDataGrid.Controls.Uno` / `TreeDataGrid.Controls.A`):

```csharp
// TreeDataGrid.Abstractions (Uno Platform, WinUI 3, and framework-neutral Core)
coreSource.SortBy(new[]
{
    new SortDescription("Region", ListSortDirection.Ascending),
    new SortDescription("Population", ListSortDirection.Descending),
});

// TreeDataGrid.Controls.Uno / TreeDataGrid.Controls.A
source.SortBy(new[]
{
    new TreeDataGridSortDescription("Region", ListSortDirection.Ascending),
    new TreeDataGridSortDescription("Population", ListSortDirection.Descending),
});
```

## Disable Sorting in XAML

```xml
<TreeDataGridTextColumn Header="Name"
                        Binding="{Binding Name}"
                        CanUserSortColumn="False"/>
```

## Custom Comparisons

The fluent API uses `Comparison<object?>` delegates for custom sorting:

```csharp
source.WithTextColumn("Name", x => x.Name, o =>
{
    o.CompareAscending = (a, b) =>
        string.Compare(((Person?)a)?.Name, ((Person?)b)?.Name, StringComparison.CurrentCulture);
});
```

## Clearing, Resetting, and Tri-State Sorting

- **Programmatic clear:** call `TreeDataGrid.ClearSort()`, `ITreeDataGridSource.ClearSort()`, or `TreeDataGridPresentation.ClearSort()` to restore original source order and clear all header sort indicators.
- **Ctrl+Click / Cmd+Click reset:** enabled by default (`CanUserResetSort="True"`). Holding `Ctrl` or `Meta` (`Cmd`) while clicking a sortable header clears the active sort.
- **Tri-state cycling:** set `AllowTriStateSorting="True"` on `TreeDataGrid` or an individual column to cycle `Ascending` -> `Descending` -> `Unsorted`.

## Cancelable `ColumnSorting` Event and Commands

Intercept header sort gestures or delegate sorting to a ViewModel/server query using `ColumnSorting`, `SortCommand`, and `ResetSortCommand`:

```xml
<TreeDataGrid ItemsSource="{Binding Tasks}"
              ColumnSorting="OnColumnSorting"
              SortCommand="{Binding ApplySortCommand}"
              ResetSortCommand="{Binding ResetSortCommand}"/>
```

Setting `e.Cancel = true` (or `e.Handled = true`) in `ColumnSorting` suppresses built-in in-memory sorting.

See also [Sorting and Column Widths](guides/sorting-and-column-widths.md).
