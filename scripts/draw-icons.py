"""Draw the Makers and Takers meme and issue icons procedurally.

Each icon is a stack of flat shapes drawn at 1024px. Every shape gets a black
join ring where it overlaps the shapes behind it, and the whole icon gets an
outward black contour, then the result is reduced to vanilla's 128px.
There was no image model for this pass, so the shapes are drawn by hand in code.

Usage, from the mod root (needs Pillow, numpy and scipy):
    python scripts/draw-icons.py [--masters <dir>]
Writes the textures under Textures/UI; --masters also keeps the 1024px renders.
"""
import math, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import distance_transform_edt

S = 1024
FINAL = 128
K = S // FINAL
OUTLINE = 4.5 * K   # vanilla meme/issue icons measure 4-5px at 128
JOIN = 2.5 * K


def blank():
    return Image.new('L', (S, S), 0)


def poly(points):
    m = blank()
    ImageDraw.Draw(m).polygon([tuple(map(float, p)) for p in points], fill=255)
    return m


def ellipse(box):
    m = blank()
    ImageDraw.Draw(m).ellipse(box, fill=255)
    return m


def rrect(box, r):
    m = blank()
    ImageDraw.Draw(m).rounded_rectangle(box, r, fill=255)
    return m


def bar(a, b, half):
    """Rectangle of half-width `half` from point a to point b."""
    (ax, ay), (bx, by) = a, b
    dx, dy = bx - ax, by - ay
    n = math.hypot(dx, dy)
    px, py = -dy / n * half, dx / n * half
    return poly([(ax + px, ay + py), (bx + px, by + py), (bx - px, by - py), (ax - px, ay - py)])


def union(*ms):
    a = np.maximum.reduce([np.asarray(m) for m in ms])
    return Image.fromarray(a)


def cut(m, *holes):
    a = np.asarray(m).copy()
    for h in holes:
        a[np.asarray(h) > 127] = 0
    return Image.fromarray(a)


def dilate(mask, r):
    a = np.asarray(mask) > 127
    return distance_transform_edt(~a) <= r


def gradient(mask, top, bottom):
    """Soft top-lit fill: lighter at the top of the shape, darker at the bottom."""
    a = np.asarray(mask) > 127
    ys = np.nonzero(a.any(axis=1))[0]
    y0, y1 = (ys.min(), ys.max()) if len(ys) else (0, S)
    t = np.clip((np.arange(S) - y0) / max(1, y1 - y0), 0, 1)[:, None, None]
    top, bottom = np.array(top, float), np.array(bottom, float)
    col = top * (1 - t) + bottom * t
    return np.broadcast_to(col, (S, S, 3))


def render(layers, path):
    """layers: back-to-front list of (mask, top colour, bottom colour)."""
    rgb = np.zeros((S, S, 3))
    alpha = np.zeros((S, S), bool)
    for mask, top, bottom in layers:
        ring = dilate(mask, JOIN)
        rgb[ring & alpha] = 0
        inside = np.asarray(mask) > 127
        rgb[inside] = gradient(mask, top, bottom)[inside]
        alpha |= inside
    body = Image.fromarray((alpha * 255).astype(np.uint8))
    outline = dilate(body, OUTLINE)
    rgb[outline & ~alpha] = 0
    out = np.dstack([rgb, outline * 255.0]).clip(0, 255).astype(np.uint8)
    big = Image.fromarray(out, 'RGBA')
    if MASTERS:
        big.save(MASTERS / path.name)
    path.parent.mkdir(parents=True, exist_ok=True)
    big.resize((FINAL, FINAL), Image.LANCZOS).save(path)


def star4(cx, cy, r, inner=0.32):
    pts = []
    for i in range(8):
        a = math.pi / 4 * i - math.pi / 2
        rr = r if i % 2 == 0 else r * inner
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    return poly(pts)


# Palette: vanilla meme icons use muted fills with a gold accent (p90 saturation 0.35-0.6).
METAL = ((196, 196, 200), (128, 128, 136))
DARK_METAL = ((160, 160, 166), (96, 96, 104))
WOOD = ((184, 136, 88), (128, 88, 54))
GOLD = ((255, 224, 140), (226, 168, 64))
CLOTH = ((232, 214, 176), (178, 152, 112))
CORD = ((118, 186, 174), (70, 138, 128))
WHITE = ((255, 255, 255), (255, 255, 255))


def self_made(path):
    anvil = poly([(70, 560), (890, 560), (890, 668), (712, 694), (650, 762), (660, 818), (800, 860),
                  (806, 950), (218, 950), (224, 860), (364, 818), (374, 762), (312, 694), (232, 668), (150, 640)])
    h = (430, 410)
    d = (math.cos(math.radians(-52)), math.sin(math.radians(-52)))   # handle runs up and right
    p = (-d[1], d[0])
    def at(t, s):
        return (h[0] + d[0] * t + p[0] * s, h[1] + d[1] * t + p[1] * s)
    head = poly([at(-88, -186), at(88, -186), at(88, 186), at(-88, 186)])
    handle = bar(at(70, 0), at(420, 0), 44)
    sparks = union(star4(724, 470, 112), star4(838, 330, 74), star4(640, 300, 56))
    render([(anvil, *DARK_METAL), (sparks, *GOLD), (handle, *WOOD), (head, *METAL)], path)


def gleaner(path):
    c = (430, 520)
    d = (-0.42, -0.907)                                      # hilt sticks out up and left
    p = (-d[1], d[0])
    def at(t, s):
        return (c[0] + d[0] * t + p[0] * s, c[1] + d[1] * t + p[1] * s)
    blade = bar(at(0, 0), at(230, 0), 44)
    guard = bar(at(230, -130), at(230, 130), 34)
    grip = bar(at(240, 0), at(400, 0), 30)
    pc = at(432, 0)
    pommel = ellipse((pc[0] - 50, pc[1] - 50, pc[0] + 50, pc[1] + 50))
    helmet = cut(ellipse((470, 150, 870, 560)), poly([(0, 370), (S, 370), (S, S), (0, S)]))
    brim = rrect((440, 345, 900, 400), 27)
    body = union(ellipse((190, 540, 850, 982)), poly([(420, 600), (620, 600), (590, 500), (450, 500)]))
    flare = poly([(450, 520), (590, 520), (780, 410), (720, 368), (655, 404), (590, 362), (520, 404),
                  (450, 362), (385, 404), (320, 368), (260, 410)])
    tie = rrect((390, 505, 650, 562), 26)
    render([(blade, *METAL), (grip, *WOOD), (pommel, *GOLD), (guard, *GOLD),
            (helmet, *METAL), (brim, *DARK_METAL),
            (body, *CLOTH), (flare, *CLOTH), (tie, *CORD)], path)


def gear_origin(path):
    """Issue icon: white glyph, a tunic in front of a sword (weapons and apparel)."""
    d = (0.70, -0.714)                                        # blade runs up and right
    p = (-d[1], d[0])
    o = (170, 880)
    def at(t, s):
        return (o[0] + d[0] * t + p[0] * s, o[1] + d[1] * t + p[1] * s)
    blade = poly([at(250, -50), at(1040, -50), at(1130, 0), at(1040, 50), at(250, 50)])
    guard = bar(at(230, -150), at(230, 150), 40)
    grip = bar(at(60, 0), at(230, 0), 34)
    pommel_c = at(20, 0)
    pommel = ellipse((pommel_c[0] - 52, pommel_c[1] - 52, pommel_c[0] + 52, pommel_c[1] + 52))
    tunic = poly([(372, 250), (440, 230), (584, 230), (652, 250), (850, 360), (790, 520), (700, 480),
                  (710, 900), (314, 900), (324, 480), (234, 520), (174, 360)])
    tunic = cut(tunic, ellipse((428, 170, 596, 320)))
    render([(blade, *WHITE), (grip, *WHITE), (guard, *WHITE), (pommel, *WHITE), (tunic, *WHITE)], path)


MASTERS = None

if __name__ == '__main__':
    if len(sys.argv) == 3 and sys.argv[1] == '--masters':
        MASTERS = Path(sys.argv[2])
        MASTERS.mkdir(parents=True, exist_ok=True)
    ui = Path(__file__).resolve().parent.parent / 'Textures' / 'UI'
    self_made(ui / 'Memes' / 'MakersAndTakers' / 'SelfMade.png')
    # Gleaner.png is the author's hand-drawn sack and swords (2026-12-03); gleaner() is the superseded draft.
    gear_origin(ui / 'Issues' / 'MakersAndTakers' / 'GearOrigin.png')
