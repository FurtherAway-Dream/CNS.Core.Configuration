using Avalonia;
using Avalonia.ReactiveUI;
using System;

namespace CNS.Core.Configuration.Demo;

/// <summary>
/// Demo 应用程序入口
/// </summary>
internal static class Program
{
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    /// <summary>构建 Avalonia 应用</summary>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .UseReactiveUI()
            .LogToTrace();
}
