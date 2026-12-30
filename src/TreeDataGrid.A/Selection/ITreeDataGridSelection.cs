using System.Collections;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Selection;

namespace TreeDataGrid.Controls.A.Selection
{
    public interface ITreeDataGridSelection
    {
        IEnumerable? Source { get; set; }
    }
}
