using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Selection;

namespace TreeDataGrid.Controls.A.Selection
{
    public class TreeSelectionModelSourceResetEventArgs : EventArgs
    {
        public TreeSelectionModelSourceResetEventArgs(IndexPath parentIndex)
        {
            ParentIndex = parentIndex;
        }

        public IndexPath ParentIndex { get; }
    }
}
