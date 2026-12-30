using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A.Adapters;
using TreeDataGrid.Controls.A.Primitives;
using Core = global::TreeDataGrid.Abstractions;

namespace TreeDataGrid.Controls.A
{
    public partial class TreeDataGrid
    {
        private PendingScrollRequest? _pendingScrollRequest;
        private int _pendingScrollVersion;
        private bool _pendingScrollLayoutSubscribed;
        private bool _pendingScrollRetryPosted;
        private INotifyCollectionChanged? _pendingScrollRows;

        /// <summary>
        /// Scrolls the row corresponding to <paramref name="item"/> into view, deferring realization
        /// until the grid is laid out and populated if necessary.
        /// </summary>
        /// <param name="item">The row model item to scroll into view.</param>
        /// <param name="focusRow">
        /// When <c>true</c> and keyboard focus is currently within this <see cref="TreeDataGrid"/>,
        /// moves focus to the realized row.
        /// </param>
        /// <returns>The realized row control if scrolled immediately; otherwise <c>null</c>.</returns>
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
        /// Scrolls the row at <paramref name="indexPath"/> into view (expanding hierarchical ancestors
        /// on demand), deferring realization until the grid is laid out and populated if necessary.
        /// </summary>
        /// <param name="indexPath">The model index path of the target row.</param>
        /// <param name="focusRow">
        /// When <c>true</c> and keyboard focus is currently within this <see cref="TreeDataGrid"/>,
        /// moves focus to the realized row.
        /// </param>
        /// <returns>The realized row control if scrolled immediately; otherwise <c>null</c>.</returns>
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
        /// Scrolls the row at framework-neutral <paramref name="indexPath"/> into view (expanding
        /// hierarchical ancestors on demand), deferring realization until the grid is laid out and
        /// populated if necessary.
        /// </summary>
        /// <param name="indexPath">The framework-neutral model index path of the target row.</param>
        /// <param name="focusRow">
        /// When <c>true</c> and keyboard focus is currently within this <see cref="TreeDataGrid"/>,
        /// moves focus to the realized row.
        /// </param>
        /// <returns>The realized row control if scrolled immediately; otherwise <c>null</c>.</returns>
        public Control? ScrollIntoView(Core.IndexPath indexPath, bool focusRow = false) =>
            ScrollIntoView(indexPath.ToAvalonia(), focusRow);

        /// <summary>
        /// Scrolls the row at displayed <paramref name="rowIndex"/> into view, deferring realization
        /// until the grid is laid out and populated if necessary.
        /// </summary>
        /// <param name="rowIndex">The zero-based displayed row index.</param>
        /// <param name="focusRow">
        /// When <c>true</c> and keyboard focus is currently within this <see cref="TreeDataGrid"/>,
        /// moves focus to the realized row.
        /// </param>
        /// <returns>The realized row control if scrolled immediately; otherwise <c>null</c>.</returns>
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

            if (TryExecuteScrollRequest(request, out var realized, out _))
            {
                ClearPendingScrollRequest();
                return realized;
            }

            EnsurePendingScrollSubscriptions();
            SchedulePendingScrollRetry();
            return null;
        }

        private bool TryExecuteScrollRequest(PendingScrollRequest request, out Control? realized, out bool targetMissing)
        {
            realized = null;
            targetMissing = false;

            if (!_isAttachedToVisualTree ||
                !IsEffectivelyVisible ||
                _presentation is null ||
                RowsPresenter is not { } presenter ||
                !presenter.IsEffectivelyVisible ||
                presenter.IsLayoutInProgress ||
                Bounds.Height <= 0 ||
                double.IsNaN(presenter.Viewport.Height) ||
                presenter.Viewport.Height <= 0)
            {
                return false;
            }

            var rows = _presentation.Rows;
            if (rows.Count == 0)
                return false;

            // Capture focus state BEFORE expanding/scrolling, because virtualized scrolling
            // can unrealize the previously focused row and clear FocusManager state.
            var hadFocusWithinGrid = false;
            var focusedColumnIndex = -1;
            if (request.FocusRow)
                CaptureFocusWithinGrid(out hadFocusWithinGrid, out focusedColumnIndex);

            var initialRowCount = rows.Count;
            var rowIndex = ResolveScrollRowIndex(request);
            if (rowIndex < 0 || rowIndex >= rows.Count)
            {
                targetMissing = true;
                return false;
            }

            if (rows.Count != initialRowCount || presenter.RealizedElements.Count == 0)
            {
                presenter.InvalidateMeasure();
                UpdateLayout();
                if (rowIndex < 0 || rowIndex >= rows.Count)
                    return false;
            }

            realized = presenter.BringIntoView(rowIndex);
            if (realized is TreeDataGridRow realizedRow && realizedRow.RowIndex < 0)
                realized = presenter.TryGetElement(rowIndex);

            if (realized is null || (realized is TreeDataGridRow staleRow && staleRow.RowIndex < 0))
                return false;

            if (hadFocusWithinGrid)
                TryFocusRealizedRow(realized, focusedColumnIndex);

            return true;
        }

        private int ResolveScrollRowIndex(PendingScrollRequest request)
        {
            if (_presentation is null)
                return -1;

            var rows = _presentation.Rows;
            switch (request.Kind)
            {
                case PendingScrollKind.RowIndex:
                    return request.RowIndex >= 0 && request.RowIndex < rows.Count ? request.RowIndex : -1;

                case PendingScrollKind.IndexPath:
                    if (_presentation.IsHierarchical && request.IndexPath.Count > 1)
                        _presentation.ExpandAncestors(request.IndexPath);
                    return rows.ModelIndexToRowIndex(request.IndexPath);

                case PendingScrollKind.Item:
                    if (request.Item is null)
                        return -1;

                    for (var i = 0; i < rows.Count; ++i)
                    {
                        if (ReferenceEquals(rows[i].Model, request.Item))
                            return i;
                    }

                    if (_presentation.IsHierarchical)
                    {
                        var modelPath = _presentation.FindModelIndex(request.Item);
                        if (modelPath != default)
                        {
                            if (modelPath.Count > 1)
                                _presentation.ExpandAncestors(modelPath);
                            return rows.ModelIndexToRowIndex(modelPath);
                        }
                    }

                    return rows.FindRowIndex(request.Item);

                default:
                    return -1;
            }
        }

        private void CaptureFocusWithinGrid(out bool hadFocusWithinGrid, out int focusedColumnIndex)
        {
            hadFocusWithinGrid = false;
            focusedColumnIndex = -1;

            var focusManager = TopLevel.GetTopLevel(this)?.FocusManager;
            if (focusManager?.GetFocusedElement() is not Visual focused)
                return;

            if (!ReferenceEquals(focused, this) && !this.IsVisualAncestorOf(focused))
                return;

            hadFocusWithinGrid = true;
            if (focused is Control focusedControl && TryGetCell(focusedControl, out var focusedCell))
                focusedColumnIndex = focusedCell.ColumnIndex;
        }

        private void TryFocusRealizedRow(Control realized, int focusedColumnIndex)
        {
            if (realized is TreeDataGridRow row && row.CellsPresenter is not null)
            {
                if (focusedColumnIndex >= 0 &&
                    row.TryGetCell(focusedColumnIndex) is { Focusable: true } sameColumnCell)
                {
                    sameColumnCell.Focus();
                    return;
                }

                foreach (var cell in row.CellsPresenter.GetRealizedElements())
                {
                    if (cell.Focusable)
                    {
                        cell.Focus();
                        return;
                    }
                }
            }

            if (realized.Focusable)
                realized.Focus();
        }

        private void EnsurePendingScrollSubscriptions()
        {
            if (_pendingScrollRequest is null || !_isAttachedToVisualTree)
                return;

            if (!_pendingScrollLayoutSubscribed)
            {
                LayoutUpdated += OnPendingScrollLayoutUpdated;
                _pendingScrollLayoutSubscribed = true;
            }

            var currentRows = Rows as INotifyCollectionChanged;
            if (!ReferenceEquals(_pendingScrollRows, currentRows))
            {
                if (_pendingScrollRows is not null)
                    _pendingScrollRows.CollectionChanged -= OnPendingScrollRowsChanged;

                _pendingScrollRows = currentRows;
                if (_pendingScrollRows is not null)
                    _pendingScrollRows.CollectionChanged += OnPendingScrollRowsChanged;
            }
        }

        private void UnsubscribePendingScrollSubscriptions()
        {
            if (_pendingScrollLayoutSubscribed)
            {
                LayoutUpdated -= OnPendingScrollLayoutUpdated;
                _pendingScrollLayoutSubscribed = false;
            }

            if (_pendingScrollRows is not null)
            {
                _pendingScrollRows.CollectionChanged -= OnPendingScrollRowsChanged;
                _pendingScrollRows = null;
            }
        }

        private void ClearPendingScrollRequest()
        {
            _pendingScrollRequest = null;
            UnsubscribePendingScrollSubscriptions();
        }

        private void OnPendingScrollAttached()
        {
            if (_pendingScrollRequest is null)
                return;

            EnsurePendingScrollSubscriptions();
            SchedulePendingScrollRetry();
        }

        private void OnPendingScrollDetached()
        {
            UnsubscribePendingScrollSubscriptions();
        }

        private void OnPendingScrollContextChanged()
        {
            if (_pendingScrollRequest is null)
                return;

            EnsurePendingScrollSubscriptions();
            SchedulePendingScrollRetry();
        }

        private void OnPendingScrollLayoutUpdated(object? sender, EventArgs e)
        {
            if (_pendingScrollRequest is not null)
                SchedulePendingScrollRetry();
        }

        private void OnPendingScrollRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_pendingScrollRequest is not null)
                SchedulePendingScrollRetry();
        }

        private void SchedulePendingScrollRetry()
        {
            if (_pendingScrollRequest is null || _pendingScrollRetryPosted || !_isAttachedToVisualTree)
                return;

            _pendingScrollRetryPosted = true;
            Dispatcher.UIThread.Post(() =>
            {
                _pendingScrollRetryPosted = false;

                if (_pendingScrollRequest is not { } request)
                    return;

                // Always execute the latest pending request (superseding older versions).
                if (TryExecuteScrollRequest(request, out _, out var targetMissing))
                {
                    if (_pendingScrollRequest?.Version == request.Version)
                        ClearPendingScrollRequest();
                }
                else if (targetMissing && _pendingScrollRequest?.Version == request.Version)
                {
                    // Grid is visible, laid out, and populated, yet target could not be resolved
                    // (e.g. item is absent or filtered out). Drop the pending request so we do not
                    // retain item references or retry indefinitely on future layout passes.
                    ClearPendingScrollRequest();
                }
            }, DispatcherPriority.Loaded);
        }

        private enum PendingScrollKind
        {
            RowIndex,
            IndexPath,
            Item,
        }

        private sealed class PendingScrollRequest
        {
            public PendingScrollRequest(
                PendingScrollKind kind,
                object? item,
                IndexPath indexPath,
                int rowIndex,
                bool focusRow,
                int version)
            {
                Kind = kind;
                Item = item;
                IndexPath = indexPath;
                RowIndex = rowIndex;
                FocusRow = focusRow;
                Version = version;
            }

            public PendingScrollKind Kind { get; }
            public object? Item { get; }
            public IndexPath IndexPath { get; }
            public int RowIndex { get; }
            public bool FocusRow { get; }
            public int Version { get; }
        }
    }
}
