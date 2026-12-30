using System;
using System.ComponentModel;
using TreeDataGrid.Abstractions.Models;

namespace TreeDataGrid.Abstractions
{
    /// <summary>
    /// Describes a single sort key (by column reference or property path) and direction.
    /// </summary>
    public readonly struct SortDescription : IEquatable<SortDescription>
    {
        /// <summary>
        /// Initializes a new instance targeting a specific column.
        /// </summary>
        /// <param name="column">The column to sort by.</param>
        /// <param name="direction">The sort direction.</param>
        public SortDescription(IColumn column, ListSortDirection direction = ListSortDirection.Ascending)
        {
            Column = column ?? throw new ArgumentNullException(nameof(column));
            SortMemberPath = column.SortMemberPath;
            Direction = direction;
        }

        /// <summary>
        /// Initializes a new instance targeting a property path.
        /// </summary>
        /// <param name="sortMemberPath">The property path (dotted paths supported) to sort by.</param>
        /// <param name="direction">The sort direction.</param>
        public SortDescription(string sortMemberPath, ListSortDirection direction = ListSortDirection.Ascending)
        {
            if (string.IsNullOrWhiteSpace(sortMemberPath))
                throw new ArgumentException("SortMemberPath must not be empty.", nameof(sortMemberPath));

            Column = null;
            SortMemberPath = sortMemberPath.Trim();
            Direction = direction;
        }

        /// <summary>
        /// Gets the optional column targeted by this sort description.
        /// </summary>
        public IColumn? Column { get; }

        /// <summary>
        /// Gets the optional property path used for sorting.
        /// </summary>
        public string? SortMemberPath { get; }

        /// <summary>
        /// Gets the sort direction.
        /// </summary>
        public ListSortDirection Direction { get; }

        public bool Equals(SortDescription other) =>
            ReferenceEquals(Column, other.Column) &&
            string.Equals(SortMemberPath, other.SortMemberPath, StringComparison.Ordinal) &&
            Direction == other.Direction;

        public override bool Equals(object? obj) => obj is SortDescription other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Column, SortMemberPath, Direction);

        public static bool operator ==(SortDescription left, SortDescription right) => left.Equals(right);
        public static bool operator !=(SortDescription left, SortDescription right) => !left.Equals(right);
    }
}
