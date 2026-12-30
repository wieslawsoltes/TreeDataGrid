using System.Collections.Generic;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Selection;

namespace TreeDataGrid.Controls.A.Selection
{
    public interface ITreeDataGridColumnSelectionModel : ISelectionModel
    {
        new IReadOnlyList<IColumn?> SelectedItems { get; }
        new IColumn? SelectedItem { get; set; }
    }
}
