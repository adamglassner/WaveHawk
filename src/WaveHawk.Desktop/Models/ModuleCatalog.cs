namespace WaveHawk.Models;

/// <summary>
/// Every section of WaveHawk. Home, Multitrack, Waveform, Projects, Add-ons and File formats have their own preview
/// pages; everything else uses the generic ComingSoonView built from this data. Add a module here and it appears in
/// the sidebar automatically.
/// </summary>
public static class ModuleCatalog
{
    public static readonly ModuleInfo Home = new()
    {
        Key = "home", Title = "Home", Glyph = Ic.Home, IsComingSoon = false,
        Tagline = "Recent sessions and audio files, add-ons and templates.",
    };

    public static readonly ModuleInfo Multitrack = new()
    {
        Key = "multitrack", Title = "Multitrack", Glyph = Ic.Layers, IsComingSoon = false,
        Tagline = "Arrange clips on tracks, with the editor and the mixer (like Audition's Multitrack view).",
    };

    public static readonly ModuleInfo Waveform = new()
    {
        Key = "waveform", Title = "Waveform", Glyph = Ic.Pulse, IsComingSoon = false,
        Tagline = "Edit a single audio file: select, cut, apply effects, waveform and spectral view (like Audacity).",
    };

    public static readonly ModuleInfo Projects = new()
    {
        Key = "projects", Title = "Projects", Glyph = Ic.FolderOpen, IsComingSoon = false,
        Tagline = "Every session and audio file you've opened, plus templates to start a new one.",
    };

    public static readonly ModuleInfo AddOnsPage = new()
    {
        Key = "addons", Title = "Add-ons", Glyph = Ic.Puzzle, IsComingSoon = false,
        Tagline = "Beat Studio, Tab Studio, Loop Studio and other studios that plug into WaveHawk.",
    };

    public static readonly ModuleInfo Formats = new()
    {
        Key = "formats", Title = "File formats", Glyph = Ic.Formats, IsComingSoon = false,
        Tagline = "Audio, sessions from other apps, tabs, MIDI, instruments and plug-ins WaveHawk will open.",
    };

    public static readonly IReadOnlyList<ModuleInfo> Sidebar =
    [
        Home,
        Multitrack,
        Waveform,
        Projects,
        AddOnsPage,
        Formats,
        new()
        {
            Key = "record", Title = "Record", Glyph = Ic.Mic,
            Tagline = "Record one take or many tracks at once, with punch-in and loop recording.",
            Description = "Pick your audio interface, arm the tracks you want and record. Record several mics at once, punch in to fix a line, loop-record a section to collect takes and comp the best parts together. Input monitoring, a count-in, a metronome and level meters help you get a clean take.",
            PrimaryAction = "Start recording",
            Kpis = ["Inputs", "Takes today", "Recording time", "Disk space left"],
            Columns = ["Take", "Track", "Length", "Recorded"],
            Features =
            [
                "ASIO, WASAPI and WDM audio devices",
                "Record many tracks at once",
                "Punch in and punch out",
                "Loop recording with take lanes",
                "Comping: pick the best parts of each take",
                "Input monitoring with low latency",
                "Count-in and metronome",
                "Timed recording (start and stop at set times)",
                "Record what your PC is playing",
                "Remote guest recording for podcasts",
            ],
        },
        new()
        {
            Key = "effects", Title = "Effects & plug-ins", Glyph = Ic.Effects,
            Tagline = "Built-in effects, the effects rack, and VST3, VST, CLAP and LV2 plug-ins.",
            Description = "Every track and clip gets an effects rack. WaveHawk comes with the usual studio effects (EQ, compression, reverb, delay, noise reduction, pitch and time) and hosts your own VST3, VST 2, CLAP and LV2 plug-ins. Effects can be applied for good in the Waveform editor or kept live in a session, with presets and favorites.",
            PrimaryAction = "Scan for plug-ins",
            Kpis = ["Built-in effects", "Plug-ins found", "Favorites", "Presets"],
            Columns = ["Effect", "Type", "Maker", "Used in"],
            Features =
            [
                "Parametric and graphic EQ",
                "Compressor, limiter, gate and de-esser",
                "Reverb, delay, chorus, flanger and phaser",
                "Noise reduction, click and hum removal",
                "Pitch correction and pitch shift",
                "Time stretch without changing pitch",
                "Amplify, normalize, fade and envelope",
                "Loudness match (LUFS)",
                "VST3, VST 2, CLAP and LV2 plug-ins",
                "Effect presets and favorites",
                "Sidechain routing",
                "Plug-in delay compensation",
            ],
        },
        new()
        {
            Key = "library", Title = "Sounds & loops", Glyph = Ic.Library,
            Tagline = "Browse your samples, loops and sound effects, and preview them in time.",
            Description = "A browser for every sound on your PC: samples, loops, sound effects and recordings. Search by name, tempo, key or tag, preview sounds in time with your session, and drag them onto a track. Favorite the sounds you use most and keep folders of packs.",
            PrimaryAction = "Add a folder",
            Kpis = ["Sounds", "Loops", "Folders", "Favorites"],
            Columns = ["Sound", "Type", "Tempo", "Key", "Length"],
            Features =
            [
                "Browse folders of samples and loops",
                "Search by name, tempo, key and tag",
                "Preview in time with the session",
                "Drag onto a track",
                "Favorites and collections",
                "Detect tempo and key automatically",
            ],
        },
        new()
        {
            Key = "export", Title = "Export & batch", Glyph = Ic.Export,
            Tagline = "Mix down, export stems, batch convert files and burn CDs.",
            Description = "Export a session as a mixdown or as stems (one file per track), in any format WaveHawk saves. Batch process a folder of files with the same effects and conversion, burn an audio CD with track markers, and publish podcast episodes with chapters and artwork.",
            PrimaryAction = "Export mixdown",
            Kpis = ["Exports this week", "Batch jobs", "Presets"],
            Columns = ["Export", "Format", "Size", "Exported"],
            Features =
            [
                "Mixdown of a whole session or a selection",
                "Stems: one file per track or bus",
                "WAV, FLAC, MP3, AAC, Ogg, Opus and more",
                "Sample rate and bit depth conversion with dither",
                "Batch process a folder of files",
                "Export presets",
                "Burn audio CDs and make DDP images",
                "Podcast publishing with chapters and artwork",
                "Video: put the mix back into a video file",
            ],
        },
    ];

    public static readonly ModuleInfo Settings = new()
    {
        Key = "settings", Title = "Settings", Glyph = Ic.Settings,
        Tagline = "Appearance, audio device, recording, plug-in folders and more.",
        Description = "Choose light or dark mode, your audio interface and buffer size, the default sample rate and bit depth for new sessions, where recordings are saved, which folders to scan for plug-ins, the metronome sound, keyboard shortcuts (with Audition, Audacity and FL Studio layouts), and make WaveHawk the default app for audio files.",
        PrimaryAction = "Save",
        Columns = ["Setting", "Value"],
        Features =
        [
            "Light, dark or match Windows",
            "Audio device and buffer size",
            "Default sample rate and bit depth",
            "Recording folder",
            "Plug-in folders",
            "Metronome sound and count-in",
            "Keyboard shortcuts (Audition, Audacity or FL Studio layout)",
            "Make WaveHawk the default for audio files",
        ],
    };

    public static IEnumerable<ModuleInfo> All => Sidebar.Append(Settings);

    public static ModuleInfo? Find(string key) => All.FirstOrDefault(m => m.Key == key);
}
