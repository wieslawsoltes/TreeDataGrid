using System;
using System.Collections.Generic;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace TreeDataGrid.Controls.A.Models.TreeDataGrid
{
    internal interface IGeneratedColumnDisposable
    {
        void DisposeGeneratedResources();
    }

    /// <summary>
    /// A column in an <see cref="ITreeDataGridSource"/> which displays its values using a data
    /// template.
    /// </summary>
    /// <typeparam name="TModel">The model type.</typeparam>
    public class TemplateColumn<TModel> : ColumnBase<TModel>, ITextSearchableColumn<TModel>,
        IReusableCellColumn<TModel>, global::TreeDataGrid.Controls.A.Presentation.ICellColumn<TModel>, IGeneratedColumnDisposable
    {
        private readonly Func<Control, IDataTemplate> _getCellTemplate;
        private readonly Func<Control, IDataTemplate>? _getEditingCellTemplate;
        private IDataTemplate? _cellTemplate;
        private IDataTemplate? _cellEditingTemplate;
        private object? _cellTemplateResourceKey;
        private object? _cellEditingTemplateResourceKey;
        internal IDisposable? TextSearchLifetime { get; set; }

        void IGeneratedColumnDisposable.DisposeGeneratedResources()
        {
            TextSearchLifetime?.Dispose();
            TextSearchLifetime = null;
        }

        public TemplateColumn(
            object? header,
            IDataTemplate cellTemplate,
            IDataTemplate? cellEditingTemplate = null,
            GridLength? width = null,
            TemplateColumnOptions<TModel>? options = null)
            : base(header, width, options ?? new())
        {
            _getCellTemplate = GetCellTemplate;
            _cellTemplate = cellTemplate;
            _cellEditingTemplate = cellEditingTemplate;
            _getEditingCellTemplate = cellEditingTemplate is not null ?
                GetCellEditingTemplate : null;
        }

        public TemplateColumn(
            object? header,
            object cellTemplateResourceKey,
            object? cellEditingTemplateResourceKey = null,
            GridLength? width = null,
            TemplateColumnOptions<TModel>? options = null)
            : base(header, width, options ?? new())
        {
            _cellTemplateResourceKey = cellTemplateResourceKey ??
                throw new ArgumentNullException(nameof(cellTemplateResourceKey));
            _cellEditingTemplateResourceKey = cellEditingTemplateResourceKey;
            _getCellTemplate = GetCellTemplate;
            _getEditingCellTemplate = cellEditingTemplateResourceKey is not null ?
                GetCellEditingTemplate : null;
        }

        public new TemplateColumnOptions<TModel> Options => (TemplateColumnOptions<TModel>)base.Options;

        bool ITextSearchableColumn<TModel>.IsTextSearchEnabled => Options.IsTextSearchEnabled;

        /// <summary>
        /// Gets the template to use to display the contents of a cell that is not in editing mode.
        /// </summary>
        public IDataTemplate GetCellTemplate(Control anchor)
        {
            if (_cellTemplate is not null)
                return _cellTemplate;
            
            _cellTemplate = anchor.FindResource(_cellTemplateResourceKey!) as IDataTemplate;

            if (_cellTemplate is null)
                throw new KeyNotFoundException(
                    $"No data template resource with the key of '{_cellTemplateResourceKey}' " +
                    $"could be found for the template column '{Header}'.");

            return _cellTemplate;
        }

        /// <summary>
        /// Gets the template to use to display the contents of a cell that is in editing mode.
        /// </summary>
        public IDataTemplate GetCellEditingTemplate(Control anchor)
        {
            if (_cellEditingTemplate is not null)
                return _cellEditingTemplate;

            _cellEditingTemplate = anchor.FindResource(_cellEditingTemplateResourceKey!) as IDataTemplate;

            if (_cellEditingTemplate is null)
                throw new KeyNotFoundException(
                    $"No data template resource with the key of '{_cellEditingTemplateResourceKey}' " +
                    "could be found for the template column '{Header}'.");

            return _cellEditingTemplate;
        }

        /// <summary>
        /// Creates a cell for this column on the specified row.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <returns>The cell.</returns>
        public override ICell CreateCell(IRow<TModel> row)
        {
            return new TemplateCell(row.Model, _getCellTemplate, _getEditingCellTemplate, Options);
        }

        public ICell CreateCell(global::TreeDataGrid.Abstractions.Models.IRow<TModel> row) =>
            new TemplateCell(row.Model, _getCellTemplate, _getEditingCellTemplate, Options);

        public bool TryReuseCell(ICell cell, global::TreeDataGrid.Abstractions.Models.IRow<TModel> row)
        {
            if (cell is not TemplateCell template) return false;
            template.SetValue(row.Model);
            return true;
        }

        public override Comparison<TModel?>? GetComparison(ListSortDirection direction)
        {
            if (Options.CanUserSortColumn == false)
                return null;

            var custom = direction switch
            {
                ListSortDirection.Ascending => Options.CompareAscending,
                ListSortDirection.Descending => Options.CompareDescending,
                _ => null,
            };
            if (custom is not null)
                return custom;

            if (!string.IsNullOrWhiteSpace(Options.SortMemberPath))
                return global::TreeDataGrid.Abstractions.Utils.PropertyPathComparer.Create<TModel>(Options.SortMemberPath!, direction);

            return null;
        }

        string? ITextSearchableColumn<TModel>.SelectValue(TModel model) => Options.TextSearchValueSelector?.Invoke(model);

        bool IReusableCellColumn<TModel>.TryReuseCell(ICell cell, IRow<TModel> row)
        {
            if (cell is TemplateCell templateCell)
            {
                templateCell.SetValue(row.Model);
                return true;
            }

            return false;
        }
    }
}
