using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TreeDataGridDemo.Models;

public enum AssayRowType
{
    Sample,
    Control,
    Blank,
}

public partial class AssaySample : INotifyPropertyChanged
{
    private AssayRowType _rowType;
    private string _marker;
    private double _threshold;
    private bool _qcPassed;
    private bool _isLocked;

    public AssaySample(string wellId, string name, AssayRowType rowType, string marker, double threshold, bool qcPassed)
    {
        WellId = wellId;
        Name = name;
        _rowType = rowType;
        _marker = marker;
        _threshold = threshold;
        _qcPassed = qcPassed;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string WellId { get; }
    public string Name { get; }

    public AssayRowType RowType
    {
        get => _rowType;
        set
        {
            if (_rowType != value)
            {
                _rowType = value;
                RaisePropertyChanged();
                RaisePropertyChanged(nameof(RowTypeLabel));
                RaisePropertyChanged(nameof(CanEditMarker));
                RaisePropertyChanged(nameof(CanEditThreshold));
                RaisePropertyChanged(nameof(CanToggleQc));
            }
        }
    }

    public string RowTypeLabel => RowType.ToString();

    public string Marker
    {
        get => _marker;
        set
        {
            if (_marker != value)
            {
                _marker = value;
                RaisePropertyChanged();
            }
        }
    }

    public double Threshold
    {
        get => _threshold;
        set
        {
            if (!_threshold.Equals(value))
            {
                _threshold = value;
                RaisePropertyChanged();
            }
        }
    }

    public bool QcPassed
    {
        get => _qcPassed;
        set
        {
            if (_qcPassed != value)
            {
                _qcPassed = value;
                RaisePropertyChanged();
            }
        }
    }

    public bool IsLocked
    {
        get => _isLocked;
        set
        {
            if (_isLocked != value)
            {
                _isLocked = value;
                RaisePropertyChanged();
                RaisePropertyChanged(nameof(CanEditMarker));
                RaisePropertyChanged(nameof(CanEditThreshold));
                RaisePropertyChanged(nameof(CanToggleQc));
            }
        }
    }

    public bool CanEditMarker => RowType == AssayRowType.Sample && !IsLocked;
    public bool CanEditThreshold => RowType != AssayRowType.Blank && !IsLocked;
    public bool CanToggleQc => RowType != AssayRowType.Blank && !IsLocked;

    private void RaisePropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
