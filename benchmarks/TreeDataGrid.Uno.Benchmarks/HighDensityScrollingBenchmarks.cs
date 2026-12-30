using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using TreeDataGrid.Controls.Uno;
using Core = global::TreeDataGrid.Abstractions;
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;

namespace TreeDataGridUnoBenchmarks;

[MemoryDiagnoser]
public class HighDensityScrollingBenchmarks
{
    private const int RowCount = 5_000;
    private const int ScrollSteps = 40;
    private const double ScrollStepPx = 120;

    private TreeDataGridControl? _grid;
    private ScrollViewer? _scroll;
    private Core.FlatTreeDataGridSource<HighDensityRow>? _source;

    [GlobalSetup]
    public void GlobalSetup()
    {
        var items = Enumerable.Range(0, RowCount)
            .Select(i => new HighDensityRow(i, $"Item {i:D5}", $"Category {i % 20}", i * 3.14, i % 3 == 0))
            .ToList();

        var badgeTemplate = UnoBenchmarkHost.LoadDataTemplate("<TextBlock Text=\"{Binding Category}\" />");

        _source = new Core.FlatTreeDataGridSource<HighDensityRow>(items)
            .WithRowNumberColumn("#", configure: o => o.Width = new GridLength(60))
            .WithTextColumn("Name", x => x.Name, o => o.Width = new GridLength(160))
            .WithTemplateColumn("Category", badgeTemplate, configure: o => o.Width = new GridLength(140))
            .WithTextColumn("Score", x => x.Score, o => o.Width = new GridLength(100))
            .WithCheckBoxColumn("Active", x => x.IsActive, o => o.Width = new GridLength(80));

        _grid = UnoBenchmarkHost.AcquireLoadedGrid(
            width: 600,
            height: 400,
            alwaysMeasure: false,
            showColumnHeaders: true,
            rowHeight: double.NaN);
        _grid.AreAlternatingRowsEnabled = true;
        _grid.GridLinesVisibility = TreeDataGridGridLinesVisibility.Horizontal;
        _grid.Source = _source;
        _grid.UpdateLayout();

        _scroll = _grid.Scroll;
        if (_scroll is not null)
        {
            _scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
            _scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        }
        _grid.UpdateLayout();
        if (_grid.RowsPresenter is null || _grid.RowsPresenter.RealizedRows.Count == 0 || _scroll is null || _scroll.ExtentHeight <= _scroll.ViewportHeight)
        {
            throw new System.InvalidOperationException(
                $"HighDensityScrollingBenchmarks failed to initialize: loaded={_grid.IsLoaded}, rows={_grid.RowsPresenter?.RealizedRows.Count}, extentH={_scroll?.ExtentHeight}, vpH={_scroll?.ViewportHeight}, vOff={_scroll?.VerticalOffset}.");
        }
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        if (_grid is not null) _grid.Source = null;
        UnoBenchmarkHost.Clear();
        _source?.Dispose();
        _grid = null;
        _scroll = null;
        _source = null;
    }

    [Benchmark(OperationsPerInvoke = ScrollSteps)]
    public int Scroll_5000_Mixed_Rows()
    {
        var scroll = _scroll!;
        var grid = _grid!;
        var presenter = grid.RowsPresenter!;
        var totalRealized = 0;

        scroll.ChangeView(0, 0, null, true);
        grid.UpdateLayout();

        for (var step = 1; step <= ScrollSteps; ++step)
        {
            scroll.ChangeView(0, step * ScrollStepPx, null, true);
            grid.UpdateLayout();
            totalRealized += presenter.RealizedRows.Count;
        }

        if (System.Math.Abs(scroll.VerticalOffset - ScrollSteps * ScrollStepPx) > 1.0)
            throw new System.InvalidOperationException($"HighDensityScrollingBenchmarks did not scroll: offset={scroll.VerticalOffset}, expected={ScrollSteps * ScrollStepPx}.");

        return totalRealized;
    }

    [Bindable]
    public sealed record HighDensityRow(int Id, string Name, string Category, double Score, bool IsActive);
}
