# TreeDataGrid virtualization benchmarks

The BenchmarkDotNet suite measures the layout and allocation costs most affected by
TreeDataGrid virtualization:

- small vertical scroll updates;
- forced stationary vertical layouts and one-row scrolls, isolating layout reuse and
  recycling costs from scroll batching;
- buffered small vertical scroll updates and reversing scrolls that remain within the
  cache window;
- small horizontal scroll updates across many columns;
- collection insert/remove and move bursts inside the realized range; and
- repeated visual-tree detach/reattach cycles.

Run the Avalonia suite from the repository root:

```sh
./benchmarks/run-benchmarks.sh \
  --filter '*' --exporters json --artifacts artifacts/benchmarks/current
```

Run the matching Uno Platform suite (`benchmarks/TreeDataGrid.Uno.Benchmarks`, covering all
geometry, column layout, width batching, element factory, neutral source, template cell
recycling, first layout, high-density mixed scrolling, and virtualization scenarios on live
Uno Skia desktop):

```sh
# Full BenchmarkDotNet run (in-process on the Uno UI thread)
./benchmarks/run-uno-benchmarks.sh --filter '*'

# Fast deterministic summary across all benchmark cases
./benchmarks/run-uno-benchmarks.sh --quick

# Paired Core vs Fluent column vertical scroll comparison
./benchmarks/run-uno-benchmarks.sh --paired-vertical-scroll

# Paired Avalonia vs Uno native layout comparison
python3 build/run-native-parity.py --local --pairs 2 --columns 64 --iterations 25 --max-ratio 1.10 --report-only
```

Use the same machine, .NET runtime, build configuration, and benchmark commit when
comparing two TreeDataGrid revisions. Benchmark artifacts are intentionally ignored.

The virtualization benchmarks execute hundreds or thousands of layout operations per
iteration and report normalized per-operation results. This keeps each measured
iteration long enough to avoid drawing conclusions from sub-100 ms layout samples.

The [v11 geometry and recycling results](SCROLL_RECYCLING_RESULTS.md) compare the
native Core baseline, shared column geometry caching, and bounded horizontal
cell-model recycling. They include a far-column scrolling workload, direct geometry
lookups, and an alternating revision runner for checking machine-load drift.
