using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace TreeDataGrid.Controls.A.Primitives
{
    internal interface INaturalWidthMeasureCache
    {
        Size? NaturalDesiredSize { get; set; }
    }
}
