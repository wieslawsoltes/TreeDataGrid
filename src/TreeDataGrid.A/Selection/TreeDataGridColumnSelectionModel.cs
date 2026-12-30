using Avalonia.Controls.Selection;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;

namespace TreeDataGrid.Controls.A.Selection
{
    public class TreeDataGridColumnSelectionModel : SelectionModel<IColumn>,
        ITreeDataGridColumnSelectionModel
    {
        public TreeDataGridColumnSelectionModel(IColumns columns)
            : base(columns)
        {
        }
    }
}
