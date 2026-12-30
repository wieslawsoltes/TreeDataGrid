using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TreeDataGrid.Abstractions;
using TreeDataGridDemo.Models;
using TreeDataGridUnoSample.Demo.ViewModels;
using TreeDataGrid.Controls.Uno;
using TreeDataGrid.Controls.Uno.Primitives;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;

namespace TreeDataGridUnoSample.Demo
{
    /// <summary>Uno counterpart of the Avalonia demo's MainWindow.</summary>
    public sealed partial class MainWindow : Page
    {
        private readonly DispatcherTimer _realizedCountTimer;

        // These view models are internal, so Uno cannot generate binding accessors for
        // them. Keep the properties the pages bind to in trimmed browser builds.
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(MainWindowViewModel))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(DeclarativeShowcasePageViewModel))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(DisabledCellsPageViewModel))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(CountriesPageViewModel))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(WikipediaPageViewModel))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(DragDropPageViewModel))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(TemplateColumnBugPageViewModel))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(TreeDataGridDemo.ViewModels.PeopleXamlPageViewModel))]
        public MainWindow()
        {
            InitializeComponent();
            DataContext = ViewModel = new MainWindowViewModel();

            // The Avalonia demo opens on Countries (TabItem IsSelected="True", index 4).
            tabs.SelectedIndex = int.TryParse(Environment.GetEnvironmentVariable("TDG_START_TAB"), out var startTab) ? startTab : 4;

            _realizedCountTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _realizedCountTimer.Tick += (_, _) => UpdateRealizedCount();
            Loaded += (_, _) => _realizedCountTimer.Start();
            Unloaded += (_, _) => _realizedCountTimer.Stop();
        }

        internal MainWindowViewModel ViewModel { get; }

        internal TabView Tabs => tabs;

        public void AddCountryClick(object sender, RoutedEventArgs e)
        {
            var country = new Country(
                countryTextBox.Text,
                regionTextBox.Text,
                int.TryParse(populationTextBox.Text, out var population) ? population : 0,
                int.TryParse(areaTextBox.Text, out var area) ? area : 0,
                0,
                0,
                null,
                null,
                int.TryParse(gdpTextBox.Text, out var gdp) ? gdp : 0,
                null,
                null,
                null,
                null);
            ViewModel.Countries.AddCountry(country);

            var index = ViewModel.Countries.Source.Rows.Count - 1;
            countries.RowsPresenter?.BringIntoView(index);
            countries.TryGetRow(index)?.Focus(FocusState.Programmatic);
        }

        public void RemoveCountryClick(object sender, RoutedEventArgs e)
        {
            ViewModel.Countries.RemoveSelected();
        }

        public void ClearCountrySortClick(object sender, RoutedEventArgs e)
        {
            ViewModel.Countries.ClearSort();
        }

        public void RefreshCountryFilterClick(object sender, RoutedEventArgs e)
        {
            ViewModel.Countries.RefreshFilter();
        }

        public void People_SelectionChanged(object? sender, TreeDataGridSelectionChangedEventArgs e)
        {
            var currentSelection = (sender as global::TreeDataGrid.Controls.Uno.TreeDataGrid)?.RowSelection?.SelectedItems
                .OfType<Person>()
                .Select(x => x.Name)
                .ToArray();

            peopleSelectionText.Text = currentSelection is { Length: > 0 }
                ? $"Selection: {string.Join(", ", currentSelection)}"
                : "Selection: none";
        }

        private void SelectedPath_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter)
            {
                ViewModel.Files.SelectedPath = ((TextBox)sender).Text;
            }
        }

        private void DragDrop_RowDragStarted(object? sender, TreeDataGridRowDragStartedEventArgs e)
        {
            foreach (DragDropItem i in e.Models)
            {
                if (!i.AllowDrag)
                    e.AllowedEffects = DataPackageOperation.None;
            }
        }

        private void DragDrop_RowDragOver(object? sender, TreeDataGridRowDragEventArgs e)
        {
            if (e.Position == TreeDataGridRowDropPosition.Inside &&
                e.TargetRow?.Model is DragDropItem i &&
                !i.AllowDrop)
                e.Inner.AcceptedOperation = DataPackageOperation.None;
        }

        private void UpdateRealizedCount()
        {
            var (treeDataGrid, textBlock) = tabs.SelectedIndex switch
            {
                0 => (declarativeShowcasePage.Grid, declarativeShowcasePage.RealizedCountTextBlock),
                // As in Avalonia, the People selection text also has the realized-count class.
                3 => (peopleXamlGrid, peopleSelectionText),
                4 => (countries, countriesRealizedCount),
                6 => (bringIntoViewNonUniformRowsGrid, bringIntoViewRealizedCount),
                7 => (fileViewer, filesRealizedCount),
                8 => (wikipedia, wikipediaRealizedCount),
                9 => (dragDrop, dragDropRealizedCount),
                _ => ((global::TreeDataGrid.Controls.Uno.TreeDataGrid?)null, (TextBlock?)null),
            };
            var rows = treeDataGrid?.RowsPresenter;
            if (rows is null || textBlock is null)
                return;

            var realizedRowCount = rows.GetRealizedElements().Count();
            var unrealizedRowCount = VisualTreeHelper.GetChildrenCount(rows) - realizedRowCount;
            textBlock.Text = $"{realizedRowCount} rows realized ({unrealizedRowCount} unrealized)";
        }

        private void BringIntoViewNonUniformRows_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var treeDataGrid = bringIntoViewNonUniformRowsGrid;

            if (e.AddedItems.Count > 0)
            {
                var item = e.AddedItems[0];
                var source = treeDataGrid.Source;
                if (item is null || source is null)
                    return;
                var rowIndex = source.FindDisplayedRowIndex(item);

                DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
                {
                    if (rowIndex >= 0)
                        treeDataGrid.RowsPresenter?.BringIntoView(rowIndex);
                });
            }
        }
    }
}
