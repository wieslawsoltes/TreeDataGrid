using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;
using Xunit;

namespace TreeDataGrid.Abstractions.Tests
{
    public class SortingTests
    {
        [Fact]
        public void SortMemberPath_Supports_Dotted_Path_And_Null_Intermediates_On_TemplateColumn()
        {
            var items = new[]
            {
                new RecordItem("C", new CategoryInfo("Zebra"), 2, false),
                new RecordItem("A", null, 1, false),
                new RecordItem("B", new CategoryInfo("Alpha"), 3, false),
            };

            using var source = new FlatTreeDataGridSource<RecordItem>(items);
            var templateCol = new TemplateColumn<RecordItem>(
                "Category",
                "CategoryTemplate",
                options: new ColumnOptions<RecordItem> { SortMemberPath = "Category.Name" });
            source.Columns.Add(templateCol);

            Assert.True(source.SortBy(templateCol, ListSortDirection.Ascending));
            var asc = source.Rows.Cast<IRow<RecordItem>>().Select(r => r.Model.Name).ToArray();
            Assert.Equal(new[] { "A", "B", "C" }, asc);
            Assert.Equal(ListSortDirection.Ascending, templateCol.SortDirection);

            Assert.True(source.SortBy(templateCol, ListSortDirection.Descending));
            var desc = source.Rows.Cast<IRow<RecordItem>>().Select(r => r.Model.Name).ToArray();
            Assert.Equal(new[] { "C", "B", "A" }, desc);
            Assert.Equal(ListSortDirection.Descending, templateCol.SortDirection);
        }

        [Fact]
        public void Shared_SortMemberPath_Synchronizes_Visible_Peers_And_Later_Shown_Hidden_Sibling()
        {
            var items = new[]
            {
                new RecordItem("Two", new CategoryInfo("B"), 2, false),
                new RecordItem("One", new CategoryInfo("A"), 1, false),
            };

            using var source = new FlatTreeDataGridSource<RecordItem>(items);
            var statusText = new TextColumn<RecordItem, int>("Status", x => x.Status, options: new() { SortMemberPath = "Status" });
            var progressVisual = new TemplateColumn<RecordItem>("Progress", "Progress", options: new() { SortMemberPath = "Status" });
            var customCompare = new TemplateColumn<RecordItem>(
                "Custom",
                "Custom",
                options: new()
                {
                    SortMemberPath = "Status",
                    CompareAscending = (a, b) => string.CompareOrdinal(a?.Name, b?.Name),
                    CompareDescending = (a, b) => string.CompareOrdinal(b?.Name, a?.Name),
                });
            var hiddenSibling = new TemplateColumn<RecordItem>("HiddenStatus", "HiddenStatus", options: new() { SortMemberPath = "Status" })
            {
                IsVisible = false,
            };

            source.Columns.Add(statusText);
            source.Columns.Add(progressVisual);
            source.Columns.Add(customCompare);
            source.Columns.Add(hiddenSibling);

            Assert.True(source.SortBy(progressVisual, ListSortDirection.Ascending));
            Assert.Equal(ListSortDirection.Ascending, progressVisual.SortDirection);
            Assert.Equal(ListSortDirection.Ascending, statusText.SortDirection);
            Assert.Null(customCompare.SortDirection);
            Assert.Null(hiddenSibling.SortDirection);

            // Revealing hidden sibling picks up the active shared sort direction.
            hiddenSibling.IsVisible = true;
            Assert.Equal(ListSortDirection.Ascending, hiddenSibling.SortDirection);

            // Sorting descending from statusText updates all shared peers.
            Assert.True(source.SortBy(statusText, ListSortDirection.Descending));
            Assert.Equal(ListSortDirection.Descending, statusText.SortDirection);
            Assert.Equal(ListSortDirection.Descending, progressVisual.SortDirection);
            Assert.Equal(ListSortDirection.Descending, hiddenSibling.SortDirection);
            Assert.Null(customCompare.SortDirection);

            source.ClearSort();
            Assert.Null(statusText.SortDirection);
            Assert.Null(progressVisual.SortDirection);
            Assert.Null(hiddenSibling.SortDirection);
        }

        [Fact]
        public void MultiColumn_SortBy_Works_In_Flat_Source_Without_Mutating_ColumnOptions()
        {
            var items = new[]
            {
                new RecordItem("Charlie", null, 1, false),
                new RecordItem("Bravo", null, 1, true),
                new RecordItem("Alpha", null, 2, false),
                new RecordItem("Delta", null, 2, true),
            };

            using var source = new FlatTreeDataGridSource<RecordItem>(items);
            var pinnedCol = new CheckBoxColumn<RecordItem>("Pinned", x => x.IsPinned);
            var nameCol = new TextColumn<RecordItem, string>("Name", x => x.Name);
            source.Columns.Add(pinnedCol);
            source.Columns.Add(nameCol);

            Assert.True(source.SortBy(new[]
            {
                new SortDescription(pinnedCol, ListSortDirection.Descending),
                new SortDescription(nameCol, ListSortDirection.Ascending),
            }));

            var ordered = source.Rows.Cast<IRow<RecordItem>>().Select(r => r.Model.Name).ToArray();
            Assert.Equal(new[] { "Bravo", "Delta", "Alpha", "Charlie" }, ordered);
            Assert.Equal(ListSortDirection.Descending, pinnedCol.SortDirection);
            Assert.Equal(ListSortDirection.Ascending, nameCol.SortDirection);
            Assert.Null(pinnedCol.Options.CompareAscending);
            Assert.Null(pinnedCol.Options.CompareDescending);
            Assert.Null(nameCol.Options.CompareAscending);
            Assert.Null(nameCol.Options.CompareDescending);
        }

        [Fact]
        public void MultiColumn_SortBy_Works_In_Hierarchical_Source_Across_Roots_And_Children()
        {
            var rootB = new TreeRecord("B", true, new[]
            {
                new TreeRecord("Z", false),
                new TreeRecord("A", true),
                new TreeRecord("B", true),
            });
            var rootA = new TreeRecord("A", false);
            var rootC = new TreeRecord("A", true);

            using var source = new HierarchicalTreeDataGridSource<TreeRecord>(new[] { rootB, rootA, rootC });
            var nameCol = new HierarchicalExpanderColumn<TreeRecord>(
                new TextColumn<TreeRecord, string>("Name", x => x.Name),
                x => x.Children);
            var pinnedCol = new CheckBoxColumn<TreeRecord>("Pinned", x => x.IsPinned);
            source.Columns.Add(nameCol);
            source.Columns.Add(pinnedCol);
            source.ExpandAll();

            Assert.True(source.SortBy(new[]
            {
                new SortDescription("IsPinned", ListSortDirection.Descending),
                new SortDescription("Name", ListSortDirection.Ascending),
            }));

            var ordered = source.Rows.Cast<IRow<TreeRecord>>().Select(r => $"{(r.Model.IsPinned ? "*" : "")}{r.Model.Name}").ToArray();
            Assert.Equal(new[] { "*A", "*B", "*A", "*B", "Z", "A" }, ordered);
            Assert.Equal(ListSortDirection.Descending, pinnedCol.SortDirection);
            Assert.Equal(ListSortDirection.Ascending, nameCol.SortDirection);
        }

        [Fact]
        public void PropertyPath_Handles_Intermediate_Nullable_And_Shadowed_Properties()
        {
            var items = new[]
            {
                new DerivedShadowRecord("B", new DateTime(2025, 1, 1)),
                new DerivedShadowRecord("A", null),
                new DerivedShadowRecord("C", new DateTime(2022, 6, 15)),
            };

            using var source = new FlatTreeDataGridSource<DerivedShadowRecord>(items);
            var yearCol = new TemplateColumn<DerivedShadowRecord>("Year", "year",
                options: new ColumnOptions<DerivedShadowRecord> { SortMemberPath = "UpdatedAt.Year" });
            var labelCol = new TemplateColumn<DerivedShadowRecord>("Label", "label",
                options: new ColumnOptions<DerivedShadowRecord> { SortMemberPath = "Tag" });
            source.Columns.Add(yearCol);
            source.Columns.Add(labelCol);

            Assert.True(source.SortBy(yearCol, ListSortDirection.Ascending));
            Assert.Equal(new[] { "A", "C", "B" }, source.Rows.Cast<IRow<DerivedShadowRecord>>().Select(r => r.Model.Tag).ToArray());

            Assert.True(source.SortBy(labelCol, ListSortDirection.Descending));
            Assert.Equal(new[] { "C", "B", "A" }, source.Rows.Cast<IRow<DerivedShadowRecord>>().Select(r => r.Model.Tag).ToArray());
        }

        [Fact]
        public void Foreign_Column_Descriptor_Does_Not_Fall_Through_And_Hidden_SharedPath_Does_Not_Shadow_Visible_Peer()
        {
            var items = new[]
            {
                new RecordItem("B", null, 2, false),
                new RecordItem("A", null, 1, false),
            };

            using var source = new FlatTreeDataGridSource<RecordItem>(items);
            var hiddenStatus = new TemplateColumn<RecordItem>("Hidden", "h",
                options: new ColumnOptions<RecordItem> { SortMemberPath = "Status" })
            { IsVisible = false };
            var visibleStatus = new TemplateColumn<RecordItem>("Visible", "v",
                options: new ColumnOptions<RecordItem> { SortMemberPath = "Status" });
            source.Columns.Add(hiddenStatus);
            source.Columns.Add(visibleStatus);

            // Foreign column not belonging to source must not fall through to SortMemberPath.
            var foreign = new TemplateColumn<RecordItem>("Foreign", "f",
                options: new ColumnOptions<RecordItem> { SortMemberPath = "Status" });
            Assert.False(source.SortBy(new[] { new SortDescription(foreign, ListSortDirection.Ascending) }));

            // Sorting by SortMemberPath picks visible sortable peer instead of hidden column 0.
            Assert.True(source.SortBy(new[] { new SortDescription("Status", ListSortDirection.Ascending) }));
            Assert.Null(hiddenStatus.SortDirection);
            Assert.Equal(ListSortDirection.Ascending, visibleStatus.SortDirection);
            Assert.Equal(new[] { "A", "B" }, source.Rows.Cast<IRow<RecordItem>>().Select(r => r.Model.Name).ToArray());
        }

        private class BaseShadowRecord
        {
            public int Tag => 0;
        }

        private sealed class DerivedShadowRecord : BaseShadowRecord
        {
            public DerivedShadowRecord(string tag, DateTime? updatedAt)
            {
                Tag = tag;
                UpdatedAt = updatedAt;
            }
            public new string Tag { get; }
            public DateTime? UpdatedAt { get; }
        }

        private sealed record CategoryInfo(string Name);
        private sealed record RecordItem(string Name, CategoryInfo? Category, int Status, bool IsPinned);
        private sealed class TreeRecord
        {
            public TreeRecord(string name, bool isPinned, IReadOnlyList<TreeRecord>? children = null)
            {
                Name = name;
                IsPinned = isPinned;
                Children = children ?? Array.Empty<TreeRecord>();
            }
            public string Name { get; }
            public bool IsPinned { get; }
            public IReadOnlyList<TreeRecord> Children { get; }
        }
    }
}
