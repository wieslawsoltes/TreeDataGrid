using System.Collections.Generic;
using System.Collections.Specialized;
namespace TreeDataGrid.Abstractions.Models
{
    public interface IRows : IReadOnlyList<IRow>, INotifyCollectionChanged
    {
        int ModelIndexToRowIndex(IndexPath modelIndex);
        IndexPath RowIndexToModelIndex(int rowIndex);
    }
}
