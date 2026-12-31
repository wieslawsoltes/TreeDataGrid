# Framework-neutral models

`TreeDataGrid.Abstractions` is the primary model API. It uses the `TreeDataGrid.Abstractions` namespace and has zero UI framework dependencies (no Uno Platform, WinUI, or Avalonia® references).

Both `TreeDataGrid.Uno` / `TreeDataGrid.WinUI` (`TreeDataGrid.Controls.Uno`) and `TreeDataGrid.A` (`TreeDataGrid.Controls.A`) consume Core rows directly. Each view owns its column layout, cell bindings, and input handling. Core models are not converted into legacy sources, rows, columns, or selection models.

Views should reference `TreeDataGrid.Uno` (Uno Platform), `TreeDataGrid.WinUI` (WinUI 3), or `TreeDataGrid.A` (Avalonia® 12.2+). Existing applications can continue to bind `Source`; the presentation connects those sources to the same renderer. See [Package and assembly identity](package-identity.md).

## ViewModel

Reference only `TreeDataGrid.Abstractions`:

```csharp
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;

public FlatTreeDataGridSource<Person> People { get; } = new(people)
{
    Columns =
    {
        new TextColumn<Person, string>("Name", x => x.Name, (x, value) => x.Name = value),
        new CheckBoxColumn<Person>("Enabled", x => x.Enabled, (x, value) => x.Enabled = value),
    }
};
```

Flat and hierarchical sources own items, sorting, row index paths, selection and expansion. Columns contain visibility, order, requested sizes, presentation keys, comparisons, `SortMemberPath`, `AllowTriStateSorting`, `AutomationId`, and accessors. Both sources expose:

- `SortBy(IReadOnlyList<SortDescription>)` for multi-column primary/secondary sorting and `ClearSort()` to restore natural source order
- `SortMemberPath` cached property-path comparison (including nested dotted paths like `"Category.Name"`) and shared-path `SortDirection` synchronization across sibling columns
- `FindModelIndex(object?)` for model lookup across flat and hierarchical sources (including collapsed descendants), and `IRows.FindRowIndex(object?)` for lookup among currently displayed rows
- `PreserveSelectionOnSourceReset` on `TreeSelectionModelBase<T>` so surviving selected items stay selected across `CollectionChangedAction.Reset` / filter updates

VirtualGrid retains its existing grouping, sorting and keyed selection engine and supplies its projected rows to a Core flat source with TreeDataGrid selection disabled.

`ValueColumn<TModel, TValue>.FromDelegate` accepts an existing accessor without building or compiling an expression. Its default view binding observes `INotifyPropertyChanged` on the row model; expression-based columns also support observation through nested property paths. Generated consumers such as VirtualGrid can retain their compiled delegates.

`HierarchicalExpanderColumn` accepts child, optional has-children and read/write expansion selectors. Bound expansion observes nested property paths, reconnects when intermediate objects change, and releases those subscriptions when rows are removed or the source is disposed. Bound expansion, `Expand`, `Collapse`, recursive expansion and row selection work without any UI runtime (Uno Platform, WinUI, or Avalonia). Core notifications run on the caller's thread. Serialize model updates and marshal changes to the UI thread while a source is displayed.

## View

Reference `TreeDataGrid.Uno` (Uno Platform), `TreeDataGrid.WinUI` (WinUI 3), or `TreeDataGrid.A` (Avalonia®) and bind the Core source directly:

```xml
<TreeDataGrid Model="{Binding People}" />
```

On Uno Platform and WinUI 3, `Source="{Binding People}"` also accepts `TreeDataGrid.Abstractions` sources directly.

No adapter is required. The control creates view state using typed visitors without reflection. Detachment suspends model subscriptions and preserves view-owned columns; reattachment synchronizes changes and resumes input. Replacing the model or presentation options disposes the old view state. It never disposes the model. Use the Core source's `RowSelection` in new consumers.

Named templates are registered in the view via `TreeDataGridPresentationOptions<TModel>`:

```csharp
// Uno Platform / WinUI 3
using TreeDataGrid.Controls.Uno.Presentation;
using UiModels = global::TreeDataGrid.Controls.Uno.Models.TreeDataGrid;

var options = new TreeDataGridPresentationOptions<Person>();
options.Columns["person-card"] = column => new UiModels.TemplateColumn<Person>(
    column.Header, personTemplate);
grid.PresentationOptions = options;
grid.Model = viewModel.People;
```

For Avalonia®, use `TreeDataGrid.Controls.A.Presentation` and `TreeDataGrid.Controls.A.Models.TreeDataGrid` with the identical API.

The model supplies `new TreeDataGrid.Abstractions.Models.TemplateColumn<Person>("Person", "person-card")`. Set view options before assigning a model that needs custom presentations. Built-in text, checkbox and hierarchy columns need no options.

Custom cell presentations implement `ICellColumn<TModel>`, which creates cells directly from Core rows and supplies UI layout behavior. The existing UI text, checkbox and template column classes implement this contract, so their cell implementations are shared. Requested widths, visibility and sorting belong to Core; actual measured widths belong to each view. Multiple views have separate cell/layout objects over the same models.

A custom renderer or overlay can explicitly own `TreeDataGridPresentation.Create(model, options)`. This is view state, not a data source or compatibility adapter. Dispose it after unrealizing its cells. Core row objects and collection-change arguments are preserved by reference, and disposing view state leaves the Core model usable.

## Compatibility

Normal legacy source construction and `Source` binding continue to work. Existing custom `IColumn<TModel>`, `IRow<TModel>` and `IExpanderCell` implementations remain supported on that path. Their neutral row contracts use default interface implementations without allocating row wrappers.

Low-level renderer customizations should use `ITreeDataGridRows` and `TreeDataGrid.Abstractions.Models.IRow`: the control and row presenters now render this common row contract. `IExpanderCellPresentation` is the corresponding native expander-cell contract. Legacy interfaces remain available. For drag data, old sources continue to use `DragInfo.Source`; Core sources use `DragInfo.Model`.

Core also provides `TreeDataGridCellSelectionModel<TModel>`. Assign it to `source.Selection`
and set `SingleSelect = false` for rectangular cell or whole-column ranges:

```csharp
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Selection;

var selection = new TreeDataGridCellSelectionModel<Person>(people) { SingleSelect = false };
people.Selection = selection;
selection.SetSelectedRange(new CellIndex(1, people.Rows.RowIndexToModelIndex(0)), 1, people.Rows.Count);
```

`CellIndex.ColumnIndex` refers to source columns, including hidden columns. `RowIndex` is
a model index path; range lengths follow displayed row order, including sorting and expanded
children. The native presentation maps visible columns for mouse and keyboard input and
suspends its selection subscription on detach. Cell selection does not enable row dragging.
Dispose an explicitly owned cell selection model when it is no longer needed.

Custom presentations can derive from `TreeDataGrid.Controls.A.Presentation.CellColumnBase<TModel>`
and override only `CreateCell(TreeDataGrid.Abstractions.Models.IRow<TModel>)`. Its `CellColumnOptions`
contain view sizing, with no legacy row or sorting contract. The base preserves pixel, auto
and star layout and implements the public `IColumnMeasurementOptions` hint. Independent
`ICellColumn<TModel>` implementations can also implement that hint; return `false` only
when the known actual width is sufficient for initial measurement. Auto-sized content or
auto min/max constraints require natural-width measurement.

## Complete Core sample

`samples/TreeDataGridCoreDemo` mirrors the full demo catalog while using `TreeDataGrid.Model` and Core sources/columns exclusively, including a **Multi-Sort & Features** tab exercising `SortMemberPath`, `SortBy(IReadOnlyList<SortDescription>)`, `ClearSort()`, `PreserveSelectionOnSourceReset`, `FindModelIndex`, `ScrollIntoView`, `AreAlternatingRowsEnabled`, `GridLinesVisibility`, and `ColumnFittingMode`. It source-links the legacy demo's common country, file-system, Wikipedia, and drag/drop models, keeping Avalonia templates in `TreeDataGridPresentationOptions`. Its headless test verifies all nine grids avoid the legacy `Source` path and captures Countries and nested People renderings.

## Validation

`build/FrameworkNeutral.targets` rejects UI framework references in `TreeDataGrid.Abstractions`. `build/check-neutral-dependencies.py` checks package graphs and exercises the negative reference guard against a real UI DLL. Tests cover Core rendering/editing, direct row identity, notifications, templates, selection, expansion, accessibility, multiple views, and disposal across Uno Platform, WinUI 3, and Avalonia®.

```sh
dotnet test tests/TreeDataGrid.Abstractions.Tests -c Release
dotnet test tests/TreeDataGrid.Uno.Tests -c Release -p:TreeDataGridUnoTargetFrameworks=net10.0
dotnet test tests/TreeDataGrid.A.Tests -c Release
python3 build/check-neutral-dependencies.py
```

`VirtualizationBenchmarks.NeutralSource` compares legacy and native Core rendering with the same workloads. `NeutralSourceBenchmarks` covers source/presentation creation, sorting and expansion. Historical split measurements remain in `benchmarks/MVVM_SPLIT_RESULTS.md`; the native API correction is measured separately.

Compiled expression delegates are weakly cached in the UI assembly. Mutable binding settings, link arrays, layout, and cell subscriptions remain separate for each view. Detach/reattach preserves view-owned column state while removing Core event subscriptions, so the source does not retain a detached control.

Review fixes also ensure hierarchical presentations dispose their owned custom inner columns, including when replacing a presentation key or disposing a hidden column. Regression coverage is in `ExpansionBindingTests` and `CorePresentationRegressionTests`.

Simple root expansion selectors retain direct model subscriptions; only nested selectors allocate a path subscription. Unbound hierarchy rows do not allocate a callback for expansion observation.

On Avalonia 12, an explicitly set `SelectionMode` creates and configures `TreeDataGrid.Abstractions` row or cell selection directly (`TreeDataGridRowSelectionModel<TModel>` or `TreeDataGridCellSelectionModel<TModel>`), and `TreeDataGrid.SelectionChanged` forwards both row and cell selection deltas. Declarative `ItemsSource`/`ColumnDefinitions` and legacy selection models remain supported through `Source`.
