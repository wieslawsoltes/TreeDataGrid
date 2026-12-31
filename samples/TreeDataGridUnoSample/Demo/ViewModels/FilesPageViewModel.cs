using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Abstractions.Selection;
using TreeDataGridDemo.Models;
using TreeDataGrid.Controls.Uno;
using GridLength = Microsoft.UI.Xaml.GridLength;
using GridUnitType = Microsoft.UI.Xaml.GridUnitType;

namespace TreeDataGridUnoSample.Demo.ViewModels
{
    public partial class FilesPageViewModel : NotifyingBase
    {
        private readonly HierarchicalTreeDataGridSource<FileTreeNodeModel>? _treeSource;
        private FlatTreeDataGridSource<FileTreeNodeModel>? _flatSource;
        private ITreeDataGridSource<FileTreeNodeModel> _source;
        private bool _cellSelection;
        private FileTreeNodeModel? _root;
        private string _selectedDrive;
        private string? _selectedPath;

        public FilesPageViewModel()
        {
            Drives = DriveInfo.GetDrives().Select(x => x.Name).ToList();

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                _selectedDrive = "C:\\";
            }
            else
            {
                _selectedDrive = Drives.FirstOrDefault() ?? "/";
            }

            _source = _treeSource = CreateTreeSource();
            OnSelectedDriveChanged();
        }

        public bool CellSelection
        {
            get => _cellSelection;
            set
            {
                if (_cellSelection != value)
                {
                    _cellSelection = value;
                    ApplySelectionModel(Source);
                    RaisePropertyChanged();
                }
            }
        }

        public IList<string> Drives { get; }

        public bool FlatList
        {
            get => Source != _treeSource;
            set
            {
                if (value != FlatList)
                {
                    var next = value ? (ITreeDataGridSource<FileTreeNodeModel>)(_flatSource ??= CreateFlatSource()) : _treeSource!;
                    ApplySelectionModel(next);
                    Source = next;
                    RaisePropertyChanged();
                }
            }
        }

        public string SelectedDrive
        {
            get => _selectedDrive;
            set
            {
                if (value is not null && RaiseAndSetIfChanged(ref _selectedDrive, value))
                    OnSelectedDriveChanged();
            }
        }

        public string? SelectedPath
        {
            get => _selectedPath;
            set => SetSelectedPath(value);
        }

        public ITreeDataGridSource<FileTreeNodeModel> Source
        {
            get => _source;
            private set => RaiseAndSetIfChanged(ref _source, value);
        }

        private void OnSelectedDriveChanged()
        {
            var previousRoot = _root;
            _root = new FileTreeNodeModel(_selectedDrive, isDirectory: true, isRoot: true);

            if (_treeSource is not null)
                _treeSource.Items = new[] { _root };
            if (_flatSource is not null)
                _flatSource.Items = _root.Children;

            previousRoot?.Dispose();
        }

        private FlatTreeDataGridSource<FileTreeNodeModel> CreateFlatSource()
        {
            var result = new FlatTreeDataGridSource<FileTreeNodeModel>(_root!.Children)
                .WithCheckBoxColumn(null, x => x.IsChecked, o =>
                {
                    o.CanUserResize = false;
                })
                .WithTemplateColumnFromResourceKeys("Name", "FileNameCell", "FileNameEditCell", o =>
                {
                    o.Width = new GridLength(1, GridUnitType.Star);
                    o.CompareAscending = Compare(FileTreeNodeModel.SortAscending(x => x.Name));
                    o.CompareDescending = Compare(FileTreeNodeModel.SortDescending(x => x.Name));
                    o.TextSearchBinding = new Binding { Path = new PropertyPath(nameof(FileTreeNodeModel.Name)) };
                })
                .WithTextColumn("Size", x => x.Size, o =>
                {
                    o.CompareAscending = Compare(FileTreeNodeModel.SortAscending(x => x.Size));
                    o.CompareDescending = Compare(FileTreeNodeModel.SortDescending(x => x.Size));
                })
                .WithTextColumn("Modified", x => x.Modified, o =>
                {
                    o.CompareAscending = Compare(FileTreeNodeModel.SortAscending(x => x.Modified));
                    o.CompareDescending = Compare(FileTreeNodeModel.SortDescending(x => x.Modified));
                });

            ApplySelectionModel(result);
            return result;
        }

        private HierarchicalTreeDataGridSource<FileTreeNodeModel> CreateTreeSource()
        {
            var result = new HierarchicalTreeDataGridSource<FileTreeNodeModel>(Array.Empty<FileTreeNodeModel>())
                .WithCheckBoxColumn(null, x => x.IsChecked, o =>
                {
                    o.CanUserResize = false;
                })
                .WithHierarchicalExpanderColumn(
                    "Name",
                    new TreeDataGridTemplateColumn(null, "FileNameCell", "FileNameEditCell")
                    {
                        CompareAscending = Compare(FileTreeNodeModel.SortAscending(x => x.Name)),
                        CompareDescending = Compare(FileTreeNodeModel.SortDescending(x => x.Name)),
                        TextSearchBinding = new Binding { Path = new PropertyPath(nameof(FileTreeNodeModel.Name)) },
                    },
                    x => x.Children,
                    o =>
                    {
                        o.Width = new GridLength(1, GridUnitType.Star);
                        o.HasChildren = x => x.HasChildren;
                        o.IsExpanded = x => x.IsExpanded;
                    })
                .WithTextColumn("Size", x => x.Size, o =>
                {
                    o.CompareAscending = Compare(FileTreeNodeModel.SortAscending(x => x.Size));
                    o.CompareDescending = Compare(FileTreeNodeModel.SortDescending(x => x.Size));
                })
                .WithTextColumn("Modified", x => x.Modified, o =>
                {
                    o.CompareAscending = Compare(FileTreeNodeModel.SortAscending(x => x.Modified));
                    o.CompareDescending = Compare(FileTreeNodeModel.SortDescending(x => x.Modified));
                });

            ApplySelectionModel(result);
            return result;
        }

        private void SetSelectedPath(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                ClearSelection(Source);
                return;
            }

            if (FlatList)
            {
                if (_root is not null)
                {
                    var children = _root.Children;
                    for (var i = 0; i < children.Count; ++i)
                    {
                        if (string.Equals(children[i].Path, value, StringComparison.OrdinalIgnoreCase))
                        {
                            SelectModelIndex(Source, new IndexPath(i));
                            return;
                        }
                    }
                }
                ClearSelection(Source);
                return;
            }

            var path = value;
            var components = new Stack<string>();
            DirectoryInfo? d = null;

            if (File.Exists(path))
            {
                var f = new FileInfo(path);
                components.Push(f.Name);
                d = f.Directory;
            }
            else if (Directory.Exists(path))
            {
                d = new DirectoryInfo(path);
            }

            while (d is not null)
            {
                components.Push(d.Name);
                d = d.Parent;
            }

            var index = IndexPath.Unselected;

            if (components.Count > 0)
            {
                var drive = components.Pop();
                var driveIndex = Drives.ToList().FindIndex(x => string.Equals(x, drive, StringComparison.OrdinalIgnoreCase));

                if (driveIndex >= 0)
                    SelectedDrive = Drives[driveIndex];

                FileTreeNodeModel? node = _root;
                index = new IndexPath(0);

                while (node is not null && components.Count > 0)
                {
                    node.IsExpanded = true;

                    var component = components.Pop();
                    var i = node.Children.ToList().FindIndex(x => string.Equals(x.Name, component, StringComparison.OrdinalIgnoreCase));
                    node = i >= 0 ? node.Children[i] : null;
                    index = i >= 0 ? index.Append(i) : default;
                }
            }

            SelectModelIndex(Source, index);
        }

        private void ApplySelectionModel(ITreeDataGridSource<FileTreeNodeModel> source)
        {
            if (source.Selection is ITreeDataGridRowSelectionModel<FileTreeNodeModel> oldRow)
                oldRow.SelectionChanged -= SelectionChanged;
            else if (source.Selection is ITreeDataGridCellSelectionModel<FileTreeNodeModel> oldCell)
                oldCell.SelectionChanged -= CellSelectionChanged;

            if (_cellSelection)
            {
                var selection = new TreeDataGridCellSelectionModel<FileTreeNodeModel>(source) { SingleSelect = false };
                selection.SelectionChanged += CellSelectionChanged;
                source.Selection = selection;
            }
            else
            {
                var selection = new TreeDataGridRowSelectionModel<FileTreeNodeModel>(source) { SingleSelect = false };
                selection.SelectionChanged += SelectionChanged;
                source.Selection = selection;
            }
        }

        private static void ClearSelection(ITreeDataGridSource source)
        {
            if (source.Selection is ITreeDataGridRowSelectionModel<FileTreeNodeModel> row)
                row.Clear();
            else if (source.Selection is ITreeDataGridCellSelectionModel<FileTreeNodeModel> cell)
                cell.Clear();
        }

        private static void SelectModelIndex(ITreeDataGridSource source, IndexPath index)
        {
            if (source.Selection is ITreeDataGridRowSelectionModel<FileTreeNodeModel> row)
                row.SelectedIndex = index;
            else if (source.Selection is ITreeDataGridCellSelectionModel<FileTreeNodeModel> cell)
            {
                if (index == IndexPath.Unselected)
                    cell.Clear();
                else
                    cell.SelectedIndex = new CellIndex(1, index);
            }
        }

        private void SelectionChanged(object? sender, TreeSelectionModelSelectionChangedEventArgs<FileTreeNodeModel> e)
        {
            if (Source.Selection is not ITreeDataGridRowSelectionModel<FileTreeNodeModel> rowSelection)
                return;
            var selectedPath = rowSelection.SelectedItem?.Path;
            RaiseAndSetIfChanged(ref _selectedPath, selectedPath, nameof(SelectedPath));

            foreach (var i in e.DeselectedItems)
                System.Diagnostics.Trace.WriteLine($"Deselected '{i?.Path}'");
            foreach (var i in e.SelectedItems)
                System.Diagnostics.Trace.WriteLine($"Selected '{i?.Path}'");
        }

        private void CellSelectionChanged(object? sender, TreeDataGridCellSelectionChangedEventArgs e)
        {
            if (Source.Selection is not ITreeDataGridCellSelectionModel<FileTreeNodeModel> cellSelection)
                return;
            var rowIndex = cellSelection.SelectedIndex.RowIndex;
            var displayed = rowIndex == IndexPath.Unselected ? -1 : Source.Rows.ModelIndexToRowIndex(rowIndex);
            var selectedPath = displayed >= 0 ? (Source.Rows[displayed].Model as FileTreeNodeModel)?.Path : null;
            RaiseAndSetIfChanged(ref _selectedPath, selectedPath, nameof(SelectedPath));
        }

        private static Comparison<object?> Compare(Comparison<FileTreeNodeModel?> comparison)
        {
            return (x, y) => comparison((FileTreeNodeModel?)x, (FileTreeNodeModel?)y);
        }
    }
}
