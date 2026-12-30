using TreeDataGrid.A.Tests;
using Avalonia.Headless;
using Avalonia.Markup.Xaml;
using Avalonia;
using Avalonia.Controls;
using TreeDataGrid.Controls.A;

[assembly: AvaloniaTestApplication(typeof(TestApplication))]

namespace TreeDataGrid.A.Tests
{
    public class TestApplication : Application
    {
        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApplication>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true });
    }
}
