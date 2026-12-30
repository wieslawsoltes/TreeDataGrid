using System;

using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Styling;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    [Flags]
    public enum BeginEditGestures
    {
        /// <summary>
        /// A cell will only enter edit mode programmatically.
        /// </summary>
        None = 0x00,

        /// <summary>
        /// A cell will enter edit mode when the user presses F2.
        /// </summary>
        F2 = 0x01,

        /// <summary>
        /// A cell will enter edit mode when the user taps it.
        /// </summary>
        Tap = 0x02,

        /// <summary>
        /// A cell will enter edit mode when the user double-taps it.
        /// </summary>
        DoubleTap = 0x04,

        /// <summary>
        /// A cell will enter edit mode when the user presses Enter.
        /// </summary>
        Enter = 0x08,

        /// <summary>
        /// A cell will enter edit mode when the user presses Space.
        /// </summary>
        Space = 0x10,

        /// <summary>
        /// A cell will enter edit mode in conjunction with a gesture only when the cell or row
        /// is currently selected.
        /// </summary>
        WhenSelected = 0x1000,

        /// <summary>
        /// A cell will enter edit mode when the user presses F2 or double-taps it.
        /// </summary>
        Default = F2 | DoubleTap,
    }

    /// <summary>
    /// Holds less commonly-used options for an <see cref="IColumn{TModel}"/>.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    public class ColumnOptions<TModel>
    {
        /// <summary>
        /// Gets or sets a value indicating whether the user can resize a column by dragging.
        /// </summary>
        /// <remarks>
        /// If null, the owner <see cref="global::TreeDataGrid.Controls.A.TreeDataGrid.CanUserResizeColumns"/>
        /// property value will apply.
        /// </remarks>
        public bool? CanUserResizeColumn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user can sort a column by clicking.
        /// </summary>
        /// <remarks>
        /// If null, the owner <see cref="global::TreeDataGrid.Controls.A.TreeDataGrid.CanUserSortColumns"/>
        /// property value will apply.
        /// </remarks>
        public bool? CanUserSortColumn { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether clicking the column header cycles through Ascending,
        /// Descending, and Unsorted.
        /// </summary>
        public bool AllowTriStateSorting { get; set; }

        /// <summary>
        /// Gets or sets the minimum width for a column.
        /// </summary>
        public GridLength MinWidth { get; set; } = new GridLength(30, GridUnitType.Pixel);

        /// <summary>
        /// Gets or sets the maximum width for a column.
        /// </summary>
        public GridLength? MaxWidth { get; set; } = null;

        /// <summary>
        /// Gets or sets a custom comparison for ascending ordered columns.
        /// </summary>
        public Comparison<TModel?>? CompareAscending { get; set; }

        /// <summary>
        /// Gets or sets a custom comparison for descending ordered columns.
        /// </summary>
        public Comparison<TModel?>? CompareDescending { get; set; }

        /// <summary>
        /// Gets or sets the gesture(s) that will cause a cell to enter edit mode.
        /// </summary>
        public BeginEditGestures BeginEditGestures { get; set; } = BeginEditGestures.Default;

        /// <summary>
        /// Gets or sets an optional template used to render the column header content.
        /// </summary>
        public IDataTemplate? HeaderTemplate { get; set; }

        /// <summary>
        /// Gets or sets an optional UI automation identifier forwarded to the column header.
        /// </summary>
        public string? AutomationId { get; set; }

        /// <summary>
        /// Gets or sets optional whitespace-separated style classes applied to cells in this column.
        /// </summary>
        public string? CellClasses { get; set; }

        /// <summary>
        /// Gets or sets an optional control theme applied to cells in this column.
        /// </summary>
        public ControlTheme? CellTheme { get; set; }

        /// <summary>
        /// Gets or sets an optional predicate that determines whether an individual cell is enabled for a row model.
        /// </summary>
        public Func<TModel, bool>? IsEnabledSelector { get; set; }

        /// <summary>
        /// Gets or sets an optional binding evaluated against the row model to determine whether an individual cell is enabled.
        /// </summary>
        public BindingBase? IsEnabledBinding { get; set; }

        /// <summary>
        /// Gets or sets an optional property path (supporting dotted nested paths) used for sorting
        /// when no explicit <see cref="CompareAscending"/> or <see cref="CompareDescending"/> delegate is configured.
        /// </summary>
        public string? SortMemberPath { get; set; }
    }
}
