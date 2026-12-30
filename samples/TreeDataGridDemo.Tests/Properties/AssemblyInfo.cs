using Xunit;

// Prevent concurrent mutations of the static Avalonia WeakEventHandlerManager in test runs.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
