using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Threading;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGridBenchmarks;

[MemoryDiagnoser]
[SimpleJob(RuntimeMoniker.Net80, warmupCount: 3, iterationCount: 6)]
public class HighDensityScrollingBenchmarks
{
    private const int RowCount = 5_000;
    private const int ScrollSteps = 40;
    private const double ScrollStepPx = 120;

    private Window? _window;
    private TreeDataGridControl? _grid;
    private ScrollViewer? _scroll;
    private FlatTreeDataGridSource<HighDensityRow>? _source;

    [GlobalSetup]
    public void GlobalSetup()
    {
        if (Application.Current is null)
        {
            AppBuilder.Configure<BenchmarkApplication>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true })
                .SetupWithoutStarting();
        }

        var items = Enumerable.Range(0, RowCount)
            .Select(i => new HighDensityRow(i, $"Item {i:D5}", $"Category {i % 20}", i * 3.14, i % 3 == 0))
            .ToList();

        var badgeTemplate = new FuncDataTemplate<HighDensityRow>((_, _) =>
        {
            var tb = new TextBlock();
            tb.Bind(TextBlock.TextProperty, new Binding(nameof(HighDensityRow.Category)));
            return tb;
        }, supportsRecycling: true);

        _source = new FlatTreeDataGridSource<HighDensityRow>(items)
        {
            Columns =
            {
                new RowNumberColumn<HighDensityRow>("#", new GridLength(60)),
                new TextColumn<HighDensityRow, string>("Name", x => x.Name, new GridLength(160)),
                new TemplateColumn<HighDensityRow>("Category", badgeTemplate, width: new GridLength(140)),
                new TextColumn<HighDensityRow, double>("Score", x => x.Score, new GridLength(100)),
                new CheckBoxColumn<HighDensityRow>("Active", x => x.IsActive, width: new GridLength(80)),
            },
        };

        _grid = new TreeDataGridControl
        {
            Source = _source,
            AreAlternatingRowsEnabled = true,
            GridLinesVisibility = TreeDataGridGridLinesVisibility.Horizontal,
        };

        _window = new Window
        {
            Width = 600,
            Height = 400,
            Template = new FuncControlTemplate<Window>((w, _) => new ContentPresenter
            {
                [!ContentPresenter.ContentProperty] = w[!ContentControl.ContentProperty],
            }),
            Styles =
            {
                new Style(x => x.OfType<ScrollViewer>())
                {
                    Setters =
                    {
                        new Setter(TemplatedControl.TemplateProperty, new FuncControlTemplate<ScrollViewer>((sv, ns) =>
                            new ScrollContentPresenter
                            {
                                Name = "PART_ContentPresenter",
                                [~ContentPresenter.ContentProperty] = sv[~ContentControl.ContentProperty],
                                [~~ScrollContentPresenter.OffsetProperty] = sv[~~ScrollViewer.OffsetProperty],
                            }.RegisterInNameScope(ns))),
                    },
                },
            },
            Content = _grid,
        };

        _window.Show();
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        _scroll = _grid.Scroll as ScrollViewer;
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        _window?.Close();
        _source?.Dispose();
        _window = null;
        _grid = null;
        _scroll = null;
        _source = null;
    }

    [Benchmark(OperationsPerInvoke = ScrollSteps)]
    public int Scroll_5000_Mixed_Rows()
    {
        var scroll = _scroll!;
        var window = _window!;
        var grid = _grid!;
        var totalRealized = 0;

        scroll.Offset = default;
        window.UpdateLayout();

        for (var step = 1; step <= ScrollSteps; ++step)
        {
            scroll.Offset = new Vector(0, step * ScrollStepPx);
            window.UpdateLayout();
            totalRealized += grid.RowsPresenter!.RealizedElements.Count;
        }

        return totalRealized;
    }

    private sealed record HighDensityRow(int Id, string Name, string Category, double Score, bool IsActive);

    private sealed class BenchmarkApplication : Application
    {
        public override void Initialize()
        {
            Styles.Add(new StyleInclude(new Uri("avares://TreeDataGrid.A/"))
            {
                Source = new Uri("avares://TreeDataGrid.A/Themes/Generic.axaml"),
            });
        }
    }
}
