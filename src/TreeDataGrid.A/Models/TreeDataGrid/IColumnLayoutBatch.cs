using Avalonia;
using Avalonia.Controls;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal interface IColumnLayoutBatch
    {
        bool IsActualWidthCommitDeferred { get; }

        void BeginActualWidthBatch();

        bool EndActualWidthBatch();

        void RequestFinalMeasure();
    }
}
