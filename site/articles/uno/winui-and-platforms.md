---
title: "WinUI 3, Targets & Validation"
---

# WinUI 3, Targets & Validation

`TreeDataGrid.Uno` and `TreeDataGrid.WinUI` share a single source tree and validation suite across Uno Skia Desktop, Uno Skia WebAssembly, Windows App SDK, and standalone WinUI 3.

## Standalone WinUI 3 (`TreeDataGrid.WinUI`)

`src/TreeDataGrid.WinUI/TreeDataGrid.WinUI.csproj` links `src/TreeDataGrid.Uno/**/*.cs`, `Themes/Generic.xaml`, `Windows/XamlMetadata.xaml`, and the `buildTransitive` unprefixed-XAML targets directly under `Microsoft.NET.Sdk` + `Microsoft.WindowsAppSDK` with no dependency on `Uno.Sdk`.

Linked WinUI 3 projects in `solutions/TreeDataGrid.WinUI.slnx`:

- `src/TreeDataGrid.WinUI` — WinUI 3 control library (`TreeDataGrid.WinUI.dll`, `TreeDataGrid.Controls.Uno` namespace)
- `samples/TreeDataGridWinUISample` — linked 11-tab showcase sample
- `samples/TreeDataGridWinUIActivityMonitor` — linked Activity Monitor sample
- `tests/TreeDataGrid.WinUI.Tests` — WinUI UI-thread xUnit host
- `samples/TreeDataGridWinUISample.Tests` — sample ViewModel tests

To build and validate everything on Windows (Visual Studio MSBuild with MSIX packaging tools):

```powershell
./build/validate-winui.ps1
```

See `docs/winui-port-status.md` for WinUI/Uno runtime differences and how each is handled.

## Sample Applications

- **`samples/TreeDataGridUnoSample`**: 11-tab showcase matching `TreeDataGridDemo` (**Declarative Showcase**, **Disabled Cells**, **Template Column Reuse**, **People**, **Countries**, **Find Displayed Row**, **BringIntoView**, **Files**, **Wikipedia**, **Drag/Drop**, and **Custom Cell Rendering** with `SkiaTextCell`).
  - Set `TDG_START_TAB=<0-10>` to open a specific tab on launch.
  - Set `TDG_TOUR=1` to run the automated interactive tour.
- **`samples/TreeDataGridUnoActivityMonitor`**: multi-section system monitor exercising live refreshes, sorting, and virtualization.

Run locally on Skia Desktop (macOS / Linux / Windows):

```bash
TreeDataGridUnoSampleTargetFrameworks=net10.0-desktop \
  dotnet run --project samples/TreeDataGridUnoSample/TreeDataGridUnoSample.csproj -c Release -f net10.0-desktop
```

## Validation & Benchmarks

### Unit, Parity, Trimming, and Native Suites

```bash
# Shared Core + Uno unit tests + sample tests + Avalonia/Uno parity tests
dotnet test tests/TreeDataGrid.Abstractions.Tests/TreeDataGrid.Abstractions.Tests.csproj -c Release
dotnet test tests/TreeDataGrid.Uno.Tests/TreeDataGrid.Uno.Tests.csproj -c Release -p:TreeDataGridUnoTargetFrameworks=net10.0
dotnet test samples/TreeDataGridUnoSample.Tests/TreeDataGridUnoSample.Tests.csproj -c Release
dotnet test tests/TreeDataGrid.Parity.Tests/TreeDataGrid.Parity.Tests.csproj -c Release -p:TreeDataGridUnoTargetFrameworks=net10.0

# All 70 isolated Skia native suites (including end-to-end demo-tabs)
TreeDataGridUnoSampleTargetFrameworks=net10.0-desktop \
  dotnet build samples/TreeDataGridUnoSample/TreeDataGridUnoSample.csproj -c Release -f net10.0-desktop
python3 build/run-uno-native-suites.py --local --jobs 3
```

In CI (`.github/workflows/uno.yml`), every pull request validates:

- Ubuntu, Windows, and macOS build + unit + sample + parity tests
- Linux X11 70 isolated native suites, sequential `--smoke`, Activity Monitor, and NuGet package consumer
- Published trimmed WebAssembly consumers across Chromium, Firefox, and WebKit with real browser-dispatched input at DPR 1 and 2
- Windows App SDK package build/verify/publish and standalone WinUI 3 build, UI-thread unit tests, and 70 native suites
- Trimmed self-contained binding tests (`tests/TreeDataGrid.Uno.TrimTests`) with reflection disabled

### Benchmarks

`benchmarks/TreeDataGrid.Uno.Benchmarks` ports the full BenchmarkDotNet suite (column geometry, layout, width batching, element factory, neutral source, template cell recycling, first layout, high-density scrolling, and virtualization):

```bash
./benchmarks/run-uno-benchmarks.sh
```

Paired Uno vs. Avalonia® layout and scroll benchmarking runs through `build/run-native-parity.py`. See `docs/uno-performance-findings.md` and `docs/uno-port-status.md`.

## Related

- [Uno Platform & WinUI 3 Overview](./)
- [Installation & Setup](installation-and-setup.md)
- [Diagnostics and Testing](../advanced/diagnostics-and-testing.md)
- [Package and Assembly Identity](../reference/package-and-assembly.md)
