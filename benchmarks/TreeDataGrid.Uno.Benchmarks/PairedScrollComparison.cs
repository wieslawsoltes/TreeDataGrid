using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;

namespace TreeDataGridUnoBenchmarks;

// Alternate pure Core vs Fluent UI column setup within one warmed Uno process to control drift.
internal static class PairedScrollComparison
{
    public static void Run()
    {
        var benchmark = new VirtualizationBenchmarks();
        var results = new List<object>();
        benchmark.GlobalSetup();
        try
        {
            for (var round = -3; round < 8; ++round)
            for (var order = 0; order < 2; ++order)
            {
                benchmark.NeutralSource = ((round + order) & 1) == 0;
                benchmark.SetupVerticalRowScrolls();
                try
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    var allocation = GC.GetAllocatedBytesForCurrentThread();
                    var timer = Stopwatch.StartNew();
                    var count = benchmark.VerticalRowScrolls();
                    timer.Stop();
                    allocation = GC.GetAllocatedBytesForCurrentThread() - allocation;
                    if (round >= 0)
                    {
                        results.Add(new
                        {
                            Round = round,
                            Native = benchmark.NeutralSource,
                            Microseconds = timer.Elapsed.TotalMicroseconds / VirtualizationBenchmarks.VerticalRowScrollOperations,
                            AllocatedBytes = allocation / (double)VirtualizationBenchmarks.VerticalRowScrollOperations,
                            RealizedRows = count,
                        });
                    }
                }
                finally
                {
                    benchmark.CleanupVerticalRowScrolls();
                }
            }
        }
        finally
        {
            benchmark.GlobalCleanup();
        }
        Console.WriteLine(JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
    }
}
