using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WaveHawk.Models;
using Track = WaveHawk.Models.Track;
using WaveHawk.Services;

namespace WaveHawk.Views;

public enum ProjectFilter { All, Sessions, AudioFiles, Starred, ThisWeek }

/// <summary>Projects: every sample session and audio file with filters, and templates for new sessions.</summary>
public sealed class ProjectsView : UserControl
{
    public static readonly (string Name, string Glyph, string Description)[] Templates =
    [
        ("Blank session", Ic.Add, "An empty multitrack session"),
        ("Song", Ic.Music, "Drums, bass, guitars, keys and vocals with a drum bus"),
        ("Podcast", Ic.PersonVoice, "Host and guest mics, music, ads and loudness to -16 LUFS"),
        ("Voice-over", Ic.Mic, "One mic with noise reduction, EQ and a de-esser"),
        ("Beat", Ic.Grid, "Beat Studio patterns with 808, drums and a sampler"),
        ("Band rehearsal", Ic.People, "Eight inputs recorded at once"),
        ("Audiobook", Ic.Library, "Chapters with markers and ACX-ready export"),
        ("Sound design", Ic.Sparkle, "Layers for impacts, whooshes and drones"),
    ];

    public ProjectFilter Filter { get; private set; } = ProjectFilter.All;
    public int RowCount => _rows.Children.Count;

    private readonly StackPanel _rows = new();
    private readonly Dictionary<ProjectFilter, RadioButton> _chips = [];

    public ProjectsView()
    {
        var root = new StackPanel();

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 20) };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(Ui.SoonButton("Opening your own files", Ic.FolderOpen, "Open…").Also(b => b.Margin = new Thickness(0, 0, 8, 0)));
        actions.Children.Add(Ui.SoonButton("Creating a new session", Ic.Add, "New session", "PrimaryButton"));
        DockPanel.SetDock(actions, Dock.Right);
        header.Children.Add(actions);
        var titles = new StackPanel();
        titles.Children.Add(new TextBlock { Text = "Projects", Style = Ui.S("PageTitle") });
        titles.Children.Add(new TextBlock { Text = "Multitrack sessions and audio files you've worked on.", Style = Ui.S("Muted"), FontSize = 14, Margin = new Thickness(0, 4, 0, 0) });
        header.Children.Add(titles);
        root.Children.Add(header);

        var chips = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        foreach (var f in Enum.GetValues<ProjectFilter>())
        {
            var r = new RadioButton { Style = Ui.S("ChipRadio"), GroupName = "ProjectFilter", Content = $"{Label(f)}  {Count(f)}", IsChecked = f == Filter };
            var target = f;
            r.Checked += (_, _) => { if (Filter != target) SetFilter(target); };
            _chips[f] = r;
            chips.Children.Add(r);
        }
        root.Children.Add(chips);

        var table = new StackPanel();
        table.Children.Add(HeaderRow());
        table.Children.Add(_rows);
        root.Children.Add(Ui.Card(table, new Thickness(0, 6, 0, 6)).Also(c => c.Margin = new Thickness(0, 0, 0, 24)));

        root.Children.Add(new TextBlock { Text = "Start something new", Style = Ui.S("CardTitle"), Margin = new Thickness(0, 0, 0, 12) });
        var grid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, -14, 0) };
        foreach (var (name, glyph, description) in Templates)
        {
            var sp = new StackPanel();
            var tile = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(10), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 12) };
            tile.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
            tile.Child = Ui.Icon(glyph, 18, "Brush.Accent").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center);
            sp.Children.Add(tile);
            sp.Children.Add(Ui.Text(name, size: 14, weight: FontWeights.SemiBold));
            sp.Children.Add(Ui.Wrap(description, muted: true, size: 12).Also(t => t.Margin = new Thickness(0, 3, 0, 0)));
            var b = new Button { Style = Ui.S("CardButton"), Content = new Border { Style = Ui.S("Card"), Padding = new Thickness(16), Child = sp }, Margin = new Thickness(0, 0, 14, 14), Tag = $"The {name} template" };
            b.Click += (s, _) => Toaster.Soon(s);
            System.Windows.Automation.AutomationProperties.SetName(b, name);
            grid.Children.Add(b);
        }
        root.Children.Add(grid);

        Content = root;
        Fill();
    }

    public static string Label(ProjectFilter f) => f switch
    {
        ProjectFilter.Sessions => "Multitrack sessions",
        ProjectFilter.AudioFiles => "Audio files",
        ProjectFilter.Starred => "Starred",
        ProjectFilter.ThisWeek => "This week",
        _ => "All",
    };

    public static bool Matches(Session s, ProjectFilter f) => f switch
    {
        ProjectFilter.AudioFiles => false,
        ProjectFilter.Starred => s.Starred,
        ProjectFilter.ThisWeek => s.Modified > DateTime.Now.AddDays(-7),
        _ => true,
    };

    public static bool Matches(AudioFile a, ProjectFilter f) => f switch
    {
        ProjectFilter.Sessions => false,
        ProjectFilter.Starred => a.Starred,
        ProjectFilter.ThisWeek => a.Modified > DateTime.Now.AddDays(-7),
        _ => true,
    };

    public static int Count(ProjectFilter f) => SampleSessions.All.Count(s => Matches(s, f)) + SampleSessions.Files.Count(a => Matches(a, f));

    public void SetFilter(ProjectFilter f)
    {
        Filter = f;
        if (_chips.TryGetValue(f, out var r)) r.IsChecked = true;
        Fill();
    }

    private static readonly GridLength[] Cols = [new(2.4, GridUnitType.Star), new(1.2, GridUnitType.Star), new(1.6, GridUnitType.Star), new(0.8, GridUnitType.Star), new(1, GridUnitType.Star)];

    private static Grid RowGrid()
    {
        var g = new Grid();
        foreach (var c in Cols) g.ColumnDefinitions.Add(new ColumnDefinition { Width = c });
        return g;
    }

    private static FrameworkElement HeaderRow()
    {
        var g = RowGrid();
        g.Margin = new Thickness(20, 8, 20, 10);
        string[] names = ["NAME", "TYPE", "FORMAT", "LENGTH", "MODIFIED"];
        for (int i = 0; i < names.Length; i++) g.Children.Add(Ui.Text(names[i], muted: true, size: 11, weight: FontWeights.SemiBold).At(i));
        return g;
    }

    private void Fill()
    {
        _rows.Children.Clear();
        foreach (var s in SampleSessions.Recent.Where(s => Matches(s, Filter)))
        {
            var target = s;
            _rows.Children.Add(Row(Ic.Layers, s.Color, s.Title, s.FileName, $"{s.KindText} session · {s.Tracks.Length} tracks", s.FormatText, Tc.Short(s.Length), s.Modified, s.Starred,
                () => MainWindow.Instance?.OpenSession(target)));
        }
        foreach (var a in SampleSessions.Files.OrderByDescending(a => a.Modified).Where(a => Matches(a, Filter)))
        {
            var target = a;
            _rows.Children.Add(Row(Ic.Pulse, a.Color, a.Name, a.Description, $"Audio file · {a.ChannelsText}", $"{a.Format} · {a.SampleRate / 1000.0:0.#} kHz · {a.BitDepth}-bit", Tc.Short(a.Length), a.Modified, a.Starred,
                () => MainWindow.Instance?.OpenFile(target)));
        }
    }

    private static Button Row(string glyph, string color, string title, string subtitle, string type, string format, string length, DateTime modified, bool starred, Action open)
    {
        var g = RowGrid();
        var name = new DockPanel();
        var tile = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(9), Background = Ui.Hex(color), Margin = new Thickness(0, 0, 12, 0) };
        tile.Child = Ui.Icon(glyph, 16).Also(i => { i.Foreground = System.Windows.Media.Brushes.White; i.HorizontalAlignment = HorizontalAlignment.Center; });
        DockPanel.SetDock(tile, Dock.Left);
        name.Children.Add(tile);
        if (starred) name.Children.Add(Ui.Icon(Ic.Star, 13, "Brush.Amber", filled: true).Also(i => { i.Margin = new Thickness(8, 0, 12, 0); DockPanel.SetDock(i, Dock.Right); }));
        var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        texts.Children.Add(Ui.Text(title, size: 13.5, weight: FontWeights.SemiBold));
        texts.Children.Add(Ui.Text(subtitle, muted: true, size: 11.5));
        name.Children.Add(texts);
        g.Children.Add(name.At(0));
        g.Children.Add(Ui.Text(type, size: 12.5).At(1));
        g.Children.Add(Ui.Text(format, muted: true, size: 12.5).At(2));
        g.Children.Add(Ui.Text(length, size: 12.5).At(3));
        g.Children.Add(Ui.Text(When.Ago(modified), muted: true, size: 12.5).At(4));
        var b = new Button { Style = Ui.S("RowButton"), Content = g, Padding = new Thickness(20, 10, 20, 10) };
        b.Click += (_, _) => open();
        System.Windows.Automation.AutomationProperties.SetName(b, title);
        return b;
    }
}
