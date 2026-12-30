using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>
    /// Represents a collection of rows in an <see cref="ITreeDataGridSource"/>.
    /// </summary>
    /// <remarks>
    /// Note that items retrieved from an <see cref="IRows"/> collection may be reused, so the
    /// <see cref="IRow"/> should be treated as valid only until the next item is retrieved from
    /// the collection.
    /// </remarks>
    public interface IRows : IReadOnlyList<IRow>, ITreeDataGridRows
    {
        new IRow this[int index] => ((IReadOnlyList<IRow>)this)[index];
        new int Count => ((IReadOnlyCollection<IRow>)this).Count;
        new IEnumerator<IRow> GetEnumerator() => ((IEnumerable<IRow>)this).GetEnumerator();
        global::TreeDataGrid.Abstractions.Models.IRow IReadOnlyList<global::TreeDataGrid.Abstractions.Models.IRow>.this[int index] => this[index];
        int IReadOnlyCollection<global::TreeDataGrid.Abstractions.Models.IRow>.Count => Count;
        IEnumerator<global::TreeDataGrid.Abstractions.Models.IRow> IEnumerable<global::TreeDataGrid.Abstractions.Models.IRow>.GetEnumerator() => GetEnumerator();
    }

    internal interface IReusableCellRows
    {
        bool TryReuseCell(IColumn column, ICell cell, int rowIndex);
    }

    internal interface IReusableCellColumn<TModel>
    {
        bool TryReuseCell(ICell cell, IRow<TModel> row);
    }
}
