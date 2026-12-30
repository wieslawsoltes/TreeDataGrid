using System;
using Avalonia.Interactivity;
using TreeDataGrid.Controls.A.Primitives;

namespace TreeDataGrid.Controls.A
{
    /// <summary>
    /// Specifies which user gestures trigger row activation on a <see cref="TreeDataGrid"/>.
    /// </summary>
    [Flags]
    public enum TreeDataGridRowActivationGestures
    {
        /// <summary>
        /// Disables automatic row activation gestures.
        /// </summary>
        None = 0,

        /// <summary>
        /// Activates a row on a single pointer tap (ignoring interactive child controls).
        /// </summary>
        Tap = 1,

        /// <summary>
        /// Activates a row on a pointer double-tap (ignoring interactive child controls).
        /// </summary>
        DoubleTap = 2,

        /// <summary>
        /// Activates the focused or selected row when the user presses Enter.
        /// </summary>
        Enter = 4,

        /// <summary>
        /// Activates the newly selected row when navigating rows with keyboard arrows or paging keys.
        /// </summary>
        KeyboardNavigation = 8,

        /// <summary>
        /// Default gestures: <see cref="DoubleTap"/> and <see cref="Enter"/>.
        /// </summary>
        Default = DoubleTap | Enter,
    }

    /// <summary>
    /// Identifies the user interaction that triggered <see cref="TreeDataGrid.RowActivated"/>.
    /// </summary>
    public enum TreeDataGridRowActivationTrigger
    {
        Tap,
        DoubleTap,
        Enter,
        KeyboardNavigation,
        Programmatic,
    }

    /// <summary>
    /// Provides data for the <see cref="TreeDataGrid.RowActivated"/> routed event.
    /// </summary>
    public class TreeDataGridRowActivatedEventArgs : RoutedEventArgs
    {
        public TreeDataGridRowActivatedEventArgs(
            RoutedEvent routedEvent,
            object? source,
            TreeDataGridRow? row,
            int rowIndex,
            IndexPath modelIndexPath,
            object? model,
            TreeDataGridRowActivationTrigger trigger)
            : base(routedEvent, source)
        {
            Row = row;
            RowIndex = rowIndex;
            ModelIndexPath = modelIndexPath;
            Model = model;
            Trigger = trigger;
        }

        /// <summary>
        /// Gets the realized row control, if available.
        /// </summary>
        public TreeDataGridRow? Row { get; }

        /// <summary>
        /// Gets the zero-based displayed row index.
        /// </summary>
        public int RowIndex { get; }

        /// <summary>
        /// Gets the model index path of the activated row.
        /// </summary>
        public IndexPath ModelIndexPath { get; }

        /// <summary>
        /// Gets the row model item.
        /// </summary>
        public object? Model { get; }

        /// <summary>
        /// Gets the gesture that triggered activation.
        /// </summary>
        public TreeDataGridRowActivationTrigger Trigger { get; }
    }
}
