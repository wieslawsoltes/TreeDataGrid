using System;
using System.Collections.Generic;
using System.ComponentModel;
using TreeDataGrid.Abstractions.Utils;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;

namespace TreeDataGrid.Controls.A.Utils
{
    internal readonly struct LegacyActiveSortKey
    {
        public LegacyActiveSortKey(IColumn? column, string? normalizedSortMemberPath, bool canSharePath, ListSortDirection direction)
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

    internal static class LegacyMultiColumnSortHelper
    {
        public static string? NormalizePath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return null;

            var trimmed = path.Trim();
            return trimmed.Length == 0 ? null : trimmed;
        }

        public static bool CanSyncSharedPath<TModel>(IColumn<TModel> column)
            where TModel : class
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
            IList<IColumn<TModel>> columns,
            IColumn<TModel> column,
            ListSortDirection direction,
            out Comparison<TModel?>? comparison,
            out LegacyActiveSortKey activeKey)
            where TModel : class
        {
            comparison = null;
            activeKey = default;

            if (!ContainsColumn(columns, column))
                return false;

            comparison = column.GetComparison(direction);
            if (comparison is null)
                return false;

            var canShare = CanSharePathMetadata(column, knownSortable: true);
            var normalizedPath = canShare ? NormalizePath(column.SortMemberPath) : null;
            activeKey = new LegacyActiveSortKey(Unwrap(column), normalizedPath, canShare, direction);
            return true;
        }

        public static void ApplySingleColumnDirection<TModel>(
            IList<IColumn<TModel>> columns,
            IColumn<TModel> primary,
            in LegacyActiveSortKey activeKey)
            where TModel : class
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
            IList<IColumn<TModel>> columns,
            IReadOnlyList<TreeDataGridSortDescription> descriptions,
            out Comparison<TModel?>? comparison,
            out Dictionary<IColumn<TModel>, ListSortDirection> directions,
            out LegacyActiveSortKey[] activeKeys)
            where TModel : class
        {
            comparison = null;
            directions = new Dictionary<IColumn<TModel>, ListSortDirection>(ReferenceEqualityComparer.Instance);
            activeKeys = Array.Empty<LegacyActiveSortKey>();

            if (descriptions is null || descriptions.Count == 0)
                return false;

            var comparisons = new List<Comparison<TModel?>>(descriptions.Count);
            var keys = new List<LegacyActiveSortKey>(descriptions.Count);

            for (var i = 0; i < descriptions.Count; ++i)
            {
                var desc = descriptions[i];
                if (desc is null)
                    continue;

                if (desc.Column is not null && !ContainsColumn(columns, desc.Column))
                    continue;

                var matchedColumn = ResolveColumn(columns, desc);
                var normalizedDescPath = NormalizePath(desc.SortMemberPath);

                Comparison<TModel?>? comp = null;
                if (matchedColumn is not null)
                {
                    comp = matchedColumn.GetComparison(desc.Direction);
                    if (comp is not null)
                    {
                        var canShare = CanSharePathMetadata(matchedColumn, knownSortable: true);
                        var normalizedColPath = canShare ? NormalizePath(matchedColumn.SortMemberPath) : null;
                        keys.Add(new LegacyActiveSortKey(Unwrap(matchedColumn), normalizedColPath, canShare, desc.Direction));
                        if (matchedColumn.IsVisible && !directions.ContainsKey(matchedColumn))
                            directions[matchedColumn] = desc.Direction;
                        SyncSharedPathPeers(columns, matchedColumn, desc.Direction, directions, knownSortable: true);
                    }
                }
                else if (normalizedDescPath is not null)
                {
                    comp = PropertyPathComparer.Create<TModel>(normalizedDescPath, desc.Direction);
                    keys.Add(new LegacyActiveSortKey(null, normalizedDescPath, canSharePath: true, desc.Direction));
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
            IList<IColumn<TModel>> columns,
            IReadOnlyDictionary<IColumn<TModel>, ListSortDirection> directions)
            where TModel : class
        {
            for (var i = 0; i < columns.Count; ++i)
            {
                var column = columns[i];
                column.SortDirection = directions.TryGetValue(column, out var dir) ? dir : null;
            }
        }

        public static void SyncColumnDirection<TModel>(
            IList<IColumn<TModel>> columns,
            IColumn<TModel> target,
            bool hasSingleKey,
            in LegacyActiveSortKey singleKey,
            LegacyActiveSortKey[]? activeKeys,
            bool clearIfUnmatched)
            where TModel : class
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
                    if (MatchesActiveKey(activeKeys[i], unwrappedTarget, canSync, targetPath))
                    {
                        resolvedTarget.SortDirection = activeKeys[i].Direction;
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

        public static void SyncSharedPathForColumn<TModel>(
            IList<IColumn<TModel>> columns,
            IColumn<TModel> target)
            where TModel : class
        {
            SyncColumnDirection(columns, target, hasSingleKey: false, singleKey: default, activeKeys: null, clearIfUnmatched: false);
        }

        private static bool MatchesActiveKey<TModel>(
            in LegacyActiveSortKey key,
            IColumn<TModel> unwrappedTarget,
            bool canSync,
            string? targetPath)
            where TModel : class
        {
            if (key.CanSharePath && key.NormalizedSortMemberPath is not null)
            {
                return canSync &&
                    string.Equals(key.NormalizedSortMemberPath, targetPath, StringComparison.Ordinal);
            }

            return key.Column is not null && ReferenceEquals(key.Column, unwrappedTarget);
        }

        private static IColumn<TModel> ResolveOwnerColumn<TModel>(
            IList<IColumn<TModel>> columns,
            IColumn<TModel> candidate)
            where TModel : class
        {
            for (var i = 0; i < columns.Count; ++i)
            {
                var col = columns[i];
                if (ReferenceEquals(col, candidate) || ReferenceEquals(Unwrap(col), candidate))
                    return col;
            }

            return candidate;
        }

        private static bool ContainsColumn<TModel>(IList<IColumn<TModel>> columns, IColumn column)
            where TModel : class
        {
            for (var i = 0; i < columns.Count; ++i)
            {
                if (ReferenceEquals(columns[i], column))
                    return true;
            }
            return false;
        }

        private static IColumn<TModel>? ResolveColumn<TModel>(
            IList<IColumn<TModel>> columns,
            TreeDataGridSortDescription desc)
            where TModel : class
        {
            if (desc.Column is not null)
            {
                if (desc.Column is IColumn<TModel> typed && ContainsColumn(columns, typed))
                    return typed;
                return null;
            }

            if (desc.ColumnIndex is { } idx && idx >= 0 && idx < columns.Count)
                return columns[idx];

            var normalizedPath = NormalizePath(desc.SortMemberPath);
            if (normalizedPath is not null)
            {
                IColumn<TModel>? fallbackSortable = null;
                for (var i = 0; i < columns.Count; ++i)
                {
                    var col = columns[i];
                    if (!string.Equals(NormalizePath(col.SortMemberPath), normalizedPath, StringComparison.Ordinal))
                        continue;

                    if (col.GetComparison(desc.Direction) is null)
                        continue;

                    if (col.IsVisible)
                        return col;

                    fallbackSortable ??= col;
                }

                if (fallbackSortable is not null)
                    return fallbackSortable;
            }

            if (desc.ColumnHeader is not null)
            {
                for (var i = 0; i < columns.Count; ++i)
                {
                    if (Equals(columns[i].Header, desc.ColumnHeader))
                        return columns[i];
                }
            }

            return null;
        }

        private static bool CanSharePathMetadata<TModel>(IColumn<TModel> column, bool knownSortable = false)
            where TModel : class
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
            IList<IColumn<TModel>> columns,
            IColumn<TModel> primary,
            ListSortDirection direction,
            Dictionary<IColumn<TModel>, ListSortDirection> directions,
            bool knownSortable = false)
            where TModel : class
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

        private static IColumn<TModel> Unwrap<TModel>(IColumn<TModel> column)
            where TModel : class
        {
            if (column is IExpanderColumn<TModel> && column is HierarchicalExpanderColumn<TModel> typedExpander)
                return typedExpander.Inner;
            if (column is ObjectHierarchicalExpanderColumn objectExpander && objectExpander.Inner is IColumn<TModel> innerTyped)
                return innerTyped;
            return column;
        }
    }
}
