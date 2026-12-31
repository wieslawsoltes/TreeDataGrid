using System.ComponentModel;
using TreeDataGrid.Controls.Uno.Models.TreeDataGrid;
using TreeDataGrid.Controls.Uno.Selection;

namespace TreeDataGrid.Controls.Uno.Primitives;

public partial class TreeDataGridTemplateCell
{
    // Direct portable declaration, as in the reference specialized control. The
    // base transaction already performs native adaptation, selection, observation
    // and specialized Realize dispatch: do not add a second subscription here.
    public override void Realize(TreeDataGridElementFactory factory,
        ITreeDataGridSelectionInteraction? selection, ICell model, int columnIndex, int rowIndex) =>
        base.Realize(factory, selection, model, columnIndex, rowIndex);
}
