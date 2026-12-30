using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace TreeDataGrid.Controls.A.Primitives
{
    internal interface IFinalMeasureSelector
    {
        bool NeedsFinalMeasure(Control element, int index);
    }
}
