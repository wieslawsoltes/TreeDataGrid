// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using System.ComponentModel;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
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

        if (Owner.Header is string headerText)
            return headerText;

        if (Owner.Header is Control headerControl)
            return ExtractControlName(headerControl);

        return Owner.Header?.ToString() ?? string.Empty;
    }

    private static string ExtractControlName(Control control)
    {
        var explicitName = AutomationProperties.GetName(control);
        if (!string.IsNullOrEmpty(explicitName))
            return explicitName;

        if (control is TextBlock tb && !string.IsNullOrEmpty(tb.Text))
            return tb.Text;

        if (ControlAutomationPeer.CreatePeerForElement(control) is { } peer)
        {
            var peerName = peer.GetName();
            if (!string.IsNullOrEmpty(peerName))
                return peerName;
        }

        foreach (var descendant in control.GetLogicalDescendants())
        {
            if (descendant is TextBlock textBlock && !string.IsNullOrEmpty(textBlock.Text))
                return textBlock.Text;
        }

        foreach (var descendant in control.GetVisualDescendants())
        {
            if (descendant is TextBlock textBlock && !string.IsNullOrEmpty(textBlock.Text))
                return textBlock.Text;
        }

        return string.Empty;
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
