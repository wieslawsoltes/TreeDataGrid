using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using TreeDataGrid.Controls.A.Selection;
using Xunit;
using Core = global::TreeDataGrid.Abstractions;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests.Selection;

public class SelectionNodeSwitchRegressionTests
{
    [AvaloniaFact(Timeout = 10000)]
    public void LegacySource_Reentrant_SelectionChanged_Child_To_Parent_Switch_Does_Not_Throw()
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

        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            Source = source,
        };

        var window = CreateWindow(grid);
        try
        {
            source.ExpandAll();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            var untypedSnapshots = new List<(object?[] Deselected, object?[] Selected)>();
            ((ITreeSelectionModel)selection).SelectionChanged += (_, e) =>
            {
                untypedSnapshots.Add((e.DeselectedItems.ToArray(), e.SelectedItems.ToArray()));
            };

            void OnSelectionChanged(object? sender, TreeDataGridSelectionChangedEventArgs<TreeNode> e)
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

            // Exact Issue #23 reproduction sequence:
            // Parent -> Child -> Child -> Parent -> Grandchild -> Parent
            selection.SelectedIndex = new IndexPath(0);
            selection.SelectedIndex = new IndexPath(0, 0);
            selection.SelectedIndex = new IndexPath(0, 1);
            selection.SelectedIndex = new IndexPath(0);
            selection.SelectedIndex = new IndexPath(0, 0, 0);
            selection.SelectedIndex = new IndexPath(0);

            Assert.Equal(new IndexPath(0), selection.SelectedIndex);
            Assert.Same(items[0], selection.SelectedItem);
            Assert.Same(items[0], grid.SelectedItem);
            Assert.Contains(untypedSnapshots, s =>
                s.Deselected.Length == 1 && ReferenceEquals(s.Deselected[0], items[0].Children[1]) &&
                s.Selected.Length == 1 && ReferenceEquals(s.Selected[0], items[0]));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact(Timeout = 10000)]
    public void LegacySource_Reentrant_Cancelled_Switch_Parent_To_Child_Does_Not_Throw()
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

        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            Source = source,
        };

        var window = CreateWindow(grid);
        try
        {
            source.ExpandAll();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            void OnSelectionChanged(object? sender, TreeDataGridSelectionChangedEventArgs<TreeNode> e)
            {
                if (e.DeselectedIndexes.Count > 0)
                {
                    // Synchronously cancel switch by reverting back to the parent node.
                    selection.SelectionChanged -= OnSelectionChanged;
                    selection.Select(e.DeselectedIndexes[0]);
                    selection.SelectionChanged += OnSelectionChanged;
                }
            }

            selection.SelectedIndex = new IndexPath(0);
            selection.SelectionChanged += OnSelectionChanged;

            // Attempt Parent -> Child; handler immediately reverts back to Parent,
            // which used to prune the child node before untyped SelectionChanged ran Untype(SelectedItems).
            selection.SelectedIndex = new IndexPath(0, 0);

            Assert.Equal(new IndexPath(0), selection.SelectedIndex);
            Assert.Same(items[0], grid.SelectedItem);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact(Timeout = 10000)]
    public void CoreModel_Reentrant_SelectionChanged_Child_To_Parent_Switch_Does_Not_Throw()
    {
        var items = CreateTree();
        var model = new Core.HierarchicalTreeDataGridSource<TreeNode>(items)
        {
            Columns =
            {
                new Core.Models.HierarchicalExpanderColumn<TreeNode>(
                    new Core.Models.TextColumn<TreeNode, string>("Name", x => x.Name),
                    x => x.Children),
            },
        };
        var selection = model.RowSelection!;
        selection.SingleSelect = true;

        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            Model = model,
        };

        var window = CreateWindow(grid);
        try
        {
            model.ExpandAll();
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            void OnSelectionChanged(object? sender, Core.Selection.TreeSelectionModelSelectionChangedEventArgs<TreeNode> e)
            {
                var lastItem = e.DeselectedItems.FirstOrDefault();
                var sel = e.SelectedIndexes[0];

                if (lastItem is not null)
                {
                    selection.SelectionChanged -= OnSelectionChanged;
                    selection.Select(e.DeselectedIndexes[0]);
                    selection.SelectionChanged += OnSelectionChanged;

                    selection.SelectionChanged -= OnSelectionChanged;
                    selection.Select(sel);
                    selection.SelectionChanged += OnSelectionChanged;
                }
            }

            selection.SelectionChanged += OnSelectionChanged;

            selection.SelectedIndex = new Core.IndexPath(0);
            selection.SelectedIndex = new Core.IndexPath(0, 0);
            selection.SelectedIndex = new Core.IndexPath(0);

            Assert.Equal(new Core.IndexPath(0), selection.SelectedIndex);
            Assert.Same(items[0], grid.SelectedItem);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void LegacySource_DeselectedItems_Remains_Readable_After_Commit_Prunes_Empty_Node()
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

        TreeDataGridSelectionChangedEventArgs<TreeNode>? captured = null;
        selection.SelectionChanged += (_, e) => captured = e;

        selection.SelectedIndex = new IndexPath(0, 0, 0);
        selection.SelectedIndex = new IndexPath(0);

        Assert.NotNull(captured);
        var deselected = Assert.Single(captured!.DeselectedItems);
        Assert.Same(items[0].Children[0].Children[0], deselected);
        var selected = Assert.Single(captured.SelectedItems);
        Assert.Same(items[0], selected);
    }

    private static TestWindow CreateWindow(TreeDataGridControl grid)
    {
        return new TestWindow(grid, new Size(400, 240))
        {
            Styles =
            {
                TestTemplates.TreeDataGridExpanderCellStyle,
                TestTemplates.TreeDataGridRowStyle,
                new Style(x => x.OfType<TreeDataGridRow>())
                {
                    Setters = { new Setter(Layoutable.HeightProperty, 24.0) },
                },
            },
        };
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
