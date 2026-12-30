using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>
    /// Represents a row which can be indented to represent nested data.
    /// </summary>
    public interface IIndentedRow : IRow, global::TreeDataGridCore.Models.IIndentedRow
    {
        /// <summary>
        /// Gets the row indent level.
        /// </summary>
        new int Indent { get; }
    }
}
