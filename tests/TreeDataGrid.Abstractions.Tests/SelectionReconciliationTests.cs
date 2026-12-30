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

        [Fact]
        public void Clear_In_SingleSelect_Batch_Clears_Pending_SelectedRanges()
        {
            var a = new Node("A");
            var b = new Node("B");
            using var source = new FlatTreeDataGridSource<Node>(new[] { a, b });
            source.Columns.Add(new TextColumn<Node, string>("Name", x => x.Name));
            var selection = source.RowSelection!;
            Assert.True(selection.SingleSelect);

            selection.BeginBatchUpdate();
            try
            {
                selection.Clear();
                selection.Select(new IndexPath(0));
                selection.Select(new IndexPath(1));
            }
            finally
            {
                selection.EndBatchUpdate();
            }

            Assert.Equal(1, selection.Count);
            Assert.Equal(new IndexPath(1), selection.SelectedIndex);
            Assert.False(selection.IsSelected(new IndexPath(0)));
            Assert.True(selection.IsSelected(new IndexPath(1)));
            Assert.Same(b, selection.SelectedItem);
        }

        [Fact]
        public void SourceReset_Reconciliation_Preserves_Count_Notifies_Indexes_Handles_Duplicates_And_Scopes_Subtree()
        {
            // 1. Duplicate value-equal items + Count PropertyChanged accuracy on full reset
            var x1 = new EqualRecord("Same");
            var x2 = new EqualRecord("Same");
            var items = new ResettableCollection<EqualRecord> { x1, x2 };
            using var flat = new FlatTreeDataGridSource<EqualRecord>(items);
            flat.Columns.Add(new TextColumn<EqualRecord, string>("Name", x => x.Name));
            var flatSelection = flat.RowSelection!;
            flatSelection.SingleSelect = false;
            flatSelection.PreserveSelectionOnSourceReset = true;

            flatSelection.Select(new IndexPath(0));
            flatSelection.Select(new IndexPath(1));

            var reportedCounts = new List<int>();
            flatSelection.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(flatSelection.Count))
                    reportedCounts.Add(flatSelection.Count);
            };

            items.ReplaceAll(new[] { new EqualRecord("Same"), new EqualRecord("Same") });
            Assert.Equal(2, flatSelection.Count);
            Assert.True(flatSelection.IsSelected(new IndexPath(0)));
            Assert.True(flatSelection.IsSelected(new IndexPath(1)));
            Assert.DoesNotContain(0, reportedCounts);

            // 2. Source reassignment raises SelectedIndex PropertyChanged when cleared
            var changedProps = new List<string?>();
            flatSelection.PropertyChanged += (_, e) => changedProps.Add(e.PropertyName);
            flat.Items = Array.Empty<EqualRecord>();
            Assert.Equal(0, flatSelection.Count);
            Assert.Contains(nameof(flatSelection.SelectedIndex), changedProps);
            Assert.Contains(nameof(flatSelection.AnchorIndex), changedProps);

            // 3. Partial subtree reset scopes reconciliation to reset branch and keeps sibling branch intact
            var childA = new EqualNode("Shared");
            var childB = new EqualNode("Shared");
            var parentA = new EqualNode("ParentA");
            parentA.Children.Add(childA);
            var parentB = new EqualNode("ParentB");
            parentB.Children.Add(childB);

            using var tree = new HierarchicalTreeDataGridSource<EqualNode>(new[] { parentA, parentB });
            tree.Columns.Add(new HierarchicalExpanderColumn<EqualNode>(
                new TextColumn<EqualNode, string>("Name", x => x.Name),
                x => x.Children));
            tree.ExpandAll();

            var treeSelection = tree.RowSelection!;
            treeSelection.SingleSelect = false;
            treeSelection.PreserveSelectionOnSourceReset = true;
            treeSelection.Select(new IndexPath(0, 0));
            treeSelection.Select(new IndexPath(1, 0));

            var removed = new List<EqualNode?>();
            treeSelection.SelectionChanged += (_, e) => removed.AddRange(e.DeselectedItems);

            // Reset ParentA.Children to empty: ChildA is removed and reported; sibling ChildB stays selected.
            parentA.Children.ReplaceAll(Array.Empty<EqualNode>());
            Assert.Equal(1, treeSelection.Count);
            Assert.True(treeSelection.IsSelected(new IndexPath(1, 0)));
            Assert.Single(removed);
            Assert.Same(childA, removed[0]);
        }

        [Fact]
        public void Setting_Selection_Source_To_Null_Unsubscribes_Child_Collections()
        {
            var children = new TrackingResettableCollection<TrackingNode> { new("Child") };
            var root = new TrackingNode("Root", children);

            using var tree = new HierarchicalTreeDataGridSource<TrackingNode>(new[] { root });
            tree.Columns.Add(new HierarchicalExpanderColumn<TrackingNode>(
                new TextColumn<TrackingNode, string>("Name", x => x.Name),
                x => x.Children));

            var selection = tree.RowSelection!;
            selection.PreserveSelectionOnSourceReset = true;
            selection.Select(new IndexPath(0, 0));
            Assert.True(children.SubscriberCount > 0);

            ((ITreeDataGridSelection)selection).Source = null;
            Assert.Equal(0, children.SubscriberCount);
            Assert.Equal(0, selection.Count);
        }

        [Fact]
        public void Hierarchical_FindModelIndex_Prefers_Collapsed_Exact_Reference_Over_Visible_Equal_Record()
        {
            var visibleA1 = new EqualNode("Dup");
            var collapsedA2 = new EqualNode("Dup");
            Assert.Equal(visibleA1, collapsedA2);
            Assert.NotSame(visibleA1, collapsedA2);

            var parent = new EqualNode("Parent");
            parent.Children.Add(collapsedA2);

            using var tree = new HierarchicalTreeDataGridSource<EqualNode>(new[] { visibleA1, parent });
            tree.Columns.Add(new HierarchicalExpanderColumn<EqualNode>(
                new TextColumn<EqualNode, string>("Name", x => x.Name),
                x => x.Children));

            Assert.Equal(new IndexPath(1, 0), tree.FindModelIndex(collapsedA2));
            Assert.Equal(new IndexPath(0), tree.FindModelIndex(visibleA1));
            Assert.Equal(new IndexPath(0), tree.FindModelIndex(new EqualNode("Dup")));
        }

        private sealed record EqualRecord(string Name);

        private sealed class EqualNode : IEquatable<EqualNode>
        {
            public EqualNode(string name) => Name = name;
            public string Name { get; }
            public ResettableCollection<EqualNode> Children { get; } = new();
            public bool Equals(EqualNode? other) => other is not null && Name == other.Name;
            public override bool Equals(object? obj) => Equals(obj as EqualNode);
            public override int GetHashCode() => Name.GetHashCode();
        }

        private sealed class TrackingNode
        {
            public TrackingNode(string name, TrackingResettableCollection<TrackingNode>? children = null)
            {
                Name = name;
                Children = children ?? new TrackingResettableCollection<TrackingNode>();
            }

            public string Name { get; }
            public TrackingResettableCollection<TrackingNode> Children { get; }
        }

        private sealed class TrackingResettableCollection<T> : ObservableCollection<T>
        {
            public int SubscriberCount { get; private set; }

            public override event NotifyCollectionChangedEventHandler? CollectionChanged
            {
                add { ++SubscriberCount; base.CollectionChanged += value; }
                remove { --SubscriberCount; base.CollectionChanged -= value; }
            }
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
