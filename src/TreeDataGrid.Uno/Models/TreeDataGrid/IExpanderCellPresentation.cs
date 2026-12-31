namespace TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

public interface IExpander : global::TreeDataGrid.Abstractions.Models.IExpander
{
    new bool IsExpanded { get; set; }
    new bool ShowExpander { get; }
}

/// <summary>An expander cell bound directly to a framework-neutral row.</summary>
public interface IExpanderCellPresentation : ICell, IExpander
{
    object? Content { get; }
    global::TreeDataGrid.Abstractions.Models.IRow Row { get; }
}
