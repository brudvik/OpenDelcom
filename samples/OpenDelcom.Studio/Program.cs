using Avalonia;

namespace OpenDelcom.Studio;

/// <summary>Application entry point.</summary>
internal static class Program
{
    /// <summary>Starts the desktop application.</summary>
    /// <param name="args">Command-line arguments.</param>
    /// <remarks>
    /// Do not use Avalonia or any SynchronizationContext-dependent code before <c>StartWithClassicDesktopLifetime</c>:
    /// the framework is not initialized yet.
    /// </remarks>
    [STAThread]
    public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>Configures Avalonia. Also used by the visual designer.</summary>
    /// <returns>The app builder.</returns>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
