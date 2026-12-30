using System;

namespace TreeDataGrid.Controls.A
{
    [Flags]
    public enum TreeDataGridSelectionMode
    {
        Row = 0x01,
        Cell = 0x02,
        Multiple = 0x04,
    }
}
