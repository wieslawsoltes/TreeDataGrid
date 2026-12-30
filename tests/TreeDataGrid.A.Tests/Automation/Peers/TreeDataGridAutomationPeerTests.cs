// Copyright (c) Wiesław Šoltés. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for details.

using Avalonia.Automation.Provider;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using TreeDataGrid.Controls.A;
using Avalonia.Controls.Automation.Peers;
using TreeDataGrid.Controls.A.Automation.Peers;
using Avalonia.Controls.Selection;
using TreeDataGrid.Controls.A.Selection;
using Avalonia.Threading;
using Avalonia.Headless.XUnit;
using System.Collections;
using System.Collections.Generic;
using Xunit;
using Avalonia;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests.Automation.Peers
{
    public class TreeDataGridAutomationPeerTests
    {
        [AvaloniaFact]
        public void Should_Create_DataGrid_Peer()
        {
            var peer = AutomationPeerTestHelper.CreatePeer<TreeDataGridAutomationPeer>(new TreeDataGridControl());

            Assert.Equal(AutomationControlType.DataGrid, peer.GetAutomationControlType());
            Assert.True(peer.IsControlElement());
            Assert.True(peer.IsContentElement());
        }

        [AvaloniaFact]
        public void Should_Expose_SelectionProvider_For_RowSelection()
        {
            var (target, _, _, _) = AutomationPeerTestHelper.CreateFlatTarget(singleSelect: false);
            var peer = AutomationPeerTestHelper.CreatePeer<TreeDataGridAutomationPeer>(target);
            var selectionProvider = Assert.IsAssignableFrom<ISelectionProvider>(peer.GetProvider<ISelectionProvider>());

            Assert.True(selectionProvider.CanSelectMultiple);
            Assert.False(selectionProvider.IsSelectionRequired);
        }

        [AvaloniaFact]
        public void Should_Not_Expose_SelectionProvider_For_CellSelection()
        {
            var (target, _, _, _) = AutomationPeerTestHelper.CreateFlatTarget(
                singleSelect: false,
                useCellSelection: true);
            var peer = AutomationPeerTestHelper.CreatePeer<TreeDataGridAutomationPeer>(target);

            Assert.Null(peer.GetProvider<ISelectionProvider>());
        }

        [AvaloniaFact]
        public void Should_Return_Selected_Row_Peers_For_Realized_Selected_Rows()
        {
            var (target, source, _, root) = AutomationPeerTestHelper.CreateFlatTarget(singleSelect: true);
            var peer = AutomationPeerTestHelper.CreatePeer<TreeDataGridAutomationPeer>(target);
            var selectionProvider = Assert.IsAssignableFrom<ISelectionProvider>(peer.GetProvider<ISelectionProvider>());

            var modelIndex = source.Rows.RowIndexToModelIndex(0);
            Assert.NotEqual(default, modelIndex);

            var selectionModel = Assert.IsAssignableFrom<ITreeSelectionModel>(target.RowSelection);
            selectionModel.Select(modelIndex);
            root.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            var selectedPeers = selectionProvider.GetSelection();

            Assert.Single(selectedPeers);
            Assert.IsType<TreeDataGridRowAutomationPeer>(selectedPeers[0]);
        }

        [AvaloniaFact]
        public void Should_Expose_SelectionProvider_For_Custom_Legacy_RowSelection()
        {
            var (target, source, items, root) = AutomationPeerTestHelper.CreateFlatTarget(singleSelect: true);
            var selection = new NonInteractiveRowSelectionModel<AutomationPeerTestHelper.FlatRowModel>(items);
            source.Selection = selection;
            var peer = AutomationPeerTestHelper.CreatePeer<TreeDataGridAutomationPeer>(target);
            var selectionProvider = Assert.IsAssignableFrom<ISelectionProvider>(peer.GetProvider<ISelectionProvider>());

            selection.Select(source.Rows.RowIndexToModelIndex(0));
            root.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            Assert.Single(selectionProvider.GetSelection());
        }

        private sealed class NonInteractiveRowSelectionModel<T> : TreeSelectionModelBase<T>,
            ITreeDataGridRowSelectionModel<T> where T : class
        {
            public NonInteractiveRowSelectionModel(IEnumerable<T> source)
                : base(source)
            {
            }

            IEnumerable? ITreeDataGridSelection.Source
            {
                get => Source;
                set => Source = value;
            }

            protected internal override IEnumerable<T>? GetChildren(T node) => null;
        }
    }
}
