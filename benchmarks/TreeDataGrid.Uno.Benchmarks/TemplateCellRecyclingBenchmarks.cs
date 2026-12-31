using BenchmarkDotNet.Attributes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using TreeDataGrid.Controls.Uno.Primitives;

namespace TreeDataGridUnoBenchmarks;

[MemoryDiagnoser]
public class TemplateCellRecyclingBenchmarks
{
    private const int OperationCount = 1_000;

    private Border? _host;
    private TreeDataGridTemplateCell? _cell;
    private TreeDataGridElementFactory? _factory;
    private TemplateCell? _firstModel;
    private TemplateCell? _secondModel;

    [GlobalSetup]
    public void GlobalSetup()
    {
        var firstTemplate = UnoBenchmarkHost.LoadDataTemplate("<TextBlock />");
        var secondTemplate = UnoBenchmarkHost.LoadDataTemplate("<Border />");

        _firstModel = new TemplateCell(new object(), _ => firstTemplate, null, null);
        _secondModel = new TemplateCell(new object(), _ => secondTemplate, null, null);
        _factory = new TreeDataGridElementFactory();
        _cell = new TreeDataGridTemplateCell();
        _host = new Border { Child = _cell };

        UnoBenchmarkHost.Mount(_host, 400, 100);
        _cell.Realize(_factory, null, _firstModel, 0, 0);
        _host.UpdateLayout();
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        UnoBenchmarkHost.Clear();
        _host = null;
        _cell = null;
        _factory = null;
        _firstModel = null;
        _secondModel = null;
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = OperationCount)]
    public DataTemplate? SameTemplateProvider()
    {
        var cell = _cell!;
        var factory = _factory!;
        var host = _host!;
        var model = _firstModel!;

        for (var i = 0; i < OperationCount; ++i)
        {
            host.Child = null;
            cell.Unrealize();
            cell.Realize(factory, null, model, 0, 0);
            host.Child = cell;
        }

        return cell.ContentTemplate;
    }

    [Benchmark(OperationsPerInvoke = OperationCount)]
    public DataTemplate? AlternatingTemplateProviders()
    {
        var cell = _cell!;
        var factory = _factory!;
        var host = _host!;
        var firstModel = _firstModel!;
        var secondModel = _secondModel!;

        for (var i = 0; i < OperationCount; ++i)
        {
            var useSecondTemplate = (i & 1) == 0;

            host.Child = null;
            cell.Unrealize();
            cell.Realize(factory, null, useSecondTemplate ? secondModel : firstModel,
                useSecondTemplate ? 3 : 0, 0);
            host.Child = cell;
        }

        return cell.ContentTemplate;
    }
}
