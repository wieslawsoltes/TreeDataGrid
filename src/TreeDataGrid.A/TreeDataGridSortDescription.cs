using System;
using System.ComponentModel;
using Avalonia;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;

namespace TreeDataGrid.Controls.A
{
    /// <summary>
    /// Describes a sort criterion for declarative initial sorting or multi-column sorting on <see cref="TreeDataGrid"/>.
    /// </summary>
    public class TreeDataGridSortDescription : AvaloniaObject
    {
        public static readonly StyledProperty<string?> SortMemberPathProperty =
            AvaloniaProperty.Register<TreeDataGridSortDescription, string?>(nameof(SortMemberPath));

        public static readonly StyledProperty<object?> ColumnHeaderProperty =
            AvaloniaProperty.Register<TreeDataGridSortDescription, object?>(nameof(ColumnHeader));

        public static readonly StyledProperty<int?> ColumnIndexProperty =
            AvaloniaProperty.Register<TreeDataGridSortDescription, int?>(nameof(ColumnIndex));

        public static readonly StyledProperty<ListSortDirection> DirectionProperty =
            AvaloniaProperty.Register<TreeDataGridSortDescription, ListSortDirection>(
                nameof(Direction),
                ListSortDirection.Ascending);

        /// <summary>
        /// Initializes an empty <see cref="TreeDataGridSortDescription"/> for XAML declaration.
        /// </summary>
        public TreeDataGridSortDescription()
        {
        }

        /// <summary>
        /// Initializes a <see cref="TreeDataGridSortDescription"/> for a property path.
        /// </summary>
        /// <param name="sortMemberPath">The property path (dotted paths supported) to sort by.</param>
        /// <param name="direction">The sort direction.</param>
        public TreeDataGridSortDescription(string sortMemberPath, ListSortDirection direction = ListSortDirection.Ascending)
        {
            if (string.IsNullOrWhiteSpace(sortMemberPath))
                throw new ArgumentException("SortMemberPath must not be empty.", nameof(sortMemberPath));

            SortMemberPath = sortMemberPath.Trim();
            Direction = direction;
        }

        /// <summary>
        /// Initializes a <see cref="TreeDataGridSortDescription"/> targeting a specific column.
        /// </summary>
        /// <param name="column">The column to sort by.</param>
        /// <param name="direction">The sort direction.</param>
        public TreeDataGridSortDescription(IColumn column, ListSortDirection direction = ListSortDirection.Ascending)
        {
            Column = column ?? throw new ArgumentNullException(nameof(column));
            SortMemberPath = column.SortMemberPath;
            Direction = direction;
        }

        private IColumn? _column;
        internal event EventHandler? ColumnChanged;

        /// <summary>
        /// Gets or sets the optional explicit column instance to sort by.
        /// </summary>
        public IColumn? Column
        {
            get => _column;
            set
            {
                if (!ReferenceEquals(_column, value))
                {
                    _column = value;
                    ColumnChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        /// <summary>
        /// Gets or sets the property path used to resolve and sort column values.
        /// </summary>
        public string? SortMemberPath
        {
            get => GetValue(SortMemberPathProperty);
            set => SetValue(SortMemberPathProperty, value);
        }

        /// <summary>
        /// Gets or sets the optional column header used to match a column.
        /// </summary>
        public object? ColumnHeader
        {
            get => GetValue(ColumnHeaderProperty);
            set => SetValue(ColumnHeaderProperty, value);
        }

        /// <summary>
        /// Gets or sets the optional zero-based column index used to match a column.
        /// </summary>
        public int? ColumnIndex
        {
            get => GetValue(ColumnIndexProperty);
            set => SetValue(ColumnIndexProperty, value);
        }

        /// <summary>
        /// Gets or sets the sort direction.
        /// </summary>
        public ListSortDirection Direction
        {
            get => GetValue(DirectionProperty);
            set => SetValue(DirectionProperty, value);
        }
    }
}
