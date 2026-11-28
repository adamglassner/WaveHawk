using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WaveHawk.Models;
using Track = WaveHawk.Models.Track;
using WaveHawk.Services;

namespace WaveHawk.Views;

public enum WaveDisplay { Waveform, Spectral, Both }

/// <summary>
/// The Waveform page: one audio file at a time, like Audacity or Audition's Waveform view. Open files are tabs; the
/// overview strip shows the whole file; drag across the channels to select, click to move the playhead; switch between
/// waveform, spectral and both; zoom and scroll. Effects and playback are marked coming soon.
/// </summary>
public sealed class WaveEditorView : UserControl
{
    public static readonly string[] EffectNames =
    [
        "Amplify", "Normalize", "Fade in", "Fade out", "Noise reduction", "Click & pop removal", "Hum removal",
        "Parametric EQ", "Compressor", "Reverb", "Change pitch", "Change tempo", "Reverse", "Silence",
    ];

    public AudioFile File { get; private set; }
    public WaveDisplay Display { get; private set; } = WaveDisplay.Waveform;
    public double ViewStart { get; private set; }
    public double ViewSpan { get; private set; }
    public double Playhead { get; private set; }
    public double SelectionStart { get; private set; }
    public double SelectionEnd { get; private set; }
    public bool HasSelection => SelectionEnd - SelectionStart > 0.0005;
    public bool PanelOpen { get; private set; } = true;
    public int LaneCount => _lanes.Children.Count;
    public int TabCount => _tabs.Children.Count;

    public const double MinSpan = 0.05;

    private readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal };
    private readonly Grid _lanes = new();
    private readonly Canvas _ruler = new() { Height = 26, ClipToBounds = true };
    private readonly Grid _overview = new() { Height = 46, Cursor = Cursors.Hand, ClipToBounds = true };
    private readonly Border _overviewWindow = new() { BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false };
    private readonly ScrollBar _scroll = new() { Orientation = Orientation.Horizontal, Height = 14 };
    private readonly Border _panel = new() { Width = 290, BorderThickness = new Thickness(1, 0, 0, 0) };
    private readonly TextBlock _time = new() { FontFamily = new FontFamily("Consolas"), FontSize = 24, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _selStart = new(), _selEnd = new(), _selLength = new(), _viewText = new();
    private readonly Dictionary<WaveDisplay, RadioButton> _displayRadios = [];
    private readonly List<Canvas> _overlays = [];
    private double? _dragFrom;
    private bool _dragMoved;

    public WaveEditorView(AudioFile file)
    {
        File = file;
        ViewSpan = file.Length;

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // tabs
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // toolbar
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // transport

        var tabBar = new Border { Padding = new Thickness(12, 8, 12, 0), BorderThickness = new Thickness(0, 0, 0, 1) };
        tabBar.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
        tabBar.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        tabBar.Child = new ScrollViewer { Content = _tabs, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
        root.Children.Add(tabBar.At(0, 0));
        root.Children.Add(Toolbar().At(0, 1));

        var middle = new Grid();
        middle.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        middle.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        middle.Children.Add(EditorArea().At(0));
        _panel.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        _panel.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        middle.Children.Add(_panel.At(1));
        root.Children.Add(middle.At(0, 2));
        root.Children.Add(Transport().At(0, 3));

        Content = root;
        SetResourceReference(BackgroundProperty, "Brush.Bg");
        Rebuild();
    }

    // ===================== Public actions =====================

    public void OpenFile(AudioFile file)
    {
        File = file;
        ViewStart = 0;
        ViewSpan = file.Length;
        Playhead = 0;
        SelectionStart = SelectionEnd = 0;
        MainWindow.Instance?.SetCurrentFile(file);
        Rebuild();
    }

    public void SetDisplay(WaveDisplay display)
    {
        Display = display;
        if (_displayRadios.TryGetValue(display, out var r)) r.IsChecked = true;
        BuildLanes();
    }

    public void SetSelection(double a, double b)
    {
        double s = Math.Clamp(Math.Min(a, b), 0, File.Length), e = Math.Clamp(Math.Max(a, b), 0, File.Length);
        SelectionStart = s;
        SelectionEnd = e;
        Playhead = s;
        UpdateOverlays();
        UpdateReadouts();
        if (PanelOpen) BuildPanel();
    }

    public void SelectAll() => SetSelection(0, File.Length);

    public void ClearSelection()
    {
        SelectionStart = SelectionEnd = Playhead;
        UpdateOverlays();
        UpdateReadouts();
        if (PanelOpen) BuildPanel();
    }

    public void SetPlayhead(double seconds)
    {
        Playhead = Math.Clamp(seconds, 0, File.Length);
        if (Playhead < ViewStart || Playhead > ViewStart + ViewSpan) ScrollTo(Playhead - ViewSpan / 3);
        UpdateOverlays();
        UpdateReadouts();
    }

    public void GoToMarker(Marker m) => SetPlayhead(m.Time);

    public void ZoomIn() => SetView(ZoomCentre(), ViewSpan / 2);
    public void ZoomOut() => SetView(ZoomCentre(), ViewSpan * 2);
    public void ZoomToFit() => SetView(File.Length / 2, File.Length);

    /// <summary>Zoom so the selection fills the window.</summary>
    public void ZoomToSelection()
    {
        if (HasSelection) SetView((SelectionStart + SelectionEnd) / 2, (SelectionEnd - SelectionStart) * 1.1);
    }

    public void ScrollTo(double start) => SetView(start + ViewSpan / 2, ViewSpan);

    public void SetPanel(bool open)
    {
        PanelOpen = open;
        _panel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (open) BuildPanel();
    }

    private double ZoomCentre() => Playhead >= ViewStart && Playhead <= ViewStart + ViewSpan ? Playhead : ViewStart + ViewSpan / 2;

    private void SetView(double centre, double span)
    {
        ViewSpan = Math.Clamp(span, Math.Min(MinSpan, File.Length), File.Length);
        ViewStart = Math.Clamp(centre - ViewSpan / 2, 0, File.Length - ViewSpan);
        UpdateScrollBar();
        BuildLanes();
        BuildRuler();
        UpdateOverview();
        UpdateReadouts();
    }

    // ===================== Building =====================

    private void Rebuild()
    {
        BuildTabs();
        UpdateScrollBar();
        BuildLanes();
        BuildRuler();
        BuildOverview();
        UpdateReadouts();
        if (PanelOpen) BuildPanel();
    }

    private void BuildTabs()
    {
        _tabs.Children.Clear();
        foreach (var f in SampleSessions.Files)
        {
            bool active = f == File;
            var tab = new Border { CornerRadius = new CornerRadius(9, 9, 0, 0), Padding = new Thickness(12, 7, 14, 8), Margin = new Thickness(0, 0, 3, 0), Cursor = Cursors.Hand, ToolTip = f.FormatText };
            tab.SetResourceReference(Border.BackgroundProperty, active ? "Brush.Surface" : "Brush.SurfaceAlt");
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Ui.Dot(f.Color, 8).Also(d => d.Margin = new Thickness(0, 0, 8, 0)));
            row.Children.Add(Ui.Text(f.Name, muted: !active, size: 12.5, weight: active ? FontWeights.SemiBold : FontWeights.Normal));
            tab.Child = row;
            var target = f;
            tab.MouseLeftButtonDown += (_, _) => { if (File != target) OpenFile(target); };
            System.Windows.Automation.AutomationProperties.SetName(tab, f.Name);
            _tabs.Children.Add(tab);
        }
        var more = new Button { Style = Ui.S("BaseButton"), Content = Ui.Icon(Ic.Add, 13), Padding = new Thickness(8, 4, 8, 4), MinHeight = 28, ToolTip = "Open an audio file (Ctrl+O)", Tag = "Opening your own audio files" };
        more.Click += (s, _) => Toaster.Soon(s);
        System.Windows.Automation.AutomationProperties.SetName(more, "Open an audio file");
        _tabs.Children.Add(more);
    }

    private FrameworkElement Toolbar()
    {
        var bar = new Border { Padding = new Thickness(16, 9, 16, 9), BorderThickness = new Thickness(0, 0, 0, 1) };
        bar.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        bar.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        var dock = new DockPanel();

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(Small(Ic.ZoomOut, "Zoom out", ZoomOut));
        right.Children.Add(Small(Ic.ZoomIn, "Zoom in", ZoomIn));
        right.Children.Add(Small(Ic.Select, "Zoom to selection", ZoomToSelection));
        right.Children.Add(Small(Ic.Fit, "Zoom out to the whole file", ZoomToFit));
        right.Children.Add(Ui.Separator());
        right.Children.Add(Small(Ic.PanelRight, "Show or hide the properties panel", () => SetPanel(!PanelOpen)));
        DockPanel.SetDock(right, Dock.Right);
        dock.Children.Add(right);

        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var (d, glyph, label) in new[] { (WaveDisplay.Waveform, Ic.Pulse, "Waveform"), (WaveDisplay.Spectral, Ic.Area, "Spectral"), (WaveDisplay.Both, Ic.Layers, "Both") })
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            row.Children.Add(Ui.Icon(glyph, 14));
            row.Children.Add(new TextBlock { Text = label, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            var r = new RadioButton { Style = Ui.S("ChipRadio"), GroupName = "WaveDisplay", Content = row, IsChecked = d == Display, Margin = new Thickness(0, 0, 6, 0) };
            System.Windows.Automation.AutomationProperties.SetName(r, label);
            var target = d;
            r.Checked += (_, _) => { if (Display != target) SetDisplay(target); };
            _displayRadios[d] = r;
            left.Children.Add(r);
        }
        left.Children.Add(Ui.Separator());
        left.Children.Add(Ui.ToolButton("Undo", Ic.Undo, "Undo (Ctrl+Z)"));
        left.Children.Add(Ui.ToolButton("Redo", Ic.Redo, "Redo (Ctrl+Shift+Z)"));
        left.Children.Add(Ui.ToolButton("Cutting audio", Ic.Cut, "Cut (Ctrl+X)"));
        left.Children.Add(Ui.ToolButton("Copying audio", Ic.Copy, "Copy (Ctrl+C)"));
        left.Children.Add(Ui.ToolButton("Pasting audio", Ic.Paste, "Paste (Ctrl+V)"));
        left.Children.Add(Ui.Separator());
        left.Children.Add(Small(Ic.Select, "Select all (Ctrl+A)", SelectAll));
        left.Children.Add(Small(Ic.Dismiss, "Clear the selection", ClearSelection));
        left.Children.Add(Ui.Separator());
        foreach (var fx in new[] { ("Amplify", Ic.Speaker), ("Normalize", Ic.Gauge), ("Noise reduction", Ic.Broom) })
            left.Children.Add(Ui.SoonButton(fx.Item1, fx.Item2, fx.Item1, "BaseButton").Also(b => { b.Padding = new Thickness(9, 6, 9, 6); b.MinHeight = 32; }));
        dock.Children.Add(left);
        bar.Child = dock;
        return bar;
    }

    private static Button Small(string glyph, string tip, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), Content = Ui.Icon(glyph, 15), Padding = new Thickness(7), MinHeight = 32, MinWidth = 32, ToolTip = tip };
        System.Windows.Automation.AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    private FrameworkElement EditorArea()
    {
        var grid = new Grid { Margin = new Thickness(16, 14, 16, 10) };
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // overview
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // ruler
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // scroll bar

        var overviewCard = new Border { CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Margin = new Thickness(30, 0, 0, 10), ClipToBounds = true, Child = _overview };
        overviewCard.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        overviewCard.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        _overview.MouseLeftButtonDown += (_, e) =>
        {
            double t = e.GetPosition(_overview).X / Math.Max(1, _overview.ActualWidth) * File.Length;
            ScrollTo(t - ViewSpan / 2);
        };
        _overview.SizeChanged += (_, _) => UpdateOverview();
        grid.Children.Add(overviewCard.At(0, 0));

        var rulerHost = new Border { Margin = new Thickness(30, 0, 0, 0), Child = _ruler, Cursor = Cursors.Hand };
        _ruler.SizeChanged += (_, _) => BuildRuler();
        _ruler.MouseLeftButtonDown += (_, e) => SetPlayhead(TimeAt(e.GetPosition(_ruler).X, _ruler.ActualWidth));
        grid.Children.Add(rulerHost.At(0, 1));

        var card = new Border { CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), ClipToBounds = true, Child = _lanes };
        card.SetResourceReference(Border.BackgroundProperty, "Brush.Editor");
        card.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        grid.Children.Add(card.At(0, 2));

        _scroll.Margin = new Thickness(30, 6, 0, 0);
        _scroll.Scroll += (_, _) => { ViewStart = _scroll.Value; BuildLanes(); BuildRuler(); UpdateOverview(); UpdateReadouts(); };
        grid.Children.Add(_scroll.At(0, 3));
        return grid;
    }

    private double TimeAt(double x, double width) => ViewStart + Math.Clamp(x / Math.Max(1, width), 0, 1) * ViewSpan;

    private void UpdateScrollBar()
    {
        _scroll.Minimum = 0;
        _scroll.Maximum = Math.Max(0, File.Length - ViewSpan);
        _scroll.ViewportSize = ViewSpan;
        _scroll.LargeChange = ViewSpan * 0.9;
        _scroll.SmallChange = ViewSpan / 10;
        _scroll.Value = ViewStart;
        _scroll.Visibility = ViewSpan >= File.Length - 0.0001 ? Visibility.Hidden : Visibility.Visible;
    }

    private void BuildLanes()
    {
        _lanes.Children.Clear();
        _lanes.RowDefinitions.Clear();
        _overlays.Clear();
        for (int ch = 0; ch < File.Channels; ch++)
        {
            _lanes.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            var lane = new Grid();
            lane.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
            lane.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var label = new Border { BorderThickness = new Thickness(0, 0, 1, ch < File.Channels - 1 ? 1 : 0) };
            label.SetResourceReference(Border.BackgroundProperty, "Brush.Ruler");
            label.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            label.Child = Ui.Text(File.Channels == 1 ? "M" : ch == 0 ? "L" : "R", muted: true, size: 12, weight: FontWeights.Bold).Also(t => t.HorizontalAlignment = HorizontalAlignment.Center);
            lane.Children.Add(label.At(0));

            var area = new Grid { Background = Brushes.Transparent, Cursor = Cursors.IBeam, ClipToBounds = true };
            if (ch < File.Channels - 1)
            {
                var line = new Border { BorderThickness = new Thickness(0, 0, 0, 1), IsHitTestVisible = false };
                line.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
                area.Children.Add(line);
            }
            int channel = ch;
            var color = (Color)ColorConverter.ConvertFromString(File.Color);
            if (Display == WaveDisplay.Both)
            {
                area.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                area.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                area.Children.Add(MakeWave(channel, color).At(0, 0));
                area.Children.Add(MakeSpectral(channel).At(0, 1));
            }
            else if (Display == WaveDisplay.Spectral) area.Children.Add(MakeSpectral(channel));
            else area.Children.Add(MakeWave(channel, color));

            var overlay = new Canvas { IsHitTestVisible = false, ClipToBounds = true };
            if (area.RowDefinitions.Count > 0) Grid.SetRowSpan(overlay, area.RowDefinitions.Count);
            overlay.SizeChanged += (_, _) => UpdateOverlay(overlay);
            _overlays.Add(overlay);
            area.Children.Add(overlay);
            area.MouseLeftButtonDown += Area_MouseDown;
            area.MouseMove += Area_MouseMove;
            area.MouseLeftButtonUp += Area_MouseUp;
            lane.Children.Add(area.At(1));
            _lanes.Children.Add(lane.At(0, ch));
        }
    }

    private WaveView MakeWave(int channel, Color color) => new()
    {
        Sound = File.Style, Seed = File.Seed, Bpm = File.Bpm, Length = File.Length, From = ViewStart, To = ViewStart + ViewSpan,
        Channel = channel, Fill = new SolidColorBrush(color), Margin = new Thickness(0, 6, 0, 6),
    };

    private FrameworkElement MakeSpectral(int channel)
    {
        var img = new Image { Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.LowQuality);
        var host = new Border { Background = new SolidColorBrush(Spectrogram.ColorFor(0)), Child = img };
        void Draw()
        {
            if (host.ActualWidth < 8 || host.ActualHeight < 8) return;
            img.Source = Spectrogram.Render(File, channel, ViewStart, ViewStart + ViewSpan, (int)(host.ActualWidth / 2), (int)(host.ActualHeight / 2));
        }
        host.SizeChanged += (_, _) => Draw();
        host.Loaded += (_, _) => Draw();
        return host;
    }

    private Grid? _dragArea;

    private void Area_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not Grid area) return;
        _dragArea = area;
        double t = TimeAt(e.GetPosition(area).X, area.ActualWidth);
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) && HasSelection)
        {
            SetSelection(Math.Abs(t - SelectionStart) < Math.Abs(t - SelectionEnd) ? SelectionEnd : SelectionStart, t);
            return;
        }
        _dragFrom = t;
        _dragMoved = false;
        area.CaptureMouse();
        e.Handled = true;
    }

    private void Area_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragFrom is not double from || _dragArea == null || e.LeftButton != MouseButtonState.Pressed) return;
        double t = TimeAt(e.GetPosition(_dragArea).X, _dragArea.ActualWidth);
        if (!_dragMoved && Math.Abs(t - from) / ViewSpan * _dragArea.ActualWidth < 3) return;
        _dragMoved = true;
        SelectionStart = Math.Min(from, t);
        SelectionEnd = Math.Max(from, t);
        Playhead = SelectionStart;
        UpdateOverlays();
        UpdateReadouts();
    }

    private void Area_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragFrom is not double from) return;
        _dragArea?.ReleaseMouseCapture();
        if (_dragMoved) SetSelection(SelectionStart, SelectionEnd);
        else
        {
            SelectionStart = SelectionEnd = 0;
            SetPlayhead(from);
            if (PanelOpen) BuildPanel();
        }
        _dragFrom = null;
        _dragArea = null;
    }

    private void UpdateOverlays()
    {
        foreach (var o in _overlays) UpdateOverlay(o);
        UpdateOverview();
    }

    private double X(double t, double width) => (t - ViewStart) / ViewSpan * width;

    private void UpdateOverlay(Canvas overlay)
    {
        overlay.Children.Clear();
        double w = overlay.ActualWidth, h = overlay.ActualHeight;
        if (w <= 0 || h <= 0) return;
        foreach (var m in File.Markers)
        {
            if (m.Time < ViewStart || m.Time > ViewStart + ViewSpan) continue;
            var line = new Border { Width = 1, Height = h, Opacity = 0.7 };
            line.SetResourceReference(Border.BackgroundProperty, "Brush.Amber");
            Canvas.SetLeft(line, X(m.Time, w));
            overlay.Children.Add(line);
        }
        if (HasSelection)
        {
            double x0 = Math.Max(0, X(SelectionStart, w)), x1 = Math.Min(w, X(SelectionEnd, w));
            if (x1 > x0)
            {
                var sel = new Border { Width = x1 - x0, Height = h, BorderThickness = new Thickness(1, 0, 1, 0) };
                sel.SetResourceReference(Border.BackgroundProperty, "Brush.Selection");
                sel.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
                Canvas.SetLeft(sel, x0);
                overlay.Children.Add(sel);
            }
        }
        if (Playhead >= ViewStart && Playhead <= ViewStart + ViewSpan)
        {
            var ph = new Border { Width = 2, Height = h };
            ph.SetResourceReference(Border.BackgroundProperty, "Brush.Playhead");
            Canvas.SetLeft(ph, X(Playhead, w) - 1);
            overlay.Children.Add(ph);
        }
    }

    private void BuildRuler()
    {
        _ruler.Children.Clear();
        double w = _ruler.ActualWidth;
        if (w <= 0) return;
        double[] steps = [0.01, 0.02, 0.05, 0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120];
        double step = steps.FirstOrDefault(s => s / ViewSpan * w >= 90, 300);
        double first = Math.Ceiling(ViewStart / step) * step;
        for (double t = first; t <= ViewStart + ViewSpan + 1e-9; t += step)
        {
            double x = X(t, w);
            var tick = new Border { Width = 1, Height = 7 };
            tick.SetResourceReference(Border.BackgroundProperty, "Brush.TextMuted");
            Canvas.SetLeft(tick, x);
            Canvas.SetTop(tick, 19);
            _ruler.Children.Add(tick);
            string label = step < 1 ? $"{t:0.00}s" : Tc.Short(t);
            var text = Ui.Text(label, muted: true, size: 10.5);
            Canvas.SetLeft(text, x + 3);
            Canvas.SetTop(text, 2);
            _ruler.Children.Add(text);
        }
        foreach (var m in File.Markers)
        {
            if (m.Time < ViewStart || m.Time > ViewStart + ViewSpan) continue;
            var flag = Ui.Icon(Ic.Flag, 11, "Brush.Amber", filled: true);
            flag.ToolTip = $"{m.Name} · {Tc.Clock(m.Time)}";
            Canvas.SetLeft(flag, X(m.Time, w) - 1);
            Canvas.SetTop(flag, 13);
            _ruler.Children.Add(flag);
        }
    }

    private void BuildOverview()
    {
        _overview.Children.Clear();
        var color = (Color)ColorConverter.ConvertFromString(File.Color);
        _overview.Children.Add(new WaveView
        {
            Sound = File.Style, Seed = File.Seed, Bpm = File.Bpm, Length = File.Length, From = 0, To = File.Length,
            Fill = new SolidColorBrush(Color.FromArgb(150, color.R, color.G, color.B)), Margin = new Thickness(0, 4, 0, 4), CentreLine = false,
        });
        _overviewWindow.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
        _overviewWindow.SetResourceReference(Border.BackgroundProperty, "Brush.Selection");
        _overview.Children.Add(_overviewWindow);
        UpdateOverview();
    }

    private void UpdateOverview()
    {
        double w = _overview.ActualWidth;
        if (w <= 0) return;
        _overviewWindow.Margin = new Thickness(ViewStart / File.Length * w, 0, 0, 0);
        _overviewWindow.Width = Math.Max(4, ViewSpan / File.Length * w);
        _overviewWindow.Visibility = ViewSpan >= File.Length - 0.0001 ? Visibility.Collapsed : Visibility.Visible;
    }

    // ===================== Transport and readouts =====================

    private FrameworkElement Transport()
    {
        var bar = new Border { Padding = new Thickness(18, 10, 18, 10), BorderThickness = new Thickness(0, 1, 0, 0) };
        bar.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        bar.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        var dock = new DockPanel();

        var readouts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        readouts.Children.Add(Readout("Start", _selStart));
        readouts.Children.Add(Readout("End", _selEnd));
        readouts.Children.Add(Readout("Duration", _selLength));
        readouts.Children.Add(Readout("View", _viewText));
        DockPanel.SetDock(readouts, Dock.Right);
        dock.Children.Add(readouts);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        buttons.Children.Add(TransportButton(Ic.Previous, "Go to start (Home)", () => SetPlayhead(0)));
        buttons.Children.Add(TransportButton(Ic.Stop, "Stop", () => Toaster.Soon("Playback")));
        buttons.Children.Add(TransportButton(Ic.Play, "Play (Space)", () => Toaster.Soon("Playback"), primary: true));
        buttons.Children.Add(TransportButton(Ic.Record, "Record", () => Toaster.Soon("Recording"), record: true));
        buttons.Children.Add(TransportButton(Ic.Next, "Go to end (End)", () => SetPlayhead(File.Length)));
        DockPanel.SetDock(buttons, Dock.Left);
        dock.Children.Add(buttons);

        _time.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Accent");
        _time.Margin = new Thickness(22, 0, 0, 0);
        dock.Children.Add(_time);
        bar.Child = dock;
        return bar;
    }

    private static FrameworkElement Readout(string label, TextBlock value)
    {
        var sp = new StackPanel { Margin = new Thickness(18, 0, 0, 0) };
        sp.Children.Add(Ui.Text(label.ToUpperInvariant(), muted: true, size: 10, weight: FontWeights.SemiBold));
        value.FontFamily = new FontFamily("Consolas");
        value.FontSize = 13.5;
        value.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        sp.Children.Add(value);
        return sp;
    }

    private static Button TransportButton(string glyph, string tip, Action click, bool primary = false, bool record = false)
    {
        var icon = Ui.Icon(glyph, primary ? 18 : 15, record ? "Brush.Danger" : null, filled: primary || record);
        if (primary) icon.SetResourceReference(TextBlock.ForegroundProperty, "Brush.AccentText");
        var b = new Button
        {
            Style = Ui.S(primary ? "PrimaryButton" : "BaseButton"), Content = icon, Width = primary ? 46 : 36, Height = 36, MinHeight = 36,
            Padding = new Thickness(0), Margin = new Thickness(0, 0, 4, 0), ToolTip = tip,
        };
        System.Windows.Automation.AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    private void UpdateReadouts()
    {
        _time.Text = Tc.Clock(Playhead);
        _selStart.Text = HasSelection ? Tc.Clock(SelectionStart) : "—";
        _selEnd.Text = HasSelection ? Tc.Clock(SelectionEnd) : "—";
        _selLength.Text = HasSelection ? Tc.Clock(SelectionEnd - SelectionStart) : "—";
        _viewText.Text = $"{Tc.Clock(ViewSpan)}";
    }

    // ===================== Properties panel =====================

    private void BuildPanel()
    {
        var sp = new StackPanel { Margin = new Thickness(18, 16, 18, 18) };
        var title = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        title.Children.Add(Ui.Icon(Ic.Pulse, 17, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 9, 0); DockPanel.SetDock(i, Dock.Left); }));
        title.Children.Add(Ui.Text(File.Name, size: 16, weight: FontWeights.Bold).Also(t => t.ToolTip = File.Name));
        sp.Children.Add(title);
        sp.Children.Add(Ui.Wrap(File.Description, muted: true, size: 12.5).Also(t => t.Margin = new Thickness(0, 0, 0, 10)));
        sp.Children.Add(Prop("Format", File.Format));
        sp.Children.Add(Prop("Sample rate", $"{File.SampleRate:N0} Hz"));
        sp.Children.Add(Prop("Bit depth", $"{File.BitDepth}-bit"));
        sp.Children.Add(Prop("Channels", File.ChannelsText));
        sp.Children.Add(Prop("Length", Tc.Clock(File.Length)));
        sp.Children.Add(Prop("Size", $"{File.SizeMb:0.0} MB"));

        sp.Children.Add(new TextBlock { Text = "SELECTION", Style = Ui.S("SectionLabel"), Margin = new Thickness(0, 18, 0, 6) });
        if (HasSelection)
        {
            sp.Children.Add(Prop("Start", Tc.Clock(SelectionStart)));
            sp.Children.Add(Prop("End", Tc.Clock(SelectionEnd)));
            sp.Children.Add(Prop("Duration", Tc.Clock(SelectionEnd - SelectionStart)));
        }
        else sp.Children.Add(Ui.Wrap("Drag across the waveform to select. Shift+click extends the selection.", muted: true, size: 12));

        sp.Children.Add(new TextBlock { Text = "EFFECTS", Style = Ui.S("SectionLabel"), Margin = new Thickness(0, 18, 0, 6) });
        var fx = new WrapPanel();
        foreach (var name in EffectNames)
        {
            var b = new Button { Style = Ui.S("GhostButton"), Content = name, Padding = new Thickness(10, 5, 10, 5), MinHeight = 28, Margin = new Thickness(0, 0, 6, 6), FontSize = 12, Tag = name };
            b.Click += (s, _) => Toaster.Soon(s);
            fx.Children.Add(b);
        }
        sp.Children.Add(fx);

        sp.Children.Add(new TextBlock { Text = "MARKERS", Style = Ui.S("SectionLabel"), Margin = new Thickness(0, 14, 0, 6) });
        foreach (var m in File.Markers)
        {
            var marker = m;
            var b = new Button { Style = Ui.S("BaseButton"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(-8, 0, -8, 0), MinHeight = 28 };
            var d = new DockPanel();
            d.Children.Add(Ui.Icon(Ic.Flag, 12, "Brush.Amber", filled: true).Also(x => { x.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(x, Dock.Left); }));
            d.Children.Add(Ui.Text(Tc.Clock(m.Time), muted: true, size: 11.5).Also(x => DockPanel.SetDock(x, Dock.Right)));
            d.Children.Add(Ui.Text(m.Name, size: 12.5));
            b.Content = d;
            b.Click += (_, _) => GoToMarker(marker);
            System.Windows.Automation.AutomationProperties.SetName(b, m.Name);
            sp.Children.Add(b);
        }
        _panel.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = sp, Focusable = false };
    }

    private static FrameworkElement Prop(string label, string value)
    {
        var d = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
        d.Children.Add(Ui.Text(label, muted: true, size: 12.5).Also(t => { t.Width = 96; DockPanel.SetDock(t, Dock.Left); }));
        d.Children.Add(Ui.Text(value, size: 12.5));
        return d;
    }
}
