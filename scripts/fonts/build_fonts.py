#!/usr/bin/env python3
"""Builds the app's bundled fonts into src/MeriNamaz/MeriNamaz/Resources/font/.

Why a build step at all: the design wants Urdu text in Noto Nastaliq Urdu with
the digits in Inter. Android (API 26) can't mix two fonts inside one TextView
by glyph, and home-screen widgets (RemoteViews) can't carry custom spans
either. So we make one font, "MeriNamaz Urdu": Nastaliq with its Latin digits,
colon and en dash replaced by Inter's (scaled from Inter's 2048 units/em to
Nastaliq's 1000, so they come out at the same size the HTML artboards show).
Then every TextView, widget or not, just uses android:fontFamily="@font/urdu".

It also writes small Inter subsets (Basic Latin plus a few signs) for views
that show only numbers, where Nastaliq's very tall line height isn't wanted.

Inputs (both SIL OFL 1.1, no Reserved Font Names, so modifying is allowed):
  Noto Nastaliq Urdu v4.000
    https://github.com/notofonts/nastaliq/releases/download/NotoNastaliqUrdu-v4.000/NotoNastaliqUrdu-v4.000.zip
  Inter 4.1
    https://github.com/rsms/inter/releases/download/v4.1/Inter-4.1.zip

Usage (from the repo root; needs fontTools: python3 -m venv .venv && .venv/bin/pip install fonttools):
  .venv/bin/python scripts/fonts/build_fonts.py <unzipped-nastaliq-dir> <unzipped-inter-dir>
"""
import os
import sys

from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.subset import Options, Subsetter
from fontTools.ttLib import TTFont

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(REPO, "src", "MeriNamaz", "MeriNamaz", "Resources", "font")

# Characters that take Inter's glyph inside the merged Urdu font.
FROM_INTER = [ord(c) for c in "0123456789:"] + [0x2013]  # en dash, as in "2:45 – 5:03"

# Characters kept in the numbers-only Inter subset.
INTER_SUBSET = list(range(0x20, 0x7F)) + [0x00A0, 0x00B7, 0x2013, 0x2066, 0x2067, 0x2068, 0x2069, 0x200E, 0x200F]

FAMILY = "MeriNamaz Urdu"
INTER_NOTICE = "Digits from Inter: Copyright (c) 2016 The Inter Project Authors (https://github.com/rsms/inter)."

# (output file, Nastaliq weight, Inter weight). Android 8 offers only normal and
# bold through font-family XML, and Nastaliq ships static Regular and Bold only.
URDU = [("urdu_regular.ttf", "Regular", "Regular"), ("urdu_bold.ttf", "Bold", "Bold")]
INTER = [("inter_regular.ttf", "Regular"), ("inter_bold.ttf", "Bold")]


def merge_digits(nastaliq_path, inter_path, out_path, style):
    base = TTFont(nastaliq_path)
    donor = TTFont(inter_path)
    scale = base["head"].unitsPerEm / donor["head"].unitsPerEm
    base_cmap, donor_cmap = base.getBestCmap(), donor.getBestCmap()
    donor_glyphs = donor.getGlyphSet()

    for cp in FROM_INTER:
        target, source = base_cmap[cp], donor_cmap[cp]
        rec = DecomposingRecordingPen(donor_glyphs)
        donor_glyphs[source].draw(rec)
        pen = TTGlyphPen(None)
        rec.replay(TransformPen(pen, (scale, 0, 0, scale, 0, 0)))
        glyph = pen.glyph()
        glyph.recalcBounds(base["glyf"])
        base["glyf"][target] = glyph  # new outline, no hinting instructions
        advance, _ = donor["hmtx"][source]
        base["hmtx"][target] = (round(advance * scale), glyph.xMin if glyph.numberOfContours else 0)

    # Per-glyph hinting caches would now be stale for the replaced glyphs.
    for tag in ("hdmx", "LTSH", "VDMX"):
        if tag in base:
            del base[tag]

    name = base["name"]
    full = f"{FAMILY} {style}" if style != "Regular" else FAMILY
    ps = f"{FAMILY.replace(' ', '')}-{style}"
    copyright_ = name.getDebugName(0) or ""
    for rec in list(name.names):
        if rec.nameID in (16, 17, 21, 22):
            name.removeNames(nameID=rec.nameID)
    for nid, value in {0: f"{copyright_} {INTER_NOTICE}".strip(), 1: FAMILY, 2: style,
                       3: f"{ps};MeriNamaz build", 4: full, 6: ps}.items():
        name.setName(value, nid, 3, 1, 0x409)
        name.setName(value, nid, 1, 0, 0)
    base.save(out_path)


def subset_inter(inter_path, out_path):
    opts = Options()
    opts.layout_features = ["kern", "tnum", "case"]
    opts.name_IDs = ["*"]
    opts.notdef_outline = True
    font = TTFont(inter_path)
    sub = Subsetter(opts)
    sub.populate(unicodes=INTER_SUBSET)
    sub.subset(font)
    font.save(out_path)


def main(nastaliq_dir, inter_dir):
    os.makedirs(OUT, exist_ok=True)
    for out, n_weight, i_weight in URDU:
        merge_digits(
            os.path.join(nastaliq_dir, "NotoNastaliqUrdu", "hinted", "ttf", f"NotoNastaliqUrdu-{n_weight}.ttf"),
            os.path.join(inter_dir, "extras", "ttf", f"Inter-{i_weight}.ttf"),
            os.path.join(OUT, out), n_weight)
    for out, weight in INTER:
        subset_inter(os.path.join(inter_dir, "extras", "ttf", f"Inter-{weight}.ttf"), os.path.join(OUT, out))
    for f in sorted(os.listdir(OUT)):
        print(f"{os.path.getsize(os.path.join(OUT, f)):>9,}  {f}")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])
