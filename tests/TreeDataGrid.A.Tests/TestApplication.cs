using Avalonia;
using Avalonia.Headless;
using TreeDataGrid.A.Tests;

[assembly: AvaloniaTestApplication(typeof(TestApplication))]

namespace TreeDataGrid.A.Tests
{
    public class TestApplication : Application
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApplication>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true });
    }
}
