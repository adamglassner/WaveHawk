namespace WaveHawk.Models;

/// <summary>How a clip's (made-up) audio behaves over time. Drives the waveform and spectral pictures (see <see cref="Wave"/>).</summary>
public enum WaveStyle { Drums, Bass, Synth, Pad, Vocal, Speech, Guitar, Music, Ambience, Riser, Impact }

public enum TrackKind { Audio, Instrument, Bus, Master }

/// <summary>Where a sample session came from (what kind of project it is).</summary>
public enum SessionKind { Song, Podcast, SoundDesign }

/// <summary>A piece of audio placed on a track, from <see cref="Start"/> for <see cref="Length"/> seconds.</summary>
public sealed class Clip
{
    public required string Name { get; init; }
    public required double Start { get; init; }
    public required double Length { get; init; }
    public required WaveStyle Style { get; init; }
    public int Seed { get; init; }
    /// <summary>Clip gain in dB.</summary>
    public double Gain { get; init; }
    public double FadeIn { get; init; }
    public double FadeOut { get; init; }
    /// <summary>The file the clip plays, e.g. "Lead Vocal_04.wav".</summary>
    public string Source { get; init; } = "";
    public Track Track { get; internal set; } = null!;
    public double End => Start + Length;
}

/// <summary>A track (or bus / master) in a multitrack session. Mute, solo, arm, volume and pan can change.</summary>
public sealed class Track
{
    public required string Name { get; init; }
    public TrackKind Kind { get; init; } = TrackKind.Audio;
    public required string Color { get; init; }
    public string Input { get; init; } = "Default stereo input";
    public string Output { get; init; } = "Master";
    public bool Stereo { get; init; } = true;
    public string[] Effects { get; init; } = [];
    public Clip[] Clips { get; init; } = [];

    public double Volume { get; set; }
    public double Pan { get; set; }
    public bool Mute { get; set; }
    public bool Solo { get; set; }
    public bool Arm { get; set; }

    /// <summary>The starting values, so the self-test and "Reset mixer" can put everything back.</summary>
    public double DefaultVolume { get; init; }
    public double DefaultPan { get; init; }

    public Session Session { get; internal set; } = null!;
    public bool HasClips => Clips.Length > 0;
    public string KindText => Kind switch
    {
        TrackKind.Instrument => "Instrument track",
        TrackKind.Bus => "Bus",
        TrackKind.Master => "Master",
        _ => Stereo ? "Stereo audio track" : "Mono audio track",
    };

    public void Reset()
    {
        Volume = DefaultVolume;
        Pan = DefaultPan;
        Mute = Solo = Arm = false;
    }
}

public sealed record Marker(string Name, double Time);

/// <summary>A multitrack session (like an Audition .sesx file).</summary>
public sealed class Session
{
    public required string Title { get; init; }
    public required string FileName { get; init; }
    public required string Color { get; init; }
    public SessionKind Kind { get; init; }
    public string Description { get; init; } = "";
    public string Template { get; init; } = "";
    public double Bpm { get; init; } = 120;
    public int BeatsPerBar { get; init; } = 4;
    public string Key { get; init; } = "";
    public int SampleRate { get; init; } = 48000;
    public int BitDepth { get; init; } = 24;
    public required double Length { get; init; }
    public Track[] Tracks { get; init; } = [];
    public Marker[] Markers { get; init; } = [];
    public DateTime LastOpened { get; init; }
    public DateTime Modified { get; init; }
    public bool Starred { get; init; }

    public double BarLength => 60.0 / Bpm * BeatsPerBar;
    public int ClipCount => Tracks.Sum(t => t.Clips.Length);
    public IEnumerable<Clip> AllClips => Tracks.SelectMany(t => t.Clips);
    public string TracksText => $"{Tracks.Length} tracks";
    public string KindText => Kind switch
    {
        SessionKind.Podcast => "Podcast",
        SessionKind.SoundDesign => "Sound design",
        _ => "Song",
    };
    public string FormatText => $"{SampleRate / 1000.0:0.#} kHz · {BitDepth}-bit";
    public string TempoText => Kind == SessionKind.Song ? $"{Bpm:0} BPM · {Key}" : $"{Tc.Short(Length)} long";

    /// <summary>True when the track would be heard: not muted, and (if anything is soloed) soloed itself.</summary>
    public bool IsAudible(Track t)
    {
        if (t.Kind == TrackKind.Master) return true;
        if (t.Mute) return false;
        bool anySolo = Tracks.Any(x => x.Solo);
        return !anySolo || t.Solo || t.Kind == TrackKind.Bus;
    }

    internal Session Link()
    {
        foreach (var t in Tracks)
        {
            t.Session = this;
            foreach (var c in t.Clips) c.Track = t;
        }
        return this;
    }

    public void ResetMixer()
    {
        foreach (var t in Tracks) t.Reset();
    }
}

/// <summary>A single audio file for the Waveform editor (like opening a .wav in Audacity).</summary>
public sealed class AudioFile
{
    public required string Name { get; init; }
    public required string Format { get; init; }
    public required WaveStyle Style { get; init; }
    public required double Length { get; init; }
    public int SampleRate { get; init; } = 48000;
    public int BitDepth { get; init; } = 24;
    public int Channels { get; init; } = 2;
    public double Bpm { get; init; } = 100;
    public int Seed { get; init; }
    public string Color { get; init; } = "#B4237A";
    public string Description { get; init; } = "";
    public Marker[] Markers { get; init; } = [];
    public DateTime Modified { get; init; }
    public bool Starred { get; init; }

    public string ChannelsText => Channels == 1 ? "Mono" : "Stereo";
    public string FormatText => $"{Format} · {SampleRate / 1000.0:0.#} kHz · {BitDepth}-bit · {ChannelsText}";

    /// <summary>Size of the uncompressed audio (compressed formats are smaller, roughly).</summary>
    public double SizeMb
    {
        get
        {
            double raw = Length * SampleRate * BitDepth / 8.0 * Channels / 1_048_576.0;
            return Format switch { "FLAC" => raw * 0.58, "MP3" => Length * 320 / 8.0 / 1024.0, _ => raw };
        }
    }
}

/// <summary>Time formatting.</summary>
public static class Tc
{
    /// <summary>"1:23.456" (or "1:02:03.456" past an hour), like Audition's time display.</summary>
    public static string Clock(double seconds)
    {
        if (seconds < 0) seconds = 0;
        var t = TimeSpan.FromSeconds(seconds);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}.{t.Milliseconds:000}" : $"{t.Minutes}:{t.Seconds:00}.{t.Milliseconds:000}";
    }

    /// <summary>"3:24" or "1:02:03".</summary>
    public static string Short(double seconds)
    {
        if (seconds < 0) seconds = 0;
        var t = TimeSpan.FromSeconds(Math.Round(seconds));
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
    }

    /// <summary>"Bar 12 · Beat 3" for songs.</summary>
    public static string Bars(double seconds, double bpm, int beatsPerBar)
    {
        double beats = seconds / (60.0 / bpm);
        int bar = (int)(beats / beatsPerBar) + 1;
        int beat = (int)(beats % beatsPerBar) + 1;
        return $"Bar {bar} · Beat {beat}";
    }

    public static string Db(double db) => db == 0 ? "0 dB" : db > 0 ? $"+{db:0.#} dB" : $"{db:0.#} dB";

    public static string Pan(double pan) => Math.Abs(pan) < 0.5 ? "C" : pan < 0 ? $"L{-pan:0}" : $"R{pan:0}";
}

public static class When
{
    public static string Ago(DateTime t)
    {
        var d = DateTime.Now - t;
        if (d.TotalMinutes < 1) return "Just now";
        if (d.TotalMinutes < 60) return $"{(int)d.TotalMinutes} min ago";
        if (d.TotalHours < 24 && t.Date == DateTime.Today) return $"Today {t:h:mm tt}";
        if (t.Date == DateTime.Today.AddDays(-1)) return "Yesterday";
        if (d.TotalDays < 7) return t.ToString("dddd");
        return t.ToString("MMM d");
    }
}
