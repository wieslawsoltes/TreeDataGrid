using System;
using Avalonia.Input;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>
    /// Holds information about an automatic row drag/drop operation carried out
    /// by <see cref="global::TreeDataGrid.Controls.A.TreeDataGrid.AutoDragDropRows"/>.
    /// </summary>
    public class DragInfo
    {
        /// <summary>
        /// Defines the data format that carries the drag token in an <see cref="IDataTransfer"/>.
        /// </summary>
        public static readonly DataFormat<string> DataFormat =
            Avalonia.Input.DataFormat.CreateStringApplicationFormat("TreeDataGridDragInfo");

        /// <summary>
        /// Initializes a new instance of the <see cref="DragInfo"/> class.
        /// </summary>
        /// <param name="source">The source of the drag operation/</param>
        /// <param name="indexes">The indexes being dragged.</param>
        public DragInfo(ITreeDataGridSource source, IEnumerable<IndexPath> indexes)
        { _source = source; SourceIdentity = source; Indexes = indexes; }

        internal DragInfo(global::TreeDataGrid.Controls.A.Presentation.TreeDataGridPresentation presentation, IEnumerable<IndexPath> indexes)
        {
            SourceIdentity = presentation.SourceIdentity;
            _source = SourceIdentity as ITreeDataGridSource;
            Model = SourceIdentity as global::TreeDataGrid.Abstractions.ITreeDataGridSource;
            Indexes = indexes;
        }

        /// <summary>The legacy source, when the drag originated from the compatibility API.</summary>
        private readonly ITreeDataGridSource? _source;
        public ITreeDataGridSource Source => _source ?? throw new InvalidOperationException("This drag originates from the Core API. Use Model to access its source.");
        /// <summary>The Core source, when the drag originated from the primary API.</summary>
        public global::TreeDataGrid.Abstractions.ITreeDataGridSource? Model { get; }
        internal object SourceIdentity { get; }

        /// <summary>
        /// Gets or sets the model indexes of the rows being dragged.
        /// </summary>
        public IEnumerable<IndexPath> Indexes { get; }
    }
}
