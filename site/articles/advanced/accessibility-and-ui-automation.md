---
title: "Accessibility and UI Automation"
---

# Accessibility and UI Automation

TreeDataGrid exposes a full UI Automation surface for the grid root, rows, cells, and headers across **Uno Platform** (`TreeDataGrid.Controls.Uno.Automation.Peers`), **WinUI 3** (`TreeDataGrid.WinUI`), and **Avalonia®** (`TreeDataGrid.Controls.A.Automation.Peers`).

Use this layer when you need:

- screen-reader friendly selection and focus behavior
- reliable UI automation for tests or tooling
- custom control derivations that must preserve accessibility contracts

## Automation Peer Namespaces

- **Uno Platform & WinUI 3**: [Namespace: TreeDataGrid.Controls.Uno](../reference/namespace-controls-uno.md) (`TreeDataGrid.Controls.Uno.Automation.Peers`)
- **Avalonia®**: [Namespace: TreeDataGrid.Controls.A.Automation.Peers](../reference/namespace-automation-peers.md)

## Root Control Automation

[TreeDataGridAutomationPeer](xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridAutomationPeer) represents the grid itself.

It exposes:

- `AutomationControlType.DataGrid`
- selection-provider behavior for row selection
- source-aware updates when the bound `ITreeDataGridSource` changes

## Row and Cell Automation

Realized rows and cells expose dedicated peers:

- [TreeDataGridRowAutomationPeer](xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridRowAutomationPeer)
- [TreeDataGridCellAutomationPeer](xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridCellAutomationPeer)
- [TreeDataGridCheckBoxCellAutomationPeer](xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridCheckBoxCellAutomationPeer)

These peers bridge TreeDataGrid concepts to standard automation patterns:

- row selection
- expand/collapse for hierarchical rows
- toggle state for check box cells
- value-provider access where a row exposes textual value

## Header Automation

Column headers are surfaced separately:

- [TreeDataGridColumnHeaderAutomationPeer](xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridColumnHeaderAutomationPeer)
- [TreeDataGridColumnHeadersPresenterAutomationPeer](xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridColumnHeadersPresenterAutomationPeer)

Built-in header accessibility defaults include:

- `AutomationProperties.AutomationId` set on declarative `TreeDataGridColumn` elements or `ColumnOptions<TModel>.AutomationId` is propagated automatically to realized `TreeDataGridColumnHeader` controls.
- `TreeDataGridColumnHeaderAutomationPeer.GetNameCore()` resolves explicit `AutomationProperties.Name` or falls back to the column header text.
- `TreeDataGridColumnHeaderAutomationPeer.GetHelpTextCore()` reports explicit `AutomationProperties.HelpText` or announces the active sort state (`"Sorted ascending"` / `"Sorted descending"`).
- String headers automatically receive a default `ToolTip.Tip` showing the full header text when truncated in narrow columns (without overwriting an explicit tooltip).

This keeps header navigation and sortable-column discovery visible to automation clients without mixing that behavior into row peers.

## Guidance

- Prefer the built-in automation peers when using the standard control and templates.
- If you subclass TreeDataGrid or replace presenter elements, keep the same automation roles and provider contracts.
- Test accessibility-sensitive changes together with selection, expansion, and check box interaction.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.Uno.Automation.Peers.TreeDataGridAutomationPeer>
- <xref:TreeDataGrid.Controls.Uno.Automation.Peers.TreeDataGridRowAutomationPeer>
- <xref:TreeDataGrid.Controls.Uno.Automation.Peers.TreeDataGridCellAutomationPeer>
- <xref:TreeDataGrid.Controls.Uno.Automation.Peers.TreeDataGridCheckBoxCellAutomationPeer>
- <xref:TreeDataGrid.Controls.Uno.Automation.Peers.TreeDataGridColumnHeaderAutomationPeer>
- <xref:TreeDataGrid.Controls.Uno.Automation.Peers.TreeDataGridColumnHeadersPresenterAutomationPeer>
- <xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridAutomationPeer>
- <xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridRowAutomationPeer>
- <xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridCellAutomationPeer>
- <xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridCheckBoxCellAutomationPeer>
- <xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridColumnHeaderAutomationPeer>
- <xref:TreeDataGrid.Controls.A.Automation.Peers.TreeDataGridColumnHeadersPresenterAutomationPeer>

## Related

- [Namespace: TreeDataGrid.Controls.A.Automation.Peers](../reference/namespace-automation-peers.md)
- [Guides: Events and User Interaction](../guides/events-and-user-interaction.md)
- [Advanced: Diagnostics and Testing](diagnostics-and-testing.md)
