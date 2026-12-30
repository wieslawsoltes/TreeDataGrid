using System.ComponentModel;
using System.Globalization;
using Microsoft.UI.Xaml;

namespace TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

public interface ICell
{
    bool CanEdit { get; }
    BeginEditGestures EditGestures { get; }
    object? Value { get; }
}

public interface ICellOptions { BeginEditGestures BeginEditGestures { get; } }
public interface ITemplateCellOptions : ICellOptions { }
public interface ITextCellOptions : ICellOptions
{
    string StringFormat { get; }
    CultureInfo Culture { get; }
    TextTrimming TextTrimming { get; }
    TextWrapping TextWrapping { get; }
    TextAlignment TextAlignment { get; }
}

public interface ITextCell : ICell
{
    string? Text { get; set; }
    TextTrimming TextTrimming { get; }
    TextWrapping TextWrapping { get; }
    TextAlignment TextAlignment { get; }
}

/// <summary>UI column metadata; the framework-neutral definition remains in Core.</summary>
public interface IColumn : INotifyPropertyChanged
{
    double ActualWidth { get; }
    bool? CanUserResize { get; }
    bool? CanUserSort => null;
    bool AllowTriStateSorting => false;
    object? Header { get; }
    GridLength Width { get; }
    ListSortDirection? SortDirection { get; set; }
    string? SortMemberPath { get => null; set { } }
    DataTemplate? HeaderTemplate => null;
    string? AutomationId => null;
    Style? CellStyle => null;
    bool IsVisible { get => true; set { } }
    object? Tag { get; set; }
}

internal interface IColumnCellEnabledProvider
{
    bool HasCellEnabledState { get; }
    bool HasCellEnabledSelector { get; }
    Microsoft.UI.Xaml.Data.Binding? CellEnabledBinding { get; }
    bool EvaluateCellEnabled(object? rowModel);
}

public interface IUpdateColumnLayout : IColumn
{
    double MinActualWidth { get; }
    double MaxActualWidth { get; }
    bool StarWidthWasConstrained { get; }
    double CellMeasured(double width, int rowIndex);
    void CalculateStarWidth(double availableWidth, double totalStars);
    bool CommitActualWidth();
    bool CommitActualWidth(double widthOverride) => CommitActualWidth();
    void SetWidth(GridLength width);
}
