using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Avalonia.Controls.Selection;
using TreeDataGrid.Controls.A.Selection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace TreeDataGrid.Controls.A.Primitives
{
    internal interface ITreeDataGridCell
    {
        int ColumnIndex { get; }

        void Realize(
            TreeDataGridElementFactory factory,
            ITreeDataGridSelectionInteraction? selection,
            ICell model,
            int columnIndex,
            int rowIndex);

        void Unrealize();
    }
}
