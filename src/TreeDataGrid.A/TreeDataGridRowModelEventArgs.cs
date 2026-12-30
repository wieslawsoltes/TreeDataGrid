using System;

namespace TreeDataGrid.Controls.A
{
    public class TreeDataGridRowModelEventArgs : EventArgs
    {
        public TreeDataGridRowModelEventArgs(TreeDataGridRowModel row)
        {
            Row = row;
        }

        public TreeDataGridRowModel Row { get; }
    }
}
