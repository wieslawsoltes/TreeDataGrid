---
title: "Diagnostics and Testing"
---

# Diagnostics and Testing

This article covers practical workflows for validating TreeDataGrid behavior in development and CI.

## Run the Sample Apps

**Uno Platform** (11-tab showcase + Activity Monitor):

```bash
TreeDataGridUnoSampleTargetFrameworks=net10.0-desktop \
  dotnet run --project samples/TreeDataGridUnoSample/TreeDataGridUnoSample.csproj -c Release -f net10.0-desktop

TreeDataGridUnoSampleTargetFrameworks=net10.0-desktop \
  dotnet run --project samples/TreeDataGridUnoActivityMonitor/TreeDataGridUnoActivityMonitor.csproj -c Release -f net10.0-desktop
```

**WinUI 3** (Windows):

```powershell
./build/validate-winui.ps1
```

**Avalonia®**:

```bash
dotnet run --project samples/TreeDataGridDemo/TreeDataGridDemo.csproj
dotnet run --project samples/TreeDataGridCoreDemo/TreeDataGridCoreDemo.csproj
```

Use sample scenarios to validate:

- sorting, resizing, and editing interactions
- row and cell selection behavior
- expansion/collapse in hierarchical mode
- row drag/drop scenarios

## Build, Test, and Docs

**Uno Platform & Shared Core:**

```bash
TreeDataGridUnoSampleTargetFrameworks=net10.0-desktop \
  dotnet build solutions/TreeDataGrid.Uno.slnx -c Release
dotnet test tests/TreeDataGrid.Abstractions.Tests/TreeDataGrid.Abstractions.Tests.csproj -c Release
dotnet test tests/TreeDataGrid.Uno.Tests/TreeDataGrid.Uno.Tests.csproj -c Release -p:TreeDataGridUnoTargetFrameworks=net10.0
dotnet test samples/TreeDataGridUnoSample.Tests/TreeDataGridUnoSample.Tests.csproj -c Release
dotnet test tests/TreeDataGrid.Parity.Tests/TreeDataGrid.Parity.Tests.csproj -c Release -p:TreeDataGridUnoTargetFrameworks=net10.0
python3 build/run-uno-native-suites.py --local --jobs 3
```

**Avalonia®, Shared Core, and Docs:**

```bash
dotnet restore TreeDataGrid.slnx
dotnet build TreeDataGrid.slnx -c Release --no-restore
dotnet test tests/TreeDataGrid.A.Tests/TreeDataGrid.A.Tests.csproj -c Release
python3 build/check-neutral-dependencies.py
./check-docs.sh
```

## Package Validation

```bash
# Uno Platform & Shared Core
dotnet pack src/TreeDataGrid.Abstractions/TreeDataGrid.Abstractions.csproj -c Release -o artifacts/uno-pack
dotnet pack src/TreeDataGrid.Uno/TreeDataGrid.Uno.csproj -c Release -o artifacts/uno-pack
python3 build/verify-uno-package.py artifacts/uno-pack 1.0.0 --without-windows

# Avalonia & Shared Core
dotnet pack TreeDataGrid.slnx -c Release -o artifacts/packages
python3 build/verify-package-layout.py artifacts/packages
```

Before publishing, verify:

- package contains expected assemblies and themes
- no public API regressions
- docs site builds without warnings

## Instrumenting Runtime Events

Use lifecycle events to inspect realization/edit paths:

```csharp
grid.CellPrepared += (_, e) => Console.WriteLine($"CellPrepared C={e.ColumnIndex}, R={e.RowIndex}");
grid.CellClearing += (_, e) => Console.WriteLine($"CellClearing C={e.ColumnIndex}, R={e.RowIndex}");
grid.RowPrepared += (_, e) => Console.WriteLine($"RowPrepared R={e.RowIndex}");
grid.RowClearing += (_, e) => Console.WriteLine($"RowClearing R={e.RowIndex}");
```

This helps detect over-realization, incorrect reuse, and unexpected re-entry.

## Regression Areas to Test

- source replacement (`Source` swap, `Items` replacement)
- sort then selection consistency
- expand/collapse with selection preservation
- drag/drop with sorted and unsorted constraints
- virtualization correctness at high row counts

## Troubleshooting

- flaky selection tests
Cause: asserting visuals instead of model indexes; prefer model-level assertions first.

- drag/drop tests fail only in sorted mode
Cause: sorted sources intentionally block automatic drag/drop move paths.

- docs CI failures
Cause: unresolved links or xrefs after API/article refactor.

## API Coverage Checklist

- <xref:TreeDataGrid.Controls.Uno.TreeDataGrid>
- <xref:TreeDataGrid.Controls.A.TreeDataGrid>
- <xref:TreeDataGrid.Controls.A.TreeDataGridCellEventArgs>
- <xref:TreeDataGrid.Controls.A.TreeDataGridRowEventArgs>

## Related

- [Events and User Interaction](../guides/events-and-user-interaction.md)
- [Drag and Drop Rows](../guides/drag-and-drop-rows.md)
- [Validation Snippets](../guides/validation-snippets.md)
- [Troubleshooting Guide](../guides/troubleshooting.md)
- [Performance, Virtualization, and Realization](performance-virtualization-and-realization.md)
- [API Coverage Index](../reference/api-coverage-index.md)
