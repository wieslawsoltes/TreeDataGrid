// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using System.ComponentModel;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using TreeDataGrid.Controls.A.Primitives;

namespace TreeDataGrid.Controls.A.Automation.Peers;

public class TreeDataGridColumnHeaderAutomationPeer : ContentControlAutomationPeer
{
    public TreeDataGridColumnHeaderAutomationPeer(TreeDataGridColumnHeader owner)
        : base(owner)
    {
    }

    public new TreeDataGridColumnHeader Owner => (TreeDataGridColumnHeader)base.Owner;

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.HeaderItem;
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
            return name;

        return Owner.Header?.ToString() ?? string.Empty;
    }

    protected override string GetHelpTextCore()
    {
        var explicitHelp = AutomationProperties.GetHelpText(Owner);
        if (!string.IsNullOrEmpty(explicitHelp))
            return explicitHelp;

        if (Owner.SortDirection is { } sortDirection)
        {
            return sortDirection == ListSortDirection.Ascending
                ? "Sorted ascending"
                : "Sorted descending";
        }

        var fallback = base.GetHelpTextCore();
        if (!string.IsNullOrEmpty(fallback) && !string.Equals(fallback, GetNameCore(), System.StringComparison.Ordinal))
            return fallback;

        return string.Empty;
    }

    protected override bool IsContentElementCore() => false;

    protected override bool IsControlElementCore() => true;
}
