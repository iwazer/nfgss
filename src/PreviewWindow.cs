using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Nfgss;

/// <summary>
/// Renders the saver into the little preview monitor of the Windows
/// screensaver settings dialog. Windows passes that control's HWND via /p.
/// </summary>
public sealed class PreviewWindow : Window
{
    private readonly Settings _settings;
    private readonly ImageService _images;
    private readonly IntPtr _parent;
    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _watchdog;

    private readonly Image _imgA = new() { Stretch = Stretch.UniformToFill };
    private readonly Image _imgB = new() { Stretch = Stretch.UniformToFill };
    private Image _visible;
    private Image _hidden;

    public PreviewWindow(Settings settings, ImageService images, IntPtr parent)
    {
        _settings = settings;
        _images = images;
        _parent = parent;
        _visible = _imgA;
        _hidden = _imgB;

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Background = Brushes.Black;
        _imgA.Opacity = 1;
        _imgB.Opacity = 0;

        var grid = new Grid { ClipToBounds = true };
        grid.Children.Add(_imgA);
        grid.Children.Add(_imgB);
        Content = grid;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _timer.Tick += (_, _) => Advance();

        // If the settings dialog closes, its preview HWND dies; bail out.
        _watchdog = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _watchdog.Tick += (_, _) =>
        {
            if (!NativeMethods.IsWindow(_parent))
                Application.Current.Shutdown();
        };

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;

        // Reparent this window inside the preview control as a child.
        var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_STYLE).ToInt64();
        style = (style & ~NativeMethods.WS_POPUP) | NativeMethods.WS_CHILD;
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GWL_STYLE, new IntPtr(style));
        NativeMethods.SetParent(handle, _parent);

        if (NativeMethods.GetClientRect(_parent, out var rc))
        {
            NativeMethods.SetWindowPos(
                handle, NativeMethods.HWND_TOP,
                0, 0, rc.Width, rc.Height,
                NativeMethods.SetWindowPosFlags.NoZOrder
                    | NativeMethods.SetWindowPosFlags.ShowWindow
                    | NativeMethods.SetWindowPosFlags.FrameChanged);
        }
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        var first = _images.Next(640);
        if (first != null)
            _visible.Source = first;
        _timer.Start();
        _watchdog.Start();
    }

    private void Advance()
    {
        var next = _images.Next(640);
        if (next == null)
            return;

        _hidden.Source = next;
        var duration = TimeSpan.FromSeconds(1.0);
        _hidden.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { FillBehavior = FillBehavior.HoldEnd });
        _visible.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, duration) { FillBehavior = FillBehavior.HoldEnd });
        (_visible, _hidden) = (_hidden, _visible);
    }
}
