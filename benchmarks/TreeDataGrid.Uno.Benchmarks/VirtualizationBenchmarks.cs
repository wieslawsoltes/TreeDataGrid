using System;
using System.Collections.ObjectModel;
using System.Linq;
using BenchmarkDotNet.Attributes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TreeDataGrid.Controls.Uno;
using TreeDataGrid.Controls.Uno.Primitives;
using Windows.Foundation;
using Core = global::TreeDataGrid.Abstractions;
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;

namespace TreeDataGridUnoBenchmarks;

[MemoryDiagnoser]
public class VirtualizationBenchmarks
{
    public const int VerticalScrollOperations = 500;
    public const int StationaryLayoutOperations = 2_000;
    public const int VerticalRowScrollOperations = 300;
    public const int HorizontalScrollOperations = 500;
    public const int HorizontalColumnOperations = 200;
    public const int CollectionEditOperations = 200;
    public const int CollectionMoveOperations = 200;
    public const int DetachReattachOperations = 40;

    [Params(false, true)]
    public bool NeutralSource { get; set; }

    private IDisposable? _sourceLifetime;
    private TreeDataGridControl? _grid;
    private ScrollViewer? _scroll;
    private ObservableCollection<RowModel>? _items;

    [GlobalSetup]
    public void GlobalSetup()
    {
        UnoBenchmarkHost.Initialize();
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        CleanupGrid();
    }

    [Benchmark]
    public int CreateAndLayoutGrid()
    {
        CreateGrid(rowCount: 1_000, columnCount: 12);
        try { return _grid!.RowsPresenter!.RealizedRows.Count; }
        finally { CleanupGrid(); }
    }

    [IterationSetup(Target = nameof(VerticalSmallScrolls))]
    public void SetupVerticalSmallScrolls() => CreateGrid(rowCount: 10_000, columnCount: 12);

    [IterationCleanup(Target = nameof(VerticalSmallScrolls))]
    public void CleanupVerticalSmallScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = VerticalScrollOperations)]
    public int VerticalSmallScrolls()
    {
        var scroll = _scroll!;
        var grid = _grid!;

        for (var i = 1; i <= VerticalScrollOperations; ++i)
        {
            scroll.ChangeView(0, i, null, true);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(VerticalUnbatchedSmallScrolls))]
    public void SetupVerticalUnbatchedSmallScrolls() =>
        CreateGrid(rowCount: 10_000, columnCount: 12, alwaysMeasureViewportChanges: true);

    [IterationCleanup(Target = nameof(VerticalUnbatchedSmallScrolls))]
    public void CleanupVerticalUnbatchedSmallScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = VerticalScrollOperations)]
    public int VerticalUnbatchedSmallScrolls()
    {
        var scroll = _scroll!;
        var grid = _grid!;

        for (var i = 1; i <= VerticalScrollOperations; ++i)
        {
            scroll.ChangeView(0, i, null, true);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(ForcedStationaryVerticalLayouts))]
    public void SetupForcedStationaryVerticalLayouts() => CreateGrid(rowCount: 10_000, columnCount: 12);

    [IterationCleanup(Target = nameof(ForcedStationaryVerticalLayouts))]
    public void CleanupForcedStationaryVerticalLayouts() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = StationaryLayoutOperations)]
    public int ForcedStationaryVerticalLayouts()
    {
        var grid = _grid!;
        var presenter = grid.RowsPresenter!;

        for (var i = 0; i < StationaryLayoutOperations; ++i)
        {
            presenter.InvalidateMeasure();
            grid.UpdateLayout();
        }

        return presenter.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(VerticalRowScrolls))]
    public void SetupVerticalRowScrolls() => CreateGrid(rowCount: 10_000, columnCount: 12);

    [IterationCleanup(Target = nameof(VerticalRowScrolls))]
    public void CleanupVerticalRowScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = VerticalRowScrollOperations)]
    public int VerticalRowScrolls()
    {
        var grid = _grid!;
        var presenter = grid.RowsPresenter!;
        var scroll = _scroll!;

        for (var i = 1; i <= VerticalRowScrollOperations; ++i)
        {
            scroll.ChangeView(0, i * 24, null, true);
            presenter.InvalidateMeasure();
            grid.UpdateLayout();
        }

        return presenter.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(VerticalBufferedSmallScrolls))]
    public void SetupVerticalBufferedSmallScrolls() =>
        CreateGrid(rowCount: 10_000, columnCount: 12, cacheLength: 0.1);

    [IterationCleanup(Target = nameof(VerticalBufferedSmallScrolls))]
    public void CleanupVerticalBufferedSmallScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = VerticalScrollOperations)]
    public int VerticalBufferedSmallScrolls()
    {
        var scroll = _scroll!;
        var grid = _grid!;

        for (var i = 1; i <= VerticalScrollOperations; ++i)
        {
            scroll.ChangeView(0, i, null, true);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(VerticalJitterScrolls))]
    public void SetupVerticalJitterScrolls() => CreateGrid(rowCount: 10_000, columnCount: 12);

    [IterationCleanup(Target = nameof(VerticalJitterScrolls))]
    public void CleanupVerticalJitterScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = VerticalRowScrollOperations)]
    public int VerticalJitterScrolls()
    {
        var scroll = _scroll!;
        var grid = _grid!;

        for (var i = 0; i < VerticalRowScrollOperations; ++i)
        {
            scroll.ChangeView(0, (i & 1) == 0 ? 100 : 0, null, true);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(VerticalBufferedJitterScrolls))]
    public void SetupVerticalBufferedJitterScrolls() =>
        CreateGrid(rowCount: 10_000, columnCount: 12, cacheLength: 0.1);

    [IterationCleanup(Target = nameof(VerticalBufferedJitterScrolls))]
    public void CleanupVerticalBufferedJitterScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = VerticalRowScrollOperations)]
    public int VerticalBufferedJitterScrolls()
    {
        var scroll = _scroll!;
        var grid = _grid!;

        for (var i = 0; i < VerticalRowScrollOperations; ++i)
        {
            scroll.ChangeView(0, (i & 1) == 0 ? 100 : 0, null, true);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(HorizontalSmallScrolls))]
    public void SetupHorizontalSmallScrolls() => CreateGrid(rowCount: 1_000, columnCount: 200);

    [IterationCleanup(Target = nameof(HorizontalSmallScrolls))]
    public void CleanupHorizontalSmallScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = HorizontalScrollOperations)]
    public int HorizontalSmallScrolls()
    {
        var scroll = _scroll!;
        var grid = _grid!;

        for (var i = 1; i <= HorizontalScrollOperations; ++i)
        {
            scroll.ChangeView(i, 0, null, true);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(HorizontalUnbatchedSmallScrolls))]
    public void SetupHorizontalUnbatchedSmallScrolls() =>
        CreateGrid(rowCount: 1_000, columnCount: 200, alwaysMeasureViewportChanges: true);

    [IterationCleanup(Target = nameof(HorizontalUnbatchedSmallScrolls))]
    public void CleanupHorizontalUnbatchedSmallScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = HorizontalScrollOperations)]
    public int HorizontalUnbatchedSmallScrolls()
    {
        var scroll = _scroll!;
        var grid = _grid!;

        for (var i = 1; i <= HorizontalScrollOperations; ++i)
        {
            scroll.ChangeView(i, 0, null, true);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(HorizontalColumnScrolls))]
    public void SetupHorizontalColumnScrolls() => CreateGrid(rowCount: 1_000, columnCount: 200);

    [IterationCleanup(Target = nameof(HorizontalColumnScrolls))]
    public void CleanupHorizontalColumnScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = HorizontalColumnOperations)]
    public int HorizontalColumnScrolls()
    {
        var scroll = _scroll!;
        var grid = _grid!;

        for (var i = 0; i < HorizontalColumnOperations; ++i)
        {
            scroll.ChangeView((i & 1) == 0 ? 100 : 200, 0, null, true);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(HorizontalFarColumnScrolls))]
    public void SetupHorizontalFarColumnScrolls()
    {
        CreateGrid(rowCount: 1_000, columnCount: 1_000);
        _scroll!.ChangeView(90_000, 0, null, true);
        _grid!.UpdateLayout();
    }

    [IterationCleanup(Target = nameof(HorizontalFarColumnScrolls))]
    public void CleanupHorizontalFarColumnScrolls() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = HorizontalColumnOperations)]
    public int HorizontalFarColumnScrolls()
    {
        var scroll = _scroll!;
        var grid = _grid!;

        for (var i = 0; i < HorizontalColumnOperations; ++i)
        {
            scroll.ChangeView((i & 1) == 0 ? 90_100 : 90_000, 0, null, true);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(CollectionInsertRemoveBurst))]
    public void SetupCollectionInsertRemoveBurst() => CreateGrid(rowCount: 10_000, columnCount: 12);

    [IterationCleanup(Target = nameof(CollectionInsertRemoveBurst))]
    public void CleanupCollectionInsertRemoveBurst() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = CollectionEditOperations)]
    public int CollectionInsertRemoveBurst()
    {
        var items = _items!;
        var grid = _grid!;

        for (var i = 0; i < CollectionEditOperations; ++i)
        {
            items.Insert(2, new RowModel(-i, $"Inserted {i}"));
            grid.UpdateLayout();
            items.RemoveAt(2);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(CollectionMoveBurst))]
    public void SetupCollectionMoveBurst() => CreateGrid(rowCount: 10_000, columnCount: 12);

    [IterationCleanup(Target = nameof(CollectionMoveBurst))]
    public void CleanupCollectionMoveBurst() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = CollectionMoveOperations)]
    public int CollectionMoveBurst()
    {
        var items = _items!;
        var grid = _grid!;

        for (var i = 0; i < CollectionMoveOperations; ++i)
        {
            items.Move(2, 12);
            grid.UpdateLayout();
            items.Move(12, 2);
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    [IterationSetup(Target = nameof(DetachReattach))]
    public void SetupDetachReattach() => CreateGrid(rowCount: 10_000, columnCount: 50);

    [IterationCleanup(Target = nameof(DetachReattach))]
    public void CleanupDetachReattach() => CleanupGrid();

    [Benchmark(OperationsPerInvoke = DetachReattachOperations)]
    public int DetachReattach()
    {
        var grid = _grid!;
        var model = grid.Model;

        for (var i = 0; i < DetachReattachOperations; ++i)
        {
            grid.Model = null;
            grid.UpdateLayout();
            grid.Model = model;
            grid.UpdateLayout();
        }

        return grid.RowsPresenter!.RealizedRows.Count;
    }

    private void CreateGrid(
        int rowCount,
        int columnCount,
        double cacheLength = 0,
        bool alwaysMeasureViewportChanges = false)
    {
        _items = new ObservableCollection<RowModel>(Enumerable.Range(0, rowCount)
            .Select(x => new RowModel(x, $"Item {x}")));

        Core.FlatTreeDataGridSource<RowModel> model;
        if (NeutralSource)
        {
            model = new Core.FlatTreeDataGridSource<RowModel>(_items);
            model.Columns.Add(new Core.Models.TextColumn<RowModel, int>("ID", x => x.Id, new Core.GridLength(80)));
            for (var i = 1; i < columnCount; ++i)
            {
                var column = i;
                model.Columns.Add(new Core.Models.TextColumn<RowModel, string>(
                    $"Column {column}", x => $"{x.Title}-{column}", new Core.GridLength(100)));
            }
        }
        else
        {
            model = new Core.FlatTreeDataGridSource<RowModel>(_items)
                .WithTextColumn("ID", x => x.Id, o => o.Width = new GridLength(80));
            for (var i = 1; i < columnCount; ++i)
            {
                var column = i;
                model.WithTextColumn($"Column {column}", x => $"{x.Title}-{column}", o => o.Width = new GridLength(100));
            }
        }

        _sourceLifetime = model;
        _grid = UnoBenchmarkHost.AcquireLoadedGrid(
            width: 800,
            height: 500,
            alwaysMeasure: alwaysMeasureViewportChanges,
            showColumnHeaders: false,
            rowHeight: 24);
        _grid.Model = model;
        _grid.UpdateLayout();

        _scroll = _grid.Scroll ?? throw new InvalidOperationException("TreeDataGrid ScrollViewer template part missing.");
        _scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
        _scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        _scroll.ChangeView(0, 0, null, true);
        _grid.RowsPresenter!.CacheLength = cacheLength;
        _grid.UpdateLayout();
        if (_grid.RowsPresenter.RealizedRows.Count == 0 || _scroll.ExtentHeight <= _scroll.ViewportHeight)
        {
            throw new InvalidOperationException(
                $"VirtualizationBenchmarks failed to initialize: loaded={_grid.IsLoaded}, rows={_grid.RowsPresenter.RealizedRows.Count}, extentH={_scroll.ExtentHeight}, vpH={_scroll.ViewportHeight}, extentW={_scroll.ExtentWidth}, vpW={_scroll.ViewportWidth}.");
        }
    }

    private void CleanupGrid()
    {
        if (_grid is not null)
        {
            _grid.Model = null;
            _grid.Source = null;
        }
        UnoBenchmarkHost.Clear();
        _sourceLifetime?.Dispose();
        _sourceLifetime = null;
        _grid = null;
        _scroll = null;
        _items = null;
    }

    private sealed record RowModel(int Id, string Title);
}

public sealed class AlwaysMeasureRowsPresenter : TreeDataGridRowsPresenter
{
    protected override bool NeedsMeasureForViewportChange(Rect measureViewport, Rect viewport) => true;
}
