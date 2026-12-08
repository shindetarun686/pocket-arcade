"""Mock-ups only (not used by the app): posters and in-game screens for games 11-20.
Writes next10-posters.png and next10-screens.png. Screen coordinates are the app's 720 x 1612 page."""
import math, re, subprocess, sys, tempfile
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFont
from fontTools.ttLib import TTFont
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.varLib.instancer import instantiateVariableFont

import first9 as f9
from first9 import Scene, light, dark, mix, chamfered, cube, die, GOLD, PINK, SKY, MINT, VIOLET, WHITE, LILAC

TMP = Path(tempfile.mkdtemp(prefix="next10-"))
RED, BLUE, INK_V, GREY = "#FF5F57", "#12B8E6", "#2F1D52", "#A89CC4"


# ---- text --------------------------------------------------------------------------------------
_fonts = {}


def font(face):
    if face not in _fonts:
        file, weight = {"slab": ("Bitter.ttf", 800), "sans": ("SofiaSansSemiCondensed.ttf", 800)}[face]
        _fonts[face] = instantiateVariableFont(TTFont(f9.ROOT / "reskin/fonts" / file), {"wght": weight})
    return _fonts[face]


def outline(text, cx, cy, size, face="slab", anchor="middle"):
    f = font(face)
    glyphs, cmap = f.getGlyphSet(), f.getBestCmap()
    k = size / f["head"].unitsPerEm
    names = [cmap[ord(c)] for c in text]
    width = sum(glyphs[n].width for n in names) * k
    x = cx - (width / 2 if anchor == "middle" else width if anchor == "end" else 0)
    base = cy + f["OS/2"].sCapHeight * k / 2
    pen = SVGPathPen(glyphs)
    for n in names:
        glyphs[n].draw(TransformPen(pen, (k, 0, 0, -k, x, base)))
        x += glyphs[n].width * k
    return pen.getCommands()


# ---- 2D canvas ---------------------------------------------------------------------------------
class Canvas:
    def __init__(self, w, h):
        self.w, self.h, self.defs, self.body, self.n = w, h, [], [], 0

    def grad(self, a, b, x1=0, y1=0, x2=0, y2=1):
        self.n += 1
        self.defs.append('<linearGradient id="c%d" x1="%s" y1="%s" x2="%s" y2="%s"><stop offset="0" stop-color="%s"/><stop offset="1" stop-color="%s"/></linearGradient>' % (self.n, x1, y1, x2, y2, a, b))
        return "url(#c%d)" % self.n

    def glow(self, x, y, rx, ry, colour, strength=.6):
        self.n += 1
        self.defs.append('<radialGradient id="c%d"><stop offset="0" stop-color="%s" stop-opacity="%s"/><stop offset="1" stop-color="%s" stop-opacity="0"/></radialGradient>' % (self.n, colour, strength, colour))
        self.body.append('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="url(#c%d)"/>' % (x, y, rx, ry, self.n))

    def add(self, s):
        self.body.append(re.sub(r'(fill|stroke)="(#[0-9A-Fa-f]{6})([0-9A-Fa-f]{2})"', lambda m: '%s="%s" %s-opacity="%.2f"' % (m[1], m[2], m[1], int(m[3], 16) / 255), s))

    def rect(self, x, y, w, h, fill, r=0, extra=""):
        self.add('<rect x="%.1f" y="%.1f" width="%.1f" height="%.1f" rx="%.1f" fill="%s" %s/>' % (x, y, w, h, r, fill, extra))

    def circle(self, x, y, r, fill, extra=""):
        self.add('<circle cx="%.1f" cy="%.1f" r="%.1f" fill="%s" %s/>' % (x, y, r, fill, extra))

    def poly(self, pts, fill, extra=""):
        self.add('<polygon points="%s" fill="%s" %s/>' % (" ".join("%.1f,%.1f" % p for p in pts), fill, extra))

    def path(self, d, fill="none", extra=""):
        self.add('<path d="%s" fill="%s" %s/>' % (d, fill, extra))

    def text(self, s, cx, cy, size, fill="#FFFFFF", face="slab", anchor="middle", shadow=None):
        d = outline(s, cx, cy, size, face, anchor)
        if shadow:
            self.path(d, shadow, 'transform="translate(0 %.1f)"' % max(2, size * .07))
        self.path(d, fill)

    def plate(self, x, y, w, h, colour, c=14, lip=7, face=None):
        """Grape chamfered plate with a darker lip and a light top edge."""
        c = min(c, w / 2, h / 2)
        self.poly(chamfered(x, y + lip, w, h, c), dark(colour, .45))
        self.poly(chamfered(x, y, w, h, c), face or self.grad(light(colour, .16), colour), 'stroke="%s" stroke-width="2"' % light(colour, .32))

    def octagon(self, cx, cy, size, colour, lip=8):
        self.plate(cx - size / 2, cy - size / 2, size, size, colour, c=size * .29, lip=lip)

    def save(self, name, scale):
        svg = TMP / (name + ".svg")
        svg.write_text('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d"><defs>%s</defs>%s</svg>'
                       % (self.w, self.h, self.w, self.h, "".join(self.defs), "".join(self.body)), encoding="utf-8")
        out = TMP / (name + ".png")
        subprocess.run([f9.INK, str(svg), "-w", str(int(self.w * scale)), "-o", str(out)], check=True, capture_output=True)
        return Image.open(out).convert("RGBA")


# ---- shared HUD --------------------------------------------------------------------------------
def screen(top, bottom, glow=None):
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, c.grad(top, bottom))
    if glow:
        c.glow(360, 760, 520, 620, glow, .35)
    c.text("9:41", 40, 38, 26, face="sans", anchor="start")
    c.rect(628, 28, 52, 22, "none", 6, 'stroke="#FFFFFF" stroke-width="3"')
    c.rect(633, 33, 34, 12, "#FFFFFF", 3)
    return c


def icon(c, kind, x, y, s, colour):
    st = 'stroke="%s" stroke-width="%.1f" stroke-linecap="round" stroke-linejoin="round"' % (colour, s * .17)
    if kind == "back":
        c.path("M%.1f %.1fl%.1f %.1fl%.1f %.1f" % (x + s * .2, y - s * .45, -s * .45, s * .45, s * .45, s * .45), extra=st)
    elif kind in ("restart", "undo", "redo"):
        flip = -1 if kind == "redo" else 1
        if kind == "restart":
            c.path("M%.1f %.1fa%.1f %.1f 0 1 1 %.1f %.1f" % (x + s * .45, y, s * .45, s * .45, -s * .2, -s * .35), extra=st)
            c.path("M%.1f %.1fl%.1f %.1fl%.1f %.1f" % (x + s * .34, y - s * .72, -s * .08, s * .38, -s * .36, -s * .08), extra=st)
        else:
            c.path("M%.1f %.1fh%.1fa%.1f %.1f 0 0 1 0 %.1fh%.1f" % (x - flip * s * .4, y - s * .2, flip * s * .52, s * .3, s * .3, s * .6, -flip * s * .4), extra=st) if flip > 0 else \
                c.path("M%.1f %.1fh%.1fa%.1f %.1f 0 0 0 0 %.1fh%.1f" % (x + s * .4, y - s * .2, -s * .52, s * .3, s * .3, s * .6, s * .4), extra=st)
            c.path("M%.1f %.1fl%.1f %.1fl%.1f %.1f" % (x - flip * s * .14, y - s * .45, -flip * s * .27, s * .25, flip * s * .27, s * .25), extra=st)
    elif kind == "bulb":
        c.circle(x, y - s * .12, s * .36, colour)
        c.rect(x - s * .17, y + s * .2, s * .34, s * .26, colour, s * .08)
    elif kind == "column":
        c.rect(x - s * .3, y - s * .45, s * .6, s * .9, "none", s * .1, st)
        c.path("M%.1f %.1fh%.1fM%.1f %.1fv%.1f" % (x - s * .16, y, s * .32, x, y - s * .16, s * .32), extra=st)


def nav(c, back=(18, 112), restart=(606, 112), size=96, greyed=False):
    for (x, y), kind in ((back, "back"), (restart, "restart")):
        c.octagon(x + size / 2, y + size / 2, size, "#B9AFCF" if greyed and kind == "restart" else "#F7F4FF")
        icon(c, kind, x + size / 2, y + size / 2, size * .42, "#7C6F96" if greyed and kind == "restart" else "#6B2FB3")


def power(c, cx, cy, size, kind, label, badge=None, video=False):
    c.octagon(cx, cy, size, "#8A4FD6", 9)
    icon(c, kind, cx, cy, size * .44, "#FFFFFF")
    c.text(label, cx, cy + size / 2 + 30, 24, "#EDE6FF", "sans")
    if badge is not None or video:
        bx, by = cx + size * .4, cy - size * .4
        c.circle(bx, by, 21, "#FFC23D", 'stroke="#FFFFFF" stroke-width="3"')
        if video:
            c.poly([(bx - 7, by - 10), (bx + 11, by), (bx - 7, by + 10)], "#2F1D52")
        else:
            c.text(str(badge), bx, by, 24, "#2F1D52")


def level_header(c, tier, level):
    c.plate(264, 112, 192, 36, "#43306A", c=10, lip=4)
    c.text(tier, 360, 130, 20, "#E4D8FF", "sans")
    c.text("Level %d" % level, 360, 186, 44, shadow="#1A0F2E")


def mode_header(c, mode, left, right_label, right):
    c.plate(257, 100, 206, 30, "#43306A", c=9, lip=3) if mode else None
    if mode:
        c.text(mode, 360, 115, 18, "#E4D8FF", "sans")
    for x, label, value, ink in ((160, left[0], left[1], "#FFFFFF"), (376, right_label, right, "#6FE8CF")):
        c.plate(x, 136, 184, 74, "#372955", c=14, lip=5)
        c.text(label, x + 92, 154, 18, "#BFB0E0", "sans")
        c.text(value, x + 92, 186, 34, ink)


def versus(c, tier, you, bot, y=124):
    c.plate(284, y - 14, 152, 30, "#4A3770", c=9, lip=0)
    c.plate(161, y, 397, 82, "#372955", c=16, lip=6)
    c.text(tier, 360, y + 4, 18, "#CDBDF0", "sans")
    for x, name, value, ink in ((252, "YOU", you, "#FF8078"), (468, "BOT", bot, "#4FD0F4")):
        c.text(name, x, y + 22, 24, ink, "sans")
        c.text(str(value), x, y + 55, 36, ink)
    c.text("VS", 360, y + 50, 32)


# ---- playing cards -----------------------------------------------------------------------------
ASPECT = 36.6 / 26.3


def suit(c, s, x, y, r, colour):
    if s == "D":
        c.poly([(x, y - r), (x + r * .76, y), (x, y + r), (x - r * .76, y)], colour)
    elif s == "C":
        for dx, dy in ((0, -.48), (-.52, .2), (.52, .2)):
            c.circle(x + dx * r, y + dy * r, r * .47, colour)
        c.poly([(x - r * .3, y + r), (x + r * .3, y + r), (x, y)], colour)
    elif s == "S":
        c.path("M{x} {a}C{b} {d} {e} {y} {e} {f}C{e} {g} {h} {g} {x} {i}C{j} {g} {k} {g} {k} {f}C{k} {y} {l} {d} {x} {a}Z".format(
            x=x, y=y, a=y - r, b=x + r * .25, d=y - r * .55, e=x + r, f=y + r * .25, g=y + r * .8, h=x + r * .3, i=y + r * .42,
            j=x - r * .3, k=x - r, l=x - r * .25), colour)
        c.poly([(x - r * .32, y + r), (x + r * .32, y + r), (x, y + r * .2)], colour)
    else:
        c.path("M{x} {a}C{b} {d} {e} {f} {e} {g}C{e} {h} {i} {h} {x} {j}C{k} {h} {l} {h} {l} {g}C{l} {f} {m} {d} {x} {a}Z".format(
            x=x, a=y + r, b=x - 0, d=y + r, e=x + r, f=y + r * .1, g=y - r * .35, h=y - r * 1.05, i=x + r * .25, j=y - r * .45,
            k=x - r * .25, l=x - r, m=x), colour)


def card(c, x, y, w, rank, s="S", back=False, back_colour="#6B2FB3"):
    h = w * ASPECT
    c.rect(x, y + 3, w, h, "#00000055", w * .12)
    if back:
        c.rect(x, y, w, h, "#F4EEFF", w * .12)
        c.rect(x + w * .07, y + w * .07, w * .86, h - w * .14, c.grad(light(back_colour, .2), dark(back_colour, .15)), w * .08)
        c.poly([(x + w / 2, y + h / 2 - w * .22), (x + w * .68, y + h / 2), (x + w / 2, y + h / 2 + w * .22), (x + w * .32, y + h / 2)], "#FFC23D", 'opacity=".85"')
        return
    c.rect(x, y, w, h, c.grad("#FFFFFF", "#F1EAFB"), w * .12, 'stroke="#C9BCE4" stroke-width="1.5"')
    colour = "#E8444F" if s in "HD" else "#2B1D45"
    c.text(rank, x + w * .09, y + w * .22, w * .36, colour, anchor="start")
    suit(c, s, x + w * .76, y + w * .22, w * .14, colour)
    suit(c, s, x + w / 2, y + h * .65, w * .26, colour)


# ---- in-game screens ---------------------------------------------------------------------------
BOARD_HOOK = None    # set by before_after_screens to draw the board frame the code now has


def fill_screen(multi):
    c = screen("#2A1C47", "#160D28", "#6B2FB3")
    nav(c, (18, 112), (605, 112), greyed=True)
    level_header(c, "Medium", 3)
    if multi:  # 5 x 6, 19 tiles, 2 lines
        cols, rows = 5, 6
        shape = ["XXX..", "XXXX.", ".XXX.", ".XXXX", "..XXX", "...XX"]
        starts = {(0, 0): "#95C863", (4, 5): "#F393C1"}
    else:  # 4 x 5, 12 tiles, 1 line
        cols, rows = 4, 5
        shape = ["XX..", "XXX.", ".XX.", ".XXX", "..XX"]
        starts = {(0, 0): "#7DB8F2"}
    pitch = min(125.4, 712 / cols, (1612 - 290 - 250) / rows)
    k = pitch / 125.4
    x0, y0 = 360 - cols * pitch / 2, 766 - rows * pitch / 2
    cells = [(i, j) for j in range(rows) for i in range(cols) if shape[j][i] == "X"]
    if BOARD_HOOK:
        BOARD_HOOK(c, x0 - 4, y0 - 2, cols * pitch + 8, rows * pitch + 12)
    for i, j in cells:
        x, y = x0 + i * pitch + 5.7 * k, y0 + j * pitch + 5.7 * k
        c.plate(x, y, 114 * k, 108 * k, "#554278", c=13 * k, lip=9 * k)
    for (i, j), colour in starts.items():
        x, y = x0 + (i + .5) * pitch, y0 + (j + .5) * pitch - 2
        c.glow(x, y, 90 * k, 90 * k, colour, .8)
        c.circle(x, y + 5, 45 * k, dark(colour, .4))
        c.circle(x, y, 45 * k, c.grad(light(colour, .4), colour), 'stroke="#FFFFFF" stroke-width="%.1f"' % (4 * k))
    power(c, 628, 1612 - 205, 100, "bulb", "Hint", badge=2)
    return c


def water_screen():
    c = screen("#2A1C47", "#120A22", "#6B2FB3")
    nav(c, (19, 111), (604, 111), 97)
    level_header(c, "Easy", 1)
    colours = ["#FBCD00", "#EB002D", "#007DC9"]
    fills = [[0, 1, 2, 0], [1, 2, 0, 1], [2, 0, 1, 2], [], [], None]
    for t, stack in enumerate(fills):
        row, col = t // 3, t % 3
        cx, rim = 358.5 + (col - 1) * 187, 467 + row * 373
        c.plate(cx - 68, rim + 312, 136, 18, "#4A3770", c=7, lip=6)
        d = "M%.1f %.1fV%.1fQ%.1f %.1f %.1f %.1fQ%.1f %.1f %.1f %.1fV%.1f" % (
            cx - 50, rim, rim + 254, cx - 50, rim + 304, cx, rim + 304, cx + 50, rim + 304, cx + 50, rim + 254, rim)
        c.path(d + "Z", "#FFFFFF", 'opacity="%s"' % (.05 if stack is None else .1))
        if stack:
            c.add('<clipPath id="t%d"><path d="%sZ"/></clipPath><g clip-path="url(#t%d)">' % (t, d, t))
            for level, colour in enumerate(stack):
                y = rim + 304 - (level + 1) * 66
                c.rect(cx - 50, y, 100, 67 if level else 70, c.grad(light(colours[colour], .25), dark(colours[colour], .12)))
                c.rect(cx - 50, y, 100, 6, light(colours[colour], .45))
            c.add("</g>")
        c.path(d, extra='stroke="#D9C8FF" stroke-width="5" stroke-linecap="round"%s' % (' stroke-dasharray="14 12"' if stack is None else ""))
        c.rect(cx - 58, rim - 12, 116, 14, "#E9DEFF" if stack is not None else "#8C7CB0", 7)
        c.rect(cx - 38, rim + 24, 11, 210, "#FFFFFF", 6, 'opacity=".28"')
        if stack is None:
            c.rect(cx - 24, rim + 140, 48, 40, "#FFC23D", 8)
            c.path("M%.1f %.1fv-16a14 14 0 0 1 28 0v16" % (cx - 14, rim + 140), extra='stroke="#FFC23D" stroke-width="8"')
            c.octagon(cx, rim + 351, 75, "#8A4FD6", 6)
            c.poly([(cx - 12, rim + 336), (cx + 18, rim + 351), (cx - 12, rim + 366)], "#FFFFFF")
    power(c, 92, 1612 - 134, 106, "undo", "Undo")
    power(c, 628, 1612 - 134, 104, "bulb", "Hint", badge=2)
    return c


TOWER_TOP = "#FFC23D"    # the code has no special colour for the moving slab


def tower_screen():
    c = screen("#3B1D6E", "#E8719A", None)
    for i in range(42):
        x, y = (i * 173 + 41) % 700 + 10, (i * 311 + 90) % 640 + 230
        c.circle(x, y, 2 + i % 3, "#FFFFFF", 'opacity="%.2f"' % (.35 + (i % 4) * .15))
    c.path("M560 300L650 262", extra='stroke="#FFF3C4" stroke-width="5" stroke-linecap="round" opacity=".8"')
    c.glow(360, 1612, 620, 420, "#FFC27A", .85)
    c.add('<ellipse cx="360" cy="1760" rx="620" ry="300" fill="#6A3E9C"/><ellipse cx="360" cy="1800" rx="520" ry="270" fill="#4B2A7E"/>')
    nav(c, (18, 112), (606, 112))
    mode_header(c, "EASY MODE", ("SCORE", "7"), "ALL TIME", "24")

    def slab(cx, cy, w, d, colour, h=62):
        # isometric slab: cx, cy is the centre of the top face
        a, b = w * 34, d * 34
        left, front, right, back_ = (cx - a, cy + 0), (cx - a + b, cy + b * .55), (cx + a, cy), (cx + a - b, cy - b * .55)
        left = (cx - (a + b) / 2, cy - (b - a) * .275)
        front = (cx + (a - b) / 2, cy + (a + b) * .275)
        right = (cx + (a + b) / 2, cy + (b - a) * .275)
        back_ = (cx - (a - b) / 2, cy - (a + b) * .275)
        c.poly([left, front, (front[0], front[1] + h), (left[0], left[1] + h)], mix(colour, "#2A1250", .28))
        c.poly([front, right, (right[0], right[1] + h), (front[0], front[1] + h)], mix(colour, "#2A1250", .5))
        c.poly([left, front, right, back_], c.grad(light(colour, .42), colour, 0, 0, 1, 1), 'stroke="%s" stroke-width="3" stroke-linejoin="round"' % light(colour, .6))

    palette = ["#4B2F94", "#5B3AB0", "#6B46C8", "#7E55D8", "#9566E4", "#AD78EA", "#C88AE6", "#E69AD8"]
    sizes = [6.4, 6.4, 6.4, 6.4, 6.0, 6.0, 5.5, 5.1]
    for i, colour in enumerate(palette):
        slab(360, 1330 - i * 66, sizes[i], sizes[i], colour)
    slab(262, 742, 5.1, 5.1, TOWER_TOP)
    return c


def pips(c, n, x, y, w, colour="#2F1D52"):
    spots = {0: [], 1: [(.5, .5)], 2: [(.26, .26), (.74, .74)], 3: [(.26, .26), (.5, .5), (.74, .74)], 4: [(.28, .28), (.72, .28), (.28, .72), (.72, .72)],
             5: [(.26, .26), (.74, .26), (.5, .5), (.26, .74), (.74, .74)], 6: [(.28, .22), (.72, .22), (.28, .5), (.72, .5), (.28, .78), (.72, .78)]}
    for u, v in spots[n]:
        c.circle(x + u * w, y + v * w, w * .095, colour)


def tile(c, cx, cy, unit, a, b, vertical=True, back=False):
    w, h = (unit, unit * 2) if vertical else (unit * 2, unit)
    x, y = cx - w / 2, cy - h / 2
    c.rect(x, y + unit * .13, w, h, "#00000066", unit * .18)
    if back:
        c.rect(x, y, w, h, c.grad("#A877EC", "#5A2E9E"), unit * .18, 'stroke="#D9C4FF" stroke-width="2.5"')
        c.poly([(cx, cy - unit * .22), (cx + unit * .2, cy), (cx, cy + unit * .22), (cx - unit * .2, cy)], "#FFC23D")
        return
    c.rect(x, y + unit * .07, w, h, "#CDB98F", unit * .18)
    c.rect(x, y, w, h, c.grad("#FFF9EC", "#F8E9C8"), unit * .18)
    if vertical:
        c.rect(x + unit * .14, cy - 2.5, unit * .72, 5, "#B79B6A", 2)
        pips(c, a, x, y, unit)
        pips(c, b, x, cy, unit)
    else:
        c.rect(cx - 2.5, y + unit * .14, 5, unit * .72, "#B79B6A", 2)
        pips(c, a, x, y, unit)
        pips(c, b, cx, y, unit)


def domino_screen():
    c = screen("#241838", "#241838", "#7A4CC0")
    c.rect(0, 0, 720, 306, c.grad("#1B5F9E", "#2478B8"))
    c.rect(0, 306, 720, 12, "#12426E")
    c.rect(0, 1328, 720, 284, c.grad("#B23A68", "#7E2250"))
    c.rect(0, 1316, 720, 12, "#E0608E")
    nav(c, (19, 112), (605, 112))
    c.plate(265, 91, 190, 30, "#43306A", c=9, lip=0)
    c.text("Easy", 360, 106, 20, "#E4D8FF", "sans")
    for cx, name, colour, value in ((254, "YOU", "#C93B68", "15"), (466, "BOT", "#2C8FC9", "10")):
        c.plate(cx - 80, 126, 160, 60, colour, c=12, lip=5)
        c.text(name, cx - (44 if cx < 360 else -2), 156, 26, "#FFFFFF", "sans")
        c.text(value, cx + (4 if cx < 360 else 50), 156, 30)
    c.plate(312, 122, 96, 72, "#FFC23D", c=14, lip=6)
    c.text("GOAL", 360, 140, 18, "#4A2C00", "sans")
    c.text("150", 360, 170, 30, "#2F1D52")
    for i in range(6):
        tile(c, 360 + (i - 2.5) * 101.6, 296, 82, 0, 0, back=True)
    # chain on the table: 6|6 double with neighbours
    tile(c, 360, 806, 68, 6, 6)
    tile(c, 462, 806, 68, 6, 2, vertical=False)
    tile(c, 258, 806, 68, 4, 6, vertical=False)
    tile(c, 564, 806, 68, 2, 2)
    for i, (a, b) in enumerate(((4, 1), (5, 3), (2, 5), (0, 4), (3, 3), (1, 6))):
        tile(c, 360 + (i - 2.5) * 101.6, 1338, 82, a, b)
    c.rect(16, 1445, 160, 40, "#00000055", 20)
    c.text("Draw pile 12", 96, 1465, 24, "#FFFFFF", "sans")
    return c


def spades_screen():
    c = screen("#1D1233", "#120A22", None)
    c.rect(14, 318, 692, 863, "#8A4FD6", 60)
    c.rect(24, 328, 672, 843, c.grad("#35245A", "#221640"), 52)
    suit(c, "S", 360, 818, 120, "#4A3478")
    nav(c, (18, 112), (605, 112))
    c.plate(270, 90, 180, 30, "#F1ECFA", c=9, lip=0)
    c.text("Easy mode", 360, 105, 19, "#4A2C80", "sans")
    c.plate(160, 124, 400, 84, "#372955", c=16, lip=6)
    for x, name, value, ink in ((228, "US", "0", "#FF8078"), (492, "THEM", "0", "#4FD0F4")):
        c.text(name, x, 145, 20, ink, "sans")
        c.text(value, x, 180, 46, ink)
    c.text("Goal", 360, 148, 20, "#CDBDF0", "sans")
    c.text("250", 360, 180, 32)
    for x, label, value, ink in ((30, "Our Bid", "0/7", "#FF8078"), (470, "Their Bid", "0/6", "#4FD0F4")):
        c.plate(x, 228, 220, 76, "#43306A", c=14, lip=5)
        c.text(label, x + 110, 250, 21, "#CDBDF0", "sans")
        c.text(value, x + 110, 282, 32, ink)
    for i in range(13):
        card(c, 360 + (i - 6) * 11 - 32, 428 - 45, 64, "", back=True)
    for x in (68, 652):
        for i in range(13):
            cy = 818 - 27 + (i - 6) * 11
            c.add('<g transform="rotate(90 %d %.1f)">' % (x, cy))
            card(c, x - 32, cy - 45, 64, "", back=True)
            c.add("</g>")
    for px, py, name, colour in ((151, 818, "Ada", "#2C7FC0"), (360, 538, "Maya", "#B93A6A"), (569, 818, "Alan", "#2C7FC0"), (360, 1099, "YOU", "#B93A6A")):
        if name == "YOU":
            c.plate(px - 80, py - 55, 160, 60, "#FFC23D", c=22, lip=0)
        c.plate(px - 75, py - 50, 150, 50, colour, c=18, lip=4)
        c.text(name + "  0/%s" % {"YOU": 4, "Maya": 3, "Ada": 3, "Alan": 3}[name], px, py - 25, 28, "#FFFFFF", "sans")
    hand = [("A", "S"), ("J", "S"), ("7", "S"), ("4", "S"), ("K", "H"), ("9", "H"), ("3", "H"), ("A", "C"), ("8", "D"), ("Q", "D"), ("5", "D"), ("10", "D"), ("2", "D")]
    step = (660 - 104) / 12
    for i, (rank, s) in enumerate(hand):
        x = 360 - 330 + i * step
        card(c, x, 1249 - 72, 104, rank, s)
    return c


def spider_screen(single):
    c = screen("#1E3560", "#0F1B36", "#3A74C4") if single else screen("#25164A", "#12092A", "#6B2FB3")
    nav(c, (18, 112), (606, 112))
    mode_header(c, None, ("CURRENT STREAK", "2"), "ALL TIME", "5")
    u = 720 / 4.85
    back = "#6B2FB3" if single else "#B93A6A"
    cols = 7 if single else 10
    w = .44 * u * (1.36 if single else 1)
    top_w = .44 * u * (1.18 if single else 1)
    xs = [-2.2, -1.72, -1.23, -.74, -.25, .25, .74]
    fx = -2.08 + 1.18 * .03 if single else -2.16
    c.rect(360 + fx * u - top_w / 2, 238, top_w, top_w * ASPECT, "#FFFFFF14", 10, 'stroke="#FFFFFF55" stroke-width="2"')
    deals = 4 if single else 5
    for k in range(deals):
        gx = -.16 + 1.18 * (1.41 + .15 * k) if single else 1.56 + .15 * k
        card(c, 360 + gx * u - top_w / 2, 238, top_w, "", back=True, back_colour=back)
    ups = ["9", "K", "4", "J", "7", "2", "Q", "5", "10", "8"]
    for i in range(cols):
        gx = 1.0 + 1.36 * xs[i] if single else -2.16 + .48 * i
        hidden = i if single else (5 if i < 4 else 4)
        x, y = 360 + gx * u - w / 2, 238 + u
        if hidden == 0:
            c.rect(x, y, w, w * ASPECT, "#FFFFFF10", 10)
        for _ in range(hidden):
            card(c, x, y, w, "", back=True, back_colour=back)
            y += w * ASPECT * .17
        card(c, x, y, w, ups[i])
    for cx, kind, label, video in ((99, "undo", "Undo", False), (271, "redo", "Redo", False), (621, "column", "Add Column", True)):
        power(c, cx, 1402, 105, kind, label, video=video)
    return c


def yatzy_screen():
    c = screen("#3A2160", "#1C0F33", "#8A4FD6")
    nav(c, (18, 111), (604, 112), 97)
    versus(c, "EASY", 0, 0)
    u, cy = 43.9, 806
    wx, wy = lambda x: 360 + x * u, lambda y: cy - y * u
    c.plate(wx(-7.95), wy(12.59), 15.9 * u, 19.1 * u, "#6B4BA8", c=26, lip=12)
    c.plate(wx(-7.7), wy(12.0), 15.4 * u, 18.25 * u, "#F6F1FF", c=18, lip=0, face="#F6F1FF")
    rows = [10.85, 8.23, 5.61, 2.98, .36, -2.26]
    for r in (1, 3, 5):
        c.rect(wx(-7.6), wy(rows[r]) - 1.31 * u, 15.2 * u, 2.62 * u, "#E8DEFB")
    c.rect(wx(0) - 2, wy(12.0), 4, 18.1 * u, "#C9B8EC")
    c.text("YOU", wx(-3.87), wy(12.33), 22, "#FFB0AA", "sans")
    c.text("BOT", wx(-1.58), wy(12.33), 22, "#8FE0F8", "sans")
    c.text("YOU", wx(3.85), wy(12.33), 22, "#FFB0AA", "sans")
    c.text("BOT", wx(6.14), wy(12.33), 22, "#8FE0F8", "sans")
    size = 1.98 * u
    tags = ["3x", "4x", "3+2", "1-4", "1-5", "5x", "Sum"]
    for col, names, centre, ys in ((0, [1, 2, 3, 4, 5, 6], -3.86, rows), (1, tags, 3.86, rows + [-4.69])):
        for label, y in zip(names, ys):
            iy = wy(y)
            ix = wx(centre - 2.37)
            c.plate(ix - size / 2, iy - size / 2, size, size - 6, "#FFFFFF" if col == 0 else "#8A4FD6", c=14, lip=6)
            if col == 0:
                pips(c, label, ix - size * .38, iy - 3 - size * .38, size * .76)
            else:
                c.text(label, ix, iy - 2, 34, "#FFFFFF")
            for k, (off, colour) in enumerate(((-.01, "#F2635A"), (2.28, "#2BB3E6"))):
                x = wx(centre + off)
                c.rect(x - size / 2, iy - size / 2, size, size - 3, "#FFFFFF", 14, 'stroke="%s" stroke-width="3.5"' % colour)
    c.text("Bonus", wx(-6.2), wy(-4.5), 26, "#4A2C80", "sans")
    c.text("+35", wx(-6.2), wy(-5.35), 30, "#8A4FD6")
    for x, colour in ((-3.89, "#F2635A"), (-1.58, "#2BB3E6")):
        c.circle(wx(x), wy(-4.93), 2.23 * u / 2 - 6, "none", 'stroke="#D8CCF2" stroke-width="11"')
        c.text("0/63", wx(x), wy(-4.93), 21, colour, "sans")
    for i, n in enumerate((5, 5, 2, 6, 5)):
        x, y = wx((i - 2) * 3.08), wy(-8.3)
        c.circle(x, y, 2.25 * u / 2, "#4A3478", 'stroke="#8A6BC8" stroke-width="5"')
        d = 1.72 * u
        c.plate(x - d / 2, y - d / 2 - 3, d, d, "#FDFBFF", c=14, lip=7, face="#FDFBFF")
        pips(c, n, x - d / 2, y - d / 2 - 3, d)
        if n == 5:
            c.plate(x - u, y + 1.05 * u, 2 * u, .66 * u, "#FFC23D", c=9, lip=3)
            c.text("KEEP", x, y + 1.38 * u, 20, "#2F1D52", "sans")
    c.plate(35, 1369, 436.6, 104, "#C93B68", c=30, lip=10)
    c.text("ROLL", 220, 1421, 48, shadow="#6E1434")
    for k in range(3):
        c.circle(35 + 436.6 - 40 - k * 24, 1421, 8, "#FFFFFF", 'opacity="%s"' % (".35" if k == 0 else "1"))
    c.plate(493, 1369, 190, 104, "#1FA77A", c=30, lip=10)
    c.text("PLAY", 588, 1421, 44, shadow="#0C5C43")
    return c


def darts_board(c, cx, cy, r):
    outer = r * 1.2917
    c.circle(cx + 14, cy + 18, outer * 1.04, "#00000066")
    c.circle(cx, cy, outer * 1.035, "#8A4FD6")
    c.circle(cx, cy, outer, "#1B1030")

    def ring(radius, colours):
        for i in range(20):
            a0, a1 = math.radians(-99 + i * 18), math.radians(-81 + i * 18)
            c.path("M%.1f %.1fL%.2f %.2fA%.1f %.1f 0 0 1 %.2f %.2fZ" % (cx, cy, cx + radius * math.cos(a0), cy + radius * math.sin(a0), radius, radius,
                                                                       cx + radius * math.cos(a1), cy + radius * math.sin(a1)), colours[i % 2], 'stroke="#C9C0DC" stroke-width="1.2"')

    ring(r, ("#E83D55", "#14A06A"))
    ring(r * .93, ("#241838", "#FDF4E4"))
    ring(r * .62, ("#E83D55", "#14A06A"))
    ring(r * .55, ("#241838", "#FDF4E4"))
    c.circle(cx, cy, r * .095, "#14A06A", 'stroke="#C9C0DC" stroke-width="2"')
    c.circle(cx, cy, r * .045, "#E83D55")
    for i, n in enumerate((20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5)):
        a = math.radians(-90 + i * 18)
        c.text(str(n), cx + r * 1.15 * math.cos(a), cy + r * 1.15 * math.sin(a), r * .13, "#FFFFFF")


def darts_screen():
    c = screen("#3C2766", "#3C2766", None)
    for x in range(0, 720, 80):
        c.rect(x, 70, 40, 1120, "#46307A")
    c.glow(360, 640, 470, 470, "#C7A8FF", .45)
    c.rect(0, 1190, 720, 422, c.grad("#8A4660", "#4E2238"))
    for y in (1250, 1330, 1440):
        c.rect(0, y, 720, 4, "#00000033")
    c.rect(0, 1170, 720, 28, "#2A1646")
    nav(c, (19, 112), (605, 112))
    versus(c, "EASY", 301, 301)
    darts_board(c, 360, 639, 185.7)
    length, thick = 381, 25
    for horizontal, x, y, knob in ((True, 360, 985, 70), (False, 633, 639, -60)):
        w, h = (length, thick) if horizontal else (thick, length)
        c.rect(x - w / 2, y - h / 2, w, h, "#1D1233", thick / 2, 'stroke="#8A6BC8" stroke-width="3"')
        c.rect(x - (2 if horizontal else w / 2), y - (h / 2 if horizontal else 2), 4 if horizontal else w, h if horizontal else 4, "#FFFFFF")
        mx, my = (x + knob, y) if horizontal else (x, y + knob)
        c.rect(mx - (6 if horizontal else 25), my - (25 if horizontal else 6), 12 if horizontal else 50, 50 if horizontal else 12, "#FFC23D", 6)
    c.octagon(113, 1132, 80, "#8A4FD6", 6)
    c.circle(108, 1127, 17, "none", 'stroke="#FFFFFF" stroke-width="7"')
    c.path("M121 1140l13 13", extra='stroke="#FFFFFF" stroke-width="8" stroke-linecap="round"')
    # the dart in hand, seen from behind
    c.add('<ellipse cx="372" cy="1430" rx="70" ry="16" fill="#00000055"/>')
    for pts, colour in (([(360, 1330), (278, 1292), (336, 1346)], "#FF6F66"), ([(360, 1330), (442, 1292), (384, 1346)], "#E8444F"),
                        ([(360, 1330), (300, 1406), (360, 1358)], "#C92F45"), ([(360, 1330), (420, 1406), (360, 1358)], "#A91F38")):
        c.poly(pts, colour)
    c.rect(351, 1220, 18, 112, c.grad("#EFEAF8", "#8E82AC", 0, 0, 1, 0), 8)
    c.poly([(354, 1222), (366, 1222), (360, 1180)], "#D9D2EA")
    return c


# ---- posters -----------------------------------------------------------------------------------
def poster2d(top, bottom, glow):
    s = Scene(top, bottom, glow)
    return s


def flat_canvas(s):
    c = Canvas(300, 385)
    c.defs, c.body = s.defs, s.body
    return c


def p_multifill():
    s = Scene("#8148C8", "#1F0C42", "#D9B0FF", cx=153, cy=250, yaw=-24, elev=52, scale=.93)
    s.shadow(0, 0, -36, 175, 130, .6)
    shape = ["XXXX.", "XXXXX", ".XXXX", "XXXX.", "XX.XX"]
    paint = {}
    for cells, colour in ((((0, 0), (1, 0), (2, 0), (3, 0), (3, 1), (2, 1)), "#95C863"), (((0, 3), (0, 4), (1, 4), (1, 3), (2, 3)), "#F393C1"), (((4, 4), (3, 4), (3, 3), (3, 2), (4, 2), (4, 1)), "#FFB020")):
        paint[colour] = cells
    colour_of = {cell: col for col, cells in paint.items() for cell in cells}
    pos = lambda i, j: (-110 + i * 44 + 22, 88 - j * 44)
    order = sorted([(i, j) for j in range(5) for i in range(5) if shape[j][i] == "X"], key=lambda a: -s.turn(*pos(*a))[1])
    for i, j in order:
        x, y = pos(i, j)
        s.box(x - 20, y - 20, 40, 40, -14, 12 if (i, j) in colour_of else 0, colour_of.get((i, j), "#6C55A0"), c=7)
    for colour, cells in paint.items():
        points = [pos(*a) + (15,) for a in cells]
        s.line(points, dark(colour, .35), 13)
        s.line(points, "#FFFFFF", 6)
        x, y = pos(*cells[0])
        s.disc(x, y, 14, 12, 22, colour)
        hx, hy = pos(*cells[-1])
        px, py, _ = s.p(hx, hy, 20)
        s.glow(px, py, 34, 28, "#FFFFFF", .8)
        s.sphere(hx, hy, 24, 11, light(colour, .3))
    for x, y, r in ((264, 150, 11), (38, 158, 7), (272, 322, 6)):
        s.spark(x, y, r)
    return s


def p_blockfill():
    s = Scene("#38C6F0", "#102A6E", "#BFF1FF")
    c = flat_canvas(s)
    c.add('<g transform="translate(14 46) scale(.81) rotate(-9 150 255)">')
    cells = [(i, j) for j in range(4) for i in range(4) if (i, j) not in ((3, 0), (0, 3))]
    path = [(0, 0), (1, 0), (2, 0), (2, 1), (1, 1), (0, 1), (0, 2), (1, 2), (2, 2), (3, 2), (3, 3)]
    at = lambda i, j: (51 + i * 66, 156 + j * 62)
    for i, j in cells:
        x, y = at(i, j)
        c.plate(x - 29, y - 29, 58, 54, "#FFB521" if (i, j) in path else "#EAF6FF", c=10, lip=9)
    d = "M" + "L".join("%d %d" % (at(*p)[0], at(*p)[1] - 3) for p in path)
    c.path(d, extra='stroke="#A8500A" stroke-width="22" stroke-linecap="round" stroke-linejoin="round" transform="translate(0 4)"')
    c.path(d, extra='stroke="#FFFFFF" stroke-width="18" stroke-linecap="round" stroke-linejoin="round"')
    x, y = at(0, 0)
    c.circle(x, y - 3, 21, "#FF4E7A", 'stroke="#FFFFFF" stroke-width="5"')
    x, y = at(3, 3)
    c.glow(x, y, 46, 46, "#FFF6B0", 1)
    # fingertip finishing the line
    c.path("M{0} {1}c-14 -10 2 -30 17 -17l34 34c18 2 34 14 38 36l-30 30c-20 -2 -34 -14 -38 -34z".format(x - 6, y + 4), "#FFD8B8", 'stroke="#B4684A" stroke-width="3.5" stroke-linejoin="round"')
    c.add("</g>")
    for x, y, r in ((262, 128, 12), (40, 130, 8), (30, 356, 6)):
        s.spark(x, y, r)
    return s


def p_tower():
    s = Scene("#FF8FB4", "#4A1E7A", "#FFE0B0", cx=158, cy=336, yaw=-38, elev=28, scale=1.04)
    s.glow(236, 140, 60, 60, "#FFF1B8", .9)
    s.add if False else None
    s.shadow(0, 0, -20, 130, 90, .55)
    colours = ["#4B2F94", "#6B46C8", "#8A5FE0", "#B06FE0", "#E070B8", "#FF8A8A"]
    sizes = [126, 118, 112, 104, 94, 86]
    for i, (colour, w) in enumerate(zip(colours, sizes)):
        s.box(-w / 2 + i * 3, -w / 2, w, w, -16 + i * 27, 9 + i * 27, colour, c=6)
    s.box(-92, -40, 80, 80, 174, 199, "#FFC23D", c=6)
    a = s.p(-112, 0, 188)[:2]
    for dz in (-12, 4, 20):
        s.trail((a[0] - 44, a[1] + dz), (a[0] + 24, a[1] + dz), .5, 6, "#FFF4C0", .9)
    s.box(100, -60, 22, 40, 74, 96, "#FF8A8A", c=4)
    for x, y, r in ((42, 150, 10), (252, 232, 8), (60, 242, 5), (270, 128, 6)):
        s.spark(x, y, r)
    return s


def glass(c, x, y, w, h, bands, angle=0):
    c.add('<g transform="rotate(%s %.1f %.1f)">' % (angle, x + w / 2, y))
    d = "M%.1f %.1fV%.1fa%.1f %.1f 0 0 0 %.1f 0V%.1f" % (x, y, y + h - w / 2, w / 2, w / 2, w, y)
    cid = "gl%d" % len(c.body)
    c.add('<clipPath id="%s"><path d="%sZ"/></clipPath>' % (cid, d))
    c.path(d + "Z", "#FFFFFF", 'opacity=".12"')
    c.add('<g clip-path="url(#%s)">' % cid)
    part = h * .8 / 4
    for i, colour in enumerate(bands):
        by = y + h - (i + 1) * part
        c.rect(x, by, w, part + (30 if i == 0 else 1), c.grad(light(colour, .35), dark(colour, .2), 0, 0, 1, 0))
        c.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="5" fill="%s"/>' % (x + w / 2, by + 1, w / 2, light(colour, .5)))
    c.add("</g>")
    c.path(d, extra='stroke="#EAF6FF" stroke-width="3.5"')
    c.rect(x - 4, y - 7, w + 8, 9, "#EAF6FF", 4.5)
    c.rect(x + w * .14, y + 12, w * .13, h * .72, "#FFFFFF", 4, 'opacity=".45"')
    c.add("</g>")


def p_water():
    s = Scene("#2B6FD0", "#0B1440", "#7FD4FF")
    c = flat_canvas(s)
    c.glow(150, 352, 150, 30, "#9FE8FF", .6)
    glass(c, 30, 200, 54, 156, ["#FBCD00", "#FBCD00", "#EB002D", "#2DCB84"])
    glass(c, 216, 200, 54, 156, ["#2DCB84", "#F835E0", "#007DC9", "#FF7900"])
    glass(c, 123, 220, 56, 140, ["#007DC9", "#F835E0"])
    c.path("M137 175C150 182 152 206 151 262", extra='stroke="#FF4FD8" stroke-width="11" stroke-linecap="round"')
    c.path("M142 182C148 194 149 212 149 250", extra='stroke="#FFC4F4" stroke-width="3" stroke-linecap="round"')
    glass(c, 94, 144, 40, 108, ["#FFB020", "#F835E0"], angle=62)
    for x, y, r in ((139, 262, 6), (167, 254, 4), (128, 250, 3.5), (178, 238, 3)):
        c.circle(x, y, r, "#FF7AE4", 'stroke="#FFD6F8" stroke-width="1.5"')
    for x, y, r in ((256, 140, 11), (40, 170, 7), (232, 176, 5)):
        s.spark(x, y, r)
    return s


def p_domino():
    s = Scene("#2FAE92", "#07303A", "#B8FFE6", cx=150, cy=258, yaw=0, elev=66, scale=1.0, focal=1400)
    ring = [math.pi * i / 10 for i in range(20)]

    def big(cx, cy, angle, z, colour, ink, a, b, w=112):
        t = math.radians(angle)
        at = lambda u, v: (cx + u * math.cos(t) - v * math.sin(t), cy + u * math.sin(t) + v * math.cos(t))
        s.shadow(cx + 14, cy - 18, z - 30, w * .95, w * 1.15, .5)
        s.prism([at(*q) for q in chamfered(-w / 2, -w, w, 2 * w, 16)], z, z + 26, colour)
        s.line([at(-w * .36, 0) + (z + 27,), at(w * .36, 0) + (z + 27,)], ink, 6)
        spots = {2: [(-.26, -.26), (.26, .26)], 3: [(-.27, -.27), (0, 0), (.27, .27)], 5: [(-.27, -.27), (.27, -.27), (0, 0), (-.27, .27), (.27, .27)],
                 6: [(-.25, -.29), (.25, -.29), (-.25, 0), (.25, 0), (-.25, .29), (.25, .29)]}
        for n_, middle in ((a, w / 2), (b, -w / 2)):
            for u, v in spots[n_]:
                s.poly([at(u * w + w * .095 * math.cos(q), middle + v * w + w * .095 * math.sin(q)) + (z + 27,) for q in ring], ink)

    big(-62, -8, 22, 0, "#E8487A", "#FFFFFF", 5, 3)
    big(54, -2, -18, 44, "#FFF4DA", "#2F1D52", 6, 6, 120)
    for x, y, r in ((40, 128, 11), (272, 150, 8), (30, 350, 7)):
        s.spark(x, y, r)
    return s


def p_spades():
    s = Scene("#7C3FC8", "#1A0838", "#D9ADFF")
    c = flat_canvas(s)
    for i in range(16):
        a = i * math.pi / 8
        c.poly([(150, 250), (150 + 300 * math.cos(a), 250 + 300 * math.sin(a)), (150 + 300 * math.cos(a + .17), 250 + 300 * math.sin(a + .17))], "#FFFFFF", 'opacity=".06"')
    c.add('<g transform="rotate(15 196 262)">')
    card(c, 108, 130, 176, "K")
    c.add('</g><g transform="rotate(-10 128 262)">')
    c.rect(34, 138, 196, 268, "#00000055", 22)
    c.rect(26, 126, 196, 268, c.grad("#FFFFFF", "#EFE6FF"), 22, 'stroke="#FFC23D" stroke-width="7"')
    c.text("A", 60, 164, 56, "#2B1250")
    suit(c, "S", 60, 212, 19, "#2B1250")
    suit(c, "S", 133, 276, 84, "#FFC23D")
    suit(c, "S", 132, 270, 72, "#2B1250")
    c.add("</g>")
    c.poly([(178, 158), (170, 106), (196, 128), (216, 96), (236, 128), (264, 108), (252, 160)], "#FFC23D", 'stroke="#8A5A00" stroke-width="4" stroke-linejoin="round"')
    for x, y in ((170, 106), (216, 96), (264, 108)):
        c.circle(x, y, 7, "#FF5F7A", 'stroke="#FFF0C0" stroke-width="2"')
    for x, y, r in ((40, 112, 10), (274, 206, 9)):
        s.spark(x, y, r)
    return s


def spider(c, x, y, r, body="#2A0F4A"):
    for side in (-1, 1):
        for i, (dx, dy, ex, ey) in enumerate(((1.4, -1.1, 2.0, -.35), (1.65, -.45, 2.3, .4), (1.65, .25, 2.15, 1.2), (1.25, .8, 1.5, 1.9))):
            c.path("M%.1f %.1fQ%.1f %.1f %.1f %.1f" % (x + side * r * .4, y - r * .3 + i * r * .22, x + side * r * dx, y + r * dy, x + side * r * ex, y + r * ey),
                   extra='stroke="%s" stroke-width="%.1f" stroke-linecap="round"' % (body, r * .17))
    c.circle(x, y + r * .2, r, c.grad(light(body, .35), body))
    c.circle(x, y - r * .72, r * .56, c.grad(light(body, .3), body))
    for side in (-1, 1):
        c.circle(x + side * r * .22, y - r * .78, r * .17, "#FFFFFF")
        c.circle(x + side * r * .2, y - r * .75, r * .08, "#1A0830")
    c.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#FFFFFF" opacity=".35"/>' % (x - r * .38, y - r * .22, r * .26, r * .18))


def web(c, x, y, r, colour="#FFFFFF", opacity=.3):
    st = 'stroke="%s" stroke-width="1.5" opacity="%s"' % (colour, opacity)
    angles = [i * math.pi / 6 for i in range(12)]
    for a in angles:
        c.path("M%.1f %.1fL%.1f %.1f" % (x, y, x + r * math.cos(a), y + r * math.sin(a)), extra=st)
    for k in range(1, 6):
        q = r * k / 5.5
        c.path("M" + "L".join("%.1f %.1f" % (x + q * math.cos(a), y + q * math.sin(a)) for a in angles) + "Z", extra=st)


def p_spiderette():
    s = Scene("#3C7FC0", "#0C1C3C", "#9FD0FF")
    c = flat_canvas(s)
    web(c, 258, 118, 150, "#E4F4FF", .4)
    c.path("M205 0V176", extra='stroke="#FFFFFF" stroke-width="2.5" opacity=".9"')
    spider(c, 205, 196, 27, "#6B2FB3")
    for k, (rank, suit_) in enumerate((("K", "S"), ("Q", "H"), ("J", "S"), ("10", "H"))):
        c.add('<g transform="rotate(%d 90 %d)">' % (-14 + k * 5, 200 + k * 36))
        card(c, 40 + k * 18, 128 + k * 39, 82, rank, "S" if suit_ == "S" else "H")
        c.add("</g>")
    for x, y, r in ((48, 130, 9), (262, 300, 10), (212, 340, 5)):
        s.spark(x, y, r)
    return s


def p_spider():
    s = Scene("#B0305A", "#22061E", "#FF8CA8")
    c = flat_canvas(s)
    web(c, 150, 244, 190, "#FFD9E4", .3)
    for k, rank in enumerate(("A", "2", "3", "4", "5", "6", "7", "8")):
        a = -90 + k * 45 + 22.5
        x, y = 150 + 108 * math.cos(math.radians(a)), 256 + 94 * math.sin(math.radians(a))
        c.add('<g transform="rotate(%.1f %.1f %.1f)">' % (a + 90, x, y))
        card(c, x - 23, y - 32, 46, rank)
        c.add("</g>")
    c.glow(150, 246, 90, 90, "#FFC23D", .7)
    spider(c, 150, 252, 38, "#1E0C34")
    c.path("M138 252l12 -14 12 14 -12 14z", "#FFC23D")
    for x, y, r in ((40, 128, 8), (264, 132, 11), (272, 362, 5)):
        s.spark(x, y, r)
    return s


def p_yatzy():
    s = Scene("#F0588A", "#3A0E50", "#FFD0DC", cx=150, cy=282, yaw=-20, elev=42, scale=.95)
    s.glow(150, 250, 170, 150, "#FFE2A0", .75)
    for x, y, z, size, top, front, tilt in ((-134, 26, -26, 118, 5, 3, 0), (6, 44, 74, 112, 5, 4, 0), (-42, -78, -62, 128, 5, 6, 0)):
        s.shadow(x + size / 2 + 8, y + size / 2 - 10, z - 14, size * .85, size * .7, .5)
        die(s, x, y, z, size, top, front)
    for x, y, r in ((52, 122, 14), (268, 316, 10), (30, 352, 7)):
        s.spark(x, y, r)
    return s


def p_darts():
    s = Scene("#5B36A0", "#170830", "#C7A0FF")
    c = flat_canvas(s)
    c.add('<clipPath id="card"><path d="M22 0H278L300 22V363L278 385H22L0 363V22Z"/></clipPath><g clip-path="url(#card)">')
    c.circle(138, 292, 170, "#00000066")
    darts_board(c, 126, 282, 122)
    c.add("</g>")
    c.glow(126, 282, 66, 66, "#FFF0A0", .95)
    for i in range(9):
        a = i * 2 * math.pi / 9 + .3
        c.path("M%.1f %.1fL%.1f %.1f" % (126 + 22 * math.cos(a), 282 + 22 * math.sin(a), 126 + 46 * math.cos(a), 282 + 46 * math.sin(a)), extra='stroke="#FFF4B8" stroke-width="5" stroke-linecap="round"')
    c.path("M134 290L170 260", extra='stroke="#00000055" stroke-width="12" stroke-linecap="round"')
    c.path("M127 281L172 236", extra='stroke="#F1EDFA" stroke-width="9" stroke-linecap="round"')
    c.path("M170 238L226 182", extra='stroke="#8A5A00" stroke-width="31" stroke-linecap="round"')
    c.path("M170 236L224 182", extra='stroke="#FFC23D" stroke-width="24" stroke-linecap="round"')
    for k in range(4):
        c.path("M%d %dl17 17" % (176 + k * 11, 214 - k * 11), extra='stroke="#8A5A00" stroke-width="3"')
    c.path("M226 180L252 154", extra='stroke="#6B2FB3" stroke-width="13" stroke-linecap="round"')
    for pts, colour in (([(244, 162), (214, 104), (262, 98), (272, 134)], "#FF5F7A"), ([(244, 162), (298, 188), (296, 142), (272, 134)], "#C92F52"),
                        ([(244, 162), (272, 134), (262, 98), (290, 104), (296, 142)], "#FF8A9C")):
        c.poly(pts, colour, 'stroke="#FFE0E6" stroke-width="3" stroke-linejoin="round"')
    for x, y, r in ((44, 112, 11), (168, 108, 7)):
        s.spark(x, y, r)
    return s


GAMES = [("108_FILL2", "Multi-Color Fill", "3D", p_multifill, lambda: fill_screen(True)),
         ("139_TOWER", "Tower", "3D", p_tower, tower_screen),
         ("99_WATERSORT", "Water Sort", "2D", p_water, water_screen),
         ("107_DOMINO", "Domino", "3D", p_domino, domino_screen),
         ("108_FILL", "Block Fill", "2D", p_blockfill, lambda: fill_screen(False)),
         ("134_SPADES", "Spades", "2D", p_spades, spades_screen),
         ("109_SPIDERETTE", "Spiderette", "2D", p_spiderette, lambda: spider_screen(True)),
         ("109_SPIDERSOLITAIRE", "Spider Solitaire", "2D", p_spider, lambda: spider_screen(False)),
         ("71_YAZY", "Yatzy", "3D", p_yatzy, yatzy_screen),
         ("105_DARTS", "Darts", "2D", p_darts, darts_screen)]


def sheet(images, labels, w, h, name):
    out = Image.new("RGB", (5 * (w + 20) + 20, 2 * (h + 50) + 10), "#222222")
    pen = ImageDraw.Draw(out)
    face = ImageFont.truetype("arial.ttf", 22)
    for i, (im, label) in enumerate(zip(images, labels)):
        x, y = 20 + (i % 5) * (w + 20), 10 + (i // 5) * (h + 50)
        pen.text((x, y + 6), label, fill="white", font=face)
        im = im.resize((w, h), Image.LANCZOS)
        out.paste(im, (x, y + 38), im)
    out.save(f9.HERE / name)


def main():
    f9.HERE_OUT = TMP
    posters, screens = [], []
    original = f9.HERE
    for gid, _, _, poster, play in GAMES:
        s = poster()
        f9.HERE = TMP
        s.render((624, 800), gid)
        f9.HERE = original
        im = Image.open(TMP / (gid + ".png")).convert("RGBA")
        mask = Image.new("L", im.size, 0)  # keep everything inside the poster's cut corners
        ImageDraw.Draw(mask).polygon([(x * im.width / 300, y * im.height / 385) for x, y in ((22, 0), (278, 0), (300, 22), (300, 363), (278, 385), (22, 385), (0, 363), (0, 22))], fill=255)
        im.putalpha(ImageChops.multiply(im.getchannel("A"), mask))
        posters.append(im)
        if "apply" in sys.argv:
            target = f9.ROOT / (f9.POSTERS + gid + ".png")
            im.resize(Image.open(target).size, Image.LANCZOS).save(target)
        if "posters" not in sys.argv:
            screens.append(play().save(gid + "-screen", .5))
    sheet(posters, ["%d. %s (%s)" % (11 + i, g[1], g[2]) for i, g in enumerate(GAMES)], 312, 400, "next10-posters.png")
    if screens:
        sheet(screens, ["%d. %s" % (11 + i, g[1]) for i, g in enumerate(GAMES)], 360, 806, "next10-screens.png")
    # replace the redrawn AFTER posters on the before / after sheet
    pair = Image.open(f9.HERE / "before-after-posters-11-20.png").convert("RGB")
    for i, spot in ((2, (1414, 72)), (3, (1978, 72)), (5, (286, 481)), (8, (1978, 481)), (9, (2542, 481))):
        back = pair.getpixel((spot[0] - 6, spot[1] + 100))
        pair.paste(back, (spot[0] - 2, spot[1] - 2, spot[0] + 263, spot[1] + 336))
        im = posters[i].resize((260, 333), Image.LANCZOS)
        pair.paste(im, spot, im)
    pair.save(f9.HERE / "before-after-posters-11-20.png")


if __name__ == "__main__":
    main()
