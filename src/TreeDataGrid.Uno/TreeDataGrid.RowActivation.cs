using System;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Controls.Uno.Primitives;

namespace TreeDataGrid.Controls.Uno;

public partial class TreeDataGrid
{
    public static readonly DependencyProperty IgnoreRowActivationProperty = DependencyProperty.RegisterAttached(
        "IgnoreRowActivation", typeof(bool), typeof(TreeDataGrid),
        new PropertyMetadata(false));

    public static readonly DependencyProperty RowActivationGesturesProperty = DependencyProperty.Register(
        nameof(RowActivationGestures), typeof(TreeDataGridRowActivationGestures), typeof(TreeDataGrid),
        new PropertyMetadata(TreeDataGridRowActivationGestures.Default));

    public static readonly DependencyProperty RowActivationCommandProperty = DependencyProperty.Register(
        nameof(RowActivationCommand), typeof(ICommand), typeof(TreeDataGrid),
        new PropertyMetadata(null));

    public static readonly DependencyProperty RowActivationCommandParameterProperty = DependencyProperty.Register(
        nameof(RowActivationCommandParameter), typeof(object), typeof(TreeDataGrid),
        new PropertyMetadata(null));

    public static bool GetIgnoreRowActivation(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IgnoreRowActivationProperty);
    }

    public static void SetIgnoreRowActivation(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IgnoreRowActivationProperty, value);
    }

    public TreeDataGridRowActivationGestures RowActivationGestures
    {
        get => (TreeDataGridRowActivationGestures)GetValue(RowActivationGesturesProperty);
        set => SetValue(RowActivationGesturesProperty, value);
    }

    public ICommand? RowActivationCommand
    {
        get => (ICommand?)GetValue(RowActivationCommandProperty);
        set => SetValue(RowActivationCommandProperty, value);
    }

    public object? RowActivationCommandParameter
    {
        get => GetValue(RowActivationCommandParameterProperty);
        set => SetValue(RowActivationCommandParameterProperty, value);
    }

    public event EventHandler<TreeDataGridRowActivatedEventArgs>? RowActivated;

    public bool ActivateRow(int rowIndex, TreeDataGridRowActivationTrigger trigger = TreeDataGridRowActivationTrigger.Programmatic)
    {
        if (_presentation is not { } presentation || (uint)rowIndex >= (uint)presentation.Rows.Count)
            return false;

        var row = TryGetRow(rowIndex);
        return RaiseRowActivated(rowIndex, row, trigger);
    }

    private bool RaiseRowActivated(int rowIndex, TreeDataGridRow? row, TreeDataGridRowActivationTrigger trigger)
    {
        if (_presentation is not { } presentation || (uint)rowIndex >= (uint)presentation.Rows.Count)
            return false;

        var hasHandlers = RowActivated is not null;
        var command = RowActivationCommand;
        if (!hasHandlers && command is null)
            return false;

        var modelIndexPath = presentation.Rows.RowIndexToModelIndex(rowIndex);
        var model = row?.Model ?? presentation.Rows[rowIndex].Model;
        var args = new TreeDataGridRowActivatedEventArgs(row, rowIndex, modelIndexPath, model, trigger);

        RowActivated?.Invoke(this, args);

        if (!args.Handled && command is not null)
        {
            var parameter = ReadLocalValue(RowActivationCommandParameterProperty) != DependencyProperty.UnsetValue
                ? RowActivationCommandParameter
                : model;
            if (command.CanExecute(parameter))
            {
                command.Execute(parameter);
                return true;
            }
        }

        return hasHandlers || args.Handled;
    }

    internal void OnKeyboardNavigationRowChanged(int rowIndex)
    {
        if (!RowActivationGestures.HasFlag(TreeDataGridRowActivationGestures.KeyboardNavigation) ||
            rowIndex < 0 ||
            GetIgnoreRowActivation(this))
        {
            return;
        }

        var row = TryGetRow(rowIndex);
        if (row is not null && GetIgnoreRowActivation(row))
            return;

        RaiseRowActivated(rowIndex, row, TreeDataGridRowActivationTrigger.KeyboardNavigation);
    }

    private bool TryActivateRowFromPointer(DependencyObject? source, TreeDataGridRowActivationTrigger trigger)
    {
        if (_presentation is null || !TryGetRow(source, out var row))
            return false;

        if (ShouldSuppressRowActivation(source, row))
            return false;

        return RaiseRowActivated(row.RowIndex, row, trigger);
    }

    private bool TryActivateRowOnEnter(DependencyObject? source)
    {
        if (_presentation is null || !RowActivationGestures.HasFlag(TreeDataGridRowActivationGestures.Enter))
            return false;

        TryGetRow(source, out var row);
        if (ShouldSuppressRowActivation(source, row))
            return false;

        var rowIndex = row?.RowIndex ?? _presentation.Selection.GetAnchor(true).Row;
        if ((uint)rowIndex >= (uint)_presentation.Rows.Count)
            return false;

        return RaiseRowActivated(rowIndex, row ?? TryGetRow(rowIndex), TreeDataGridRowActivationTrigger.Enter);
    }

    private bool ShouldSuppressRowActivation(DependencyObject? source, TreeDataGridRow? row)
    {
        if (GetIgnoreRowActivation(this))
            return true;

        if (row is not null && GetIgnoreRowActivation(row))
            return true;

        for (var current = source; current is not null && !ReferenceEquals(current, row) && !ReferenceEquals(current, this); current = VisualTreeHelper.GetParent(current))
        {
            if (GetIgnoreRowActivation(current))
                return true;

            if (current is TreeDataGridCell { IsEditing: true })
                return true;

            if (IsInteractiveCellDescendant(current))
                return true;
        }

        return false;
    }

    private static bool IsInteractiveCellDescendant(DependencyObject current)
    {
        return current is ButtonBase or
            TreeDataGrid or
            TextBox or
            PasswordBox or
            ComboBox or
            Slider or
            ToggleSwitch or
            SelectorItem or
            ScrollBar or
            Thumb or
            NumberBox or
            DatePicker or
            TimePicker or
            CalendarDatePicker or
            AutoSuggestBox or
            TreeDataGridExpanderButton or
            TreeDataGridColumnResizer;
    }
}
