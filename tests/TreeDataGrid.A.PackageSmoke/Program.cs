using System;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using TreeDataGrid.Abstractions.Models;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

AppBuilder.Configure<Application>()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions())
    .SetupWithoutStarting();

var source = new global::TreeDataGrid.Abstractions.FlatTreeDataGridSource<Row>([new Row("TreeDataGrid.A")])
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
if (typeof(global::TreeDataGrid.Abstractions.FlatTreeDataGridSource<>).Assembly.GetName().Name != "TreeDataGrid.Abstractions")
    throw new InvalidOperationException("TreeDataGrid.Abstractions was not resolved transitively.");

var theme = AvaloniaXamlLoader.Load(
    new Uri("avares://TreeDataGrid.A/Themes/Fluent.axaml"));
if (theme is not Styles)
    throw new InvalidOperationException("The TreeDataGrid.A theme did not load as styles.");

Console.WriteLine("TreeDataGrid.A package smoke test passed.");

internal sealed record Row(string Name);
