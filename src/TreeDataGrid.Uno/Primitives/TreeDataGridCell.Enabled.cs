using System;
using System.ComponentModel;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using TreeDataGrid.Controls.Uno.Presentation;

namespace TreeDataGrid.Controls.Uno.Primitives;

public partial class TreeDataGridCell
{
    private CellEnabledState? _enabledState;

    private void AttachCellEnabledState(CellColumn? column, object? rowModel)
    {
        if (UsesInnerCellControl)
        {
            DetachCellEnabledState();
            return;
        }

        AttachCellEnabledState(column as IColumnCellEnabledProvider, rowModel);
    }

    internal void AttachCellEnabledState(IColumnCellEnabledProvider? provider, object? rowModel)
    {
        if (provider is null || !provider.HasCellEnabledState)
        {
            DetachCellEnabledState();
            return;
        }

        var state = _enabledState ??= new CellEnabledState(this);
        state.Attach(provider, rowModel);
    }

    private void DetachCellEnabledState()
    {
        _enabledState?.Detach();
    }

    private sealed class CellEnabledState
    {
        private readonly TreeDataGridCell _cell;
        private IColumnCellEnabledProvider? _provider;
        private object? _rowModel;
        private INotifyPropertyChanged? _inpc;
        private PropertyChangedEventHandler? _inpcHandler;
        private NativeColumnBinding? _binding;
        private Binding? _bindingSource;
        private bool _appliedDisabled;

        public CellEnabledState(TreeDataGridCell cell) => _cell = cell;

        public void Attach(IColumnCellEnabledProvider provider, object? rowModel)
        {
            _provider = provider;
            _rowModel = rowModel;

            // Subscribe INPC on rowModel if selector is present.
            var nextInpc = provider.HasCellEnabledSelector ? rowModel as INotifyPropertyChanged : null;
            if (!ReferenceEquals(_inpc, nextInpc))
            {
                if (_inpc is not null && _inpcHandler is not null)
                    _inpc.PropertyChanged -= _inpcHandler;
                _inpc = nextInpc;
                if (_inpc is not null)
                    _inpc.PropertyChanged += _inpcHandler ??= OnRowPropertyChanged;
            }

            // Manage NativeColumnBinding when IsEnabledBinding is configured.
            var binding = provider.CellEnabledBinding;
            if (!ReferenceEquals(_bindingSource, binding))
            {
                _binding?.Dispose();
                _binding = null;
                _bindingSource = binding;
                if (binding is not null)
                    _binding = new NativeColumnBinding(binding, EvaluateAndApply);
            }

            if (_binding is not null)
            {
                if (rowModel is not null)
                    _binding.Retarget(rowModel);
                else
                    _binding.Suspend();
            }

            EvaluateAndApply();
        }

        public void Detach()
        {
            if (_inpc is not null && _inpcHandler is not null)
                _inpc.PropertyChanged -= _inpcHandler;
            _inpc = null;
            _provider = null;
            _rowModel = null;
            _binding?.Suspend();

            if (_appliedDisabled)
            {
                _appliedDisabled = false;
                _cell.ClearValue(IsEnabledProperty);
                _cell.UpdateCheckBoxEnabled();
                _cell.UpdateState();
            }
        }

        private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_cell._unrealizing || !ReferenceEquals(sender, _rowModel))
                return;
            EvaluateAndApply();
        }

        private void EvaluateAndApply()
        {
            if (_cell._unrealizing || _provider is not { } provider)
                return;

            var enabled = provider.EvaluateCellEnabled(_rowModel);
            if (enabled && _binding is not null)
            {
                var raw = _binding.Value;
                if (raw is bool b)
                    enabled = b;
                else if (raw is not null)
                {
                    try { enabled = Convert.ToBoolean(raw, CultureInfo.CurrentCulture); }
                    catch { enabled = true; }
                }
            }

            if (!enabled)
            {
                if (_cell.IsEditing)
                    _cell.CancelEdit();
                if (!_appliedDisabled || _cell.IsEnabled)
                {
                    _appliedDisabled = true;
                    _cell.IsEnabled = false;
                    _cell.UpdateCheckBoxEnabled();
                    _cell.UpdateState();
                }
            }
            else if (_appliedDisabled)
            {
                _appliedDisabled = false;
                _cell.ClearValue(IsEnabledProperty);
                _cell.UpdateCheckBoxEnabled();
                _cell.UpdateState();
            }
        }
    }
}
