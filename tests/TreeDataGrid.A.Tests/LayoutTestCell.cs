using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Avalonia;
using Avalonia.Controls;
using TreeDataGrid.Controls.A;

namespace TreeDataGrid.A.Tests
{
    internal class LayoutTestCell : TextCell<string>
    {
        public LayoutTestCell(string value)
            : base(value)
        {
        }
    }
}
