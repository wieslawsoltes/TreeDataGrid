using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Primitives;
using Xunit;
using Core = global::TreeDataGrid.Abstractions;
using TreeDataGridControl = global::TreeDataGrid.Controls.A.TreeDataGrid;

namespace TreeDataGrid.A.Tests;

public class CellIsEnabledTests
{
    [AvaloniaFact(Timeout = 10000)]
    public void IsEnabledSelector_Disables_Individual_Text_CheckBox_And_Template_Cells_And_Blocks_Editing()
    {
        var items = new ObservableCollection<AssayRow>
        {
            new("Sample", "CD4", true, canEditMarker: true, canToggleQc: true),
            new("Control", "N/A", false, canEditMarker: false, canToggleQc: true),
            new("Blank", "N/A", false, canEditMarker: false, canToggleQc: false),
        };

        var source = new FlatTreeDataGridSource<AssayRow>(items)
        {
            Columns =
            {
                new TextColumn<AssayRow, string>(
                    "Marker",
                    x => x.Marker,
                    (x, v) => x.Marker = v ?? string.Empty,
                    new GridLength(140),
                    new TextColumnOptions<AssayRow>
                    {
                        BeginEditGestures = BeginEditGestures.Default | BeginEditGestures.Enter | BeginEditGestures.Space | BeginEditGestures.Tap,
                        IsEnabledSelector = x => x.CanEditMarker,
                    }),
                new CheckBoxColumn<AssayRow>(
                    "QC",
                    x => x.QcPassed,
                    (x, v) => x.QcPassed = v,
                    new GridLength(80),
                    new CheckBoxColumnOptions<AssayRow>
                    {
                        IsEnabledSelector = x => x.CanToggleQc,
                    }),
                new TemplateColumn<AssayRow>(
                    "Tag",
                    new FuncDataTemplate<AssayRow>((x, _) => new TextBlock { Text = x?.RowType }),
                    new FuncDataTemplate<AssayRow>((x, _) => new TextBox { Text = x?.RowType }),
                    new GridLength(100),
                    new TemplateColumnOptions<AssayRow>
                    {
                        BeginEditGestures = BeginEditGestures.F2,
                        IsEnabledSelector = x => x.CanEditMarker,
                    }),
            },
        };

        using var theme = ThemeScope.Create();
        var grid = new TreeDataGridControl { Source = source };
        var window = new TestWindow(grid, new Size(460, 220));

        try
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            var sampleMarker = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 0));
            var controlMarker = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 1));
            var blankQc = Assert.IsType<TreeDataGridCheckBoxCell>(grid.TryGetCell(1, 2));
            var controlQc = Assert.IsType<TreeDataGridCheckBoxCell>(grid.TryGetCell(1, 1));
            var sampleTag = Assert.IsType<TreeDataGridTemplateCell>(grid.TryGetCell(2, 0));
            var controlTag = Assert.IsType<TreeDataGridTemplateCell>(grid.TryGetCell(2, 1));

            // Enabled / disabled states & visual feedback.
            Assert.True(sampleMarker.IsEnabled);
            Assert.DoesNotContain(":disabled", sampleMarker.Classes);
            Assert.Equal(1.0, sampleMarker.Opacity, 2);

            Assert.False(controlMarker.IsEnabled);
            Assert.Contains(":disabled", controlMarker.Classes);
            Assert.True(controlMarker.Opacity < 1.0, $"Expected disabled opacity < 1, got {controlMarker.Opacity}.");

            Assert.True(controlQc.IsEnabled);
            Assert.False(blankQc.IsEnabled);
            var blankCheckBox = Assert.Single(blankQc.GetVisualDescendants().OfType<CheckBox>());
            Assert.False(blankCheckBox.IsEffectivelyEnabled);

            Assert.True(sampleTag.IsEnabled);
            Assert.False(controlTag.IsEnabled);

            // Interaction blocking on disabled cells.
            controlMarker.BeginEdit();
            Assert.False(controlMarker.IsEditing);

            foreach (var key in new[] { Key.F2, Key.Enter, Key.Space })
            {
                var keyArgs = new KeyEventArgs
                {
                    RoutedEvent = InputElement.KeyDownEvent,
                    Key = key,
                    Source = controlMarker,
                };
                controlMarker.RaiseEvent(keyArgs);
                Assert.False(controlMarker.IsEditing);
            }

            controlTag.BeginEdit();
            Assert.False(controlTag.IsEditing);

            // Enabled cell can enter edit mode normally.
            sampleMarker.BeginEdit();
            Assert.True(sampleMarker.IsEditing);

            // Live INPC transition to disabled cancels active edit immediately!
            items[0].CanEditMarker = false;
            Assert.False(sampleMarker.IsEnabled);
            Assert.False(sampleMarker.IsEditing);

            // Live INPC transition back to enabled restores IsEnabled.
            items[0].CanEditMarker = true;
            Assert.True(sampleMarker.IsEnabled);
            Assert.Equal(1.0, sampleMarker.Opacity, 2);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact(Timeout = 10000)]
    public void IsEnabledBinding_Works_Across_CodeBehind_And_Declarative_Xaml_Columns_And_Updates_Live()
    {
        var items = new ObservableCollection<AssayRow>
        {
            new("Sample", "CD4", true, canEditMarker: true, canToggleQc: true),
            new("Control", "N/A", false, canEditMarker: false, canToggleQc: false),
        };

        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            ItemsSource = items,
        };
        grid.ColumnDefinitions.Add(new TreeDataGridTextColumn
        {
            Header = "Marker",
            Binding = new Binding(nameof(AssayRow.Marker)),
            IsEnabledBinding = new Binding(nameof(AssayRow.CanEditMarker)),
            Width = new GridLength(140),
        });
        grid.ColumnDefinitions.Add(new TreeDataGridCheckBoxColumn
        {
            Header = "QC",
            Binding = new Binding(nameof(AssayRow.QcPassed)),
            IsEnabledBinding = new Binding(nameof(AssayRow.CanToggleQc)),
            Width = new GridLength(90),
        });
        grid.ColumnDefinitions.Add(new TreeDataGridTemplateColumn
        {
            Header = "Template",
            CellTemplate = new FuncDataTemplate<AssayRow>((x, _) => new TextBlock { Text = x?.Marker }),
            IsEnabledBinding = new Binding(nameof(AssayRow.CanEditMarker)),
            Width = new GridLength(120),
        });

        var window = CreateWindow(grid);
        try
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            var row0Text = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 0));
            var row1Text = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 1));
            var row0Check = Assert.IsType<TreeDataGridCheckBoxCell>(grid.TryGetCell(1, 0));
            var row1Check = Assert.IsType<TreeDataGridCheckBoxCell>(grid.TryGetCell(1, 1));
            var row0Template = Assert.IsType<TreeDataGridTemplateCell>(grid.TryGetCell(2, 0));
            var row1Template = Assert.IsType<TreeDataGridTemplateCell>(grid.TryGetCell(2, 1));

            Assert.True(row0Text.IsEnabled);
            Assert.False(row1Text.IsEnabled);
            Assert.True(row0Check.IsEnabled);
            Assert.False(row1Check.IsEnabled);
            Assert.True(row0Template.IsEnabled);
            Assert.False(row1Template.IsEnabled);

            // Flip dynamically on row 1.
            items[1].CanEditMarker = true;
            items[1].CanToggleQc = true;

            Assert.True(row1Text.IsEnabled);
            Assert.True(row1Check.IsEnabled);
            Assert.True(row1Template.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact(Timeout = 10000)]
    public void IsEnabledSelector_And_IsEnabledBinding_Combine_With_Logical_And()
    {
        var items = new ObservableCollection<AssayRow>
        {
            new("Sample", "CD4", true, canEditMarker: true, canToggleQc: true),
        };

        var source = new FlatTreeDataGridSource<AssayRow>(items)
        {
            Columns =
            {
                new TextColumn<AssayRow, string>(
                    "Marker",
                    x => x.Marker,
                    (x, v) => x.Marker = v ?? string.Empty,
                    new GridLength(140),
                    new TextColumnOptions<AssayRow>
                    {
                        IsEnabledSelector = x => x.CanEditMarker,
                        IsEnabledBinding = new Binding(nameof(AssayRow.CanToggleQc)),
                    }),
            },
        };

        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            Source = source,
        };
        var window = CreateWindow(grid);
        try
        {
            window.UpdateLayout();
            var cell = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 0));
            Assert.True(cell.IsEnabled);

            items[0].CanToggleQc = false;
            Assert.False(cell.IsEnabled);

            items[0].CanToggleQc = true;
            Assert.True(cell.IsEnabled);

            items[0].CanEditMarker = false;
            Assert.False(cell.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact(Timeout = 10000)]
    public void CoreModel_IsEnabledSelector_Disables_Cells_Via_Presentation()
    {
        var items = new ObservableCollection<AssayRow>
        {
            new("Sample", "CD4", true, canEditMarker: true, canToggleQc: true),
            new("Control", "N/A", false, canEditMarker: false, canToggleQc: false),
        };

        using var model = new Core.FlatTreeDataGridSource<AssayRow>(items)
        {
            Columns =
            {
                new Core.Models.TextColumn<AssayRow, string>(
                    "Marker",
                    x => x.Marker,
                    (x, v) => x.Marker = v ?? string.Empty,
                    options: new Core.Models.ColumnOptions<AssayRow>
                    {
                        IsEnabledSelector = x => x.CanEditMarker,
                    }),
                new Core.Models.CheckBoxColumn<AssayRow>(
                    "QC",
                    x => x.QcPassed,
                    (x, v) => x.QcPassed = v,
                    options: new Core.Models.ColumnOptions<AssayRow>
                    {
                        IsEnabledSelector = x => x.CanToggleQc,
                    }),
            },
        };

        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            Model = model,
        };
        var window = CreateWindow(grid);
        try
        {
            window.UpdateLayout();

            var row0Marker = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 0));
            var row1Marker = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 1));
            var row0Qc = Assert.IsType<TreeDataGridCheckBoxCell>(grid.TryGetCell(1, 0));
            var row1Qc = Assert.IsType<TreeDataGridCheckBoxCell>(grid.TryGetCell(1, 1));

            Assert.True(row0Marker.IsEnabled);
            Assert.False(row1Marker.IsEnabled);
            Assert.True(row0Qc.IsEnabled);
            Assert.False(row1Qc.IsEnabled);

            items[1].CanEditMarker = true;
            Assert.True(row1Marker.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact(Timeout = 10000)]
    public void ExpanderColumn_Disables_Inner_Cell_While_Keeping_Expander_Chevron_Enabled()
    {
        var items = new ObservableCollection<AssayRow>
        {
            new("Control Parent", "N/A", false, canEditMarker: false, canToggleQc: false)
            {
                Children =
                {
                    new AssayRow("Child Sample", "CD4", true, canEditMarker: true, canToggleQc: true),
                },
            },
        };

        var source = new HierarchicalTreeDataGridSource<AssayRow>(items)
        {
            Columns =
            {
                new HierarchicalExpanderColumn<AssayRow>(
                    new TextColumn<AssayRow, string>(
                        "Marker",
                        x => x.Marker,
                        (x, v) => x.Marker = v ?? string.Empty,
                        new GridLength(160),
                        new TextColumnOptions<AssayRow>
                        {
                            IsEnabledSelector = x => x.CanEditMarker,
                        }),
                    x => x.Children),
            },
        };

        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            Source = source,
        };
        var window = CreateWindow(grid);
        try
        {
            window.UpdateLayout();

            var expanderCell = Assert.IsType<TreeDataGridExpanderCell>(grid.TryGetCell(0, 0));
            var chevron = Assert.Single(expanderCell.GetVisualDescendants().OfType<ToggleButton>());
            var innerTextCell = Assert.Single(expanderCell.GetVisualDescendants().OfType<TreeDataGridTextCell>());

            // Outer expander and chevron stay enabled so the user can expand/collapse the node,
            // while the inner text cell is disabled.
            Assert.True(expanderCell.IsEnabled);
            Assert.True(chevron.IsEffectivelyEnabled);
            Assert.False(innerTextCell.IsEnabled);

            source.Expand(new IndexPath(0));
            window.UpdateLayout();

            var childExpanderCell = Assert.IsType<TreeDataGridExpanderCell>(grid.TryGetCell(0, 1));
            var childInnerTextCell = Assert.Single(childExpanderCell.GetVisualDescendants().OfType<TreeDataGridTextCell>());
            Assert.True(childInnerTextCell.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact(Timeout = 10000)]
    public void Recycled_Cells_Restore_IsEnabled_And_Unsubscribe_From_Previous_RowModel()
    {
        // First 20 rows are disabled; rows 20..59 are enabled.
        var items = new ObservableCollection<AssayRow>(
            Enumerable.Range(0, 60).Select(i => new AssayRow(
                i < 20 ? "Control" : "Sample",
                $"M-{i}",
                true,
                canEditMarker: i >= 20,
                canToggleQc: i >= 20)));

        var source = new FlatTreeDataGridSource<AssayRow>(items)
        {
            Columns =
            {
                new TextColumn<AssayRow, string>(
                    "Marker",
                    x => x.Marker,
                    (x, v) => x.Marker = v ?? string.Empty,
                    new GridLength(140),
                    new TextColumnOptions<AssayRow>
                    {
                        IsEnabledSelector = x => x.CanEditMarker,
                        IsEnabledBinding = new Binding(nameof(AssayRow.CanToggleQc)),
                    }),
            },
        };

        var grid = new TreeDataGridControl
        {
            Template = TestTemplates.TreeDataGridTemplate(24),
            Source = source,
        };
        var window = CreateWindow(grid, new Size(320, 144));
        try
        {
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            var initialCell = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 0));
            Assert.False(initialCell.IsEnabled);
            Assert.True(items[0].PropertyChangedSubscriberCount > 0);

            // Scroll far down so row 0's cell is recycled onto an enabled row (row 45).
            grid.ScrollIntoView(45);
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            var scrolledCell = Assert.IsType<TreeDataGridTextCell>(grid.TryGetCell(0, 45));
            Assert.True(scrolledCell.IsEnabled);
            Assert.DoesNotContain(":disabled", scrolledCell.Classes);

            // Row 0 is off-screen and must no longer retain PropertyChanged listeners from the recycled cell.
            Assert.Equal(0, items[0].PropertyChangedSubscriberCount);
        }
        finally
        {
            window.Close();
        }
    }

    private static TestWindow CreateWindow(TreeDataGridControl grid, Size? size = null)
    {
        return new TestWindow(grid, size ?? new Size(460, 220))
        {
            Styles =
            {
                TestTemplates.TreeDataGridExpanderCellStyle,
                TestTemplates.TreeDataGridTemplateCellStyle,
                TestTemplates.TreeDataGridRowStyle,
                new Style(x => x.OfType<TreeDataGridRow>())
                {
                    Setters = { new Setter(Layoutable.HeightProperty, 24.0) },
                },
            },
        };
    }

    private sealed class ThemeScope : IDisposable
    {
        private readonly IStyle _fluent;
        private readonly IStyle _gridStyles;

        private ThemeScope(IStyle fluent, IStyle gridStyles)
        {
            _fluent = fluent;
            _gridStyles = gridStyles;
        }

        public static ThemeScope Create()
        {
            var styles = Application.Current!.Styles;
            var fluent = new FluentTheme();
            var gridStyles = Assert.IsType<Styles>(AvaloniaXamlLoader.Load(
                new Uri("avares://TreeDataGrid.A/Themes/Fluent.axaml")));
            styles.Add(fluent);
            styles.Add(gridStyles);
            return new ThemeScope(fluent, gridStyles);
        }

        public void Dispose()
        {
            var styles = Application.Current!.Styles;
            styles.Remove(_gridStyles);
            styles.Remove(_fluent);
        }
    }

    private sealed class AssayRow : INotifyPropertyChanged
    {
        private string _marker;
        private bool _qcPassed;
        private bool _canEditMarker;
        private bool _canToggleQc;
        private PropertyChangedEventHandler? _propertyChanged;

        public AssayRow(string rowType, string marker, bool qcPassed, bool canEditMarker, bool canToggleQc)
        {
            RowType = rowType;
            _marker = marker;
            _qcPassed = qcPassed;
            _canEditMarker = canEditMarker;
            _canToggleQc = canToggleQc;
        }

        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _propertyChanged += value;
            remove => _propertyChanged -= value;
        }

        public int PropertyChangedSubscriberCount => _propertyChanged?.GetInvocationList().Length ?? 0;
        public string RowType { get; }
        public ObservableCollection<AssayRow> Children { get; } = new();

        public string Marker
        {
            get => _marker;
            set
            {
                if (_marker != value)
                {
                    _marker = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool QcPassed
        {
            get => _qcPassed;
            set
            {
                if (_qcPassed != value)
                {
                    _qcPassed = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool CanEditMarker
        {
            get => _canEditMarker;
            set
            {
                if (_canEditMarker != value)
                {
                    _canEditMarker = value;
                    RaisePropertyChanged();
                }
            }
        }

        public bool CanToggleQc
        {
            get => _canToggleQc;
            set
            {
                if (_canToggleQc != value)
                {
                    _canToggleQc = value;
                    RaisePropertyChanged();
                }
            }
        }

        private void RaisePropertyChanged([CallerMemberName] string? propertyName = null)
            => _propertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
