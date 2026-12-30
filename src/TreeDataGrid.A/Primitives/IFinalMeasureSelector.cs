using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Primitives
{
    internal interface IFinalMeasureSelector
    {
        bool NeedsFinalMeasure(Control element, int index);
    }
}
