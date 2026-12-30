using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno.Primitives;
using IndexPath = TreeDataGrid.Abstractions.IndexPath;

namespace TreeDataGrid.Controls.Uno;

public partial class TreeDataGrid
{
    private PendingScrollRequest? _pendingScrollRequest;
    private int _pendingScrollVersion;
    private bool _executingScrollRequest;

    /// <summary>
    /// Scrolls the row corresponding to <paramref name="item"/> into view, expanding collapsed
    /// hierarchical ancestors on demand and deferring realization until the grid is laid out if needed.
    /// </summary>
    public Control? ScrollIntoView(object item, bool focusRow = false)
    {
        if (item is null)
        {
            ClearPendingScrollRequest();
            return null;
        }

        return ExecuteOrDeferScroll(new PendingScrollRequest(
            PendingScrollKind.Item,
            item,
            default,
            -1,
            focusRow,
            ++_pendingScrollVersion));
    }

    /// <summary>
    /// Scrolls the row at <paramref name="indexPath"/> into view, expanding collapsed ancestors on demand.
    /// </summary>
    public Control? ScrollIntoView(IndexPath indexPath, bool focusRow = false)
    {
        if (indexPath == default)
        {
            ClearPendingScrollRequest();
            return null;
        }

        return ExecuteOrDeferScroll(new PendingScrollRequest(
            PendingScrollKind.IndexPath,
            null,
            indexPath,
            -1,
            focusRow,
            ++_pendingScrollVersion));
    }

    /// <summary>
    /// Scrolls the row at displayed <paramref name="rowIndex"/> into view.
    /// </summary>
    public Control? ScrollIntoView(int rowIndex, bool focusRow = false)
    {
        if (rowIndex < 0)
        {
            ClearPendingScrollRequest();
            return null;
        }

        return ExecuteOrDeferScroll(new PendingScrollRequest(
            PendingScrollKind.RowIndex,
            null,
            default,
            rowIndex,
            focusRow,
            ++_pendingScrollVersion));
    }

    private Control? ExecuteOrDeferScroll(PendingScrollRequest request)
    {
        _pendingScrollRequest = request;

        if (TryExecuteScrollRequest(request, out var realized))
        {
            ClearPendingScrollRequest();
            return realized;
        }

        return null;
    }

    private void TryFlushPendingScrollRequest()
    {
        if (_pendingScrollRequest is not { } request)
            return;

        if (TryExecuteScrollRequest(request, out _))
        {
            if (_pendingScrollRequest is { } current && current.Version == request.Version)
                ClearPendingScrollRequest();
        }
    }

    private void ClearPendingScrollRequest()
    {
        _pendingScrollRequest = null;
        ++_pendingScrollVersion;
    }

    private bool TryExecuteScrollRequest(PendingScrollRequest request, out Control? realized)
    {
        realized = null;
        if (_executingScrollRequest)
            return false;

        _executingScrollRequest = true;
        try
        {
            return TryExecuteScrollRequestCore(request, out realized);
        }
        finally
        {
            _executingScrollRequest = false;
        }
    }

    private bool TryExecuteScrollRequestCore(PendingScrollRequest request, out Control? realized)
    {
        realized = null;

        if (!_loaded ||
            Visibility != Visibility.Visible ||
            _presentation is not { } presentation ||
            _presenter is not { } presenter ||
            _scroll is null)
        {
            return false;
        }

        var viewportHeight = _scroll.ViewportHeight > 0 ? _scroll.ViewportHeight : ActualHeight;
        if (viewportHeight <= 0)
            return false;

        var rows = presentation.Rows;
        if (rows.Count == 0)
            return false;

        var hadFocusWithinGrid = request.FocusRow && ContainsFocus(this, FocusedElement);
        var focusedColumnIndex = hadFocusWithinGrid ? (FindCell(FocusedElement)?.ColumnIndex ?? _currentColumn) : -1;

        var countBefore = rows.Count;
        var rowIndex = ResolveScrollRowIndex(request);
        if (rowIndex < 0 || rowIndex >= rows.Count)
            return false;

        if (rows.Count != countBefore)
            UpdateLayout();

        var targetColumn = presentation.Columns.Count > 0
            ? Math.Clamp(focusedColumnIndex >= 0 ? focusedColumnIndex : 0, 0, presentation.Columns.Count - 1)
            : 0;

        if (presentation.Columns.Count > 0)
            BringCellIntoView(rowIndex, targetColumn);
        else
            presenter.BringIntoView(rowIndex);

        realized = presenter.TryGetElement(rowIndex);
        if (realized is not TreeDataGridRow realizedRow || realizedRow.RowIndex < 0)
            return false;

        if (hadFocusWithinGrid)
        {
            var targetCell = targetColumn >= 0 ? realizedRow.TryGetCell(targetColumn) : null;
            if (targetCell is null || !targetCell.Focus(FocusState.Programmatic))
                realizedRow.Focus(FocusState.Programmatic);
        }

        return true;
    }

    private int ResolveScrollRowIndex(PendingScrollRequest request)
    {
        if (_presentation is not { } presentation)
            return -1;

        var rows = presentation.Rows;
        switch (request.Kind)
        {
            case PendingScrollKind.RowIndex:
                return request.RowIndex >= 0 && request.RowIndex < rows.Count ? request.RowIndex : -1;

            case PendingScrollKind.IndexPath:
                if (presentation.IsHierarchical && request.IndexPath.Count > 1)
                    presentation.ExpandAncestors(request.IndexPath);
                return rows.ModelIndexToRowIndex(request.IndexPath);

            case PendingScrollKind.Item:
                if (request.Item is null)
                    return -1;

                for (var i = 0; i < rows.Count; ++i)
                {
                    if (ReferenceEquals(rows[i].Model, request.Item))
                        return i;
                }

                if (presentation.IsHierarchical)
                {
                    var modelPath = presentation.FindModelIndex(request.Item);
                    if (modelPath != default)
                    {
                        if (modelPath.Count > 1)
                            presentation.ExpandAncestors(modelPath);
                        return rows.ModelIndexToRowIndex(modelPath);
                    }
                }

                return rows.FindRowIndex(request.Item);

            default:
                return -1;
        }
    }

    private enum PendingScrollKind
    {
        Item,
        IndexPath,
        RowIndex,
    }

    private sealed record PendingScrollRequest(
        PendingScrollKind Kind,
        object? Item,
        IndexPath IndexPath,
        int RowIndex,
        bool FocusRow,
        int Version);
}
