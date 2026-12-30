using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Abstractions.Selection;
using Xunit;

namespace TreeDataGrid.Abstractions.Tests;

public class SelectionNodeSwitchRegressionTests
{
    [Fact]
    public void Reentrant_SelectionChanged_Child_To_Parent_Switch_Does_Not_Throw_In_Untyped_Subscriber()
    {
        var items = CreateTree();
        var source = new HierarchicalTreeDataGridSource<TreeNode>(items)
        {
            Columns =
            {
                new HierarchicalExpanderColumn<TreeNode>(
                    new TextColumn<TreeNode, string>("Name", x => x.Name),
                    x => x.Children),
            },
        };
        var selection = source.RowSelection!;
        selection.SingleSelect = true;

        var untypedSnapshots = new List<(object?[] Deselected, object?[] Selected)>();
        ((ITreeSelectionModel)selection).SelectionChanged += (_, e) =>
        {
            untypedSnapshots.Add((e.DeselectedItems.ToArray(), e.SelectedItems.ToArray()));
        };

        void OnSelectionChanged(object? sender, TreeSelectionModelSelectionChangedEventArgs<TreeNode> e)
        {
            var lastItem = e.DeselectedItems.FirstOrDefault();
            var currentItem = e.SelectedItems.FirstOrDefault();
            var sel = e.SelectedIndexes[0];

            if (lastItem is not null)
            {
                selection.SelectionChanged -= OnSelectionChanged;
                selection.Select(e.DeselectedIndexes[0]);
                selection.SelectionChanged += OnSelectionChanged;
            }

            if (currentItem is null)
                return;

            if (lastItem is not null)
            {
                selection.SelectionChanged -= OnSelectionChanged;
                selection.Select(sel);
                selection.SelectionChanged += OnSelectionChanged;
            }
        }

        selection.SelectionChanged += OnSelectionChanged;

        // Parent -> Child -> Child -> Parent -> Grandchild -> Parent
        selection.SelectedIndex = new IndexPath(0);
        selection.SelectedIndex = new IndexPath(0, 0);
        selection.SelectedIndex = new IndexPath(0, 1);
        selection.SelectedIndex = new IndexPath(0);
        selection.SelectedIndex = new IndexPath(0, 0, 0);
        selection.SelectedIndex = new IndexPath(0);

        Assert.Equal(new IndexPath(0), selection.SelectedIndex);
        Assert.Same(items[0], selection.SelectedItem);
        Assert.Contains(untypedSnapshots, s =>
            s.Deselected.Length == 1 && ReferenceEquals(s.Deselected[0], items[0].Children[1]) &&
            s.Selected.Length == 1 && ReferenceEquals(s.Selected[0], items[0]));
        Assert.Contains(untypedSnapshots, s =>
            s.Deselected.Length == 1 && ReferenceEquals(s.Deselected[0], items[0].Children[0].Children[0]) &&
            s.Selected.Length == 1 && ReferenceEquals(s.Selected[0], items[0]));
    }

    [Fact]
    public void DeselectedItems_Remains_Readable_After_Child_To_Parent_Switch_Completes()
    {
        var items = CreateTree();
        var source = new HierarchicalTreeDataGridSource<TreeNode>(items)
        {
            Columns =
            {
                new HierarchicalExpanderColumn<TreeNode>(
                    new TextColumn<TreeNode, string>("Name", x => x.Name),
                    x => x.Children),
            },
        };
        var selection = source.RowSelection!;
        selection.SingleSelect = true;

        TreeSelectionModelSelectionChangedEventArgs<TreeNode>? captured = null;
        selection.SelectionChanged += (_, e) => captured = e;

        selection.SelectedIndex = new IndexPath(0, 0, 0);
        selection.SelectedIndex = new IndexPath(0);

        Assert.NotNull(captured);
        // After CommitOperation has finished and pruned empty child nodes, reading DeselectedItems
        // (e.g. after an await in an async handler) must still resolve the deselected node.
        var deselected = Assert.Single(captured!.DeselectedItems);
        Assert.Same(items[0].Children[0].Children[0], deselected);
        var selected = Assert.Single(captured.SelectedItems);
        Assert.Same(items[0], selected);
    }

    private static ObservableCollection<TreeNode> CreateTree()
    {
        return new ObservableCollection<TreeNode>
        {
            new("Parent 0",
                new TreeNode("Child 0.0", new TreeNode("Grandchild 0.0.0")),
                new TreeNode("Child 0.1")),
            new("Parent 1",
                new TreeNode("Child 1.0")),
        };
    }

    private sealed class TreeNode
    {
        public TreeNode(string name, params TreeNode[] children)
        {
            Name = name;
            Children = new ObservableCollection<TreeNode>(children);
        }

        public string Name { get; }
        public ObservableCollection<TreeNode> Children { get; }
    }
}
