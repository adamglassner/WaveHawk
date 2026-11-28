namespace WaveHawk.Models;

/// <summary>How far WaveHawk will go with a format.</summary>
public enum Support { OpenSave, Open, Import, Export }

/// <summary>One file type WaveHawk is planned to work with.</summary>
public sealed record FileFormat(string Extension, string Name, string Category, string From, string OpensIn, Support Support)
{
    public string SupportText => Support switch
    {
        Support.OpenSave => "Open & save",
        Support.Open => "Open",
        Support.Import => "Import",
        _ => "Export",
    };
}

/// <summary>
/// Every format on WaveHawk's list: audio, audio from video, other apps' sessions and projects (Audition, Audacity,
/// FL Studio, GarageBand, Logic, Ableton, Pro Tools, Cubase, Reaper and more), Guitar Pro and other tabs and scores,
/// MIDI and loops, instruments, plug-ins, and markers and playlists. None of them are read yet: this is the plan.
/// </summary>
public static class FileFormats
{
    public const string Audio = "Audio";
    public const string Video = "Video (audio track)";
    public const string Sessions = "Sessions & projects";
    public const string Notation = "Tabs & notation";
    public const string Midi = "MIDI & loops";
    public const string Instruments = "Instruments & samples";
    public const string Plugins = "Plug-ins";
    public const string Lists = "Markers & lists";

    public static readonly string[] Categories = [Audio, Video, Sessions, Notation, Midi, Instruments, Plugins, Lists];

    private const string Wf = "Waveform editor", Mt = "Multitrack", Beat = "Beat Studio", Tab = "Tab Studio", Loop = "Loop Studio",
        Score = "Score Studio", Live = "Live Grid", Rack = "Instrument Rack", Fx = "Effects rack", Pod = "Podcast Studio", Any = "Any";

    public static readonly FileFormat[] All =
    [
        // Audio
        new(".wav", "WAV (PCM, Broadcast WAV)", Audio, "Every audio app", Wf, Support.OpenSave),
        new(".rf64", "RF64 (WAV over 4 GB)", Audio, "Pro Tools, Audition, Reaper", Wf, Support.OpenSave),
        new(".w64", "Sony Wave64", Audio, "Vegas, Sound Forge", Wf, Support.OpenSave),
        new(".aif", "AIFF", Audio, "Logic, GarageBand, Pro Tools", Wf, Support.OpenSave),
        new(".aiff", "AIFF", Audio, "Logic, GarageBand, Pro Tools", Wf, Support.OpenSave),
        new(".aifc", "AIFF-C", Audio, "macOS apps", Wf, Support.Open),
        new(".caf", "Core Audio Format", Audio, "Logic, GarageBand", Wf, Support.OpenSave),
        new(".flac", "FLAC (lossless)", Audio, "Audacity, music libraries", Wf, Support.OpenSave),
        new(".alac", "Apple Lossless", Audio, "iTunes, Apple Music", Wf, Support.OpenSave),
        new(".mp3", "MP3", Audio, "Every audio app", Wf, Support.OpenSave),
        new(".m4a", "AAC / M4A", Audio, "Apple Music, GarageBand", Wf, Support.OpenSave),
        new(".aac", "AAC (raw)", Audio, "Broadcast, streaming", Wf, Support.Open),
        new(".ogg", "Ogg Vorbis", Audio, "Audacity, games", Wf, Support.OpenSave),
        new(".opus", "Opus", Audio, "Voice chat, podcasts", Wf, Support.OpenSave),
        new(".wma", "Windows Media Audio", Audio, "Windows Media Player", Wf, Support.Open),
        new(".ape", "Monkey's Audio", Audio, "Music libraries", Wf, Support.Open),
        new(".wv", "WavPack", Audio, "Music libraries", Wf, Support.OpenSave),
        new(".dsf", "DSD Stream File", Audio, "Hi-res audio players", Wf, Support.Open),
        new(".dff", "DSDIFF", Audio, "Hi-res audio players", Wf, Support.Open),
        new(".au", "Sun / NeXT audio", Audio, "Unix tools", Wf, Support.OpenSave),
        new(".snd", "Sound file", Audio, "Older Mac and Unix apps", Wf, Support.Open),
        new(".raw", "Raw PCM (headerless)", Audio, "Audacity (Import Raw Data)", Wf, Support.Import),
        new(".pcm", "Raw PCM (headerless)", Audio, "Recorders, embedded devices", Wf, Support.Import),
        new(".amr", "AMR (phone voice)", Audio, "Phones, voice recorders", Wf, Support.Open),
        new(".mka", "Matroska audio", Audio, "Media players", Wf, Support.Open),
        new(".voc", "Creative Voice", Audio, "Older games", Wf, Support.Open),
        new(".sd2", "Sound Designer II", Audio, "Older Pro Tools", Wf, Support.Open),

        // Audio from video
        new(".mp4", "MPEG-4 video", Video, "Premiere Pro, phones", Mt, Support.Import),
        new(".mov", "QuickTime movie", Video, "Final Cut, iPhone", Mt, Support.Import),
        new(".mkv", "Matroska video", Video, "Media players", Mt, Support.Import),
        new(".avi", "AVI", Video, "Older Windows apps", Mt, Support.Import),
        new(".webm", "WebM", Video, "Browsers, YouTube", Mt, Support.Import),
        new(".wmv", "Windows Media Video", Video, "Windows apps", Mt, Support.Import),
        new(".mxf", "MXF (broadcast)", Video, "Broadcast cameras, Avid", Mt, Support.Import),

        // Other apps' sessions and projects
        new(".wvh", "WaveHawk session", Sessions, "WaveHawk", Mt, Support.OpenSave),
        new(".sesx", "Audition session", Sessions, "Adobe Audition", Mt, Support.OpenSave),
        new(".aup3", "Audacity project", Sessions, "Audacity 3", Mt, Support.OpenSave),
        new(".aup", "Audacity project (legacy)", Sessions, "Audacity 2", Mt, Support.Import),
        new(".flp", "FL Studio project", Sessions, "FL Studio", Beat, Support.Import),
        new(".band", "GarageBand project", Sessions, "GarageBand", Loop, Support.Import),
        new(".logicx", "Logic Pro project", Sessions, "Logic Pro", Mt, Support.Import),
        new(".als", "Ableton Live set", Sessions, "Ableton Live", Live, Support.Import),
        new(".alp", "Ableton Live pack", Sessions, "Ableton Live", Live, Support.Import),
        new(".ptx", "Pro Tools session", Sessions, "Pro Tools", Mt, Support.Import),
        new(".ptf", "Pro Tools session (older)", Sessions, "Pro Tools 7 to 9", Mt, Support.Import),
        new(".cpr", "Cubase project", Sessions, "Cubase", Mt, Support.Import),
        new(".npr", "Nuendo project", Sessions, "Nuendo", Mt, Support.Import),
        new(".rpp", "Reaper project", Sessions, "Reaper", Mt, Support.OpenSave),
        new(".song", "Studio One song", Sessions, "Studio One", Mt, Support.Import),
        new(".bwproject", "Bitwig project", Sessions, "Bitwig Studio", Mt, Support.Import),
        new(".reason", "Reason song", Sessions, "Reason", Mt, Support.Import),
        new(".ardour", "Ardour session", Sessions, "Ardour", Mt, Support.Import),
        new(".mmpz", "LMMS project", Sessions, "LMMS", Beat, Support.Import),
        new(".cwp", "Cakewalk project", Sessions, "Cakewalk, SONAR", Mt, Support.Import),
        new(".mx6", "Mixcraft project", Sessions, "Mixcraft", Mt, Support.Import),
        new(".nhsx", "Hindenburg session", Sessions, "Hindenburg", Pod, Support.Import),
        new(".dawproject", "DAWproject (open exchange)", Sessions, "Bitwig, Studio One, Cubase", Mt, Support.OpenSave),
        new(".omf", "OMF (interchange)", Sessions, "Avid, Premiere, Pro Tools", Mt, Support.OpenSave),
        new(".aaf", "AAF (interchange)", Sessions, "Avid, Premiere, Pro Tools", Mt, Support.OpenSave),
        new(".xml", "Final Cut / Premiere XML", Sessions, "Final Cut Pro 7, Premiere Pro", Mt, Support.Import),
        new(".fcpxml", "Final Cut Pro X XML", Sessions, "Final Cut Pro", Mt, Support.Import),

        // Tabs and notation
        new(".gp", "Guitar Pro 7/8", Notation, "Guitar Pro", Tab, Support.OpenSave),
        new(".gpx", "Guitar Pro 6", Notation, "Guitar Pro", Tab, Support.Open),
        new(".gp5", "Guitar Pro 5", Notation, "Guitar Pro", Tab, Support.OpenSave),
        new(".gp4", "Guitar Pro 4", Notation, "Guitar Pro", Tab, Support.Open),
        new(".gp3", "Guitar Pro 3", Notation, "Guitar Pro", Tab, Support.Open),
        new(".ptb", "Power Tab", Notation, "Power Tab Editor", Tab, Support.Open),
        new(".tg", "TuxGuitar", Notation, "TuxGuitar", Tab, Support.OpenSave),
        new(".musicxml", "MusicXML", Notation, "MuseScore, Sibelius, Finale, Dorico", Score, Support.OpenSave),
        new(".mxl", "MusicXML (compressed)", Notation, "MuseScore, Sibelius, Finale, Dorico", Score, Support.OpenSave),
        new(".mscz", "MuseScore score", Notation, "MuseScore", Score, Support.OpenSave),
        new(".sib", "Sibelius score", Notation, "Sibelius", Score, Support.Import),
        new(".musx", "Finale score", Notation, "Finale", Score, Support.Import),
        new(".ly", "LilyPond", Notation, "LilyPond", Score, Support.Export),
        new(".abc", "ABC notation", Notation, "Folk tune collections", Score, Support.OpenSave),

        // MIDI and loops
        new(".mid", "Standard MIDI file", Midi, "Every DAW", Any, Support.OpenSave),
        new(".midi", "Standard MIDI file", Midi, "Every DAW", Any, Support.OpenSave),
        new(".rmi", "RIFF MIDI", Midi, "Windows", Any, Support.Open),
        new(".kar", "Karaoke MIDI", Midi, "Karaoke players", Any, Support.Open),
        new(".rx2", "REX2 loop", Midi, "Reason, ReCycle", Loop, Support.Import),
        new(".acd", "ACID project", Midi, "ACID Pro", Loop, Support.Import),

        // Instruments and samples
        new(".sfz", "SFZ instrument", Instruments, "Sforzando, Kontakt", Rack, Support.OpenSave),
        new(".sf2", "SoundFont 2", Instruments, "FL Studio, MuseScore", Rack, Support.Open),
        new(".sf3", "SoundFont 3 (compressed)", Instruments, "MuseScore", Rack, Support.Open),
        new(".dls", "DownLoadable Sounds", Instruments, "Windows, older GM synths", Rack, Support.Open),
        new(".exs", "EXS24 / Sampler instrument", Instruments, "Logic Pro", Rack, Support.Import),
        new(".fst", "FL Studio preset", Instruments, "FL Studio", Beat, Support.Import),
        new(".fxp", "VST preset", Instruments, "Any VST host", Fx, Support.OpenSave),
        new(".fxb", "VST preset bank", Instruments, "Any VST host", Fx, Support.OpenSave),
        new(".vstpreset", "VST3 preset", Instruments, "Any VST3 host", Fx, Support.OpenSave),

        // Plug-ins
        new(".vst3", "VST3 plug-in", Plugins, "Every modern DAW", Fx, Support.Open),
        new(".dll", "VST 2 plug-in (Windows)", Plugins, "Older DAWs", Fx, Support.Open),
        new(".clap", "CLAP plug-in", Plugins, "Bitwig, Reaper", Fx, Support.Open),
        new(".lv2", "LV2 plug-in", Plugins, "Ardour, Linux DAWs", Fx, Support.Open),
        new(".component", "Audio Unit (macOS)", Plugins, "Logic, GarageBand", Fx, Support.Open),

        // Markers and lists
        new(".cue", "CUE sheet", Lists, "CD burning, EAC", Wf, Support.OpenSave),
        new(".ddp", "DDP image (CD master)", Lists, "Mastering, CD plants", Mt, Support.Export),
        new(".csv", "Marker list (Audition CSV)", Lists, "Adobe Audition", Wf, Support.OpenSave),
        new(".txt", "Label track (Audacity)", Lists, "Audacity", Wf, Support.OpenSave),
        new(".m3u", "Playlist", Lists, "Media players", Wf, Support.OpenSave),
        new(".srt", "Subtitles / transcript", Lists, "Video editors, Descript", Pod, Support.OpenSave),
        new(".vtt", "WebVTT transcript", Lists, "Browsers, podcasts", Pod, Support.OpenSave),
    ];

    public static int CountIn(string category) => All.Count(f => f.Category == category);

    public static bool Matches(FileFormat f, string? category, string search)
    {
        if (category != null && f.Category != category) return false;
        if (string.IsNullOrWhiteSpace(search)) return true;
        string q = search.Trim();
        return f.Extension.Contains(q, StringComparison.OrdinalIgnoreCase) || f.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
            || f.From.Contains(q, StringComparison.OrdinalIgnoreCase) || f.OpensIn.Contains(q, StringComparison.OrdinalIgnoreCase);
    }
}
