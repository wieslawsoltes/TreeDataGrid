// Column contract adapted from Avalonia TreeDataGrid (MIT).
// Copyright (c) .NET Foundation and Contributors.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using TreeDataGrid.Controls.Uno.Presentation;
using TreeDataGrid.Controls.Uno.Experimental.Data;
using TreeDataGrid.Controls.Uno.Experimental.Data.Core;

namespace TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

/// <summary>Compatibility base for custom native columns over shared Core rows.</summary>
/// <remarks>
/// The existing CellColumnBase owns layout. Options remain the caller's live
/// policy object, also visible through a base-class options reference. This is
/// an ICellColumn view, not a second Core column/source implementation.
/// </remarks>
public abstract class ColumnBase<TModel> : CellColumnBase<TModel>, IColumn<TModel>, IColumnCellEnabledProvider
{
    public ColumnBase(object? header, GridLength? width, ColumnOptions<TModel> options)
        : base(header, width, new CellColumnOptions(options ?? throw new ArgumentNullException(nameof(options))))
        => Options = options;

    public new ColumnOptions<TModel> Options { get; }

    public virtual bool AllowTriStateSorting => Options.AllowTriStateSorting;
    public virtual string? SortMemberPath
    {
        get => Options.SortMemberPath;
        set
        {
            if (!string.Equals(Options.SortMemberPath, value, StringComparison.Ordinal))
            {
                Options.SortMemberPath = value;
                RaisePropertyChanged();
            }
        }
    }
    public virtual DataTemplate? HeaderTemplate => Options.HeaderTemplate;
    public virtual string? AutomationId => Options.AutomationId;
    public virtual Style? CellStyle => Options.CellStyle;

    bool IColumnCellEnabledProvider.HasCellEnabledState =>
        Options.IsEnabledSelector is not null || Options.IsEnabledBinding is not null;
    bool IColumnCellEnabledProvider.HasCellEnabledSelector =>
        Options.IsEnabledSelector is not null;
    Microsoft.UI.Xaml.Data.Binding? IColumnCellEnabledProvider.CellEnabledBinding =>
        Options.IsEnabledBinding;
    bool IColumnCellEnabledProvider.EvaluateCellEnabled(object? rowModel)
    {
        var selector = Options.IsEnabledSelector;
        return selector is null || rowModel is not TModel model || selector(model);
    }

    /// <summary>Gets or sets the header using the existing notifying layout state.</summary>
    public new object? Header
    {
        get => base.Header;
        set => base.Header = value;
    }

    /// <summary>Gets or sets caller-owned column metadata.</summary>
    public new object? Tag
    {
        get => base.Tag;
        set => base.Tag = value;
    }

    /// <summary>Gets or sets the sort indicator; this does not sort the source.</summary>
    public new ListSortDirection? SortDirection
    {
        get => base.SortDirection;
        set => base.SortDirection = value;
    }
    public abstract Comparison<TModel?>? GetComparison(ListSortDirection direction);

    // Reimplement at this level: the older CellColumnBase accepts factories with
    // no comparison. Its default interface body must not shadow this virtual API.
    Comparison<TModel?>? IColumn<TModel>.GetComparison(ListSortDirection direction) => GetComparison(direction);
    ICell IColumn<TModel>.CreateCell(global::TreeDataGrid.Abstractions.Models.IRow<TModel> row) =>
        ((ICellColumn<TModel>)this).CreateCell(row);
}

/// <summary>Native value-column extension contract with reusable typed bindings and sort delegates.</summary>
/// <remarks>
/// Sorting policy is captured at construction, as in the reference contract;
/// mutable sizing options remain live. The supplied selector and binding may
/// intentionally differ. Each CreateBindingExpression call owns independent
/// observations through the existing binding engine, not through a row cache.
/// </remarks>
public abstract class ColumnBase<TModel, TValue> : ColumnBase<TModel> where TModel : class
{
    private readonly Comparison<TModel?> _defaultSortAscending;
    private readonly Comparison<TModel?> _defaultSortDescending;
    private readonly string? _inferredSortMemberPath;

    public ColumnBase(object? header, Expression<Func<TModel, TValue?>> getter,
        Action<TModel, TValue?>? setter, GridLength? width, ColumnOptions<TModel> options)
        : this(header, CreateExpressionBinding(getter, setter), width, options, TryExtractPropertyPath(getter)) { }

    private ColumnBase(object? header,
        (Func<TModel, TValue?> Read, TypedBinding<TModel, TValue?> Binding) expression,
        GridLength? width, ColumnOptions<TModel> options, string? inferredSortMemberPath)
        : this(header, expression.Read, expression.Binding, width, options, inferredSortMemberPath) { }

    private static string? TryExtractPropertyPath(LambdaExpression expression)
    {
        var current = expression.Body;
        while (current is UnaryExpression unary &&
            (unary.NodeType == ExpressionType.Convert || unary.NodeType == ExpressionType.ConvertChecked))
            current = unary.Operand;
        if (current is not MemberExpression firstMember)
            return null;
        var parent = firstMember.Expression;
        while (parent is UnaryExpression parentUnary &&
            (parentUnary.NodeType == ExpressionType.Convert || parentUnary.NodeType == ExpressionType.ConvertChecked))
            parent = parentUnary.Operand;
        if (parent == expression.Parameters[0])
            return firstMember.Member.Name;
        var parts = new List<string> { firstMember.Member.Name };
        current = parent;
        while (current is MemberExpression m)
        {
            parts.Add(m.Member.Name);
            current = m.Expression;
            while (current is UnaryExpression u &&
                (u.NodeType == ExpressionType.Convert || u.NodeType == ExpressionType.ConvertChecked))
                current = u.Operand;
        }
        if (current != expression.Parameters[0])
            return null;
        parts.Reverse();
        return string.Join(".", parts);
    }

    private static (Func<TModel, TValue?> Read, TypedBinding<TModel, TValue?> Binding) CreateExpressionBinding(
        Expression<Func<TModel, TValue?>> getter, Action<TModel, TValue?>? setter)
    {
        ArgumentNullException.ThrowIfNull(getter);
        // Only ordinary member paths have a compilation that is safe to share.
        // Extension nodes may execute stateful Reduce callbacks; preserve the
        // original selector-then-binding compilation order for all other shapes.
        var share = IsParameterMemberPath(getter.Body, getter.Parameters[0]);
        var selector = share ? null : getter.Compile(preferInterpretation: !RuntimeFeature.IsDynamicCodeCompiled);
        var binding = setter is null ? TypedBinding<TModel>.OneWay(getter) : TypedBinding<TModel>.TwoWay(getter, setter);
        // Capture the delegate, not a lookup through the mutable descriptor.
        // A later Binding.Read change must not alter this column's sort selector.
        return (selector ?? binding.Read!, binding);
    }

    private static bool IsParameterMemberPath(Expression expression, ParameterExpression parameter)
    {
        while (true)
        {
            switch (expression)
            {
                case MemberExpression { Expression: { } owner }:
                    expression = owner;
                    break;
                case UnaryExpression { Method: null, NodeType: ExpressionType.Convert or
                    ExpressionType.ConvertChecked or ExpressionType.TypeAs } conversion:
                    expression = conversion.Operand;
                    break;
                default:
                    return ReferenceEquals(expression, parameter);
            }
        }
    }

    public ColumnBase(object? header, Func<TModel, TValue?> valueSelector,
        TypedBinding<TModel, TValue?> binding, GridLength? width, ColumnOptions<TModel>? options)
        : this(header, valueSelector, binding, width, options, null) { }

    internal ColumnBase(object? header, Func<TModel, TValue?> valueSelector,
        TypedBinding<TModel, TValue?> binding, GridLength? width, ColumnOptions<TModel>? options,
        string? inferredSortMemberPath)
        : base(header, width, options ?? new())
    {
        ValueSelector = valueSelector ?? throw new ArgumentNullException(nameof(valueSelector));
        Binding = binding ?? throw new ArgumentNullException(nameof(binding));
        _defaultSortAscending = DefaultSortAscending;
        _defaultSortDescending = DefaultSortDescending;
        _inferredSortMemberPath = string.IsNullOrWhiteSpace(inferredSortMemberPath) ? null : inferredSortMemberPath;
    }

    protected string? InferredSortMemberPath => _inferredSortMemberPath;

    public override string? SortMemberPath
    {
        get => Options.SortMemberPath ?? _inferredSortMemberPath;
        set => base.SortMemberPath = value;
    }

    public Func<TModel, TValue?> ValueSelector { get; }
    public TypedBinding<TModel, TValue?> Binding { get; }

    public override Comparison<TModel?>? GetComparison(ListSortDirection direction)
    {
        if (Options.CanUserSortColumn == false)
            return null;

        var custom = direction switch
        {
            ListSortDirection.Ascending => Options.CompareAscending,
            ListSortDirection.Descending => Options.CompareDescending,
            _ => null,
        };
        if (custom is not null)
            return custom;

        if (!string.IsNullOrWhiteSpace(Options.SortMemberPath) &&
            (direction == ListSortDirection.Ascending || direction == ListSortDirection.Descending))
        {
            return global::TreeDataGrid.Abstractions.Utils.PropertyPathComparer.Create<TModel>(Options.SortMemberPath!, direction);
        }

        return direction switch
        {
            ListSortDirection.Ascending => _defaultSortAscending,
            ListSortDirection.Descending => _defaultSortDescending,
            _ => null,
        };
    }

    protected TypedBindingExpression<TModel, TValue?> CreateBindingExpression(TModel model) =>
        Binding.InstanceForCell(model);

    private int DefaultSortAscending(TModel? first, TModel? second)
    {
        if (first is null || second is null) return Comparer<TModel>.Default.Compare(first, second);
        var firstValue = ValueSelector(first);
        var secondValue = ValueSelector(second);
        return Comparer<TValue?>.Default.Compare(firstValue, secondValue);
    }
    private int DefaultSortDescending(TModel? first, TModel? second)
    {
        if (first is null || second is null) return -Comparer<TModel>.Default.Compare(first, second);
        // Preserve first/second getter evaluation even when value ordering is
        // reversed. Reversing calls changes side effects and the first exception.
        var firstValue = ValueSelector(first);
        var secondValue = ValueSelector(second);
        return Comparer<TValue?>.Default.Compare(secondValue, firstValue);
    }
}
