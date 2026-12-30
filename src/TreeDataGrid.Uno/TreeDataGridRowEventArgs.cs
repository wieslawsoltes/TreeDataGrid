using TreeDataGrid.Controls.Uno.Primitives;

namespace TreeDataGrid.Controls.Uno;

public class TreeDataGridRowEventArgs(TreeDataGridRow row, int rowIndex)
{
    public TreeDataGridRow Row { get; } = row;
    public int RowIndex { get; } = rowIndex;
}
