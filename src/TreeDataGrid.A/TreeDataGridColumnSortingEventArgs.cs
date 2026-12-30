using System;
using System.ComponentModel;
using Avalonia.Input;
using Avalonia.Interactivity;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;

namespace TreeDataGrid.Controls.A
{
    /// <summary>
    /// Provides data for the <see cref="TreeDataGrid.ColumnSorting"/> routed event and sort commands.
    /// </summary>
    public class TreeDataGridColumnSortingEventArgs : RoutedEventArgs
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TreeDataGridColumnSortingEventArgs"/> class.
        /// </summary>
        public TreeDataGridColumnSortingEventArgs(
            RoutedEvent routedEvent,
            object? source,
            IColumn column,
            int columnIndex,
            string? sortMemberPath,
            ListSortDirection? currentDirection,
            ListSortDirection? requestedDirection,
            KeyModifiers keyModifiers)
            : base(routedEvent, source)
        {
            Column = column ?? throw new ArgumentNullException(nameof(column));
            ColumnIndex = columnIndex;
            SortMemberPath = sortMemberPath;
            CurrentDirection = currentDirection;
            RequestedDirection = requestedDirection;
            KeyModifiers = keyModifiers;
        }

        /// <summary>
        /// Gets the column whose header was activated.
        /// </summary>
        public IColumn Column { get; }

        /// <summary>
        /// Gets the visible column index.
        /// </summary>
        public int ColumnIndex { get; }

        /// <summary>
        /// Gets the optional property path configured or inferred for sorting this column.
        /// </summary>
        public string? SortMemberPath { get; }

        /// <summary>
        /// Gets the column's sort direction prior to this gesture.
        /// </summary>
        public ListSortDirection? CurrentDirection { get; }

        /// <summary>
        /// Gets or sets the requested sort direction. A <c>null</c> value requests clearing/resetting the sort.
        /// </summary>
        public ListSortDirection? RequestedDirection { get; set; }

        /// <summary>
        /// Gets a value indicating whether the gesture requests clearing/resetting sorting.
        /// </summary>
        public bool IsResetRequested => RequestedDirection is null;

        /// <summary>
        /// Gets the keyboard modifiers held when the header was clicked or activated.
        /// </summary>
        public KeyModifiers KeyModifiers { get; }

        /// <summary>
        /// Gets or sets a value indicating whether default built-in sorting should be canceled.
        /// Setting <see cref="RoutedEventArgs.Handled"/> to <c>true</c> also suppresses built-in sorting.
        /// </summary>
        public bool Cancel { get; set; }
    }
}
