using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows.Input;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Controls.Uno;
using TreeDataGridDemo.Models;

namespace TreeDataGridUnoSample.Demo.ViewModels
{
    internal sealed class DeclarativeShowcasePageViewModel : NotifyingBase
    {
        private static readonly ShowcaseTaskItem[] s_emptyItems = Array.Empty<ShowcaseTaskItem>();
        private readonly List<ShowcaseTaskItem> _allItems;
        private readonly ResettableObservableCollection<ShowcaseTaskItem> _visibleItems;
        private ShowcaseTaskItem? _selectedTask;
        private string _filterText = string.Empty;
        private bool _showCategoryColumn = true;
        private string _ownerColumnHeader = "Owner";
        private bool _allowTriStateSorting = true;
        private bool _blockSorting;
        private bool _useEmptyItemsSource;
        private bool _areAlternatingRowsEnabled = true;
        private bool _showSelectionHighlight = true;
        private TreeDataGridColumnFittingMode _columnFittingMode = TreeDataGridColumnFittingMode.Standard;
        private TreeDataGridGridLinesVisibility _gridLinesVisibility = TreeDataGridGridLinesVisibility.Horizontal;
        private string _lastSortLog = "Initial multi-sort: IsPinned DESC, Title ASC";
        private string _lastActivationLog = "Double-click a row or press Enter to activate.";
        private string _selectionSummary = "Selected: none (0)";

        public DeclarativeShowcasePageViewModel()
        {
            var categories = new[]
            {
                new ShowcaseCategoryInfo("Core", 1),
                new ShowcaseCategoryInfo("Layout", 2),
                new ShowcaseCategoryInfo("Performance", 3),
                new ShowcaseCategoryInfo("Sorting", 4),
                new ShowcaseCategoryInfo("Theming", 5),
            };
            var owners = new[] { "Ada", "Grace", "Linus", "Margaret", "Ken", "Barbara" };

            _allItems = Enumerable.Range(1, 250)
                .Select(i => new ShowcaseTaskItem(
                    id: i,
                    title: $"Task #{i:000} — {categories[i % categories.Length].Name} backlog item",
                    owner: owners[i % owners.Length],
                    category: categories[i % categories.Length],
                    progress: (i * 17) % 101,
                    isPinned: i % 25 == 0))
                .ToList();

            _visibleItems = new ResettableObservableCollection<ShowcaseTaskItem>(_allItems);
            SelectedTasks = new ObservableCollection<ShowcaseTaskItem>();
            SelectedTasks.CollectionChanged += OnSelectedTasksChanged;

            RowActivationCommand = new SimpleActionCommand(OnRowActivatedCommand);
            TogglePinCommand = new SimpleActionCommand(OnTogglePin);
        }

        public IEnumerable ItemsSource =>
            _useEmptyItemsSource ? s_emptyItems : _visibleItems;

        public ObservableCollection<ShowcaseTaskItem> VisibleItems => _visibleItems;

        public ObservableCollection<ShowcaseTaskItem> SelectedTasks { get; }

        public ICommand RowActivationCommand { get; }

        public ICommand TogglePinCommand { get; }

        public TreeDataGridColumnFittingMode[] ColumnFittingModes { get; } =
            Enum.GetValues<TreeDataGridColumnFittingMode>();

        public TreeDataGridGridLinesVisibility[] GridLinesVisibilities { get; } =
            Enum.GetValues<TreeDataGridGridLinesVisibility>();

        public ShowcaseTaskItem? SelectedTask
        {
            get => _selectedTask;
            set
            {
                if (!ReferenceEquals(_selectedTask, value))
                {
                    _selectedTask = value;
                    RaisePropertyChanged();
                }
                UpdateSelectionSummary();
            }
        }

        public string FilterText
        {
            get => _filterText;
            set
            {
                var normalized = value ?? string.Empty;
                if (string.Equals(_filterText, normalized, StringComparison.Ordinal))
                    return;
                _filterText = normalized;
                RaisePropertyChanged();
                ApplyFilter();
            }
        }

        public bool ShowCategoryColumn
        {
            get => _showCategoryColumn;
            set
            {
                if (_showCategoryColumn != value)
                {
                    _showCategoryColumn = value;
                    RaisePropertyChanged();
                }
            }
        }

        public string OwnerColumnHeader
        {
            get => _ownerColumnHeader;
            set
            {
                if (!string.Equals(_ownerColumnHeader, value, StringComparison.Ordinal))
                {
                    _ownerColumnHeader = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool AllowTriStateSorting
        {
            get => _allowTriStateSorting;
            set
            {
                if (_allowTriStateSorting != value)
                {
                    _allowTriStateSorting = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool BlockSorting
        {
            get => _blockSorting;
            set
            {
                if (_blockSorting != value)
                {
                    _blockSorting = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool UseEmptyItemsSource
        {
            get => _useEmptyItemsSource;
            set
            {
                if (_useEmptyItemsSource == value)
                    return;
                _useEmptyItemsSource = value;
                RaisePropertyChanged();
                RaisePropertyChanged(nameof(ItemsSource));
            }
        }

        public bool AreAlternatingRowsEnabled
        {
            get => _areAlternatingRowsEnabled;
            set
            {
                if (_areAlternatingRowsEnabled != value)
                {
                    _areAlternatingRowsEnabled = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool ShowSelectionHighlight
        {
            get => _showSelectionHighlight;
            set
            {
                if (_showSelectionHighlight != value)
                {
                    _showSelectionHighlight = value;
                    RaisePropertyChanged();
                }
            }
        }

        public TreeDataGridColumnFittingMode ColumnFittingMode
        {
            get => _columnFittingMode;
            set
            {
                if (_columnFittingMode != value)
                {
                    _columnFittingMode = value;
                    RaisePropertyChanged();
                }
            }
        }

        public TreeDataGridGridLinesVisibility GridLinesVisibility
        {
            get => _gridLinesVisibility;
            set
            {
                if (_gridLinesVisibility != value)
                {
                    _gridLinesVisibility = value;
                    RaisePropertyChanged();
                }
            }
        }

        public string LastSortLog
        {
            get => _lastSortLog;
            set
            {
                if (!string.Equals(_lastSortLog, value, StringComparison.Ordinal))
                {
                    _lastSortLog = value;
                    RaisePropertyChanged();
                }
            }
        }

        public string LastActivationLog
        {
            get => _lastActivationLog;
            set
            {
                if (!string.Equals(_lastActivationLog, value, StringComparison.Ordinal))
                {
                    _lastActivationLog = value;
                    RaisePropertyChanged();
                }
            }
        }

        public string SelectionSummary
        {
            get => _selectionSummary;
            private set
            {
                if (!string.Equals(_selectionSummary, value, StringComparison.Ordinal))
                {
                    _selectionSummary = value;
                    RaisePropertyChanged();
                }
            }
        }

        public void ToggleOwnerHeader()
        {
            OwnerColumnHeader = OwnerColumnHeader == "Owner" ? "Assigned Engineer" : "Owner";
        }

        public void ApplyFilter()
        {
            var query = _filterText?.Trim();
            var filtered = string.IsNullOrEmpty(query)
                ? _allItems
                : _allItems.Where(x =>
                    x.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    x.Owner.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    x.Category.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

            _visibleItems.ReplaceAll(filtered);
        }

        public void SelectTopThree()
        {
            SelectedTasks.Clear();
            foreach (var item in _visibleItems.Take(3))
                SelectedTasks.Add(item);
            if (_selectedTask is null || !SelectedTasks.Contains(_selectedTask))
                SelectedTask = SelectedTasks.FirstOrDefault();
            UpdateSelectionSummary();
        }

        public ShowcaseTaskItem? GetItemById(int id) =>
            _visibleItems.FirstOrDefault(x => x.Id == id) ?? _visibleItems.LastOrDefault();

        public void RecordColumnSorting(TreeDataGridColumnSortingEventArgs e)
        {
            if (BlockSorting)
            {
                e.Cancel = true;
                LastSortLog = $"Canceled sort on '{e.Column.Header}' ({e.SortMemberPath ?? "custom"})";
                return;
            }

            LastSortLog = e.IsResetRequested
                ? $"Reset sort from '{e.Column.Header}'"
                : $"Sorting '{e.Column.Header}' ({e.SortMemberPath ?? "custom"}) -> {e.RequestedDirection}";
        }

        private void OnRowActivatedCommand(object? parameter)
        {
            if (parameter is ShowcaseTaskItem item)
                LastActivationLog = $"Activated Task #{item.Id:000} ({item.Category.Name}, {item.Progress}%)";
        }

        private void OnTogglePin(object? parameter)
        {
            if (parameter is ShowcaseTaskItem item)
            {
                item.IsPinned = !item.IsPinned;
                LastActivationLog = $"Toggled pin on Task #{item.Id:000} (tap isolated from row activation)";
            }
        }

        private void OnSelectedTasksChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
            UpdateSelectionSummary();

        private void UpdateSelectionSummary()
        {
            SelectionSummary = SelectedTask is null && SelectedTasks.Count == 0
                ? "Selected: none (0)"
                : $"Selected: {SelectedTask?.Title ?? SelectedTasks[0].Title} ({SelectedTasks.Count} total)";
        }

        internal sealed class ResettableObservableCollection<T> : ObservableCollection<T>
        {
            public ResettableObservableCollection(IEnumerable<T> items)
                : base(items)
            {
            }

            public void ReplaceAll(IEnumerable<T> items)
            {
                Items.Clear();
                foreach (var item in items)
                    Items.Add(item);
                OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
                OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }

        private sealed class SimpleActionCommand : ICommand
        {
            private readonly Action<object?> _execute;

            public SimpleActionCommand(Action<object?> execute) => _execute = execute;

            public event EventHandler? CanExecuteChanged
            {
                add { }
                remove { }
            }

            public bool CanExecute(object? parameter) => true;

            public void Execute(object? parameter) => _execute(parameter);
        }
    }
}
