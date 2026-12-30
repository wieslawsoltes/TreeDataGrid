using System.Collections;

namespace TreeDataGrid.Abstractions.Selection
{
    public interface ITreeDataGridSelection
    {
        IEnumerable? Source { get; set; }
    }
}
