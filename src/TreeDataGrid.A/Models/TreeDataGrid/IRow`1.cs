using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>
    /// Represents a row in an <see cref="ITreeDataGridSource"/>.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    public interface IRow<TModel> : IRow, global::TreeDataGrid.Abstractions.Models.IRow<TModel>
    {
        /// <summary>
        /// Gets the row model.
        /// </summary>
        new TModel Model { get; }

        /// <summary>
        /// Gets the untyped row model.
        /// </summary>
        object? IRow.Model => Model;
        object? global::TreeDataGrid.Abstractions.Models.IRow.Model => Model;
        TModel global::TreeDataGrid.Abstractions.Models.IRow<TModel>.Model => Model;

        /// <summary>
        /// Updates the model index due to a change in the data source.
        /// </summary>
        /// <param name="delta">The index delta.</param>
        new void UpdateModelIndex(int delta);
    }
}
