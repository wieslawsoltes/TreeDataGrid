// Adapted from Avalonia 12.0.0 (MIT). Copyright (c) AvaloniaUI OÜ. All Rights Reserved.
// See THIRD-PARTY-NOTICES.md.
using TreeDataGrid.Abstractions.Selection;
using System.Collections.Generic;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

namespace TreeDataGrid.Controls.Uno.Selection
{
    public interface ITreeDataGridColumnSelectionModel : ISelectionModel
    {
        new IReadOnlyList<IColumn?> SelectedItems { get; }
        new IColumn? SelectedItem { get; set; }
    }
}
