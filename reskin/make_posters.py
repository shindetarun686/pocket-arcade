"""Draws launcher posters (and the game sprites) as SVG in reskin/svg and renders them over the PNGs.
usage: make_posters.py [name ...]   (no names: all)"""
import math, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RENDER = Path.home() / ".claude/skills/app-ui-reskin/scripts/render_svg.py"
_font = None


def pts(p):
    return " ".join("%.1f,%.1f" % q for q in p)


def poly(p, fill, extra=""):
    return '<polygon points="%s" fill="%s" %s/>' % (pts(p), fill, extra)


def octo(x, y, w, h, c):
    return [(x + c, y), (x + w - c, y), (x + w, y + c), (x + w, y + h - c), (x + w - c, y + h), (x + c, y + h), (x, y + h - c), (x, y + c)]


def tile(x, y, w, h, fill, lip, c=14, d=10):
    """Chamfered tile with a darker lip underneath."""
    return poly(octo(x, y + d, w, h, c), lip) + poly(octo(x, y, w, h, c), fill)


def ngon(cx, cy, r, n, turn=0, sy=1.0):
    return [(cx + r * math.cos(turn + i * 2 * math.pi / n), cy + sy * r * math.sin(turn + i * 2 * math.pi / n)) for i in range(n)]


def text(x, y, s, size, fill):
    """Centred Bitter ExtraBold as outlines, so rendering does not depend on installed fonts."""
    global _font
    if _font is None:
        from fontTools.ttLib import TTFont
        from fontTools.varLib.instancer import instantiateVariableFont
        source = TTFont(next((ROOT / "reskin/fonts").glob("Bitter*.ttf")))
        _font = instantiateVariableFont(source, {"wght": 800}) if "fvar" in source else source
    from fontTools.pens.svgPathPen import SVGPathPen
    glyphs, cmap = _font.getGlyphSet(), _font.getBestCmap()
    names = [cmap[ord(ch)] for ch in str(s)]
    k = size / _font["head"].unitsPerEm
    pen_x = x - sum(glyphs[n].width for n in names) * k / 2
    out = ""
    for n in names:
        pen = SVGPathPen(glyphs)
        glyphs[n].draw(pen)
        out += '<path transform="translate(%.1f %.1f) scale(%.5f %.5f)" d="%s" fill="%s"/>' % (pen_x, y, k, -k, pen.getCommands(), fill)
        pen_x += glyphs[n].width * k
    return out


def line(p, colour, width, extra=""):
    return '<polyline points="%s" fill="none" stroke="%s" stroke-width="%s" stroke-linejoin="miter" %s/>' % (pts(p), colour, width, extra)


def poster(bg, body):
    # 624 x 800; the top 200 px stay plain for the launcher title.
    return poly(octo(0, 0, 624, 800, 46), bg) + body


# --- posters -----------------------------------------------------------------
def nuts():
    """Honeycomb of hex nuts seen from above."""
    out, R = "", 82
    colours = [("#FFC23D", "#B87F10"), ("#FF5C8A", "#B02A55"), ("#4FA8FF", "#1F5FA8"), ("#46D39A", "#1D8A60")]
    cells = [(-1, 0, 0), (0, 0, 0), (1, 0, 1), (-1.5, 1, 2), (-.5, 1, 1), (.5, 1, 1), (1.5, 1, 3), (-1, 2, 2), (0, 2, 2), (1, 2, 3), (-.5, 3, 0), (.5, 3, 3)]
    for col, row, k in cells:
        x, y = 312 + col * R * 1.74, 290 + row * R * 1.5
        f, d = colours[k]
        out += poly(ngon(x, y + 12, R, 6, math.pi / 6), d) + poly(ngon(x, y, R, 6, math.pi / 6), f)
        out += poly(ngon(x, y, 40, 8, math.pi / 8), "#2B1B47") + poly(ngon(x, y, 25, 8, math.pi / 8), "#D9D3E8")
    return poster("#2B1B47", out)


def pet(x, y, kind):
    face, ear = ("#FFF4E2", "#E8A23D") if kind == "cat" else ("#C98A5A", "#7A4A2C")
    out = ""
    if kind == "cat":
        out += poly([(x - 55, y - 15), (x - 48, y - 68), (x - 8, y - 42)], ear) + poly([(x + 55, y - 15), (x + 48, y - 68), (x + 8, y - 42)], ear)
    else:
        out += poly(octo(x - 72, y - 46, 38, 82, 14), ear) + poly(octo(x + 34, y - 46, 38, 82, 14), ear)
    out += poly(octo(x - 55, y - 48, 110, 104, 30), face)
    for s in (-1, 1):
        out += poly(ngon(x + s * 22, y - 6, 9, 8), "#221535")
    out += poly([(x - 11, y + 14), (x + 11, y + 14), (x, y + 27)], "#221535")
    return out


def petdoku():
    """Upright 4 x 4 board of coloured regions with two pets and crosses."""
    cols = {"a": ("#B79CF2", "#7E63C4"), "b": ("#FFB4C8", "#CC6F8C"), "c": ("#9ED8F5", "#5C9FC2"), "d": ("#FFD27A", "#C99532")}
    grid = ["aabb", "accb", "ddcb", "dddc"]
    marks = {(0, 1): "cat", (2, 3): "dog", (0, 0): "x", (1, 1): "x", (0, 3): "x", (3, 2): "x"}
    out = poly(octo(44, 232, 536, 536, 30), "#FFFFFF")
    for r in range(4):
        for c in range(4):
            x, y = 60 + c * 128, 248 + r * 128
            f, d = cols[grid[r][c]]
            out += tile(x, y, 120, 112, f, d, 14, 8)
            m = marks.get((r, c))
            if m in ("cat", "dog"):
                out += '<g transform="translate(%d %d) scale(.78) translate(%d %d)">' % (x + 60, y + 58, -(x + 60), -(y + 58)) + pet(x + 60, y + 60, m) + "</g>"
            elif m:
                out += line([(x + 38, y + 34), (x + 82, y + 78)], "#4A2E6B", 12) + line([(x + 82, y + 34), (x + 38, y + 78)], "#4A2E6B", 12)
    return poster("#F4EEFF", out)


def chevron_tile(x, y, turn, fill, lip, ink):
    arrow = [(-52, -18), (4, -18), (4, -48), (58, 0), (4, 48), (4, 18), (-52, 18)]
    a = math.radians(turn)
    p = [(x + 75 + px * math.cos(a) - py * math.sin(a), y + 75 + px * math.sin(a) + py * math.cos(a)) for px, py in arrow]
    return tile(x, y, 150, 150, fill, lip, 28, 14) + poly(p, ink)


def pointers():
    """3 x 3 arrow tiles with one flying out."""
    turns = [[180, 270, 0], [180, 90, 0], [90, 90, 270]]
    out = ""
    for r in range(3):
        for c in range(3):
            x, y = 63 + c * 174, 238 + r * 174
            if (r, c) == (1, 2):
                for k in range(3):
                    out += line([(x - 14 + k * 4, y + 40 + k * 35), (x + 30 + k * 4, y + 40 + k * 35)], "#FFC23D", 9)
                out += chevron_tile(x + 40, y, 0, "#FFC23D", "#B87F10", "#3A2408")
            else:
                out += chevron_tile(x, y, turns[r][c], "#FFFFFF", "#0F5E66", "#12414A")
    return poster("#14808A", out)


def maze():
    """Diamond-turned maze with a painted trail and an octagon ball."""
    rows = ["PPPP#", "##.P#", "..#PP", ".##.P", "...#B"]
    out = '<g transform="translate(312 500) rotate(45) translate(-200 -200)">'
    out += poly(octo(-22, -22, 444, 444, 30), "#3A0F2C")
    for r, row in enumerate(rows):
        for c, ch in enumerate(row):
            if ch == "#":
                continue
            fill = "#FFC23D" if ch in "PB" else "#8D5C80"
            out += poly(octo(c * 80 + 2, r * 80 + 2, 76, 76, 8), fill)
    out += poly(ngon(360, 366, 36, 8, math.pi / 8), "#9A7B20") + poly(ngon(360, 356, 36, 8, math.pi / 8), "#FFFFFF")
    return poster("#A8245C", out + "</g>")


def shikaku():
    """A solved 4 x 4 board: every rectangle's number equals its area."""
    rects = [(0, 0, 2, 2, 4, "#B79CF2"), (2, 0, 2, 1, 2, "#FFD27A"), (2, 1, 2, 3, 6, "#9ED8F5"), (0, 2, 1, 2, 2, "#FFB4C8"), (1, 2, 1, 2, 2, "#A7E3B4")]
    out = poly(octo(48, 236, 528, 528, 28), "#221535")
    for cx, cy, w, h, n, f in rects:
        x, y = 64 + cx * 124, 252 + cy * 124
        out += poly(octo(x + 6, y + 6, w * 124 - 12, h * 124 - 12, 18), f)
        out += text(x + w * 62, y + h * 62 + 28, n, 82, "#221535")
    return poster("#E9E1FA", out)


def matching():
    """A 3 and a 7 joined into ten."""
    out = ""
    for i, n in enumerate("5192846"):
        x, y = [(40, 232), (484, 226), (262, 222), (30, 640), (496, 650), (268, 668), (500, 452)][i]
        out += tile(x, y, 96, 96, "#2C6FC0", "#1B4C8C", 20) + text(x + 48, y + 70, n, 62, "#BFDCFF")
    out += line([(178, 400), (446, 588)], "#FFC23D", 26)
    for x, y, n in ((76, 322, "3"), (336, 466, "7")):
        out += tile(x, y, 212, 200, "#FFFFFF", "#9DB8E6", 44, 18) + text(x + 106, y + 154, n, 158, "#173D75")
    out += poly(ngon(412, 360, 78, 8, math.pi / 8), "#FFC23D") + text(412, 388, "10", 78, "#3A2408")
    return poster("#1F5FA8", out)


def block(x, y, f, d, s=104):
    return tile(x, y, s - 6, s - 6, f, d, 14, 9) + poly(octo(x + 18, y + 14, s - 42, s - 42, 10), "#FFFFFF", 'fill-opacity="0.28"')


def blocks():
    """A full row bursting while an L piece drops in."""
    A, P, B, G = ("#FFC23D", "#B87F10"), ("#FF5C8A", "#B02A55"), ("#4FA8FF", "#1F5FA8"), ("#46D39A", "#1D8A60")
    out = ""
    for c, k in enumerate([P, P, B, B, G, G]):
        out += block(0 + c * 104, 556, *k)
    out += poly([(0, 540), (624, 540), (624, 556), (0, 556)], "#FFF6C9")
    for x, y, k in ((0, 660, B), (104, 660, B), (416, 660, A), (520, 660, A), (312, 660, P)):
        out += block(x, y, *k)
    for x, y in ((208, 236), (208, 340), (312, 340)):
        out += block(x, y, *A)
    for x, y, r in ((70, 500, 20), (556, 494, 26), (480, 430, 12), (140, 448, 12), (330, 508, 16)):
        out += poly([(x, y - r), (x + r * .3, y - r * .3), (x + r, y), (x + r * .3, y + r * .3), (x, y + r), (x - r * .3, y + r * .3), (x - r, y), (x - r * .3, y - r * .3)], "#FFF6C9")
    return poster("#1D1233", out)


def escape():
    """Sliding bars with the red block leaving through the gate."""
    out = poly(octo(40, 232, 544, 528, 36), "#8F79B8") + poly(octo(62, 254, 500, 484, 22), "#221535")
    out += poly([(556, 428), (600, 428), (600, 556), (556, 556)], "#221535")
    S, D = "#D9CFF0", "#8F79B8"
    for x, y, w, h in ((78, 270, 230, 108), (322, 270, 108, 232), (442, 270, 108, 108), (78, 394, 108, 232), (200, 520, 232, 108), (442, 520, 108, 200), (78, 642, 354, 80)):
        out += tile(x, y, w, h - 10, S, D, 18)
    out += tile(450, 400, 164, 96, "#FF4D6D", "#A81F3E", 22)
    for k in range(2):
        out += line([(548 - k * 36, 424), (572 - k * 36, 448), (548 - k * 36, 472)], "#FFFFFF", 12)
    return poster("#4B3478", out)


def ballrun():
    """Zig-zag of floating isometric platforms with an amber faceted ball."""
    out = ""
    def slab(cx, cy, w, top="#6C55E0", left="#3C2A99", right="#2A1C73"):
        h = w * .5
        return (poly([(cx - w, cy), (cx, cy + h), (cx, cy + h + 38), (cx - w, cy + 38)], left)
                + poly([(cx + w, cy), (cx, cy + h), (cx, cy + h + 38), (cx + w, cy + 38)], right)
                + poly([(cx, cy - h), (cx + w, cy), (cx, cy + h), (cx - w, cy)], top)
                + line([(cx - w, cy), (cx, cy + h), (cx + w, cy)], "#8FE3FF", 5))
    out += slab(430, 262, 90) + slab(250, 352, 108) + slab(410, 466, 126) + slab(206, 622, 160, "#8268F5")
    out += poly([(206, 596), (236, 611), (206, 626), (176, 611)], "#FF5C8A")
    for k, (x, y, r) in enumerate(((392, 414, 20), (352, 456, 30), (300, 494, 42))):
        out += poly(ngon(x, y, r, 8, math.pi / 8), "#FFC23D", 'fill-opacity="%.2f"' % (.25 + k * .18))
    out += poly(ngon(234, 540, 72, 8, math.pi / 8), "#C97A0A") + poly(ngon(228, 532, 66, 8, math.pi / 8), "#FFC23D")
    out += poly([(204, 486), (250, 484), (232, 520), (186, 522)], "#FFE9AE")
    return poster("#100A26", out)


def die(x, y, s, pips, turn):
    spots = {5: [(-1, -1), (1, -1), (0, 0), (-1, 1), (1, 1)], 2: [(-1, -1), (1, 1)]}[pips]
    out = '<g transform="rotate(%d %d %d)">' % (turn, x, y) + tile(x - s / 2, y - s / 2, s, s, "#FFFFFF", "#B9ABD6", s * .2, 14)
    for px, py in spots:
        out += poly(ngon(x + px * s * .27, y + py * s * .27, s * .09, 8, math.pi / 8), "#3A1D63")
    return out + "</g>"


def backgammon():
    """Stacks of checkers seen from the side behind two big dice."""
    out = poly([(0, 690), (624, 690), (624, 754), (578, 800), (46, 800), (0, 754)], "#4A1F52")
    for i, (n, kind) in enumerate(((5, 0), (2, 1), (3, 0), (4, 1), (6, 1))):
        x = 74 + i * 119
        f, d = (("#FF8A6B", "#B04A32"), ("#6FD6E8", "#2A8798"))[kind]
        for k in range(n):
            y = 690 - k * 46
            out += poly(octo(x - 52, y - 30, 104, 44, 16), d) + poly(octo(x - 52, y - 40, 104, 40, 18), f)
    out += die(212, 330, 176, 5, -13) + die(420, 372, 150, 2, 17)
    return poster("#6E2F78", out)


# --- game sprites (drawn white / light grey: the game tints them) ------------
def vehicle(w, h, kind):
    ink, body, mid, glass = "#17101F", "#E4E1EA", "#FFFFFF", "#4A4258"
    out = ""
    def shell(y0, y1, inset, c):
        return poly(octo(inset - 8, y0, w - 2 * inset + 16, y1 - y0, c + 6), ink) + poly(octo(inset, y0 + 8, w - 2 * inset, y1 - y0 - 16, c), body)
    for y in (h * .17, h * .76):
        out += poly(octo(0, y, 34, h * .11 if h < 600 else 80, 10), ink) + poly(octo(w - 34, y, 34, h * .11 if h < 600 else 80, 10), ink)
    if kind == "car" or kind == "hatch":
        out += shell(2, h - 2, 22, 46 if kind == "car" else 66)
        out += poly([(50, h * .24), (w - 50, h * .24), (w - 62, h * .36), (62, h * .36)], glass)
        out += poly(octo(52, h * .39, w - 104, h * .26 if kind == "car" else h * .36, 20), mid)
        out += poly([(62, h * .68 if kind == "car" else h * .79), (w - 62, h * .68 if kind == "car" else h * .79), (w - 48, h * .79 if kind == "car" else h * .88), (48, h * .79 if kind == "car" else h * .88)], glass)
    elif kind == "truck":
        out += shell(h * .58, h - 1, 38, 34) + poly([(60, h * .80), (w - 60, h * .80), (w - 70, h * .90), (70, h * .90)], glass)
        out += shell(1, h * .62, 12, 24)
        for k in range(1, 4):
            out += poly(octo(38, h * .62 * k / 4 - 9, w - 76, 18, 6), mid)
    elif kind == "trailer":
        out += shell(h * .70, h - 2, 42, 34) + poly([(62, h * .87), (w - 62, h * .87), (w - 70, h * .94), (70, h * .94)], glass)
        out += shell(2, h * .70, 18, 24)
        for k in range(3):
            out += poly(octo(44, 40 + k * h * .215, w - 88, h * .17, 14), mid)
    else:
        out += shell(3, h - 3, 24, 40) + poly(octo(54, h * .08, w - 108, h * .72, 20), mid)
        for k in range(6):
            for x in (34, w - 52):
                out += poly(octo(x, h * .09 + k * h * .12, 18, h * .09, 5), glass)
        out += poly([(50, h * .86), (w - 50, h * .86), (w - 62, h * .93), (62, h * .93)], glass)
    return out


def hand():
    ink, skin = "#221535", "#FFD9A8"
    outline = [(88, 14), (132, 14), (146, 34), (146, 190), (176, 176), (204, 190), (208, 204), (236, 196), (260, 214), (268, 234), (298, 252), (298, 356), (262, 412), (262, 454), (96, 454), (96, 408), (10, 292), (8, 262), (34, 244), (74, 276), (74, 34)]
    return poly(outline, skin, 'stroke="%s" stroke-width="8" stroke-linejoin="miter"' % ink) + "".join(line([(x, 214), (x, 276)], ink, 8) for x in (146, 207, 265))


def clap():
    out = poly([(0, 74), (330, 0), (348, 76), (18, 150)], "#FFFFFF")
    for k in range(3):
        x = 52 + k * 96
        out += poly([(x, 68 - k * 21), (x + 48, 57 - k * 21), (x + 26, 116 - k * 21), (x - 22, 127 - k * 21)], "#000000", 'fill-opacity="0.45"')
    out += '<path fill-rule="evenodd" fill="#FFFFFF" d="M42 156 H330 L358 184 V369 L330 397 H46 L18 369 V180 Z M144 214 L270 278 L144 342 Z"/>'
    return out


def bolt_add():
    w = "#FFFFFF"
    out = poly(octo(2, 54, 62, 20, 6), w) + poly(octo(23, 33, 20, 62, 6), w) + poly(octo(38, 122, 109, 20, 6), w)
    out += poly(octo(78, 100, 28, 30, 7), w)
    for k, a in enumerate((1, .75, .5)):
        out += poly(ngon(92, 80 - k * 33, 14, 8, math.pi / 8), w, 'fill-opacity="%s"' % a)
    return out


def bevel():
    s, c = 190, 38
    return (poly([(0, 0), (s, 0), (s - c, c), (c, c)], "#FFFFFF", 'fill-opacity="0.40"') + poly([(0, 0), (c, c), (c, s - c), (0, s)], "#FFFFFF", 'fill-opacity="0.18"')
            + poly([(s, 0), (s, s), (s - c, s - c), (s - c, c)], "#000000", 'fill-opacity="0.20"') + poly([(0, s), (c, s - c), (s - c, s - c), (s, s)], "#000000", 'fill-opacity="0.34"'))


P, U = "Assets/Resources/ReferencePosters/", "Assets/Resources/ReferenceUI/"
ITEMS = {
    "118_RINGSORT": (P, 624, 800, nuts), "154_QUEENS": (P, 624, 800, petdoku), "141_ARROWS": (P, 624, 800, pointers),
    "125_AMAZE": (P, 624, 800, maze), "158_SHIKAKU": (P, 624, 800, shikaku), "152_MATCHINGNUMBERS": (P, 624, 800, matching),
    "116_BLOCKBLAST": (P, 624, 800, blocks), "110_UNBLOCKME": (P, 624, 800, escape), "132_SLOPE": (P, 624, 800, ballrun),
    "87_BACKGAMMON": (P, 624, 800, backgammon),
    "CAR_01": (U, 256, 507, lambda: vehicle(256, 507, "car")), "CAR_02": (U, 256, 510, lambda: vehicle(256, 510, "hatch")),
    "TRUCK_04": (U, 256, 512, lambda: vehicle(256, 512, "truck")), "TRUCK_06": (U, 256, 768, lambda: vehicle(256, 768, "trailer")),
    "BUS_01": (U, 256, 767, lambda: vehicle(256, 767, "bus")), "Mano": (U, 302, 458, hand), "WatchAdIcon": (U, 358, 397, clap),
    "Bolt": (U, 149, 144, bolt_add), "B2_BlockStyle": (U, 190, 190, bevel),
    "DirectionArrow": (U, 170, 105, lambda: poly([(0, 22), (24, 0), (85, 54), (146, 0), (170, 22), (85, 105)], "#FFFFFF")),
}

for name in sys.argv[1:] or ITEMS:
    folder, w, h, draw = ITEMS[name]
    svg = ROOT / "reskin/svg" / (name + ".svg")
    svg.write_text('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d">%s</svg>\n' % (w, h, w, h, draw()), encoding="utf-8")
    subprocess.run([sys.executable, str(RENDER), str(svg), str(ROOT / (folder + name + ".png")), str(w), str(h)], check=True)
    print(name)
