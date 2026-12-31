using System;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno.Primitives;

namespace TreeDataGrid.Controls.Uno;

/// <summary>
/// Specifies which user gestures trigger row activation on a <see cref="TreeDataGrid"/>.
/// </summary>
[Flags]
public enum TreeDataGridRowActivationGestures
{
    None = 0,
    Tap = 1,
    DoubleTap = 2,
    Enter = 4,
    KeyboardNavigation = 8,
    Default = DoubleTap | Enter,
}

/// <summary>
/// Identifies the user interaction that triggered <see cref="TreeDataGrid.RowActivated"/>.
/// </summary>
public enum TreeDataGridRowActivationTrigger
{
    Tap,
    DoubleTap,
    Enter,
    KeyboardNavigation,
    Programmatic,
}

/// <summary>
/// Provides data for the <see cref="TreeDataGrid.RowActivated"/> event.
/// </summary>
public class TreeDataGridRowActivatedEventArgs : EventArgs
{
    public TreeDataGridRowActivatedEventArgs(
        TreeDataGridRow? row,
        int rowIndex,
        IndexPath modelIndexPath,
        object? model,
        TreeDataGridRowActivationTrigger trigger)
    {
        Row = row;
        RowIndex = rowIndex;
        ModelIndexPath = modelIndexPath;
        Model = model;
        Trigger = trigger;
    }

    public TreeDataGridRow? Row { get; }
    public int RowIndex { get; }
    public IndexPath ModelIndexPath { get; }
    public object? Model { get; }
    public TreeDataGridRowActivationTrigger Trigger { get; }
    public bool Handled { get; set; }
}
