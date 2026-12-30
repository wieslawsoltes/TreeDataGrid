using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace TreeDataGrid.Controls.Uno.Presentation;

public partial class ValueCellColumn<TModel, TValue>
{
    private Comparison<TModel?>? _defaultAscending;
    private Comparison<TModel?>? _defaultDescending;

    /// <summary>Gets the original shared Core definition's cached value selector.</summary>
    /// <remarks>Reading the selector does not invoke a model getter, create a row or subscribe to a model.</remarks>
    public Func<TModel, TValue> ValueSelector => _column.Getter;

    /// <summary>Gets this value view's live comparison policy.</summary>
    public virtual Comparison<TModel?>? GetComparison(ListSortDirection direction)
    {
        if (_options.CanUserSortColumn == false) return null;
        var custom = direction switch
        {
            ListSortDirection.Ascending => _options.CompareAscending,
            ListSortDirection.Descending => _options.CompareDescending,
            _ => null,
        };
        if (custom is not null) return custom;
        if (!string.IsNullOrWhiteSpace(_options.SortMemberPath) &&
            (direction == ListSortDirection.Ascending || direction == ListSortDirection.Descending))
        {
            return global::TreeDataGrid.Abstractions.Utils.PropertyPathComparer.Create<TModel>(_options.SortMemberPath!, direction);
        }
        return direction switch
        {
            ListSortDirection.Ascending => _defaultAscending ??= CompareAscending,
            ListSortDirection.Descending => _defaultDescending ??= CompareDescending,
            _ => null,
        };
    }

    private int CompareAscending(TModel? first, TModel? second)
    {
        if (first is null || second is null) return Comparer<TModel>.Default.Compare(first, second);
        var firstValue = ValueSelector(first);
        var secondValue = ValueSelector(second);
        return Comparer<TValue>.Default.Compare(firstValue, secondValue);
    }

    private int CompareDescending(TModel? first, TModel? second)
    {
        if (first is null || second is null) return -Comparer<TModel>.Default.Compare(first, second);
        // Descending changes value comparison order, not evaluation order.
        // Both selectors are application code: the first may mutate the second
        // model or throw. Evaluate each exactly once in reference argument order.
        var firstValue = ValueSelector(first);
        var secondValue = ValueSelector(second);
        return Comparer<TValue>.Default.Compare(secondValue, firstValue);
    }
}
