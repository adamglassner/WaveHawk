using System.IO;
using System.Windows;
using System.Windows.Threading;
using WaveHawk.Models;
using WaveHawk.Views;

namespace WaveHawk.Services;

/// <summary>
/// <c>WaveHawk.exe --self-test &lt;file&gt;</c>: checks the sample data, then in light and dark mode opens every page,
/// every session in the Multitrack editor and mixer (selecting every track and clip, mute / solo / arm, faders, zoom,
/// markers), every file in the Waveform editor (selections, zoom, waveform / spectral / both), every add-on, the
/// step sequencer, every file-format filter and the Projects filters. Writes PASS/FAIL lines to the file and exits
/// with the number of failures. Used by CI.
/// </summary>
public static class SelfTest
{
    public static string? OutputFile { get; set; }
    public static bool IsRunning => OutputFile != null;

    private static readonly List<string> Lines = [];
    private static int _failures;

    public static void RecordUnhandled(Exception ex) => Fail("unhandled", ex);

    private static void Pass(string what) => Lines.Add($"PASS  {what}");

    private static void Fail(string what, Exception ex)
    {
        _failures++;
        Lines.Add($"FAIL  {what}: {ex.GetType().Name}: {ex.Message}");
    }

    private static async Task Check(string what, Func<Task> action)
    {
        try { await action(); Pass(what); }
        catch (Exception ex) { Fail(what, ex); }
    }

    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static bool Near(double a, double b) => Math.Abs(a - b) < 0.001;

    public static Task Idle() => Application.Current.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task;

    private static async Task<T> Page<T>(MainWindow window, string key) where T : class
    {
        window.GoTo(key, force: true);
        await Idle();
        return window.CurrentPage as T ?? throw new InvalidOperationException($"{key} page not shown");
    }

    public static async Task<int> RunAsync(MainWindow window)
    {
        Lines.Add($"WaveHawk {App.VersionText} self-test, {DateTime.Now:yyyy-MM-dd h:mm tt}");

        await Check("sample sessions are well formed", () =>
        {
            foreach (var s in SampleSessions.All)
            {
                Expect(s.Tracks.Length > 0, $"{s.Title} has no tracks");
                Expect(s.Tracks.Count(t => t.Kind == TrackKind.Master) == 1 && s.Tracks[^1].Kind == TrackKind.Master, $"{s.Title} should end with exactly one Master track");
                Expect(s.Tracks.Select(t => t.Name).Distinct().Count() == s.Tracks.Length, $"{s.Title} has duplicate track names");
                foreach (var t in s.Tracks)
                {
                    Expect(t.Session == s, $"{t.Name} isn't linked to {s.Title}");
                    Expect(t.Kind is not (TrackKind.Bus or TrackKind.Master) || t.Clips.Length == 0, $"{s.Title}.{t.Name}: buses and the master don't hold clips");
                    Expect(t.Output == "Master" || t.Kind == TrackKind.Master || s.Tracks.Any(x => x.Name == t.Output && x.Kind == TrackKind.Bus), $"{s.Title}.{t.Name} goes to missing bus {t.Output}");
                    Expect(t.Volume >= Fader.Min && t.Volume <= Fader.Max, $"{s.Title}.{t.Name}: volume out of range");
                    Clip? previous = null;
                    foreach (var c in t.Clips.OrderBy(c => c.Start))
                    {
                        Expect(c.Track == t, $"{c.Name} isn't linked to {t.Name}");
                        Expect(c.Length > 0, $"{s.Title}.{t.Name}.{c.Name} has no length");
                        Expect(c.Start >= 0 && c.End <= s.Length + 0.001, $"{s.Title}.{t.Name}.{c.Name} runs past the session ({Tc.Clock(c.End)} > {Tc.Clock(s.Length)})");
                        Expect(c.FadeIn + c.FadeOut <= c.Length, $"{s.Title}.{t.Name}.{c.Name}: fades longer than the clip");
                        if (previous != null) Expect(c.Start >= previous.End - 0.001, $"{s.Title}.{t.Name}: {c.Name} overlaps {previous.Name}");
                        previous = c;
                    }
                }
                Expect(s.Markers.All(m => m.Time >= 0 && m.Time <= s.Length), $"{s.Title} has a marker outside the session");
                Expect(s.Markers.Zip(s.Markers.Skip(1)).All(p => p.First.Time < p.Second.Time), $"{s.Title}: markers aren't in order");
            }
            foreach (var f in SampleSessions.Files)
            {
                Expect(f.Channels is 1 or 2, $"{f.Name}: {f.Channels} channels");
                Expect(f.Markers.All(m => m.Time >= 0 && m.Time <= f.Length), $"{f.Name} has a marker past the end");
                Expect(f.SizeMb > 0, $"{f.Name} has no size");
            }
            return Task.CompletedTask;
        });

        await Check("waveform maths stays in range and repeats", () =>
        {
            foreach (var style in Enum.GetValues<WaveStyle>())
                for (double t = 0; t <= 12; t += 0.137)
                {
                    double a = Wave.Amp(style, 7, t, 12, 108), b = Wave.Amp(style, 7, t, 12, 108);
                    Expect(a >= 0 && a <= 1, $"{style} amplitude {a} at {t:0.00}s");
                    Expect(a == b, $"{style} isn't repeatable");
                    double sp = Wave.Spectrum(style, 7, t, 12, 108, 0.3);
                    Expect(sp >= 0 && sp <= 1, $"{style} spectrum {sp}");
                }
            Expect(Wave.Amp(WaveStyle.Drums, 1, -1, 10, 120) == 0 && Wave.Amp(WaveStyle.Drums, 1, 11, 10, 120) == 0, "sound outside the clip");
            Expect(Tc.Clock(83.456) == "1:23.456", $"Tc.Clock gave {Tc.Clock(83.456)}");
            Expect(Tc.Clock(3723.5) == "1:02:03.500", $"Tc.Clock gave {Tc.Clock(3723.5)}");
            Expect(Tc.Bars(0, 120, 4) == "Bar 1 · Beat 1" && Tc.Bars(2.6, 120, 4) == "Bar 2 · Beat 2", $"Tc.Bars gave {Tc.Bars(2.6, 120, 4)}");
            for (double db = Fader.Min; db <= Fader.Max; db += 0.5) Expect(Math.Abs(Fader.FromPosition(Fader.Position(db)) - db) < 0.01, $"fader position doesn't round-trip at {db} dB");
            return Task.CompletedTask;
        });

        await Check("file formats are well formed", () =>
        {
            Expect(FileFormats.All.Select(f => f.Extension).Distinct().Count() == FileFormats.All.Length, "duplicate extensions");
            Expect(FileFormats.All.All(f => f.Extension.StartsWith('.') && FileFormats.Categories.Contains(f.Category)), "an extension without a dot or an unknown category");
            Expect(FileFormats.Categories.Sum(FileFormats.CountIn) == FileFormats.All.Length, "categories don't add up");
            foreach (var ext in new[] { ".sesx", ".aup3", ".flp", ".band", ".gp", ".gp5", ".als", ".ptx", ".logicx", ".rpp", ".mid", ".wav", ".mp3", ".flac" })
                Expect(FileFormats.All.Any(f => f.Extension == ext), $"{ext} is missing");
            foreach (var a in AddOns.All)
                foreach (var ext in a.Formats) Expect(FileFormats.All.Any(f => f.Extension == ext), $"{a.Name} lists {ext}, which isn't on the formats page");
            return Task.CompletedTask;
        });

        foreach (var mode in new[] { AppTheme.Light, AppTheme.Dark })
        {
            App.ApplyTheme(mode);
            foreach (var module in ModuleCatalog.All)
            {
                await Check($"{mode}: {module.Title}", async () =>
                {
                    window.GoTo(module.Key, force: true);
                    await Idle();
                    Expect(window.CurrentPage != null, "no page shown");
                });
            }

            foreach (var session in SampleSessions.All)
            {
                await Check($"{mode}: Multitrack editor, {session.Title}", async () =>
                {
                    window.OpenSession(session);
                    await Idle();
                    var v = window.CurrentPage as MultitrackView ?? throw new InvalidOperationException("Multitrack page not shown");
                    Expect(v.Session == session, "wrong session");
                    Expect(v.HeaderCount == session.Tracks.Length, $"{v.HeaderCount} track headers for {session.Tracks.Length} tracks");
                    Expect(v.ClipViewCount == session.ClipCount, $"{v.ClipViewCount} clips drawn for {session.ClipCount}");
                    Expect(v.RulerMarkerCount == session.Markers.Length, $"{v.RulerMarkerCount} markers on the ruler for {session.Markers.Length}");
                    Expect(v.PixelsPerSecond * session.Length <= MultitrackView.MaxCanvasWidth, "zoomed to fit wider than allowed");

                    for (int i = 0; i < session.Tracks.Length; i++) { v.SelectTrack(i); Expect(v.SelectedTrackIndex == i, $"track {i} not selected"); }
                    v.SelectTrack(99);
                    Expect(v.SelectedTrackIndex == session.Tracks.Length - 1, "track 99 wasn't clamped");
                    foreach (var c in session.AllClips)
                    {
                        v.SelectClip(c);
                        Expect(v.SelectedClip == c && v.SelectedTrack == c.Track, $"selecting {c.Name} didn't select it and its track");
                    }
                    v.SelectClip(null);
                    Expect(v.SelectedClip == null, "clip still selected");

                    // Mute and solo
                    int all = session.ClipCount;
                    Expect(v.AudibleClipCount == all, "not every clip is heard at the start");
                    v.ToggleMute(0);
                    Expect(!session.IsAudible(session.Tracks[0]) && v.AudibleClipCount == all - session.Tracks[0].Clips.Length, "mute didn't silence the track");
                    v.ToggleMute(0);
                    var soloed = session.Tracks.First(t => t.HasClips);
                    v.ToggleSolo(Array.IndexOf(session.Tracks, soloed));
                    Expect(v.AudibleClipCount == soloed.Clips.Length, $"solo: {v.AudibleClipCount} clips heard, expected {soloed.Clips.Length}");
                    Expect(session.IsAudible(session.Tracks[^1]), "the master went quiet when soloing");
                    v.ToggleSolo(Array.IndexOf(session.Tracks, soloed));
                    Expect(v.AudibleClipCount == all, "un-solo didn't bring everything back");
                    v.ToggleArm(0);
                    Expect(session.Tracks[0].Arm, "arm didn't arm");
                    v.ToggleArm(session.Tracks.Length - 1);
                    Expect(!session.Tracks[^1].Arm, "the master can't be armed");
                    v.ToggleSolo(session.Tracks.Length - 1);
                    Expect(!session.Tracks[^1].Solo, "the master can't be soloed");

                    // Zoom
                    v.ZoomToFit();
                    double fit = v.PixelsPerSecond;
                    v.ZoomIn();
                    Expect(v.PixelsPerSecond > fit, "Zoom in didn't");
                    for (int i = 0; i < 30; i++) v.ZoomIn();
                    Expect(v.PixelsPerSecond <= v.MaxZoom + 1e-9 && v.PixelsPerSecond * session.Length <= MultitrackView.MaxCanvasWidth + 1, "zoomed in past the limit");
                    await Idle();
                    Expect(v.ClipViewCount == session.ClipCount, "clips lost when zoomed in");
                    for (int i = 0; i < 30; i++) v.ZoomOut();
                    Expect(v.PixelsPerSecond >= v.MinZoom - 1e-9, "zoomed out past the limit");
                    v.ZoomToFit();
                    Expect(Near(v.PixelsPerSecond, fit), "Zoom to fit isn't repeatable");

                    // Playhead and markers
                    v.SetPlayhead(-5);
                    Expect(v.Playhead == 0, "playhead went before the start");
                    v.SetPlayhead(1e9);
                    Expect(Near(v.Playhead, session.Length), "playhead went past the end");
                    v.SetPlayhead(0);
                    foreach (var m in session.Markers.Skip(session.Markers[0].Time == 0 ? 1 : 0))
                    {
                        v.NextMarker();
                        Expect(Near(v.Playhead, m.Time), $"next marker went to {Tc.Clock(v.Playhead)}, expected {m.Name}");
                    }
                    v.PreviousMarker();
                    Expect(v.Playhead < session.Markers[^1].Time || session.Markers.Length == 1, "previous marker didn't go back");
                    v.ToggleLoop();
                    Expect(v.LoopOn, "loop didn't turn on");
                    v.ToggleLoop();

                    // Tools and panel
                    foreach (var tool in Enum.GetValues<EditTool>()) { v.SetTool(tool); Expect(v.Tool == tool, $"{tool} tool not chosen"); }
                    v.SetTool(EditTool.Move);
                    v.SetPanel(false);
                    Expect(!v.PanelOpen, "panel didn't hide");
                    v.SetPanel(true);
                    session.ResetMixer();
                    await Idle();
                });

                await Check($"{mode}: Mixer, {session.Title}", async () =>
                {
                    window.OpenSession(session);
                    await Idle();
                    var v = window.CurrentPage as MultitrackView ?? throw new InvalidOperationException("Multitrack page not shown");
                    v.SetMode(MultitrackMode.Mixer);
                    await Idle();
                    Expect(v.Mode == MultitrackMode.Mixer, "Mixer not shown");
                    Expect(v.StripCount == session.Tracks.Length, $"{v.StripCount} channel strips for {session.Tracks.Length} tracks");
                    for (int i = 0; i < session.Tracks.Length; i++)
                    {
                        var fader = v.FaderFor(i) ?? throw new InvalidOperationException($"no fader in strip {i}");
                        Expect(Near(fader.Value, session.Tracks[i].Volume), $"strip {i} fader shows {fader.Value} for {session.Tracks[i].Volume}");
                        fader.Value = -6;
                        Expect(session.Tracks[i].Volume == -6, "moving the fader didn't change the track volume");
                        fader.Value = 99;
                        Expect(session.Tracks[i].Volume == Fader.Max, "fader went past +6 dB");
                        v.SetVolume(i, -200);
                        Expect(session.Tracks[i].Volume == Fader.Min, "volume went below the bottom of the fader");
                        v.SetPan(i, -300);
                        Expect(session.Tracks[i].Pan == -100, "pan went past hard left");
                    }
                    v.ResetMixer();
                    Expect(session.Tracks.All(t => t.Volume == t.DefaultVolume && t.Pan == t.DefaultPan && !t.Mute && !t.Solo), "Reset mixer didn't");
                    v.SetMode(MultitrackMode.Editor);
                    await Idle();
                    Expect(v.Mode == MultitrackMode.Editor && v.ClipViewCount == session.ClipCount, "back to the editor");
                });
            }

            await Check($"{mode}: switch session inside the Multitrack page", async () =>
            {
                var v = await Page<MultitrackView>(window, "multitrack");
                foreach (var s in SampleSessions.All)
                {
                    v.SetSession(s);
                    await Idle();
                    Expect(v.Session == s && window.CurrentSession == s && v.HeaderCount == s.Tracks.Length, $"switching to {s.Title}");
                }
            });

            foreach (var file in SampleSessions.Files)
            {
                foreach (var display in Enum.GetValues<WaveDisplay>())
                {
                    await Check($"{mode}: Waveform editor, {file.Name}, {display}", async () =>
                    {
                        window.OpenFile(file);
                        await Idle();
                        var v = window.CurrentPage as WaveEditorView ?? throw new InvalidOperationException("Waveform page not shown");
                        Expect(v.File == file, "wrong file");
                        Expect(v.TabCount == SampleSessions.Files.Length + 1, $"{v.TabCount} tabs");
                        v.SetDisplay(display);
                        await Idle();
                        Expect(v.Display == display && v.LaneCount == file.Channels, $"{v.LaneCount} lanes for {file.Channels} channels");
                        Expect(Near(v.ViewSpan, file.Length) && v.ViewStart == 0, "doesn't open zoomed out to the whole file");

                        v.SetSelection(file.Length * 0.6, file.Length * 0.2);
                        Expect(v.HasSelection && Near(v.SelectionStart, file.Length * 0.2) && Near(v.SelectionEnd, file.Length * 0.6), "selection");
                        v.ZoomToSelection();
                        Expect(v.ViewSpan < file.Length && v.ViewStart <= v.SelectionStart && v.ViewStart + v.ViewSpan >= v.SelectionEnd - 0.001, "zoom to selection");
                        await Idle();
                        for (int i = 0; i < 20; i++) v.ZoomIn();
                        Expect(v.ViewSpan >= Math.Min(WaveEditorView.MinSpan, file.Length) - 1e-9, "zoomed in past the limit");
                        v.ScrollTo(1e9);
                        Expect(Near(v.ViewStart + v.ViewSpan, file.Length), "scrolled past the end");
                        v.ScrollTo(-5);
                        Expect(v.ViewStart == 0, "scrolled before the start");
                        await Idle();
                        v.ZoomToFit();
                        Expect(Near(v.ViewSpan, file.Length), "zoom to fit");
                        v.SetSelection(-10, 1e9);
                        Expect(v.SelectionStart == 0 && Near(v.SelectionEnd, file.Length), "selection wasn't clamped to the file");
                        v.ClearSelection();
                        Expect(!v.HasSelection, "selection not cleared");
                        v.SelectAll();
                        Expect(Near(v.SelectionEnd - v.SelectionStart, file.Length), "select all");
                        foreach (var m in file.Markers) { v.GoToMarker(m); Expect(Near(v.Playhead, m.Time), $"marker {m.Name}"); }
                        v.SetPanel(false);
                        v.SetPanel(true);
                        await Idle();
                    });
                }
            }

            await Check($"{mode}: Add-ons and the step sequencer", async () =>
            {
                var v = await Page<AddOnsView>(window, "addons");
                Expect(v.CardCount == AddOns.All.Length, $"{v.CardCount} add-ons listed");
                foreach (var a in AddOns.All) { v.Select(a); await Idle(); Expect(v.Selected == a, $"{a.Name} not selected"); }
                v.Select(AddOns.BeatStudio);
                int on = v.StepsOnCount;
                bool before = v.StepOn(0, 1);
                v.ToggleStep(0, 1);
                Expect(v.StepOn(0, 1) != before && v.StepsOnCount == on + (before ? -1 : 1), "toggling a step");
                v.ToggleStep(0, 1);
                Expect(v.StepsOnCount == on, "toggling back");
                window.OpenAddOn(AddOns.TabStudio);
                await Idle();
                Expect((window.CurrentPage as AddOnsView)?.Selected == AddOns.TabStudio, "opening an add-on from elsewhere");
            });

            await Check($"{mode}: File formats filters and search", async () =>
            {
                var v = await Page<FormatsView>(window, "formats");
                Expect(v.RowCount == FileFormats.All.Length, $"{v.RowCount} rows for {FileFormats.All.Length} formats");
                foreach (var c in FileFormats.Categories)
                {
                    v.SetCategory(c);
                    Expect(v.RowCount == FileFormats.CountIn(c), $"{c}: {v.RowCount} rows");
                }
                v.SetCategory(null);
                v.SetSearch("guitar pro");
                Expect(v.RowCount == FileFormats.All.Count(f => FileFormats.Matches(f, null, "guitar pro")) && v.RowCount >= 5, $"search for Guitar Pro found {v.RowCount}");
                v.SetSearch(".flp");
                Expect(v.RowCount == 1, $"search for .flp found {v.RowCount}");
                v.SetSearch("zzqx");
                Expect(v.RowCount == 0, "nonsense search found formats");
                v.SetSearch("");
                Expect(v.RowCount == FileFormats.All.Length, "clearing the search");
            });

            await Check($"{mode}: Projects filters", async () =>
            {
                var v = await Page<ProjectsView>(window, "projects");
                foreach (var f in Enum.GetValues<ProjectFilter>())
                {
                    v.SetFilter(f);
                    Expect(v.RowCount == ProjectsView.Count(f), $"filter {ProjectsView.Label(f)}: {v.RowCount} rows, expected {ProjectsView.Count(f)}");
                }
                v.SetFilter(ProjectFilter.All);
                Expect(v.RowCount == SampleSessions.All.Length + SampleSessions.Files.Length, "All doesn't list everything");
            });

            await Check($"{mode}: open from the sidebar list", async () =>
            {
                var s = SampleSessions.TrailerHits;
                window.OpenSession(s);
                await Idle();
                Expect(window.CurrentPage is MultitrackView mv && mv.Session == s, "didn't open in the Multitrack page");
            });

            await Check($"{mode}: toast", async () => { Toaster.Soon("Self-test"); await Idle(); });
        }
        Lines.Add(_failures == 0 ? "ALL PASSED" : $"{_failures} FAILED");
        try { File.WriteAllLines(OutputFile!, Lines); } catch { /* nothing else we can do */ }
        return _failures;
    }
}
