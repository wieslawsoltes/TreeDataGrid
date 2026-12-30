using Avalonia;
using TreeDataGrid.Controls.A.Presentation;
using Core = global::TreeDataGrid.Abstractions;

namespace TreeDataGrid.Controls.A
{
    public partial class TreeDataGrid
    {
        /// <summary>The primary, framework-neutral source. The control owns view state, never this model.</summary>
        public static readonly StyledProperty<Core.ITreeDataGridSource?> ModelProperty =
            AvaloniaProperty.Register<TreeDataGrid, Core.ITreeDataGridSource?>(nameof(Model));
        public static readonly StyledProperty<ITreeDataGridPresentationOptions?> PresentationOptionsProperty =
            AvaloniaProperty.Register<TreeDataGrid, ITreeDataGridPresentationOptions?>(nameof(PresentationOptions));
        public static readonly DirectProperty<TreeDataGrid, TreeDataGridPresentation?> PresentationProperty =
            AvaloniaProperty.RegisterDirect<TreeDataGrid, TreeDataGridPresentation?>(nameof(Presentation), x => x.Presentation);
        private TreeDataGridPresentation? _presentation;
        public Core.ITreeDataGridSource? Model
        {
            get => GetValue(ModelProperty);
            set => SetValue(ModelProperty, value);
        }
        public ITreeDataGridPresentationOptions? PresentationOptions
        {
            get => GetValue(PresentationOptionsProperty);
            set => SetValue(PresentationOptionsProperty, value);
        }
        public TreeDataGridPresentation? Presentation => _presentation;
        private void UpdateCorePresentation()
        {
            if (Model is null)
            {
                if (HasColumnDefinitions && _explicitSource is null)
                    RebuildGeneratedSource();
                else
                    UpdateActiveSource();
                return;
            }
            var oldSource = _source;
            _source = null;
            _explicitSource = null;
            ReleaseGeneratedSource();
            if (oldSource is not null) RaisePropertyChanged(SourceProperty, oldSource, null);
            var presentation = TreeDataGridPresentation.Create(Model, PresentationOptions);
            if (!_updatingSelectionMode && IsSet(SelectionModeProperty))
            {
                _updatingSelectionMode = true;
                try { presentation.ApplySelectionMode(SelectionMode); }
                finally { _updatingSelectionMode = false; }
            }
            SetPresentation(presentation);
        }
        private void ReleaseCorePresentation()
        {
            if (Model is not null) _presentation?.Suspend();
        }
        private void SetPresentation(TreeDataGridPresentation? presentation)
        {
            UnsubscribeSourceEvents();
            var old = _presentation;
            if (old is not null)
            {
                old.NativeSelectionChanged -= OnNativeSelectionChanged;
                old.NativeSourceReset -= OnSelectionSourceReset;
            }
            _presentation = presentation;
            if (presentation is not null)
            {
                presentation.NativeSelectionChanged += OnNativeSelectionChanged;
                presentation.NativeSourceReset += OnSelectionSourceReset;
            }
            Columns = presentation?.Columns;
            ApplyColumnFittingMode();
            Rows = presentation?.Rows;
            _lastEmptyHeaderState = false;
            _lastEmptyHeaderViewportWidth = double.NaN;
            SyncEmptyStateHeaderViewport();
            if (presentation is not null && HasSortDescriptions)
                ApplyDeclarativeSortDescriptions(clearWhenEmpty: false);
            if (!_isAttachedToVisualTree)
                presentation?.Suspend();
            SelectionInteraction = presentation?.SelectionInteraction;
            SubscribeSourceEvents();
            SubscribeSelectionModel();
            if (presentation is null && old is not null)
                ClearSelectionPropertiesOnPresentationRemoved();
            else
                ReconcileSelectionOnPresentationChanged();
            OnPendingScrollContextChanged();
            RaisePropertyChanged(PresentationProperty, old, presentation);
            old?.Dispose();
        }
    }
}
