using System;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using Avalonia.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Selection;

namespace TreeDataGrid.Controls.A.Selection
{
    /// <summary>
    /// Defines the interaction between a <see cref="TreeDataGrid"/> and an
    /// <see cref="ITreeDataGridSelection"/> model.
    /// </summary>
    public interface ITreeDataGridSelectionInteraction
    {
        public event EventHandler? SelectionChanged;

        bool IsCellSelected(int columnIndex, int rowIndex) => false;
        bool IsRowSelected(IRow rowModel) => false;
        bool IsRowSelected(global::TreeDataGrid.Abstractions.Models.IRow rowModel) => rowModel is IRow legacy && IsRowSelected(legacy);
        bool IsRowSelected(int rowIndex) => false;
        public void OnKeyDown(TreeDataGrid sender, KeyEventArgs e) { }
        public void OnPreviewKeyDown(TreeDataGrid sender, KeyEventArgs e) { }
        public void OnKeyUp(TreeDataGrid sender, KeyEventArgs e) { }
        public void OnTextInput(TreeDataGrid sender, TextInputEventArgs e) { }
        public void OnPointerPressed(TreeDataGrid sender, PointerPressedEventArgs e) { }
        public void OnPointerMoved(TreeDataGrid sender, PointerEventArgs e) { }
        public void OnPointerReleased(TreeDataGrid sender, PointerReleasedEventArgs e) { }
    }
}
