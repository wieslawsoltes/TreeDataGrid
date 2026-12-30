using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Selection;

namespace TreeDataGrid.Controls.A.Selection
{
    internal interface ITreeDataGridSelectionFactory
    {
        ITreeDataGridSelection CreateRowSelectionModel();
        ITreeDataGridSelection CreateCellSelectionModel();
    }

    internal interface ITreeDataGridSingleSelectSupport
    {
        bool SingleSelect { get; set; }
    }
}
