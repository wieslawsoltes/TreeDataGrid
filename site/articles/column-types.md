---
title: "Article Moved"
---

# Column Types

The v12-style API exposes non-generic column types in `TreeDataGrid.Controls.A`.

## Available Columns

- `TreeDataGridTextColumn`: text display and editing through a binding
- `TreeDataGridCheckBoxColumn`: boolean or nullable-boolean values
- `TreeDataGridTemplateColumn`: custom cell templates, either inline or by resource key
- `TreeDataGridHierarchicalExpanderColumn`: the tree expander wrapper for hierarchical data
- `TreeDataGridRowHeaderColumn`: row headers and custom row-header content
- `TreeDataGridRowNumberColumn` (model: `RowNumberColumn<TModel>`): lightweight live-updating 1-based row numbers formatted directly from the realized cell's row index (`RowIndex + StartIndex`, default `1`) without visual-tree traversal

## Dynamic Column Metadata and Bindings

`TreeDataGridColumn` derives from `StyledElement` and is parented to the owning `TreeDataGrid` logical tree, so column properties inherit `DataContext` and support live bindings and dynamic updates without rebuilding the generated source:

- `Header`, `HeaderTemplate`
- `Width`, `MinWidth`, `MaxWidth`, `CanUserResize`
- `IsVisible` (toggles visibility in place without rebuilding the source or dropping selection; hiding the sole actively-sorted column without a visible shared-`SortMemberPath` peer clears the sort)
- `CanUserSortColumn`, `AllowTriStateSorting`, `SortMemberPath`
- `BeginEditGestures`
- `CellClasses` (whitespace-delimited style classes applied to realized cells) and `CellTheme`
- `AutomationProperties.AutomationId` (propagated to realized `TreeDataGridColumnHeader` controls)

User-resized column widths are preserved across `ItemsSource` refreshes as long as the column definition remains in place.

## XAML Example

```xml
<TreeDataGrid ItemsSource="{Binding People}">
  <TreeDataGridRowNumberColumn Header="#" Width="48"/>
  <TreeDataGridTextColumn Header="{Binding NameHeader}"
                          Width="2*"
                          AutomationProperties.AutomationId="PeopleNameColumn"
                          CellClasses="primary-cell"
                          Binding="{Binding Name}"/>
  <TreeDataGridCheckBoxColumn Header="Active"
                              IsVisible="{Binding ShowActiveColumn}"
                              Binding="{Binding IsActive}"/>
  <TreeDataGridTemplateColumn Header="Status"
                              SortMemberPath="Department.Name"
                              TextSearchBinding="{Binding Title}">
    <TreeDataGridTemplateColumn.HeaderTemplate>
      <DataTemplate x:DataType="x:String">
        <TextBlock Text="{Binding}" FontWeight="SemiBold"/>
      </DataTemplate>
    </TreeDataGridTemplateColumn.HeaderTemplate>
    <TreeDataGridTemplateColumn.CellTemplate>
      <DataTemplate>
        <TextBlock Text="{Binding Title}"/>
      </DataTemplate>
    </TreeDataGridTemplateColumn.CellTemplate>
  </TreeDataGridTemplateColumn>
</TreeDataGrid>
```

## Code Example

```csharp
Source = new FlatTreeDataGridSource<Person>(People)
    .WithRowHeaderColumn()
    .WithTextColumn(x => x.Name)
    .WithCheckBoxColumn("Active", x => x.IsActive)
    .WithTemplateColumnFromResourceKeys("Status", "StatusCell");
```

Or add a lightweight row-number column directly to a source:

```csharp
Source.Columns.Add(new RowNumberColumn<Person>("#", width: new GridLength(48)));
```

## Notes

- Text columns infer two-way editing automatically when the selected member is writable, and automatically infer `SortMemberPath` from the bound property path unless overridden explicitly.
- Template columns use `TextSearchBinding` instead of the older lambda-based text-search selector, and can set `SortMemberPath` (including dotted paths like `Department.Name`) for built-in sorting without custom comparers.
- Hierarchical grids should contain exactly one expander column.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.A.TreeDataGridColumn>
- <xref:TreeDataGrid.Controls.A.TreeDataGridColumns>
- <xref:TreeDataGrid.Controls.A.TreeDataGridTextColumn>
- <xref:TreeDataGrid.Controls.A.TreeDataGridCheckBoxColumn>
- <xref:TreeDataGrid.Controls.A.TreeDataGridTemplateColumn>
- <xref:TreeDataGrid.Controls.A.TreeDataGridHierarchicalExpanderColumn>
- <xref:TreeDataGrid.Controls.A.TreeDataGridRowHeaderColumn>
- <xref:TreeDataGrid.Controls.A.TreeDataGridRowNumberColumn>
- <xref:TreeDataGrid.Controls.A.Models.TreeDataGrid.RowNumberColumn`1>
