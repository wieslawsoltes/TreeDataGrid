using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Windows.System;
using IColumn = TreeDataGrid.Controls.Uno.Models.TreeDataGrid.IColumn;

namespace TreeDataGrid.Controls.Uno;

public partial class TreeDataGrid
{
    public static readonly DependencyProperty AllowTriStateSortingProperty = DependencyProperty.Register(
        nameof(AllowTriStateSorting), typeof(bool), typeof(TreeDataGrid), new PropertyMetadata(false));

    public static readonly DependencyProperty CanUserResetSortProperty = DependencyProperty.Register(
        nameof(CanUserResetSort), typeof(bool), typeof(TreeDataGrid), new PropertyMetadata(true));

    public static readonly DependencyProperty SortCommandProperty = DependencyProperty.Register(
        nameof(SortCommand), typeof(ICommand), typeof(TreeDataGrid), new PropertyMetadata(null));

    public static readonly DependencyProperty ResetSortCommandProperty = DependencyProperty.Register(
        nameof(ResetSortCommand), typeof(ICommand), typeof(TreeDataGrid), new PropertyMetadata(null));

    private TreeDataGridSortDescriptions? _sortDescriptions;
    private List<TreeDataGridSortDescription>? _trackedSortDescriptions;
    private bool _hasAppliedSortDescriptions;

    public bool AllowTriStateSorting
    {
        get => (bool)GetValue(AllowTriStateSortingProperty);
        set => SetValue(AllowTriStateSortingProperty, value);
    }

    public bool CanUserResetSort
    {
        get => (bool)GetValue(CanUserResetSortProperty);
        set => SetValue(CanUserResetSortProperty, value);
    }

    public ICommand? SortCommand
    {
        get => (ICommand?)GetValue(SortCommandProperty);
        set => SetValue(SortCommandProperty, value);
    }

    public ICommand? ResetSortCommand
    {
        get => (ICommand?)GetValue(ResetSortCommandProperty);
        set => SetValue(ResetSortCommandProperty, value);
    }

    public TreeDataGridSortDescriptions SortDescriptions => _sortDescriptions ??= CreateSortDescriptions();

    public event EventHandler<TreeDataGridColumnSortingEventArgs>? ColumnSorting;

    public bool SortBy(IColumn column, ListSortDirection direction)
    {
        ArgumentNullException.ThrowIfNull(column);
        return _presentation?.SortBy(column, direction) == true;
    }

    public bool SortBy(IReadOnlyList<TreeDataGridSortDescription> descriptions)
    {
        if (_presentation is null)
            return false;

        return _presentation.SortBy(descriptions);
    }

    public void ClearSort()
    {
        _presentation?.ClearSort();
    }

    internal bool RequestColumnSort(
        IColumn column,
        int columnIndex,
        ListSortDirection? currentDirection,
        ListSortDirection? requestedDirection,
        VirtualKeyModifiers keyModifiers,
        out ListSortDirection? finalDirection)
    {
        var args = new TreeDataGridColumnSortingEventArgs(
            column,
            columnIndex,
            column.SortMemberPath,
            currentDirection,
            requestedDirection,
            keyModifiers);

        ColumnSorting?.Invoke(this, args);

        finalDirection = args.RequestedDirection;
        if (args.Cancel || args.Handled)
            return false;

        if (args.IsResetRequested)
        {
            if (ResetSortCommand is { } resetCommand)
            {
                if (resetCommand.CanExecute(args))
                    resetCommand.Execute(args);
                return false;
            }

            if (SortCommand is { } fallbackCommand)
            {
                if (fallbackCommand.CanExecute(args))
                    fallbackCommand.Execute(args);
                return false;
            }

            _hasAppliedSortDescriptions = false;
            return true;
        }

        if (SortCommand is { } sortCommand)
        {
            if (sortCommand.CanExecute(args))
                sortCommand.Execute(args);
            return false;
        }

        _hasAppliedSortDescriptions = false;
        return true;
    }

    private TreeDataGridSortDescriptions CreateSortDescriptions()
    {
        var descriptions = new TreeDataGridSortDescriptions();
        descriptions.CollectionChanged += OnSortDescriptionsChanged;
        return descriptions;
    }

    private void OnSortDescriptionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SyncSortDescriptionTracking();
        ApplyDeclarativeSortDescriptions(clearWhenEmpty: _hasAppliedSortDescriptions);
    }

    private void SyncSortDescriptionTracking()
    {
        if (_sortDescriptions is null)
            return;

        if (_trackedSortDescriptions is not null)
        {
            for (var i = _trackedSortDescriptions.Count - 1; i >= 0; --i)
            {
                var existing = _trackedSortDescriptions[i];
                if (!_sortDescriptions.Contains(existing))
                {
                    existing.Changed -= OnSortDescriptionItemChanged;
                    _trackedSortDescriptions.RemoveAt(i);
                }
            }
        }

        foreach (var desc in _sortDescriptions)
        {
            if (desc is null) continue;
            _trackedSortDescriptions ??= new List<TreeDataGridSortDescription>();
            if (!_trackedSortDescriptions.Contains(desc))
            {
                _trackedSortDescriptions.Add(desc);
                desc.Changed += OnSortDescriptionItemChanged;
            }
        }
    }

    private void UnsubscribeSortDescriptionTracking()
    {
        if (_trackedSortDescriptions is null || _trackedSortDescriptions.Count == 0)
            return;

        for (var i = 0; i < _trackedSortDescriptions.Count; ++i)
            _trackedSortDescriptions[i].Changed -= OnSortDescriptionItemChanged;

        _trackedSortDescriptions.Clear();
    }

    private void OnSortDescriptionItemChanged(object? sender, EventArgs e) =>
        ApplyDeclarativeSortDescriptions(clearWhenEmpty: _hasAppliedSortDescriptions);

    private void ApplyDeclarativeSortDescriptions(bool clearWhenEmpty)
    {
        if (_presentation is null)
            return;

        if (_sortDescriptions is null || _sortDescriptions.Count == 0)
        {
            if (clearWhenEmpty)
                ClearSort();
            return;
        }

        if (_presentation.SortBy(_sortDescriptions))
            _hasAppliedSortDescriptions = true;
    }
}
