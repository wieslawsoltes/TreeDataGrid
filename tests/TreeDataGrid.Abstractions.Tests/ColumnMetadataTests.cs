using System.Collections.Generic;
using System.ComponentModel;
using TreeDataGrid.Abstractions.Models;
using Xunit;

namespace TreeDataGrid.Abstractions.Tests
{
    public class ColumnMetadataTests
    {
        [Fact]
        public void Hiding_Column_Clears_SortDirection_And_Raises_PropertyChanged()
        {
            var items = new[] { new Item("B"), new Item("A") };
            using var source = new FlatTreeDataGridSource<Item>(items);
            var column = new TextColumn<Item, string>("Name", x => x.Name);
            source.Columns.Add(column);

            Assert.True(source.SortBy(column, ListSortDirection.Ascending));
            Assert.Equal(ListSortDirection.Ascending, column.SortDirection);

            var changed = new List<string?>();
            column.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            column.IsVisible = false;

            Assert.False(column.IsVisible);
            Assert.Null(column.SortDirection);
            Assert.Contains(nameof(IColumn.IsVisible), changed);
            Assert.Contains(nameof(IColumn.SortDirection), changed);

            column.IsVisible = true;
            Assert.True(column.IsVisible);
        }

        [Fact]
        public void Updating_Header_Raises_PropertyChanged()
        {
            var column = new TextColumn<Item, string>("Initial", x => x.Name);
            var changed = new List<string?>();
            column.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            column.Header = "Updated";

            Assert.Equal("Updated", column.Header);
            Assert.Contains(nameof(IColumn.Header), changed);
        }

        [Fact]
        public void ColumnOptions_Preserves_IsEnabledSelector()
        {
            var column = new TextColumn<Item, string>(
                "Name",
                x => x.Name,
                options: new ColumnOptions<Item>
                {
                    IsEnabledSelector = x => x.Name != "Locked",
                });

            Assert.NotNull(column.Options.IsEnabledSelector);
            Assert.True(column.Options.IsEnabledSelector!(new Item("Editable")));
            Assert.False(column.Options.IsEnabledSelector!(new Item("Locked")));
        }

        private sealed record Item(string Name);
    }
}
