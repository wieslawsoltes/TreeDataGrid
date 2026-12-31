using System;
using System.Collections.ObjectModel;
using System.Linq;
using BenchmarkDotNet.Attributes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TreeDataGrid.Controls.Uno;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using TreeDataGrid.Controls.Uno.Primitives;
using Windows.Foundation;
using Core = global::TreeDataGrid.Abstractions;
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;

namespace TreeDataGridUnoBenchmarks;

[MemoryDiagnoser]
public class FirstLayoutBenchmarks
{
    private const int FirstLayoutOperations = 8;
    private Core.FlatTreeDataGridSource<RowModel>[]? _sources;
    private TreeDataGridControl? _grid;

    [Params(ColumnLayout.Fixed, ColumnLayout.Auto, ColumnLayout.Star, ColumnLayout.Mixed)]
    public ColumnLayout Layout { get; set; }

    [Params(0.0, 0.5)]
    public double CacheLength { get; set; }

    [IterationSetup]
    public void IterationSetup()
    {
        _sources = new Core.FlatTreeDataGridSource<RowModel>[FirstLayoutOperations];
        for (var i = 0; i < FirstLayoutOperations; ++i)
            _sources[i] = CreateSource();

        _grid = UnoBenchmarkHost.AcquireLoadedGrid(
            width: 800,
            height: 500,
            alwaysMeasure: false,
            showColumnHeaders: true,
            rowHeight: 24);
        _grid.ElementFactory = new SyntheticElementFactory();
        _grid.RowsPresenter!.CacheLength = CacheLength;
    }

    [IterationCleanup]
    public void IterationCleanup()
    {
        if (_grid is not null)
        {
            _grid.Model = null;
            _grid.ElementFactory = new TreeDataGridElementFactory();
        }
        UnoBenchmarkHost.Clear();
        if (_sources is not null)
        {
            foreach (var source in _sources)
                source.Dispose();
        }
        _grid = null;
        _sources = null;
    }

    [Benchmark(OperationsPerInvoke = FirstLayoutOperations)]
    public int ResolvedWidthConstraint()
    {
        var grid = _grid!;
        var sources = _sources!;
        var checksum = 0;

        for (var operation = 0; operation < FirstLayoutOperations; ++operation)
        {
            grid.Model = null;
            grid.UpdateLayout();
            grid.Model = sources[operation];
            grid.UpdateLayout();

            var realized = grid.RowsPresenter!.RealizedRows.Count;
            if (realized == 0)
                throw new InvalidOperationException("FirstLayoutBenchmarks realized 0 rows.");
            checksum += realized;

            var columns = grid.Columns!;
            for (var i = 0; i < columns.Count; ++i)
                checksum += (int)columns[i].ActualWidth;
        }

        return checksum;
    }

    private Core.FlatTreeDataGridSource<RowModel> CreateSource()
    {
        var items = new ObservableCollection<RowModel>(Enumerable.Range(0, 1_000)
            .Select(x => new RowModel(x, $"Item {x}{new string('x', x % 20)}")));
        var source = new Core.FlatTreeDataGridSource<RowModel>(items);

        for (var i = 0; i < 6; ++i)
        {
            var column = i;
            source.Columns.Add(new Core.Models.TextColumn<RowModel, string>(
                $"Column {column}",
                x => $"{x.Title}-{column}",
                GetCoreWidth(Layout, column)));
        }

        return source;
    }

    private static Core.GridLength GetCoreWidth(ColumnLayout layout, int index)
    {
        return layout switch
        {
            ColumnLayout.Fixed => new Core.GridLength(124),
            ColumnLayout.Auto => Core.GridLength.Auto,
            ColumnLayout.Star => new Core.GridLength(1, Core.GridUnitType.Star),
            ColumnLayout.Mixed => (index % 3) switch
            {
                0 => Core.GridLength.Auto,
                1 => new Core.GridLength(1, Core.GridUnitType.Star),
                _ => new Core.GridLength(124),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(layout)),
        };
    }

    public enum ColumnLayout
    {
        Fixed,
        Auto,
        Star,
        Mixed,
    }

    private sealed class SyntheticElementFactory : TreeDataGridElementFactory
    {
        protected override Control CreateElement(object? data)
        {
            return data switch
            {
                ICell => new SyntheticTextCell(),
                IColumn => new SyntheticColumnHeader(),
                _ => base.CreateElement(data),
            };
        }

        protected override string GetDataRecycleKey(object? data)
        {
            return data switch
            {
                ICell => "synthetic-cell",
                IColumn => "synthetic-header",
                _ => base.GetDataRecycleKey(data),
            };
        }

        protected override string GetElementRecycleKey(Control element)
        {
            return element switch
            {
                SyntheticTextCell => "synthetic-cell",
                SyntheticColumnHeader => "synthetic-header",
                _ => base.GetElementRecycleKey(element),
            };
        }
    }

    private sealed class SyntheticTextCell : TreeDataGridTextCell
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            var width = ((Value?.Length ?? 0) * 4) + 8;
            return new Size(Math.Min(width, availableSize.Width), 24);
        }
    }

    private sealed class SyntheticColumnHeader : TreeDataGridColumnHeader
    {
        protected override Size MeasureOverride(Size availableSize)
        {
            var width = ((Header?.ToString()?.Length ?? 0) * 4) + 8;
            return new Size(Math.Min(width, availableSize.Width), 24);
        }
    }

    private sealed record RowModel(int Id, string Title);
}
