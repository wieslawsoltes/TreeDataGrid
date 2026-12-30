using Avalonia.Controls.Primitives;
using TreeDataGrid.Controls.A.Primitives;
using Avalonia;
using Avalonia.Controls;
using TreeDataGrid.Controls.A;

namespace TreeDataGrid.A.Tests
{
    internal class TestElementFactory : TreeDataGridElementFactory
    {
        protected override Control CreateElement(object? data)
        {
            return data switch
            {
                LayoutTestCell => new LayoutTestCellControl(),
                _ => base.CreateElement(data),
            };
        }

        protected override string GetDataRecycleKey(object? data)
        {
            return data switch
            {
                LayoutTestCell _ => typeof(LayoutTestCellControl).FullName!,
                _ => base.GetDataRecycleKey(data),
            };
        }
    }
}
