using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>
    /// Represents a row in an <see cref="ITreeDataGridSource"/>.
    /// </summary>
    public interface IRow : global::TreeDataGrid.Abstractions.Models.IRow
    {
        /// <summary>
        /// Gets the row header.
        /// </summary>
        new object? Header { get; }

        /// <summary>
        /// Gets the height of the row.
        /// </summary>
        new GridLength Height { get; set; }

        /// <summary>
        /// Gets the row model.
        /// </summary>
        new object? Model { get; }

        object? global::TreeDataGrid.Abstractions.Models.IRow.Header => Header;
        object? global::TreeDataGrid.Abstractions.Models.IRow.Model => Model;
        global::TreeDataGrid.Abstractions.GridLength global::TreeDataGrid.Abstractions.Models.IRow.Height
        {
            get => new(Height.Value, (global::TreeDataGrid.Abstractions.GridUnitType)Height.GridUnitType);
            set => Height = new(value.Value, (GridUnitType)value.GridUnitType);
        }
    }
}
