using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using TreeDataGrid.Controls.Uno.Presentation;
using Windows.System;

namespace TreeDataGrid.Controls.Uno.Primitives;

public partial class TreeDataGridCell
{
    public static readonly DependencyProperty IsEditingProperty = DependencyProperty.Register(
        nameof(IsEditing), typeof(bool), typeof(TreeDataGridCell), new PropertyMetadata(false, OnStateChanged));
    public static readonly DependencyProperty HasValidationErrorProperty = DependencyProperty.Register(
        nameof(HasValidationError), typeof(bool), typeof(TreeDataGridCell), new PropertyMetadata(false, OnStateChanged));
    private CellEditSession? _edit;
    private Grid? _editorHost;
    private TextBox? _editor;
    private string? _editorText;
    private int _editorTextVersion;
    private ContentPresenter? _editContent;
    private DataTemplate? _editingTemplate;
    protected bool UsesTextEditor => _editingTemplate is null;
    public virtual bool IsEditing { get => (bool)GetValue(IsEditingProperty); protected set => SetValue(IsEditingProperty, BooleanBoxes.Box(value)); }
    public virtual bool HasValidationError { get => (bool)GetValue(HasValidationErrorProperty); protected set => SetValue(HasValidationErrorProperty, BooleanBoxes.Box(value)); }
    public virtual Exception? EditError => _edit?.Error;
    public virtual string EditingText
    {
        get => _editor?.Text ?? string.Empty;
        set
        {
            if (!IsEditing || _editor is null) throw new InvalidOperationException("No text edit is active.");
            SetEditorText(_editor, value);
        }
    }

    /// <summary>
    /// Assigns the native editor text. A callback of the assignment can start or end an edit that
    /// assigns its own text; WinUI then lets this outer, by now obsolete, assignment win when the
    /// callback returns, while Uno keeps the nested value. The newest text is restored.
    /// </summary>
    private void SetEditorText(TextBox editor, string text)
    {
        var version = unchecked(++_editorTextVersion);
        _editorText = text;
        editor.Text = text;
        if (version != _editorTextVersion && ReferenceEquals(_editor, editor) &&
            _editorText is { } latest && editor.Text != latest)
            editor.Text = latest;
    }
    public virtual bool BeginEdit() => !_unrealizing && BeginEditForCurrentRealization();
    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        if (!IsEditing || IsTextComposing || XamlRoot is null) return;
        for (var current = FocusManager.GetFocusedElement(XamlRoot) as DependencyObject;
            current is not null; current = VisualTreeHelper.GetParent(current))
            if (ReferenceEquals(current, this)) return;
        CommitEdit();
    }
    public virtual bool CommitEdit()
    {
        if (_edit is not { } edit) return true;
        if (edit.IsCommitting) return false;
        var realization = RealizationVersion;
        var result = edit.Commit(_editor?.Text);
        if (!ReferenceEquals(_edit, edit) || realization != RealizationVersion) return result;
        if (!result)
        {
            HasValidationError = true;
            if (!ReferenceEquals(_edit, edit) || realization != RealizationVersion) return false;
            // Exception.Message can be overridden by application code too.
            var message = edit.Error?.Message;
            if (ReferenceEquals(_edit, edit) && realization == RealizationVersion)
                ToolTipService.SetToolTip(this, message);
            return false;
        }
        _edit = null;
        if (!EndEditingVisuals() || realization != RealizationVersion) return true;
        UpdateValue();
        if (realization == RealizationVersion && _edit is null) (OwningCell ?? this).RaiseCellValueChanged();
        return true;
    }
    /// <summary>Reference-compatible edit completion for derived cell controls.</summary>
    protected internal void EndEdit() => CommitEdit();
    public virtual void CancelEdit()
    {
        if (_edit is not { } edit)
        {
            // A model cancellation can reenter Unrealize after its session was
            // detached but before its native IsEditing flag was cleared. Retire
            // that visual transition before the control is realized again.
            var generation = RealizationVersion;
            var editing = IsEditing;
            if (editing && generation == RealizationVersion && _edit is null) EndEditingVisuals();
            return;
        }
        var realization = RealizationVersion;
        _edit = null;
        Exception? failure = null;
        try { edit.Cancel(); }
        catch (Exception error) { failure = error; throw; }
        finally
        {
            try
            {
                // CancelEdit on the model can replace this cell and start a
                // new transaction before returning (or throwing). Only retire
                // the visual state that still belongs to our old realization.
                if (realization == RealizationVersion && _edit is null && EndEditingVisuals() &&
                    realization == RealizationVersion && _edit is null && !_unrealizing)
                    UpdateValue();
            }
            catch (Exception cleanup) when (failure is not null)
            { throw new AggregateException(failure, cleanup); }
        }
    }
    private bool EndEditingVisuals()
    {
        var realization = RealizationVersion;
        if (_edit is not null) return false;
        _compositionObserver?.Detach();
        // Clear a template-bound editor while still editing: the text cell's
        // Value facade must not write this cleanup value to the model. Each
        // native setter is a reentrancy boundary, not an atomic block.
        if (_editor is not null) SetEditorText(_editor, string.Empty);
        if (!IsCurrent()) return false;
        if (_editContent is not null) _editContent.Content = null;
        if (!IsCurrent()) return false;
        IsEditing = false;
        if (!IsCurrent()) return false;
        HasValidationError = false;
        if (!IsCurrent()) return false;
        ToolTipService.SetToolTip(this, null);
        if (!IsCurrent()) return false;
        UpdateContentKind();
        return IsCurrent();

        bool IsCurrent() => realization == RealizationVersion && _edit is null;
    }
    private void OnEditorKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Handled || !ReferenceEquals(sender, _editor) || _edit is null || IsTextComposing) return;
        var realization = RealizationVersion;
        if (e.Key == VirtualKey.Escape) { CancelEdit(); ReturnFocus(realization); e.Handled = true; }
        else if (e.Key == VirtualKey.Enter) { if (CommitEdit()) ReturnFocus(realization); e.Handled = true; }
    }
    private void ReturnFocus(int realization)
    {
        if (Presenter?.Owner is { } grid) grid.ReturnFocusAfterEditing(this, realization);
        else if (RealizationVersion == realization && RowIndex >= 0 && !IsEditing) Focus(FocusState.Keyboard);
    }
}
