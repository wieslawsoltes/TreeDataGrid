using System.Diagnostics.CodeAnalysis;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TreeDataGridDemo.Models;
using TreeDataGridUnoSample.Demo.ViewModels;
using TreeDataGridControl = global::TreeDataGrid.Controls.Uno.TreeDataGrid;

namespace TreeDataGridUnoSample.Demo.Views
{
    public sealed partial class DisabledCellsPage : UserControl
    {
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(DisabledCellsPageViewModel))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicProperties, typeof(AssaySample))]
        public DisabledCellsPage()
        {
            InitializeComponent();
        }

        internal TreeDataGridControl CodeBehindTreeDataGrid => CodeBehindGrid;

        internal TreeDataGridControl DeclarativeTreeDataGrid => DeclarativeGrid;

        private void CycleSelectedRowTypeClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is not DisabledCellsPageViewModel vm)
                return;

            var selected = CodeBehindGrid.SelectedItem as AssaySample
                ?? DeclarativeGrid.SelectedItem as AssaySample
                ?? (vm.Items.Count > 0 ? vm.Items[0] : null);
            vm.CycleRowType(selected);
        }

        private void ToggleAllLocksClick(object sender, RoutedEventArgs e)
        {
            if (DataContext is DisabledCellsPageViewModel vm)
                vm.ToggleAllLocks();
        }
    }
}
