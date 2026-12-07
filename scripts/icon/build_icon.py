#!/usr/bin/env python3
"""Builds the launcher icon: a pointed mihrab (arch), open at the bottom, with
"میری" over "نماز" in Nastaliq inside it (logo "1d").

Android's launcher icon on API 26+ is an *adaptive icon*: a 108 x 108 dp
background layer and a foreground layer, which the launcher masks to its own
shape (circle on Pixel, squircle on One UI) and may move a little for parallax.
Only the middle 66 dp circle is sure to be visible, so the whole mark sits
inside it. Think of it as a vector "template" the launcher renders at whatever
size it wants, instead of a fixed PNG per density.

Why a script: a launcher never has the Nastaliq font, and a vector drawable
can't hold text anyway. So we shape the words with HarfBuzz using the app's own
bundled font (Resources/font/urdu_regular.ttf, regular weight because the bold
cut mis-shapes ڑھ) and write the glyph outlines as vector path data. The result
is one file, Resources/drawable/appicon_foreground.xml, which serves as both the
foreground and the monochrome layer (Android 13+ themed icons use only its alpha).
It also writes Resources/drawable/ic_notification.xml, the notifications' small
icon: the arch alone, since the words can't be read at 24 dp.

The colours come from Resources/values/colors.xml (appicon_background,
appicon_mark), so the vector has no hex literals.

minSdk is 26, so every device uses the adaptive icon and no per-density PNGs
are needed.

Usage (from the repo root; needs fonttools and uharfbuzz, plus skia-python for
the optional previews):
  python3 -m venv .venv && .venv/bin/pip install fonttools uharfbuzz skia-python
  .venv/bin/python scripts/icon/build_icon.py [--preview <dir>]
"""
import argparse
import os

import uharfbuzz as hb
from fontTools.pens.basePen import BasePen
from fontTools.ttLib import TTFont

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RES = os.path.join(REPO, "src", "MeriNamaz", "MeriNamaz", "Resources")
FONT = os.path.join(RES, "font", "urdu_regular.ttf")
OUT = os.path.join(RES, "drawable", "appicon_foreground.xml")
NOTIFICATION_OUT = os.path.join(RES, "drawable", "ic_notification.xml")

# Geometry, in dp on the 108 x 108 adaptive-icon canvas. The safe zone is the
# circle of radius 33 around (54, 54); every point of the mark stays inside it.
C = 54.0
ARCH_HALF_WIDTH = 22.0   # centre of the arch's stroke, either side of the middle
ARCH_SHOULDER_Y = 41.0   # where the straight sides turn into the pointed top
ARCH_APEX_Y = 23.5       # the point of the arch
ARCH_BOTTOM_Y = 76.0     # the open ends at the bottom
ARCH_STROKE = 3.2

# The two words, each fitted into a box: (centre x, centre y, max width, max height).
LINE_1 = ("میری", (C, 44.6, 34.0, 19.5))
LINE_2 = ("نماز", (C, 64.4, 39.0, 20.5))
# Extra outline drawn around the glyphs in the same colour, to thicken
# Nastaliq's hairlines so they survive at launcher size (about 48 dp).
TEXT_THICKEN = 0.55

SAFE_RADIUS = 33.0


class PathPen(BasePen):
    """Records glyph outlines as M/L/Q/C/Z commands after an affine transform."""

    def __init__(self, glyphset, transform):
        super().__init__(glyphset)
        self.t = transform
        self.cmds = []

    def _p(self, pt):
        a, b, c, d, e, f = self.t
        x, y = pt
        return (a * x + c * y + e, b * x + d * y + f)

    def _moveTo(self, pt):
        self.cmds.append(("M", [self._p(pt)]))

    def _lineTo(self, pt):
        self.cmds.append(("L", [self._p(pt)]))

    def _qCurveToOne(self, p1, p2):
        self.cmds.append(("Q", [self._p(p1), self._p(p2)]))

    def _curveToOne(self, p1, p2, p3):
        self.cmds.append(("C", [self._p(p1), self._p(p2), self._p(p3)]))

    def _closePath(self):
        self.cmds.append(("Z", []))


def shape(text, font_path):
    """Returns [(glyph name, x, y)] in font units, laid out right to left."""
    blob = hb.Blob.from_file_path(font_path)
    face = hb.Face(blob)
    font = hb.Font(face)
    buf = hb.Buffer()
    buf.add_str(text)
    buf.direction = "rtl"
    buf.script = "Arab"
    buf.language = "ur"
    hb.shape(font, buf, {})
    ttf = TTFont(font_path)
    order = ttf.getGlyphOrder()
    placed, x = [], 0
    for info, pos in zip(buf.glyph_infos, buf.glyph_positions):
        placed.append((order[info.codepoint], x + pos.x_offset, pos.y_offset))
        x += pos.x_advance
    return placed


def outline(text, box, ttf, glyphset):
    """Shapes text and fits it, centred, into box = (cx, cy, max_w, max_h)."""
    placed = shape(text, FONT)
    # First pass in font units (y up) to find the ink bounds.
    raw = []
    for name, x, y in placed:
        pen = PathPen(glyphset, (1, 0, 0, 1, x, y))
        glyphset[name].draw(pen)
        raw.extend(pen.cmds)
    pts = [p for _, ps in raw for p in ps]
    x0, x1 = min(p[0] for p in pts), max(p[0] for p in pts)
    y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
    cx, cy, mw, mh = box
    s = min(mw / (x1 - x0), mh / (y1 - y0))
    # Font y points up, the canvas y points down: flip, scale, centre.
    a, d = s, -s
    e = cx - s * (x0 + x1) / 2
    f = cy + s * (y0 + y1) / 2
    cmds = []
    for op, ps in raw:
        cmds.append((op, [(a * x + e, d * y + f) for x, y in ps]))
    return cmds


def arch():
    l, r = C - ARCH_HALF_WIDTH, C + ARCH_HALF_WIDTH
    h = ARCH_SHOULDER_Y - ARCH_APEX_Y
    # Each half of the point is one cubic: it leaves the shoulder going straight
    # up and meets the other half at the apex at a sharp angle.
    return [
        ("M", [(l, ARCH_BOTTOM_Y)]),
        ("L", [(l, ARCH_SHOULDER_Y)]),
        ("C", [(l, ARCH_SHOULDER_Y - h * 0.55), (C - ARCH_HALF_WIDTH * 0.30, ARCH_APEX_Y + h * 0.30), (C, ARCH_APEX_Y)]),
        ("C", [(C + ARCH_HALF_WIDTH * 0.30, ARCH_APEX_Y + h * 0.30), (r, ARCH_SHOULDER_Y - h * 0.55), (r, ARCH_SHOULDER_Y)]),
        ("L", [(r, ARCH_BOTTOM_Y)]),
    ]


def path_data(cmds):
    out = []
    for op, ps in cmds:
        out.append(op + " ".join(f"{x:.2f},{y:.2f}" for x, y in ps))
    return "".join(out)


def points_on(cmds, steps=16):
    """The outline's points, with curves sampled (control points lie off the curve)."""
    cur = (0.0, 0.0)
    for op, ps in cmds:
        if op in ("M", "L"):
            cur = ps[0]
            yield cur
        elif op == "Q":
            (x1, y1), (x2, y2) = ps
            for i in range(1, steps + 1):
                t = i / steps; u = 1 - t
                yield (u * u * cur[0] + 2 * u * t * x1 + t * t * x2, u * u * cur[1] + 2 * u * t * y1 + t * t * y2)
            cur = ps[1]
        elif op == "C":
            (x1, y1), (x2, y2), (x3, y3) = ps
            for i in range(1, steps + 1):
                t = i / steps; u = 1 - t
                yield (u ** 3 * cur[0] + 3 * u * u * t * x1 + 3 * u * t * t * x2 + t ** 3 * x3,
                       u ** 3 * cur[1] + 3 * u * u * t * y1 + 3 * u * t * t * y2 + t ** 3 * y3)
            cur = ps[2]


def check_safe_zone(cmds, pad, label):
    worst = max(((x - C) ** 2 + (y - C) ** 2) ** 0.5 + pad for x, y in points_on(cmds))
    if worst > SAFE_RADIUS + 0.01:
        raise SystemExit(f"{label} reaches {worst:.2f} dp from the centre, outside the 33 dp safe zone")
    return worst


def write_vector(arch_cmds, text_cmds):
    xml = f"""<?xml version="1.0" encoding="utf-8"?>
<!-- GENERATED by scripts/icon/build_icon.py: edit the script, not this file.
     Launcher icon foreground (and monochrome layer): a mihrab with "میری نماز" in
     Noto Nastaliq Urdu, drawn as outlines so the launcher needs no font. 108 dp
     adaptive-icon canvas; everything stays inside the 66 dp safe zone. -->
<vector xmlns:android="http://schemas.android.com/apk/res/android"
    android:width="108dp"
    android:height="108dp"
    android:viewportWidth="108"
    android:viewportHeight="108">
    <path
        android:pathData="{path_data(arch_cmds)}"
        android:strokeColor="@color/appicon_mark"
        android:strokeWidth="{ARCH_STROKE}"
        android:strokeLineCap="round"
        android:strokeLineJoin="round" />
    <path
        android:pathData="{path_data(text_cmds)}"
        android:fillColor="@color/appicon_mark"
        android:strokeColor="@color/appicon_mark"
        android:strokeWidth="{TEXT_THICKEN}"
        android:strokeLineJoin="round" />
</vector>
"""
    with open(OUT, "w", encoding="utf-8") as fh:
        fh.write(xml)


def write_notification_icon(arch_cmds):
    """The notification's small icon (NTF-6): the same mihrab, no words, on a 24 dp canvas.

    Android draws a small icon as a silhouette from its alpha only (white in the status bar,
    tinted in the shade), so it is one colour and must read at 24 dp: the words would be
    illegible there, so only the arch is kept, with a thicker stroke.
    """
    x0, x1 = C - ARCH_HALF_WIDTH, C + ARCH_HALF_WIDTH
    y0, y1 = ARCH_APEX_Y, ARCH_BOTTOM_Y
    stroke = 2.4
    s = (24 - 2 * 1.5 - stroke) / (y1 - y0)  # 1.5 dp margin around the stroked shape
    e = 12 - s * (x0 + x1) / 2
    f = 12 - s * (y0 + y1) / 2
    cmds = [(op, [(s * x + e, s * y + f) for x, y in ps]) for op, ps in arch_cmds]
    xml = f"""<?xml version="1.0" encoding="utf-8"?>
<!-- GENERATED by scripts/icon/build_icon.py: edit the script, not this file.
     Notification small icon: the launcher icon's mihrab without the words, one colour
     (Android uses only its alpha and tints it). 24 dp canvas. -->
<vector xmlns:android="http://schemas.android.com/apk/res/android"
    android:width="24dp"
    android:height="24dp"
    android:viewportWidth="24"
    android:viewportHeight="24">
    <path
        android:pathData="{path_data(cmds)}"
        android:strokeColor="@android:color/white"
        android:strokeWidth="{stroke}"
        android:strokeLineCap="round"
        android:strokeLineJoin="round" />
</vector>
"""
    with open(NOTIFICATION_OUT, "w", encoding="utf-8") as fh:
        fh.write(xml)


def read_color(name):
    import re
    with open(os.path.join(RES, "values", "colors.xml"), encoding="utf-8") as fh:
        text = fh.read()
    while True:
        m = re.search(rf'<color name="{name}">([^<]+)</color>', text)
        value = m.group(1).strip()
        if value.startswith("@color/"):
            name = value[len("@color/"):]
            continue
        return int("FF" + value[1:] if len(value) == 7 else value[1:], 16)


def previews(arch_cmds, text_cmds, out_dir):
    """PNG previews: large tile, launcher-size masks, and the themed (monochrome) look."""
    import skia

    os.makedirs(out_dir, exist_ok=True)
    bg, mark = read_color("appicon_background"), read_color("appicon_mark")

    def sk_path(cmds):
        p = skia.Path()
        for op, ps in cmds:
            if op == "M": p.moveTo(*ps[0])
            elif op == "L": p.lineTo(*ps[0])
            elif op == "Q": p.quadTo(*ps[0], *ps[1])
            elif op == "C": p.cubicTo(*ps[0], *ps[1], *ps[2])
            elif op == "Z": p.close()
        return p

    a_path, t_path = sk_path(arch_cmds), sk_path(text_cmds)

    def draw_icon(canvas, px, shape, bg_col, mark_col):
        # px is the size of the visible (masked) icon; the 108 dp canvas is 1.5x that.
        canvas.save()
        s = px / 72.0
        canvas.translate(-18 * s, -18 * s)
        canvas.scale(s, s)
        clip = skia.Path()
        if shape == "circle":
            clip.addCircle(C, C, 36)
        elif shape == "squircle":
            clip.addRRect(skia.RRect.MakeRectXY(skia.Rect(18, 18, 90, 90), 22, 22))
        else:
            clip.addRect(skia.Rect(18, 18, 90, 90))
        canvas.clipPath(clip, doAntiAlias=True)
        canvas.drawColor(bg_col)
        stroke = skia.Paint(AntiAlias=True, Color=mark_col, Style=skia.Paint.kStroke_Style,
                            StrokeWidth=ARCH_STROKE, StrokeCap=skia.Paint.kRound_Cap,
                            StrokeJoin=skia.Paint.kRound_Join)
        canvas.drawPath(a_path, stroke)
        fill = skia.Paint(AntiAlias=True, Color=mark_col, Style=skia.Paint.kStrokeAndFill_Style,
                          StrokeWidth=TEXT_THICKEN, StrokeJoin=skia.Paint.kRound_Join)
        canvas.drawPath(t_path, fill)
        canvas.restore()

    def save(surface, name):
        surface.makeImageSnapshot().save(os.path.join(out_dir, name), skia.kPNG)

    # One large tile.
    surf = skia.Surface(1024, 1024)
    with surf as c:
        c.clear(0x00000000)
        draw_icon(c, 1024, "squircle", bg, mark)
    save(surf, "appicon-large.png")

    # The whole 108 dp canvas, unmasked, with the 66 dp safe zone and the 72 dp
    # visible square marked, to check the fit.
    surf = skia.Surface(864, 864)
    with surf as c:
        c.clear(bg)
        c.scale(8, 8)
        stroke = skia.Paint(AntiAlias=True, Color=mark, Style=skia.Paint.kStroke_Style, StrokeWidth=ARCH_STROKE,
                            StrokeCap=skia.Paint.kRound_Cap)
        c.drawPath(a_path, stroke)
        c.drawPath(t_path, skia.Paint(AntiAlias=True, Color=mark, Style=skia.Paint.kStrokeAndFill_Style,
                                      StrokeWidth=TEXT_THICKEN, StrokeJoin=skia.Paint.kRound_Join))
        guide = skia.Paint(AntiAlias=True, Color=0xC0FF4040, Style=skia.Paint.kStroke_Style, StrokeWidth=0.25)
        c.drawCircle(C, C, SAFE_RADIUS, guide)
        c.drawRect(skia.Rect(18, 18, 90, 90), guide)
    save(surf, "appicon-safe-zone.png")

    # Launcher sizes: 48 dp at xxhdpi (144 px) and the phone's ~450 dpi (135 px),
    # each as circle, squircle and themed (Android 13+ monochrome on a pale tint).
    surf = skia.Surface(3 * 170 + 20, 2 * 170 + 20)
    with surf as c:
        c.clear(0xFFE8ECEB)
        for row, px in enumerate((144, 96)):
            for col, (shape, b, m) in enumerate((("circle", bg, mark), ("squircle", bg, mark),
                                                 ("circle", 0xFFD7E8E2, 0xFF1F4D44))):
                c.save()
                c.translate(20 + col * 170 + (144 - px) / 2, 20 + row * 170 + (144 - px) / 2)
                draw_icon(c, px, shape, b, m)
                c.restore()
    save(surf, "appicon-launcher-sizes.png")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview", help="folder for PNG previews (needs skia-python)")
    args = ap.parse_args()

    ttf = TTFont(FONT)
    glyphset = ttf.getGlyphSet()
    text_cmds = outline(*LINE_1, ttf, glyphset) + outline(*LINE_2, ttf, glyphset)
    arch_cmds = arch()
    a = check_safe_zone(arch_cmds, ARCH_STROKE / 2, "the arch")
    t = check_safe_zone(text_cmds, TEXT_THICKEN / 2, "the text")
    write_vector(arch_cmds, text_cmds)
    print(f"wrote {os.path.relpath(OUT, REPO)}: arch reaches {a:.1f} dp, text {t:.1f} dp (safe zone 33)")
    write_notification_icon(arch_cmds)
    print(f"wrote {os.path.relpath(NOTIFICATION_OUT, REPO)}")
    if args.preview:
        previews(arch_cmds, text_cmds, args.preview)
        print(f"previews in {args.preview}")


if __name__ == "__main__":
    main()
