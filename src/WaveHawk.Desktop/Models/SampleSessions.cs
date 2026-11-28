namespace WaveHawk.Models;

/// <summary>The sample sessions and audio files the preview opens. The songs, people and shows are made up.</summary>
public static class SampleSessions
{
    private static readonly DateTime Now = DateTime.Now;

    // ----- Helpers -----

    private static Clip C(string name, double start, double length, WaveStyle style, int seed, string source = "", double fadeIn = 0, double fadeOut = 0, double gain = 0) => new()
    {
        Name = name, Start = start, Length = length, Style = style, Seed = seed, FadeIn = fadeIn, FadeOut = fadeOut, Gain = gain,
        Source = source.Length > 0 ? source : name + ".wav",
    };

    /// <summary>Clips placed by bar numbers (0-based start bar, end bar exclusive).</summary>
    private static Clip B(double barLen, string name, int fromBar, int toBar, WaveStyle style, int seed, string source = "", double fade = 0) =>
        C(name, fromBar * barLen, (toBar - fromBar) * barLen, style, seed, source, fade, fade);

    private static Track T(string name, string color, double volume, double pan, Clip[] clips, string[]? effects = null,
        TrackKind kind = TrackKind.Audio, bool stereo = true, string input = "Default stereo input", string output = "Master") => new()
    {
        Name = name, Color = color, Kind = kind, Stereo = stereo, Input = kind is TrackKind.Bus or TrackKind.Master ? "" : stereo ? input : input.Replace("stereo", "mono"),
        Output = kind == TrackKind.Master ? "Speakers (Realtek Audio)" : output, Clips = clips, Effects = effects ?? [],
        Volume = volume, DefaultVolume = volume, Pan = pan, DefaultPan = pan,
    };

    private static Track Master(params string[] effects) => T("Master", "#8A8A9A", 0, 0, [], effects, TrackKind.Master);

    // ----- Night Drive: a synthwave song -----

    public static readonly Session NightDrive = Build(() =>
    {
        const double bpm = 108;
        double bar = 60.0 / bpm * 4;
        return new Session
        {
            Title = "Night Drive", FileName = "Night Drive.sesx", Color = "#B4237A", Kind = SessionKind.Song,
            Description = "A synthwave song: drums, bass, lead, pads, vocals and risers, mixed through a drum bus.",
            Template = "Song", Bpm = bpm, Key = "A minor", SampleRate = 48000, BitDepth = 24, Length = 93 * bar,
            LastOpened = Now.AddMinutes(-25), Modified = Now.AddMinutes(-31), Starred = true,
            Tracks =
            [
                T("Drums", "#E5484D", -2, 0,
                [
                    B(bar, "Drum Loop A", 8, 24, WaveStyle.Drums, 11, "Drum Loop A 108.wav"),
                    B(bar, "Drum Loop B (chorus)", 24, 40, WaveStyle.Drums, 12, "Drum Loop B 108.wav"),
                    B(bar, "Drum Loop A", 40, 56, WaveStyle.Drums, 11, "Drum Loop A 108.wav"),
                    B(bar, "Drum Loop B (chorus)", 56, 72, WaveStyle.Drums, 12, "Drum Loop B 108.wav"),
                    B(bar, "Drum Loop B (chorus)", 80, 92, WaveStyle.Drums, 12, "Drum Loop B 108.wav", 0.5),
                ], ["Channel EQ", "Transient Shaper"], output: "Drum Bus"),
                T("Bass", "#F59E0B", -4, 0,
                [
                    B(bar, "Bass Synth – Verse", 8, 40, WaveStyle.Bass, 21, "Bass Synth.wav"),
                    B(bar, "Bass Synth – Verse 2", 40, 72, WaveStyle.Bass, 22, "Bass Synth.wav"),
                    B(bar, "Bass Synth – Outro", 80, 92, WaveStyle.Bass, 23, "Bass Synth.wav", 1),
                ], ["Channel EQ", "Compressor", "Saturation"], stereo: false),
                T("Synth Lead", "#22C3E6", -6, 15,
                [
                    B(bar, "Lead Hook", 24, 40, WaveStyle.Synth, 31, "Lead Hook.wav"),
                    B(bar, "Lead Hook", 56, 72, WaveStyle.Synth, 31, "Lead Hook.wav"),
                    B(bar, "Lead Hook (high)", 80, 92, WaveStyle.Synth, 32, "Lead Hook High.wav", 1),
                ], ["Chorus", "Studio Delay"], TrackKind.Instrument),
                T("Pads", "#8B5CF6", -9, 0,
                [
                    B(bar, "Warm Pad", 0, 40, WaveStyle.Pad, 41, "Warm Pad.wav", 2),
                    B(bar, "Warm Pad", 40, 92, WaveStyle.Pad, 42, "Warm Pad.wav", 3),
                ], ["Studio Reverb"], TrackKind.Instrument),
                T("Lead Vocal", "#10B981", -1, 0,
                [
                    B(bar, "Verse 1", 8, 24, WaveStyle.Vocal, 51, "Lead Vocal_03.wav"),
                    B(bar, "Chorus 1", 24, 40, WaveStyle.Vocal, 52, "Lead Vocal_05.wav"),
                    B(bar, "Verse 2", 40, 56, WaveStyle.Vocal, 53, "Lead Vocal_07.wav"),
                    B(bar, "Chorus 2", 56, 72, WaveStyle.Vocal, 54, "Lead Vocal_05.wav"),
                    B(bar, "Bridge", 72, 80, WaveStyle.Vocal, 55, "Lead Vocal_09.wav"),
                    B(bar, "Final Chorus", 80, 92, WaveStyle.Vocal, 56, "Lead Vocal_10.wav", 1),
                ], ["Noise Gate", "Channel EQ", "Compressor", "De-esser", "Studio Reverb"], stereo: false, input: "Mic 1 (Focusrite stereo input)"),
                T("Vocal Harmony", "#34D399", -8, -20,
                [
                    B(bar, "Harmony – Chorus 1", 24, 40, WaveStyle.Vocal, 61, "Harmony_02.wav"),
                    B(bar, "Harmony – Chorus 2", 56, 72, WaveStyle.Vocal, 62, "Harmony_02.wav"),
                    B(bar, "Harmony – Final", 80, 92, WaveStyle.Vocal, 63, "Harmony_04.wav", 1),
                ], ["Channel EQ", "Doubler"], stereo: false, input: "Mic 1 (Focusrite stereo input)"),
                T("FX", "#94A3B8", -10, 0,
                [
                    B(bar, "Riser", 6, 8, WaveStyle.Riser, 71, "Riser Long.wav"),
                    B(bar, "Impact", 8, 9, WaveStyle.Impact, 72, "Impact Deep.wav"),
                    B(bar, "Riser", 22, 24, WaveStyle.Riser, 73, "Riser Long.wav"),
                    B(bar, "Impact", 24, 25, WaveStyle.Impact, 74, "Impact Deep.wav"),
                    B(bar, "Riser", 70, 72, WaveStyle.Riser, 75, "Riser Long.wav"),
                    B(bar, "Riser", 78, 80, WaveStyle.Riser, 76, "Riser Long.wav"),
                ], ["Studio Delay"]),
                T("Drum Bus", "#F87171", 0, 0, [], ["Bus Compressor", "Tape Saturation"], TrackKind.Bus),
                Master("Mastering EQ", "Multiband Compressor", "Limiter"),
            ],
            Markers =
            [
                new("Intro", 0), new("Verse 1", 8 * bar), new("Chorus", 24 * bar), new("Verse 2", 40 * bar),
                new("Chorus 2", 56 * bar), new("Bridge", 72 * bar), new("Final chorus", 80 * bar), new("End", 92 * bar),
            ],
        };
    });

    // ----- Porch Light Sessions: a two-person podcast episode -----

    public static readonly Session Podcast = Build(() => new Session
    {
        Title = "Porch Light Sessions – Ep. 12", FileName = "Porch Light Ep12.sesx", Color = "#0EA5E9", Kind = SessionKind.Podcast,
        Description = "A podcast episode: host and guest mics, theme music, a sponsor read, stingers and room tone.",
        Template = "Podcast", Bpm = 100, SampleRate = 48000, BitDepth = 24, Length = 1990,
        LastOpened = Now.AddHours(-5), Modified = Now.AddHours(-5.2),
        Tracks =
        [
            T("Theme Music", "#8B5CF6", -14, 0,
            [
                C("Theme – intro", 0, 24, WaveStyle.Music, 101, "Porch Light Theme.wav", 0, 4),
                C("Theme – outro", 1952, 36, WaveStyle.Music, 102, "Porch Light Theme.wav", 2, 6),
            ], ["Channel EQ"]),
            T("Host – Dana", "#0EA5E9", 0, -5,
            [
                C("Segment 1", 18, 622, WaveStyle.Speech, 111, "Dana_mic_01.wav"),
                C("Segment 2", 702, 576, WaveStyle.Speech, 112, "Dana_mic_02.wav"),
                C("Segment 3", 1342, 606, WaveStyle.Speech, 113, "Dana_mic_03.wav"),
            ], ["Noise Reduction", "Channel EQ", "Compressor", "De-esser"], stereo: false, input: "Mic 1 (USB interface)"),
            T("Guest – Marcus", "#14B8A6", -1, 5,
            [
                C("Segment 1", 40, 598, WaveStyle.Speech, 121, "Marcus_mic_01.wav"),
                C("Segment 2", 706, 570, WaveStyle.Speech, 122, "Marcus_mic_02.wav"),
                C("Segment 3", 1346, 594, WaveStyle.Speech, 123, "Marcus_mic_03.wav"),
            ], ["Noise Reduction", "Channel EQ", "Compressor"], stereo: false, input: "Mic 2 (USB interface)"),
            T("Sponsor Read", "#F59E0B", -2, 0, [C("Sponsor read", 641, 58, WaveStyle.Speech, 131, "Ad read – Lantern Coffee.wav", 0.2, 0.5)], ["Channel EQ"], stereo: false),
            T("Stingers", "#E5484D", -9, 0,
            [
                C("Stinger", 636, 5, WaveStyle.Impact, 141, "Stinger.wav"),
                C("Stinger", 1278, 5, WaveStyle.Impact, 142, "Stinger.wav"),
                C("Stinger", 1338, 4, WaveStyle.Riser, 143, "Swell.wav"),
            ]),
            T("Room Tone", "#94A3B8", -24, 0, [C("Room tone", 0, 1990, WaveStyle.Ambience, 151, "Room tone.wav", 1, 3)]),
            Master("Loudness to -16 LUFS", "Limiter"),
        ],
        Markers =
        [
            new("Cold open", 0), new("Segment 1", 18), new("Sponsor break", 640), new("Segment 2", 702),
            new("Segment 3", 1342), new("Outro", 1952),
        ],
    });

    // ----- Kitchen Demo: an acoustic song recorded at home -----

    public static readonly Session KitchenDemo = Build(() =>
    {
        const double bpm = 92;
        double bar = 60.0 / bpm * 4;
        return new Session
        {
            Title = "Kitchen Demo", FileName = "Kitchen Demo.sesx", Color = "#F59E0B", Kind = SessionKind.Song,
            Description = "An acoustic demo recorded at home: two guitars, vocal, upright bass, shaker and room mics.",
            Template = "Acoustic band", Bpm = bpm, Key = "G major", SampleRate = 44100, BitDepth = 24, Length = 65 * bar,
            LastOpened = Now.AddDays(-1).AddHours(-2), Modified = Now.AddDays(-1).AddHours(-2.5),
            Tracks =
            [
                T("Acoustic Gtr L", "#F59E0B", -3, -45, [B(bar, "Acoustic – take 2", 0, 64, WaveStyle.Guitar, 201, "Acoustic L_02.wav", 1)], ["Channel EQ", "Compressor"], stereo: false),
                T("Acoustic Gtr R", "#FBBF24", -4, 45, [B(bar, "Acoustic – double", 4, 64, WaveStyle.Guitar, 202, "Acoustic R_04.wav", 1)], ["Channel EQ"], stereo: false),
                T("Lead Vocal", "#10B981", 0, 0,
                [
                    B(bar, "Verse 1", 4, 20, WaveStyle.Vocal, 211, "Vocal_02.wav"),
                    B(bar, "Chorus", 20, 32, WaveStyle.Vocal, 212, "Vocal_04.wav"),
                    B(bar, "Verse 2", 36, 52, WaveStyle.Vocal, 213, "Vocal_06.wav"),
                    B(bar, "Last chorus", 52, 64, WaveStyle.Vocal, 214, "Vocal_07.wav", 1),
                ], ["Channel EQ", "Compressor", "Plate Reverb"], stereo: false, input: "Mic 1 (USB interface)"),
                T("Upright Bass", "#B45309", -5, 0, [B(bar, "Upright", 4, 64, WaveStyle.Bass, 221, "Upright_01.wav", 1)], ["Channel EQ"], stereo: false),
                T("Shaker", "#E5484D", -15, 30, [B(bar, "Shaker", 20, 64, WaveStyle.Drums, 231, "Shaker.wav", 1)]),
                T("Room Mics", "#94A3B8", -18, 0, [B(bar, "Room", 0, 64, WaveStyle.Ambience, 241, "Room pair.wav", 1)]),
                Master("Channel EQ", "Limiter"),
            ],
            Markers = [new("Intro", 0), new("Verse 1", 4 * bar), new("Chorus", 20 * bar), new("Verse 2", 36 * bar), new("Last chorus", 52 * bar), new("End", 64 * bar)],
        };
    });

    // ----- Trailer Hit Pack: sound design -----

    public static readonly Session TrailerHits = Build(() => new Session
    {
        Title = "Trailer Hit Pack", FileName = "Trailer Hits.sesx", Color = "#8B5CF6", Kind = SessionKind.SoundDesign,
        Description = "Sound design for a trailer: impacts, whooshes, a drone bed and sub drops, ready to bounce one by one.",
        Template = "Sound design", Bpm = 90, SampleRate = 96000, BitDepth = 32, Length = 50,
        LastOpened = Now.AddDays(-3), Modified = Now.AddDays(-3.1), Starred = true,
        Tracks =
        [
            T("Impacts", "#E5484D", -3, 0, Enumerable.Range(0, 6).Select(i => C($"Impact {i + 1:00}", i * 8, 4.5, WaveStyle.Impact, 301 + i, $"Impact {i + 1:00}.wav")).ToArray(), ["Saturation", "Limiter"]),
            T("Whooshes", "#22C3E6", -6, 0, Enumerable.Range(0, 6).Select(i => C($"Whoosh {i + 1:00}", i * 8 + 4.8, 2.8, WaveStyle.Riser, 311 + i, $"Whoosh {i + 1:00}.wav")).ToArray(), ["Doppler", "Studio Reverb"]),
            T("Drone Bed", "#8B5CF6", -12, 0, [C("Dark drone", 0, 49, WaveStyle.Pad, 321, "Dark drone.wav", 4, 6)], ["Low-pass filter", "Studio Reverb"]),
            T("Sub Drops", "#F59E0B", -6, 0, Enumerable.Range(0, 3).Select(i => C($"Sub drop {i + 1}", i * 16, 6, WaveStyle.Impact, 331 + i, "Sub drop.wav")).ToArray(), ["Channel EQ"], stereo: false),
            Master("Limiter"),
        ],
        Markers = Enumerable.Range(0, 6).Select(i => new Marker($"Hit {i + 1:00}", i * 8)).ToArray(),
    });

    private static Session Build(Func<Session> make) => make().Link();

    public static readonly Session[] All = [NightDrive, Podcast, KitchenDemo, TrailerHits];

    /// <summary>Most recently opened first.</summary>
    public static IEnumerable<Session> Recent => All.OrderByDescending(s => s.LastOpened);

    // ----- Single audio files for the Waveform editor -----

    public static readonly AudioFile VocalTake = new()
    {
        Name = "Lead Vocal_05.wav", Format = "WAV", Style = WaveStyle.Vocal, Length = 52.4, SampleRate = 48000, BitDepth = 24, Channels = 1,
        Bpm = 108, Seed = 52, Color = "#10B981", Description = "Chorus vocal take from Night Drive.", Modified = Now.AddMinutes(-40), Starred = true,
        Markers = [new("Breath", 8.7), new("Pitchy note", 21.3), new("Best line", 33.1)],
    };

    public static readonly AudioFile Interview = new()
    {
        Name = "Interview – raw.wav", Format = "WAV", Style = WaveStyle.Speech, Length = 184.2, SampleRate = 44100, BitDepth = 16, Channels = 2,
        Seed = 112, Color = "#0EA5E9", Description = "Unedited interview recording for the podcast.", Modified = Now.AddHours(-6),
        Markers = [new("Start", 2.1), new("Cough", 47.5), new("Good quote", 96.2), new("Phone rings", 141.8)],
    };

    public static readonly AudioFile Creek = new()
    {
        Name = "Creek Morning.flac", Format = "FLAC", Style = WaveStyle.Ambience, Length = 75, SampleRate = 96000, BitDepth = 24, Channels = 2,
        Seed = 151, Color = "#14B8A6", Description = "Field recording of a creek with birds, for ambience beds.", Modified = Now.AddDays(-2),
        Markers = [new("Bird", 18.4), new("Wind gust", 52)],
    };

    public static readonly AudioFile GuitarDi = new()
    {
        Name = "Guitar DI – Riff.wav", Format = "WAV", Style = WaveStyle.Guitar, Length = 22.6, SampleRate = 48000, BitDepth = 24, Channels = 1,
        Bpm = 92, Seed = 202, Color = "#F59E0B", Description = "Clean DI guitar riff, ready for amp simulation.", Modified = Now.AddDays(-1),
        Markers = [new("Riff", 0.5), new("Repeat", 10.9)],
    };

    public static readonly AudioFile DrumLoop = new()
    {
        Name = "Drum Loop A 108.aif", Format = "AIFF", Style = WaveStyle.Drums, Length = 8.89, SampleRate = 44100, BitDepth = 16, Channels = 2,
        Bpm = 108, Seed = 11, Color = "#E5484D", Description = "Four-bar drum loop at 108 BPM.", Modified = Now.AddDays(-4),
        Markers = [new("Bar 2", 2.22), new("Bar 3", 4.44), new("Bar 4", 6.67)],
    };

    public static readonly AudioFile[] Files = [VocalTake, Interview, Creek, GuitarDi, DrumLoop];
}
