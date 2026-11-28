using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using WaveHawk.Models;
using Track = WaveHawk.Models.Track;

namespace WaveHawk.Views;

/// <summary>File formats: every file type WaveHawk is planned to open, import or save, with a category filter and search.</summary>
public sealed class FormatsView : UserControl
{
    public string? Category { get; private set; }
    public string Search { get; private set; } = "";
    public int RowCount => _rows.Children.Count;

    private readonly StackPanel _rows = new();
    private readonly TextBlock _count = new();
    private readonly TextBox _search = new() { Width = 320, Padding = new Thickness(34, 8, 10, 8) };
    private readonly Dictionary<string, RadioButton> _chips = [];
    private readonly RadioButton _allChip;

    public FormatsView()
    {
        var root = new StackPanel();

        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 20) };
        var tile = new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(14), Margin = new Thickness(0, 0, 16, 0) };
        tile.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
        tile.Child = Ui.Icon(Ic.Formats, 24, "Brush.Accent").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center);
        header.Children.Add(tile);
        var titles = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(new TextBlock { Text = "File formats", Style = Ui.S("PageTitle") });
        titleRow.Children.Add(Ui.Pill("PLANNED").Also(p => p.Margin = new Thickness(12, 0, 0, 0)));
        titles.Children.Add(titleRow);
        titles.Children.Add(new TextBlock
        {
            Text = $"{FileFormats.All.Length} file types: audio, video soundtracks, sessions from Audition, Audacity, FL Studio, GarageBand, Logic, Ableton, Pro Tools and others, Guitar Pro tabs, scores, MIDI, loops, instruments and plug-ins.",
            Style = Ui.S("Muted"), FontSize = 14, Margin = new Thickness(0, 4, 0, 0),
        });
        header.Children.Add(titles);
        root.Children.Add(header);

        // Summary tiles per category
        var tiles = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, -14, 14) };
        foreach (var c in FileFormats.Categories)
        {
            var category = c;
            var sp = new StackPanel();
            sp.Children.Add(Ui.Text(c, muted: true, size: 12.5));
            sp.Children.Add(new TextBlock { Text = FileFormats.CountIn(c).ToString(), Style = Ui.S("BigNumber") });
            sp.Children.Add(Ui.Text(string.Join("  ", FileFormats.All.Where(f => f.Category == c).Take(4).Select(f => f.Extension)), size: 11.5, brushKey: "Brush.Accent"));
            var b = new Button { Style = Ui.S("CardButton"), Content = new Border { Style = Ui.S("Card"), Padding = new Thickness(16, 14, 16, 14), Child = sp }, Margin = new Thickness(0, 0, 14, 14) };
            b.Click += (_, _) => SetCategory(category);
            System.Windows.Automation.AutomationProperties.SetName(b, c);
            tiles.Children.Add(b);
        }
        root.Children.Add(tiles);

        // Filters
        var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        var searchGrid = new Grid { VerticalAlignment = VerticalAlignment.Top };
        _search.TextChanged += (_, _) => { Search = _search.Text; Fill(); };
        System.Windows.Automation.AutomationProperties.SetName(_search, "Search file formats");
        searchGrid.Children.Add(_search);
        searchGrid.Children.Add(Ui.Icon(Ic.Search, 15, "Brush.TextMuted").Also(i => { i.HorizontalAlignment = HorizontalAlignment.Left; i.Margin = new Thickness(12, 0, 0, 0); i.IsHitTestVisible = false; }));
        DockPanel.SetDock(searchGrid, Dock.Right);
        bar.Children.Add(searchGrid);
        var chips = new WrapPanel();
        _allChip = Chip("All", null);
        chips.Children.Add(_allChip);
        foreach (var c in FileFormats.Categories)
        {
            var r = Chip(c, c);
            _chips[c] = r;
            chips.Children.Add(r);
        }
        bar.Children.Add(chips);
        root.Children.Add(bar);

        // Table
        var table = new StackPanel();
        var head = RowGrid();
        head.Margin = new Thickness(20, 8, 20, 10);
        string[] names = ["EXTENSION", "FORMAT", "FROM", "OPENS IN", "SUPPORT"];
        for (int i = 0; i < names.Length; i++) head.Children.Add(Ui.Text(names[i], muted: true, size: 11, weight: FontWeights.SemiBold).At(i));
        table.Children.Add(head);
        table.Children.Add(_rows);
        _count.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        _count.Margin = new Thickness(20, 10, 20, 6);
        _count.FontSize = 12;
        table.Children.Add(_count);
        root.Children.Add(Ui.Card(table, new Thickness(0, 6, 0, 6)));

        Content = root;
        Fill();
    }

    private RadioButton Chip(string label, string? category)
    {
        int n = category == null ? FileFormats.All.Length : FileFormats.CountIn(category);
        var r = new RadioButton { Style = Ui.S("ChipRadio"), GroupName = "FormatCategory", Content = $"{label}  {n}", IsChecked = category == Category };
        r.Checked += (_, _) => { if (Category != category) SetCategory(category); };
        return r;
    }

    public void SetCategory(string? category)
    {
        Category = category;
        var chip = category == null ? _allChip : _chips.GetValueOrDefault(category);
        if (chip != null) chip.IsChecked = true;
        Fill();
    }

    public void SetSearch(string text)
    {
        _search.Text = text; // raises TextChanged, which fills the table
        Search = text;
        Fill();
    }

    private static readonly GridLength[] Cols = [new(0.9, GridUnitType.Star), new(1.7, GridUnitType.Star), new(1.7, GridUnitType.Star), new(1.1, GridUnitType.Star), new(0.9, GridUnitType.Star)];

    private static Grid RowGrid()
    {
        var g = new Grid();
        foreach (var c in Cols) g.ColumnDefinitions.Add(new ColumnDefinition { Width = c });
        return g;
    }

    private void Fill()
    {
        _rows.Children.Clear();
        var list = FileFormats.All.Where(f => FileFormats.Matches(f, Category, Search)).ToList();
        foreach (var f in list)
        {
            var g = RowGrid();
            var ext = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 2, 8, 3), HorizontalAlignment = HorizontalAlignment.Left };
            ext.SetResourceReference(Border.BackgroundProperty, "Brush.AccentSoft");
            ext.Child = Ui.Text(f.Extension, size: 12.5, weight: FontWeights.SemiBold, brushKey: "Brush.Accent");
            g.Children.Add(ext.At(0));
            var name = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            name.Children.Add(Ui.Text(f.Name, size: 13));
            name.Children.Add(Ui.Text(f.Category, muted: true, size: 11));
            g.Children.Add(name.At(1));
            g.Children.Add(Ui.Text(f.From, muted: true, size: 12.5).Also(t => t.ToolTip = f.From).At(2));
            g.Children.Add(Ui.Text(f.OpensIn, size: 12.5).At(3));
            var support = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            support.Children.Add(Ui.Icon(f.Support == Support.OpenSave ? Ic.CheckCircle : f.Support == Support.Export ? Ic.Export : Ic.Import, 13, "Brush.Accent").Also(i => i.Margin = new Thickness(0, 0, 6, 0)));
            support.Children.Add(Ui.Text(f.SupportText, size: 12.5));
            g.Children.Add(support.At(4));
            var row = new Border { Padding = new Thickness(20, 9, 20, 9), BorderThickness = new Thickness(0, 1, 0, 0), Child = g };
            row.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            _rows.Children.Add(row);
        }
        _count.Text = list.Count == FileFormats.All.Length
            ? $"{list.Count} formats. Nothing is opened yet: support is coming in later previews."
            : $"{list.Count} of {FileFormats.All.Length} formats";
    }
}
