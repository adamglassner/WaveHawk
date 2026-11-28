using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WaveHawk.Models;
using Track = WaveHawk.Models.Track;
using WaveHawk.Services;
using WaveHawk.Views;

namespace WaveHawk;

public partial class MainWindow : Window
{
    public static MainWindow? Instance { get; private set; }

    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(2.6) };
    private AddOn? _pendingAddOn;

    /// <summary>The session the Multitrack page shows.</summary>
    public Session CurrentSession { get; private set; } = SampleSessions.Recent.First();

    /// <summary>The file the Waveform page shows.</summary>
    public AudioFile CurrentFile { get; private set; } = SampleSessions.Files[0];

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;
        _toastTimer.Tick += (_, _) => { _toastTimer.Stop(); HideToast(); };

        NavList.ItemsSource = ModuleCatalog.Sidebar;
        BuildRecentList();

        App.ThemeChanged += OnThemeChanged;
        SourceInitialized += (_, _) => SystemTheme.ApplyTitleBar(this, App.IsDark);
        UpdateThemeButton();
        RestorePlacement();

        Loaded += async (_, _) =>
        {
            if (SelfTest.IsRunning) { Application.Current.Shutdown(await SelfTest.RunAsync(this)); return; }
            if (Screenshots.IsRunning) { Application.Current.Shutdown(await Screenshots.RunAsync(this)); return; }
        };

        GoTo(App.StartPage ?? "home");
    }

    // ----- Navigation -----

    private string? _currentKey;
    private bool _selecting;

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (_selecting) return; // GoTo is choosing the page itself
        if (sender is FrameworkElement { DataContext: ModuleInfo module } && module.Key != _currentKey)
            Show(module);
    }

    /// <summary>Selects a sidebar section (or Settings) by key. <paramref name="force"/> rebuilds the page even if it's showing.</summary>
    public void GoTo(string key, bool force = false)
    {
        var module = ModuleCatalog.Find(key) ?? ModuleCatalog.Home;
        // Selecting the sidebar item raises Nav_Checked; don't let that build the page a second time.
        _selecting = true;
        try
        {
            if (module == ModuleCatalog.Settings)
                foreach (var m in ModuleCatalog.Sidebar) m.IsSelected = false;
            else
                module.IsSelected = true;
        }
        finally { _selecting = false; }
        if (force || _currentKey != module.Key) Show(module);
    }

    private void Show(ModuleInfo module)
    {
        _currentKey = module.Key;
        var addOn = _pendingAddOn;
        _pendingAddOn = null;
        FrameworkElement page = module.Key switch
        {
            "home" => new HomeView(),
            "multitrack" => new MultitrackView(CurrentSession),
            "waveform" => new WaveEditorView(CurrentFile),
            "projects" => new ProjectsView(),
            "addons" => new AddOnsView(addOn),
            "formats" => new FormatsView(),
            _ => new ComingSoonView(module),
        };
        SetPage(page);
        BuildRecentList();
    }

    /// <summary>Opens a session in the Multitrack page.</summary>
    public void OpenSession(Session session)
    {
        CurrentSession = session;
        GoTo("multitrack", force: true);
    }

    /// <summary>Opens an audio file in the Waveform page.</summary>
    public void OpenFile(AudioFile file)
    {
        CurrentFile = file;
        GoTo("waveform", force: true);
    }

    public void OpenAddOn(AddOn addOn)
    {
        _pendingAddOn = addOn;
        GoTo("addons", force: true);
    }

    /// <summary>Called by the Multitrack page when you switch sessions there.</summary>
    public void SetCurrentSession(Session session)
    {
        CurrentSession = session;
        BuildRecentList();
    }

    /// <summary>Called by the Waveform page when you switch files there.</summary>
    public void SetCurrentFile(AudioFile file) => CurrentFile = file;

    public object? CurrentPage => PageHost.Content is ScrollViewer { Content: ContentControl { Content: var inner } } ? inner : PageHost.Content;

    private void SetPage(FrameworkElement page)
    {
        // The editors fill the window; every other page scrolls with the usual Hawkline margins.
        FrameworkElement host = page is MultitrackView or WaveEditorView
            ? page
            : new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(40, 32, 40, 36),
                Focusable = false,
                Content = new ContentControl { MaxWidth = 1240, Content = page, Focusable = false },
            };
        PageHost.Content = host;
        if (SelfTest.IsRunning || Screenshots.IsRunning) return;

        // A short fade-and-rise so page changes feel smooth.
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        host.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
        PageShift.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty,
            new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
    }

    private void BuildRecentList()
    {
        RecentList.Children.Clear();
        foreach (var s in SampleSessions.Recent.Take(5))
        {
            bool current = s == CurrentSession && _currentKey == "multitrack";
            var row = new DockPanel();
            var tracks = new TextBlock { Text = s.Tracks.Length.ToString(), FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, ToolTip = s.TracksText };
            tracks.SetResourceReference(TextBlock.ForegroundProperty, "Brush.SidebarMuted");
            DockPanel.SetDock(tracks, Dock.Right);
            row.Children.Add(tracks);
            row.Children.Add(new Border { Width = 18, Margin = new Thickness(0, 0, 12, 0), Child = Ui.Dot(s.Color, 10).Also(d => d.HorizontalAlignment = HorizontalAlignment.Center) });
            row.Children.Add(new TextBlock { Text = s.Title, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = current ? FontWeights.SemiBold : FontWeights.Normal });
            var b = new Button
            {
                Style = (Style)FindResource("SidebarButton"), Content = row, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(14, 8, 14, 8),
                ToolTip = $"{s.FileName}\n{s.KindText} · {s.TracksText} · {Tc.Short(s.Length)} · opened {When.Ago(s.LastOpened).ToLowerInvariant()}",
            };
            if (current) b.SetResourceReference(BackgroundProperty, "Brush.SidebarSelected");
            System.Windows.Automation.AutomationProperties.SetName(b, s.Title);
            var target = s;
            b.Click += (_, _) => OpenSession(target);
            RecentList.Children.Add(b);
        }
    }

    // ----- Sidebar buttons -----

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = OpenButton, Placement = PlacementMode.Bottom };
        void Add(string header, Action action)
        {
            var item = new MenuItem { Header = header };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
        Add("Multitrack session…   Ctrl+N", () => Toaster.Soon("Creating a new session"));
        Add("Audio file…   Ctrl+Shift+N", () => Toaster.Soon("Creating a new audio file"));
        Add("Record…", () => Toaster.Soon("Recording"));
        Add("Beat (Beat Studio)", () => OpenAddOn(AddOns.BeatStudio));
        Add("Tab (Tab Studio)", () => OpenAddOn(AddOns.TabStudio));
        Add("From a template", () => GoTo("projects"));
        Add("Open…   Ctrl+O", () => Toaster.Soon("Opening your own files"));
        menu.Items.Add(new Separator());
        foreach (var s in SampleSessions.Recent)
        {
            var target = s;
            Add(s.FileName, () => OpenSession(target));
        }
        menu.IsOpen = true;
    }

    private void AllProjects_Click(object sender, RoutedEventArgs e) => GoTo("projects");
    private void Search_Click(object sender, MouseButtonEventArgs e) => Toaster.Soon("Search");
    private void Settings_Click(object sender, RoutedEventArgs e) => GoTo("settings");
    private void Theme_Click(object sender, RoutedEventArgs e) => App.SetThemePreference(App.IsDark ? AppTheme.Light : AppTheme.Dark);

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        bool typing = Keyboard.FocusedElement is TextBox;
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.N: Toaster.Soon("Creating a new session"); e.Handled = true; break;
                case Key.O: Toaster.Soon("Opening your own files"); e.Handled = true; break;
                case Key.S: Toaster.Soon("Saving"); e.Handled = true; break;
                case Key.OemComma: GoTo("settings"); e.Handled = true; break;
            }
        }
        else if (Keyboard.Modifiers == ModifierKeys.None && !typing)
        {
            switch (e.Key)
            {
                case Key.Space when CurrentPage is MultitrackView or WaveEditorView:
                    Toaster.Soon("Playback"); e.Handled = true; break;
                case Key.Home when CurrentPage is MultitrackView mt: mt.SetPlayhead(0); e.Handled = true; break;
                case Key.End when CurrentPage is MultitrackView mt2: mt2.SetPlayhead(mt2.Session.Length); e.Handled = true; break;
                case Key.Home when CurrentPage is WaveEditorView we: we.SetPlayhead(0); e.Handled = true; break;
                case Key.End when CurrentPage is WaveEditorView we2: we2.SetPlayhead(we2.File.Length); e.Handled = true; break;
                case Key.OemPlus or Key.Add when CurrentPage is MultitrackView mt3: mt3.ZoomIn(); e.Handled = true; break;
                case Key.OemMinus or Key.Subtract when CurrentPage is MultitrackView mt4: mt4.ZoomOut(); e.Handled = true; break;
                case Key.OemPlus or Key.Add when CurrentPage is WaveEditorView we3: we3.ZoomIn(); e.Handled = true; break;
                case Key.OemMinus or Key.Subtract when CurrentPage is WaveEditorView we4: we4.ZoomOut(); e.Handled = true; break;
            }
        }
        base.OnPreviewKeyDown(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        UpdateThemeButton();
        SystemTheme.ApplyTitleBar(this, App.IsDark);
    }

    private void UpdateThemeButton()
    {
        // Sun when dark (click for light), moon when light (click for dark).
        ThemeGlyph.Text = App.IsDark ? Ic.Sun : Ic.Moon;
        ThemeLabel.Text = App.IsDark ? "Light mode" : "Dark mode";
        ThemeButton.ToolTip = App.IsDark ? "Switch to light mode" : "Switch to dark mode";
    }

    // ----- Toast -----

    public void ShowToast(string message)
    {
        ToastText.Text = message;
        Toast.Visibility = Visibility.Visible;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        Toast.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(160)));
        ToastShift.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease });
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    private void HideToast()
    {
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(220));
        fade.Completed += (_, _) => { if (Toast.Opacity == 0) Toast.Visibility = Visibility.Collapsed; };
        Toast.BeginAnimation(OpacityProperty, fade);
    }

    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Show();
        Activate();
    }

    // ----- Window placement -----

    private void RestorePlacement()
    {
        var s = App.Settings;
        if (s.WindowWidth is double w && s.WindowHeight is double h && s.WindowLeft is double l && s.WindowTop is double t)
        {
            // Only restore if it's still on screen
            if (l + 100 < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth && t >= SystemParameters.VirtualScreenTop - 10 &&
                l + w > SystemParameters.VirtualScreenLeft + 100 && t < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = l; Top = t; Width = Math.Max(w, MinWidth); Height = Math.Max(h, MinHeight);
            }
        }
        if (s.WindowMaximized) WindowState = WindowState.Maximized;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        var s = App.Settings;
        var r = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        s.WindowLeft = r.Left; s.WindowTop = r.Top; s.WindowWidth = r.Width; s.WindowHeight = r.Height;
        s.WindowMaximized = WindowState == WindowState.Maximized;
        s.Save();
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        App.ThemeChanged -= OnThemeChanged;
        base.OnClosed(e);
        Application.Current.Shutdown();
    }
}
