using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Microsoft.UI.Xaml;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno.Presentation;

namespace TreeDataGrid.Controls.Uno;

public partial class TreeDataGrid
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(TreeDataGrid), new PropertyMetadata(null, ItemsSourceChanged));
    private DeclarativeSource? _generatedSource;
    private List<TreeDataGridColumn>? _trackedColumnDefinitions;
    private bool _rebuildingDeclarative;
    private bool _rebuildDeclarativeAgain;

    public TreeDataGridColumns ColumnDefinitions { get; } = new();
    public IEnumerable? ItemsSource { get => (IEnumerable?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    internal ITreeDataGridSource? ActiveSource => Model ?? _explicitSource ?? _generatedSource?.Source;

    private void InitializeDeclarative() => ColumnDefinitions.CollectionChanged += OnDeclarativeColumnsChanged;
    private void OnDeclarativeColumnsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SyncColumnDefinitionTracking();
        RebuildDeclarativeSource();
    }

    private void SyncColumnDefinitionTracking()
    {
        if (_trackedColumnDefinitions is not null)
        {
            for (var i = _trackedColumnDefinitions.Count - 1; i >= 0; --i)
            {
                var existing = _trackedColumnDefinitions[i];
                if (!ColumnDefinitions.Contains(existing))
                {
                    existing.MetadataChanged -= OnDeclarativeColumnMetadataChanged;
                    _trackedColumnDefinitions.RemoveAt(i);
                }
            }
        }

        foreach (var definition in ColumnDefinitions)
        {
            if (definition is null) continue;
            _trackedColumnDefinitions ??= new List<TreeDataGridColumn>();
            if (!_trackedColumnDefinitions.Contains(definition))
            {
                _trackedColumnDefinitions.Add(definition);
                definition.MetadataChanged += OnDeclarativeColumnMetadataChanged;
            }
        }
    }

    private void OnDeclarativeColumnMetadataChanged(object? sender, string propertyName)
    {
        if (sender is not TreeDataGridColumn definition ||
            _generatedSource is not { } generated ||
            !generated.TryGetCoreColumn(definition, out var coreColumn))
        {
            return;
        }

        definition.ApplyLiveMetadata(coreColumn, propertyName);

        if (_presentation is { } presentation && ReferenceEquals(presentation.Model, generated.Source))
        {
            var viewColumn = presentation.NativeColumns.FirstOrDefault(c => ReferenceEquals(c.Model, coreColumn));
            if (viewColumn is not null)
            {
                if (propertyName == nameof(TreeDataGridColumn.Width))
                    ClearColumnUserResized(viewColumn);
                else if (propertyName == nameof(TreeDataGridColumn.HeaderTemplate))
                    viewColumn.HeaderTemplate = definition.HeaderTemplate;
                else if (propertyName == nameof(TreeDataGridColumn.AutomationId))
                    viewColumn.AutomationId = definition.AutomationId;
                else if (propertyName == nameof(TreeDataGridColumn.CellStyle))
                {
                    viewColumn.CellStyle = definition.CellStyle;
                    _presenter?.RefreshColumnStyles(viewColumn);
                }
            }

            if (propertyName is nameof(TreeDataGridColumn.Width) or nameof(TreeDataGridColumn.MinWidth) or
                nameof(TreeDataGridColumn.MaxWidth) or nameof(TreeDataGridColumn.CanUserResize))
            {
                UpdateColumns();
            }
        }
    }
    private static void ItemsSourceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var grid = (TreeDataGrid)sender;
        if (grid.IsRestoring(e.Property, e.NewValue)) return;
        try { grid.RebuildDeclarativeSource(); }
        catch
        {
            if (ReferenceEquals(grid.ItemsSource, e.NewValue))
            {
                grid.RestoreValue(ItemsSourceProperty, e.OldValue);
            }
            throw;
        }
    }
    private void RebuildDeclarativeSource()
    {
        if (_rebuildingDeclarative) { _rebuildDeclarativeAgain = true; return; }
        _rebuildingDeclarative = true;
        try
        {
            do
            {
                _rebuildDeclarativeAgain = false;
                var definitions = ColumnDefinitions.ToArray();
                var next = ItemsSource is { } items && definitions.Length > 0 ? DeclarativeSource.Create(items, definitions) : null;
                var previous = _generatedSource;
                _generatedSource = next;
                try
                {
                    // A caller-owned Model takes precedence, but the declarative
                    // configuration remains ready when that Model is cleared.
                    if (Model is null && _explicitSource is null) ReplacePresentation();
                    PublishSource();
                }
                catch (System.Exception error)
                {
                    _generatedSource = previous;
                    try
                    {
                        if (next is not null && ReferenceEquals(_presentation?.Model, next.Source)) RestorePresentationAndSource();
                        else PublishSource();
                    }
                    catch (System.Exception restoreError) { throw new System.AggregateException(error, restoreError); }
                    finally
                    {
                        RetireGeneratedSource(next);
                        CollectRetiredGeneratedSources();
                    }
                    throw;
                }
                // View cells and native binding probes must be retired before
                // the generated source's transient accessor resources.
                RetireGeneratedSource(previous);
                CollectRetiredGeneratedSources();
            }
            while (_rebuildDeclarativeAgain);
        }
        finally { _rebuildingDeclarative = false; }
    }
}
