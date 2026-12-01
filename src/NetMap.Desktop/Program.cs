using System.Runtime.Versioning;
using Avalonia;
using Microsoft.Extensions.DependencyInjection;
using NetMap.Core.Platform;
using NetMap.Desktop.Platform;
using NetMap.Services;

namespace NetMap.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppHost.RegisterPlatform = RegisterPlatformServices;
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        AppHost.Shutdown();
    }

    /// <summary>Windows'ta yerel API'ler; diğer masaüstlerinde genel uygulamalar kullanılır.</summary>
    private static void RegisterPlatformServices(IServiceCollection services)
    {
        if (OperatingSystem.IsWindows()) RegisterWindows(services);
    }

    [SupportedOSPlatform("windows")]
    private static void RegisterWindows(IServiceCollection services)
    {
        var wlan = new WindowsWlanProvider();
        services.AddSingleton(wlan);
        services.AddSingleton<INetworkInfoProvider>(_ => new ManagedNetworkInfoProvider(wlan));
        services.AddSingleton<INeighborTableProvider, WindowsArpTableProvider>();
        services.AddSingleton<IActiveAddressResolver, WindowsSendArpResolver>();
        services.AddSingleton<IPermissionService>(_ => new WindowsLocationPermissionService(wlan));
        services.AddSingleton<IPlatformCapabilities, WindowsCapabilities>();
    }

    // Avalonia yapılandırması (tasarımcı tarafından da kullanılır)
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
