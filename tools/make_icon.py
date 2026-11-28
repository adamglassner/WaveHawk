"""Generates the WaveHawk icon: src/WaveHawk.Desktop/Assets/wavehawk.ico + .png and assets/wavehawk-256.png.
Run: python tools/make_icon.py   (needs Pillow)

A magenta-to-violet tile holding a white audio waveform (mirrored rounded bars), with an amber playhead line and
a small record dot in the top right corner.
"""
from PIL import Image, ImageDraw, ImageFilter
import os

S = 1024
here = os.path.dirname(os.path.abspath(__file__))
root = os.path.dirname(here)


def lerp(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def grad(box, c0, c1, vertical=0.65):
    x0, y0, x1, y1 = box
    g = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    px = g.load()
    for y in range(max(0, int(y0)), min(S, int(y1))):
        for x in range(max(0, int(x0)), min(S, int(x1))):
            t = (x - x0) / (x1 - x0) * (1 - vertical) + (y - y0) / (y1 - y0) * vertical
            px[x, y] = lerp(c0, c1, t)
    return g


def mask_of(draw_fn):
    m = Image.new("L", (S, S), 0)
    draw_fn(ImageDraw.Draw(m))
    return m


def shadow(m, color, blur, offset):
    sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sh.paste(color, (0, 0), m)
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(blur)), offset)


img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

# Tile
tile = [96, 96, 928, 928]
tile_mask = mask_of(lambda d: d.rounded_rectangle(tile, radius=196, fill=255))
shadow(mask_of(lambda d: d.rounded_rectangle([110, 130, 914, 934], radius=190, fill=255)), (40, 0, 40, 130), 34, (0, 0))
img.paste(grad(tile, (238, 72, 150, 255), (88, 34, 168, 255)), (0, 0), tile_mask)

hl = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(hl).ellipse([60, -260, 964, 360], fill=(255, 255, 255, 44))
hl = hl.filter(ImageFilter.GaussianBlur(40))
img.paste(hl, (0, 0), Image.composite(hl.split()[3], Image.new("L", (S, S), 0), tile_mask))

# Waveform: mirrored rounded bars around the centre line
cy = 540
heights = [70, 120, 210, 150, 290, 380, 250, 330, 200, 120, 180, 90]
bw, gap = 40, 22
total = len(heights) * bw + (len(heights) - 1) * gap
x = (S - total) // 2


def bars(d):
    xx = x
    for h in heights:
        d.rounded_rectangle([xx, cy - h // 2, xx + bw, cy + h // 2], radius=bw // 2, fill=255)
        xx += bw + gap


wave = mask_of(bars)
shadow(wave, (40, 0, 50, 150), 22, (0, 16))
img.paste(grad([x, cy - 200, x + total, cy + 200], (255, 255, 255, 255), (246, 226, 255, 255), vertical=0.4), (0, 0), wave)

# Amber playhead with a little triangle cap
d = ImageDraw.Draw(img)
px = x + 5 * (bw + gap) + bw + gap // 2 - 2
d.rounded_rectangle([px - 9, 270, px + 9, 820], radius=9, fill=(255, 196, 70, 255))
d.polygon([(px - 40, 248), (px + 40, 248), (px, 300)], fill=(255, 196, 70, 255))

# Record dot, top right
rx, ry, rr = 776, 248, 54
shadow(mask_of(lambda m: m.ellipse([rx - rr, ry - rr, rx + rr, ry + rr], fill=255)), (60, 0, 20, 150), 12, (0, 8))
d = ImageDraw.Draw(img)
d.ellipse([rx - rr, ry - rr, rx + rr, ry + rr], fill=(255, 255, 255, 255))
d.ellipse([rx - rr + 16, ry - rr + 16, rx + rr - 16, ry + rr - 16], fill=(232, 40, 70, 255))

out_dir = os.path.join(root, "src", "WaveHawk.Desktop", "Assets")
os.makedirs(out_dir, exist_ok=True)
os.makedirs(os.path.join(root, "assets"), exist_ok=True)
small = img.resize((256, 256), Image.LANCZOS)
small.save(os.path.join(out_dir, "wavehawk.png"))
small.save(os.path.join(root, "assets", "wavehawk-256.png"))
img.save(os.path.join(out_dir, "wavehawk.ico"), sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
print("icon written")
