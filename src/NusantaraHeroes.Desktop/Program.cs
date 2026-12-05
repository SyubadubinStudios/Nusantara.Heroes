using Avalonia;

namespace NusantaraHeroes.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], "--capture-screenshots", StringComparison.OrdinalIgnoreCase))
            {
                App.ScreenshotOutputDir = args[i + 1];
            }
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
