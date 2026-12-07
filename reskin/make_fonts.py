"""Builds the reskin fonts: static instances written over the old font files (same names, same GUIDs),
with the old files' vertical metrics. Reads the originals from reskin/originals."""
import re
from pathlib import Path
from fontTools.ttLib import TTFont
from fontTools.pens.boundsPen import BoundsPen
from fontTools.varLib.instancer import instantiateVariableFont
from fontTools import subset

ROOT = Path(__file__).resolve().parent.parent
FONTS = ROOT / "Assets/Resources/Fonts"
ORIG = ROOT / "reskin/originals/Assets/Resources/Fonts"
SLAB, SANS = ROOT / "reskin/fonts/Bitter.ttf", ROOT / "reskin/fonts/SofiaSansSemiCondensed.ttf"
SAMPLE = "MATCHING NUMBERS Settings Level 13 Play again 0123456789"
# file, source, weight, new family name, digits only
JOBS = [
    ("CocogooseNarrow-Regular-SDFTrace.ttf", SLAB, 800, "Pocket Slab", False),
    ("CocogooseNarrow-Regular-SDFTrace-Title.ttf", SLAB, 800, "Pocket Slab Title", False),
    ("CocogooseNarrow-Regular-SDFTrace-Body.ttf", SANS, 700, "Pocket Sans Body", False),
    ("ReferenceMenu.otf", SLAB, 800, "Pocket Slab Menu", False),
    ("FigtreeMedium-Regular_Numbers-SDFTrace.ttf", SLAB, 600, "Pocket Slab Digits Medium", True),
    ("Figtree-Regular_Numbers-SDFTrace.ttf", SLAB, 500, "Pocket Slab Digits Regular", True),
    ("Figtree-Bold_Numbers-SDFTrace.ttf", SLAB, 700, "Pocket Slab Digits Bold", True),
    ("FigtreeExtraBold-Regular_Numbers-SDFTrace.ttf", SLAB, 800, "Pocket Slab Digits ExtraBold", True),
]


def cap(font, char):
    glyphs = font.getGlyphSet()
    pen = BoundsPen(glyphs)
    glyphs[font.getBestCmap()[ord(char)]].draw(pen)
    return pen.bounds[3] / font["head"].unitsPerEm


def width(font, text):
    cmap = font.getBestCmap()
    return sum(font["hmtx"][cmap[ord(c)]][0] for c in text if ord(c) in cmap) / font["head"].unitsPerEm


renames = {}
for name, source, weight, family, digits in JOBS:
    old = TTFont(ORIG / name)
    new = instantiateVariableFont(TTFont(source), {"wght": weight})
    options = subset.Options(layout_features=["kern", "liga", "lnum", "tnum"], name_IDs=["*"])
    cutter = subset.Subsetter(options)
    if digits:
        cutter.populate(unicodes=list(old.getBestCmap()))
    else:
        wanted = set(old.getBestCmap()) | set(range(32, 0x250)) | set(range(0x400, 0x530)) | set(range(0x2000, 0x2200))
        cutter.populate(unicodes=sorted(wanted))
    cutter.subset(new)
    char = "0" if digits else "H"
    # Scale by unitsPerEm: never taller than the old capitals and never wider than the old text.
    scale = cap(old, char) / cap(new, char)
    scale = min(scale, width(old, "0123456789" if digits else SAMPLE) / width(new, "0123456789" if digits else SAMPLE))
    upm = round(new["head"].unitsPerEm / scale)
    new["head"].unitsPerEm = upm
    ratio = upm / old["head"].unitsPerEm
    for table, keys in (("hhea", ("ascent", "descent", "lineGap")),
                        ("OS/2", ("sTypoAscender", "sTypoDescender", "sTypoLineGap", "usWinAscent", "usWinDescent"))):
        for key in keys:
            setattr(new[table], key, round(getattr(old[table], key) * ratio))
    for record in list(new["name"].names):
        if record.nameID in (1, 4, 6, 16, 17, 21, 22, 25):
            new["name"].removeNames(nameID=record.nameID)
    for name_id, value in ((1, family), (4, family), (6, family.replace(" ", ""))):
        new["name"].setName(value, name_id, 3, 1, 0x409)
    renames[old["name"].getDebugName(1)] = family
    new.save(FONTS / name)
    print("%-46s %-28s scale %.3f cap %.3f/%.3f width %.2f/%.2f" % (
        name, family, scale, cap(new, char), cap(old, char),
        width(new, "0123456789" if digits else SAMPLE), width(old, "0123456789" if digits else SAMPLE)))

# Keep each .meta (and its GUID); only the font family names it lists change.
for meta in FONTS.glob("*.meta"):
    data = meta.read_bytes()
    out = data
    for before, after in renames.items():
        out = re.sub(rb"(?m)^(  - )" + re.escape(before.encode()) + rb"(\r?)$", rb"\g<1>" + after.encode() + rb"\2", out)
    if out != data:
        meta.write_bytes(out)
        print("renamed in", meta.name)
