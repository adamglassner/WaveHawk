"""Builds WaveHawk's icon fonts from Microsoft's Fluent UI System Icons (MIT) and writes the matching C# constants.

Each icon gets a private-use code point; the app refers to icons by name through the Ic class (Models/Ic.cs),
e.g. Text="{x:Static m:Ic.Home}" in XAML or Ic.Home in code.

    python tools/make_icon_font.py <path to fluentui-system-icons/fonts>

Output: src/WaveHawk.Desktop/Assets/Fonts/WaveHawkIcons-{Regular,Filled}.ttf and src/WaveHawk.Desktop/Models/Ic.cs
"""
import json, sys
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables._c_m_a_p import cmap_format_4

# C# name -> Fluent icon name. Code points are assigned in this order from U+E000, so only ever append.
ICONS = [
    ('Home', 'home'), ('Pulse', 'pulse'), ('Layers', 'layer'), ('Mixer', 'options'), ('FolderOpen', 'folder_open'),
    ('Folder', 'folder'), ('Puzzle', 'puzzle_piece'), ('Formats', 'document_bullet_list'), ('Record', 'record'), ('Mic', 'mic'),
    ('Effects', 'wand'), ('Export', 'arrow_export'), ('Import', 'arrow_import'), ('Settings', 'settings'), ('Search', 'search'),
    ('ChevronUp', 'chevron_up'), ('ChevronDown', 'chevron_down'), ('ChevronLeft', 'chevron_left'), ('ChevronRight', 'chevron_right'), ('More', 'more_horizontal'),
    ('Sun', 'weather_sunny'), ('Moon', 'weather_moon'), ('Add', 'add'), ('Check', 'checkmark'), ('CheckCircle', 'checkmark_circle'),
    ('Dismiss', 'dismiss'), ('Info', 'info'), ('Warning', 'warning'), ('Lock', 'lock_closed'), ('Sparkle', 'sparkle'),
    ('Cloud', 'cloud'), ('Filter', 'filter'), ('Sort', 'arrow_sort'), ('Delete', 'delete'), ('History', 'history'),
    ('Clock', 'clock'), ('Star', 'star'), ('Play', 'play'), ('Pause', 'pause'), ('Stop', 'stop'),
    ('Previous', 'previous'), ('Next', 'next'), ('Rewind', 'rewind'), ('FastForward', 'fast_forward'), ('Loop', 'arrow_repeat_all'),
    ('MicRecord', 'mic_record'), ('Music', 'music_note_2'), ('MusicNote', 'music_note_1'), ('Speaker', 'speaker_2'), ('SpeakerMute', 'speaker_mute'),
    ('Headphones', 'headphones'), ('Guitar', 'guitar'), ('Keyboard', 'keyboard'), ('Timer', 'timer'), ('ZoomIn', 'zoom_in'),
    ('ZoomOut', 'zoom_out'), ('ZoomFit', 'zoom_fit'), ('Cut', 'cut'), ('Copy', 'copy'), ('Paste', 'clipboard_paste'),
    ('Undo', 'arrow_undo'), ('Redo', 'arrow_redo'), ('Split', 'arrow_split'), ('Merge', 'merge'), ('Cursor', 'cursor'),
    ('Hand', 'hand_left'), ('Select', 'select_object'), ('Flag', 'flag'), ('Bookmark', 'bookmark'), ('Tag', 'tag'),
    ('Gauge', 'gauge'), ('Speed', 'top_speed'), ('Save', 'save'), ('Print', 'print'), ('Share', 'share'),
    ('Document', 'document_text'), ('Pages', 'document_multiple'), ('Grid', 'grid'), ('Apps', 'apps'), ('Box', 'box_multiple'),
    ('Plug', 'plug_connected'), ('Wrench', 'wrench'), ('Chart', 'data_bar_vertical'), ('Area', 'data_area'), ('Histogram', 'data_histogram'),
    ('Eye', 'eye'), ('Edit', 'edit'), ('Help', 'question_circle'), ('Pin', 'pin'), ('Person', 'person'),
    ('PersonVoice', 'person_voice'), ('People', 'people'), ('Calendar', 'calendar_ltr'), ('Download', 'arrow_download'), ('Upload', 'arrow_upload'),
    ('Sync', 'arrow_sync'), ('Globe', 'globe'), ('Video', 'video_clip'), ('Shapes', 'shapes'), ('Branch', 'branch'),
    ('Code', 'code'), ('Lightning', 'flash'), ('Beaker', 'beaker'), ('Verified', 'shield_checkmark'), ('Library', 'library'),
    ('Album', 'album'), ('Disc', 'cd'), ('PanelLeft', 'panel_left'), ('PanelRight', 'panel_right'), ('Channel', 'channel'),
    ('Sound', 'sound_source'), ('Live', 'live'), ('Timeline', 'timeline'), ('Broom', 'broom'), ('Headset', 'headphones_sound_wave'),
    ('Table', 'table'), ('Reset', 'arrow_reset'), ('Fit', 'auto_fit_width'), ('Audience', 'people_audience'), ('Filmstrip', 'filmstrip'),
    ('Line', 'data_line'),
]
CP = {name: 0xE000 + i for i, (name, _) in enumerate(ICONS)}


def build(src_dir, style, family, out_dir):
    names = json.load(open(f'{src_dir}/FluentSystemIcons-{style}.json'))
    font = TTFont(f'{src_dir}/FluentSystemIcons-{style}.ttf')
    cmap = font.getBestCmap()
    chosen = {}
    for name, fluent in ICONS:
        for size in (20, 24, 16, 28):
            key = f'ic_fluent_{fluent}_{size}_{style.lower()}'
            if key in names:
                chosen[CP[name]] = cmap[names[key]]
                break
        else:
            sys.exit(f'missing icon: {fluent} ({style})')
    opts = subset.Options()
    opts.glyph_names = True
    opts.notdef_outline = True
    opts.name_IDs = ['*']
    opts.layout_features = []
    sub = subset.Subsetter(opts)
    sub.populate(glyphs=sorted(set(chosen.values())))
    sub.subset(font)
    table = cmap_format_4(4)
    table.platformID, table.platEncID, table.language = 3, 1, 0
    table.cmap = chosen
    font['cmap'].tables = [table]
    for rec in font['name'].names:
        if rec.nameID in (1, 4, 16):
            rec.string = family
        elif rec.nameID == 6:
            rec.string = family.replace(' ', '')
        elif rec.nameID in (2, 17):
            rec.string = 'Regular'
    out = f'{out_dir}/WaveHawkIcons-{style}.ttf'
    font.save(out)
    print(out, len(chosen), 'icons')


def write_constants(path):
    lines = [
        '// Generated by tools/make_icon_font.py. Do not edit by hand; add icons there and re-run it.',
        'namespace WaveHawk.Models;',
        '',
        '/// <summary>Icon glyphs in the WaveHawk icon fonts (Fluent UI System Icons). XAML: {x:Static m:Ic.Home}.</summary>',
        'public static class Ic',
        '{',
    ]
    for name, fluent in ICONS:
        lines.append(f'    public const string {name} = "\\u{CP[name]:04X}"; // {fluent}')
    lines.append('}')
    open(path, 'w', newline='\n').write('\n'.join(lines) + '\n')
    print(path)


if __name__ == '__main__':
    src = sys.argv[1]
    out = 'src/WaveHawk.Desktop/Assets/Fonts'
    build(src, 'Regular', 'WaveHawk Icons', out)
    build(src, 'Filled', 'WaveHawk Icons Filled', out)
    write_constants('src/WaveHawk.Desktop/Models/Ic.cs')
