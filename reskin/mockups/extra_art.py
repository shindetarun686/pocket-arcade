"""Writes the artwork the new screens load, from the same drawing code as the approved sheets."""
import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from extras import BADGES, INK, cup
from home_variants import CAT_COL, line
from next10 import Canvas

OUT = HERE.parent.parent / "Assets/Resources/ReferenceUI"


def save(c, name):
    c.save(name, 2).save(OUT / (name + ".png"))


def grape(c, col, awake, king):
    x, y = 90, 130
    line(c, "M%d %dq-4 -22 14 -34" % (x, y - 72), "#6B4A1F", 9)
    c.circle(x, y + 8, 78, "#00000022")
    c.circle(x, y, 76, col)
    c.circle(x - 28, y - 34, 13, "#FFFFFF77")
    for s in (-1, 1):
        if awake:
            c.circle(x + s * 24, y - 6, 9, INK)
        else:
            line(c, "M%d %dq12 12 24 0" % (x + s * 24 - 12, y - 8), "#8F82A8", 6)
    if awake:
        line(c, "M%d %dq24 24 48 0" % (x - 24, y + 22), INK, 8)
    else:
        c.text("z", x + 56, y - 56, 34, "#8F82A8", "slab")
    if king:
        c.poly([(x - 42, y - 66), (x - 48, y - 114), (x - 20, y - 90), (x, y - 124), (x + 20, y - 90), (x + 48, y - 114), (x + 42, y - 66)],
               "#FFC23D" if awake else "#BFB4D3")


for i in range(len(BADGES)):
    c = Canvas(180, 220)
    grape(c, CAT_COL[i % 7 + 1] if i < 11 else "#8A3CF0", True, i == 11)
    save(c, "Badge_%d" % i)
for name, king in (("Badge_Sleep", False), ("Badge_SleepKing", True)):
    c = Canvas(180, 220)
    grape(c, "#D5CCE6", False, king)
    save(c, name)

c = Canvas(680, 60)
line(c, "M20 34Q200 -4 340 32T660 24", "#4FA35A", 9)
save(c, "Vine")

c = Canvas(64, 64)
cup(c, 32, 32, "#FFFFFF")
save(c, "Home_cup")

c = Canvas(76, 48)
c.poly([(0, 0), (76, 0), (76, 48), (0, 48), (18, 24)], "#F0467C")
c.text("NEW", 46, 25, 22, "#FFFFFF", "slab")
save(c, "Home_ribbon")

# settings icons: note, speaker, vibration (white, 64 px)
c = Canvas(120, 96)
c.circle(42, 76, 14, "#FFFFFF")
c.circle(82, 66, 14, "#FFFFFF")
line(c, "M53 76v-46l40 -10v46", "#FFFFFF", 7)
save(c, "Tile_music")
c = Canvas(120, 96)
c.poly([(22, 34), (44, 34), (70, 12), (70, 82), (44, 60), (22, 60)], "#FFFFFF")
line(c, "M84 28q16 19 0 38M98 16q30 31 0 62", "#FFFFFF", 7)
save(c, "Tile_sound")
c = Canvas(120, 96)
c.rect(38, 14, 44, 68, "#FFFFFF", 10)
line(c, "M20 30v36M4 38v20M100 30v36M116 38v20", "#FFFFFF", 7)
save(c, "Tile_vibe")

# appearance skies
for i, name in enumerate(("Sky_day", "Sky_night")):
    c = Canvas(320, 200)
    c.rect(0, 0, 320, 200, c.grad(*(("#8FD3FF", "#FFE9A8") if i == 0 else ("#2B1B66", "#6B3FA8"))), 32)
    if i == 0:
        c.circle(236, 58, 38, "#FFC23D")
        for x, y, r in ((60, 60, 22), (92, 50, 30), (124, 62, 20)):
            c.circle(x, y, r, "#FFFFFF")
    else:
        c.circle(236, 58, 38, "#FFF1C2")
        c.circle(256, 44, 32, "#43288A")
        for x, y in ((50, 38), (110, 73), (150, 30), (80, 103)):
            c.circle(x, y, 5, "#FFFFFF")
    save(c, name)
