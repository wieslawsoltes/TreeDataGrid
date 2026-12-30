using System;
using System.Collections.Generic;
using System.ComponentModel;
using TreeDataGrid.Abstractions.Models;

namespace TreeDataGrid.Abstractions.Utils
{
    internal readonly struct ActiveSortKey
    {
        public ActiveSortKey(IColumn? column, string? normalizedSortMemberPath, bool canSharePath, ListSortDirection direction)
        {
            Column = column;
            NormalizedSortMemberPath = normalizedSortMemberPath;
            CanSharePath = canSharePath;
            Direction = direction;
        }

        public IColumn? Column { get; }
        public string? NormalizedSortMemberPath { get; }
        public bool CanSharePath { get; }
        public ListSortDirection Direction { get; }
    }

    internal static class MultiColumnSortHelper
    {
        public static string? NormalizePath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            var trimmed = path.Trim();
            return trimmed.Length == 0 ? null : trimmed;
        }

        public static bool CanSyncSharedPath<TModel>(IColumn<TModel> column)
        {
            var inner = Unwrap(column);
            if (inner is ColumnBase<TModel> columnBase)
            {
                return columnBase.IsVisible &&
                    columnBase.Options.CanUserSortColumn != false &&
                    !columnBase.HasCustomComparison &&
                    NormalizePath(columnBase.SortMemberPath) is not null &&
                    columnBase.GetComparison(ListSortDirection.Ascending) is not null;
            }

            return column.IsVisible &&
                NormalizePath(column.SortMemberPath) is not null &&
                column.GetComparison(ListSortDirection.Ascending) is not null;
        }

        public static bool TryBuildSingleColumnSort<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IColumn<TModel> column,
            ListSortDirection direction,
            out Comparison<TModel?>? comparison,
            out ActiveSortKey activeKey)
        {
            comparison = null;
            activeKey = default;

            if (!Contains(columns, column))
                return false;

            comparison = column.GetComparison(direction);
            if (comparison is null)
                return false;

            var canShare = CanSharePathMetadata(column, knownSortable: true);
            var normalizedPath = canShare ? NormalizePath(column.SortMemberPath) : null;
            activeKey = new ActiveSortKey(Unwrap(column), normalizedPath, canShare, direction);
            return true;
        }

        public static void ApplySingleColumnDirection<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IColumn<TModel> primary,
            in ActiveSortKey activeKey)
        {
            var unwrappedPrimary = activeKey.Column ?? Unwrap(primary);
            var primaryPath = activeKey.CanSharePath ? activeKey.NormalizedSortMemberPath : null;
            var direction = activeKey.Direction;

            for (var i = 0; i < columns.Count; ++i)
            {
                var column = columns[i];
                if (ReferenceEquals(Unwrap(column), unwrappedPrimary))
                {
                    column.SortDirection = column.IsVisible ? direction : null;
                }
                else if (primaryPath is not null &&
                    string.Equals(NormalizePath(column.SortMemberPath), primaryPath, StringComparison.Ordinal) &&
                    CanSyncSharedPath(column))
                {
                    column.SortDirection = direction;
                }
                else
                {
                    column.SortDirection = null;
                }
            }
        }

        public static bool TryBuildCompositeComparison<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IReadOnlyList<SortDescription> descriptions,
            out Comparison<TModel?>? comparison,
            out Dictionary<IColumn<TModel>, ListSortDirection> directions,
            out ActiveSortKey[] activeKeys)
        {
            comparison = null;
            directions = new Dictionary<IColumn<TModel>, ListSortDirection>(ReferenceEqualityComparer.Instance);
            activeKeys = Array.Empty<ActiveSortKey>();

            if (descriptions is null || descriptions.Count == 0)
                return false;

            var comparisons = new List<Comparison<TModel?>>(descriptions.Count);
            var keys = new List<ActiveSortKey>(descriptions.Count);

            for (var i = 0; i < descriptions.Count; ++i)
            {
                var desc = descriptions[i];

                IColumn<TModel>? matchedColumn = null;
                var normalizedDescPath = NormalizePath(desc.SortMemberPath);

                if (desc.Column is not null)
                {
                    if (desc.Column is IColumn<TModel> typed && Contains(columns, typed))
                        matchedColumn = typed;
                    else
                        continue;
                }
                else if (normalizedDescPath is not null)
                {
                    matchedColumn = FindColumnBySortMemberPath(columns, normalizedDescPath, desc.Direction);
                }

                Comparison<TModel?>? comp = null;
                if (matchedColumn is not null)
                {
                    comp = matchedColumn.GetComparison(desc.Direction);
                    if (comp is not null)
                    {
                        var canShare = CanSharePathMetadata(matchedColumn, knownSortable: true);
                        var normalizedColPath = canShare ? NormalizePath(matchedColumn.SortMemberPath) : null;
                        keys.Add(new ActiveSortKey(Unwrap(matchedColumn), normalizedColPath, canShare, desc.Direction));
                        if (matchedColumn.IsVisible && !directions.ContainsKey(matchedColumn))
                            directions[matchedColumn] = desc.Direction;
                        SyncSharedPathPeers(columns, matchedColumn, desc.Direction, directions, knownSortable: true);
                    }
                }
                else if (normalizedDescPath is not null)
                {
                    comp = PropertyPathComparer.Create<TModel>(normalizedDescPath, desc.Direction);
                    keys.Add(new ActiveSortKey(null, normalizedDescPath, canSharePath: true, desc.Direction));
                }

                if (comp is not null)
                    comparisons.Add(comp);
            }

            if (comparisons.Count == 0)
                return false;

            if (comparisons.Count == 1)
            {
                comparison = comparisons[0];
            }
            else
            {
                var chain = comparisons.ToArray();
                comparison = (x, y) =>
                {
                    for (var i = 0; i < chain.Length; ++i)
                    {
                        var result = chain[i](x, y);
                        if (result != 0)
                            return result;
                    }
                    return 0;
                };
            }

            activeKeys = keys.ToArray();
            return true;
        }

        public static void ApplyDirections<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IReadOnlyDictionary<IColumn<TModel>, ListSortDirection> directions)
        {
            for (var i = 0; i < columns.Count; ++i)
            {
                var column = columns[i];
                column.SortDirection = directions.TryGetValue(column, out var dir) ? dir : null;
            }
        }

        public static void SyncColumnDirection<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IColumn<TModel> target,
            bool hasSingleKey,
            in ActiveSortKey singleKey,
            ActiveSortKey[]? activeKeys,
            bool clearIfUnmatched)
        {
            var resolvedTarget = ResolveOwnerColumn(columns, target);
            if (!resolvedTarget.IsVisible)
            {
                resolvedTarget.SortDirection = null;
                return;
            }

            var unwrappedTarget = Unwrap(resolvedTarget);
            var canSync = CanSyncSharedPath(resolvedTarget);
            var targetPath = canSync ? NormalizePath(resolvedTarget.SortMemberPath) : null;

            if (hasSingleKey)
            {
                if (MatchesActiveKey(singleKey, unwrappedTarget, canSync, targetPath))
                {
                    resolvedTarget.SortDirection = singleKey.Direction;
                    return;
                }
            }
            else if (activeKeys is { Length: > 0 })
            {
                for (var i = 0; i < activeKeys.Length; ++i)
                {
                    var key = activeKeys[i];
                    if (MatchesActiveKey(key, unwrappedTarget, canSync, targetPath))
                    {
                        resolvedTarget.SortDirection = key.Direction;
                        return;
                    }
                }
            }

            if (canSync && targetPath is not null)
            {
                for (var i = 0; i < columns.Count; ++i)
                {
                    var other = columns[i];
                    if (!ReferenceEquals(Unwrap(other), unwrappedTarget) &&
                        other.SortDirection is { } dir &&
                        CanSyncSharedPath(other) &&
                        string.Equals(NormalizePath(other.SortMemberPath), targetPath, StringComparison.Ordinal))
                    {
                        resolvedTarget.SortDirection = dir;
                        return;
                    }
                }
            }

            if (clearIfUnmatched)
                resolvedTarget.SortDirection = null;
        }

        private static bool MatchesActiveKey<TModel>(
            in ActiveSortKey key,
            IColumn<TModel> unwrappedTarget,
            bool canSync,
            string? targetPath)
        {
            if (key.CanSharePath && key.NormalizedSortMemberPath is not null)
            {
                return canSync &&
                    string.Equals(key.NormalizedSortMemberPath, targetPath, StringComparison.Ordinal);
            }

            return key.Column is not null && ReferenceEquals(key.Column, unwrappedTarget);
        }

        private static IColumn<TModel> ResolveOwnerColumn<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IColumn<TModel> candidate)
        {
            for (var i = 0; i < columns.Count; ++i)
            {
                var col = columns[i];
                if (ReferenceEquals(col, candidate) || ReferenceEquals(Unwrap(col), candidate))
                    return col;
            }

            return candidate;
        }

        private static IColumn<TModel>? FindColumnBySortMemberPath<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            string normalizedSortMemberPath,
            ListSortDirection direction)
        {
            IColumn<TModel>? fallbackSortable = null;
            for (var c = 0; c < columns.Count; ++c)
            {
                var col = columns[c];
                if (!string.Equals(NormalizePath(col.SortMemberPath), normalizedSortMemberPath, StringComparison.Ordinal))
                    continue;

                if (col.GetComparison(direction) is null)
                    continue;

                if (col.IsVisible)
                    return col;

                fallbackSortable ??= col;
            }

            return fallbackSortable;
        }

        private static bool CanSharePathMetadata<TModel>(IColumn<TModel> column, bool knownSortable = false)
        {
            var inner = Unwrap(column);
            if (inner is ColumnBase<TModel> columnBase)
            {
                return columnBase.Options.CanUserSortColumn != false &&
                    !columnBase.HasCustomComparison &&
                    NormalizePath(columnBase.SortMemberPath) is not null &&
                    (knownSortable || columnBase.GetComparison(ListSortDirection.Ascending) is not null);
            }

            return NormalizePath(column.SortMemberPath) is not null &&
                (knownSortable || column.GetComparison(ListSortDirection.Ascending) is not null);
        }

        private static void SyncSharedPathPeers<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IColumn<TModel> primary,
            ListSortDirection direction,
            Dictionary<IColumn<TModel>, ListSortDirection> directions,
            bool knownSortable = false)
        {
            if (!CanSharePathMetadata(primary, knownSortable))
                return;

            var unwrappedPrimary = Unwrap(primary);
            var path = NormalizePath(primary.SortMemberPath);
            if (path is null)
                return;

            for (var i = 0; i < columns.Count; ++i)
            {
                var peer = columns[i];
                if (!ReferenceEquals(Unwrap(peer), unwrappedPrimary) &&
                    !directions.ContainsKey(peer) &&
                    string.Equals(NormalizePath(peer.SortMemberPath), path, StringComparison.Ordinal) &&
                    CanSyncSharedPath(peer))
                {
                    directions[peer] = direction;
                }
            }
        }

        private static bool Contains<TModel>(IReadOnlyList<IColumn<TModel>> columns, IColumn<TModel> column)
        {
            for (var i = 0; i < columns.Count; ++i)
            {
                if (ReferenceEquals(columns[i], column))
                    return true;
            }
            return false;
        }

        private static IColumn<TModel> Unwrap<TModel>(IColumn<TModel> column) =>
            column is HierarchicalExpanderColumn<TModel> expander ? expander.Inner : column;
    }
}
