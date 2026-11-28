using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WaveHawk.Models;
using Track = WaveHawk.Models.Track;
using WaveHawk.Services;

namespace WaveHawk.Views;

public enum MultitrackMode { Editor, Mixer }

public enum EditTool { Move, TimeSelection, Razor, Slip }

/// <summary>
/// The Multitrack page, laid out like Audition's Multitrack view: a toolbar, track headers with mute / solo / arm,
/// a timeline ruler with markers, clips with waveforms on the track lanes, a properties panel for the selected track
/// or clip, and the transport at the bottom. The Mixer view shows a channel strip per track with a fader and meter.
/// Nothing plays yet; selecting, mute/solo/arm, faders, zooming, markers and moving the playhead work.
/// </summary>
public sealed class MultitrackView : UserControl
{
    public const double TrackHeight = 88, HeaderWidth = 252, RulerHeight = 32, MaxCanvasWidth = 40000;
    public static readonly double[] ZoomSteps = [0.25, 0.5, 1, 2, 4, 8, 12, 16, 24, 32, 48, 64, 96, 128];

    public Session Session { get; private set; }
    public MultitrackMode Mode { get; private set; }
    public EditTool Tool { get; private set; } = EditTool.Move;
    public int SelectedTrackIndex { get; private set; }
    public Track SelectedTrack => Session.Tracks[SelectedTrackIndex];
    public Clip? SelectedClip { get; private set; }
    public double Playhead { get; private set; }
    public double PixelsPerSecond { get; private set; } = 4;
    public bool LoopOn { get; private set; }
    public bool PanelOpen { get; private set; } = true;

    public int HeaderCount => Math.Max(0, _headers.Children.Count - 1); // the last child is a spacer
    public int ClipViewCount { get; private set; }
    public int StripCount => _strips.Children.Count;
    public int RulerMarkerCount { get; private set; }

    private readonly Grid _content = new();
    private readonly Grid _editor = new();
    private readonly ScrollViewer _mixerHost = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    private readonly StackPanel _strips = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(18) };
    private readonly StackPanel _headers = new();
    private readonly ScrollViewer _headerScroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
    private readonly Canvas _ruler = new() { Height = RulerHeight, ClipToBounds = true };
    private readonly ScrollViewer _rulerScroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false };
    private readonly Canvas _lanes = new() { ClipToBounds = true };
    private readonly ScrollViewer _laneScroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
    private readonly Border _panel = new() { Width = 300, BorderThickness = new Thickness(1, 0, 0, 0) };
    private readonly Border _playheadLine = new() { Width = 2, IsHitTestVisible = false };
    private readonly Border _rulerHead = new() { Width = 2, IsHitTestVisible = false, Height = RulerHeight };
    private readonly TextBlock _time = new() { FontFamily = new FontFamily("Consolas"), FontSize = 26, FontWeight = FontWeights.SemiBold };
    private readonly TextBlock _timeSub = new() { FontSize = 11.5 };
    private readonly TextBlock _sessionTitle = new() { FontSize = 16, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _sessionInfo = new() { FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 1, 0, 0) };
    private readonly TextBlock _tempoText = new() { FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _zoomText = new() { FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, MinWidth = 66, TextAlignment = TextAlignment.Center };
    private Button? _loopButton;
    private Button? _sessionButton;
    private readonly Dictionary<EditTool, RadioButton> _toolRadios = [];
    private readonly Dictionary<MultitrackMode, RadioButton> _modeRadios = [];
    private bool _fitPending = true;

    public MultitrackView(Session session)
    {
        Session = session;
        SelectedTrackIndex = 0;

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.Children.Add(Toolbar().At(0, 0));

        // Content (editor or mixer) + properties panel
        var middle = new Grid();
        middle.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        middle.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        middle.Children.Add(_content.At(0));
        _panel.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        _panel.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        middle.Children.Add(_panel.At(1));
        root.Children.Add(middle.At(0, 1));
        root.Children.Add(Transport().At(0, 2));

        BuildEditorFrame();
        _mixerHost.Content = _strips;
        _mixerHost.SetResourceReference(BackgroundProperty, "Brush.Canvas");
        _content.Children.Add(_editor);

        Content = root;
        SetResourceReference(BackgroundProperty, "Brush.Bg");
        RefreshAll();
    }

    // ===================== Public actions (also used by the self-test) =====================

    public void SetSession(Session session)
    {
        if (session == Session) return;
        Session = session;
        SelectedTrackIndex = 0;
        SelectedClip = null;
        Playhead = 0;
        _fitPending = true;
        MainWindow.Instance?.SetCurrentSession(session);
        RefreshAll();
        if (_laneScroll.ViewportWidth > 0) ZoomToFit();
    }

    public void SelectTrack(int index)
    {
        SelectedTrackIndex = Math.Clamp(index, 0, Session.Tracks.Length - 1);
        if (SelectedClip != null && SelectedClip.Track != SelectedTrack) SelectedClip = null;
        RefreshAll();
    }

    public void SelectClip(Clip? clip)
    {
        SelectedClip = clip;
        if (clip != null) SelectedTrackIndex = Array.IndexOf(Session.Tracks, clip.Track);
        RefreshAll();
    }

    public void ToggleMute(int index) { var t = Session.Tracks[index]; t.Mute = !t.Mute; RefreshAll(); }

    public void ToggleSolo(int index)
    {
        var t = Session.Tracks[index];
        if (t.Kind == TrackKind.Master) return;
        t.Solo = !t.Solo;
        RefreshAll();
    }

    public void ToggleArm(int index)
    {
        var t = Session.Tracks[index];
        if (t.Kind is TrackKind.Bus or TrackKind.Master) return;
        t.Arm = !t.Arm;
        RefreshAll();
    }

    public void SetVolume(int index, double db)
    {
        Session.Tracks[index].Volume = Math.Clamp(Math.Round(db * 2) / 2, Fader.Min, Fader.Max);
        RefreshAll();
    }

    public void SetPan(int index, double pan)
    {
        Session.Tracks[index].Pan = Math.Clamp(Math.Round(pan), -100, 100);
        RefreshAll();
    }

    public void ResetMixer()
    {
        Session.ResetMixer();
        RefreshAll();
    }

    public void SetMode(MultitrackMode mode)
    {
        Mode = mode;
        if (_modeRadios.TryGetValue(mode, out var r)) r.IsChecked = true;
        _content.Children.Clear();
        _content.Children.Add(mode == MultitrackMode.Editor ? _editor : _mixerHost);
        RefreshAll();
    }

    public void SetTool(EditTool tool)
    {
        Tool = tool;
        if (_toolRadios.TryGetValue(tool, out var r)) r.IsChecked = true;
    }

    public void SetPanel(bool open)
    {
        PanelOpen = open;
        _panel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (open) BuildPanel();
    }

    public void SetPlayhead(double seconds)
    {
        Playhead = Math.Clamp(seconds, 0, Session.Length);
        PlaceTransport();
    }

    public void NextMarker()
    {
        var m = Session.Markers.Where(x => x.Time > Playhead + 0.001).OrderBy(x => x.Time).FirstOrDefault();
        SetPlayhead(m?.Time ?? Session.Length);
        ScrollToPlayhead();
    }

    public void PreviousMarker()
    {
        var m = Session.Markers.Where(x => x.Time < Playhead - 0.001).OrderByDescending(x => x.Time).FirstOrDefault();
        SetPlayhead(m?.Time ?? 0);
        ScrollToPlayhead();
    }

    public void ToggleLoop()
    {
        LoopOn = !LoopOn;
        UpdateLoopButton();
    }

    public double MaxZoom => Math.Min(ZoomSteps[^1], MaxCanvasWidth / Math.Max(1, Session.Length));
    public double FitZoom => Math.Max(0.05, ((_laneScroll.ViewportWidth > 0 ? _laneScroll.ViewportWidth : 1000) - 40) / Session.Length);
    public double MinZoom => Math.Min(ZoomSteps[0], FitZoom);

    public void ZoomIn()
    {
        double next = ZoomSteps.FirstOrDefault(z => z > PixelsPerSecond * 1.01, ZoomSteps[^1]);
        SetZoom(next);
    }

    public void ZoomOut()
    {
        double next = ZoomSteps.AsEnumerable().Reverse().FirstOrDefault(z => z < PixelsPerSecond * 0.99, MinZoom);
        SetZoom(Math.Max(next, MinZoom));
    }

    public void ZoomToFit()
    {
        _fitPending = false;
        SetZoom(FitZoom);
        _laneScroll.ScrollToHorizontalOffset(0);
    }

    public void SetZoom(double pps)
    {
        PixelsPerSecond = Math.Clamp(pps, MinZoom, MaxZoom);
        BuildLanes();
        BuildRuler();
        PlaceTransport();
        UpdateZoomText();
        ScrollToPlayhead();
    }

    /// <summary>Clips that would be heard (their track is audible).</summary>
    public int AudibleClipCount => Session.Tracks.Where(Session.IsAudible).Sum(t => t.Clips.Length);

    // ===================== Building =====================

    private void RefreshAll()
    {
        _sessionTitle.Text = Session.Title;
        _sessionInfo.Text = $"{Session.FileName} · {Session.FormatText} · {Session.TracksText}";
        _tempoText.Text = Session.Kind == SessionKind.Song
            ? $"{Session.Bpm:0} BPM   {Session.BeatsPerBar}/4   {Session.Key}"
            : $"{Session.KindText}   {Tc.Short(Session.Length)}";
        BuildHeaders();
        BuildLanes();
        BuildRuler();
        if (Mode == MultitrackMode.Mixer) BuildMixer();
        if (PanelOpen) BuildPanel();
        PlaceTransport();
        UpdateZoomText();
        UpdateLoopButton();
    }

    private FrameworkElement Toolbar()
    {
        var bar = new Border { Padding = new Thickness(16, 10, 16, 10), BorderThickness = new Thickness(0, 0, 0, 1) };
        bar.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        bar.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        var dock = new DockPanel();

        // Right: zoom, Editor/Mixer, panel
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(SmallButton(Ic.ZoomOut, "Zoom out (−)", ZoomOut));
        _zoomText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        right.Children.Add(_zoomText);
        right.Children.Add(SmallButton(Ic.ZoomIn, "Zoom in (+)", ZoomIn));
        right.Children.Add(SmallButton(Ic.Fit, "Zoom to fit the session", ZoomToFit));
        right.Children.Add(Ui.Separator());
        foreach (var (mode, glyph, label) in new[] { (MultitrackMode.Editor, Ic.Layers, "Editor"), (MultitrackMode.Mixer, Ic.Mixer, "Mixer") })
        {
            var r = Segment(glyph, label, "MtMode", mode == Mode);
            var m = mode;
            r.Checked += (_, _) => { if (Mode != m) SetMode(m); };
            _modeRadios[mode] = r;
            right.Children.Add(r);
        }
        right.Children.Add(Ui.Separator());
        right.Children.Add(SmallButton(Ic.PanelRight, "Show or hide the properties panel", () => SetPanel(!PanelOpen)));
        DockPanel.SetDock(right, Dock.Right);
        dock.Children.Add(right);

        // Left: session picker, info, tools
        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var pickerRow = new StackPanel { Orientation = Orientation.Horizontal };
        pickerRow.Children.Add(Ui.Icon(Ic.Layers, 17, "Brush.Accent").Also(i => i.Margin = new Thickness(0, 0, 9, 0)));
        _sessionTitle.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        pickerRow.Children.Add(_sessionTitle);
        pickerRow.Children.Add(Ui.Icon(Ic.ChevronDown, 11, "Brush.TextMuted").Also(i => i.Margin = new Thickness(8, 2, 0, 0)));
        _sessionButton = new Button { Style = Ui.S("BaseButton"), Content = pickerRow, Padding = new Thickness(10, 6, 10, 6), ToolTip = "Switch session" };
        System.Windows.Automation.AutomationProperties.SetName(_sessionButton, "Switch session");
        _sessionButton.Click += (_, _) => SessionMenu();
        left.Children.Add(_sessionButton);
        _sessionInfo.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        left.Children.Add(_sessionInfo);
        left.Children.Add(Ui.Separator().Also(s => s.Margin = new Thickness(14, 6, 10, 6)));
        foreach (var (tool, glyph, tip) in new[]
        {
            (EditTool.Move, Ic.Cursor, "Move tool (V)"), (EditTool.TimeSelection, Ic.Select, "Time selection tool (T)"),
            (EditTool.Razor, Ic.Cut, "Razor tool (R): split clips"), (EditTool.Slip, Ic.Hand, "Slip tool (Y): move audio inside a clip"),
        })
        {
            var r = Segment(glyph, null, "MtTool", tool == Tool);
            r.ToolTip = tip;
            System.Windows.Automation.AutomationProperties.SetName(r, tip);
            var t = tool;
            r.Checked += (_, _) => Tool = t;
            _toolRadios[tool] = r;
            left.Children.Add(r);
        }
        left.Children.Add(Ui.Separator());
        left.Children.Add(Ui.ToolButton("Undo", Ic.Undo, "Undo (Ctrl+Z)"));
        left.Children.Add(Ui.ToolButton("Redo", Ic.Redo, "Redo (Ctrl+Shift+Z)"));
        left.Children.Add(Ui.ToolButton("Adding tracks", Ic.Add, "Add a track"));
        dock.Children.Add(left);
        bar.Child = dock;
        return bar;
    }

    private void SessionMenu()
    {
        var menu = new ContextMenu { PlacementTarget = _sessionButton, Placement = PlacementMode.Bottom };
        foreach (var s in SampleSessions.All)
        {
            var target = s;
            var item = new MenuItem { Header = $"{s.Title}   ({s.KindText}, {Tc.Short(s.Length)})", IsChecked = s == Session };
            item.Click += (_, _) => SetSession(target);
            menu.Items.Add(item);
        }
        menu.Items.Add(new Separator());
        var open = new MenuItem { Header = "Open a session…" };
        open.Click += (_, _) => Toaster.Soon("Opening your own sessions");
        menu.Items.Add(open);
        menu.IsOpen = true;
    }

    private static Button SmallButton(string glyph, string tip, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), Content = Ui.Icon(glyph, 15), Padding = new Thickness(7), MinHeight = 32, MinWidth = 32, ToolTip = tip };
        System.Windows.Automation.AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>A compact segmented choice (tools, Editor/Mixer).</summary>
    private static RadioButton Segment(string glyph, string? label, string group, bool isChecked)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(Ui.Icon(glyph, 14));
        if (label != null) row.Children.Add(new TextBlock { Text = label, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        var r = new RadioButton { Style = Ui.S("ChipRadio"), GroupName = group, Content = row, IsChecked = isChecked, Margin = new Thickness(0, 0, 6, 0), Padding = new Thickness(0) };
        if (label != null) System.Windows.Automation.AutomationProperties.SetName(r, label);
        return r;
    }

    private void BuildEditorFrame()
    {
        _editor.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(HeaderWidth) });
        _editor.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _editor.RowDefinitions.Add(new RowDefinition { Height = new GridLength(RulerHeight) });
        _editor.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var corner = new Border { BorderThickness = new Thickness(0, 0, 1, 1), Padding = new Thickness(14, 0, 8, 0) };
        corner.SetResourceReference(Border.BackgroundProperty, "Brush.Ruler");
        corner.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        corner.Child = Ui.Text("TRACKS", muted: true, size: 11, weight: FontWeights.SemiBold);
        _editor.Children.Add(corner.At(0, 0));

        _ruler.SetResourceReference(Panel.BackgroundProperty, "Brush.Ruler");
        _ruler.MouseLeftButtonDown += (_, e) => { SetPlayhead(e.GetPosition(_ruler).X / PixelsPerSecond); e.Handled = true; };
        _ruler.Cursor = Cursors.Hand;
        _rulerScroll.Content = _ruler;
        var rulerBorder = new Border { BorderThickness = new Thickness(0, 0, 0, 1), Child = _rulerScroll };
        rulerBorder.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        _editor.Children.Add(rulerBorder.At(1, 0));

        _headerScroll.Content = _headers;
        _headerScroll.PreviewMouseWheel += (_, e) => { _laneScroll.ScrollToVerticalOffset(_laneScroll.VerticalOffset - e.Delta / 2.0); e.Handled = true; };
        var headerBorder = new Border { BorderThickness = new Thickness(0, 0, 1, 0), Child = _headerScroll };
        headerBorder.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        headerBorder.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        _editor.Children.Add(headerBorder.At(0, 1));

        _lanes.SetResourceReference(Panel.BackgroundProperty, "Brush.Editor");
        _lanes.MouseLeftButtonDown += Lanes_MouseDown;
        _laneScroll.Content = _lanes;
        _laneScroll.ScrollChanged += (_, _) =>
        {
            _rulerScroll.ScrollToHorizontalOffset(_laneScroll.HorizontalOffset);
            _headerScroll.ScrollToVerticalOffset(_laneScroll.VerticalOffset);
        };
        _laneScroll.SizeChanged += (_, _) =>
        {
            if (_fitPending && _laneScroll.ViewportWidth > 0) ZoomToFit();
        };
        _laneScroll.PreviewMouseWheel += (_, e) =>
        {
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) { if (e.Delta > 0) ZoomIn(); else ZoomOut(); e.Handled = true; }
            else if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)) { _laneScroll.ScrollToHorizontalOffset(_laneScroll.HorizontalOffset - e.Delta); e.Handled = true; }
        };
        _editor.Children.Add(_laneScroll.At(1, 1));

        _playheadLine.SetResourceReference(Border.BackgroundProperty, "Brush.Playhead");
        _rulerHead.SetResourceReference(Border.BackgroundProperty, "Brush.Playhead");
    }

    private void Lanes_MouseDown(object sender, MouseButtonEventArgs e)
    {
        var p = e.GetPosition(_lanes);
        int row = (int)(p.Y / TrackHeight);
        if (row >= 0 && row < Session.Tracks.Length)
        {
            SelectedTrackIndex = row;
            SelectedClip = null;
        }
        Playhead = Math.Clamp(p.X / PixelsPerSecond, 0, Session.Length);
        RefreshAll();
    }

    private void BuildHeaders()
    {
        _headers.Children.Clear();
        for (int i = 0; i < Session.Tracks.Length; i++)
        {
            var t = Session.Tracks[i];
            int index = i;
            bool selected = i == SelectedTrackIndex;
            var cell = new Border { Height = TrackHeight, BorderThickness = new Thickness(0, 0, 0, 1), Cursor = Cursors.Hand };
            cell.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            cell.SetResourceReference(Border.BackgroundProperty, selected ? "Brush.RowSelected" : "Brush.Surface");
            cell.MouseLeftButtonDown += (_, _) => SelectTrack(index);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.Children.Add(new Border { Background = Ui.Hex(t.Color) }.At(0));

            var body = new StackPanel { Margin = new Thickness(12, 9, 10, 6) };
            var top = new DockPanel();
            top.Children.Add(Ui.Icon(GlyphFor(t), 13, "Brush.TextMuted").Also(x => { x.Margin = new Thickness(0, 0, 7, 0); DockPanel.SetDock(x, Dock.Left); }));
            top.Children.Add(Ui.Text(Tc.Db(t.Volume), muted: true, size: 11).Also(x => DockPanel.SetDock(x, Dock.Right)));
            top.Children.Add(Ui.Text(t.Name, size: 13.5, weight: FontWeights.SemiBold));
            body.Children.Add(top);
            body.Children.Add(Ui.Text(t.Kind == TrackKind.Master ? t.Output : $"{t.KindText} → {t.Output}", muted: true, size: 11).Also(x => x.Margin = new Thickness(0, 2, 0, 7)));

            var buttons = new StackPanel { Orientation = Orientation.Horizontal };
            buttons.Children.Add(Msr("M", t.Mute, "Brush.Amber", $"Mute {t.Name}", () => ToggleMute(index)));
            if (t.Kind != TrackKind.Master) buttons.Children.Add(Msr("S", t.Solo, "Brush.Positive", $"Solo {t.Name}", () => ToggleSolo(index)));
            if (t.Kind is TrackKind.Audio or TrackKind.Instrument) buttons.Children.Add(Msr("R", t.Arm, "Brush.Danger", $"Arm {t.Name} for recording", () => ToggleArm(index)));
            var pan = Ui.Text($"Pan {Tc.Pan(t.Pan)}", muted: true, size: 11).Also(x => x.Margin = new Thickness(8, 0, 0, 0));
            buttons.Children.Add(pan);
            if (!Session.IsAudible(t))
                buttons.Children.Add(Ui.Icon(Ic.SpeakerMute, 13, "Brush.TextMuted").Also(x => { x.Margin = new Thickness(8, 0, 0, 0); x.ToolTip = "Not heard (muted, or another track is soloed)"; }));
            body.Children.Add(buttons);
            grid.Children.Add(body.At(1));
            cell.Child = grid;
            _headers.Children.Add(cell);
        }
        // Room for the horizontal scroll bar under the lanes
        _headers.Children.Add(new Border { Height = SystemParameters.HorizontalScrollBarHeight + 2 });
    }

    public static string GlyphFor(Track t) => t.Kind switch
    {
        TrackKind.Instrument => Ic.Keyboard,
        TrackKind.Bus => Ic.Merge,
        TrackKind.Master => Ic.Speaker,
        _ => t.Stereo ? Ic.Pulse : Ic.Mic,
    };

    /// <summary>The little Mute / Solo / Arm buttons.</summary>
    private static Button Msr(string letter, bool on, string onBrush, string tip, Action click)
    {
        var text = new TextBlock { Text = letter, FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
        var b = new Button
        {
            Style = Ui.S("BaseButton"), Content = text, Width = 26, Height = 22, MinHeight = 22, Padding = new Thickness(0),
            Margin = new Thickness(0, 0, 5, 0), ToolTip = tip, BorderThickness = new Thickness(1),
        };
        if (on)
        {
            b.SetResourceReference(BackgroundProperty, onBrush);
            text.Foreground = Brushes.White;
        }
        else
        {
            b.SetResourceReference(BackgroundProperty, "Brush.SurfaceAlt");
            text.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        }
        System.Windows.Automation.AutomationProperties.SetName(b, tip);
        b.Click += (_, e) => { click(); e.Handled = true; };
        return b;
    }

    private double CanvasWidth => Session.Length * PixelsPerSecond + 160;

    private void BuildLanes()
    {
        _lanes.Children.Clear();
        double width = CanvasWidth;
        double height = Session.Tracks.Length * TrackHeight;
        _lanes.Width = width;
        _lanes.Height = height;

        // Lane backgrounds
        for (int i = 0; i < Session.Tracks.Length; i++)
        {
            var lane = new Border { Width = width, Height = TrackHeight, BorderThickness = new Thickness(0, 0, 0, 1) };
            lane.SetResourceReference(Border.BackgroundProperty, i == SelectedTrackIndex ? "Brush.RowSelected" : i % 2 == 0 ? "Brush.Editor" : "Brush.EditorAlt");
            lane.SetResourceReference(Border.BorderBrushProperty, "Brush.GridLine");
            if (i == SelectedTrackIndex) lane.Opacity = 0.6;
            Canvas.SetTop(lane, i * TrackHeight);
            _lanes.Children.Add(lane);
        }

        // Grid lines (bars for songs, time otherwise)
        foreach (var (x, strong) in GridLines())
        {
            var line = new Border { Width = 1, Height = height, Opacity = strong ? 0.9 : 0.45, IsHitTestVisible = false };
            line.SetResourceReference(Border.BackgroundProperty, "Brush.GridLine");
            Canvas.SetLeft(line, x);
            _lanes.Children.Add(line);
        }

        // Marker lines
        foreach (var m in Session.Markers)
        {
            var line = new Border { Width = 1, Height = height, Opacity = 0.55, IsHitTestVisible = false };
            line.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
            Canvas.SetLeft(line, m.Time * PixelsPerSecond);
            _lanes.Children.Add(line);
        }

        // Clips
        ClipViewCount = 0;
        for (int i = 0; i < Session.Tracks.Length; i++)
        {
            var t = Session.Tracks[i];
            bool audible = Session.IsAudible(t);
            foreach (var c in t.Clips)
            {
                var view = ClipView(c, audible);
                Canvas.SetLeft(view, c.Start * PixelsPerSecond);
                Canvas.SetTop(view, i * TrackHeight + 5);
                _lanes.Children.Add(view);
                ClipViewCount++;
            }
        }

        _playheadLine.Height = height;
        _lanes.Children.Add(_playheadLine);
    }

    /// <summary>Where to draw grid lines: (x, strong). Bars (every 1, 2, 4… bars) for songs, seconds otherwise.</summary>
    private IEnumerable<(double X, bool Strong)> GridLines()
    {
        if (Session.Kind == SessionKind.Song)
        {
            double barPx = Session.BarLength * PixelsPerSecond;
            int every = 1;
            while (barPx * every < 40) every *= 2;
            int bars = (int)(Session.Length / Session.BarLength) + 1;
            for (int b = 0; b <= bars; b += every) yield return (b * barPx, b % (every * 4) == 0);
        }
        else
        {
            double step = TimeStep();
            for (double s = 0; s <= Session.Length + 0.001; s += step) yield return (s * PixelsPerSecond, true);
        }
    }

    /// <summary>Seconds between ruler labels so they're at least ~80 px apart.</summary>
    private double TimeStep()
    {
        double[] steps = [0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 900];
        return steps.FirstOrDefault(s => s * PixelsPerSecond >= 80, 1800);
    }

    private FrameworkElement ClipView(Clip c, bool audible)
    {
        var color = (Color)ColorConverter.ConvertFromString(c.Track.Color);
        double w = Math.Max(4, c.Length * PixelsPerSecond);
        bool selected = c == SelectedClip;
        var body = new Border
        {
            Width = w, Height = TrackHeight - 10, CornerRadius = new CornerRadius(5), ClipToBounds = true,
            Background = new SolidColorBrush(Color.FromArgb(52, color.R, color.G, color.B)),
            BorderBrush = new SolidColorBrush(color), BorderThickness = new Thickness(selected ? 2 : 1),
            Opacity = audible ? 1 : 0.38, Cursor = Cursors.Hand,
            ToolTip = $"{c.Name}\n{c.Source}\n{Tc.Clock(c.Start)} to {Tc.Clock(c.End)} ({Tc.Short(c.Length)})",
        };
        if (selected) body.SetResourceReference(Border.BorderBrushProperty, "Brush.Text");
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(18) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        var head = new Border { Background = new SolidColorBrush(Color.FromArgb(selected ? (byte)255 : (byte)215, color.R, color.G, color.B)) };
        if (w > 30)
        {
            var name = new TextBlock
            {
                Text = c.Name, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White,
                Margin = new Thickness(6, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
            };
            head.Child = name;
        }
        grid.Children.Add(head.At(0, 0));
        var wave = new WaveView
        {
            Sound = c.Style, Seed = c.Seed, Bpm = Session.Bpm, Length = c.Length, From = 0, To = c.Length,
            Fill = new SolidColorBrush(color), Scale = Math.Pow(10, c.Gain / 20), Margin = new Thickness(0, 3, 0, 3),
        };
        grid.Children.Add(wave.At(0, 1));
        // Fades: a soft triangle at each end
        if (c.FadeIn > 0) grid.Children.Add(FadeShape(c.FadeIn * PixelsPerSecond, true).At(0, 1));
        if (c.FadeOut > 0) grid.Children.Add(FadeShape(c.FadeOut * PixelsPerSecond, false).At(0, 1));
        body.Child = grid;
        body.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            if (Tool == EditTool.Razor) { Toaster.Soon("Splitting clips with the razor"); }
            else if (Tool == EditTool.Slip) { Toaster.Soon("Slip editing"); }
            Playhead = Math.Clamp(c.Start + e.GetPosition(body).X / PixelsPerSecond, 0, Session.Length);
            SelectClip(c);
        };
        System.Windows.Automation.AutomationProperties.SetName(body, c.Name);
        return body;
    }

    private static FrameworkElement FadeShape(double width, bool fadeIn)
    {
        var path = new System.Windows.Shapes.Path
        {
            Width = Math.Max(2, width), Stretch = Stretch.Fill, IsHitTestVisible = false, Opacity = 0.35,
            HorizontalAlignment = fadeIn ? HorizontalAlignment.Left : HorizontalAlignment.Right,
            Data = Geometry.Parse(fadeIn ? "M0,0 L1,0 L0,1 Z" : "M0,0 L1,0 L1,1 Z"),
        };
        path.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Brush.Canvas");
        return path;
    }

    private void BuildRuler()
    {
        _ruler.Children.Clear();
        _ruler.Width = CanvasWidth;
        RulerMarkerCount = 0;
        if (Session.Kind == SessionKind.Song)
        {
            double barPx = Session.BarLength * PixelsPerSecond;
            int every = 1;
            while (barPx * every < 40) every *= 2;
            int bars = (int)(Session.Length / Session.BarLength) + 1;
            for (int b = 0; b <= bars; b += every) AddTick(b * barPx, (b + 1).ToString());
        }
        else
        {
            double step = TimeStep();
            for (double s = 0; s <= Session.Length + 0.001; s += step) AddTick(s * PixelsPerSecond, Tc.Short(s));
        }
        foreach (var m in Session.Markers)
        {
            var flag = new Border { CornerRadius = new CornerRadius(0, 4, 4, 0), Padding = new Thickness(5, 0, 6, 0), Height = 14, Cursor = Cursors.Hand, ToolTip = $"{m.Name} · {Tc.Clock(m.Time)}" };
            flag.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
            flag.Child = new TextBlock { Text = m.Name, FontSize = 10, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center }
                .Also(t => t.SetResourceReference(TextBlock.ForegroundProperty, "Brush.AccentText"));
            var marker = m;
            flag.MouseLeftButtonDown += (_, e) => { SetPlayhead(marker.Time); e.Handled = true; };
            Canvas.SetLeft(flag, m.Time * PixelsPerSecond);
            Canvas.SetTop(flag, RulerHeight - 15);
            _ruler.Children.Add(flag);
            RulerMarkerCount++;
        }
        _ruler.Children.Add(_rulerHead);
    }

    private void AddTick(double x, string label)
    {
        var tick = new Border { Width = 1, Height = 8, IsHitTestVisible = false };
        tick.SetResourceReference(Border.BackgroundProperty, "Brush.TextMuted");
        Canvas.SetLeft(tick, x);
        Canvas.SetTop(tick, 0);
        _ruler.Children.Add(tick);
        var text = Ui.Text(label, muted: true, size: 10.5);
        text.IsHitTestVisible = false;
        Canvas.SetLeft(text, x + 4);
        Canvas.SetTop(text, 1);
        _ruler.Children.Add(text);
    }

    private void PlaceTransport()
    {
        double x = Playhead * PixelsPerSecond;
        Canvas.SetLeft(_playheadLine, x - 1);
        Canvas.SetLeft(_rulerHead, x - 1);
        _time.Text = Tc.Clock(Playhead);
        _timeSub.Text = Session.Kind == SessionKind.Song
            ? Tc.Bars(Playhead, Session.Bpm, Session.BeatsPerBar)
            : (Session.Markers.LastOrDefault(m => m.Time <= Playhead + 0.001)?.Name ?? "Start");
    }

    private void ScrollToPlayhead()
    {
        double x = Playhead * PixelsPerSecond;
        double vw = _laneScroll.ViewportWidth;
        if (vw <= 0) return;
        if (x < _laneScroll.HorizontalOffset || x > _laneScroll.HorizontalOffset + vw - 40)
            _laneScroll.ScrollToHorizontalOffset(Math.Max(0, x - vw / 3));
    }

    private void UpdateZoomText()
    {
        double visible = (_laneScroll.ViewportWidth > 0 ? _laneScroll.ViewportWidth : 1000) / PixelsPerSecond;
        _zoomText.Text = visible >= 60 ? $"{visible / 60:0.#} min" : $"{visible:0.#} s";
        _zoomText.ToolTip = "How much of the session fits in the window";
    }

    // ===================== Transport =====================

    private FrameworkElement Transport()
    {
        var bar = new Border { Padding = new Thickness(18, 10, 18, 10), BorderThickness = new Thickness(0, 1, 0, 0) };
        bar.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        bar.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        var dock = new DockPanel();

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _tempoText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        right.Children.Add(Ui.Icon(Ic.Timer, 14, "Brush.TextMuted").Also(i => i.Margin = new Thickness(0, 0, 7, 0)));
        right.Children.Add(_tempoText);
        right.Children.Add(Ui.Separator());
        right.Children.Add(Ui.ToolButton("The metronome", Ic.Music, "Metronome"));
        right.Children.Add(Ui.ToolButton("Snapping", Ic.Grid, "Snap to bars and clips"));
        DockPanel.SetDock(right, Dock.Right);
        dock.Children.Add(right);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        buttons.Children.Add(TransportButton(Ic.Previous, "Go to start (Home)", () => { SetPlayhead(0); ScrollToPlayhead(); }));
        buttons.Children.Add(TransportButton(Ic.Rewind, "Previous marker", PreviousMarker));
        buttons.Children.Add(TransportButton(Ic.Stop, "Stop", () => Toaster.Soon("Playback")));
        buttons.Children.Add(TransportButton(Ic.Play, "Play (Space)", () => Toaster.Soon("Playback"), primary: true));
        buttons.Children.Add(TransportButton(Ic.Record, "Record (Shift+Space)", () => Toaster.Soon("Recording"), record: true));
        buttons.Children.Add(TransportButton(Ic.FastForward, "Next marker", NextMarker));
        buttons.Children.Add(TransportButton(Ic.Next, "Go to end (End)", () => { SetPlayhead(Session.Length); ScrollToPlayhead(); }));
        _loopButton = TransportButton(Ic.Loop, "Loop playback (L)", ToggleLoop);
        buttons.Children.Add(_loopButton);
        DockPanel.SetDock(buttons, Dock.Left);
        dock.Children.Add(buttons);

        var time = new StackPanel { Margin = new Thickness(24, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        _time.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Accent");
        _timeSub.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        time.Children.Add(_time);
        time.Children.Add(_timeSub);
        dock.Children.Add(time);
        bar.Child = dock;
        return bar;
    }

    private static Button TransportButton(string glyph, string tip, Action click, bool primary = false, bool record = false)
    {
        var icon = Ui.Icon(glyph, primary ? 18 : 15, record ? "Brush.Danger" : null, filled: primary || record);
        var b = new Button
        {
            Style = Ui.S(primary ? "PrimaryButton" : "BaseButton"), Content = icon, Width = primary ? 46 : 36, Height = 36, MinHeight = 36,
            Padding = new Thickness(0), Margin = new Thickness(0, 0, 4, 0), ToolTip = tip,
        };
        if (primary) icon.SetResourceReference(TextBlock.ForegroundProperty, "Brush.AccentText");
        System.Windows.Automation.AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    private void UpdateLoopButton()
    {
        if (_loopButton == null) return;
        if (LoopOn) _loopButton.SetResourceReference(BackgroundProperty, "Brush.AccentSoft");
        else _loopButton.Background = Brushes.Transparent;
        if (_loopButton.Content is TextBlock icon)
        {
            if (LoopOn) icon.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Accent");
            else icon.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        }
    }

    // ===================== Properties panel =====================

    private void BuildPanel()
    {
        var sp = new StackPanel { Margin = new Thickness(18, 16, 18, 18) };
        if (SelectedClip is Clip c)
        {
            sp.Children.Add(PanelTitle(Ic.Pulse, "Clip", c.Name, c.Track.Color));
            sp.Children.Add(Prop("Track", c.Track.Name));
            sp.Children.Add(Prop("Source file", c.Source));
            sp.Children.Add(Prop("Starts", Tc.Clock(c.Start)));
            sp.Children.Add(Prop("Ends", Tc.Clock(c.End)));
            sp.Children.Add(Prop("Length", Tc.Clock(c.Length)));
            sp.Children.Add(Prop("Clip gain", Tc.Db(c.Gain)));
            sp.Children.Add(Prop("Fade in / out", $"{c.FadeIn:0.#} s / {c.FadeOut:0.#} s"));
            var actions = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
            actions.Children.Add(Ui.SoonButton("Splitting clips", Ic.Cut, "Split").Also(b => b.Margin = new Thickness(0, 0, 6, 6)));
            actions.Children.Add(Ui.SoonButton("Clip effects", Ic.Effects, "Effects").Also(b => b.Margin = new Thickness(0, 0, 6, 6)));
            var edit = new Button { Style = Ui.S("GhostButton"), Margin = new Thickness(0, 0, 6, 6), ToolTip = "Open the source file in the Waveform editor" };
            edit.Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { Ui.Icon(Ic.Pulse, 15).Also(i => i.Margin = new Thickness(0, 0, 7, 0)), new TextBlock { Text = "Edit file", VerticalAlignment = VerticalAlignment.Center } } };
            edit.Click += (_, _) => MainWindow.Instance?.OpenFile(SampleSessions.Files.FirstOrDefault(f => f.Style == c.Style) ?? SampleSessions.Files[0]);
            actions.Children.Add(edit);
            sp.Children.Add(actions);
        }
        else
        {
            var t = SelectedTrack;
            sp.Children.Add(PanelTitle(GlyphFor(t), t.KindText.ToUpperInvariant(), t.Name, t.Color));
            if (t.Kind is TrackKind.Audio or TrackKind.Instrument) sp.Children.Add(Prop("Input", t.Input));
            sp.Children.Add(Prop("Output", t.Output));
            sp.Children.Add(Prop("Volume", Tc.Db(t.Volume)));
            sp.Children.Add(Prop("Pan", Tc.Pan(t.Pan)));
            sp.Children.Add(Prop("Clips", t.Clips.Length.ToString()));
            sp.Children.Add(Prop("Heard", Session.IsAudible(t) ? "Yes" : t.Mute ? "No (muted)" : "No (another track is soloed)"));

            sp.Children.Add(new TextBlock { Text = "EFFECTS RACK", Style = Ui.S("SectionLabel"), Margin = new Thickness(0, 16, 0, 8) });
            int n = 1;
            foreach (var fx in t.Effects)
            {
                var row = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 0, 5) };
                row.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
                var d = new DockPanel();
                d.Children.Add(Ui.Text(n++.ToString(), muted: true, size: 11).Also(x => { x.Width = 16; DockPanel.SetDock(x, Dock.Left); }));
                d.Children.Add(Ui.Icon(Ic.CheckCircle, 13, "Brush.Positive", filled: true).Also(x => { DockPanel.SetDock(x, Dock.Right); x.ToolTip = "On"; }));
                d.Children.Add(Ui.Text(fx, size: 12.5));
                row.Child = d;
                sp.Children.Add(row);
            }
            if (t.Effects.Length == 0) sp.Children.Add(Ui.Text("No effects yet.", muted: true, size: 12));
            sp.Children.Add(Ui.SoonButton("Adding effects", Ic.Add, "Add effect").Also(b => { b.Margin = new Thickness(0, 6, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Left; }));
        }

        sp.Children.Add(new TextBlock { Text = "SESSION", Style = Ui.S("SectionLabel"), Margin = new Thickness(0, 22, 0, 8) });
        sp.Children.Add(Prop("Format", Session.FormatText));
        if (Session.Kind == SessionKind.Song) sp.Children.Add(Prop("Tempo & key", $"{Session.Bpm:0} BPM · {Session.Key}"));
        sp.Children.Add(Prop("Length", Tc.Short(Session.Length)));
        sp.Children.Add(Prop("Tracks / clips", $"{Session.Tracks.Length} / {Session.ClipCount}"));

        sp.Children.Add(new TextBlock { Text = "MARKERS", Style = Ui.S("SectionLabel"), Margin = new Thickness(0, 22, 0, 6) });
        foreach (var m in Session.Markers)
        {
            var marker = m;
            var b = new Button { Style = Ui.S("BaseButton"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(-8, 0, -8, 0), MinHeight = 28 };
            var d = new DockPanel();
            d.Children.Add(Ui.Icon(Ic.Flag, 12, "Brush.Accent", filled: true).Also(x => { x.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(x, Dock.Left); }));
            d.Children.Add(Ui.Text(Tc.Clock(m.Time), muted: true, size: 11.5).Also(x => DockPanel.SetDock(x, Dock.Right)));
            d.Children.Add(Ui.Text(m.Name, size: 12.5));
            b.Content = d;
            b.Click += (_, _) => { SetPlayhead(marker.Time); ScrollToPlayhead(); };
            System.Windows.Automation.AutomationProperties.SetName(b, m.Name);
            sp.Children.Add(b);
        }
        _panel.Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = sp, Focusable = false };
    }

    private static FrameworkElement PanelTitle(string glyph, string kind, string title, string color)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
        var top = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
        top.Children.Add(Ui.Dot(color, 9).Also(d => d.Margin = new Thickness(0, 0, 8, 0)));
        top.Children.Add(new TextBlock { Text = kind.ToUpperInvariant(), Style = Ui.S("SectionLabel"), Margin = new Thickness(0) });
        sp.Children.Add(top);
        var row = new DockPanel();
        row.Children.Add(Ui.Icon(glyph, 17, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 9, 0); DockPanel.SetDock(i, Dock.Left); }));
        row.Children.Add(Ui.Text(title, size: 17, weight: FontWeights.Bold));
        sp.Children.Add(row);
        return sp;
    }

    private static FrameworkElement Prop(string label, string value)
    {
        var d = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
        d.Children.Add(Ui.Text(label, muted: true, size: 12.5).Also(t => { t.Width = 104; DockPanel.SetDock(t, Dock.Left); }));
        d.Children.Add(Ui.Text(value, size: 12.5).Also(t => t.ToolTip = value));
        return d;
    }

    // ===================== Mixer =====================

    private void BuildMixer()
    {
        _strips.Children.Clear();
        for (int i = 0; i < Session.Tracks.Length; i++) _strips.Children.Add(Strip(i));
    }

    /// <summary>The fader in strip <paramref name="index"/> (for the self-test).</summary>
    public Fader? FaderFor(int index) => _strips.Children.Count > index && _strips.Children[index] is FrameworkElement { Tag: Fader f } ? f : null;

    private FrameworkElement Strip(int index)
    {
        var t = Session.Tracks[index];
        bool selected = index == SelectedTrackIndex;
        bool master = t.Kind == TrackKind.Master;
        var card = new Border
        {
            Width = master ? 132 : 118, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(selected ? 2 : 1),
            Margin = new Thickness(master ? 14 : 0, 0, 10, 0), ClipToBounds = true,
        };
        card.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
        card.SetResourceReference(Border.BorderBrushProperty, selected ? "Brush.Accent" : "Brush.Border");
        card.MouseLeftButtonDown += (_, _) => { if (SelectedTrackIndex != index) SelectTrack(index); };

        var dock = new DockPanel();
        dock.Children.Add(new Border { Height = 5, Background = Ui.Hex(t.Color) }.Also(b => DockPanel.SetDock(b, Dock.Top)));

        var head = new StackPanel { Margin = new Thickness(10, 8, 10, 6) };
        head.Children.Add(Ui.Text(t.Name, size: 12.5, weight: FontWeights.SemiBold).Also(x => x.ToolTip = t.Name));
        head.Children.Add(Ui.Text(t.KindText, muted: true, size: 10.5));
        DockPanel.SetDock(head, Dock.Top);
        dock.Children.Add(head);

        // Effects slots
        var fx = new StackPanel { Margin = new Thickness(8, 0, 8, 6) };
        foreach (var e in t.Effects.Take(4))
        {
            var slot = new Border { CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 3, 6, 3), Margin = new Thickness(0, 0, 0, 3) };
            slot.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
            slot.Child = Ui.Text(e, size: 10.5).Also(x => x.ToolTip = e);
            fx.Children.Add(slot);
        }
        if (t.Effects.Length > 4) fx.Children.Add(Ui.Text($"+{t.Effects.Length - 4} more", muted: true, size: 10.5));
        for (int k = t.Effects.Length; k < 2; k++)
        {
            var empty = new Border { CornerRadius = new CornerRadius(5), Height = 21, Margin = new Thickness(0, 0, 0, 3), BorderThickness = new Thickness(1) };
            empty.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            fx.Children.Add(empty);
        }
        DockPanel.SetDock(fx, Dock.Top);
        dock.Children.Add(fx);

        // Bottom: buttons + output
        var bottom = new StackPanel { Margin = new Thickness(8, 4, 8, 10) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 6) };
        buttons.Children.Add(Msr("M", t.Mute, "Brush.Amber", $"Mute {t.Name}", () => ToggleMute(index)));
        if (!master) buttons.Children.Add(Msr("S", t.Solo, "Brush.Positive", $"Solo {t.Name}", () => ToggleSolo(index)));
        if (t.Kind is TrackKind.Audio or TrackKind.Instrument) buttons.Children.Add(Msr("R", t.Arm, "Brush.Danger", $"Arm {t.Name}", () => ToggleArm(index)));
        bottom.Children.Add(buttons);
        var output = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(6, 3, 6, 3) };
        output.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
        output.Child = Ui.Text(master ? "Speakers" : "→ " + t.Output, muted: true, size: 10.5).Also(x => { x.HorizontalAlignment = HorizontalAlignment.Center; x.ToolTip = t.Output; });
        bottom.Children.Add(output);
        DockPanel.SetDock(bottom, Dock.Bottom);
        dock.Children.Add(bottom);

        // Pan
        var panRow = new StackPanel { Margin = new Thickness(10, 2, 10, 6) };
        panRow.Children.Add(Ui.Text($"Pan {Tc.Pan(t.Pan)}", muted: true, size: 10.5).Also(x => x.HorizontalAlignment = HorizontalAlignment.Center));
        var panTrack = new Grid { Height = 6, Margin = new Thickness(0, 4, 0, 0), Cursor = Cursors.Hand, ToolTip = "Click to pan (double-click for centre)" };
        var bg = new Border { CornerRadius = new CornerRadius(3) };
        bg.SetResourceReference(Border.BackgroundProperty, "Brush.Track");
        panTrack.Children.Add(bg);
        var knob = new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Margin = new Thickness(0, -2, 0, -2), HorizontalAlignment = HorizontalAlignment.Left };
        knob.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
        panTrack.Children.Add(knob);
        panTrack.SizeChanged += (_, _) => knob.Margin = new Thickness((panTrack.ActualWidth - 10) * (t.Pan + 100) / 200, -2, 0, -2);
        panTrack.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            if (e.ClickCount == 2) { SetPan(index, 0); return; }
            double p = e.GetPosition(panTrack).X / Math.Max(1, panTrack.ActualWidth);
            SetPan(index, p * 200 - 100);
        };
        panRow.Children.Add(panTrack);
        DockPanel.SetDock(panRow, Dock.Top);
        dock.Children.Add(panRow);

        // Fader + meter
        var volText = Ui.Text(Tc.Db(t.Volume), size: 12, weight: FontWeights.SemiBold).Also(x => { x.HorizontalAlignment = HorizontalAlignment.Center; x.Margin = new Thickness(0, 0, 0, 4); });
        var faderGrid = new Grid { Margin = new Thickness(10, 0, 10, 4), MinHeight = 180 };
        faderGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        faderGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumnSpan(volText, 2);
        faderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        faderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        faderGrid.Children.Add(volText.At(0, 0));
        var fader = new Fader { Value = t.Volume, HorizontalAlignment = HorizontalAlignment.Center, ToolTip = "Drag, scroll or use the arrow keys (double-click for 0 dB)" };
        System.Windows.Automation.AutomationProperties.SetName(fader, $"{t.Name} volume");
        var meter = new LevelMeter { Stereo = t.Stereo || t.Kind is TrackKind.Bus or TrackKind.Master, Margin = new Thickness(6, 12, 0, 12) };
        void UpdateMeter() => meter.Level = Session.IsAudible(t) && (t.HasClips || t.Kind is TrackKind.Master or TrackKind.Bus) ? Math.Clamp(Fader.Position(t.Volume) * 0.86, 0, 1) : 0;
        UpdateMeter();
        fader.ValueChanged += (_, v) =>
        {
            t.Volume = v;
            volText.Text = Tc.Db(v);
            UpdateMeter();
            if (PanelOpen && index == SelectedTrackIndex) BuildPanel();
        };
        faderGrid.Children.Add(fader.At(0, 1));
        faderGrid.Children.Add(meter.At(1, 1));
        dock.Children.Add(faderGrid);

        card.Child = dock;
        card.Tag = fader;
        return card;
    }
}
