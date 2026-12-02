using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Effects;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace OutlookAlarm;

/// <summary>Tüm monitörlerin üstünde, her şeyin önünde yanan alev katmanı.</summary>
internal static class FireOverlay
{
    public static readonly TimeSpan Duration = TimeSpan.FromSeconds(10);
    private static Task? _running;

    public static Task ShowAsync(int count)
    {
        if (_running is { IsCompleted: false }) return _running;

        var done = new TaskCompletionSource();
        var windows = new List<FireWindow>();
        bool closing = false;

        void CloseAll()
        {
            if (closing) return;
            closing = true;
            foreach (var w in windows) w.Close();
            done.TrySetResult();
        }

        foreach (var screen in Forms.Screen.AllScreens)
        {
            var w = new FireWindow(screen.Bounds, screen.Primary, count);
            w.CloseRequested += CloseAll;
            windows.Add(w);
            w.Show();
        }
        (windows.FirstOrDefault(w => w.IsPrimary) ?? windows[0]).Activate();

        var timer = new DispatcherTimer { Interval = Duration };
        timer.Tick += (_, _) => { timer.Stop(); CloseAll(); };
        timer.Start();

        _ = AlarmSound.PlayAsync(count);
        return _running = done.Task;
    }
}

internal sealed class FireWindow : Window
{
    private const int Cell = 4;                 // alev simülasyonu 4x4 pikselde bir hücre
    private static readonly uint[] Palette = BuildPalette();

    public event Action? CloseRequested;
    public bool IsPrimary { get; }

    private readonly System.Drawing.Rectangle _bounds;
    private readonly int _fw, _fh;
    private readonly byte[] _heat;
    private readonly uint[] _pixels;
    private readonly WriteableBitmap _bitmap;
    private readonly Border _tint;
    private readonly TranslateTransform _shake = new();
    private readonly double _meanDecay;
    private uint _rng = 2463534242;
    private int _frame;

    public FireWindow(System.Drawing.Rectangle bounds, bool primary, int count)
    {
        _bounds = bounds;
        IsPrimary = primary;

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        Cursor = Cursors.None;
        Left = bounds.Left; Top = bounds.Top; Width = bounds.Width; Height = bounds.Height;

        _fw = (bounds.Width + Cell - 1) / Cell;
        _fh = (bounds.Height + Cell - 1) / Cell;
        _heat = new byte[_fw * _fh];
        _pixels = new uint[_fw * _fh];
        _bitmap = new WriteableBitmap(_fw, _fh, 96, 96, PixelFormats.Pbgra32, null);
        _meanDecay = 255.0 / (_fh * 0.55);     // alevler ekranın ~%55'ine kadar yükselsin

        var grid = new Grid();

        // ekranın kızıl kızıl yanması
        _tint = new Border { Background = new SolidColorBrush(Color.FromArgb(70, 255, 40, 0)) };
        grid.Children.Add(_tint);
        grid.Children.Add(new Border
        {
            Background = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromArgb(190, 255, 90, 0), 0),
                new GradientStop(Color.FromArgb(80, 200, 20, 0), 0.45),
                new GradientStop(Color.FromArgb(0, 120, 0, 0), 0.8),
            }, new Point(0, 1), new Point(0, 0)),
        });

        var image = new Image { Source = _bitmap, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.Linear);
        grid.Children.Add(image);

        if (primary) grid.Children.Add(BuildText(count));
        Content = grid;

        SourceInitialized += (_, _) =>
        {
            // Konumu fiziksel piksel olarak ayarla (DPI farkı olan monitörlerde de tam kaplasın)
            var hwnd = new WindowInteropHelper(this).Handle;
            SetWindowPos(hwnd, new IntPtr(-1), _bounds.X, _bounds.Y, _bounds.Width, _bounds.Height, 0x0040);
        };
        Loaded += (_, _) => CompositionTarget.Rendering += OnRender;
        Closed += (_, _) => CompositionTarget.Rendering -= OnRender;
        KeyDown += (_, _) => CloseRequested?.Invoke();
        MouseDown += (_, _) => CloseRequested?.Invoke();

        Opacity = 0;
        BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(350)));
    }

    private UIElement BuildText(int count)
    {
        var title = new TextBlock
        {
            Text = "MAİL GELDİ!",
            FontFamily = new FontFamily("Segoe UI Black"),
            FontSize = 120,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new LinearGradientBrush(Color.FromRgb(255, 255, 225), Color.FromRgb(255, 200, 30), 90),
            Effect = new DropShadowEffect { Color = Color.FromRgb(255, 70, 0), BlurRadius = 45, ShadowDepth = 0, Opacity = 1 },
        };
        var sub = new TextBlock
        {
            Text = "Açılmamış mailiniz var",
            FontFamily = new FontFamily("Segoe UI"),
            FontWeight = FontWeights.Bold,
            FontSize = 46,
            Margin = new Thickness(0, 10, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = Brushes.White,
            Effect = new DropShadowEffect { Color = Color.FromRgb(200, 0, 0), BlurRadius = 25, ShadowDepth = 0, Opacity = 1 },
        };
        var hint = new TextBlock
        {
            Text = "kapatmak için tıklayın veya bir tuşa basın",
            FontSize = 16,
            Margin = new Thickness(0, 18, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(Color.FromArgb(170, 255, 255, 255)),
        };
        var stack = new StackPanel { RenderTransform = _shake };
        stack.Children.Add(title);
        stack.Children.Add(sub);
        stack.Children.Add(hint);

        var box = new Viewbox { Child = stack, Stretch = Stretch.Uniform };
        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8, GridUnitType.Star) });
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(3, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(4, GridUnitType.Star) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(3, GridUnitType.Star) });
        Grid.SetColumn(box, 1);
        Grid.SetRow(box, 1);
        layout.Children.Add(box);
        return layout;
    }

    private uint Rand()
    {
        _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
        return _rng;
    }

    private void OnRender(object? sender, EventArgs e)
    {
        _frame++;
        StepFire();
        for (int i = 0; i < _heat.Length; i++) _pixels[i] = Palette[_heat[i]];
        _bitmap.WritePixels(new Int32Rect(0, 0, _fw, _fh), _pixels, _fw * 4, 0);

        _tint.Opacity = 0.6 + 0.4 * Math.Sin(_frame * 0.18);
        _shake.X = (Rand() % 15) - 7.0;
        _shake.Y = (Rand() % 11) - 5.0;
    }

    // Isı haritası: alttan (ve yanlardan) beslenir, yukarı doğru soğuyarak yayılır.
    private void StepFire()
    {
        int w = _fw, h = _fh;
        int bottom = (h - 1) * w;
        for (int x = 0; x < w; x++)
            _heat[bottom + x] = (byte)(Rand() % 5 == 0 ? 160 + Rand() % 60 : 255);

        // yanlardan tırmanan alevler
        int side = Math.Max(2, w / 14);
        for (int k = 0; k < h / 5; k++)
        {
            int y = (int)(h * 0.12 + Rand() % (uint)(h * 0.88));
            if (y >= h) y = h - 1;
            int xl = (int)(Rand() % (uint)side);
            _heat[y * w + xl] = 255;
            _heat[y * w + (w - 1 - (int)(Rand() % (uint)side))] = 255;
        }

        double twice = _meanDecay * 2;
        for (int y = 0; y < h - 1; y++)
        {
            int row = y * w, below = (y + 1) * w;
            for (int x = 0; x < w; x++)
            {
                int src = _heat[below + x];
                int dx = x + (int)(Rand() % 3) - 1;
                if (dx < 0) dx = 0; else if (dx >= w) dx = w - 1;
                if (src == 0) { _heat[row + dx] = 0; continue; }
                int decay = (int)((Rand() & 0xFFFF) / 65535.0 * twice + 0.5);
                int v = src - decay;
                _heat[row + dx] = (byte)(v < 0 ? 0 : v);
            }
        }
    }

    // siyah -> koyu kırmızı -> turuncu -> sarı -> beyaz, ısı arttıkça daha opak (Pbgra32)
    private static uint[] BuildPalette()
    {
        (int h, int r, int g, int b)[] stops =
        {
            (0, 0, 0, 0), (60, 150, 10, 0), (120, 240, 70, 0), (185, 255, 170, 20), (255, 255, 250, 190),
        };
        var pal = new uint[256];
        for (int i = 0; i < 256; i++)
        {
            int s = 0;
            while (s < stops.Length - 2 && i > stops[s + 1].h) s++;
            var a0 = stops[s]; var a1 = stops[s + 1];
            double t = (double)(i - a0.h) / (a1.h - a0.h);
            double r = a0.r + (a1.r - a0.r) * t, g = a0.g + (a1.g - a0.g) * t, b = a0.b + (a1.b - a0.b) * t;
            double alpha = Math.Clamp((i - 6) * 2.4, 0, 255) / 255.0;
            pal[i] = ((uint)(alpha * 255) << 24) | ((uint)(r * alpha) << 16) | ((uint)(g * alpha) << 8) | (uint)(b * alpha);
        }
        return pal;
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
