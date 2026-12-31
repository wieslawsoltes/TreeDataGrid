using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace TreeDataGridUnoBenchmarks;

/// <summary>
/// Fast deterministic in-process runner covering every ported benchmark suite on the live Uno Skia host.
/// Useful for quick before/after profiling and smoke verification of all 9 benchmark classes.
/// </summary>
internal static class QuickBenchmarkRunner
{
    public static void Run(string? filter)
    {
        var results = new List<(string Suite, string Case, double MedianUsPerOp, double AllocatedBytesPerOp)>();
        bool Matches(string name) => string.IsNullOrEmpty(filter) || name.Contains(filter, StringComparison.OrdinalIgnoreCase);

        void Measure(string suite, string name, int opsPerInvoke, Action action, Action? iterSetup = null, Action? iterCleanup = null, int warmup = 2, int iterations = 5)
        {
            if (!Matches($"{suite}.{name}"))
                return;

            var times = new List<double>(iterations);
            var allocs = new List<double>(iterations);
            for (var i = -warmup; i < iterations; ++i)
            {
                iterSetup?.Invoke();
                try
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    var beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
                    var start = Stopwatch.GetTimestamp();
                    action();
                    var elapsedUs = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
                    var deltaAlloc = GC.GetAllocatedBytesForCurrentThread() - beforeAlloc;
                    if (i >= 0)
                    {
                        times.Add(elapsedUs / opsPerInvoke);
                        allocs.Add(deltaAlloc / (double)opsPerInvoke);
                    }
                }
                finally
                {
                    iterCleanup?.Invoke();
                }
            }

            times.Sort();
            allocs.Sort();
            var medianUs = times[times.Count / 2];
            var medianBytes = allocs[allocs.Count / 2];
            results.Add((suite, name, medianUs, medianBytes));
            Console.WriteLine($"  {suite,-32} {name,-42} {medianUs,10:F3} us/op  {medianBytes,10:F1} B/op");
        }

        Console.WriteLine("Running Uno TreeDataGrid quick benchmark suite...");

        // 1. ColumnGeometryBenchmarks
        foreach (var cols in new[] { 20, 200, 1000 })
        {
            var b = new ColumnGeometryBenchmarks { ColumnCount = cols };
            b.Setup();
            Measure("ColumnGeometry", $"LocateViewport(cols={cols})", 1024, () => _ = b.LocateViewport());
        }

        // 2. ColumnLayoutBenchmarks
        foreach (var cols in new[] { 20, 200, 1000 })
        {
            var b = new ColumnLayoutBenchmarks { ColumnCount = cols };
            Measure("ColumnLayout", $"CommitUnchangedWidths(cols={cols})", 100_000, b.CommitUnchangedWidths, b.Setup);
        }

        // 3. ColumnWidthBatchBenchmarks
        foreach (var layout in new[] { ColumnWidthBatchBenchmarks.ColumnLayout.Auto, ColumnWidthBatchBenchmarks.ColumnLayout.Mixed })
        {
            var b = new ColumnWidthBatchBenchmarks { Layout = layout, RowCount = 40 };
            Measure("ColumnWidthBatch", $"Incremental({layout},40)", 1, () => _ = b.IncrementalWidthCommits());
            Measure("ColumnWidthBatch", $"Batched({layout},40)", 1, () => _ = b.BatchedWidthCommit());
        }

        // 4. ElementFactoryBenchmarks
        foreach (var pool in new[] { 10, 100, 1000 })
        {
            var b = new ElementFactoryBenchmarks { PoolSize = pool };
            Measure("ElementFactory", $"SameParentReuse(pool={pool})", 100_000, b.SameParentReuse, b.Setup);
        }

        // 5. NeutralSourceBenchmarks
        foreach (var neutral in new[] { false, true })
        {
            var b = new NeutralSourceBenchmarks { NeutralSource = neutral };
            b.Setup();
            try
            {
                Measure("NeutralSource", $"CreateSourceAndPresentation({neutral})", 1, () => _ = b.CreateSourceAndPresentation());
                Measure("NeutralSource", $"SortThousandRows({neutral})", 1, () => _ = b.SortThousandRows());
                Measure("NeutralSource", $"ExpandCollapseThousandRows({neutral})", 1, () => _ = b.ExpandCollapseThousandRows());
            }
            finally { b.Cleanup(); }
        }

        // 6. TemplateCellRecyclingBenchmarks
        {
            var b = new TemplateCellRecyclingBenchmarks();
            b.GlobalSetup();
            try
            {
                Measure("TemplateCellRecycling", "SameTemplateProvider", 1_000, () => _ = b.SameTemplateProvider());
                Measure("TemplateCellRecycling", "AlternatingTemplateProviders", 1_000, () => _ = b.AlternatingTemplateProviders());
            }
            finally { b.GlobalCleanup(); }
        }

        // 7. FirstLayoutBenchmarks
        foreach (var layout in new[] { FirstLayoutBenchmarks.ColumnLayout.Fixed, FirstLayoutBenchmarks.ColumnLayout.Auto, FirstLayoutBenchmarks.ColumnLayout.Star, FirstLayoutBenchmarks.ColumnLayout.Mixed })
        {
            var b = new FirstLayoutBenchmarks { Layout = layout, CacheLength = 0.0 };
            Measure("FirstLayout", $"ResolvedWidth({layout},cache=0)", 8, () => _ = b.ResolvedWidthConstraint(), b.IterationSetup, b.IterationCleanup, warmup: 1, iterations: 3);
        }

        // 8. HighDensityScrollingBenchmarks
        {
            var b = new HighDensityScrollingBenchmarks();
            b.GlobalSetup();
            try
            {
                Measure("HighDensityScrolling", "Scroll_5000_Mixed_Rows", 40, () => _ = b.Scroll_5000_Mixed_Rows(), warmup: 1, iterations: 3);
            }
            finally { b.GlobalCleanup(); }
        }

        // 9. VirtualizationBenchmarks
        {
            var b = new VirtualizationBenchmarks { NeutralSource = true };
            b.GlobalSetup();
            try
            {
                Measure("Virtualization", "CreateAndLayoutGrid", 1, () => _ = b.CreateAndLayoutGrid(), warmup: 1, iterations: 3);
                Measure("Virtualization", "VerticalSmallScrolls", VirtualizationBenchmarks.VerticalScrollOperations, () => _ = b.VerticalSmallScrolls(), b.SetupVerticalSmallScrolls, b.CleanupVerticalSmallScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "VerticalUnbatchedSmallScrolls", VirtualizationBenchmarks.VerticalScrollOperations, () => _ = b.VerticalUnbatchedSmallScrolls(), b.SetupVerticalUnbatchedSmallScrolls, b.CleanupVerticalUnbatchedSmallScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "ForcedStationaryVerticalLayouts", VirtualizationBenchmarks.StationaryLayoutOperations, () => _ = b.ForcedStationaryVerticalLayouts(), b.SetupForcedStationaryVerticalLayouts, b.CleanupForcedStationaryVerticalLayouts, warmup: 1, iterations: 3);
                Measure("Virtualization", "VerticalRowScrolls", VirtualizationBenchmarks.VerticalRowScrollOperations, () => _ = b.VerticalRowScrolls(), b.SetupVerticalRowScrolls, b.CleanupVerticalRowScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "VerticalBufferedSmallScrolls", VirtualizationBenchmarks.VerticalScrollOperations, () => _ = b.VerticalBufferedSmallScrolls(), b.SetupVerticalBufferedSmallScrolls, b.CleanupVerticalBufferedSmallScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "VerticalJitterScrolls", VirtualizationBenchmarks.VerticalRowScrollOperations, () => _ = b.VerticalJitterScrolls(), b.SetupVerticalJitterScrolls, b.CleanupVerticalJitterScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "VerticalBufferedJitterScrolls", VirtualizationBenchmarks.VerticalRowScrollOperations, () => _ = b.VerticalBufferedJitterScrolls(), b.SetupVerticalBufferedJitterScrolls, b.CleanupVerticalBufferedJitterScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "HorizontalSmallScrolls", VirtualizationBenchmarks.HorizontalScrollOperations, () => _ = b.HorizontalSmallScrolls(), b.SetupHorizontalSmallScrolls, b.CleanupHorizontalSmallScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "HorizontalUnbatchedSmallScrolls", VirtualizationBenchmarks.HorizontalScrollOperations, () => _ = b.HorizontalUnbatchedSmallScrolls(), b.SetupHorizontalUnbatchedSmallScrolls, b.CleanupHorizontalUnbatchedSmallScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "HorizontalColumnScrolls", VirtualizationBenchmarks.HorizontalColumnOperations, () => _ = b.HorizontalColumnScrolls(), b.SetupHorizontalColumnScrolls, b.CleanupHorizontalColumnScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "HorizontalFarColumnScrolls", VirtualizationBenchmarks.HorizontalColumnOperations, () => _ = b.HorizontalFarColumnScrolls(), b.SetupHorizontalFarColumnScrolls, b.CleanupHorizontalFarColumnScrolls, warmup: 1, iterations: 3);
                Measure("Virtualization", "CollectionInsertRemoveBurst", VirtualizationBenchmarks.CollectionEditOperations, () => _ = b.CollectionInsertRemoveBurst(), b.SetupCollectionInsertRemoveBurst, b.CleanupCollectionInsertRemoveBurst, warmup: 1, iterations: 3);
                Measure("Virtualization", "CollectionMoveBurst", VirtualizationBenchmarks.CollectionMoveOperations, () => _ = b.CollectionMoveBurst(), b.SetupCollectionMoveBurst, b.CleanupCollectionMoveBurst, warmup: 1, iterations: 3);
                Measure("Virtualization", "DetachReattach", VirtualizationBenchmarks.DetachReattachOperations, () => _ = b.DetachReattach(), b.SetupDetachReattach, b.CleanupDetachReattach, warmup: 1, iterations: 3);
            }
            finally { b.GlobalCleanup(); }
        }

        Console.WriteLine($"UNO_BENCHMARKS_QUICK_COMPLETED: cases={results.Count}");
    }
}
