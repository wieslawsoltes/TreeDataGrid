using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
namespace TreeDataGrid.Abstractions.Selection
{
    public class TreeDataGridRowSelectionModel<TModel> : TreeSelectionModelBase<TModel>, ITreeDataGridRowSelectionModel<TModel> where TModel : class
    {
        private readonly ITreeDataGridSource<TModel> _source;
        private bool _stateChanged;
        public event EventHandler? StateChanged;
        public TreeDataGridRowSelectionModel(ITreeDataGridSource<TModel> source) : base(source.Items)
        {
            _source = source;
        }
        private void NotifyStateChanged()
        {
            if (IsSourceCollectionChanging)
                _stateChanged = true;
            else
                StateChanged?.Invoke(this, EventArgs.Empty);
        }
        internal override void OnSelectionChangedCore() => NotifyStateChanged();
        internal override void OnIndexesChangedCore()
        {
            if (Count > 0)
                NotifyStateChanged();
        }
        internal override void OnSourceResetCore() => NotifyStateChanged();
        internal override void OnSelectionReconciled() => NotifyStateChanged();
        protected override void OnSourceCollectionChangeFinished()
        {
            if (!_stateChanged)
                return;
            _stateChanged = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
        IEnumerable? ITreeDataGridSelection.Source { get => Source; set => Source = value; }
        protected internal override IEnumerable<TModel>? GetChildren(TModel node) => _source.GetModelChildren(node)?.Cast<TModel>();
    }
}
