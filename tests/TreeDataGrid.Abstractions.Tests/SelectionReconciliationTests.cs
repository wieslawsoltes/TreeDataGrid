using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Abstractions.Selection;
using Xunit;

namespace TreeDataGrid.Abstractions.Tests
{
    public class SelectionReconciliationTests
    {
        [Fact]
        public void FindRowIndex_And_FindModelIndex_Work_For_Flat_And_Hierarchical_Including_Collapsed()
        {
            var a = new Node("A");
            var child1 = new Node("Child1");
            var grandChild = new Node("GrandChild");
            child1.Children.Add(grandChild);
            a.Children.Add(child1);
            var b = new Node("B");

            using var flat = new FlatTreeDataGridSource<Node>(new[] { a, b });
            flat.Columns.Add(new TextColumn<Node, string>("Name", x => x.Name));
            Assert.Equal(1, flat.Rows.FindRowIndex(b));
            Assert.Equal(new IndexPath(1), flat.FindModelIndex(b));
            Assert.Equal(-1, flat.Rows.FindRowIndex(grandChild));
            Assert.Equal(default, flat.FindModelIndex(grandChild));

            using var tree = new HierarchicalTreeDataGridSource<Node>(new[] { a, b });
            tree.Columns.Add(new HierarchicalExpanderColumn<Node>(
                new TextColumn<Node, string>("Name", x => x.Name),
                x => x.Children));

            // Collapsed descendant is not in Rows yet, but FindModelIndex finds its exact IndexPath.
            Assert.Equal(-1, tree.Rows.FindRowIndex(grandChild));
            Assert.Equal(new IndexPath(0, 0, 0), tree.FindModelIndex(grandChild));

            tree.ExpandAll();
            Assert.Equal(2, tree.Rows.FindRowIndex(grandChild));
        }

        [Fact]
        public void PreserveSelectionOnSourceReset_Retains_Surviving_Items_At_New_Indexes_And_Reports_Removed()
        {
            var a = new Node("A");
            var b = new Node("B");
            var c = new Node("C");
            var d = new Node("D");
            var collection = new ResettableCollection<Node> { a, b, c };

            using var source = new FlatTreeDataGridSource<Node>(collection);
            source.Columns.Add(new TextColumn<Node, string>("Name", x => x.Name));
            var selection = new TreeDataGridRowSelectionModel<Node>(source)
            {
                SingleSelect = false,
                PreserveSelectionOnSourceReset = true,
            };
            source.Selection = selection;

            selection.Select(new IndexPath(0)); // a
            selection.Select(new IndexPath(2)); // c

            var deselected = new List<Node?>();
            var resetRaised = 0;
            selection.SelectionChanged += (_, e) => deselected.AddRange(e.DeselectedItems);
            selection.SourceReset += (_, _) => ++resetRaised;

            // Reset with [d, c, b]: 'c' moved from index 2 -> 1, 'a' was removed.
            collection.ReplaceAll(new[] { d, c, b });

            Assert.Equal(1, resetRaised);
            Assert.Equal(1, selection.Count);
            Assert.Equal(new IndexPath(1), selection.SelectedIndex);
            Assert.Same(c, selection.SelectedItem);
            Assert.Equal(new[] { a }, deselected);
        }

        [Fact]
        public void PreserveSelectionOnSourceReset_Default_False_Maintains_Legacy_Reset_Behavior()
        {
            var a = new Node("A");
            var b = new Node("B");
            var collection = new ResettableCollection<Node> { a, b };

            using var source = new FlatTreeDataGridSource<Node>(collection);
            source.Columns.Add(new TextColumn<Node, string>("Name", x => x.Name));
            var selection = new TreeDataGridRowSelectionModel<Node>(source);
            source.Selection = selection;
            selection.SelectedIndex = new IndexPath(0);

            Assert.False(selection.PreserveSelectionOnSourceReset);

            collection.ReplaceAll(new[] { b, a });
            Assert.Equal(0, selection.Count);
            Assert.Null(selection.SelectedItem);
        }

        private sealed class Node
        {
            public Node(string name) => Name = name;
            public string Name { get; }
            public List<Node> Children { get; } = new();
        }

        private sealed class ResettableCollection<T> : ObservableCollection<T>
        {
            public void ReplaceAll(IEnumerable<T> items)
            {
                Items.Clear();
                foreach (var item in items)
                    Items.Add(item);
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }
    }
}
