using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;
using IExpanderCell = TreeDataGrid.Controls.A.Models.TreeDataGrid.IExpanderCellPresentation;

namespace TreeDataGrid.Controls.A.Primitives
{
    public class TreeDataGridExpanderCell : TreeDataGridCell
    {
        public static readonly DirectProperty<TreeDataGridExpanderCell, int> IndentProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridExpanderCell, int>(
                nameof(Indent),
                o => o.Indent);

        public static readonly DirectProperty<TreeDataGridExpanderCell, bool> IsExpandedProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridExpanderCell, bool>(
                nameof(IsExpanded),
                o => o.IsExpanded,
                (o, v) => o.IsExpanded = v);

        public static readonly DirectProperty<TreeDataGridExpanderCell, bool> ShowExpanderProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridExpanderCell, bool>(
                nameof(ShowExpander),
                o => o.ShowExpander);

        private Decorator? _contentContainer;
        private Type? _contentType;
        private TreeDataGridElementFactory? _factory;
        private TreeDataGridCell? _rebindingInnerCell;
        private int _indent;
        private bool _isExpanded;
        private IExpanderCell? _model;
        private bool _showExpander;

        public int Indent
        {
            get => _indent;
            private set => SetAndRaise(IndentProperty, ref _indent, value);
        }

        public bool IsExpanded
        {
            get => _isExpanded;
            set { if (_model is object) _model.IsExpanded = value; }
        }

        public bool ShowExpander
        {
            get => _showExpander;
            private set => SetAndRaise(ShowExpanderProperty, ref _showExpander, value);
        }

        public override void Realize(
            TreeDataGridElementFactory factory,
            ITreeDataGridSelectionInteraction? selection,
            ICell model,
            int columnIndex,
            int rowIndex)
        {
            if (_model is object)
                throw new InvalidOperationException("Cell is already realized.");

            if (model is IExpanderCell expanderModel)
            {
                _factory = factory;
                _model = expanderModel;
                Indent = (_model.Row as global::TreeDataGrid.Abstractions.Models.IIndentedRow)?.Indent ?? 0;
                ShowExpander = _model.ShowExpander;

                // We can't go via the `IsExpanded` property here as that contains the implementation
                // for changing the expanded state by user action; it signals to the model that the
                // state is changed but here we need to update our state from the model.
                SetAndRaise(IsExpandedProperty, ref _isExpanded, _model.IsExpanded);

                if (expanderModel is INotifyPropertyChanged inpc)
                    inpc.PropertyChanged += ModelPropertyChanged;
            }
            else
            {
                throw new InvalidOperationException("Invalid cell model.");
            }

            base.Realize(factory, selection, model, columnIndex, rowIndex);
            UpdateContent(_factory);
        }

        public override void Unrealize()
        {
            if (_model is INotifyPropertyChanged inpc)
                inpc.PropertyChanged -= ModelPropertyChanged;
            _model = null;
            if (_factory is object)
                UpdateContent(_factory);
            base.Unrealize();
        }

        public override void BeginRebind()
        {
            base.BeginRebind();
            _rebindingInnerCell = _contentContainer?.Child as TreeDataGridCell;
            _rebindingInnerCell?.BeginRebind();
        }

        public override void EndRebind(bool realized)
        {
            var rebindingInner = _rebindingInnerCell;
            _rebindingInnerCell = null;
            if (rebindingInner is not null)
            {
                var innerRealized = realized && ReferenceEquals(_contentContainer?.Child, rebindingInner);
                rebindingInner.EndRebind(innerRealized);
            }
            base.EndRebind(realized);
        }

        internal override void FinalizeUnrealize()
        {
            (_contentContainer?.Child as TreeDataGridCell)?.FinalizeUnrealize();
        }

        internal override void RefreshColumnMetadata(IColumn column, string propertyName)
        {
            base.RefreshColumnMetadata(column, propertyName);
            (_contentContainer?.Child as TreeDataGridCell)?.RefreshColumnMetadata(column, propertyName);
        }

        protected override void OnRowIndexChanged(int oldRowIndex, int newRowIndex)
        {
            base.OnRowIndexChanged(oldRowIndex, newRowIndex);
            if (_contentContainer?.Child is TreeDataGridCell { RowIndex: >= 0 } innerCell)
                innerCell.UpdateRowIndex(newRowIndex);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            _contentContainer = e.NameScope.Find<Decorator>("PART_Content");
            if (_factory is object)
                UpdateContent(_factory);
        }

        private void UpdateContent(TreeDataGridElementFactory factory)
        {
            if (_contentContainer is null)
                return;

            if (_model?.Content is ICell innerModel)
            {
                var contentType = innerModel.GetType();

                if (contentType != _contentType)
                {
                    if (_contentContainer.Child is Control oldChild)
                    {
                        if (ReferenceEquals(oldChild, _rebindingInnerCell))
                        {
                            _rebindingInnerCell.EndRebind(false);
                            _rebindingInnerCell = null;
                        }

                        if (oldChild is TreeDataGridCell oldCell)
                            oldCell.FinalizeUnrealize();

                        _contentContainer.Child = null;
                        factory.RecycleElement(oldChild);
                    }

                    var element = factory.GetOrCreateElement(innerModel, this);
                    element.IsVisible = true;
                    _contentContainer.Child = element;
                    _contentType = contentType;
                }

                if (_contentContainer.Child is ITreeDataGridCell innerCell)
                {
                    if (innerCell is TreeDataGridCell innerGridCell)
                    {
                        var innerColumn = (RecyclingColumn as IExpanderColumnInnerProvider)?.InnerColumn;
                        innerGridCell.ManagedColumnMetadata = ManagedColumnMetadata;
                        innerGridCell.RecyclingColumn = innerColumn;
                        if (innerColumn is IColumnCellEnabledProvider { HasCellEnabledState: true })
                            innerGridCell.SetEnabledEvaluationModel(_model.Row.Model);
                    }
                    innerCell.Realize(factory, null, innerModel, ColumnIndex, RowIndex);
                }
            }
            else if (_contentContainer.Child is ITreeDataGridCell innerCell)
            {
                innerCell.Unrealize();
            }
        }

        private void ModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_model is null)
                return;

            if (e.PropertyName == nameof(_model.IsExpanded))
                SetAndRaise(IsExpandedProperty, ref _isExpanded, _model.IsExpanded);
            if (e.PropertyName == nameof(_model.ShowExpander))
                ShowExpander = _model.ShowExpander;
        }
    }
}
