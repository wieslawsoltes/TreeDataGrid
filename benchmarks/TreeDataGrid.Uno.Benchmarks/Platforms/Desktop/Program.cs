using System;
using Uno.UI.Hosting;

namespace TreeDataGridUnoBenchmarks;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args) => UnoPlatformHostBuilder.Create()
        .App(() => new App(args))
        .UseX11()
        .UseLinuxFrameBuffer()
        .UseMacOS()
        .UseWin32()
        .Build()
        .Run();
}
