using System.ComponentModel;

using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Styling;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>
    /// Represents a column in an <see cref="ITreeDataGridSource"/>.
    /// </summary>
    public interface IColumn : INotifyPropertyChanged
    {
        /// <summary>
        /// Gets the actual width of the column after measurement.
        /// </summary>
        /// <returns>
        /// The width of the column in pixels, or NaN if the column has not yet been laid out.
        /// </returns>
        double ActualWidth { get; }

        /// <summary>
        /// Gets a value indicating whether the user can resize the column.
        /// </summary>
        bool? CanUserResize { get; }

        /// <summary>
        /// Gets the column header.
        /// </summary>
        object? Header { get; }

        /// <summary>
        /// Gets the width of the column.
        /// </summary>
        /// <remarks>
        /// To set the column width use <see cref="IColumns.SetColumnWidth(int, GridLength)"/>.
        /// </remarks>
        GridLength Width { get; }

        /// <summary>
        /// Gets or sets the sort direction indicator that will be displayed on the column.
        /// </summary>
        /// <remarks>
        /// Note that changing this property does not change the sorting of the data, it is only 
        /// used to display a sort direction indicator. To sort data according to a column use
        /// <see cref="ITreeDataGridSource.SortBy(IColumn, ListSortDirection)"/>.
        /// </remarks>
        ListSortDirection? SortDirection { get; set; }

        /// <summary>
        /// Gets or sets a user-defined object attached to the column.
        /// </summary>
        object? Tag { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the column is visible.
        /// </summary>
        bool IsVisible { get => true; set { } }

        /// <summary>
        /// Gets the optional template used to render the column header content.
        /// </summary>
        IDataTemplate? HeaderTemplate => null;

        /// <summary>
        /// Gets the optional UI automation identifier forwarded to the column header.
        /// </summary>
        string? AutomationId => null;

        /// <summary>
        /// Gets the optional whitespace-separated style classes applied to cells in this column.
        /// </summary>
        string? CellClasses => null;

        /// <summary>
        /// Gets the optional control theme applied to cells in this column.
        /// </summary>
        ControlTheme? CellTheme => null;

        /// <summary>
        /// Gets the optional property path used for sorting when no explicit comparison delegate is supplied.
        /// </summary>
        string? SortMemberPath => null;

        /// <summary>
        /// Gets a value indicating whether clicking the column header cycles through Ascending, Descending, and Unsorted.
        /// </summary>
        bool AllowTriStateSorting => false;

        /// <summary>
        /// Gets a value indicating whether the user can sort this column.
        /// </summary>
        bool CanUserSort => true;
    }
}
