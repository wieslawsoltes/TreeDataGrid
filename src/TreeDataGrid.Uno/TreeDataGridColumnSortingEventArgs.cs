using System;
using System.ComponentModel;
using Windows.System;
using IColumn = TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumn;

namespace TreeDataGrid.Controls.Uno;

/// <summary>
/// Provides data for the <see cref="TreeDataGrid.ColumnSorting"/> event and sort commands.
/// </summary>
public class TreeDataGridColumnSortingEventArgs : EventArgs
{
    public TreeDataGridColumnSortingEventArgs(
        IColumn column,
        int columnIndex,
        string? sortMemberPath,
        ListSortDirection? currentDirection,
        ListSortDirection? requestedDirection,
        VirtualKeyModifiers keyModifiers)
    {
        Column = column ?? throw new ArgumentNullException(nameof(column));
        ColumnIndex = columnIndex;
        SortMemberPath = sortMemberPath;
        CurrentDirection = currentDirection;
        RequestedDirection = requestedDirection;
        KeyModifiers = keyModifiers;
    }

    public IColumn Column { get; }
    public int ColumnIndex { get; }
    public string? SortMemberPath { get; }
    public ListSortDirection? CurrentDirection { get; }
    public ListSortDirection? RequestedDirection { get; set; }
    public bool IsResetRequested => RequestedDirection is null;
    public VirtualKeyModifiers KeyModifiers { get; }
    public bool Cancel { get; set; }
    public bool Handled { get; set; }
}
