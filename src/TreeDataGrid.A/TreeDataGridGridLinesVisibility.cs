namespace TreeDataGrid.Controls.A
{
    /// <summary>
    /// Controls which gridlines are rendered in a <see cref="TreeDataGrid"/>.
    /// </summary>
    public enum TreeDataGridGridLinesVisibility
    {
        /// <summary>
        /// No cell or row gridlines are displayed.
        /// </summary>
        None = 0,

        /// <summary>
        /// Horizontal gridlines are displayed between rows.
        /// </summary>
        Horizontal = 1,

        /// <summary>
        /// Vertical gridlines are displayed between columns.
        /// </summary>
        Vertical = 2,

        /// <summary>
        /// Both horizontal and vertical gridlines are displayed.
        /// </summary>
        All = 3,
    }
}
