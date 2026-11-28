namespace WaveHawk.Models;

public enum AddOnPreview { None, StepSequencer, Tablature, Loops, Score, LiveGrid }

/// <summary>An optional studio that plugs into WaveHawk (FL Studio-, Guitar Pro-, GarageBand-style and more).</summary>
public sealed class AddOn
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    /// <summary>"Like FL Studio": the apps whose way of working it follows.</summary>
    public required string LikeApps { get; init; }
    public required string Glyph { get; init; }
    public required string Color { get; init; }
    public required string Tagline { get; init; }
    public string Description { get; init; } = "";
    public string[] Features { get; init; } = [];
    /// <summary>File extensions it opens or saves (matched against <see cref="FileFormats"/>).</summary>
    public string[] Formats { get; init; } = [];
    public AddOnPreview Preview { get; init; }
}

public sealed record StepRow(string Name, string Color, bool[] Steps);

public sealed record TabNote(int Position, int String, int Fret);

public sealed record Loop(string Name, string Category, int Bpm, string Key, int Bars, WaveStyle Style, int Seed);

public static class AddOns
{
    public static readonly AddOn BeatStudio = new()
    {
        Key = "beat", Name = "Beat Studio", LikeApps = "Like FL Studio", Glyph = Ic.Grid, Color = "#F97316", Preview = AddOnPreview.StepSequencer,
        Tagline = "Patterns, a step sequencer, piano roll and a playlist for making beats.",
        Description = "Build beats pattern by pattern: program drums in the step sequencer, write melodies and chords in the piano roll, then arrange the patterns in a playlist. Patterns drop straight into a multitrack session as instrument tracks, so you can record vocals over them with the rest of WaveHawk.",
        Features =
        [
            "Channel rack with a 16-step sequencer", "Piano roll with ghost notes, scales and chord stamps", "Pattern playlist with clips and automation",
            "Swing, velocity, pan and pitch per step", "Built-in drum machine, sampler and synths", "Slicer for chopping loops",
            "Import FL Studio projects (.flp)", "Export patterns as MIDI or audio",
        ],
        Formats = [".flp", ".fst", ".mid", ".wav", ".sf2", ".sfz"],
    };

    public static readonly AddOn TabStudio = new()
    {
        Key = "tab", Name = "Tab Studio", LikeApps = "Like Guitar Pro", Glyph = Ic.Guitar, Color = "#0EA5E9", Preview = AddOnPreview.Tablature,
        Tagline = "Guitar and bass tablature with standard notation and playback.",
        Description = "Write and read tabs for guitar, bass, ukulele and other fretted instruments, with standard notation underneath. Hear the score played back, slow it down with the speed trainer, loop a tricky bar, and use the tuner, chord diagrams and scale finder. Tabs can be dragged into a session as a MIDI track to play along to.",
        Features =
        [
            "Tablature and standard notation together", "Bends, slides, hammer-ons, palm muting and other techniques", "Realistic playback with a mixer per instrument",
            "Speed trainer and bar looping", "Tuner, chord diagrams and scale finder", "Drop tunings and capo",
            "Open Guitar Pro files (.gp, .gpx, .gp5, .gp4, .gp3)", "Open Power Tab, TuxGuitar and MusicXML",
        ],
        Formats = [".gp", ".gpx", ".gp5", ".gp4", ".gp3", ".ptb", ".tg", ".musicxml", ".mxl", ".mid"],
    };

    public static readonly AddOn LoopStudio = new()
    {
        Key = "loop", Name = "Loop Studio", LikeApps = "Like GarageBand", Glyph = Ic.Loop, Color = "#10B981", Preview = AddOnPreview.Loops,
        Tagline = "A loop library, smart instruments and a virtual drummer for quick songs.",
        Description = "Put a song together quickly from a library of loops that follow your session's tempo and key. Play smart instruments (strummed guitar, piano chords, bass) from your computer keyboard or a MIDI keyboard, let the virtual drummer play along, and learn to play with built-in lessons.",
        Features =
        [
            "Loop browser that follows the session tempo and key", "Smart guitar, keys, bass and strings", "Virtual drummer with styles and fills",
            "Live loops grid for jamming", "Musical typing (play notes with your keyboard)", "Lessons for piano and guitar",
            "Import GarageBand projects (.band)", "Apple Loops, REX and ACID loops",
        ],
        Formats = [".band", ".caf", ".aif", ".aiff", ".rx2", ".wav", ".mid"],
    };

    public static readonly AddOn ScoreStudio = new()
    {
        Key = "score", Name = "Score Studio", LikeApps = "Like MuseScore, Sibelius and Finale", Glyph = Ic.MusicNote, Color = "#8B5CF6", Preview = AddOnPreview.Score,
        Tagline = "Sheet music: write scores for any instrument and print parts.",
        Description = "Write music in standard notation for bands, choirs and orchestras. Enter notes with the mouse, keyboard or a MIDI keyboard, add lyrics, dynamics and chord symbols, and print a full score and the parts for each player. Scores play back through WaveHawk's instruments and can be bounced to audio.",
        Features =
        [
            "Note entry by mouse, keyboard or MIDI", "Lyrics, chord symbols and dynamics", "Parts for each instrument",
            "Page layout and printing (PDF through PaperHawk)", "Transposing instruments", "Playback with articulations",
            "MusicXML, MuseScore and MIDI files", "Import Sibelius and Finale files",
        ],
        Formats = [".mscz", ".musicxml", ".mxl", ".mid", ".sib", ".musx", ".ly", ".abc"],
    };

    public static readonly AddOn LiveGrid = new()
    {
        Key = "live", Name = "Live Grid", LikeApps = "Like Ableton Live", Glyph = Ic.Apps, Color = "#E5484D", Preview = AddOnPreview.LiveGrid,
        Tagline = "Launch clips and scenes live, with warping and controller support.",
        Description = "Play your music live: arrange clips in a grid of tracks and scenes, launch them in time, and record your performance back into the arrangement. Audio clips warp to the tempo, and pad controllers light up to match the grid.",
        Features =
        [
            "Clip and scene launching", "Audio warping that follows the tempo", "Follow actions",
            "Record a performance to the timeline", "Pad controller support (MIDI)", "Import Ableton Live sets (.als)",
        ],
        Formats = [".als", ".alp", ".wav", ".mid"],
    };

    public static readonly AddOn PodcastStudio = new()
    {
        Key = "podcast", Name = "Podcast Studio", LikeApps = "Like Hindenburg and Descript", Glyph = Ic.PersonVoice, Color = "#14B8A6",
        Tagline = "Edit speech by editing the transcript, then publish at the right loudness.",
        Description = "Record or import interviews, get a transcript, and cut words, ums and long pauses by deleting them from the text. Each voice is levelled automatically, the episode is set to podcast loudness (-16 LUFS), and chapters, show notes and artwork are added before export.",
        Features =
        [
            "Transcript editing (delete text to cut audio)", "Remove filler words and long pauses", "Voice levelling per speaker",
            "Loudness to -16 or -19 LUFS", "Chapters and show notes", "Remote guest recording",
        ],
        Formats = [".wav", ".mp3", ".m4a", ".nhsx", ".srt", ".vtt"],
    };

    public static readonly AddOn InstrumentRack = new()
    {
        Key = "instruments", Name = "Instrument Rack", LikeApps = "Like Kontakt", Glyph = Ic.Keyboard, Color = "#F59E0B",
        Tagline = "Samplers and synths: SFZ, SoundFont and multisampled instruments.",
        Description = "Play sampled and synthesized instruments on instrument tracks. Load SFZ and SoundFont libraries, build your own multisampled instruments by dropping in recordings, and shape sounds with filters, envelopes and LFOs.",
        Features =
        [
            "SFZ, SoundFont (.sf2, .sf3) and DLS instruments", "Drag-and-drop multisampling", "Subtractive, FM and wavetable synths",
            "Round robins and velocity layers", "Hosts VST3, VST and CLAP instruments", "Presets shared with Beat Studio",
        ],
        Formats = [".sfz", ".sf2", ".sf3", ".dls", ".exs", ".vst3", ".clap"],
    };

    public static readonly AddOn MasteringSuite = new()
    {
        Key = "mastering", Name = "Mastering Suite", LikeApps = "Like iZotope Ozone", Glyph = Ic.Gauge, Color = "#B4237A",
        Tagline = "Finish a mix: EQ, multiband compression, stereo width and a limiter.",
        Description = "Make a finished mix sound its best on every speaker. Compare against a reference track, use the assistant to suggest a starting chain, and hit loudness targets for streaming services, CD and podcasts. Export several versions (streaming, CD, vinyl) in one go.",
        Features =
        [
            "Mastering EQ and dynamic EQ", "Multiband compressor", "Stereo imager", "True-peak limiter",
            "Reference track matching", "Loudness targets (Spotify, Apple Music, YouTube, CD)", "Dither for 16-bit export", "Batch export of several masters",
        ],
        Formats = [".wav", ".flac", ".ddp", ".cue"],
    };

    public static readonly AddOn[] All = [BeatStudio, TabStudio, LoopStudio, ScoreStudio, LiveGrid, PodcastStudio, InstrumentRack, MasteringSuite];

    public static AddOn? Find(string key) => All.FirstOrDefault(a => a.Key == key);

    // ----- Preview content -----

    private static bool[] P(string pattern) => pattern.Where(c => c != ' ').Select(c => c == 'x').ToArray();

    /// <summary>The sample beat in Beat Studio (16 steps).</summary>
    public static StepRow[] SampleBeat() =>
    [
        new("Kick", "#F97316", P("x... ..x. x... ....")),
        new("Snare", "#E5484D", P(".... x... .... x...")),
        new("Clap", "#F59E0B", P(".... x... .... x..x")),
        new("Closed hat", "#22C3E6", P("x.x. x.x. x.x. x.xx")),
        new("Open hat", "#0EA5E9", P(".... ...x .... ...x")),
        new("Perc", "#8B5CF6", P("..x. .... .x.. ..x.")),
    ];

    /// <summary>The sample riff in Tab Studio: two bars of eighth-note positions (0 to 15), string 0 = high e.</summary>
    public static readonly TabNote[] SampleRiff =
    [
        new(0, 5, 0), new(1, 5, 3), new(2, 4, 0), new(3, 4, 2), new(4, 3, 0), new(5, 3, 2), new(6, 4, 2), new(7, 5, 3),
        new(8, 5, 0), new(8, 4, 2), new(8, 3, 2), new(10, 2, 0), new(11, 1, 0), new(12, 0, 0), new(13, 1, 0), new(14, 2, 0), new(15, 3, 2),
    ];

    public static readonly string[] Tuning = ["e", "B", "G", "D", "A", "E"];

    public static readonly Loop[] SampleLoops =
    [
        new("Sunset Keys 01", "Keys", 108, "A minor", 4, WaveStyle.Pad, 401),
        new("Boom Bap Kit 03", "Drums", 92, "", 2, WaveStyle.Drums, 402),
        new("Fuzz Bass Walk", "Bass", 108, "A minor", 4, WaveStyle.Bass, 403),
        new("Bright Strum 02", "Guitar", 92, "G major", 2, WaveStyle.Guitar, 404),
        new("Arp Sparkle", "Synth", 120, "C major", 4, WaveStyle.Synth, 405),
        new("Brush Groove", "Drums", 84, "", 4, WaveStyle.Drums, 406),
        new("Choir Swell", "Vocals", 100, "D minor", 8, WaveStyle.Pad, 407),
        new("Lo-fi Vinyl Bed", "Texture", 80, "", 8, WaveStyle.Ambience, 408),
    ];

    public static readonly string[] LiveScenes = ["Intro", "Verse", "Build", "Drop", "Breakdown"];
    public static readonly string[] LiveTracks = ["Drums", "Bass", "Keys", "Vox chops"];
}
