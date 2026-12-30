using Avalonia.Collections;
using Avalonia.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using TreeDataGrid.Controls.A;

namespace TreeDataGrid.A.Tests
{
    internal static class CollectionExtensions
    {
        public static int CollectionChangedSubscriberCount<T>(this AvaloniaListDebug<T> list)
        {
            return list.GetCollectionChangedSubscribers()?.Length ?? 0;
        }
    }
}
