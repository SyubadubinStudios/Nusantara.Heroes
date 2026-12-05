using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace NusantaraHeroes.Desktop;

public partial class App : Application
{
    public static string? ScreenshotOutputDir { get; set; }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var win = new MainWindow(ScreenshotOutputDir);
            desktop.MainWindow = win;
        }
        base.OnFrameworkInitializationCompleted();
    }
}
