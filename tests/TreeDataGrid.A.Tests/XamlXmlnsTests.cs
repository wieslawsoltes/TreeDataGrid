using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Metadata;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests
{
    public class XamlXmlnsTests
    {
        [AvaloniaFact]
        public void Compiled_Xaml_Loads_Project_And_Default_Xmlns()
        {
            var view = new ProjectXmlnsView();

            var projectGrid = Assert.IsType<TreeDataGridControl>(view.FindControl<TreeDataGridControl>("ProjectXmlnsGrid"));
            Assert.Equal(TreeDataGridSelectionMode.Row | TreeDataGridSelectionMode.Multiple, projectGrid.SelectionMode);
            Assert.Equal(2, projectGrid.ColumnDefinitions.Count);
            Assert.IsType<TreeDataGridTextColumn>(projectGrid.ColumnDefinitions[0]);
            Assert.IsType<TreeDataGridCheckBoxColumn>(projectGrid.ColumnDefinitions[1]);

            projectGrid.ItemsSource = new ObservableCollection<SampleItem>
            {
                new("Alpha", true),
                new("Beta", false),
            };

            Assert.NotNull(projectGrid.Source);
            Assert.Equal(2, projectGrid.Columns?.Count);
            Assert.Equal(2, projectGrid.Rows?.Count);

            var row = Assert.IsType<TreeDataGridRow>(view.FindControl<TreeDataGridRow>("ProjectXmlnsRow"));
            Assert.NotNull(row);

            var defaultGrid = Assert.IsType<TreeDataGridControl>(view.FindControl<TreeDataGridControl>("DefaultXmlnsGrid"));
            Assert.Single(defaultGrid.ColumnDefinitions);
            Assert.IsType<TreeDataGridTextColumn>(defaultGrid.ColumnDefinitions[0]);
        }

        [Fact]
        public void Assembly_Declares_Project_Xmlns_Prefix_And_Definitions()
        {
            var assembly = typeof(TreeDataGridControl).Assembly;
            var definitions = assembly.GetCustomAttributes<XmlnsDefinitionAttribute>().ToList();
            var prefixes = assembly.GetCustomAttributes<XmlnsPrefixAttribute>().ToList();

            Assert.Contains(definitions, d =>
                d.XmlNamespace == "https://github.com/wieslawsoltes/TreeDataGrid" &&
                d.ClrNamespace == "TreeDataGrid.Controls.A");
            Assert.Contains(definitions, d =>
                d.XmlNamespace == "https://github.com/wieslawsoltes/TreeDataGrid" &&
                d.ClrNamespace == "TreeDataGrid.Controls.A.Primitives");
            Assert.Contains(prefixes, p =>
                p.XmlNamespace == "https://github.com/wieslawsoltes/TreeDataGrid" &&
                p.Prefix == "tdg");
        }

        private sealed record SampleItem(string Name, bool IsActive);
    }
}
