using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WinFormsScreen = System.Windows.Forms.Screen;

namespace Nfgss;

/// <summary>
/// One borderless fullscreen window bound to a single physical monitor.
/// Crossfades random images independently of the other monitors' windows.
/// </summary>
public sealed class SaverWindow : Window
{
    private readonly Settings _settings;
    private readonly ImageService _images;
    private readonly WinFormsScreen _screen;
    private readonly DispatcherTimer _timer;

    private readonly Image _imgA = MakeImage();
    private readonly Image _imgB = MakeImage();
    private Image _visible;
    private Image _hidden;

    // Raised when the user dismisses (mouse/keyboard). Program shuts everything down.
    public event Action? Dismissed;

    private System.Windows.Point? _startCursor;
    private bool _dismissed;

    public SaverWindow(Settings settings, ImageService images, WinFormsScreen screen)
    {
        _settings = settings;
        _images = images;
        _screen = screen;
        _visible = _imgA;
        _hidden = _imgB;

        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Black;
        Cursor = System.Windows.Input.Cursors.None;
        Topmost = true;
        ShowInTaskbar = false;
        AllowsTransparency = false;

        var stretch = _settings.Fill == FillMode.Fill ? Stretch.UniformToFill : Stretch.Uniform;
        _imgA.Stretch = stretch;
        _imgB.Stretch = stretch;
        _imgA.Opacity = 1;
        _imgB.Opacity = 0;

        var grid = new Grid { ClipToBounds = true };
        grid.Children.Add(_imgA);
        grid.Children.Add(_imgB);
        Content = grid;

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(Math.Max(1.0, _settings.DisplaySeconds)),
        };
        _timer.Tick += (_, _) => Advance();

        Loaded += OnLoaded;
        SourceInitialized += (_, _) => PlaceOnScreen();

        // Any real user interaction ends the screensaver.
        MouseMove += OnMouseMove;
        MouseDown += (_, _) => Dismiss();
        KeyDown += (_, _) => Dismiss();
        MouseWheel += (_, _) => Dismiss();
    }

    private static Image MakeImage() => new()
    {
        HorizontalAlignment = HorizontalAlignment.Stretch,
        VerticalAlignment = VerticalAlignment.Stretch,
    };

    private int DecodeWidth => Math.Max(1, _screen.Bounds.Width);

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        var first = _images.Next(DecodeWidth);
        if (first != null)
        {
            _visible.Source = first;
            _visible.Opacity = 1;
        }
        _timer.Start();
    }

    private void Advance()
    {
        var next = _images.Next(DecodeWidth);
        if (next == null)
            return; // keep showing the current image

        _hidden.Source = next;

        var duration = TimeSpan.FromSeconds(Math.Max(0.0, _settings.FadeSeconds));
        var fadeIn = new DoubleAnimation(0, 1, duration) { FillBehavior = FillBehavior.HoldEnd };
        var fadeOut = new DoubleAnimation(1, 0, duration) { FillBehavior = FillBehavior.HoldEnd };

        _hidden.BeginAnimation(OpacityProperty, fadeIn);
        _visible.BeginAnimation(OpacityProperty, fadeOut);

        (_visible, _hidden) = (_hidden, _visible);
    }

    /// <summary>Positions the window over exactly this monitor, in physical pixels.</summary>
    private void PlaceOnScreen()
    {
        var handle = new WindowInteropHelper(this).Handle;
        var b = _screen.Bounds; // physical pixels (Per-Monitor-V2 aware)
        NativeMethods.SetWindowPos(
            handle, NativeMethods.HWND_TOP,
            b.Left, b.Top, b.Width, b.Height,
            NativeMethods.SetWindowPosFlags.NoZOrder
                | NativeMethods.SetWindowPosFlags.ShowWindow
                | NativeMethods.SetWindowPosFlags.FrameChanged);
    }

    private void OnMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        // Ignore the synthetic move that fires as the window first appears;
        // only a real drag past a small threshold should dismiss.
        var p = e.GetPosition(this);
        if (_startCursor == null)
        {
            _startCursor = p;
            return;
        }
        var d = _startCursor.Value - p;
        if (Math.Abs(d.X) > 8 || Math.Abs(d.Y) > 8)
            Dismiss();
    }

    private void Dismiss()
    {
        if (_dismissed)
            return;
        _dismissed = true;
        _timer.Stop();
        Dismissed?.Invoke();
    }
}
