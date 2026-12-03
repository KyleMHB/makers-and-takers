"""Render the Workshop page's panels: for each side, one meme panel and one Gear origin panel with Liked and Loved,
plus the Workshop preview image in the same style.

Usage: python scripts/render-workshop-panels.py <RimWordFont.ttf>
Needs Pillow and Windows' Segoe UI. Writes four PNGs to docs/images/workshop/ and About/Preview.png.
Text mirrors the defs (Defs/MemeDefs, Defs/PreceptDefs) and the default settings in Source/Model/OriginSettings*.cs;
re-render when either changes.
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "docs" / "images" / "workshop"
TITLE_FONT = sys.argv[1]
FONTS = "C:/Windows/Fonts/"

# Twice Steam's 636-pixel description column, so text stays sharp when scaled down.
W = 1272
TEXT = (240, 236, 228)
MUTED = (200, 196, 190)
GOOD = (150, 226, 132)
BAD = (255, 146, 128)
SIDES = {
    # light corner, dark corner, accent for labels, frame
    "self-made": ((64, 98, 140), (20, 28, 48), (150, 196, 236), (104, 132, 168)),
    "gleaner": ((140, 66, 50), (44, 20, 18), (240, 170, 130), (170, 110, 92)),
}
LABEL = 26
BODY = 30
LINE = 40


def font(size, weight="regular"):
    files = {"regular": "segoeui.ttf", "semibold": "seguisb.ttf", "bold": "segoeuib.ttf"}
    return ImageFont.truetype(FONTS + files[weight], size)


def background(light, dark, h):
    # A soft light from behind the icon, falling off towards the far edge.
    small = Image.new("RGB", (W // 8, h // 8))
    cx, cy = small.width * 0.12, small.height * 0.45
    reach = small.width * 0.95
    for y in range(small.height):
        for x in range(small.width):
            t = min(1.0, ((x - cx) ** 2 + ((y - cy) * 1.6) ** 2) ** 0.5 / reach) ** 0.8
            small.putpixel((x, y), tuple(round(a + (b - a) * t) for a, b in zip(light, dark)))
    return small.resize((W, h), Image.BICUBIC).filter(ImageFilter.GaussianBlur(6))


def panel(side, icon_path, h):
    light, dark, accent, frame = SIDES[side]
    im = background(light, dark, h).convert("RGBA")
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, W - 1, h - 1), outline=(12, 12, 14), width=4)
    d.rectangle((8, 8, W - 9, h - 9), outline=frame, width=2)

    # Icon on a tinted disc with a soft shadow.
    size, ix, iy = 180, 58, (h - 180) // 2
    layer = Image.new("RGBA", (W, h), (0, 0, 0, 0))
    ImageDraw.Draw(layer).ellipse((ix - 20, iy - 12, ix + size + 20, iy + size + 28), fill=(0, 0, 0, 110))
    im.alpha_composite(layer.filter(ImageFilter.GaussianBlur(14)))
    disc = Image.new("RGBA", (W, h), (0, 0, 0, 0))
    ImageDraw.Draw(disc).ellipse((ix - 18, iy - 18, ix + size + 18, iy + size + 18), fill=(0, 0, 0, 80),
                                 outline=frame + (170,), width=2)
    im.alpha_composite(disc)
    icon = Image.open(ROOT / icon_path).convert("RGBA").resize((size, size), Image.LANCZOS)
    im.alpha_composite(icon, (ix, iy))
    return im, ImageDraw.Draw(im), accent, frame


def title(d, x, y, text, size):
    f = ImageFont.truetype(TITLE_FONT, size)
    d.text((x + 3, y + 3), text, font=f, fill=(0, 0, 0, 150))
    d.text((x, y), text, font=f, fill=TEXT)


def label(d, accent, x, y, text):
    d.text((x, y), text.upper(), font=font(LABEL, "semibold"), fill=accent)
    return y + LABEL + 10


def line(d, x, y, text, value=None, good=True):
    """A line of body text with an optional bold, coloured value after it."""
    d.text((x, y), text, font=font(BODY), fill=TEXT)
    if value is not None:
        vx = x + d.textlength(text + " ", font=font(BODY))
        d.text((vx, y), value, font=font(BODY, "bold"), fill=GOOD if good else BAD)
    return y + LINE


def save(im, name):
    OUT.mkdir(parents=True, exist_ok=True)
    im.convert("RGB").save(OUT / name, optimize=True)
    print(OUT / name)


def meme(side, name, icon, motto, other):
    h = 384
    im, d, accent, frame = panel(side, f"Textures/UI/Memes/MakersAndTakers/{icon}", h)
    x, col = 300, 860
    title(d, x, 40, name, 54)
    y = label(d, accent, x + 2, 110, "Meme")
    for text in motto:
        d.text((x, y), text, font=font(32), fill=TEXT)
        y += 44
    d.line((col - 40, 120, col - 40, h - 50), fill=frame, width=2)
    y = label(d, accent, col, 120, "Requires")
    y = line(d, col, y, f"Gear origin: {name}: loved")
    y = label(d, accent, col, y + 18, "Rules out")
    y = line(d, col, y, f"{other}: liked")
    line(d, col, y, f"{other}: loved")
    save(im, f"meme-{side}.png")


def precept(side, name, levels):
    h = 624
    im, d, accent, frame = panel(side, "Textures/UI/Issues/MakersAndTakers/GearOrigin.png", h)
    x = 300
    title(d, x, 34, f"Gear origin: {name}", 40)
    label(d, accent, x + 2, 90, "Precept")
    cols = [x, 720]
    for cx, (level, needs, stats, mood) in zip(cols, levels):
        title(d, cx, 146, level, 38)
        y = label(d, accent, cx + 2, 196, needs)
        y = label(d, accent, cx, y + 14, "Stats")
        for text, value, good in stats:
            y = line(d, cx, y, text, value, good)
        y = label(d, accent, cx, y + 14, "Mood")
        if not mood:
            line(d, cx, y, "None")
        for text, value, good in mood:
            y = line(d, cx, y, text, value, good)
    d.line((cols[1] - 40, 150, cols[1] - 40, h - 90), fill=frame, width=2)
    d.text((x, h - 66), "Stats: armour, insulation, accuracy, melee and ranged damage",
           font=font(26), fill=MUTED)
    save(im, f"precept-{side}.png")


def medallion(im, icon_path, cx, cy, r, frame):
    """The panels' icon disc, scaled up: soft shadow, dark tinted disc, thin frame ring."""
    w, h = im.size
    shadow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).ellipse((cx - r - 6, cy - r + 10, cx + r + 6, cy + r + 26), fill=(0, 0, 0, 120))
    im.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(18)))
    disc = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(disc).ellipse((cx - r, cy - r, cx + r, cy + r), fill=(0, 0, 0, 85),
                                 outline=frame + (200,), width=3)
    im.alpha_composite(disc)
    size = round(r * 1.55)
    icon = Image.open(ROOT / icon_path).convert("RGBA").resize((size, size), Image.LANCZOS)
    im.alpha_composite(icon, (cx - size // 2, cy - size // 2))


def centred(d, cx, y, text, f, fill, shadow=0):
    x = cx - d.textlength(text, font=f) / 2
    if shadow:
        d.text((x + shadow, y + shadow), text, font=f, fill=(0, 0, 0, 150))
    d.text((x, y), text, font=f, fill=fill)


def preview():
    """About/Preview.png: both sides of the panels meeting in one frame, at RimWorld's 16:9 preview size."""
    pw, ph = 1280, 720
    sides = [("self-made", "Self-made", "SelfMade.png", "Colony-made gear", 330),
             ("gleaner", "Gleaner", "Gleaner.png", "Outside gear", pw - 330)]
    my = 390

    # Each half lit from behind its medallion; the halves meet in a soft diagonal instead of a hard seam.
    small = Image.new("RGB", (pw // 8, ph // 8))
    for y in range(small.height):
        for x in range(small.width):
            px, py = x * 8, y * 8
            cols = []
            for side, *_, cx in sides:
                light, dark = SIDES[side][:2]
                t = min(1.0, ((px - cx) ** 2 + ((py - my) * 1.3) ** 2) ** 0.5 / 620) ** 0.8
                cols.append([a + (b - a) * t for a, b in zip(light, dark)])
            seam = (px - pw / 2 - (py - ph / 2) * 0.3) / 140
            m = min(1.0, max(0.0, 0.5 + seam / 2))
            m = m * m * (3 - 2 * m)
            small.putpixel((x, y), tuple(round(a + (b - a) * m) for a, b in zip(*cols)))
    im = small.resize((pw, ph), Image.BICUBIC).filter(ImageFilter.GaussianBlur(6)).convert("RGBA")
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, pw - 1, ph - 1), outline=(12, 12, 14), width=6)
    d.rectangle((12, 12, pw - 13, ph - 13), outline=(150, 150, 156), width=2)

    # Largest size that fits inside the frame with a margin.
    size = 120
    while d.textlength("MAKERS AND TAKERS", font=ImageFont.truetype(TITLE_FONT, size)) > pw - 140:
        size -= 2
    centred(d, pw / 2, 44, "MAKERS AND TAKERS", ImageFont.truetype(TITLE_FONT, size), TEXT, shadow=5)
    centred(d, pw / 2, 60 + size, "I D E O L O G I E S", font(34, "semibold"), (226, 220, 210))

    for side, name, icon, gear, cx in sides:
        frame, accent = SIDES[side][3], SIDES[side][2]
        medallion(im, f"Textures/UI/Memes/MakersAndTakers/{icon}", cx, my, 138, frame)
        d = ImageDraw.Draw(im)
        centred(d, cx, my + 160, name.upper(), ImageFont.truetype(TITLE_FONT, 56), TEXT, shadow=4)
        label_font, value_font = font(30, "semibold"), font(30, "bold")
        text, value = gear + "  ", "×115%"
        x = cx - (d.textlength(text, font=label_font) + d.textlength(value, font=value_font)) / 2
        d.text((x, my + 236), text, font=label_font, fill=accent)
        d.text((x + d.textlength(text, font=label_font), my + 236), value, font=value_font, fill=GOOD)

    path = ROOT / "About" / "Preview.png"
    im.convert("RGB").save(path, optimize=True)
    print(path)


meme("self-made", "Self-made", "SelfMade.png",
     ["What our own hands make", "is worth more than what", "others hand us."], "Gleaner")
meme("gleaner", "Gleaner", "Gleaner.png",
     ["The best gear was made by", "someone else, and we are", "the ones who carry it on."], "Self-made")

precept("self-made", "Self-made", [
    ("Liked", "No meme needed",
     [("Colony-made gear", "×105%", True), ("Outside gear", "×95%", False)], []),
    ("Loved", "Needs the Self-made meme",
     [("Colony-made gear", "×115%", True), ("Outside gear", "×90%", False)],
     [("All gear fits", "+4", True), ("Per outside item", "−2 (max −10)", False),
      ("Our gear sold", "+3", True)]),
])
precept("gleaner", "Gleaner", [
    ("Liked", "No meme needed",
     [("Outside gear", "×105%", True), ("Colony-made gear", "×95%", False)], []),
    ("Loved", "Needs the Gleaner meme",
     [("Outside gear", "×115%", True), ("Colony-made gear", "×90%", False)],
     [("All gear fits", "+4", True), ("Per colony-made item", "−2 (max −10)", False),
      ("Took an enemy's gear", "+3", True)]),
])
preview()
