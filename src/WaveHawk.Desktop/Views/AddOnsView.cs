using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using WaveHawk.Models;
using Track = WaveHawk.Models.Track;
using WaveHawk.Services;

namespace WaveHawk.Views;

/// <summary>
/// Add-ons: the studios that plug into WaveHawk (Beat Studio like FL Studio, Tab Studio like Guitar Pro, Loop Studio
/// like GarageBand and more). Pick one on the left to see what it will do, a preview of how it looks, and the files it
/// opens. The Beat Studio step sequencer can already be clicked.
/// </summary>
public sealed class AddOnsView : UserControl
{
    public AddOn Selected { get; private set; }
    public int CardCount => _list.Children.Count;

    /// <summary>The Beat Studio pattern (kept while the page is open).</summary>
    public StepRow[] Beat { get; } = AddOns.SampleBeat();

    private readonly StackPanel _list = new();
    private readonly ContentControl _detail = new() { Focusable = false };

    public AddOnsView(AddOn? start = null)
    {
        Selected = start ?? AddOns.BeatStudio;
        var root = new StackPanel();

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 20) };
        var tile = new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(14), Margin = new Thickness(0, 0, 16, 0) };
        tile.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
        tile.Child = Ui.Icon(Ic.Puzzle, 24, "Brush.Accent").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center);
        header.Children.Add(tile);
        var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        titles.Children.Add(new TextBlock { Text = "Add-ons", Style = Ui.S("PageTitle") });
        titles.Children.Add(new TextBlock { Text = "Extra studios that plug into WaveHawk. Install the ones you need; each one works with your sessions.", Style = Ui.S("Muted"), FontSize = 14, Margin = new Thickness(0, 4, 0, 0) });
        header.Children.Add(titles);
        root.Children.Add(header);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(320) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(_list.At(0));
        grid.Children.Add(_detail.At(2));
        root.Children.Add(grid);

        Content = root;
        BuildList();
        BuildDetail();
    }

    public void Select(AddOn addOn)
    {
        Selected = addOn;
        BuildList();
        BuildDetail();
    }

    public bool StepOn(int row, int step) => Beat[row].Steps[step];

    public void ToggleStep(int row, int step)
    {
        Beat[row].Steps[step] = !Beat[row].Steps[step];
        if (Selected.Preview == AddOnPreview.StepSequencer) BuildDetail();
    }

    public int StepsOnCount => Beat.Sum(r => r.Steps.Count(s => s));

    private void BuildList()
    {
        _list.Children.Clear();
        foreach (var a in AddOns.All)
        {
            var target = a;
            bool selected = a == Selected;
            var row = new DockPanel();
            var icon = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(10), Background = Ui.Hex(a.Color), Margin = new Thickness(0, 0, 12, 0) };
            icon.Child = Ui.Icon(a.Glyph, 18).Also(i => { i.Foreground = Brushes.White; i.HorizontalAlignment = HorizontalAlignment.Center; });
            DockPanel.SetDock(icon, Dock.Left);
            row.Children.Add(icon);
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(Ui.Text(a.Name, size: 14, weight: FontWeights.SemiBold));
            texts.Children.Add(Ui.Text(a.LikeApps, muted: true, size: 12));
            row.Children.Add(texts);
            var r = new RadioButton { Style = Ui.S("CardRadio"), GroupName = "AddOnList", Content = row, IsChecked = selected, Margin = new Thickness(0, 0, 0, 8) };
            System.Windows.Automation.AutomationProperties.SetName(r, a.Name);
            r.Checked += (_, _) => { if (Selected != target) Select(target); };
            _list.Children.Add(r);
        }
    }

    private void BuildDetail()
    {
        var a = Selected;
        var sp = new StackPanel();

        // Title
        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
        var install = Ui.SoonButton($"Installing {a.Name}", Ic.Download, "Install", "PrimaryButton");
        DockPanel.SetDock(install, Dock.Right);
        top.Children.Add(install);
        var icon = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(13), Background = Ui.Hex(a.Color), Margin = new Thickness(0, 0, 14, 0) };
        icon.Child = Ui.Icon(a.Glyph, 24).Also(i => { i.Foreground = Brushes.White; i.HorizontalAlignment = HorizontalAlignment.Center; });
        DockPanel.SetDock(icon, Dock.Left);
        top.Children.Add(icon);
        var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(Ui.Text(a.Name, size: 22, weight: FontWeights.Bold));
        titleRow.Children.Add(Ui.Pill().Also(p => p.Margin = new Thickness(12, 0, 0, 0)));
        titles.Children.Add(titleRow);
        titles.Children.Add(Ui.Text($"{a.LikeApps} · {a.Tagline}", muted: true, size: 13).Also(t => t.Margin = new Thickness(0, 4, 0, 0)));
        top.Children.Add(titles);
        sp.Children.Add(top);

        // Preview
        var preview = Preview(a);
        if (preview != null)
        {
            var pv = new StackPanel();
            pv.Children.Add(Ui.CardHeader(Ic.Eye, "Preview", a.Preview == AddOnPreview.StepSequencer ? "TRY IT" : "SAMPLE"));
            pv.Children.Add(preview);
            sp.Children.Add(Ui.Card(pv).Also(c => c.Margin = new Thickness(0, 0, 0, 16)));
        }

        // About + features + formats
        var lower = new Grid();
        lower.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        lower.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        lower.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.2, GridUnitType.Star) });
        var about = new StackPanel();
        about.Children.Add(new TextBlock { Text = "ABOUT", Style = Ui.S("SectionLabel") });
        about.Children.Add(Ui.Wrap(a.Description, lineHeight: 21));
        about.Children.Add(new TextBlock { Text = "FILES IT OPENS", Style = Ui.S("SectionLabel"), Margin = new Thickness(0, 16, 0, 8) });
        var formats = new WrapPanel();
        foreach (var ext in a.Formats)
        {
            var f = FileFormats.All.FirstOrDefault(x => x.Extension == ext);
            formats.Children.Add(Ui.Chip(ext).Also(c => { c.Margin = new Thickness(0, 0, 6, 6); c.ToolTip = f?.Name ?? ext; }));
        }
        about.Children.Add(formats);
        var link = new Button { Style = Ui.S("LinkButton"), Content = "Every file format", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-8, 2, 0, 0) };
        link.Click += (_, _) => MainWindow.Instance?.GoTo("formats");
        about.Children.Add(link);
        lower.Children.Add(Ui.Card(about).At(0));
        var feats = new StackPanel();
        feats.Children.Add(new TextBlock { Text = "PLANNED FEATURES", Style = Ui.S("SectionLabel") });
        foreach (var f in a.Features)
        {
            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            row.Children.Add(Ui.Icon(Ic.Check, 11, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 3, 9, 0); i.VerticalAlignment = VerticalAlignment.Top; DockPanel.SetDock(i, Dock.Left); }));
            row.Children.Add(Ui.Wrap(f));
            feats.Children.Add(row);
        }
        lower.Children.Add(Ui.Card(feats).At(2));
        sp.Children.Add(lower);
        _detail.Content = sp;
    }

    private FrameworkElement? Preview(AddOn a) => a.Preview switch
    {
        AddOnPreview.StepSequencer => StepSequencer(),
        AddOnPreview.Tablature => Tablature(),
        AddOnPreview.Loops => LoopList(),
        AddOnPreview.Score => Score(),
        AddOnPreview.LiveGrid => LiveGrid(),
        _ => null,
    };

    // ----- Beat Studio: a clickable 16-step sequencer -----

    private FrameworkElement StepSequencer()
    {
        var sp = new StackPanel();
        var info = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var play = Ui.SoonButton("Playing patterns", Ic.Play, "Play pattern", "GhostButton");
        DockPanel.SetDock(play, Dock.Right);
        info.Children.Add(play);
        info.Children.Add(Ui.Text($"Pattern 1 · 108 BPM · {StepsOnCount} steps on · click a step to turn it on or off", muted: true, size: 12.5));
        sp.Children.Add(info);
        for (int r = 0; r < Beat.Length; r++)
        {
            var row = Beat[r];
            var line = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
            var name = new StackPanel { Orientation = Orientation.Horizontal, Width = 112 };
            name.Children.Add(Ui.Dot(row.Color, 9).Also(d => d.Margin = new Thickness(0, 0, 8, 0)));
            name.Children.Add(Ui.Text(row.Name, size: 12.5));
            DockPanel.SetDock(name, Dock.Left);
            line.Children.Add(name);
            var steps = new UniformGrid { Rows = 1, Columns = 16 };
            for (int s = 0; s < 16; s++)
            {
                int rr = r, ss = s;
                bool on = row.Steps[s];
                var cell = new Border { Height = 26, CornerRadius = new CornerRadius(5), Margin = new Thickness(s % 4 == 0 && s > 0 ? 6 : 1.5, 0, 1.5, 0), Cursor = Cursors.Hand };
                if (on) cell.Background = Ui.Hex(row.Color);
                else cell.SetResourceReference(Border.BackgroundProperty, (s / 4) % 2 == 0 ? "Brush.SurfaceAlt" : "Brush.Track");
                cell.ToolTip = $"{row.Name}, step {s + 1}";
                cell.MouseLeftButtonDown += (_, e) => { e.Handled = true; ToggleStep(rr, ss); };
                steps.Children.Add(cell);
            }
            line.Children.Add(steps);
            sp.Children.Add(line);
        }
        return sp;
    }

    // ----- Tab Studio: two bars of tablature -----

    private static FrameworkElement Tablature()
    {
        const double left = 34, lineGap = 16, top = 26, colWidth = 34;
        int positions = 16;
        double width = left + positions * colWidth + 20;
        var canvas = new Canvas { Height = top + lineGap * 5 + 30, Width = width, HorizontalAlignment = HorizontalAlignment.Left };

        // Chord names above
        foreach (var (pos, chord) in new[] { (0, "Em"), (8, "Em"), (12, "Em/B") })
        {
            var t = Ui.Text(chord, size: 12, weight: FontWeights.SemiBold, brushKey: "Brush.Accent");
            Canvas.SetLeft(t, left + pos * colWidth + 4);
            Canvas.SetTop(t, 0);
            canvas.Children.Add(t);
        }
        // Strings and tuning
        for (int s = 0; s < 6; s++)
        {
            double y = top + s * lineGap;
            var line = new Border { Width = width - left, Height = 1 };
            line.SetResourceReference(Border.BackgroundProperty, "Brush.TextMuted");
            line.Opacity = 0.5;
            Canvas.SetLeft(line, left);
            Canvas.SetTop(line, y);
            canvas.Children.Add(line);
            var name = Ui.Text(AddOns.Tuning[s], muted: true, size: 11.5, weight: FontWeights.SemiBold);
            Canvas.SetLeft(name, 12);
            Canvas.SetTop(name, y - 8);
            canvas.Children.Add(name);
        }
        // Bar lines
        foreach (double x in new[] { left, left + 8 * colWidth, left + 16 * colWidth })
        {
            var bar = new Border { Width = 1.5, Height = lineGap * 5 };
            bar.SetResourceReference(Border.BackgroundProperty, "Brush.Text");
            Canvas.SetLeft(bar, x);
            Canvas.SetTop(bar, top);
            canvas.Children.Add(bar);
        }
        // Notes
        foreach (var n in AddOns.SampleRiff)
        {
            var box = new Border { Padding = new Thickness(3, 0, 3, 0), CornerRadius = new CornerRadius(3) };
            box.SetResourceReference(Border.BackgroundProperty, "Brush.Surface");
            box.Child = new TextBlock { Text = n.Fret.ToString(), FontFamily = new FontFamily("Consolas"), FontSize = 13, FontWeight = FontWeights.Bold }
                .Also(t => t.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text"));
            Canvas.SetLeft(box, left + n.Position * colWidth + 12);
            Canvas.SetTop(box, top + n.String * lineGap - 9);
            canvas.Children.Add(box);
        }
        // Rhythm stems under the staff
        for (int p = 0; p < positions; p++)
        {
            if (!AddOns.SampleRiff.Any(n => n.Position == p)) continue;
            var stem = new Border { Width = 1.2, Height = 12 };
            stem.SetResourceReference(Border.BackgroundProperty, "Brush.TextMuted");
            Canvas.SetLeft(stem, left + p * colWidth + 17);
            Canvas.SetTop(stem, top + lineGap * 5 + 8);
            canvas.Children.Add(stem);
        }
        var sp = new StackPanel();
        sp.Children.Add(Ui.Text("“Driftwood” riff · Standard tuning · 92 BPM · Guitar 1 (steel string)", muted: true, size: 12.5).Also(t => t.Margin = new Thickness(0, 0, 0, 10)));
        sp.Children.Add(new ScrollViewer { Content = canvas, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false });
        return sp;
    }

    // ----- Loop Studio: loop browser -----

    private static FrameworkElement LoopList()
    {
        var sp = new StackPanel();
        foreach (var l in AddOns.SampleLoops)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.4, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.9, GridUnitType.Star) });
            row.Children.Add(Ui.ToolButton($"Previewing {l.Name}", Ic.Play, "Preview").At(0));
            var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
            names.Children.Add(Ui.Text(l.Name, size: 13, weight: FontWeights.SemiBold));
            names.Children.Add(Ui.Text(l.Category, muted: true, size: 11.5));
            row.Children.Add(names.At(1));
            double length = l.Bars * 4 * 60.0 / l.Bpm;
            var waveBox = new Border { Height = 30, CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 0, 12, 0), ClipToBounds = true };
            waveBox.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
            waveBox.Child = new WaveView { Sound = l.Style, Seed = l.Seed, Bpm = l.Bpm, Length = length, From = 0, To = length, Margin = new Thickness(4, 3, 4, 3) };
            row.Children.Add(waveBox.At(2));
            row.Children.Add(Ui.Text($"{l.Bpm} BPM · {l.Bars} bars", muted: true, size: 12).At(3));
            row.Children.Add(Ui.Text(l.Key.Length > 0 ? l.Key : "Any key", muted: true, size: 12).At(4));
            sp.Children.Add(row);
        }
        return sp;
    }

    // ----- Score Studio: a short melody on a staff -----

    private static FrameworkElement Score()
    {
        const double left = 60, top = 24, gap = 9;
        var canvas = new Canvas { Height = top + gap * 4 + 40, Width = 600, HorizontalAlignment = HorizontalAlignment.Left };
        for (int i = 0; i < 5; i++)
        {
            var line = new Border { Width = 540, Height = 1 };
            line.SetResourceReference(Border.BackgroundProperty, "Brush.TextMuted");
            Canvas.SetLeft(line, left - 40);
            Canvas.SetTop(line, top + i * gap);
            canvas.Children.Add(line);
        }
        var clef = Ui.Text("𝄞", size: 44, brushKey: "Brush.Text");
        Canvas.SetLeft(clef, left - 38);
        Canvas.SetTop(clef, top - 22);
        canvas.Children.Add(clef);
        var time = Ui.Text("4\n4", size: 14, weight: FontWeights.Bold);
        time.LineHeight = 17;
        time.TextWrapping = TextWrapping.Wrap;
        Canvas.SetLeft(time, left - 2);
        Canvas.SetTop(time, top + 1);
        canvas.Children.Add(time);
        // Steps above the bottom line (E4): 0 = E4, 1 = F4, 2 = G4…
        int[] melody = [2, 4, 6, 5, 4, 2, 3, 4, 7, 6, 4, 2];
        for (int i = 0; i < melody.Length; i++)
        {
            double x = left + 30 + i * 38 + (i >= 4 ? 10 : 0) + (i >= 8 ? 10 : 0);
            double y = top + gap * 4 - melody[i] * gap / 2;
            var head = new System.Windows.Shapes.Ellipse { Width = 11, Height = 8.5, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(-20) };
            head.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Brush.Accent");
            Canvas.SetLeft(head, x);
            Canvas.SetTop(head, y - 4.25);
            canvas.Children.Add(head);
            var stem = new Border { Width = 1.4, Height = 28 };
            stem.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
            Canvas.SetLeft(stem, x + 9.6);
            Canvas.SetTop(stem, y - 28);
            canvas.Children.Add(stem);
        }
        foreach (double bx in new[] { left + 30 + 4 * 38 - 8, left + 30 + 8 * 38 + 2, left + 30 + 12 * 38 + 12 })
        {
            var bar = new Border { Width = 1.4, Height = gap * 4 };
            bar.SetResourceReference(Border.BackgroundProperty, "Brush.Text");
            Canvas.SetLeft(bar, bx);
            Canvas.SetTop(bar, top);
            canvas.Children.Add(bar);
        }
        var sp = new StackPanel();
        sp.Children.Add(Ui.Text("“Harbor Song” · Flute · 4/4 · C major", muted: true, size: 12.5).Also(t => t.Margin = new Thickness(0, 0, 0, 8)));
        sp.Children.Add(new ScrollViewer { Content = canvas, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false });
        return sp;
    }

    // ----- Live Grid: clips by track and scene -----

    private static FrameworkElement LiveGrid()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
        foreach (var _ in AddOns.LiveTracks) grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        string[] colors = ["#E5484D", "#F59E0B", "#22C3E6", "#8B5CF6"];
        for (int c = 0; c < AddOns.LiveTracks.Length; c++)
            grid.Children.Add(Ui.Text(AddOns.LiveTracks[c], muted: true, size: 11.5, weight: FontWeights.SemiBold).Also(t => t.Margin = new Thickness(4, 0, 0, 6)).At(c + 1, 0));
        for (int r = 0; r < AddOns.LiveScenes.Length; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
            var scene = new Border { CornerRadius = new CornerRadius(6), Margin = new Thickness(0, 2, 6, 2), Padding = new Thickness(8, 0, 8, 0) };
            scene.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
            var sr = new StackPanel { Orientation = Orientation.Horizontal };
            sr.Children.Add(Ui.Icon(Ic.Play, 11, "Brush.TextMuted", filled: true).Also(i => i.Margin = new Thickness(0, 0, 6, 0)));
            sr.Children.Add(Ui.Text(AddOns.LiveScenes[r], size: 12));
            scene.Child = sr;
            grid.Children.Add(scene.At(0, r + 1));
            for (int c = 0; c < AddOns.LiveTracks.Length; c++)
            {
                bool has = Wave.Noise(500 + c, r) > 0.28;
                var slot = new Border { CornerRadius = new CornerRadius(6), Margin = new Thickness(2) };
                if (has)
                {
                    slot.Background = Ui.Hex(colors[c]);
                    slot.Child = new TextBlock { Text = $"{AddOns.LiveTracks[c]} {r + 1}", Foreground = Brushes.White, FontSize = 11, Margin = new Thickness(8, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                }
                else
                {
                    slot.BorderThickness = new Thickness(1);
                    slot.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
                }
                grid.Children.Add(slot.At(c + 1, r + 1));
            }
        }
        return grid;
    }
}
