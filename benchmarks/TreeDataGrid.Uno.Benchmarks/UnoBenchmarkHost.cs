using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using TreeDataGrid.Controls.Uno;
using TreeDataGrid.Controls.Uno.Primitives;
using Windows.Foundation;
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;

namespace TreeDataGridUnoBenchmarks;

internal static class UnoBenchmarkHost
{
    private static Window? s_window;
    private static Grid? s_root;
    private static Border? s_stage;
    private static TreeDataGridControl? s_loadedGrid;
    private static TreeDataGridControl? s_loadedAlwaysMeasureGrid;

    public static Window Initialize()
    {
        if (s_window is not null)
            return s_window;

        s_stage = new Border
        {
            Width = 800,
            Height = 500,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            RequestedTheme = ElementTheme.Light,
        };

        s_loadedGrid = CreateDefaultGrid();
        s_loadedAlwaysMeasureGrid = CreateDefaultGrid();
        s_loadedAlwaysMeasureGrid.Template = LoadControlTemplate(
            """
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:tdg="using:TreeDataGrid.Controls.Uno"
                             xmlns:local="using:TreeDataGridUnoBenchmarks"
                             TargetType="tdg:TreeDataGrid">
              <ScrollViewer x:Name="PART_ScrollViewer"
                            HorizontalScrollMode="Enabled"
                            HorizontalScrollBarVisibility="Hidden"
                            VerticalScrollMode="Enabled"
                            VerticalScrollBarVisibility="Hidden">
                <local:AlwaysMeasureRowsPresenter x:Name="PART_RowsPresenter" />
              </ScrollViewer>
            </ControlTemplate>
            """);

        s_root = new Grid
        {
            Width = 800,
            Height = 500,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            RequestedTheme = ElementTheme.Light,
            Children =
            {
                s_loadedGrid,
                s_loadedAlwaysMeasureGrid,
                s_stage,
            },
        };

        s_window = new Window
        {
            Title = "TreeDataGrid Uno Benchmarks",
            Content = s_root,
        };
        s_window.Activate();
        return s_window;
    }

    public static async Task WaitReadyAsync()
    {
        var grid = LoadedGrid;
        var always = LoadedAlwaysMeasureGrid;
        for (var i = 0; i < 60; ++i)
        {
            s_root?.UpdateLayout();
            if (grid.IsLoaded && always.IsLoaded && s_stage!.IsLoaded)
                return;
            await Task.Delay(50);
        }

        throw new InvalidOperationException(
            $"UnoBenchmarkHost did not become loaded (grid={grid.IsLoaded}, always={always.IsLoaded}, stage={s_stage?.IsLoaded}).");
    }

    public static Border Stage => s_stage ?? throw new InvalidOperationException("UnoBenchmarkHost has not been initialized.");

    public static TreeDataGridControl LoadedGrid => s_loadedGrid ?? throw new InvalidOperationException("UnoBenchmarkHost has not been initialized.");

    public static TreeDataGridControl LoadedAlwaysMeasureGrid => s_loadedAlwaysMeasureGrid ?? throw new InvalidOperationException("UnoBenchmarkHost has not been initialized.");

    public static TreeDataGridControl AcquireLoadedGrid(
        double width = 800,
        double height = 500,
        bool alwaysMeasure = false,
        bool showColumnHeaders = false,
        double rowHeight = 24)
    {
        var grid = alwaysMeasure ? LoadedAlwaysMeasureGrid : LoadedGrid;
        var other = alwaysMeasure ? LoadedGrid : LoadedAlwaysMeasureGrid;
        other.Model = null;
        other.Source = null;
        other.Visibility = Visibility.Collapsed;

        s_stage!.Child = null;
        s_stage.Visibility = Visibility.Collapsed;

        grid.Model = null;
        grid.Source = null;
        grid.ElementFactory = new TreeDataGridElementFactory();
        grid.Width = width;
        grid.Height = height;
        grid.RowHeight = rowHeight;
        grid.ShowColumnHeaders = showColumnHeaders;
        grid.AreAlternatingRowsEnabled = false;
        grid.GridLinesVisibility = TreeDataGridGridLinesVisibility.None;
        grid.BorderThickness = new Thickness(0);
        grid.Visibility = Visibility.Visible;
        grid.UpdateLayout();
        return grid;
    }

    public static void ReleaseLoadedGrids()
    {
        if (s_loadedGrid is not null)
        {
            s_loadedGrid.Model = null;
            s_loadedGrid.Source = null;
            s_loadedGrid.Visibility = Visibility.Collapsed;
        }
        if (s_loadedAlwaysMeasureGrid is not null)
        {
            s_loadedAlwaysMeasureGrid.Model = null;
            s_loadedAlwaysMeasureGrid.Source = null;
            s_loadedAlwaysMeasureGrid.Visibility = Visibility.Collapsed;
        }
    }

    public static void Mount(UIElement content, double width = 800, double height = 500)
    {
        ReleaseLoadedGrids();
        var stage = Stage;
        stage.Visibility = Visibility.Visible;
        stage.Width = width;
        stage.Height = height;
        stage.Child = content;
        stage.UpdateLayout();
    }

    public static void Clear()
    {
        ReleaseLoadedGrids();
        if (s_stage is not null)
        {
            s_stage.Child = null;
            s_stage.UpdateLayout();
        }
    }

    public static void UpdateLayout() => s_root?.UpdateLayout();

    public static DataTemplate LoadDataTemplate(string xamlBody) =>
        (DataTemplate)XamlReader.Load(
            "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">"
            + xamlBody + "</DataTemplate>");

    public static ControlTemplate LoadControlTemplate(string xaml) =>
        (ControlTemplate)XamlReader.Load(xaml);

    private static TreeDataGridControl CreateDefaultGrid() => new()
    {
        Width = 800,
        Height = 500,
        RowHeight = 24,
        ShowColumnHeaders = false,
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top,
        BorderThickness = new Thickness(0),
        RequestedTheme = ElementTheme.Light,
    };
}
