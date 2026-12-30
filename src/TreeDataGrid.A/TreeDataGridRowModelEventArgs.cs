using System;
using Avalonia;
using Avalonia.Controls;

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
