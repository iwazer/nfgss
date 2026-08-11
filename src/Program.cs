using System.Globalization;
using System.Windows;
using WinFormsScreen = System.Windows.Forms.Screen;

namespace Nfgss;

public static class Program
{
    private enum Mode { Config, Preview, Saver }

    [STAThread]
    public static int Main(string[] args)
    {
        var mode = ParseArgs(args, out IntPtr previewHandle);
        var app = new Application { ShutdownMode = ShutdownMode.OnLastWindowClose };

        switch (mode)
        {
            case Mode.Preview:
                RunPreview(app, previewHandle);
                break;
            case Mode.Saver:
                RunSaver(app);
                break;
            default:
                app.Run(new ConfigWindow());
                break;
        }
        return 0;
    }

    /// <summary>
    /// Windows invokes screensavers as:
    ///   /s              run fullscreen
    ///   /p &lt;hwnd&gt;   render into the settings-dialog preview control
    ///   /c[:hwnd]       show the config dialog
    /// No args => config (double-clicked in Explorer).
    /// </summary>
    private static Mode ParseArgs(string[] args, out IntPtr previewHandle)
    {
        previewHandle = IntPtr.Zero;
        if (args.Length == 0)
            return Mode.Config;

        var first = args[0].TrimStart('-', '/');
        var flag = first.Length > 0 ? char.ToLowerInvariant(first[0]) : 'c';

        switch (flag)
        {
            case 's':
                return Mode.Saver;
            case 'p':
                previewHandle = ParseHandle(first, args);
                return previewHandle == IntPtr.Zero ? Mode.Config : Mode.Preview;
            default:
                return Mode.Config;
        }
    }

    // The preview HWND arrives either as "/p:1234" or as a separate "1234" token.
    private static IntPtr ParseHandle(string first, string[] args)
    {
        var colon = first.IndexOf(':');
        string? token = colon >= 0 && colon + 1 < first.Length
            ? first[(colon + 1)..]
            : (args.Length > 1 ? args[1] : null);

        if (long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            return new IntPtr(value);
        return IntPtr.Zero;
    }

    private static void RunSaver(Application app)
    {
        var settings = Settings.Load();
        var pool = ImageService.BuildPool(settings);

        var closing = false;
        void DismissAll()
        {
            if (closing) return;
            closing = true;
            app.Shutdown();
        }

        var shown = 0;
        foreach (var screen in WinFormsScreen.AllScreens)
        {
            var service = new ImageService(settings, pool);
            var window = new SaverWindow(settings, service, screen);
            window.Dismissed += DismissAll;
            window.Show();
            shown++;
        }

        if (shown == 0)
        {
            app.Shutdown();
            return;
        }
        app.Run();
    }

    private static void RunPreview(Application app, IntPtr parent)
    {
        var settings = Settings.Load();
        var pool = ImageService.BuildPool(settings);
        var service = new ImageService(settings, pool);
        var window = new PreviewWindow(settings, service, parent);
        window.Show();
        app.Run();
    }
}
