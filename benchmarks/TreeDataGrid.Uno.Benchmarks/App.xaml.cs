using System;
using System.Linq;
using System.Threading.Tasks;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;
using Microsoft.UI.Xaml;

namespace TreeDataGridUnoBenchmarks;

public partial class App : Application
{
    private readonly string[] _args;
    private Window? _window;

    public App() : this(Array.Empty<string>())
    {
    }

    public App(string[] args)
    {
        _args = args;
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = UnoBenchmarkHost.Initialize();
        _ = RunAsync(_args);
    }

    private static async Task RunAsync(string[] args)
    {
        var exitCode = 0;
        try
        {
            await UnoBenchmarkHost.WaitReadyAsync();
            UnoBenchmarkHost.UpdateLayout();

            if (args.Length == 1 && args[0] == "--paired-vertical-scroll")
            {
                PairedScrollComparison.Run();
            }
            else if (args.Length >= 1 && args[0] == "--quick")
            {
                var filter = args.Length >= 2 ? args[1] : null;
                QuickBenchmarkRunner.Run(filter);
            }
            else
            {
                var config = ManualConfig.Create(DefaultConfig.Instance)
                    .AddDiagnoser(MemoryDiagnoser.Default)
                    .AddJob(Job.ShortRun
                        .WithToolchain(InProcessEmitToolchain.Instance)
                        .WithWarmupCount(3)
                        .WithIterationCount(6));

                // Strip --inprocess if passed by callers.
                var bdnArgs = args.Where(a => a != "--inprocess").ToArray();
                BenchmarkSwitcher.FromAssembly(typeof(App).Assembly).Run(bdnArgs, config);
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            exitCode = 1;
        }
        finally
        {
            UnoBenchmarkHost.Clear();
        }

        Environment.Exit(exitCode);
    }
}
