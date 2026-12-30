namespace TreeDataGrid.Controls.A
{
    /// <summary>
    /// Controls how <see cref="TreeDataGrid"/> fits columns into narrow viewports.
    /// </summary>
    public enum TreeDataGridColumnFittingMode
    {
        /// <summary>
        /// Standard sizing: non-star columns keep their measured or configured widths and star
        /// columns share the remaining viewport width using iterative min/max constraint resolution.
        /// </summary>
        Standard = 0,

        /// <summary>
        /// Fits columns into narrow viewports by shrinking resizable non-star columns (that have
        /// not been manually resized by the user) from the trailing edge toward their minimum width
        /// whenever star columns would otherwise overflow the viewport.
        /// </summary>
        FitToViewport = 1,
    }
}
