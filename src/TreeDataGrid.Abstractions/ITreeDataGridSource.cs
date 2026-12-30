using System;
using System.Collections.Generic;
using System.ComponentModel;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Abstractions.Selection;
namespace TreeDataGrid.Abstractions
{
    public enum RowDropPosition { None, Before, After, Inside }
    [Flags] public enum RowMoveEffects { None = 0, Copy = 1, Move = 2, Link = 4 }
    public interface ITreeDataGridSource : INotifyPropertyChanged
    {
        TResult Accept<TResult>(ITreeDataGridSourceVisitor<TResult> visitor);
        IReadOnlyList<IColumn> Columns { get; }
        IRows Rows { get; }
        ITreeDataGridSelection? Selection { get; set; }
        bool IsHierarchical { get; }
        bool IsSorted { get; }
        IEnumerable<object> Items { get; }
        IEnumerable<object>? GetModelChildren(object model);
        bool SortBy(IColumn? column, ListSortDirection direction);
        bool SortBy(IReadOnlyList<SortDescription> descriptions)
        {
            if (descriptions is null || descriptions.Count == 0)
            {
                ClearSort();
                return true;
            }

            var first = descriptions[0];
            if (first.Column is not null)
                return SortBy(first.Column, first.Direction);

            if (!string.IsNullOrWhiteSpace(first.SortMemberPath))
            {
                for (var i = 0; i < Columns.Count; ++i)
                {
                    if (string.Equals(Columns[i].SortMemberPath, first.SortMemberPath, StringComparison.Ordinal))
                        return SortBy(Columns[i], first.Direction);
                }
            }

            return false;
        }
        void ClearSort();

        IndexPath FindModelIndex(object? model)
        {
            if (model is null)
                return default;
            var rowIndex = Rows.FindRowIndex(model);
            return rowIndex >= 0 ? Rows.RowIndexToModelIndex(rowIndex) : default;
        }

        event Action? Sorted;
        void MoveRows(ITreeDataGridSource source, IEnumerable<IndexPath> indexes, IndexPath targetIndex, RowDropPosition position, RowMoveEffects effects = RowMoveEffects.Move);
    }
    public interface ITreeDataGridSourceVisitor<out TResult>
    {
        TResult Visit<TModel>(ITreeDataGridSource<TModel> source) where TModel : class;
    }
    public interface ITreeDataGridSource<TModel> : ITreeDataGridSource
    {
        new IEnumerable<TModel> Items { get; set; }
    }
}
