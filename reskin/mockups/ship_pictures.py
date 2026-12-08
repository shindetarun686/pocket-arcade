"""New tap-match tiles, memory faces and backs, sliding pictures and digits, all drawn here.
Writes over the files in Assets/Resources/ReferenceUI (same names and sizes, .meta untouched).
Run from this folder:  python ship_pictures.py <scratch folder>"""
import math
import random
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
UI = ROOT / "Assets" / "Resources" / "ReferenceUI"
SCRATCH = Path(sys.argv[1])
SCRATCH.mkdir(parents=True, exist_ok=True)
INKSCAPE = "C:/Program Files/Inkscape/bin/inkscape.exe"
INK = "#2F1D52"


def render(name, w, h, body, size=None):
    old = Image.open(UI / (name + ".png")).size
    assert size is None or size == old, (name, old)
    src = SCRATCH / (name + ".svg")
    src.write_text('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d">%s</svg>'
                   % (old[0], old[1], w, h, body), encoding="utf-8")
    subprocess.run([INKSCAPE, str(src), "-o", str(UI / (name + ".png"))], check=True, capture_output=True)
    assert Image.open(UI / (name + ".png")).size == old


# ---- icon library (100 x 100) ----------------------------------------------------------------
def P(d, fill, w=3.5):
    return '<path d="%s" fill="%s" stroke="%s" stroke-width="%s" stroke-linejoin="round" stroke-linecap="round"/>' % (d, fill, INK, w)


def L(d, colour=INK, w=3.5):
    return '<path d="%s" fill="none" stroke="%s" stroke-width="%s" stroke-linejoin="round" stroke-linecap="round"/>' % (d, colour, w)


def O(x, y, r, fill, w=3.5):
    return '<circle cx="%s" cy="%s" r="%s" fill="%s" stroke="%s" stroke-width="%s"/>' % (x, y, r, fill, INK, w)


def E(x, y, rx, ry, fill, w=3.5, turn=0):
    return '<ellipse cx="%s" cy="%s" rx="%s" ry="%s" fill="%s" stroke="%s" stroke-width="%s" transform="rotate(%s %s %s)"/>' % (x, y, rx, ry, fill, INK, w, turn, x, y)


def D(x, y, r, fill="#FFFFFF", o=1):
    return '<circle cx="%s" cy="%s" r="%s" fill="%s" opacity="%s"/>' % (x, y, r, fill, o)


LEAF = "#3FBF6A"
ICONS = [
    # fruit and vegetables
    P("M50 30C30 16 8 32 14 58C20 84 38 94 50 84C62 94 80 84 86 58C92 32 70 16 50 30Z", "#F0405E") + L("M50 30Q48 16 56 8") + P("M56 16Q72 4 80 16Q68 28 56 16Z", LEAF) + E(30, 46, 6, 11, "#FF9FB0", 0, 30),
    P("M50 14C38 14 38 32 32 42C16 56 20 90 50 90C80 90 84 56 68 42C62 32 62 14 50 14Z", "#A8DA3C") + L("M50 14L54 5") + E(34, 62, 5, 12, "#DCF58A", 0, 15),
    O(50, 55, 36, "#FF962E") + P("M50 20Q66 4 80 14Q68 28 50 20Z", LEAF) + D(38, 46, 7, "#FFC27A") + D(58, 68, 2.5, "#C96A10") + D(68, 56, 2.5, "#C96A10"),
    P("M10 52Q22 20 56 22Q80 24 90 48Q80 78 52 80Q24 80 10 52Z", "#FFE13D") + P("M10 52l-6 2 7 6Z", "#FFE13D") + E(34, 40, 12, 5, "#FFF6A8", 0, -20),
    P("M20 20Q26 62 56 74Q74 80 90 70Q80 94 50 90Q14 82 12 26Z", "#FFD93D") + L("M20 20L14 10", "#7A4A20", 7) + L("M26 44Q38 76 76 80", "#E0A800", 3),
    P("M50 92C24 76 12 54 18 38C24 24 40 26 50 32C60 26 76 24 82 38C88 54 76 76 50 92Z", "#FF3B4E") + P("M30 28L50 32L70 28L60 20L66 10L50 18L34 10L40 20Z", LEAF) + "".join(D(x, y, 2.4, "#FFE49A") for x, y in ((36, 48), (50, 42), (64, 48), (44, 62), (58, 62), (50, 76))),
    "".join(O(x, y, 13, "#8E4FE0") + D(x - 4, y - 4, 3.5, "#CFA8FF") for x, y in ((30, 36), (52, 34), (72, 38), (40, 56), (62, 56), (51, 76))) + L("M52 22Q52 12 62 6", "#7A4A20", 5) + P("M50 18Q34 4 22 16Q36 28 50 18Z", LEAF),
    L("M30 62Q36 30 66 14", LEAF, 5) + L("M70 62Q66 36 66 14", LEAF, 5) + O(30, 70, 18, "#D81E52") + O(70, 70, 18, "#D81E52") + D(24, 64, 5, "#FF8AA8") + D(64, 64, 5, "#FF8AA8") + P("M66 14Q84 6 92 20Q76 28 66 14Z", LEAF),
    P("M6 40A44 44 0 0 0 94 40Z", "#2EA85A") + P("M15 40A35 35 0 0 0 85 40Z", "#FF4F6A", 2) + "".join(E(x, y, 3, 4.5, INK, 0) for x, y in ((32, 50), (50, 58), (68, 50), (42, 66), (60, 66))),
    P("M50 34L34 6L50 18L52 2L60 18L72 8L64 34Z", LEAF) + E(50, 62, 27, 32, "#FFC22E") + L("M28 48L70 84M30 70L56 92M42 34L74 64M72 48L30 84M70 70L46 92M58 34L26 64", "#C9820A", 2.5),
    P("M58 30Q78 36 74 48L22 94Q10 94 12 82L46 36Q50 28 58 30Z", "#FF8A2E") + P("M60 34Q60 8 74 8Q76 18 70 26Q86 14 94 24Q86 38 66 40Z", LEAF) + L("M34 62l10 6M26 76l8 5", "#C95E10", 3),
    P("M50 8C70 16 72 62 50 80C28 62 30 16 50 8Z", "#FFD23D") + "".join(D(x, y, 3.4, "#E09E00") for x in (42, 50, 58) for y in (24, 36, 48, 60)) + P("M50 94Q14 80 20 40Q40 56 50 94Z", LEAF) + P("M50 94Q86 80 80 40Q60 56 50 94Z", "#2EA85A"),
    P("M34 56H66L62 86Q50 94 38 86Z", "#FFF1D8") + P("M8 52Q10 14 50 12Q90 14 92 52Q70 64 50 60Q30 64 8 52Z", "#E8384E") + D(32, 34, 7) + D(58, 26, 6) + D(70, 46, 5.5) + D(46, 48, 4),
    P("M40 52L44 92H56L60 52Z", "#8ACB5A") + O(30, 44, 18, "#2E9A4A") + O(70, 44, 18, "#2E9A4A") + O(50, 30, 22, "#38AE56") + D(42, 24, 4, "#8FE39A"),
    P("M60 28C86 40 88 74 66 86C44 98 20 84 26 66C32 50 44 56 60 28Z", "#6E2E9A") + P("M60 28Q48 20 40 28Q54 30 56 40Q64 34 70 40Q68 26 78 24Q70 16 60 28Z", LEAF) + L("M66 20L72 8", "#2E8A4A", 6) + E(42, 74, 4, 9, "#B47AE0", 0, 50),
    P("M26 36Q50 22 74 36Q90 60 74 84Q62 94 50 86Q38 94 26 84Q10 60 26 36Z", "#32B85A") + L("M50 32Q46 18 60 10", "#7A4A20", 6) + E(30, 56, 4, 12, "#9BE8A8", 0, 10),
    P("M50 90C16 88 8 44 30 30Q42 24 50 32Q58 24 70 30C92 44 84 88 50 90Z", "#FF9A7A") + L("M50 32Q42 56 50 86", "#E0603C", 3) + P("M50 30Q58 8 80 14Q72 32 50 30Z", LEAF),
    E(50, 58, 38, 33, "#E8322E") + P("M50 30L34 16L46 22L50 8L56 22L68 16L60 30L70 38L50 34L30 38Z", LEAF) + D(30, 52, 7, "#FF8A7A"),
    E(50, 52, 40, 36, "#8A5A2A") + E(50, 52, 31, 28, "#9BD83C", 0) + E(50, 52, 10, 9, "#F4F8D0", 0) + "".join(D(50 + 18 * math.cos(i * math.pi / 5), 52 + 16 * math.sin(i * math.pi / 5), 2.6, INK) for i in range(10)),
    P("M50 8C68 8 70 28 78 44C94 74 74 94 50 94C26 94 6 74 22 44C30 28 32 8 50 8Z", "#2E6A32") + P("M50 18C62 18 62 34 69 48C80 72 68 84 50 84C32 84 20 72 31 48C38 34 38 18 50 18Z", "#D8EE8A", 0) + O(50, 64, 13, "#8A4A22"),
    # sweets and food
    O(50, 52, 40, "#D99A55") + P("M14 44Q22 14 50 15Q82 16 87 46Q80 60 70 52Q62 66 50 56Q40 68 30 54Q20 62 14 44Z", "#FF6FA8", 2.5) + O(50, 52, 13, "#FFFFFF") + L("M30 30l6 5M62 28l-3 8M72 44l-9 1M44 22l1 8", "#FFF1A8", 4),
    P("M22 52H78L68 92H32Z", "#3AA0E8") + P("M16 54C8 36 26 28 32 32C30 12 70 12 68 32C80 26 94 40 84 54Z", "#FFC8DC") + O(50, 16, 8, "#E8264A") + L("M40 60l3 28M60 60l-3 28", "#1E6AA8", 3),
    P("M30 46L50 94L70 46Z", "#E0A050") + L("M38 56L58 74M62 56L42 74", "#A86A20", 2.5) + O(36, 40, 18, "#FF8AB8") + O(64, 40, 18, "#7FE0C8") + O(50, 24, 19, "#FFE08A"),
    L("M50 60V96", "#C9A0F0", 8) + O(50, 36, 30, "#FF4F78") + L("M50 36a6 6 0 0 1 6 6a12 12 0 0 1-12 0a18 18 0 0 1 6-24a24 24 0 0 1 24 18", "#FFFFFF", 6),
    P("M28 38L6 24L10 52L4 76L30 62Z", "#2FC8F5") + P("M72 38L94 24L90 52L96 76L70 62Z", "#2FC8F5") + E(50, 50, 27, 23, "#9A5CF0") + L("M40 32Q52 50 42 68M56 30Q70 50 58 70", "#E0CCFF", 5),
    P("M10 40L70 14L90 40Z", "#FFF1E4") + P("M10 40H90V82H10Z", "#7A3A2A") + L("M12 60H88", "#FF9FC0", 8) + P("M10 40H90V50Q80 58 70 50Q60 58 50 50Q40 58 30 50Q20 58 10 50Z", "#FF6F9A", 2.5) + O(62, 20, 7, "#E8264A"),
    P("M12 22Q50 4 88 22L50 94Z", "#FFD25A") + P("M12 22Q50 4 88 22L83 32Q50 16 17 32Z", "#D98A3C") + O(40, 40, 8, "#E8384E", 2) + O(62, 38, 8, "#E8384E", 2) + O(50, 62, 8, "#E8384E", 2) + D(52, 48, 3, LEAF),
    P("M12 42Q14 14 50 14Q86 14 88 42Z", "#E8A040") + P("M10 44H90Q94 52 84 56L70 50L56 58L42 50L28 58L12 54Z", LEAF) + P("M12 58H88V70H12Z", "#7A3A22") + P("M14 72H86Q86 90 66 90H34Q14 90 14 72Z", "#E8A040") + D(36, 28, 3) + D(54, 22, 3) + D(68, 32, 3),
    P("M50 8C26 14 8 50 14 70C22 92 44 86 56 90C76 96 96 76 88 52C82 30 70 6 50 8Z", "#FFFFFF") + O(50, 56, 18, "#FFB81E") + D(44, 50, 5, "#FFE49A"),
    P("M8 46L74 20Q90 28 92 46Z", "#FFE06A") + P("M8 46H92V80H8Z", "#FFC22E") + O(30, 62, 7, "#E09A10", 2) + O(62, 68, 9, "#E09A10", 2) + O(76, 56, 4, "#E09A10", 2),
    P("M14 40C2 18 30 8 50 14C70 8 98 18 86 40Q82 46 82 50V86Q50 94 18 86V50Q18 46 14 40Z", "#C8782E") + P("M24 40C18 28 34 22 50 26C66 22 82 28 76 40Q72 44 72 50V78Q50 84 28 78V50Q28 44 24 40Z", "#FFE2A8", 0),
    L("M54 32L66 4H80", "#FF4F78", 7) + P("M22 32H78L68 94H32Z", "#E8F4FF") + P("M26 52H74L68 90H32Z", "#FF8A2E", 0) + P("M16 24H84V34H16Z", "#9A5CF0"),
    P("M38 8H62V22L72 38V90Q72 94 66 94H34Q28 94 28 90V38L38 22Z", "#FFFFFF") + P("M28 50H72V76H28Z", "#3AA0E8", 2.5) + P("M36 4H64V14H36Z", "#E8384E"),
    P("M8 50Q34 14 70 38L94 18Q90 50 94 82L70 62Q34 86 8 50Z", "#2FC8F5") + O(28, 46, 6, "#FFFFFF") + D(28, 46, 2.5, INK) + L("M46 36Q56 50 46 66", "#1C78B0", 4),
    P("M6 66Q10 26 50 22Q90 26 94 66Q86 80 76 68Q64 48 50 48Q36 48 24 68Q14 80 6 66Z", "#E89A38") + L("M30 30l8 22M50 24v22M70 30l-8 22", "#A85E10", 4),
    L("M50 66V96", "#E0B070", 10) + P("M24 28Q24 8 50 8Q76 8 76 28V68Q76 74 68 74H32Q24 74 24 68Z", "#9A5CF0") + P("M24 44H76V68Q76 74 68 74H32Q24 74 24 68Z", "#FF8AB8", 2.5) + E(36, 28, 4, 11, "#D8C0FF", 0),
    O(50, 52, 38, "#D89448") + "".join(O(x, y, r, "#5A2E1A", 1.5) for x, y, r in ((36, 36, 7), (62, 32, 5.5), (66, 58, 7), (42, 62, 6), (52, 48, 4), (28, 54, 4))),
]
TAP = [i for i in range(len(ICONS)) if i not in (15, 30)]   # pepper, bread: spares
assert len(TAP) == 35, len(TAP)


def icon(i, x, y, size):
    return '<g transform="translate(%.1f %.1f) scale(%.4f)">%s</g>' % (x, y, size / 100.0, ICONS[i])


def box(x, y, w, h, cut, fill, stroke="none", sw=0):
    pts = ((x + cut, y), (x + w - cut, y), (x + w, y + cut), (x + w, y + h - cut), (x + w - cut, y + h), (x + cut, y + h), (x, y + h - cut), (x, y + cut))
    return '<polygon points="%s" fill="%s" stroke="%s" stroke-width="%s" stroke-linejoin="round"/>' % (" ".join("%g,%g" % p for p in pts), fill, stroke, sw)


# ---- tap match: 35 tiles (there is no 27), white cut-corner card in the original card area ----
for n, i in zip([v for v in range(1, 37) if v != 27], TAP):
    body = (box(1, 3, 158, 169, 20, "#C9B8F0") + box(1, 3, 158, 160, 20, "#FBF8FF", "#B9A6E8", 2) + icon(i, 22, 22, 116))
    render("B2_TapTile%02d" % n, 160, 175, body, (160, 175))

# ---- memory: 16 faces and the back ---------------------------------------------------------
FACES = (8, 26, 5, 22, 33, 0, 14, 21, 12, 31, 28, 9, 25, 4, 18, 34)
GROUNDS = ("#2E6A86", "#7A4FD6", "#146C70", "#C9507A", "#2A4A9A", "#C8782E", "#2E8A5A", "#5A2A7A",
           "#2F5FA8", "#8A3A5A", "#3A7A3A", "#46307A", "#1E7A8A", "#A8465A", "#B07A20", "#3E4A8A")
for k, (i, ground) in enumerate(zip(FACES, GROUNDS)):
    body = box(0, 0, 144, 144, 18, "#FBF8FF") + box(11, 11, 122, 122, 12, ground) + '<circle cx="72" cy="72" r="52" fill="#FFFFFF" opacity=".92"/>' + icon(i, 28, 28, 88)
    render("M_Icon_%02d" % (k + 1), 144, 144, body, (144, 144))
render("M_Icon_Background", 144, 144, box(0, 0, 144, 144, 18, "#FBF8FF") + box(11, 11, 122, 122, 12, "#8A4FD6") + box(11, 11, 122, 62, 12, "#9C66E4")
       + '<path d="M72 38L104 72L72 106L40 72Z" fill="#FFCE5C" stroke="#E0A020" stroke-width="4" stroke-linejoin="round"/>'
       + '<path d="M72 56L88 72L72 88L56 72Z" fill="#FFF1C0"/>', (144, 144))

# ---- sliding puzzle: nine pictures, each with detail in every part --------------------------
rnd = random.Random(11)


def sky(a, b):
    return '<defs><linearGradient id="g" x1="0" y1="0" x2="0.4" y2="1"><stop offset="0" stop-color="%s"/><stop offset="1" stop-color="%s"/></linearGradient></defs><rect width="1200" height="1200" fill="url(#g)"/>' % (a, b)


def dots(n, colour, r0, r1, y0=0, y1=1200):
    return "".join(D(rnd.randint(30, 1170), rnd.randint(y0 + 20, y1 - 20), rnd.randint(r0, r1), colour, .9) for _ in range(n))


def shape(d, fill):
    return '<path d="%s" fill="%s" stroke="%s" stroke-width="10" stroke-linejoin="round"/>' % (d, fill, INK)


def big(i, x, y, size, turn=0):
    return '<g transform="rotate(%d %d %d)">%s</g>' % (turn, x + size / 2, y + size / 2, icon(i, x, y, size))


def disc(x, y, r, fill):
    return '<circle cx="%d" cy="%d" r="%d" fill="%s" stroke="%s" stroke-width="10"/>' % (x, y, r, fill, INK)


PICTURES = [
    # rocket and ringed planet
    sky("#241A63", "#7B2F8A") + dots(60, "#FFE9A0", 4, 10) + disc(330, 860, 230, "#FF8A5C") + disc(270, 790, 60, "#FFB48A")
    + '<ellipse cx="330" cy="860" rx="360" ry="90" fill="none" stroke="#FFCE5C" stroke-width="34" transform="rotate(-18 330 860)"/>'
    + shape("M820 100Q990 290 930 600H710Q650 290 820 100Z", "#F4EEFF") + disc(820, 330, 76, "#2FC8F5") + shape("M710 480L590 700L720 650Z", "#FF4F78")
    + shape("M930 480L1050 700L920 650Z", "#FF4F78") + shape("M750 610H890L860 700L820 820L780 700Z", "#FFB018") + disc(1060, 150, 80, "#FFE08A") + disc(150, 190, 55, "#7FE0C8"),
    # sailing boat
    sky("#7FD6F5", "#FFE0B0") + disc(950, 220, 130, "#FFC23D") + shape("M60 240q60-80 160-40q80-70 160 20q90-10 90 70H80Z", "#FFFFFF")
    + shape("M0 780Q150 720 300 780T600 780T900 780T1200 780V1200H0Z", "#2F8AD0") + shape("M0 960Q150 900 300 960T600 960T900 960T1200 960V1200H0Z", "#1C5FA8")
    + shape("M280 800H900L800 960H380Z", "#C8503A") + shape("M570 160V800", "none") + shape("M595 180L880 720H595Z", "#FF6F9A") + shape("M545 290L300 720H545Z", "#FFF1D8")
    + shape("M570 160L690 200L570 240Z", "#8A4FD6") + big(33, 80, 980, 190) + big(33, 900, 1000, 160, 20),
    # hot air balloons
    sky("#B8A0F5", "#FFD0C0") + "".join(
        shape("M%d %dC%d %d %d %d %d %dC%d %d %d %d %d %dZ" % (x, y + r * 1.5, x - r * 1.6, y + r * .3, x - r, y - r * 1.2, x, y - r * 1.2, x + r, y - r * 1.2, x + r * 1.6, y + r * .3, x, y + r * 1.5), a)
        + shape("M%d %dC%d %d %d %d %d %dC%d %d %d %d %d %dZ" % (x, y + r * 1.5, x - r * .7, y + r * .3, x - r * .5, y - r * 1.2, x, y - r * 1.2, x + r * .5, y - r * 1.2, x + r * .7, y + r * .3, x, y + r * 1.5), b)
        + shape("M%d %dh%dv%dh-%dZ" % (x - r * .22, y + r * 1.68, r * .44, r * .34, r * .44), "#8A5A2A")
        for x, y, r, a, b in ((360, 330, 200, "#FF4F78", "#FFCE5C"), (880, 560, 160, "#2FC8F5", "#FFFFFF"), (280, 850, 105, "#3FD08A", "#FFE08A")))
    + shape("M0 1080Q300 940 620 1090T1200 1040V1200H0Z", "#3A9A5A") + shape("M780 180q50-60 130-30q80-40 120 40q80 0 70 60H780Z", "#FFFFFF") + disc(1090, 90, 55, "#FFC23D"),
    # castle
    sky("#2A1660", "#F08A9A") + dots(30, "#FFFFFF", 3, 7, 0, 500) + disc(180, 190, 95, "#FFE9A0")
    + shape("M0 940Q300 820 600 900T1200 880V1200H0Z", "#2E6A62") + shape("M300 480H900V950H300Z", "#B9A8E8") + shape("M180 380H360V950H180Z", "#9A86D8")
    + shape("M840 300H1020V950H840Z", "#9A86D8") + shape("M150 380L270 170L390 380Z", "#E8384E") + shape("M810 300L930 80L1050 300Z", "#2FA6A0")
    + shape("M480 260H720V500H480Z", "#CFC0F5") + shape("M450 260L600 60L750 260Z", "#FFB018") + shape("M520 950V760Q600 650 680 760V950Z", "#5A2A1E")
    + "".join(shape("M%d %dh60v80h-60Z" % (x, y), "#FFE08A") for x, y in ((240, 460), (900, 400), (900, 600), (420, 580), (720, 580), (570, 330)))
    + shape("M600 1200Q560 1040 600 950", "none") + big(7, 60, 980, 170) + big(12, 980, 990, 160),
    # mountains and lake
    sky("#FF9A6A", "#FFE6A0") + disc(600, 420, 190, "#FFF1C0") + shape("M-50 800L300 220L650 800Z", "#6E4FB8") + shape("M300 220L420 420L350 400L300 460L250 390L185 410Z", "#FFFFFF")
    + shape("M420 800L860 120L1250 800Z", "#4A3A9A") + shape("M860 120L990 340L910 320L860 400L790 300L735 315Z", "#FFFFFF") + shape("M0 790H1200V1200H0Z", "#2F8AB0")
    + "".join(shape("M%d %dh160" % (x, y), "none") for x, y in ((120, 900), (760, 880), (430, 1000), (880, 1080), (140, 1110)))
    + "".join(shape("M%d %dl70 -150l70 150ZM%d %dv50" % (x, y, x + 70, y), "#1E6A4A") for x, y in ((40, 780), (170, 810), (980, 800), (1060, 760)))
    + shape("M500 990H760L700 1060H560Z", "#C8503A") + shape("M630 990V880L730 970Z", "#FFFFFF") + shape("M80 110q40-40 80 0q40-40 80 0", "none") + shape("M520 90q30-30 60 0q30-30 60 0", "none"),
    # under the sea
    sky("#2FC8D8", "#0E2A5A") + dots(40, "#BDEBFF", 6, 20) + big(33, 90, 130, 330) + big(33, 700, 420, 420, 12) + big(33, 160, 640, 240, -14)
    + shape("M0 1060Q250 960 500 1070T1200 1030V1200H0Z", "#E8B86A") + "".join(shape("M%d 1080q-70 -120 0 -230q70 -100 0 -210" % x, "none").replace(INK, "#1E9A5A").replace('stroke-width="10"', 'stroke-width="38"') for x in (90, 620, 1100))
    + shape("M330 1080L390 920L450 1080L560 990L480 1130H330Z", "#FF6F9A") + disc(870, 1050, 80, "#FF8A2E") + big(33, 940, 100, 180) + disc(560, 240, 40, "#BDEBFF"),
    # city at night
    sky("#140A3A", "#5A2A7A") + dots(45, "#FFFFFF", 3, 7, 0, 600) + disc(930, 200, 120, "#FFF1C0") + disc(980, 170, 100, "#3A1F68")
    + "".join(shape("M%d %dH%dV1080H%dZ" % (x, y, x + w, x), col) + "".join('<rect x="%d" y="%d" width="36" height="46" fill="%s"/>' % (x + 30 + i * 62, y + 40 + j * 80, "#FFE08A" if rnd.random() < .6 else "#2A1A5A") for i in range((w - 30) // 62) for j in range((1040 - y) // 80))
              for x, y, w, col in ((30, 480, 230, "#4A3A9A"), (270, 260, 200, "#2E5A9A"), (480, 600, 250, "#8A3A7A"), (740, 380, 210, "#2E7A7A"), (960, 640, 210, "#5A4AB0")))
    + shape("M0 1080H1200V1200H0Z", "#241A3A") + "".join(shape("M%d 1140h90" % x, "none").replace(INK, "#FFCE5C") for x in range(40, 1200, 200))
    + shape("M470 1090q0-60 70-60h90q60 0 70 60Z", "#E8384E") + disc(520, 1100, 28, "#FFFFFF") + disc(650, 1100, 28, "#FFFFFF"),
    # fruit table
    sky("#FFE0A8", "#FF9A7A") + "".join('<rect x="%d" y="0" width="60" height="760" fill="#FFFFFF" opacity=".22"/>' % x for x in range(30, 1200, 150))
    + shape("M0 780H1200V1200H0Z", "#9A5A32") + shape("M0 780H1200V840H0Z", "#C07A44") + big(9, 420, 250, 560) + big(0, 80, 520, 380) + big(4, 760, 640, 400, -10)
    + big(6, 330, 640, 360) + big(2, 60, 840, 300) + big(8, 640, 880, 330, 14) + big(7, 60, 80, 260) + big(1, 930, 120, 240) + big(16, 400, 40, 200),
    # garden
    sky("#8FD8FF", "#D8F8C0") + disc(190, 190, 110, "#FFC23D") + shape("M0 760Q300 640 600 760T1200 720V1200H0Z", "#4FB85A") + shape("M0 960Q300 860 700 980T1200 940V1200H0Z", "#2E9A4A")
    + "".join(shape("M%d %dV%d" % (x, y, y + 340), "none").replace(INK, "#1E7A3A") + "".join(disc(x + int(r * 1.15 * math.cos(i * math.pi / 3)), y + int(r * 1.15 * math.sin(i * math.pi / 3)), r, col) for i in range(6)) + disc(x, y, int(r * .85), "#FFE06A")
              for x, y, r, col in ((250, 620, 90, "#FF4F78"), (640, 430, 110, "#9A5CF0"), (980, 700, 85, "#FFFFFF"), (520, 900, 55, "#FF8A2E")))
    + shape("M870 260q-110-130-130 0q10 90 130 30q120 60 130-30q-20-130-130 0Z", "#2FC8F5") + shape("M870 240v90", "none") + shape("M400 160q60-70 150-30q80-50 130 30q70 0 60 60H400Z", "#FFFFFF") + big(12, 80, 960, 200) + big(5, 940, 990, 170),
]
assert len(PICTURES) == 9
for k, body in enumerate(PICTURES):
    render("SlidingPuzzle_Image_%d" % (k + 1), 1200, 1200, body, (1200, 1200))

# ---- digits: white, tinted by the game; app's own open font (Lilita One) ---------------------
for d in range(10):
    path = UI / ("Numbers_%d.png" % d)
    w, h = Image.open(path).size
    font = ImageFont.truetype(str(ROOT / "Assets/Resources/Fonts/LilitaOne.ttf"), 200)
    mask = Image.new("L", (400, 400), 0)
    ImageDraw.Draw(mask).text((200, 200), str(d), font=font, fill=255, anchor="mm")
    glyph = mask.crop(mask.getbbox())
    scale = min(w / glyph.width, h / glyph.height)
    glyph = glyph.resize((max(1, round(glyph.width * scale)), max(1, round(glyph.height * scale))), Image.LANCZOS)
    alpha = Image.new("L", (w, h), 0)
    alpha.paste(glyph, ((w - glyph.width) // 2, (h - glyph.height) // 2))
    out = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    out.putalpha(alpha)
    out.save(path)

# contact sheet for review
sheet = Image.new("RGBA", (9 * 190, 7 * 195), (60, 30, 90, 255))
names = ["B2_TapTile%02d" % v for v in range(1, 37) if v != 27] + ["M_Icon_%02d" % v for v in range(1, 17)] + ["M_Icon_Background"] + ["SlidingPuzzle_Image_%d" % v for v in range(1, 10)]
for i, name in enumerate(names):
    im = Image.open(UI / (name + ".png")).convert("RGBA")
    im.thumbnail((180, 185))
    sheet.alpha_composite(im, ((i % 9) * 190 + 5, (i // 9) * 195 + 5))
sheet.save(SCRATCH / "sheet.png")
print("ok", len(names))
