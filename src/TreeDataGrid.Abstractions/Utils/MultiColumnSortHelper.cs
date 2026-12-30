using System;
using System.Collections.Generic;
using System.ComponentModel;
using TreeDataGrid.Abstractions.Models;

namespace TreeDataGrid.Abstractions.Utils
{
    internal static class MultiColumnSortHelper
    {
        public static bool CanSyncSharedPath<TModel>(IColumn<TModel> column)
        {
            var inner = Unwrap(column);
            if (inner is ColumnBase<TModel> columnBase)
                return columnBase.IsVisible && columnBase.CanUserSort && !columnBase.HasCustomComparison && !string.IsNullOrWhiteSpace(columnBase.SortMemberPath);

            return column.IsVisible && !string.IsNullOrWhiteSpace(column.SortMemberPath) && column.GetComparison(ListSortDirection.Ascending) is not null;
        }

        public static bool TryBuildCompositeComparison<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IReadOnlyList<SortDescription> descriptions,
            out Comparison<TModel?>? comparison,
            out Dictionary<IColumn<TModel>, ListSortDirection> directions)
        {
            comparison = null;
            directions = new Dictionary<IColumn<TModel>, ListSortDirection>(ReferenceEqualityComparer.Instance);

            if (descriptions is null || descriptions.Count == 0)
                return false;

            var comparisons = new List<Comparison<TModel?>>(descriptions.Count);

            for (var i = 0; i < descriptions.Count; ++i)
            {
                var desc = descriptions[i];
                IColumn<TModel>? matchedColumn = null;

                if (desc.Column is not null)
                {
                    if (desc.Column is IColumn<TModel> typed && Contains(columns, typed))
                        matchedColumn = typed;
                    else
                        continue;
                }
                else if (!string.IsNullOrWhiteSpace(desc.SortMemberPath))
                {
                    matchedColumn = FindColumnBySortMemberPath(columns, desc.SortMemberPath!, desc.Direction);
                }

                Comparison<TModel?>? comp = null;
                if (matchedColumn is not null)
                {
                    comp = matchedColumn.GetComparison(desc.Direction);
                    if (comp is not null)
                    {
                        if (matchedColumn.IsVisible)
                            directions[matchedColumn] = desc.Direction;
                        SyncSharedPathPeers(columns, matchedColumn, desc.Direction, directions);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(desc.SortMemberPath))
                {
                    comp = PropertyPathComparer.Create<TModel>(desc.SortMemberPath!, desc.Direction);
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

        public static void SyncSharedPathForColumn<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IColumn<TModel> target)
        {
            if (!CanSyncSharedPath(target))
                return;

            var path = target.SortMemberPath;
            for (var i = 0; i < columns.Count; ++i)
            {
                var other = columns[i];
                if (!ReferenceEquals(other, target) &&
                    other.SortDirection is { } dir &&
                    CanSyncSharedPath(other) &&
                    string.Equals(other.SortMemberPath, path, StringComparison.Ordinal))
                {
                    target.SortDirection = dir;
                    return;
                }
            }
        }

        private static IColumn<TModel>? FindColumnBySortMemberPath<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            string sortMemberPath,
            ListSortDirection direction)
        {
            IColumn<TModel>? fallbackSortable = null;
            for (var c = 0; c < columns.Count; ++c)
            {
                var col = columns[c];
                if (!string.Equals(col.SortMemberPath, sortMemberPath, StringComparison.Ordinal))
                    continue;

                if (col.GetComparison(direction) is null)
                    continue;

                if (col.IsVisible)
                    return col;

                fallbackSortable ??= col;
            }

            return fallbackSortable;
        }

        private static bool CanSharePathMetadata<TModel>(IColumn<TModel> column)
        {
            var inner = Unwrap(column);
            if (inner is ColumnBase<TModel> columnBase)
                return columnBase.CanUserSort && !columnBase.HasCustomComparison && !string.IsNullOrWhiteSpace(columnBase.SortMemberPath);

            return !string.IsNullOrWhiteSpace(column.SortMemberPath) && column.GetComparison(ListSortDirection.Ascending) is not null;
        }

        private static void SyncSharedPathPeers<TModel>(
            IReadOnlyList<IColumn<TModel>> columns,
            IColumn<TModel> primary,
            ListSortDirection direction,
            Dictionary<IColumn<TModel>, ListSortDirection> directions)
        {
            if (!CanSharePathMetadata(primary))
                return;

            var path = primary.SortMemberPath;
            for (var i = 0; i < columns.Count; ++i)
            {
                var peer = columns[i];
                if (!ReferenceEquals(peer, primary) &&
                    CanSyncSharedPath(peer) &&
                    string.Equals(peer.SortMemberPath, path, StringComparison.Ordinal) &&
                    !directions.ContainsKey(peer))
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
