using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Media;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Selection;

namespace TreeDataGrid.Controls.A.Primitives
{
    public class TreeDataGridTextCell : TreeDataGridCell
    {
        public static readonly DirectProperty<TreeDataGridTextCell, TextTrimming> TextTrimmingProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridTextCell, TextTrimming>(
                nameof(TextTrimming),
                o => o.TextTrimming);

        public static readonly DirectProperty<TreeDataGridTextCell, TextWrapping> TextWrappingProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridTextCell, TextWrapping>(
                nameof(TextWrapping),
                o => o.TextWrapping);

        public static readonly DirectProperty<TreeDataGridTextCell, string?> ValueProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridTextCell, string?>(
                nameof(Value),
                o => o.Value,
                (o, v) => o.Value = v);

        public static readonly DirectProperty<TreeDataGridTextCell, TextAlignment> TextAlignmentProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGridTextCell, TextAlignment>(
                nameof(TextAlignment),
                o => o.TextAlignment,
                (o, v) => o.TextAlignment = v);

        private string? _value;
        private TextBlock? _textBlock;
        private bool _managesText;
        private bool _managesTextTrimming;
        private bool _managesTextWrapping;
        private bool _managesTextAlignment;
        private IDisposable? _textTrimmingSetter;
        private IDisposable? _textWrappingSetter;
        private IDisposable? _textAlignmentSetter;
        private TextBox? _edit;
        private bool _modelValueChanging;
        private TextTrimming _textTrimming = TextTrimming.CharacterEllipsis;
        private TextWrapping _textWrapping = TextWrapping.NoWrap;
        private TextAlignment _textAlignment = TextAlignment.Left;

        public TextTrimming TextTrimming
        {
            get => _textTrimming;
            set
            {
                if (SetAndRaise(TextTrimmingProperty, ref _textTrimming, value) && _managesTextTrimming && _textBlock is not null)
                    ApplyTextTrimming();
            }
        }

        public TextWrapping TextWrapping
        {
            get => _textWrapping;
            set
            {
                if (SetAndRaise(TextWrappingProperty, ref _textWrapping, value) && _managesTextWrapping && _textBlock is not null)
                    ApplyTextWrapping();
            }
        }

        public string? Value
        {
            get => _value;
            set
            {
                if (SetAndRaise(ValueProperty, ref _value, value))
                {
                    if (_managesText && _textBlock is not null)
                        _textBlock.Text = value;

                    if (Model is ITextCell cell && cell is not IRowNumberCell)
                    {
                        if (!_modelValueChanging)
                            cell.Text = _value;
                        RaiseCellValueChanged();
                    }
                }
            }
        }

        public TextAlignment TextAlignment
        {
            get => _textAlignment;
            set
            {
                if (SetAndRaise(TextAlignmentProperty, ref _textAlignment, value) && _managesTextAlignment && _textBlock is not null)
                    ApplyTextAlignment();
            }
        }

        public override void Realize(
            TreeDataGridElementFactory factory,
            ITreeDataGridSelectionInteraction? selection,
            ICell model,
            int columnIndex,
            int rowIndex)
        {
            var nextValue = model is IRowNumberCell rowNumberCell
                ? rowNumberCell.FormatRowIndex(rowIndex)
                : (model as ITextCell)?.Text;
            var textModel = model as ITextCell;
            var nextTrimming = textModel?.TextTrimming ?? TextTrimming.CharacterEllipsis;
            var nextWrapping = textModel?.TextWrapping ?? TextWrapping.NoWrap;
            var nextAlignment = textModel?.TextAlignment ?? TextAlignment.Left;

            _modelValueChanging = true;
            try
            {
                Value = nextValue;
                TextTrimming = nextTrimming;
                TextWrapping = nextWrapping;
                TextAlignment = nextAlignment;
            }
            finally
            {
                _modelValueChanging = false;
            }

            base.Realize(factory, selection, model, columnIndex, rowIndex);
            SubscribeToModelChanges();
        }

        protected override void OnRowIndexChanged(int oldRowIndex, int newRowIndex)
        {
            base.OnRowIndexChanged(oldRowIndex, newRowIndex);
            if (Model is IRowNumberCell rowNumberCell)
            {
                _modelValueChanging = true;
                try
                {
                    Value = rowNumberCell.FormatRowIndex(newRowIndex);
                }
                finally
                {
                    _modelValueChanging = false;
                }
            }
        }

        public override void Unrealize()
        {
            UnsubscribeFromModelChanges();
            base.Unrealize();
        }

        protected override void UpdateValue()
        {
            Value = Model is IRowNumberCell rowNumberCell
                ? rowNumberCell.FormatRowIndex(RowIndex)
                : (Model as ITextCell)?.Text;
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            _textTrimmingSetter?.Dispose();
            _textTrimmingSetter = null;
            _textWrappingSetter?.Dispose();
            _textWrappingSetter = null;
            _textAlignmentSetter?.Dispose();
            _textAlignmentSetter = null;

            _textBlock = e.NameScope.Find<TextBlock>("PART_TextBlock");
            _managesText = _textBlock is not null && !_textBlock.IsSet(TextBlock.TextProperty);
            _managesTextTrimming = _textBlock is not null && !_textBlock.IsSet(TextBlock.TextTrimmingProperty);
            _managesTextWrapping = _textBlock is not null && !_textBlock.IsSet(TextBlock.TextWrappingProperty);
            _managesTextAlignment = _textBlock is not null && !_textBlock.IsSet(TextBlock.TextAlignmentProperty);

            if (_textBlock is not null)
            {
                if (_managesText)
                    _textBlock.Text = _value;
                if (_managesTextTrimming)
                    ApplyTextTrimming();
                if (_managesTextWrapping && _textWrapping != TextWrapping.NoWrap)
                    ApplyTextWrapping();
                if (_managesTextAlignment && _textAlignment != TextAlignment.Left)
                    ApplyTextAlignment();
            }

            if (IsEditing)
            {
                _edit = e.NameScope.Find<TextBox>("PART_Edit");
                if (_edit is not null)
                {
                    _edit.SelectAll();
                    _edit.Focus();
                }
            }
            else
            {
                _edit = null;
            }
        }

        protected override void OnModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            base.OnModelPropertyChanged(sender, e);

            if (e.PropertyName == nameof(ITextCell.Value))
            {
                try
                {
                    _modelValueChanging = true;
                    UpdateValue();
                }
                finally
                {
                    _modelValueChanging = false;
                }
            }
        }

        private void ApplyTextTrimming()
        {
            _textTrimmingSetter?.Dispose();
            _textTrimmingSetter = _textBlock?.SetValue(TextBlock.TextTrimmingProperty, _textTrimming, BindingPriority.Template);
        }

        private void ApplyTextWrapping()
        {
            _textWrappingSetter?.Dispose();
            _textWrappingSetter = _textBlock?.SetValue(TextBlock.TextWrappingProperty, _textWrapping, BindingPriority.Template);
        }

        private void ApplyTextAlignment()
        {
            _textAlignmentSetter?.Dispose();
            _textAlignmentSetter = _textBlock?.SetValue(TextBlock.TextAlignmentProperty, _textAlignment, BindingPriority.Template);
        }
    }
}
