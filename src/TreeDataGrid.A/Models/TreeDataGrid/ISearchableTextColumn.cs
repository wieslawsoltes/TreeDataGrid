using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    public interface ITextSearchableColumn<TModel>
    {
        public bool IsTextSearchEnabled { get; }
        internal string? SelectValue(TModel model);
    }
}
