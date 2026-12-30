using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>An expander cell bound directly to a framework-neutral row.</summary>
    public interface IExpanderCellPresentation : ICell, IExpander
    {
        object? Content { get; }
        global::TreeDataGrid.Abstractions.Models.IRow Row { get; }
    }
}
