using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia;
using Avalonia.Controls.Selection;

namespace TreeDataGrid.Controls.A.Selection
{
    public interface ITreeDataGridRowSelectionModel : ITreeSelectionModel, ITreeDataGridSelection
    {
    }

    public interface ITreeDataGridRowSelectionModel<T> : ITreeDataGridRowSelectionModel
    {
        new T? SelectedItem { get; }
        new IReadOnlyList<T?> SelectedItems { get; }
        new event EventHandler<TreeDataGridSelectionChangedEventArgs<T>>? SelectionChanged;
    }
}
