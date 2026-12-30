using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TreeDataGrid.Abstractions;
using Xunit;
using AColumnBase = TreeDataGrid.Controls.A.Models.TreeDataGrid.ColumnBase<TreeDataGrid.Parity.Tests.PostRebaseParityRegressionTests.SampleRow, string>;
using APresentation = TreeDataGrid.Controls.A.Presentation.TreeDataGridPresentation;
using APresentationGeneric = TreeDataGrid.Controls.A.Presentation.TreeDataGridPresentation<TreeDataGrid.Parity.Tests.PostRebaseParityRegressionTests.SampleRow>;
using AUpdateColumnLayout = TreeDataGrid.Controls.A.Models.TreeDataGrid.IUpdateColumnLayout;
using ACell = TreeDataGrid.Controls.A.Primitives.TreeDataGridCell;
using UColumnBase = TreeDataGrid.Controls.Uno.Models.TreeDataGrid.ColumnBase<TreeDataGrid.Parity.Tests.PostRebaseParityRegressionTests.SampleRow, string>;
using UPresentation = TreeDataGrid.Controls.Uno.Presentation.TreeDataGridPresentation;
using UPresentationGeneric = TreeDataGrid.Controls.Uno.Presentation.TreeDataGridPresentation<TreeDataGrid.Parity.Tests.PostRebaseParityRegressionTests.SampleRow>;
using UUpdateColumnLayout = TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IUpdateColumnLayout;
using UCell = TreeDataGrid.Controls.Uno.Primitives.TreeDataGridCell;

namespace TreeDataGrid.Parity.Tests;

/// <summary>
/// Regression tests verifying post-rebase API parity additions closed between Commit 2 and HEAD:
/// SelectedItem, TreeDataGridPresentation&lt;TModel&gt; overrides, CommitActualWidth(double),
/// ColumnBase.InferredSortMemberPath, and TreeDataGridCell.OnRowIndexChanged.
/// </summary>
public sealed class PostRebaseParityRegressionTests
{
    public sealed class SampleRow
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public void Presentation_Exposes_SelectedItem_And_Generic_Selection_Navigation_Overrides()
    {
        Assert.NotNull(typeof(APresentation).GetProperty("SelectedItem", BindingFlags.Public | BindingFlags.Instance));
        Assert.NotNull(typeof(UPresentation).GetProperty("SelectedItem", BindingFlags.Public | BindingFlags.Instance));

        Assert.NotNull(typeof(APresentationGeneric).GetProperty("SelectedItem", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        Assert.NotNull(typeof(UPresentationGeneric).GetProperty("SelectedItem", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));
        Assert.NotNull(typeof(UPresentationGeneric).GetProperty("HasRowSelection", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly));

        foreach (var method in new[]
        {
            "ClearSort",
            "ClearSelection",
            "SelectBatch",
            "FindModelIndex",
            "ExpandAncestors",
        })
        {
            var uMethod = typeof(UPresentationGeneric).GetMethod(method, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            Assert.NotNull(uMethod);
        }
    }

    [Fact]
    public void Presentation_SelectedItem_Tracks_Row_Selection()
    {
        var items = new List<SampleRow> { new() { Name = "Alpha" }, new() { Name = "Beta" } };
        using var source = new FlatTreeDataGridSource<SampleRow>(items);
        source.Columns.Add(new global::TreeDataGrid.Abstractions.Models.TextColumn<SampleRow, string>("Name", x => x.Name));
        using var presentation = new UPresentationGeneric(source);

        var selectedItemProp = typeof(UPresentationGeneric).GetProperty("SelectedItem", BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(selectedItemProp);
        Assert.Null(selectedItemProp!.GetValue(presentation));
        Assert.True(presentation.HasRowSelection);
        presentation.Select(new IndexPath(1), replace: true);
        Assert.Same(items[1], selectedItemProp.GetValue(presentation));
        presentation.ClearSelection();
        Assert.Null(selectedItemProp.GetValue(presentation));
    }

    [Fact]
    public void IUpdateColumnLayout_Exposes_CommitActualWidth_Override()
    {
        var aMethod = typeof(AUpdateColumnLayout).GetMethod("CommitActualWidth", new[] { typeof(double) });
        var uMethod = typeof(UUpdateColumnLayout).GetMethod("CommitActualWidth", new[] { typeof(double) });
        Assert.NotNull(aMethod);
        Assert.NotNull(uMethod);
        Assert.Equal(typeof(bool), uMethod!.ReturnType);
    }

    [Fact]
    public void ColumnBase_Exposes_Protected_InferredSortMemberPath()
    {
        var aProp = typeof(AColumnBase).GetProperty("InferredSortMemberPath", BindingFlags.NonPublic | BindingFlags.Instance);
        var uProp = typeof(UColumnBase).GetProperty("InferredSortMemberPath", BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(aProp);
        Assert.NotNull(uProp);
        Assert.True(uProp!.GetMethod!.IsFamily);
    }

    [Fact]
    public void TreeDataGridCell_Exposes_Protected_Virtual_OnRowIndexChanged()
    {
        var aMethod = typeof(ACell).GetMethod("OnRowIndexChanged", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(int), typeof(int) }, null);
        var uMethod = typeof(UCell).GetMethod("OnRowIndexChanged", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(int), typeof(int) }, null);
        Assert.NotNull(aMethod);
        Assert.NotNull(uMethod);
        Assert.True(uMethod!.IsFamily && uMethod.IsVirtual);
    }
}
