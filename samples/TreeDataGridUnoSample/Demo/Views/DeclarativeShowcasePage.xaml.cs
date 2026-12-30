using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TreeDataGrid.Controls.Uno;
using TreeDataGridDemo.Models;
using TreeDataGridUnoSample.Demo.ViewModels;
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;

namespace TreeDataGridUnoSample.Demo.Views
{
    public sealed partial class DeclarativeShowcasePage : UserControl
    {
        private DeclarativeShowcasePageViewModel? _subscribedViewModel;

        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(DeclarativeShowcasePageViewModel))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(ShowcaseTaskItem))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(ShowcaseCategoryInfo))]
        public DeclarativeShowcasePage()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Unloaded += OnUnloaded;
            SyncViewModelSubscription();
        }

        internal TreeDataGridControl Grid => ShowcaseGrid;

        internal TextBlock RealizedCountTextBlock => RealizedCountText;

        private DeclarativeShowcasePageViewModel? ViewModel => DataContext as DeclarativeShowcasePageViewModel;

        private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
        {
            SyncViewModelSubscription();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_subscribedViewModel is not null)
            {
                _subscribedViewModel.PropertyChanged -= OnViewModelPropertyChanged;
                _subscribedViewModel = null;
            }
        }

        private void SyncViewModelSubscription()
        {
            var next = ViewModel;
            if (ReferenceEquals(_subscribedViewModel, next))
                return;

            if (_subscribedViewModel is not null)
                _subscribedViewModel.PropertyChanged -= OnViewModelPropertyChanged;

            _subscribedViewModel = next;
            if (_subscribedViewModel is not null)
            {
                _subscribedViewModel.PropertyChanged += OnViewModelPropertyChanged;
                ApplyLiveColumnProperties(_subscribedViewModel);
            }
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (sender is not DeclarativeShowcasePageViewModel vm)
                return;

            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(DeclarativeShowcasePageViewModel.OwnerColumnHeader))
                OwnerColumn.Header = vm.OwnerColumnHeader;
            if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(DeclarativeShowcasePageViewModel.ShowCategoryColumn))
                CategoryColumn.IsVisible = vm.ShowCategoryColumn;
        }

        private void ApplyLiveColumnProperties(DeclarativeShowcasePageViewModel vm)
        {
            OwnerColumn.Header = vm.OwnerColumnHeader;
            CategoryColumn.IsVisible = vm.ShowCategoryColumn;
        }

        private void ToggleOwnerHeaderClick(object sender, RoutedEventArgs e)
        {
            ViewModel?.ToggleOwnerHeader();
        }

        private void SelectTopThreeClick(object sender, RoutedEventArgs e)
        {
            ViewModel?.SelectTopThree();
        }

        private void ClearSortClick(object sender, RoutedEventArgs e)
        {
            ShowcaseGrid.ClearSort();
            if (ViewModel is { } vm)
                vm.LastSortLog = "Cleared sort via TreeDataGrid.ClearSort()";
        }

        private void ScrollToFirstClick(object sender, RoutedEventArgs e)
        {
            ScrollToId(1);
        }

        private void ScrollToItem200Click(object sender, RoutedEventArgs e)
        {
            ScrollToId(200);
        }

        private void ScrollToId(int id)
        {
            var item = ViewModel?.GetItemById(id);
            if (item is not null)
                ShowcaseGrid.ScrollIntoView(item, focusRow: true);
        }

        private void ShowcaseGrid_ColumnSorting(object? sender, TreeDataGridColumnSortingEventArgs e)
        {
            ViewModel?.RecordColumnSorting(e);
        }

        private void TogglePinRowButtonClick(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { DataContext: ShowcaseTaskItem item })
                ViewModel?.TogglePinCommand.Execute(item);
        }
    }
}
