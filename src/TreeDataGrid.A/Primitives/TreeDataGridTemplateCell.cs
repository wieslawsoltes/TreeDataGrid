using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;

namespace TreeDataGrid.Controls.A.Primitives
{
    public class TreeDataGridTemplateCell : TreeDataGridCell
    {
        public static readonly DirectProperty<TreeDataGridTemplateCell, object?> ContentProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridTemplateCell, object?>(
                nameof(Content),
                x => x.Content);

        public static readonly DirectProperty<TreeDataGridTemplateCell, IDataTemplate?> ContentTemplateProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridTemplateCell, IDataTemplate?>(
                nameof(ContentTemplate),
                x => x.ContentTemplate,
                (x, v) => x.ContentTemplate = v);

        public static readonly DirectProperty<TreeDataGridTemplateCell, IDataTemplate?> EditingTemplateProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridTemplateCell, IDataTemplate?>(
                nameof(EditingTemplate),
                x => x.EditingTemplate);

        private object? _content;
        private IDataTemplate? _contentTemplate;
        private IDataTemplate? _editingTemplate;
        private ContentPresenter? _contentPresenter;
        private bool _managesContentPresenter;
        private ContentPresenter? _editingContentPresenter;
        private IDataTemplate? _sourceContentTemplate;
        private Control? _recycledChild;
        private ManagedChildDataTemplate? _managedChildTemplate;
        private Type? _lastMatchedContentType;
        private bool _templateChangedSinceSync;

        public object? Content
        {
            get => _content;
            private set
            {
                if (SetAndRaise(ContentProperty, ref _content, value))
                    RaiseCellValueChanged();
            }
        }

        public IDataTemplate? ContentTemplate
        {
            get => _contentTemplate;
            set
            {
                if (SetAndRaise(ContentTemplateProperty, ref _contentTemplate, value))
                {
                    _sourceContentTemplate = value;
                    ClearManagedChild();
                    _templateChangedSinceSync = true;
                    _lastMatchedContentType = null;
                    if (_managesContentPresenter && _contentPresenter is not null && !IsEditing)
                        UpdateCellContent(_content, forceSync: true);
                }
            }
        }

        public IDataTemplate? EditingTemplate
        {
            get => _editingTemplate;
            set => SetAndRaise(EditingTemplateProperty, ref _editingTemplate, value);
        }

        public override void Realize(
            TreeDataGridElementFactory factory,
            ITreeDataGridSelectionInteraction? selection,
            ICell model,
            int columnIndex,
            int rowIndex)
        {
            if (ReferenceEquals(DataContext, model))
            {
                if (model is TemplateCell reusedCell)
                    ApplyTemplateCell(reusedCell);
            }
            else
            {
                DataContext = model;
            }

            base.Realize(factory, selection, model, columnIndex, rowIndex);
        }

        public override void Unrealize()
        {
            if (!IsRebinding)
                DataContext = null;
            base.Unrealize();
        }

        public override void EndRebind(bool realized)
        {
            base.EndRebind(realized);
            if (!realized)
            {
                DataContext = null;
                FinalizeUnrealize();
            }
        }

        internal override void FinalizeUnrealize()
        {
            if (DataContext is null)
            {
                if (!_managesContentPresenter && _recycledChild is null)
                {
                    Content = null;
                    return;
                }

                if (_recycledChild is not null)
                {
                    if (_content is not null)
                    {
                        var old = _content;
                        _content = null;
                        RaisePropertyChanged(ContentProperty, old, null);
                    }

                    if (Parent is null && this.GetVisualParent() is null)
                    {
                        ClearManagedChild();
                        if (_managesContentPresenter && _contentPresenter is not null)
                        {
                            _contentPresenter.ContentTemplate = null;
                            _contentPresenter.Content = null;
                            _contentPresenter.ClearValue(DataContextProperty);
                        }
                    }
                    else if (_managesContentPresenter && _contentPresenter is not null)
                    {
                        _contentPresenter.Content = null;
                    }
                }
                else
                {
                    Content = null;
                    if (_managesContentPresenter && _contentPresenter is not null)
                    {
                        if (_managedChildTemplate is not null &&
                            ReferenceEquals(_contentPresenter.ContentTemplate, _managedChildTemplate))
                        {
                            _managedChildTemplate.Child = null;
                            _contentPresenter.ContentTemplate = null;
                        }

                        _contentPresenter.ClearValue(DataContextProperty);
                        _contentPresenter.Content = null;
                    }
                }
            }
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            if (_editingContentPresenter is not null)
                _editingContentPresenter.LostFocus -= EditingContentPresenterLostFocus;

            _contentPresenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
            _managesContentPresenter = _contentPresenter is not null &&
                !_contentPresenter.IsSet(ContentPresenter.ContentProperty);
            ClearManagedChild();

            if (_managesContentPresenter && _contentPresenter is not null)
            {
                _templateChangedSinceSync = true;
                UpdateCellContent(_content, forceSync: true);
            }

            _editingContentPresenter = IsEditing
                ? e.NameScope.Find<ContentPresenter>("PART_EditingContentPresenter")
                : null;

            if (_editingContentPresenter is not null)
            {
                _editingContentPresenter.UpdateChild();

                var focus = (IInputElement?)_editingContentPresenter.GetVisualDescendants()
                    .FirstOrDefault(x => (x as IInputElement)?.Focusable == true);
                focus?.Focus();

                _editingContentPresenter.LostFocus += EditingContentPresenterLostFocus;
            }
        }

        protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
        {
            base.OnAttachedToLogicalTree(e);

            // A detached cell can be recycled into a different template column while retaining
            // its previous ContentTemplate, so always resolve the current model's templates here.
            if (DataContext is TemplateCell cell)
            {
                SetCellTemplate(cell.GetCellTemplate(this));
                if (cell.GetCellEditingTemplate is not null || _editingTemplate is not null)
                    EditingTemplate = cell.GetCellEditingTemplate?.Invoke(this);
                if (_managesContentPresenter && _contentPresenter is not null)
                    UpdateCellContent(cell.Value, forceSync: true);
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            var cell = DataContext as TemplateCell;

            // If DataContext is null, we're unrealized. Don't clear the content template for unrealized
            // cells because this will mean that when the cell is realized again the template will need
            // to be rebuilt, slowing everything down.
            if (cell is not null)
            {
                ApplyTemplateCell(cell);
            }
            else
            {
                ClearContentIfDetached();
            }
        }

        private void ApplyTemplateCell(TemplateCell cell)
        {
            if (!((ILogical)this).IsAttachedToLogicalTree)
            {
                Content = cell.Value;
                return;
            }

            SetCellTemplate(cell.GetCellTemplate(this));
            if (cell.GetCellEditingTemplate is not null || _editingTemplate is not null)
                EditingTemplate = cell.GetCellEditingTemplate?.Invoke(this);

            if (_managesContentPresenter && _contentPresenter is not null)
                UpdateCellContent(cell.Value);
            else
                Content = cell.Value;
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);

            // Recycled cells are normally hidden and kept parented so their control subtree and
            // applied styles can be reused. Clear the content only when the cell itself has been
            // removed from both trees; ancestor detachment doesn't change either parent.
            ClearContentIfDetached();
        }

        protected override void OnLostFocus(FocusChangedEventArgs e)
        {
            if (EndEditIfFocusLost())
            {
                base.OnLostFocus(e);
            }
        }

        private void UpdateCellContent(object? value, bool forceSync = false)
        {
            if (_managesContentPresenter &&
                !IsEditing &&
                _contentPresenter is not null &&
                _sourceContentTemplate is not null &&
                value is not Control &&
                _content is not Control &&
                TryUpdateRecycledChild(value, forceSync))
            {
                return;
            }

            ClearManagedChild();
            Content = value;
            SyncManagedPresenter(value);
        }

        private void ClearManagedChild()
        {
            _recycledChild = null;
            if (_managedChildTemplate is not null)
                _managedChildTemplate.Child = null;
        }

        private void MountManagedChild(Control child, object? value)
        {
            var presenter = _contentPresenter!;
            var managedTemplate = _managedChildTemplate ??= new ManagedChildDataTemplate();

            // Mount the recycled child through an IRecyclingDataTemplate while setting
            // presenter.Content to the row value so Avalonia's ContentPresenter.UpdateChild()
            // sets presenter.DataContext = value (instead of clearing DataContext when Content
            // is a Control with ContentTemplate == null) on initial layout and re-attachments.
            if (!ReferenceEquals(presenter.ContentTemplate, managedTemplate))
            {
                managedTemplate.Child = null;
                presenter.ContentTemplate = managedTemplate;
            }

            managedTemplate.Child = child;

            if (!ReferenceEquals(presenter.Content, value))
                presenter.Content = value;
            else if (((ILogical)presenter).IsAttachedToLogicalTree)
                presenter.UpdateChild();
        }

        private void UpdateManagedChildValue(object? value)
        {
            var presenter = _contentPresenter!;
            if (!ReferenceEquals(presenter.Content, value))
                presenter.Content = value;
            else if (!ReferenceEquals(presenter.DataContext, value))
                presenter.DataContext = value;
        }

        private bool TryUpdateRecycledChild(object? value, bool forceSync)
        {
            var template = _sourceContentTemplate;
            if (template is null || _contentPresenter is null)
                return false;

            if (template.GetType() == typeof(DataTemplate))
            {
                var xamlTemplate = (DataTemplate)template;
                var valueType = value?.GetType();
                var matches = (!forceSync && !_templateChangedSinceSync && valueType is not null && ReferenceEquals(valueType, _lastMatchedContentType)) ||
                    xamlTemplate.Match(value);

                if (!matches)
                    return false;

                if (_recycledChild is null || _templateChangedSinceSync)
                {
                    var built = xamlTemplate.Build(value);
                    if (built is null)
                        return false;

                    _recycledChild = built;
                    MountManagedChild(built, value);
                    _templateChangedSinceSync = false;
                }
                else
                {
                    UpdateManagedChildValue(value);

                    // Reuse does not invalidate this instance; skip-measure on an enclosing
                    // expander cell can otherwise keep the previous occupant's arrange rect.
                    _recycledChild.InvalidateMeasure();
                }

                _lastMatchedContentType = valueType;
                Content = value;
                return true;
            }

            if (template is IRecyclingDataTemplate recycling)
            {
                if (!recycling.Match(value))
                    return false;

                if (_recycledChild is null || _templateChangedSinceSync)
                {
                    var built = recycling.Build(value, null);
                    _templateChangedSinceSync = false;
                    if (built is null)
                    {
                        ClearManagedChild();
                        _contentPresenter.ContentTemplate = null;
                        _contentPresenter.Content = null;
                        _contentPresenter.ClearValue(DataContextProperty);
                        Content = value;
                        return true;
                    }

                    _recycledChild = built;
                    MountManagedChild(built, value);
                    Content = value;
                    return true;
                }

                var updated = recycling.Build(value, _recycledChild);
                if (ReferenceEquals(updated, _recycledChild))
                {
                    UpdateManagedChildValue(value);

                    // Reuse does not invalidate this instance; skip-measure on an enclosing
                    // expander cell can otherwise keep the previous occupant's arrange rect.
                    _recycledChild.InvalidateMeasure();
                    Content = value;
                    return true;
                }

                if (updated is null)
                {
                    ClearManagedChild();
                    _contentPresenter.ContentTemplate = null;
                    _contentPresenter.Content = null;
                    _contentPresenter.ClearValue(DataContextProperty);
                    Content = value;
                    return true;
                }

                _recycledChild = updated;
                MountManagedChild(updated, value);
                Content = value;
                return true;
            }

            return false;
        }

        private void SyncManagedPresenter(object? value)
        {
            if (!_managesContentPresenter || _contentPresenter is null || IsEditing)
                return;

            if (_managedChildTemplate is not null &&
                ReferenceEquals(_contentPresenter.ContentTemplate, _managedChildTemplate))
            {
                _managedChildTemplate.Child = null;
                _contentPresenter.Content = null;
            }

            _contentPresenter.ClearValue(DataContextProperty);

            if (_templateChangedSinceSync || !ReferenceEquals(_contentPresenter.ContentTemplate, ContentTemplate))
            {
                _contentPresenter.ContentTemplate = ContentTemplate;
                _templateChangedSinceSync = false;
            }

            _contentPresenter.Content = value;
            _lastMatchedContentType = null;
        }

        private void EditingContentPresenterLostFocus(object? sender, FocusChangedEventArgs e) => EndEditIfFocusLost();

        private bool EndEditIfFocusLost()
        {
            if (TopLevel.GetTopLevel(this) is { } topLevel &&
                topLevel?.FocusManager?.GetFocusedElement() is Control newFocus &&
                !IsDescendent(newFocus))
            {
                EndEdit();
                return true;
            }

            return false;
        }

        private bool IsDescendent(Control c)
        {
            if (this.IsVisualAncestorOf(c))
                return true;

            // If the control is not a direct visual descendent, then check to make sure it's not
            // hosted in a popup that is a descendent of the cell.
            if (TopLevel.GetTopLevel(c)?.Parent is Control host)
                return this.IsVisualAncestorOf(host);

            return false;
        }

        private void ClearContentIfDetached()
        {
            if (DataContext is null && Parent is null && this.GetVisualParent() is null)
                FinalizeUnrealize();
        }

        private void SetCellTemplate(IDataTemplate? template)
        {
            if (ReferenceEquals(_sourceContentTemplate, template))
                return;

            _sourceContentTemplate = template;
            ClearManagedChild();
            _templateChangedSinceSync = true;
            _lastMatchedContentType = null;
            var nextTemplate = template is IRecyclingDataTemplate recyclingTemplate ?
                new ReattachableRecyclingDataTemplate(recyclingTemplate) :
                template;
            SetAndRaise(ContentTemplateProperty, ref _contentTemplate, nextTemplate);
        }

        private sealed class ManagedChildDataTemplate : IRecyclingDataTemplate
        {
            public Control? Child { get; set; }

            public Control? Build(object? data) => Child;

            public Control? Build(object? data, Control? existing) => Child;

            public bool Match(object? data) => true;
        }

        private sealed class ReattachableRecyclingDataTemplate : IRecyclingDataTemplate
        {
            private readonly IRecyclingDataTemplate _inner;
            private Control? _lastControl;

            public ReattachableRecyclingDataTemplate(IRecyclingDataTemplate inner)
            {
                _inner = inner;
            }

            public Control? Build(object? data)
            {
                return Build(data, null);
            }

            public Control? Build(object? data, Control? existing)
            {
                var recycled = existing ?? _lastControl;
                _lastControl = _inner.Build(data, recycled);

                // Reuse does not invalidate this instance; skip-measure would keep the
                // previous occupant's arrange rect.
                if (_lastControl is not null && ReferenceEquals(_lastControl, recycled))
                    _lastControl.InvalidateMeasure();

                return _lastControl;
            }

            public bool Match(object? data)
            {
                return _inner.Match(data);
            }
        }
    }
}
