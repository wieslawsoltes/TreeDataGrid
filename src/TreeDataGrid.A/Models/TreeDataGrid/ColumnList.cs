using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    /// <summary>Legacy typed columns, sharing the native layout implementation.</summary>
    public class ColumnList<TModel> : ColumnListBase<IColumn<TModel>> { }
}
