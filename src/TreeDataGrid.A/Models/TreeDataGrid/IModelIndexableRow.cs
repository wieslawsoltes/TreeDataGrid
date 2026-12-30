using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>
    /// Represents a row from an integer indexed data source.
    /// </summary>
    public interface IModelIndexableRow : IRow, global::TreeDataGrid.Abstractions.Models.IModelIndexableRow
    {
        /// <summary>
        /// Gets the index of the model in its parent data source.
        /// </summary>
        new int ModelIndex { get; }

        /// <summary>
        /// Gets the index of the model from the root data source.
        /// </summary>
        new IndexPath ModelIndexPath { get; }
        global::TreeDataGrid.Abstractions.IndexPath global::TreeDataGrid.Abstractions.Models.IModelIndexableRow.ModelIndexPath => ModelIndexPath.ToCoreIndexPath();
    }
}
