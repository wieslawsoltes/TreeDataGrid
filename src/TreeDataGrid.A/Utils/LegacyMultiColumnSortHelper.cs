using System;
using System.Collections.Generic;
using System.ComponentModel;
using TreeDataGrid.Abstractions.Utils;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;

namespace TreeDataGrid.Controls.A.Utils
{
    internal static class LegacyMultiColumnSortHelper
    {
        public static bool CanSyncSharedPath<TModel>(IColumn<TModel> column)
            where TModel : class
        {
            var inner = Unwrap(column);
            if (inner is ColumnBase<TModel> columnBase)
                return columnBase.IsVisible && columnBase.CanUserSort && !columnBase.HasCustomComparison && !string.IsNullOrWhiteSpace(columnBase.SortMemberPath);

            return column.IsVisible && !string.IsNullOrWhiteSpace(column.SortMemberPath) && column.GetComparison(ListSortDirection.Ascending) is not null;
        }

        public static bool TryBuildCompositeComparison<TModel>(
            IList<IColumn<TModel>> columns,
            IReadOnlyList<TreeDataGridSortDescription> descriptions,
            out Comparison<TModel?>? comparison,
            out Dictionary<IColumn<TModel>, ListSortDirection> directions)
            where TModel : class
        {
            comparison = null;
            directions = new Dictionary<IColumn<TModel>, ListSortDirection>(ReferenceEqualityComparer.Instance);

            if (descriptions is null || descriptions.Count == 0)
                return false;

            var comparisons = new List<Comparison<TModel?>>(descriptions.Count);

            for (var i = 0; i < descriptions.Count; ++i)
            {
                var desc = descriptions[i];
                if (desc.Column is not null && !ContainsColumn(columns, desc.Column))
                    continue;

                var matchedColumn = ResolveColumn(columns, desc);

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

        public static void SyncSharedPathForColumn<TModel>(
            IList<IColumn<TModel>> columns,
            IColumn<TModel> target)
            where TModel : class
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

            if (!string.IsNullOrWhiteSpace(desc.SortMemberPath))
            {
                IColumn<TModel>? fallbackSortable = null;
                for (var i = 0; i < columns.Count; ++i)
                {
                    var col = columns[i];
                    if (!string.Equals(col.SortMemberPath, desc.SortMemberPath, StringComparison.Ordinal))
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

        private static bool CanSharePathMetadata<TModel>(IColumn<TModel> column)
            where TModel : class
        {
            var inner = Unwrap(column);
            if (inner is ColumnBase<TModel> columnBase)
                return columnBase.CanUserSort && !columnBase.HasCustomComparison && !string.IsNullOrWhiteSpace(columnBase.SortMemberPath);

            return !string.IsNullOrWhiteSpace(column.SortMemberPath) && column.GetComparison(ListSortDirection.Ascending) is not null;
        }

        private static void SyncSharedPathPeers<TModel>(
            IList<IColumn<TModel>> columns,
            IColumn<TModel> primary,
            ListSortDirection direction,
            Dictionary<IColumn<TModel>, ListSortDirection> directions)
            where TModel : class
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
