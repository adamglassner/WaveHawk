using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using WaveHawk.Models;
using Track = WaveHawk.Models.Track;
using WaveHawk.Services;

namespace WaveHawk.Views;

/// <summary>Home: greeting with quick actions, recent sessions (with a picture of their tracks), recent audio files,
/// add-ons and templates. Uses the sample sessions.</summary>
public sealed class HomeView : UserControl
{
    public HomeView()
    {
        var root = new StackPanel();
        root.Children.Add(Hero());

        root.Children.Add(SectionHeader("Recent sessions", "All projects", () => MainWindow.Instance?.GoTo("projects")));
        var recent = SampleSessions.Recent.Take(4).ToList();
        var cards = new UniformGrid { Columns = recent.Count, Margin = new Thickness(0, 0, -14, 22) };
        foreach (var s in recent) cards.Children.Add(SessionCard(s).Also(c => c.Margin = new Thickness(0, 0, 14, 0)));
        root.Children.Add(cards);

        var mid = new Grid { Margin = new Thickness(0, 0, 0, 18) };
        mid.ColumnDefinitions.Add(new ColumnDefinition());
        mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        mid.ColumnDefinitions.Add(new ColumnDefinition());
        mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        mid.ColumnDefinitions.Add(new ColumnDefinition());
        mid.Children.Add(RecentFiles().At(0));
        mid.Children.Add(AddOnsCard().At(2));
        mid.Children.Add(TemplatesCard().At(4));
        root.Children.Add(mid);
        Content = root;
    }

    private static FrameworkElement Hero()
    {
        var hero = new Border { CornerRadius = new CornerRadius(18), Padding = new Thickness(30, 26, 30, 26), Margin = new Thickness(0, 0, 0, 26) };
        hero.SetResourceReference(Border.BackgroundProperty, "Brush.Hero");
        var dock = new DockPanel();

        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(HeroAction(Ic.Layers, "Multitrack", () => MainWindow.Instance?.GoTo("multitrack")));
        actions.Children.Add(HeroAction(Ic.Pulse, "Edit audio", () => MainWindow.Instance?.GoTo("waveform")));
        actions.Children.Add(HeroAction(Ic.Mic, "Record", () => Toaster.Soon("Recording")));
        actions.Children.Add(HeroAction(Ic.Grid, "Make a beat", () => MainWindow.Instance?.OpenAddOn(AddOns.BeatStudio)));
        actions.Children.Add(HeroAction(Ic.Guitar, "Tabs", () => MainWindow.Instance?.OpenAddOn(AddOns.TabStudio)));
        DockPanel.SetDock(actions, Dock.Right);
        dock.Children.Add(actions);

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        int hour = DateTime.Now.Hour;
        string greeting = hour < 12 ? "Good morning" : hour < 17 ? "Good afternoon" : "Good evening";
        var title = new TextBlock { Text = greeting, FontSize = 30, FontWeight = FontWeights.Bold };
        title.SetResourceReference(TextBlock.FontFamilyProperty, "DisplayFont");
        title.SetResourceReference(TextBlock.ForegroundProperty, "Brush.HeroText");
        text.Children.Add(title);
        text.Children.Add(Ui.Text($"{DateTime.Now:dddd, MMMM d}", size: 14, brushKey: "Brush.HeroMuted").Also(t => t.Margin = new Thickness(0, 6, 0, 0)));
        var all = SampleSessions.All;
        text.Children.Add(Ui.Text($"{all.Length} sample sessions · {all.Sum(s => s.Tracks.Length)} tracks · {all.Sum(s => s.ClipCount)} clips · {SampleSessions.Files.Length} audio files",
            size: 13, brushKey: "Brush.HeroMuted").Also(t => t.Margin = new Thickness(0, 3, 0, 0)));
        dock.Children.Add(text);
        hero.Child = dock;
        return hero;
    }

    private static Button HeroAction(string glyph, string label, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), Width = 104, Padding = new Thickness(8, 12, 8, 10), Margin = new Thickness(8, 0, 0, 0) };
        b.SetResourceReference(BackgroundProperty, "Brush.SidebarCard");
        var sp = new StackPanel();
        sp.Children.Add(Ui.Icon(glyph, 22, "Brush.Highlight").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center));
        sp.Children.Add(Ui.Text(label, size: 12.5, brushKey: "Brush.HeroText").Also(t => { t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 7, 0, 0); }));
        b.Content = sp;
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, label);
        return b;
    }

    private static DockPanel SectionHeader(string title, string? link, Action? onLink)
    {
        var dock = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        if (link != null)
        {
            var b = new Button { Style = Ui.S("LinkButton"), Content = link };
            b.Click += (_, _) => onLink?.Invoke();
            DockPanel.SetDock(b, Dock.Right);
            dock.Children.Add(b);
        }
        dock.Children.Add(new TextBlock { Text = title, Style = Ui.S("CardTitle"), VerticalAlignment = VerticalAlignment.Center });
        return dock;
    }

    /// <summary>A little picture of the session: one thin lane per track with its clips drawn as waveforms.</summary>
    private static FrameworkElement MiniArrangement(Session s)
    {
        var tracks = s.Tracks.Where(t => t.HasClips).Take(6).ToList();
        var canvas = new Grid { Margin = new Thickness(10, 10, 10, 10) };
        for (int i = 0; i < tracks.Count; i++) canvas.RowDefinitions.Add(new RowDefinition());
        for (int i = 0; i < tracks.Count; i++)
        {
            var t = tracks[i];
            var color = (Color)ColorConverter.ConvertFromString(t.Color);
            var lane = new Canvas { ClipToBounds = true, Margin = new Thickness(0, 1.5, 0, 1.5) };
            var clips = t.Clips;
            lane.SizeChanged += (_, _) =>
            {
                lane.Children.Clear();
                double w = lane.ActualWidth, h = lane.ActualHeight;
                if (w <= 0 || h <= 0) return;
                foreach (var c in clips)
                {
                    double x = c.Start / s.Length * w, cw = Math.Max(2, c.Length / s.Length * w);
                    var box = new Border
                    {
                        Width = cw, Height = h, CornerRadius = new CornerRadius(2.5),
                        Background = new SolidColorBrush(Color.FromArgb(60, color.R, color.G, color.B)),
                        Child = new WaveView { Sound = c.Style, Seed = c.Seed, Bpm = s.Bpm, Length = c.Length, From = 0, To = c.Length, Fill = new SolidColorBrush(color), CentreLine = false },
                    };
                    Canvas.SetLeft(box, x);
                    lane.Children.Add(box);
                }
            };
            canvas.Children.Add(lane.At(0, i));
        }
        return canvas;
    }

    private static FrameworkElement SessionCard(Session s)
    {
        var sp = new StackPanel();
        var preview = new Border { Height = 136, CornerRadius = new CornerRadius(10), ClipToBounds = true, Margin = new Thickness(0, 0, 0, 14), Child = MiniArrangement(s) };
        preview.SetResourceReference(Border.BackgroundProperty, "Brush.Editor");
        sp.Children.Add(preview);

        var top = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        top.Children.Add(Ui.Dot(s.Color, 8).Also(x => { x.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(x, Dock.Left); }));
        if (s.Starred) top.Children.Add(Ui.Icon(Ic.Star, 13, "Brush.Amber", filled: true).Also(i => DockPanel.SetDock(i, Dock.Right)));
        top.Children.Add(Ui.Text(s.KindText, muted: true, size: 11.5));
        sp.Children.Add(top);
        sp.Children.Add(Ui.Text(s.Title, size: 14.5, weight: FontWeights.SemiBold));
        sp.Children.Add(Ui.Text(s.FileName, muted: true, size: 11.5).Also(t => t.Margin = new Thickness(0, 2, 0, 10)));
        var foot = new DockPanel();
        foot.Children.Add(Ui.Text(When.Ago(s.LastOpened), muted: true, size: 11.5).Also(t => DockPanel.SetDock(t, Dock.Right)));
        foot.Children.Add(Ui.Text($"{s.TracksText} · {Tc.Short(s.Length)}", size: 11.5, brushKey: "Brush.Accent"));
        sp.Children.Add(foot);

        var button = new Button { Style = Ui.S("CardButton"), Content = new Border { Style = Ui.S("Card"), Padding = new Thickness(14), Child = sp }, ToolTip = s.Description };
        button.Click += (_, _) => MainWindow.Instance?.OpenSession(s);
        System.Windows.Automation.AutomationProperties.SetName(button, s.Title);
        return button;
    }

    private static Button Row(string glyph, string glyphBrush, string title, string subtitle, string right, Action click, string? iconColor = null)
    {
        var b = new Button { Style = Ui.S("BaseButton"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(-10, 0, -10, 0) };
        var row = new DockPanel();
        var icon = Ui.Icon(glyph, 16, iconColor == null ? glyphBrush : null).Also(i => { i.Margin = new Thickness(0, 0, 11, 0); DockPanel.SetDock(i, Dock.Left); });
        if (iconColor != null) icon.Foreground = Ui.Hex(iconColor);
        row.Children.Add(icon);
        row.Children.Add(Ui.Text(right, muted: true, size: 12).Also(x => { x.Margin = new Thickness(10, 0, 0, 0); DockPanel.SetDock(x, Dock.Right); }));
        var texts = new StackPanel();
        texts.Children.Add(Ui.Text(title, size: 13.5));
        texts.Children.Add(Ui.Text(subtitle, muted: true, size: 11.5));
        row.Children.Add(texts);
        b.Content = row;
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, title);
        return b;
    }

    private static FrameworkElement RecentFiles()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.CardHeader(Ic.Pulse, "Recent audio files"));
        foreach (var f in SampleSessions.Files.OrderByDescending(f => f.Modified).Take(5))
        {
            var target = f;
            sp.Children.Add(Row(Ic.Pulse, "Brush.Accent", f.Name, $"{f.Format} · {f.ChannelsText} · {Tc.Short(f.Length)}", When.Ago(f.Modified), () => MainWindow.Instance?.OpenFile(target), f.Color));
        }
        return Ui.Card(sp);
    }

    private static FrameworkElement AddOnsCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.CardHeader(Ic.Puzzle, "Add-ons", "SOON", new Button { Style = Ui.S("LinkButton"), Content = "See all" }
            .Also(b => b.Click += (_, _) => MainWindow.Instance?.GoTo("addons"))));
        foreach (var a in AddOns.All.Take(5))
        {
            var target = a;
            sp.Children.Add(Row(a.Glyph, "Brush.Accent", a.Name, a.LikeApps, "", () => MainWindow.Instance?.OpenAddOn(target), a.Color));
        }
        return Ui.Card(sp);
    }

    private static FrameworkElement TemplatesCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.CardHeader(Ic.Sparkle, "Templates", null, new Button { Style = Ui.S("LinkButton"), Content = "See all" }
            .Also(b => b.Click += (_, _) => MainWindow.Instance?.GoTo("projects"))));
        foreach (var (name, glyph, description) in ProjectsView.Templates.Skip(1).Take(5))
        {
            string feature = $"The {name} template";
            sp.Children.Add(Row(glyph, "Brush.Accent", name, description, "Soon", () => Toaster.Soon(feature)));
        }
        return Ui.Card(sp);
    }
}
