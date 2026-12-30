using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Abstractions.Selection;
using TreeDataGrid.Controls.Uno.Selection;
using Windows.ApplicationModel.DataTransfer;
using IColumn = TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumn;

namespace TreeDataGrid.Controls.Uno.Presentation;

public abstract partial class TreeDataGridPresentation
{
    // Preserve the reference presentation surface while forwarding directly to
    // the shared Core. No additional selection/source observation is required.
    public virtual object SourceIdentity => Model;
    public virtual bool IsHierarchical => Model.IsHierarchical;
    public virtual bool IsSorted => Model.IsSorted;
    public virtual bool HasRowSelection => Model.Selection is ITreeDataGridRowSelectionModel;
    public virtual bool CanSelectMultiple => Model.Selection is ITreeDataGridRowSelectionModel { SingleSelect: false };
    public virtual object? SelectedItem => (Model.Selection as ITreeDataGridRowSelectionModel)?.SelectedItem;
    public virtual IReadOnlyList<object?>? SelectedItems => (Model.Selection as ITreeDataGridRowSelectionModel)?.SelectedItems;
    public virtual IReadOnlyList<IndexPath>? SelectedIndexes => (Model.Selection as ITreeDataGridRowSelectionModel)?.SelectedIndexes;
    public virtual ITreeDataGridSelectionInteraction? SelectionInteraction =>
        _viewRowsActive && !_viewRowsDisposed && Selection.Model is not null ? Selection : null;
    public virtual event PropertyChangedEventHandler? PropertyChanged;
    public virtual event Action? Sorted;

    public virtual void Select(IndexPath index, bool replace)
    {
        if (Model.Selection is not ITreeDataGridRowSelectionModel rows) return;
        if (replace) rows.SelectedIndex = index;
        else rows.Select(index);
    }

    public virtual void Deselect(IndexPath index) => (Model.Selection as ITreeDataGridRowSelectionModel)?.Deselect(index);
    public virtual bool IsSelected(IndexPath index) => (Model.Selection as ITreeDataGridRowSelectionModel)?.IsSelected(index) ?? false;

    public virtual void ClearSelection()
    {
        if (Model.Selection is ITreeDataGridRowSelectionModel rows)
            rows.Clear();
    }

    public virtual void SelectBatch(IReadOnlyList<IndexPath> indexes)
    {
        if (Model.Selection is not ITreeDataGridRowSelectionModel rows)
            return;

        rows.BeginBatchUpdate();
        try
        {
            rows.Clear();
            for (var i = 0; i < indexes.Count; ++i)
            {
                if (rows.SingleSelect && i > 0)
                    break;
                rows.Select(indexes[i]);
            }
        }
        finally
        {
            rows.EndBatchUpdate();
        }
    }

    public virtual IndexPath FindModelIndex(object? model) => Model.FindModelIndex(model);

    public virtual void ExpandAncestors(IndexPath indexPath)
    {
        if (indexPath.Count <= 1 || !Model.IsHierarchical)
            return;

        Model.Accept(new ExpandAncestorsVisitor(indexPath));
    }

    public virtual bool SortBy(IColumn column, ListSortDirection direction) =>
        Model.SortBy(column is CellColumn native && Model.Columns.Any(model => ReferenceEquals(model, native.Model)) ? native.Model : null, direction);

    public virtual bool SortBy(IReadOnlyList<TreeDataGridSortDescription> descriptions)
    {
        ObjectDisposedException.ThrowIf(_viewRowsDisposed, this);
        if (descriptions is null || descriptions.Count == 0)
        {
            Model.ClearSort();
            return true;
        }

        var coreDescriptions = new List<SortDescription>(descriptions.Count);
        var modelColumns = Model.Columns;
        for (var i = 0; i < descriptions.Count; ++i)
        {
            var desc = descriptions[i];
            if (desc is null)
                continue;

            var resolved = ResolveCoreSortColumn(desc, modelColumns);
            if (resolved is not null)
                coreDescriptions.Add(new SortDescription(resolved, desc.Direction));
            else if (!string.IsNullOrWhiteSpace(desc.SortMemberPath))
                coreDescriptions.Add(new SortDescription(desc.SortMemberPath!.Trim(), desc.Direction));
        }

        return coreDescriptions.Count > 0 && Model.SortBy(coreDescriptions);
    }

    private global::TreeDataGrid.Abstractions.Models.IColumn? ResolveCoreSortColumn(
        TreeDataGridSortDescription description,
        IReadOnlyList<global::TreeDataGrid.Abstractions.Models.IColumn> modelColumns)
    {
        if (description.Column is CellColumn native &&
            modelColumns.Any(col => ReferenceEquals(col, native.Model)))
        {
            return native.Model;
        }

        if (description.ColumnIndex is { } idx && (uint)idx < (uint)modelColumns.Count)
            return modelColumns[idx];

        if (!string.IsNullOrWhiteSpace(description.SortMemberPath))
        {
            var path = description.SortMemberPath!.Trim();
            for (var i = 0; i < modelColumns.Count; ++i)
            {
                if (string.Equals(modelColumns[i].SortMemberPath, path, StringComparison.Ordinal))
                    return modelColumns[i];
            }
        }

        if (description.ColumnHeader is { } header)
        {
            for (var i = 0; i < modelColumns.Count; ++i)
            {
                if (Equals(modelColumns[i].Header, header))
                    return modelColumns[i];
            }
        }

        return null;
    }

    /// <summary>Restores Core source order and clears its sort indicators without replacing the source or selection.</summary>
    public virtual void ClearSort()
    {
        ObjectDisposedException.ThrowIf(_viewRowsDisposed, this);
        Model.ClearSort();
    }

    /// <summary>Moves rows through the original Core source using native drag effects.</summary>
    public virtual void MoveRows(IEnumerable<IndexPath> indexes, IndexPath target, TreeDataGridRowDropPosition position, DataPackageOperation effects) =>
        Model.MoveRows(Model, indexes, target, (RowDropPosition)position, (RowMoveEffects)effects);

    protected void RaisePropertyChanged(PropertyChangedEventArgs args) => PropertyChanged?.Invoke(this, args);
    protected void RaiseSorted() => Sorted?.Invoke();

    private sealed class ExpandAncestorsVisitor(IndexPath path) : ITreeDataGridSourceVisitor<bool>
    {
        public bool Visit<TModel>(ITreeDataGridSource<TModel> source) where TModel : class
        {
            if (source is HierarchicalTreeDataGridSource<TModel> hierarchical)
            {
                for (var depth = 1; depth < path.Count; ++depth)
                    hierarchical.Expand(path.Slice(0, depth));
                return true;
            }
            return false;
        }
    }
}
