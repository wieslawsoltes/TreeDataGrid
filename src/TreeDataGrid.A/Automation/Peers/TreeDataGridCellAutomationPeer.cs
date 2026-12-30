// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using Avalonia.Automation.Peers;
using Avalonia.Controls.Primitives;
using TreeDataGrid.Controls.A.Primitives;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Automation.Peers;

namespace TreeDataGrid.Controls.A.Automation.Peers;

public class TreeDataGridCellAutomationPeer : ControlAutomationPeer
{
    public TreeDataGridCellAutomationPeer(TreeDataGridCell owner)
        : base(owner)
    {
    }

    public new TreeDataGridCell Owner => (TreeDataGridCell)base.Owner;

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override bool IsContentElementCore() => true;

    protected override bool IsControlElementCore() => true;

    protected override string? GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        return Owner switch
        {
            TreeDataGridTextCell textCell => textCell.Value,
            TreeDataGridTemplateCell templateCell => templateCell.Content?.ToString(),
            _ => Owner.Model?.ToString()
        };
    }
}
