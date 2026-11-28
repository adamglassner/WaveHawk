# WaveHawk

![WaveHawk](assets/wavehawk-256.png)

A free audio recording and editing studio for Windows from **Bytehawk Studio**, part of the Hawk suite. It does the job of Adobe Audition and Audacity (multitrack sessions, a mixer, and a waveform and spectral editor for single files), and add-ons bring in the ways of working of FL Studio, Guitar Pro, GarageBand and others. It uses Bytehawk's Hawkline look (the same left sidebar as Guardrail EHS, WillowWallet, NoteHawk, PlanHawk, PaperHawk and DataHawk).

> **Preview (0.1.0):** this is the shell. Four sample sessions open in the Multitrack editor and Mixer, and five sample audio files open in the Waveform editor. Nothing plays or records yet, and the audio is made up (the waveforms are drawn, not decoded). Playback, recording, editing, effects and opening your own files are marked **coming soon**.

## What's in the preview

- **Multitrack:** laid out like Audition. Track headers with Mute / Solo / Arm, volume, pan and routing; clips with waveforms, names and fades on the track lanes; a timeline ruler (bars for songs, time for podcasts) with markers; the playhead (click the ruler or a lane, or jump between markers); zoom in, out and to fit (Ctrl+scroll too); Move, Time selection, Razor and Slip tools; a properties panel for the selected track (input, output, effects rack) or clip (source file, start, length, gain, fades); and the transport with a time display that also shows bar and beat.
- **Mixer:** a channel strip per track, bus and master with effect slots, a pan control, a fader you can drag, scroll or arrow-key (double-click for 0 dB), a level meter, Mute / Solo / Arm and the output.
- **Waveform:** one file at a time like Audacity. Open files as tabs, an overview of the whole file, waveform, spectral or both views for each channel, drag to select (Shift+click extends), zoom to selection, scroll, markers, and a panel with the file's format, the selection and the effects list.
- **Projects:** every session and audio file with filters (sessions, audio files, starred, this week) and templates (song, podcast, voice-over, beat, band rehearsal, audiobook, sound design).
- **Add-ons:** Beat Studio (like FL Studio, with a step sequencer you can click), Tab Studio (like Guitar Pro, with sample tablature), Loop Studio (like GarageBand, with a loop browser), Score Studio (like MuseScore, Sibelius and Finale), Live Grid (like Ableton Live), Podcast Studio (like Hindenburg and Descript), Instrument Rack (like Kontakt) and Mastering Suite (like iZotope Ozone).
- **File formats:** the 100+ file types WaveHawk is planned to open, import or save, by category and searchable.
- **Home:** recent sessions with a picture of their arrangement, recent audio files, add-ons and templates.

## Sample content (all made up)

| Session | Kind | Tracks | Length |
|---|---|---|---|
| Night Drive | Synthwave song, 108 BPM, A minor | 9 (with a drum bus) | 3:27 |
| Porch Light Sessions – Ep. 12 | Two-person podcast | 7 | 33:10 |
| Kitchen Demo | Acoustic demo, 92 BPM, G major | 7 | 2:50 |
| Trailer Hit Pack | Sound design | 5 | 0:50 |

Audio files: a vocal take (WAV, mono), a raw interview (WAV, stereo), a creek field recording (FLAC, 96 kHz), a guitar DI riff and a drum loop (AIFF).

## File formats on the list

- **Audio:** WAV / BWF, RF64, Wave64, AIFF, CAF, FLAC, Apple Lossless, MP3, AAC / M4A, Ogg Vorbis, Opus, WMA, Monkey's Audio, WavPack, DSD (DSF, DFF), AU, raw PCM, AMR, MKA, VOC, Sound Designer II
- **Audio from video:** MP4, MOV, MKV, AVI, WebM, WMV, MXF
- **Sessions and projects:** WaveHawk (.wvh), Audition (.sesx), Audacity (.aup3, .aup), FL Studio (.flp), GarageBand (.band), Logic Pro (.logicx), Ableton Live (.als, .alp), Pro Tools (.ptx, .ptf), Cubase / Nuendo (.cpr, .npr), Reaper (.rpp), Studio One (.song), Bitwig (.bwproject), Reason (.reason), Ardour, LMMS, Cakewalk, Mixcraft, Hindenburg, DAWproject, OMF, AAF, Final Cut / Premiere XML
- **Tabs and notation:** Guitar Pro (.gp, .gpx, .gp5, .gp4, .gp3), Power Tab, TuxGuitar, MusicXML, MuseScore, Sibelius and Finale (import), LilyPond (export), ABC
- **MIDI and loops:** MIDI, RIFF MIDI, karaoke MIDI, REX2, ACID
- **Instruments:** SFZ, SoundFont (.sf2, .sf3), DLS, EXS24, FL Studio presets, VST presets
- **Plug-ins:** VST3, VST 2, CLAP, LV2, Audio Units (macOS)
- **Markers and lists:** CUE sheets, DDP, Audition marker CSV, Audacity labels, M3U, SRT / VTT transcripts

## Coming soon

- Playback with an audio engine (ASIO, WASAPI), recording one or many tracks, punch-in and loop recording with comping
- Real editing: cut, copy, paste, split, move and trim clips, fades, crossfades, undo history
- Effects (EQ, compression, reverb, delay, noise reduction, pitch and time) and VST3, VST 2, CLAP and LV2 plug-ins
- Opening and saving every format above
- The add-ons, Sounds & loops browser, Export & batch (mixdown, stems, batch convert, CD burning, podcast publishing) and Settings

## Building

Windows 10/11 with the .NET 8 SDK:

```powershell
.\build.ps1            # exe, portable zip and installer in dist\
.\run.bat              # run from source
dotnet run --project src/WaveHawk.Desktop -- --self-test result.txt
dotnet run --project src/WaveHawk.Desktop -- --screenshots shots
```

Releasing: change `<Version>` in `src/WaveHawk.Desktop/WaveHawk.Desktop.csproj` and push to `main`. CI builds, runs the self-test, tests the installer and publishes GitHub Release `v<version>` (which the Bytehawk Studio Launcher picks up).

## Code map

| File | What it does |
|---|---|
| `src/WaveHawk.Desktop/Models/Audio.cs` | sessions, tracks, clips, markers, audio files and time formatting |
| `src/WaveHawk.Desktop/Models/Wave.cs` | the made-up audio: loudness and spectrum over time for each kind of sound |
| `src/WaveHawk.Desktop/Models/SampleSessions.cs` | the four sample sessions and five audio files |
| `src/WaveHawk.Desktop/Models/AddOns.cs` | the add-ons and their preview content |
| `src/WaveHawk.Desktop/Models/FileFormats.cs` | every planned file format |
| `src/WaveHawk.Desktop/Models/ModuleCatalog.cs` | the sidebar sections, including the coming-soon ones |
| `src/WaveHawk.Desktop/Views/MultitrackView.cs` | the Multitrack editor, properties panel, transport and Mixer |
| `src/WaveHawk.Desktop/Views/WaveEditorView.cs` | the Waveform editor |
| `src/WaveHawk.Desktop/Views/WaveView.cs` | waveform drawing, spectral pictures, the fader and the level meter |
| `src/WaveHawk.Desktop/Views/HomeView.cs`, `ProjectsView.cs`, `AddOnsView.cs`, `FormatsView.cs` | the other pages |
| `src/WaveHawk.Desktop/Services/SelfTest.cs` | the CI self-test |
| `tools/make_icon.py`, `tools/make_icon_font.py` | the app icon and the icon fonts (Fluent UI System Icons, MIT) |

© Bytehawk Studio. MIT licensed.
