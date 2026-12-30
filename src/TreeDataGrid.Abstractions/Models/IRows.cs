using System.Collections.Generic;
using System.Collections.Specialized;
namespace TreeDataGrid.Abstractions.Models
{
    public interface IRows : IReadOnlyList<IRow>, INotifyCollectionChanged
    {
        int ModelIndexToRowIndex(IndexPath modelIndex);
        IndexPath RowIndexToModelIndex(int rowIndex);

        int FindRowIndex(object? model)
        {
            if (model is null)
                return -1;

            for (var i = 0; i < Count; ++i)
            {
                if (ReferenceEquals(this[i].Model, model))
                    return i;
            }

            for (var i = 0; i < Count; ++i)
            {
                if (Equals(this[i].Model, model))
                    return i;
            }

            return -1;
        }
    }
}
