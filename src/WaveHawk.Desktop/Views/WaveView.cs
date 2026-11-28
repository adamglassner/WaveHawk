using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WaveHawk.Models;

namespace WaveHawk.Views;

/// <summary>
/// Draws a waveform for part of a (made-up) sound: from <see cref="From"/> to <see cref="To"/> seconds of a sound
/// <see cref="Length"/> seconds long. Mirrored around the centre line like Audition and Audacity.
/// </summary>
public sealed class WaveView : FrameworkElement
{
    public WaveStyle Sound { get; set; }
    public int Seed { get; set; }
    public double Bpm { get; set; } = 120;
    public double Length { get; set; } = 1;
    public double From { get; set; }
    public double To { get; set; } = 1;
    /// <summary>Gain applied to the picture (1 = as recorded).</summary>
    public double Scale { get; set; } = 1;
    /// <summary>A fixed color, or null to use <see cref="FillKey"/> from the theme.</summary>
    public Brush? Fill { get; set; }
    public string FillKey { get; set; } = "Brush.Accent";
    public bool CentreLine { get; set; } = true;
    /// <summary>Seed offset for the right channel of a stereo file, so the two sides differ a little.</summary>
    public int Channel { get; set; }

    public WaveView()
    {
        IsHitTestVisible = false;
        Loaded += (_, _) => App.ThemeChanged += OnTheme;
        Unloaded += (_, _) => App.ThemeChanged -= OnTheme;
    }

    private void OnTheme(object? sender, EventArgs e) => InvalidateVisual();

    public void Refresh() => InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 2 || h < 2 || To <= From) return;
        var brush = Fill ?? TryFindResource(FillKey) as Brush ?? Brushes.Gray;
        double mid = h / 2;
        int steps = Math.Max(2, (int)(w / 1.5));
        var top = new Point[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double x = w * i / steps;
            double t = From + (To - From) * i / steps;
            double a = Wave.Amp(Sound, Seed + Channel * 1000, t, Length, Bpm) * Scale;
            top[i] = new Point(x, mid - Math.Min(1, a) * (mid - 1));
        }
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(0, mid), true, true);
            ctx.PolyLineTo(top, false, false);
            var bottom = new Point[steps + 1];
            for (int i = 0; i <= steps; i++) bottom[i] = new Point(top[steps - i].X, h - top[steps - i].Y);
            ctx.PolyLineTo(bottom, false, false);
        }
        geo.Freeze();
        dc.DrawGeometry(brush, null, geo);
        if (CentreLine)
        {
            var pen = new Pen(brush, 1);
            dc.PushOpacity(0.5);
            dc.DrawLine(pen, new Point(0, mid), new Point(w, mid));
            dc.Pop();
        }
    }
}

/// <summary>Builds spectral-view pictures (frequency up, time across, loudness as color), like Audition's spectral display.</summary>
public static class Spectrogram
{
    // Black, deep violet, magenta, orange, yellow, white.
    private static readonly (double At, Color Color)[] Ramp =
    [
        (0.00, Color.FromRgb(6, 3, 12)),
        (0.22, Color.FromRgb(48, 12, 92)),
        (0.45, Color.FromRgb(170, 30, 130)),
        (0.68, Color.FromRgb(240, 100, 50)),
        (0.88, Color.FromRgb(255, 210, 70)),
        (1.00, Color.FromRgb(255, 255, 230)),
    ];

    public static Color ColorFor(double v)
    {
        v = Math.Clamp(v, 0, 1);
        for (int i = 1; i < Ramp.Length; i++)
        {
            if (v > Ramp[i].At) continue;
            var (a0, c0) = Ramp[i - 1];
            var (a1, c1) = Ramp[i];
            double t = (v - a0) / (a1 - a0);
            return Color.FromRgb((byte)(c0.R + (c1.R - c0.R) * t), (byte)(c0.G + (c1.G - c0.G) * t), (byte)(c0.B + (c1.B - c0.B) * t));
        }
        return Ramp[^1].Color;
    }

    /// <summary>A <paramref name="width"/> × <paramref name="height"/> picture of seconds <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static BitmapSource Render(AudioFile file, int channel, double from, double to, int width, int height)
    {
        width = Math.Clamp(width, 16, 2400);
        height = Math.Clamp(height, 16, 600);
        var pixels = new byte[width * height * 4];
        for (int x = 0; x < width; x++)
        {
            double t = from + (to - from) * x / (width - 1);
            for (int y = 0; y < height; y++)
            {
                // Frequencies on a log-ish scale: the bottom third is the low end.
                double band = Math.Pow((height - 1 - y) / (double)(height - 1), 1.6);
                double v = Wave.Spectrum(file.Style, file.Seed + channel * 1000, t, file.Length, file.Bpm, band);
                var c = ColorFor(Math.Pow(v, 0.8));
                int i = (y * width + x) * 4;
                pixels[i] = c.B; pixels[i + 1] = c.G; pixels[i + 2] = c.R; pixels[i + 3] = 255;
            }
        }
        var bmp = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        bmp.Freeze();
        return bmp;
    }
}

/// <summary>A vertical volume fader (−60 to +6 dB) you can drag, click or scroll. Double-click resets it to 0 dB.</summary>
public sealed class Fader : FrameworkElement
{
    public const double Min = -60, Max = 6;
    private double _value;
    private bool _dragging;

    public double Value
    {
        get => _value;
        set
        {
            double v = Math.Round(Math.Clamp(value, Min, Max) * 2) / 2;
            if (v == _value) return;
            _value = v;
            InvalidateVisual();
            ValueChanged?.Invoke(this, v);
        }
    }

    public event EventHandler<double>? ValueChanged;

    public Fader()
    {
        Width = 30;
        MinHeight = 120;
        Cursor = Cursors.SizeNS;
        Focusable = true;
        Loaded += (_, _) => App.ThemeChanged += OnTheme;
        Unloaded += (_, _) => App.ThemeChanged -= OnTheme;
    }

    private void OnTheme(object? sender, EventArgs e) => InvalidateVisual();

    /// <summary>Fader position 0..1 for a dB value (more room near 0 dB, like a real console).</summary>
    public static double Position(double db) => db >= -12 ? 0.45 + 0.55 * (db + 12) / 18.0 : 0.45 * (db - Min) / (-12 - Min);

    public static double FromPosition(double p) => p >= 0.45 ? -12 + (p - 0.45) / 0.55 * 18 : Min + p / 0.45 * (-12 - Min);

    private const double Pad = 12;

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        var track = TryFindResource("Brush.Track") as Brush ?? Brushes.Gray;
        var accent = TryFindResource("Brush.Accent") as Brush ?? Brushes.HotPink;
        var text = TryFindResource("Brush.TextMuted") as Brush ?? Brushes.Gray;
        var surface = TryFindResource("Brush.Surface") as Brush ?? Brushes.White;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); // whole area clickable
        double usable = h - Pad * 2;
        dc.DrawRoundedRectangle(track, null, new Rect(w / 2 - 2, Pad, 4, usable), 2, 2);
        // 0 dB tick
        double zeroY = Pad + usable * (1 - Position(0));
        var tick = new Pen(text, 1);
        dc.DrawLine(tick, new Point(w / 2 - 9, zeroY), new Point(w / 2 - 5, zeroY));
        dc.DrawLine(tick, new Point(w / 2 + 5, zeroY), new Point(w / 2 + 9, zeroY));
        double y = Pad + usable * (1 - Position(_value));
        dc.DrawRoundedRectangle(accent, null, new Rect(w / 2 - 2, y, 4, Pad + usable - y), 2, 2);
        // Cap
        var capPen = new Pen(accent, 2);
        dc.DrawRoundedRectangle(surface, capPen, new Rect(w / 2 - 12, y - 7, 24, 14), 4, 4);
        dc.DrawLine(new Pen(accent, 1.5), new Point(w / 2 - 6, y), new Point(w / 2 + 6, y));
    }

    private void SetFromMouse(MouseEventArgs e)
    {
        double usable = ActualHeight - Pad * 2;
        if (usable <= 0) return;
        double p = 1 - (e.GetPosition(this).Y - Pad) / usable;
        Value = FromPosition(Math.Clamp(p, 0, 1));
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        if (e.ClickCount == 2) { Value = 0; e.Handled = true; return; }
        _dragging = true;
        CaptureMouse();
        SetFromMouse(e);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_dragging) SetFromMouse(e);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        _dragging = false;
        ReleaseMouseCapture();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        Value += e.Delta > 0 ? 0.5 : -0.5;
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Up) { Value += 0.5; e.Handled = true; }
        if (e.Key == Key.Down) { Value -= 0.5; e.Handled = true; }
    }
}

/// <summary>A still level meter (the preview doesn't play audio, so it shows the level the track would sit at).</summary>
public sealed class LevelMeter : FrameworkElement
{
    private double _level;
    /// <summary>0..1.</summary>
    public double Level { get => _level; set { _level = Math.Clamp(value, 0, 1); InvalidateVisual(); } }
    public bool Stereo { get; set; } = true;

    public LevelMeter()
    {
        Width = 14;
        IsHitTestVisible = false;
        Loaded += (_, _) => App.ThemeChanged += OnTheme;
        Unloaded += (_, _) => App.ThemeChanged -= OnTheme;
    }

    private void OnTheme(object? sender, EventArgs e) => InvalidateVisual();

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        var track = TryFindResource("Brush.Track") as Brush ?? Brushes.Gray;
        var ok = TryFindResource("Brush.Meter") as Brush ?? Brushes.LimeGreen;
        var warn = TryFindResource("Brush.Amber") as Brush ?? Brushes.Orange;
        var hot = TryFindResource("Brush.MeterHot") as Brush ?? Brushes.Red;
        int bars = Stereo ? 2 : 1;
        double bw = (w - (bars - 1) * 2) / bars;
        for (int b = 0; b < bars; b++)
        {
            double x = b * (bw + 2);
            dc.DrawRoundedRectangle(track, null, new Rect(x, 0, bw, h), 2, 2);
            double level = _level * (b == 1 ? 0.94 : 1);
            int segs = (int)(h / 4);
            int lit = (int)(segs * level);
            for (int s = 0; s < lit; s++)
            {
                double frac = s / (double)segs;
                var brush = frac > 0.9 ? hot : frac > 0.72 ? warn : ok;
                dc.DrawRectangle(brush, null, new Rect(x + 1, h - (s + 1) * 4 + 1, bw - 2, 2.6));
            }
        }
    }
}
