using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using TreeDataGrid.Controls.Uno.Presentation;
using Xunit;
using Core = global::TreeDataGrid.Abstractions.Models;
using GridLength = Microsoft.UI.Xaml.GridLength;
using GridUnitType = Microsoft.UI.Xaml.GridUnitType;

namespace TreeDataGrid.Uno.Tests;

public sealed class MasterFeatureParityTests
{
    [Fact]
    public void BeginEditGestures_includes_Enter_and_Space_flags()
    {
        Assert.Equal(0x08, (int)BeginEditGestures.Enter);
        Assert.Equal(0x10, (int)BeginEditGestures.Space);
        var combined = BeginEditGestures.F2 | BeginEditGestures.DoubleTap | BeginEditGestures.Enter | BeginEditGestures.Space;
        Assert.True(combined.HasFlag(BeginEditGestures.Enter));
        Assert.True(combined.HasFlag(BeginEditGestures.Space));
        Assert.False(BeginEditGestures.Default.HasFlag(BeginEditGestures.Enter));
        Assert.False(BeginEditGestures.Default.HasFlag(BeginEditGestures.Space));
    }

    [Fact]
    public void RowNumberColumn_formats_start_index_and_custom_format()
    {
        var items = new ObservableCollection<TaskItem>
        {
            new("Alpha", "Dev", 10),
            new("Beta", "QA", 20),
            new("Gamma", "Ops", 30),
        };
        using var source = new FlatTreeDataGridSource<TaskItem>(items)
            .WithRowNumberColumn("#", startIndex: 10, o => o.StringFormat = "Row {0}")
            .WithTextColumn("Title", x => x.Title);

        using var presentation = TreeDataGridPresentation.Create(source);
        Assert.Equal(2, presentation.NativeColumns.Count);
        Assert.False(presentation.NativeColumns[0].CanUserSort);

        using var cell = presentation.RealizeCell(0, 0);
        var rowNumberCell = Assert.IsAssignableFrom<IRowNumberCell>(cell);
        Assert.Equal(10, rowNumberCell.StartIndex);
        Assert.Equal("Row 10", rowNumberCell.FormatRowIndex(0));
        Assert.Equal("Row 12", rowNumberCell.FormatRowIndex(2));
        Assert.Equal(string.Empty, rowNumberCell.FormatRowIndex(-1));
    }

    [Fact]
    public void Multi_column_SortBy_and_ClearSort_work_through_presentation()
    {
        var items = new ObservableCollection<TaskItem>
        {
            new("Beta", "QA", 20, pinned: false),
            new("Gamma", "Dev", 30, pinned: true),
            new("Alpha", "Dev", 10, pinned: true),
            new("Delta", "Ops", 40, pinned: false),
        };
        using var source = new FlatTreeDataGridSource<TaskItem>(items)
            .WithCheckBoxColumn("Pinned", x => x.IsPinned)
            .WithTextColumn("Title", x => x.Title)
            .WithTextColumn("Owner", x => x.Owner);

        using var presentation = TreeDataGridPresentation.Create(source);
        var applied = presentation.SortBy(new[]
        {
            new TreeDataGridSortDescription("IsPinned", ListSortDirection.Descending),
            new TreeDataGridSortDescription("Title", ListSortDirection.Ascending),
        });

        Assert.True(applied);
        Assert.True(presentation.IsSorted);
        Assert.Equal(["Alpha", "Gamma", "Beta", "Delta"],
            Enumerable.Range(0, presentation.Rows.Count).Select(i => ((TaskItem)presentation.Rows[i].Model!).Title).ToArray());

        presentation.ClearSort();
        Assert.False(presentation.IsSorted);
        Assert.Equal(["Beta", "Gamma", "Alpha", "Delta"],
            Enumerable.Range(0, presentation.Rows.Count).Select(i => ((TaskItem)presentation.Rows[i].Model!).Title).ToArray());
    }

    [Fact]
    public void SortMemberPath_sorts_template_and_nested_columns()
    {
        var items = new ObservableCollection<TaskItem>
        {
            new("C", "Zoe", 30) { Category = new("Ops") },
            new("A", "Amy", 10) { Category = new("Backend") },
            new("B", "Ben", 20) { Category = new("Design") },
        };
        using var source = new FlatTreeDataGridSource<TaskItem>(items)
            .WithTemplateColumnFromResourceKeys("Category", "CategoryTpl", configure: o => o.SortMemberPath = "Category.Name");

        using var presentation = TreeDataGridPresentation.Create(source);
        Assert.Equal("Category.Name", presentation.NativeColumns[0].SortMemberPath);
        Assert.True(presentation.SortBy(presentation.Columns[0], ListSortDirection.Ascending));
        Assert.Equal(["Backend", "Design", "Ops"],
            Enumerable.Range(0, presentation.Rows.Count).Select(i => ((TaskItem)presentation.Rows[i].Model!).Category.Name).ToArray());
    }

    [Fact]
    public void ColumnWidths_FitToViewport_shrinks_trailing_resizable_non_star_columns_and_respects_locks()
    {
        using var source = new FlatTreeDataGridSource<TaskItem>([new("A", "B", 1)])
            .WithTextColumn("FixedLocked", x => x.Title, o => { o.Width = new(120); o.MinWidth = new(40); o.CanUserResize = false; })
            .WithTextColumn("StarCol", x => x.Owner, o => { o.Width = new(1, GridUnitType.Star); o.MinWidth = new(150); })
            .WithTextColumn("Trailing", x => x.Title, o => { o.Width = new(200); o.MinWidth = new(80); o.CanUserResize = true; });

        using var presentation = TreeDataGridPresentation.Create(source);
        var cols = presentation.NativeColumns;
        var widths = new double[3];

        // Standard mode does not shrink Trailing (120 + 150 + 200 = 470 > 380).
        ColumnWidths.Calculate(cols, 380, widths, TreeDataGridColumnFittingMode.Standard, null);
        Assert.Equal(120, widths[0]);
        Assert.Equal(150, widths[1]);
        Assert.Equal(200, widths[2]);

        // FitToViewport shrinks resizable Trailing by deficit (90px: 200 -> 110) so total fits 380.
        ColumnWidths.Calculate(cols, 380, widths, TreeDataGridColumnFittingMode.FitToViewport, null);
        Assert.Equal(120, widths[0]);
        Assert.Equal(150, widths[1]);
        Assert.Equal(110, widths[2]);

        // User-resized Trailing column is protected from FitToViewport shrinking.
        var userResized = new HashSet<IColumn>(ReferenceEqualityComparer.Instance) { cols[2] };
        ColumnWidths.Calculate(cols, 380, widths, TreeDataGridColumnFittingMode.FitToViewport, userResized);
        Assert.Equal(120, widths[0]);
        Assert.Equal(150, widths[1]);
        Assert.Equal(200, widths[2]);
    }

    [Fact]
    public void Presentation_FindModelIndex_and_ExpandAncestors_locate_collapsed_hierarchical_items()
    {
        var leaf = new TreeNode("Leaf");
        var mid = new TreeNode("Mid", leaf);
        var root = new TreeNode("Root", mid);
        using var source = new HierarchicalTreeDataGridSource<TreeNode>([root])
            .WithHierarchicalExpanderTextColumn("Name", x => x.Name, x => x.Children);

        using var presentation = TreeDataGridPresentation.Create(source);
        Assert.Single(presentation.Rows);

        var path = presentation.FindModelIndex(leaf);
        Assert.Equal(new IndexPath(0, 0, 0), path);

        presentation.ExpandAncestors(path);
        Assert.Equal(3, presentation.Rows.Count);
        Assert.Equal(2, presentation.Rows.ModelIndexToRowIndex(path));
    }

    [Fact]
    public void Column_cell_enabled_provider_evaluates_IsEnabledSelector()
    {
        using var source = new FlatTreeDataGridSource<TaskItem>([new("A", "B", 1), new("C", "D", 2) { IsEditable = false }])
            .WithTextColumn("Title", x => x.Title, o =>
            {
                o.IsEnabledSelector = item => item.Progress > 1;
            });

        using var presentation = TreeDataGridPresentation.Create(source);
        var provider = Assert.IsAssignableFrom<IColumnCellEnabledProvider>(presentation.NativeColumns[0]);
        Assert.True(provider.HasCellEnabledState);
        Assert.True(provider.HasCellEnabledSelector);
        Assert.False(provider.EvaluateCellEnabled(source.Items.ElementAt(0)));
        Assert.True(provider.EvaluateCellEnabled(source.Items.ElementAt(1)));
    }

    [Fact]
    public void TreeDataGridColumn_metadata_changes_raise_MetadataChanged_and_apply_live()
    {
        var column = new TreeDataGridTemplateColumn("Initial", "ItemTemplate")
        {
            Width = new GridLength(100),
            IsVisible = true,
        };

        var changes = new List<string>();
        column.MetadataChanged += (_, name) => changes.Add(name);

        var core = column.CreateCoreColumn<object>();
        column.Header = "Renamed";
        column.IsVisible = false;
        column.SortMemberPath = "Title";
        column.ApplyLiveMetadata(core, nameof(TreeDataGridColumn.Header));
        column.ApplyLiveMetadata(core, nameof(TreeDataGridColumn.IsVisible));
        column.ApplyLiveMetadata(core, nameof(TreeDataGridColumn.SortMemberPath));

        Assert.Contains(nameof(TreeDataGridColumn.Header), changes);
        Assert.Contains(nameof(TreeDataGridColumn.IsVisible), changes);
        Assert.Contains(nameof(TreeDataGridColumn.SortMemberPath), changes);
        Assert.Equal("Renamed", core.Header);
        Assert.False(core.IsVisible);
        Assert.Equal("Title", core.SortMemberPath);
    }

    private sealed class CategoryInfo(string name)
    {
        public string Name { get; } = name;
    }

    private sealed class TaskItem(string title, string owner, int progress, bool pinned = false)
    {
        public string Title { get; set; } = title;
        public string Owner { get; set; } = owner;
        public int Progress { get; set; } = progress;
        public bool IsPinned { get; set; } = pinned;
        public bool IsEditable { get; set; } = true;
        public CategoryInfo Category { get; set; } = new("General");
    }

    private sealed class TreeNode(string name, params TreeNode[] children)
    {
        public string Name { get; } = name;
        public ObservableCollection<TreeNode> Children { get; } = new(children);
    }
}
