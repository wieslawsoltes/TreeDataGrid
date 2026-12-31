using System;

namespace TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

[Flags]
public enum BeginEditGestures
{
    None = 0,
    F2 = 0x01,
    Tap = 0x02,
    DoubleTap = 0x04,
    Enter = 0x08,
    Space = 0x10,
    WhenSelected = 0x1000,
    Default = F2 | DoubleTap,
}
