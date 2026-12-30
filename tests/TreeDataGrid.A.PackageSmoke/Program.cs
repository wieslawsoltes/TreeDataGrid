using System;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using TreeDataGridCore.Models;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

AppBuilder.Configure<Application>()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions())
    .SetupWithoutStarting();

var source = new TreeDataGridCore.FlatTreeDataGridSource<Row>(new[] { new Row("TreeDataGrid.A") })
{
    Columns =
    {
        new TextColumn<Row, string>("Name", row => row.Name),
    },
};
var grid = new TreeDataGridControl { Model = source };

if (!ReferenceEquals(grid.Model, source))
    throw new InvalidOperationException("The UI control did not accept the Core model.");
if (typeof(TreeDataGridControl).Assembly.GetName().Name != "TreeDataGrid.A")
    throw new InvalidOperationException("Expected TreeDataGrid.A assembly.");
if (typeof(TreeDataGridCore.FlatTreeDataGridSource<>).Assembly.GetName().Name != "TreeDataGrid.Core")
    throw new InvalidOperationException("TreeDataGrid.Core was not resolved transitively.");

var theme = AvaloniaXamlLoader.Load(
    new Uri("avares://TreeDataGrid.A/Themes/Fluent.axaml"));
if (theme is not Styles)
    throw new InvalidOperationException("The TreeDataGrid.A theme did not load as styles.");

Console.WriteLine("TreeDataGrid.A package smoke test passed.");

internal sealed record Row(string Name);
