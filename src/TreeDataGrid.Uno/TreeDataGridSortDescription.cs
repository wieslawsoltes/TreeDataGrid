using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

namespace TreeDataGrid.Controls.Uno;

/// <summary>
/// Describes a sort criterion for declarative initial sorting or multi-column sorting on <see cref="TreeDataGrid"/>.
/// </summary>
public class TreeDataGridSortDescription
{
    private IColumn? _column;
    private string? _sortMemberPath;
    private object? _columnHeader;
    private int? _columnIndex;
    private ListSortDirection _direction = ListSortDirection.Ascending;

    internal event EventHandler? Changed;

    public TreeDataGridSortDescription()
    {
    }

    public TreeDataGridSortDescription(string sortMemberPath, ListSortDirection direction = ListSortDirection.Ascending)
    {
        if (string.IsNullOrWhiteSpace(sortMemberPath))
            throw new ArgumentException("SortMemberPath must not be empty.", nameof(sortMemberPath));

        _sortMemberPath = sortMemberPath.Trim();
        _direction = direction;
    }

    public TreeDataGridSortDescription(IColumn column, ListSortDirection direction = ListSortDirection.Ascending)
    {
        _column = column ?? throw new ArgumentNullException(nameof(column));
        _sortMemberPath = column.SortMemberPath;
        _direction = direction;
    }

    public IColumn? Column
    {
        get => _column;
        set
        {
            if (!ReferenceEquals(_column, value))
            {
                _column = value;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public string? SortMemberPath
    {
        get => _sortMemberPath;
        set
        {
            if (!string.Equals(_sortMemberPath, value, StringComparison.Ordinal))
            {
                _sortMemberPath = value;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public object? ColumnHeader
    {
        get => _columnHeader;
        set
        {
            if (!Equals(_columnHeader, value))
            {
                _columnHeader = value;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public int? ColumnIndex
    {
        get => _columnIndex;
        set
        {
            if (_columnIndex != value)
            {
                _columnIndex = value;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public ListSortDirection Direction
    {
        get => _direction;
        set
        {
            if (_direction != value)
            {
                _direction = value;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}

/// <summary>Collection of declarative sort descriptions on <see cref="TreeDataGrid"/>.</summary>
public sealed class TreeDataGridSortDescriptions : ObservableCollection<TreeDataGridSortDescription>
{
}
