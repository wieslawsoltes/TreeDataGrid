using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Controls.Uno;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using TreeDataGridDemo.Models;
using GridLength = Microsoft.UI.Xaml.GridLength;
using GridUnitType = Microsoft.UI.Xaml.GridUnitType;

namespace TreeDataGridUnoSample.Demo.ViewModels
{
    internal sealed class DisabledCellsPageViewModel : NotifyingBase
    {
        private bool _lockControlRows;

        public DisabledCellsPageViewModel()
        {
            Items = new ObservableCollection<AssaySample>
            {
                new("A1", "Donor Sample 01", AssayRowType.Sample, "CD4-FITC", 125.0, true),
                new("A2", "Donor Sample 02", AssayRowType.Sample, "CD8-PE", 142.5, true),
                new("A3", "Positive Control", AssayRowType.Control, "N/A (Control)", 100.0, true),
                new("A4", "Donor Sample 03", AssayRowType.Sample, "CD19-APC", 98.4, false),
                new("A5", "Buffer Blank", AssayRowType.Blank, "N/A (Blank)", 0.0, false),
                new("B1", "Donor Sample 04", AssayRowType.Sample, "CD45-PerCP", 210.0, true),
                new("B2", "Negative Control", AssayRowType.Control, "N/A (Control)", 50.0, true),
                new("B3", "Buffer Blank 2", AssayRowType.Blank, "N/A (Blank)", 0.0, false),
            };

            Source = new FlatTreeDataGridSource<AssaySample>(Items)
                .WithTextColumn("Well", x => x.WellId, o => o.Width = new GridLength(64))
                .WithTextColumn("Assay Row", x => x.Name, o => o.Width = new GridLength(1, GridUnitType.Star))
                .WithTextColumn("Type", x => x.RowTypeLabel, o => o.Width = new GridLength(90))
                .WithTextColumn(
                    "Marker (Selector)",
                    x => x.Marker,
                    o =>
                    {
                        o.Width = new GridLength(150);
                        o.BeginEditGestures = BeginEditGestures.Default | BeginEditGestures.Enter;
                        o.IsEnabledSelector = x => x.CanEditMarker;
                    })
                .WithTextColumn(
                    "Threshold (Binding)",
                    x => x.Threshold,
                    o =>
                    {
                        o.Width = new GridLength(145);
                        o.BeginEditGestures = BeginEditGestures.Default | BeginEditGestures.Enter;
                        o.IsEnabledBinding = new Binding { Path = new PropertyPath(nameof(AssaySample.CanEditThreshold)) };
                    })
                .WithCheckBoxColumn(
                    "QC Passed",
                    x => x.QcPassed,
                    o =>
                    {
                        o.Width = new GridLength(95);
                        o.IsEnabledSelector = x => x.CanToggleQc;
                    })
                .WithCheckBoxColumn(
                    "Locked",
                    x => x.IsLocked,
                    o => o.Width = new GridLength(80));
        }

        public ObservableCollection<AssaySample> Items { get; }

        public FlatTreeDataGridSource<AssaySample> Source { get; }

        public bool LockControlRows
        {
            get => _lockControlRows;
            set
            {
                if (_lockControlRows != value)
                {
                    _lockControlRows = value;
                    foreach (var item in Items)
                    {
                        if (item.RowType == AssayRowType.Control)
                            item.IsLocked = value;
                    }
                    RaisePropertyChanged();
                }
            }
        }

        public void CycleRowType(AssaySample? sample)
        {
            if (sample is null)
                return;

            sample.RowType = sample.RowType switch
            {
                AssayRowType.Sample => AssayRowType.Control,
                AssayRowType.Control => AssayRowType.Blank,
                _ => AssayRowType.Sample,
            };
        }

        public void ToggleAllLocks()
        {
            var next = Items.Count > 0 && !Items[0].IsLocked;
            foreach (var item in Items)
                item.IsLocked = next;
        }
    }
}
