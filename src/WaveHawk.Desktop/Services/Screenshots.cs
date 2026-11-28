using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WaveHawk.Models;
using WaveHawk.Views;

namespace WaveHawk.Services;

/// <summary>
/// <c>WaveHawk.exe --screenshots &lt;folder&gt;</c>: captures every page in light and dark mode as PNGs, then exits.
/// Used by CI to publish screenshots.
/// </summary>
public static class Screenshots
{
    public static string? OutputFolder { get; set; }
    public static bool IsRunning => OutputFolder != null;

    private const double Width = 1440, Height = 920, Scale = 1.25;
    private static int _failures;

    public static async Task<int> RunAsync(MainWindow window)
    {
        Directory.CreateDirectory(OutputFolder!);
        window.WindowState = WindowState.Normal;
        window.Left = 0; window.Top = 0;
        window.Width = Width; window.Height = Height;
        await SelfTest.Idle();

        int n = 1;
        foreach (var mode in new[] { AppTheme.Light, AppTheme.Dark })
        {
            App.ApplyTheme(mode);
            string m = mode.ToLowerInvariant();
            foreach (var module in ModuleCatalog.All)
            {
                window.GoTo(module.Key, force: true);
                await Capture(window, $"{n++:00}-{module.Key}-{m}");
            }

            window.OpenSession(SampleSessions.NightDrive);
            if (window.CurrentPage is MultitrackView mt)
            {
                mt.SelectClip(SampleSessions.NightDrive.Tracks[4].Clips[1]);
                mt.SetPlayhead(SampleSessions.NightDrive.Markers[2].Time + 3);
            }
            await Capture(window, $"{n++:00}-multitrack-night-drive-{m}");

            if (window.CurrentPage is MultitrackView mt2)
            {
                mt2.SelectTrack(4);
                mt2.SetMode(MultitrackMode.Mixer);
            }
            await Capture(window, $"{n++:00}-mixer-night-drive-{m}");
            if (window.CurrentPage is MultitrackView mt3) mt3.SetMode(MultitrackMode.Editor);

            window.OpenSession(SampleSessions.Podcast);
            if (window.CurrentPage is MultitrackView mt4) mt4.SetPlayhead(702);
            await Capture(window, $"{n++:00}-multitrack-podcast-{m}");

            window.OpenFile(SampleSessions.VocalTake);
            if (window.CurrentPage is WaveEditorView we) we.SetSelection(18.2, 26.9);
            await Capture(window, $"{n++:00}-waveform-vocal-selection-{m}");

            window.OpenFile(SampleSessions.Interview);
            if (window.CurrentPage is WaveEditorView we2) { we2.SetDisplay(WaveDisplay.Both); we2.SetSelection(90, 104); we2.ZoomToSelection(); we2.ZoomOut(); }
            await Capture(window, $"{n++:00}-waveform-interview-spectral-{m}");

            foreach (var a in new[] { AddOns.TabStudio, AddOns.LoopStudio, AddOns.ScoreStudio, AddOns.LiveGrid })
            {
                window.OpenAddOn(a);
                await Capture(window, $"{n++:00}-addon-{a.Key}-{m}");
            }

            window.GoTo("formats", force: true);
            if (window.CurrentPage is FormatsView fv) fv.SetCategory(FileFormats.Sessions);
            await Capture(window, $"{n++:00}-formats-sessions-{m}");
            SampleSessions.NightDrive.ResetMixer();
        }
        return _failures;
    }

    private static async Task Capture(Window window, string name)
    {
        try
        {
            await SelfTest.Idle();
            await Task.Delay(150);
            await SelfTest.Idle();
            var root = (FrameworkElement)window.Content;
            var bmp = new RenderTargetBitmap((int)(root.ActualWidth * Scale), (int)(root.ActualHeight * Scale), 96 * Scale, 96 * Scale, PixelFormats.Pbgra32);
            bmp.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using var file = File.Create(Path.Combine(OutputFolder!, name + ".png"));
            png.Save(file);
        }
        catch (Exception ex)
        {
            _failures++;
            File.WriteAllText(Path.Combine(OutputFolder!, name + ".error.txt"), ex.ToString());
        }
    }
}
