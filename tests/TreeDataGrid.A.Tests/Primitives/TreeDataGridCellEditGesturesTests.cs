using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests.Primitives;

public class TreeDataGridCellEditGesturesTests
{
    [AvaloniaTheory]
    [InlineData(Key.Enter)]
    [InlineData(Key.Space)]
    public void Default_EditGestures_Do_Not_Begin_Edit_On_Enter_Or_Space(Key key)
    {
        var (window, _, cell) = CreateGrid(BeginEditGestures.Default);
        try
        {
            var args = RaiseKeyDown(cell, key);

            Assert.False(cell.IsEditing);
            Assert.False(args.Handled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Enter_Gesture_Begins_Edit_Suppresses_RowActivation_And_Commits_On_Second_Enter()
    {
        var (window, grid, cell) = CreateGrid(BeginEditGestures.Enter);
        var activatedCount = 0;
        grid.RowActivationGestures = TreeDataGridRowActivationGestures.Enter;
        grid.RowActivated += (_, _) => ++activatedCount;

        try
        {
            var enterToEdit = RaiseKeyDown(cell, Key.Enter);
            Assert.True(cell.IsEditing);
            Assert.True(enterToEdit.Handled);
            Assert.Equal(0, activatedCount);

            var enterToCommit = RaiseKeyDown(cell, Key.Enter);
            Assert.False(cell.IsEditing);
            Assert.True(enterToCommit.Handled);
            Assert.Equal(0, activatedCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Space_Gesture_Begins_Edit_And_Leaves_Space_Unhandled_While_Editing()
    {
        var (window, _, cell) = CreateGrid(BeginEditGestures.Space);
        try
        {
            var spaceToEdit = RaiseKeyDown(cell, Key.Space);
            Assert.True(cell.IsEditing);
            Assert.True(spaceToEdit.Handled);

            var spaceWhileEditing = RaiseKeyDown(cell, Key.Space);
            Assert.True(cell.IsEditing);
            Assert.False(spaceWhileEditing.Handled);

            var escape = RaiseKeyDown(cell, Key.Escape);
            Assert.False(cell.IsEditing);
            Assert.True(escape.Handled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(Key.Enter, BeginEditGestures.Enter)]
    [InlineData(Key.Space, BeginEditGestures.Space)]
    public void Enter_And_Space_Respect_WhenSelected_Flag(Key key, BeginEditGestures gesture)
    {
        var (window, grid, cell) = CreateGrid(gesture | BeginEditGestures.WhenSelected);
        try
        {
            grid.RowSelection!.Clear();
            window.UpdateLayout();

            var beforeSelect = RaiseKeyDown(cell, key);
            Assert.False(cell.IsEditing);
            Assert.False(beforeSelect.Handled);

            grid.RowSelection.Select(0);
            window.UpdateLayout();

            var afterSelect = RaiseKeyDown(cell, key);
            Assert.True(cell.IsEditing);
            Assert.True(afterSelect.Handled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(Key.Enter, KeyModifiers.Control, BeginEditGestures.Enter)]
    [InlineData(Key.Enter, KeyModifiers.Shift, BeginEditGestures.Enter)]
    [InlineData(Key.Enter, KeyModifiers.Alt, BeginEditGestures.Enter)]
    [InlineData(Key.Space, KeyModifiers.Control, BeginEditGestures.Space)]
    [InlineData(Key.Space, KeyModifiers.Shift, BeginEditGestures.Space)]
    [InlineData(Key.F2, KeyModifiers.Control, BeginEditGestures.F2)]
    public void Modified_Key_Chords_Do_Not_Begin_Edit(Key key, KeyModifiers modifiers, BeginEditGestures gesture)
    {
        var (window, _, cell) = CreateGrid(gesture);
        try
        {
            var args = RaiseKeyDown(cell, key, modifiers);
            Assert.False(cell.IsEditing);
            Assert.False(args.Handled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ReadOnly_Cell_Does_Not_Begin_Edit_On_Enter_And_Still_Allows_RowActivation()
    {
        var (window, grid, cell) = CreateGrid(BeginEditGestures.Enter | BeginEditGestures.Space, editable: false);
        var activatedCount = 0;
        grid.RowActivationGestures = TreeDataGridRowActivationGestures.Enter;
        grid.RowActivated += (_, _) => ++activatedCount;

        try
        {
            var spaceArgs = RaiseKeyDown(cell, Key.Space);
            Assert.False(cell.IsEditing);
            Assert.False(spaceArgs.Handled);

            var enterArgs = RaiseKeyDown(cell, Key.Enter);
            Assert.False(cell.IsEditing);
            Assert.True(enterArgs.Handled);
            Assert.Equal(1, activatedCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Declarative_TextColumn_Supports_Enter_And_Space_EditGestures()
    {
        var items = new List<EditableItem> { new("Alpha") };
        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            ItemsSource = items,
        };
        grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
        {
            Header = "Name",
            Binding = new Binding(nameof(EditableItem.Name)),
            BeginEditGestures = BeginEditGestures.Enter | BeginEditGestures.Space,
            IsReadOnly = false,
            Width = new GridLength(160),
        });

        var window = CreateWindow(grid);
        try
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            var cell = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 0));
            var args = RaiseKeyDown(cell, Key.Space);
            Assert.True(cell.IsEditing);
            Assert.True(args.Handled);
        }
        finally
        {
            window.Close();
        }
    }

    private static TestWindow CreateWindow(TreeDataGridControl grid)
    {
        return new TestWindow(grid, new Size(320, 160))
        {
            Styles =
            {
                TestTemplates.TreeDataGridRowStyle,
                new Style(x => x.OfType<TreeDataGridRow>())
                {
                    Setters = { new Setter(Layoutable.HeightProperty, 24.0) },
                },
            },
        };
    }

    private static KeyEventArgs RaiseKeyDown(Control target, Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        var args = new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            KeyModifiers = modifiers,
            Source = target,
        };
        target.RaiseEvent(args);
        return args;
    }

    private static (Window Window, TreeDataGridControl Grid, TreeDataGridTextCell Cell) CreateGrid(
        BeginEditGestures gestures,
        bool editable = true)
    {
        var items = new List<EditableItem> { new("Alpha"), new("Beta") };
        var source = new FlatTreeDataGridSource<EditableItem>(items);

        if (editable)
        {
            source.Columns.Add(new TextColumn<EditableItem, string>(
                "Name",
                x => x.Name,
                (x, v) => x.Name = v ?? string.Empty,
                new GridLength(160),
                new TextColumnOptions<EditableItem>
                {
                    BeginEditGestures = gestures,
                }));
        }
        else
        {
            source.Columns.Add(new TextColumn<EditableItem, string>(
                "Name",
                x => x.Name,
                new GridLength(160),
                new TextColumnOptions<EditableItem>
                {
                    BeginEditGestures = gestures,
                }));
        }

        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            Source = source,
        };
        var window = CreateWindow(grid);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        var cell = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 0));
        return (window, grid, cell);
    }

    private sealed class EditableItem
    {
        public EditableItem(string name) => Name = name;
        public string Name { get; set; }
    }
}
