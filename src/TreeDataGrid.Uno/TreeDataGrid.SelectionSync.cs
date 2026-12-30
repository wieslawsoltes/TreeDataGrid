using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Selection;

namespace TreeDataGrid.Controls.Uno;

public partial class TreeDataGrid
{
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem), typeof(object), typeof(TreeDataGrid),
        new PropertyMetadata(null, OnSelectedItemChanged));

    public static readonly DependencyProperty SelectedItemsProperty = DependencyProperty.Register(
        nameof(SelectedItems), typeof(IList), typeof(TreeDataGrid),
        new PropertyMetadata(null, OnSelectedItemsChanged));

    public static readonly DependencyProperty PreserveSelectionOnSourceResetProperty = DependencyProperty.Register(
        nameof(PreserveSelectionOnSourceReset), typeof(bool), typeof(TreeDataGrid),
        new PropertyMetadata(false, OnPreserveSelectionOnSourceResetChanged));

    private INotifyCollectionChanged? _subscribedSelectedItems;
    private ITreeSelectionModel? _observedResetSelectionModel;
    private bool _syncingSelection;
    private bool _hasExternalSelectedItem;

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public IList? SelectedItems
    {
        get => (IList?)GetValue(SelectedItemsProperty);
        set => SetValue(SelectedItemsProperty, value);
    }

    public bool PreserveSelectionOnSourceReset
    {
        get => (bool)GetValue(PreserveSelectionOnSourceResetProperty);
        set => SetValue(PreserveSelectionOnSourceResetProperty, value);
    }

    private static void OnSelectedItemChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var grid = (TreeDataGrid)sender;
        if (grid._syncingSelection) return;
        grid._hasExternalSelectedItem = grid.ReadLocalValue(SelectedItemProperty) != DependencyProperty.UnsetValue;
        grid.ApplySelectedItemToPresentation();
    }

    private static void OnSelectedItemsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var grid = (TreeDataGrid)sender;
        grid.UnsubscribeSelectedItemsCollection();
        grid.SubscribeSelectedItemsCollection();
        if (grid._syncingSelection) return;

        if (e.OldValue is null &&
            e.NewValue is IList { Count: 0 } &&
            (grid._presentation?.SelectedItems is { Count: > 0 } ||
             (grid._hasExternalSelectedItem && grid.SelectedItem is not null)))
        {
            grid.SyncSelectionFromPresentation();
            return;
        }

        grid.ApplySelectedItemsToPresentation();
    }

    private static void OnPreserveSelectionOnSourceResetChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var grid = (TreeDataGrid)sender;
        grid.ApplyPreserveSelectionOnSourceReset();
    }

    private void ApplyPreserveSelectionOnSourceReset()
    {
        if (_presentation?.Model.Selection is ITreeSelectionModel selection)
            selection.PreserveSelectionOnSourceReset = PreserveSelectionOnSourceReset;
    }

    private void ObserveSelectionSourceReset(bool subscribe)
    {
        if (_observedResetSelectionModel is not null)
        {
            _observedResetSelectionModel.SourceReset -= OnSelectionModelSourceReset;
            _observedResetSelectionModel = null;
        }

        if (subscribe && _presentation?.Model.Selection is ITreeSelectionModel selection)
        {
            _observedResetSelectionModel = selection;
            selection.SourceReset += OnSelectionModelSourceReset;
        }
    }

    private void OnSelectionModelSourceReset(object? sender, EventArgs e)
    {
        if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection)
            return;

        SyncSelectionFromPresentation();
    }

    private void SubscribeSelectedItemsCollection()
    {
        if (!_loaded || _subscribedSelectedItems is not null)
            return;

        if (SelectedItems is INotifyCollectionChanged incc)
        {
            incc.CollectionChanged += OnSelectedItemsCollectionChanged;
            _subscribedSelectedItems = incc;
        }
    }

    private void UnsubscribeSelectedItemsCollection()
    {
        if (_subscribedSelectedItems is null)
            return;

        _subscribedSelectedItems.CollectionChanged -= OnSelectedItemsCollectionChanged;
        _subscribedSelectedItems = null;
    }

    private void OnSelectedItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_syncingSelection) return;
        ApplySelectedItemsToPresentation();
    }

    private void ReconcileSelectionOnPresentationChanged()
    {
        ApplyPreserveSelectionOnSourceReset();
        ObserveSelectionSourceReset(_loaded && _presentation is not null);

        if (_syncingSelection) return;
        if (_presentation is null)
        {
            ClearSelectionPropertiesOnPresentationRemoved();
            return;
        }

        if (!_presentation.HasRowSelection)
            return;

        var hasSelectedItems = ReadLocalValue(SelectedItemsProperty) != DependencyProperty.UnsetValue;
        var hasSelectedItem = ReadLocalValue(SelectedItemProperty) != DependencyProperty.UnsetValue;

        if (hasSelectedItems && SelectedItems is { Count: > 0 })
            ApplySelectedItemsToPresentation();
        else if (_hasExternalSelectedItem && SelectedItem is not null)
            ApplySelectedItemToPresentation();
        else if (_presentation.SelectedItems is { Count: > 0 } || hasSelectedItem || hasSelectedItems)
            SyncSelectionFromPresentation();
    }

    private void ClearSelectionPropertiesOnPresentationRemoved()
    {
        if (_syncingSelection) return;
        _syncingSelection = true;
        try
        {
            if (SelectedItem is not null)
                SetValue(SelectedItemProperty, null);

            if (SelectedItems is { Count: > 0 } target)
            {
                if (!target.IsReadOnly && !target.IsFixedSize)
                    target.Clear();
                else
                    SetValue(SelectedItemsProperty, new List<object?>());
            }
        }
        finally { _syncingSelection = false; }
    }

    private void ApplySelectedItemToPresentation()
    {
        if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection)
            return;

        _syncingSelection = true;
        try
        {
            var target = SelectedItem;
            if (target is null)
            {
                _presentation.ClearSelection();
                SyncSelectedItemsListFromPresentationCore();
                return;
            }

            var index = _presentation.FindModelIndex(target);
            if (index != default)
            {
                _presentation.Select(index, replace: true);
                SyncSelectedItemsListFromPresentationCore();
            }
            else
            {
                _presentation.ClearSelection();
                SetValue(SelectedItemProperty, null);
                SyncSelectedItemsListFromPresentationCore();
            }
        }
        finally { _syncingSelection = false; }
    }

    private void ApplySelectedItemsToPresentation()
    {
        if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection)
            return;

        _syncingSelection = true;
        try
        {
            var requested = SelectedItems;
            if (requested is null || requested.Count == 0)
            {
                _presentation.ClearSelection();
                SetValue(SelectedItemProperty, null);
                return;
            }

            var indexes = new List<IndexPath>(requested.Count);
            var seen = new HashSet<IndexPath>();
            for (var i = 0; i < requested.Count; ++i)
            {
                var item = requested[i];
                if (item is null) continue;
                var index = _presentation.FindModelIndex(item);
                if (index != default && seen.Add(index))
                    indexes.Add(index);
            }

            _presentation.SelectBatch(indexes);
            SyncSelectedItemFromPresentationCore();
            SyncSelectedItemsListFromPresentationCore();
        }
        finally { _syncingSelection = false; }
    }

    private void SyncSelectionFromPresentation()
    {
        if (_syncingSelection || _presentation is null || !_presentation.HasRowSelection)
            return;

        _syncingSelection = true;
        try
        {
            SyncSelectedItemFromPresentationCore();
            SyncSelectedItemsListFromPresentationCore();
        }
        finally { _syncingSelection = false; }
    }

    private void SyncSelectedItemFromPresentationCore()
    {
        var items = _presentation?.SelectedItems;
        var primary = items is { Count: > 0 } ? items[0] : null;
        if (!ReferenceEquals(SelectedItem, primary) && !Equals(SelectedItem, primary))
            SetValue(SelectedItemProperty, primary);
    }

    private void SyncSelectedItemsListFromPresentationCore()
    {
        var target = SelectedItems;
        if (target is null) return;

        var items = _presentation?.SelectedItems;
        var count = items?.Count ?? 0;

        if (target.Count == count)
        {
            var same = true;
            for (var i = 0; i < count; ++i)
            {
                if (!ReferenceEquals(target[i], items![i]) && !Equals(target[i], items[i]))
                {
                    same = false;
                    break;
                }
            }
            if (same) return;
        }

        if (!target.IsReadOnly && !target.IsFixedSize)
        {
            target.Clear();
            if (items is not null)
            {
                for (var i = 0; i < items.Count; ++i)
                    target.Add(items[i]);
            }
        }
        else
        {
            var snapshot = new List<object?>(count);
            if (items is not null)
            {
                for (var i = 0; i < items.Count; ++i)
                    snapshot.Add(items[i]);
            }
            SetValue(SelectedItemsProperty, snapshot);
        }
    }
}
