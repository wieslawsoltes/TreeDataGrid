using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Data;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGridDemo.Models;

namespace TreeDataGridDemo.ViewModels;

internal class DisabledCellsPageViewModel : INotifyPropertyChanged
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
        {
            Columns =
            {
                new TextColumn<AssaySample, string>("Well", x => x.WellId, new GridLength(64)),
                new TextColumn<AssaySample, string>("Assay Row", x => x.Name, new GridLength(1, GridUnitType.Star)),
                new TextColumn<AssaySample, string>("Type", x => x.RowTypeLabel, new GridLength(90)),
                new TextColumn<AssaySample, string>(
                    "Marker (Selector)",
                    x => x.Marker,
                    (x, v) => x.Marker = v ?? string.Empty,
                    new GridLength(150),
                    new TextColumnOptions<AssaySample>
                    {
                        BeginEditGestures = BeginEditGestures.Default | BeginEditGestures.Enter,
                        IsEnabledSelector = x => x.CanEditMarker,
                    }),
                new TextColumn<AssaySample, double>(
                    "Threshold (Binding)",
                    x => x.Threshold,
                    (x, v) => x.Threshold = v,
                    new GridLength(145),
                    new TextColumnOptions<AssaySample>
                    {
                        BeginEditGestures = BeginEditGestures.Default | BeginEditGestures.Enter,
                        IsEnabledBinding = new Binding(nameof(AssaySample.CanEditThreshold)),
                    }),
                new CheckBoxColumn<AssaySample>(
                    "QC Passed",
                    x => x.QcPassed,
                    (x, v) => x.QcPassed = v,
                    new GridLength(95),
                    new CheckBoxColumnOptions<AssaySample>
                    {
                        IsEnabledSelector = x => x.CanToggleQc,
                    }),
                new CheckBoxColumn<AssaySample>(
                    "Locked",
                    x => x.IsLocked,
                    (x, v) => x.IsLocked = v,
                    new GridLength(80)),
            },
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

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
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LockControlRows)));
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

    private void RaisePropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
