"""Mock-ups only (not used by the app): 3D-style posters for games 2-10, plus first10-compare.png.
A tiny perspective renderer: extruded shapes with lit sides, soft shadows and glows, written as SVG."""
import io, math, subprocess, sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from fontTools.ttLib import TTFont
from fontTools.pens.recordingPen import RecordingPen
from fontTools.varLib.instancer import instantiateVariableFont

HERE = Path(__file__).parent
ROOT = HERE.parent.parent
INK = "C:/Program Files/Inkscape/bin/inkscape.exe"
VW, VH = 300, 385  # drawing units; the PNG has the app file's pixel size

GOLD, PINK, SKY, MINT, VIOLET, WHITE, LILAC, INDIGO = "#FFBE2E", "#F4507F", "#39A0F5", "#2DCB84", "#9C66F2", "#F6F2FF", "#C9B8F0", "#3B2470"


def mix(a, b, t):
    pa, pb = [int(a[i:i + 2], 16) for i in (1, 3, 5)], [int(b[i:i + 2], 16) for i in (1, 3, 5)]
    return "#%02X%02X%02X" % tuple(round(x + (y - x) * t) for x, y in zip(pa, pb))


def light(c, t):
    return mix(c, "#FFFFFF", t)


def dark(c, t):
    return mix(c, "#12062A", t)


class Scene:
    def __init__(self, bg_in, bg_out, glow, cx=150, cy=260, yaw=0, elev=55, scale=1.0, focal=900):
        self.defs, self.body, self.n = [], [], 0
        self.cx, self.cy, self.scale, self.focal = cx, cy, scale, focal
        self.yaw, self.elev = math.radians(yaw), math.radians(elev)
        bg = self.radial([(0, bg_in, 1), (1, bg_out, 1)], .5, .55, .8)
        self.body.append('<path d="M22 0H278L300 22V363L278 385H22L0 363V22Z" fill="%s"/>' % bg)
        self.glow(150, 250, 170, 150, glow, .55)

    # ---- paint ----
    def _id(self):
        self.n += 1
        return "g%d" % self.n

    def radial(self, stops, cx=.5, cy=.5, r=.5):
        i = self._id()
        self.defs.append('<radialGradient id="%s" cx="%s" cy="%s" r="%s">%s</radialGradient>' % (
            i, cx, cy, r, "".join('<stop offset="%s" stop-color="%s" stop-opacity="%s"/>' % s for s in stops)))
        return "url(#%s)" % i

    def linear(self, a, b, x1=0, y1=0, x2=0, y2=1, oa=1, ob=1):
        i = self._id()
        self.defs.append('<linearGradient id="%s" x1="%s" y1="%s" x2="%s" y2="%s"><stop offset="0" stop-color="%s" stop-opacity="%s"/><stop offset="1" stop-color="%s" stop-opacity="%s"/></linearGradient>' % (i, x1, y1, x2, y2, a, oa, b, ob))
        return "url(#%s)" % i

    def glow(self, x, y, rx, ry, colour, strength=.8):
        f = self.radial([(0, colour, strength), (.55, colour, strength * .4), (1, colour, 0)])
        self.body.append('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="%s"/>' % (x, y, rx, ry, f))

    def shadow(self, x, y, z, rx, ry, strength=.55):
        px, py, k = self.p(x, y, z)
        f = self.radial([(0, "#000000", strength), (.6, "#000000", strength * .55), (1, "#000000", 0)])
        self.body.append('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="%s"/>' % (px, py, rx * k, ry * k * math.sin(self.elev), f))

    # ---- projection: x right, y away from the viewer, z up ----
    def turn(self, x, y):
        c, s = math.cos(self.yaw), math.sin(self.yaw)
        return x * c - y * s, x * s + y * c

    def p(self, x, y, z=0):
        x, y = self.turn(x, y)
        e = self.elev
        depth = y * math.cos(e) - z * math.sin(e)
        k = self.focal / (self.focal + depth) * self.scale
        return self.cx + x * k, self.cy - (y * math.sin(e) + z * math.cos(e)) * k, k

    def pts(self, points):
        return " ".join("%.2f,%.2f" % self.p(*q)[:2] for q in points)

    def poly(self, points, fill, extra=""):
        self.body.append('<polygon points="%s" fill="%s" %s/>' % (self.pts(points), fill, extra))

    def line(self, points, colour, width, extra=""):
        self.body.append('<polyline points="%s" fill="none" stroke="%s" stroke-width="%s" stroke-linecap="round" stroke-linejoin="round" %s/>' % (self.pts(points), colour, width, extra))

    def prism(self, foot, z0, z1, colour, top=None, bevel=True):
        """Extrude a counter-clockwise footprint from z0 to z1."""
        n = len(foot)
        faces = []
        for i in range(n):
            (ax, ay), (bx, by) = foot[i], foot[(i + 1) % n]
            q = [(ax, ay, z0), (bx, by, z0), (bx, by, z1), (ax, ay, z1)]
            s = [self.p(*v)[:2] for v in q]
            area = sum(s[j][0] * s[(j + 1) % 4][1] - s[(j + 1) % 4][0] * s[j][1] for j in range(4))
            if area >= 0:
                continue
            nx, ny = self.turn(by - ay, ax - bx)
            length = math.hypot(nx, ny) or 1
            lit = max(0, (-.75 * nx - .66 * ny) / length)
            faces.append((self.turn((ax + bx) / 2, (ay + by) / 2)[1], q, mix(dark(colour, .55), colour, .25 + .7 * lit)))
        for _, q, shade in sorted(faces, key=lambda f: -f[0]):
            self.poly(q, shade, 'stroke="%s" stroke-width=".6" stroke-linejoin="round"' % shade)
        face = top or self.linear(light(colour, .38), colour, 0, 0, 1, 1)
        self.poly([(x, y, z1) for x, y in foot], face,
                  'stroke="%s" stroke-width="%s" stroke-linejoin="round"' % (light(colour, .55), 1.1 if bevel else 0))

    def box(self, x, y, w, d, z0, z1, colour, c=5, **kw):
        self.prism(chamfered(x, y, w, d, c), z0, z1, colour, **kw)

    def disc(self, x, y, r, z0, z1, colour, **kw):
        self.prism([(x + r * math.cos(i * math.pi / 18), y + r * math.sin(i * math.pi / 18)) for i in range(36)], z0, z1, colour, **kw)

    def sphere(self, x, y, z, r, colour, shine=True):
        px, py, k = self.p(x, y, z)
        r *= k
        f = self.radial([(0, light(colour, .75), 1), (.35, light(colour, .12), 1), (.8, colour, 1), (1, dark(colour, .5), 1)], .38, .32, .72)
        self.body.append('<circle cx="%.1f" cy="%.1f" r="%.1f" fill="%s"/>' % (px, py, r, f))
        if shine:
            self.body.append('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#FFFFFF" opacity=".75" transform="rotate(-30 %.1f %.1f)"/>' % (px - r * .34, py - r * .46, r * .26, r * .15, px - r * .34, py - r * .46))

    def number(self, text, x, y, z, size, colour, plane="top", shadow=None):
        """Bitter ExtraBold outlines laid on a horizontal (top) or upright (front) plane."""
        font = bitter()
        glyphs, cmap = font.getGlyphSet(), font.getBestCmap()
        names = [cmap[ord(ch)] for ch in text]
        k = size / font["head"].unitsPerEm
        cap = font["OS/2"].sCapHeight
        pen_x = -sum(glyphs[n].width for n in names) / 2
        d = ""
        for n in names:
            pen = RecordingPen()
            glyphs[n].draw(pen)
            last = (0, 0)
            for op, args in pen.value:
                if op in ("moveTo", "lineTo"):
                    chain = [args[0]]
                elif op == "curveTo":
                    chain = [bez(last, args, t / 8) for t in range(1, 9)]
                elif op == "qCurveTo":
                    chain, start = [], last
                    for i in range(len(args) - 1):
                        end = args[i + 1] if i == len(args) - 2 else ((args[i][0] + args[i + 1][0]) / 2, (args[i][1] + args[i + 1][1]) / 2)
                        chain += [bez(start, (args[i], end), t / 6) for t in range(1, 7)]
                        start = end
                else:
                    d += "Z"
                    continue
                for j, (gx, gy) in enumerate(chain):
                    u, v = (gx + pen_x) * k, (gy - cap / 2) * k
                    sx, sy, _ = self.p(x + u, y + v, z) if plane == "top" else self.p(x + u, y, z + v)
                    d += "%s%.2f %.2f " % ("M" if op == "moveTo" else "L", sx, sy)
                last = chain[-1]
            pen_x += glyphs[n].width
        if shadow:
            self.body.append('<path d="%s" fill="%s" transform="translate(0 2.4)"/>' % (d, shadow))
        self.body.append('<path d="%s" fill="%s"/>' % (d, colour))

    def spark(self, x, y, s, colour="#FFF2B8"):
        self.glow(x, y, s * 1.6, s * 1.6, colour, .45)
        self.body.append('<path d="M{0} {1}Q{2} {3} {4} {3}Q{2} {3} {2} {5}Q{2} {3} {6} {3}Q{2} {3} {0} {1}Z" fill="{7}"/>'.format(
            x, y - s, x, y, x + s, y + s, x - s, colour))

    def trail(self, a, b, wa, wb, colour, strength=.85):
        """Tapered motion streak between two screen points, fading towards a."""
        (ax, ay), (bx, by) = a, b
        nx, ny = ay - by, bx - ax
        length = math.hypot(nx, ny)
        nx, ny = nx / length, ny / length
        i = self._id()
        self.defs.append('<linearGradient id="%s" gradientUnits="userSpaceOnUse" x1="%.1f" y1="%.1f" x2="%.1f" y2="%.1f"><stop offset="0" stop-color="%s" stop-opacity="0"/><stop offset="1" stop-color="%s" stop-opacity="%s"/></linearGradient>' % (i, ax, ay, bx, by, colour, colour, strength))
        self.body.append('<polygon points="%.1f,%.1f %.1f,%.1f %.1f,%.1f %.1f,%.1f" fill="url(#%s)"/>' % (
            ax + nx * wa, ay + ny * wa, bx + nx * wb, by + ny * wb, bx - nx * wb, by - ny * wb, ax - nx * wa, ay - ny * wa, i))

    def render(self, size, name):
        svg = HERE / (name + ".svg")
        svg.write_text('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d" preserveAspectRatio="none"><defs>%s</defs>%s</svg>'
                       % (size[0], size[1], VW, VH, "".join(self.defs), "".join(self.body)), encoding="utf-8")
        subprocess.run([INK, str(svg), "-w", str(size[0]), "-h", str(size[1]), "-o", str(HERE / (name + ".png"))], check=True, capture_output=True)


def bez(p0, args, t):
    pts = [p0] + list(args)
    while len(pts) > 1:
        pts = [(a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t) for a, b in zip(pts, pts[1:])]
    return pts[0]


_font = None


def bitter():
    global _font
    if _font is None:
        _font = instantiateVariableFont(TTFont(ROOT / "reskin/fonts/Bitter.ttf"), {"wght": 800})
    return _font


def chamfered(x, y, w, d, c):
    return [(x + c, y), (x + w - c, y), (x + w, y + c), (x + w, y + d - c), (x + w - c, y + d), (x + c, y + d), (x, y + d - c), (x, y + c)]


def arrow(x, y, s, turn):
    """Chunky arrow footprint centred at x, y, pointing at `turn` degrees."""
    shape = [(-.5, -.18), (.04, -.18), (.04, -.45), (.52, 0), (.04, .45), (.04, .18), (-.5, .18)]
    c, n = math.cos(math.radians(turn)), math.sin(math.radians(turn))
    return [(x + s * (u * c - v * n), y + s * (u * n + v * c)) for u, v in shape]


# ---- the posters ---------------------------------------------------------------------------------
def pet(s, x, y, z, r, kind):
    fur, ear = ("#FFF1DC", "#F2A23C") if kind == "cat" else ("#D69A66", "#80482A")
    px, py, k = s.p(x, y, z)
    q = r * k
    if kind == "cat":
        for side in (-1, 1):
            s.body.append('<path d="M%.1f %.1fL%.1f %.1fL%.1f %.1fZ" fill="%s" stroke="%s" stroke-width="4" stroke-linejoin="round"/>' % (
                px + side * q * .95, py - q * .2, px + side * q * .82, py - q * 1.28, px + side * q * .15, py - q * .8, ear, ear))
    s.sphere(x, y, z, r, fur)
    if kind == "dog":
        for side in (-1, 1):
            f = s.linear(light(ear, .2), dark(ear, .25))
            s.body.append('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="%s" transform="rotate(%d %.1f %.1f)"/>' % (
                px + side * q * .92, py - q * .12, q * .3, q * .68, f, -side * 22, px + side * q * .92, py - q * .12))
    for side in (-1, 1):
        s.body.append('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#25123F"/><circle cx="%.1f" cy="%.1f" r="%.1f" fill="#fff"/>' % (
            px + side * q * .38, py - q * .04, q * .14, q * .19, px + side * q * .38 - q * .04, py - q * .11, q * .055))
    s.body.append('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#FFF8EE" opacity=".9"/>' % (px, py + q * .4, q * .38, q * .27))
    s.body.append('<path d="M%.1f %.1fh%.1fl%.1f %.1fz" fill="#25123F"/>' % (px - q * .13, py + q * .28, q * .26, -q * .13, q * .13))
    s.body.append('<path d="M%.1f %.1fq%.1f %.1f %.1f 0q%.1f %.1f %.1f 0" stroke="#25123F" stroke-width="%.1f" fill="none" stroke-linecap="round"/>' % (
        px - q * .22, py + q * .5, q * .11, q * .14, q * .22, q * .11, q * .14, q * .22, q * .045))


def petdoku():
    s = Scene("#8B55D6", "#2A1250", "#E6B8FF", cy=258, yaw=-27, elev=50, scale=.97)
    cols = {"a": VIOLET, "b": PINK, "c": SKY, "d": GOLD}
    grid = ["aabb", "accb", "dccb", "dddb"]  # row 0 is the far row
    s.shadow(0, 0, -40, 170, 130, .6)
    s.box(-110, -110, 220, 220, -26, -4, "#6A46B8", c=14)
    cells = [(c, r) for r in range(4) for c in range(4)]
    for c, r in sorted(cells, key=lambda cr: -s.turn((cr[0] - 1.5) * 52, (1.5 - cr[1]) * 52)[1]):
        x, y = -104 + c * 52, 52 - r * 52
        s.box(x + 2, y + 2, 48, 48, -4, 8, cols[grid[r][c]], c=7)
        if (c, r) in ((1, 0), (0, 2), (3, 1), (2, 3)):
            for a, b in ((14, 38), (38, 14)):
                s.line([(x + 15, y + a, 9), (x + 37, y + b, 9)], "#FFFFFF", 5.5, 'opacity=".92"')
    s.shadow(-26, -26, 9, 36, 36)
    pet(s, -26, -26, 36, 31, "dog")
    # the cat leaps onto its square
    s.shadow(52, 26, 9, 28, 28, .45)
    gx, gy, _ = s.p(52, 26, 9)
    s.glow(gx, gy, 42, 26, "#FFF0A0", .9)
    cx, cy, _ = s.p(52, 26, 80)
    s.trail((cx - 62, cy - 14), (cx - 8, cy + 2), 2, 24, "#FFF0A0", .7)
    pet(s, 52, 26, 80, 30, "cat")
    for x, y, r in ((262, 150, 11), (236, 128, 6), (36, 168, 7), (270, 300, 5)):
        s.spark(x, y, r)
    return s


def pointers():
    s = Scene("#1E97A6", "#08263C", "#7CF2EA", cx=144, cy=264, yaw=18, elev=52, scale=1.0)
    s.shadow(0, 0, -30, 170, 125, .55)
    s.box(-112, -105, 224, 210, -22, 0, "#136A7C", c=22)
    arrows = [(-70, 62, 0, WHITE), (6, 68, 270, LILAC), (72, 58, 90, WHITE), (-72, -4, 90, LILAC), (0, 2, 180, WHITE),
              (-66, -66, 180, WHITE), (10, -62, 90, LILAC), (74, -62, 270, WHITE)]
    for x, y, turn, colour in sorted(arrows, key=lambda a: -s.turn(a[0], a[1])[1]):
        s.shadow(x + 6, y - 8, 1, 34, 30, .4)
        s.prism(arrow(x, y, 62, turn), 0, 20, colour)
    # one arrow flies off the board
    tail, head = s.p(20, -2, 30)[:2], s.p(104, -2, 72)[:2]
    s.trail(tail, head, 3, 22, "#FFE27A")
    s.shadow(100, 0, 1, 40, 24, .35)
    s.glow(head[0], head[1], 60, 46, "#FFD34D", .75)
    s.prism(arrow(100, -2, 84, 0), 62, 90, GOLD)
    for x, y, r in ((268, 168, 12), (244, 142, 6), (206, 158, 7), (34, 150, 8)):
        s.spark(x, y, r)
    return s


def maze():
    s = Scene("#C02E6C", "#2B0A30", "#FF8FC0", cy=262, yaw=30, elev=58, scale=1.02)
    rows = ["#######", "#PPPPP#", "#P###P#", "#P#PPP#", "#P#P#.#", "#PPP#.#", "#######"]
    s.shadow(0, 0, -34, 175, 135, .6)
    s.box(-112, -112, 224, 224, -26, 0, "#54236A", c=10)
    size = 32
    cells = [(c, r) for r in range(7) for c in range(7)]
    pos = lambda c, r: (-112 + c * size, 80 - r * size)
    for c, r in cells:
        x, y = pos(c, r)
        if rows[r][c] != "#":
            painted = rows[r][c] == "P"
            s.poly([(x + .5, y + .5, 0), (x + 31.5, y + .5, 0), (x + 31.5, y + 31.5, 0), (x + .5, y + 31.5, 0)], GOLD if painted else "#E9D6F7")
    for c, r in sorted(cells, key=lambda cr: -s.turn(*[v + 16 for v in pos(*cr)])[1]):
        x, y = pos(c, r)
        if rows[r][c] == "#":
            s.box(x, y, size, size, 0, 15, "#8E5CC4", c=4)
        elif (c, r) == (3, 4):
            s.shadow(x + 20, y + 10, 1, 24, 22, .55)
            tx, ty, _ = s.p(x + 16, y + 92, 12)
            bx, by, _ = s.p(x + 16, y + 16, 18)
            s.trail((tx, ty), (bx, by), 3, 22, "#FFF6CF", .95)
            s.glow(bx, by, 44, 40, "#FFF3C4", .6)
            s.sphere(x + 16, y + 16, 24, 27, "#F0467C")
    for dx, dy, r in ((-34, 6, 5), (4, 26, 3.5), (-30, -34, 4), (26, -6, 3)):
        s.sphere(dx, dy, 34, r, GOLD, False)
    for x, y, r in ((252, 150, 11), (42, 156, 7), (270, 196, 5)):
        s.spark(x, y, r)
    return s


def shikaku():
    s = Scene("#B79BF0", "#4A2C86", "#FFFFFF", cy=274, yaw=-14, elev=50, scale=1.02)
    u = 50
    s.shadow(0, 0, -34, 170, 120, .5)
    s.box(-110, -110, 220, 220, -24, 0, "#3B2370", c=16)
    # x, y (cells), width, depth, height, colour: areas fill the 4 x 4 board exactly
    rects = [(0, 2, 2, 2, 26, VIOLET), (2, 3, 2, 1, 14, GOLD), (2, 0, 2, 3, 20, SKY), (0, 0, 1, 2, 34, PINK), (1, 0, 1, 2, 14, MINT)]
    order = sorted(rects, key=lambda a: -s.turn(-100 + (a[0] + a[2] / 2) * u, -100 + (a[1] + a[3] / 2) * u)[1])
    for cx, cy, w, d, h, colour in order:
        x, y = -100 + cx * u, -100 + cy * u
        lift = 66 if colour == GOLD else 0
        if lift:
            s.box(x + 3, y + 3, w * u - 6, d * u - 6, 0, 2, "#FFE59A", c=9)
            px, py, _ = s.p(x + w * u / 2, y + d * u / 2, 6)
            s.glow(px, py, 70, 34, "#FFF0A0", .85)
            for off in (-30, 0, 30):
                s.line([(x + w * u / 2 + off, y + d * u / 2, lift + 62), (x + w * u / 2 + off, y + d * u / 2, lift + 36)], "#FFF6C9", 3.5, 'opacity=".8"')
        s.box(x + 3, y + 3, w * u - 6, d * u - 6, lift, lift + h, colour, c=9)
        s.number(str(w * d), x + w * u / 2, y + d * u / 2, lift + h + .5, 38, "#FFFFFF", shadow=dark(colour, .45))
    for x, y, r in ((262, 140, 11), (40, 158, 8), (276, 250, 5)):
        s.spark(x, y, r)
    return s


def cube(s, x, y, z, size, colour, label=None, ink="#FFFFFF"):
    s.box(x - size / 2, y - size / 2, size, size, z, z + size, colour, c=size * .13)
    if label:
        yaw = math.degrees(s.yaw)
        s.number(label, x, y, z + size + .5, size * .8, ink, shadow=dark(colour, .45))


def matching():
    s = Scene("#2E7FD8", "#0B1F4E", "#8FD4FF", cy=280, yaw=-22, elev=38, scale=1.02)
    for x, y, z, size, label in ((-104, 50, 82, 36, "5"), (4, 80, -30, 44, "9"), (98, 40, 112, 32, "1")):
        cube(s, x, y, z, size, "#5B8EE0", label)
    s.shadow(-50, -40, -34, 70, 50, .5)
    s.shadow(66, -30, -34, 70, 50, .5)
    a, b = s.p(-60, -20, 50)[:2], s.p(58, -20, 70)[:2]
    s.trail((8, 345), a, 4, 40, "#BFE6FF", .6)
    s.trail((298, 300), b, 4, 40, "#FFE27A", .6)
    mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 - 6)
    s.glow(mid[0], mid[1], 90, 80, "#FFF0A0", .95)
    for i in range(10):
        t = i * math.pi / 5 + .2
        s.body.append('<path d="M%.1f %.1fL%.1f %.1f" stroke="#FFF4B8" stroke-width="4" stroke-linecap="round"/>' % (
            mid[0] + 26 * math.cos(t), mid[1] + 26 * math.sin(t), mid[0] + (48 + 12 * (i % 2)) * math.cos(t), mid[1] + (48 + 12 * (i % 2)) * math.sin(t)))
    cube(s, -66, -24, 0, 80, WHITE, "3", "#1D56A8")
    cube(s, -34, -84, -34, 34, MINT, "4")
    cube(s, 60, -80, -30, 34, PINK, "6")
    cube(s, 68, -24, 34, 80, GOLD, "7")
    px, py = 150, 150
    s.body.append('<circle cx="%d" cy="%d" r="27" fill="%s" stroke="#FFF4B8" stroke-width="3"/>' % (px, py, s.radial([(0, "#FF8FB0", 1), (1, "#C22A5E", 1)], .4, .3, .75)))
    flat = Scene.__new__(Scene)  # screen-facing number
    flat.__dict__.update(s.__dict__)
    flat.cx, flat.cy, flat.yaw, flat.elev, flat.scale, flat.focal = px, py, 0, math.radians(90), 1, 10 ** 9
    flat.number("10", 0, 0, 0, 30, "#FFFFFF", shadow="#7A1038")
    for x, y, r in ((40, 140, 9), (258, 132, 11), (150, 296, 7)):
        s.spark(x, y, r)
    return s


def blocks():
    s = Scene("#4B2A86", "#0E0722", "#A77BFF", cy=336, yaw=-16, elev=26, scale=1.07)
    u = 44
    s.shadow(0, 0, -26, 180, 70, .6)
    s.box(-138, -30, 276, 60, -24, -4, "#3A2468", c=10)
    row = [PINK, PINK, SKY, None, MINT, MINT]
    for i, colour in enumerate(row):
        if colour:
            cube(s, -110 + i * u, 0, -2, 41, colour)
    for i, colour in ((0, VIOLET), (1, VIOLET), (5, GOLD)):
        cube(s, -110 + i * u, 0, 40, 41, colour)
    gap = s.p(-110 + 3 * u, 0, 18)[:2]
    s.glow(gap[0], gap[1], 120, 40, "#FFF6C0", .9)
    top = s.p(22, 0, 190)[:2]
    for off in (-34, 6, 40):
        s.trail((top[0] + off, 128), (top[0] + off, 190), 1, 7, "#FFE9A0", .8)
    for x, z in ((22, 74), (22, 116), (66, 116)):
        cube(s, x, 0, z, 41, GOLD)
    for x, y, z, colour, size in ((-108, -10, 128, SKY, 22), (-80, 0, 172, PINK, 13), (122, -10, 112, MINT, 18), (104, 0, 190, VIOLET, 12)):
        cube(s, x, y, z, size, colour)
    for x, y, r in ((64, 238, 12), (236, 246, 9), (206, 142, 8), (30, 186, 6), (150, 292, 7)):
        s.spark(x, y, r)
    return s


def car(s, x, y, length, width, colour, along_x=True, glow=False):
    w, d = (length, width) if along_x else (width, length)
    s.shadow(x + w / 2 + 4, y + d / 2 - 5, 1, w * .72, d * .8, .5)
    wheels = [(x + w * .18, y - 1), (x + w * .68, y - 1)] if along_x else [(x - 2, y + d * .14), (x - 2, y + d * .68)]
    for wx, wy in wheels:
        s.box(wx, wy, 12 if along_x else 8, 8 if along_x else 12, 0, 11, "#1B0F30", c=2)
    s.box(x + 1, y + 1, w - 2, d - 2, 6, 21, colour, c=9)
    if along_x:
        s.box(x + w * .24, y + 5, w * .46, d - 10, 21, 33, colour, c=7, top=light(colour, .45))
        s.box(x + w * .62, y + 7, w * .07, d - 14, 23, 33.5, "#2C1A52", c=1)
        s.box(x + w - 6, y + 6, 4, 7, 14, 21.5, "#FFF3B0", c=1)
        s.box(x + w - 6, y + d - 13, 4, 7, 14, 21.5, "#FFF3B0", c=1)
    else:
        s.box(x + 5, y + d * .3, w - 10, d * .46, 21, 33, colour, c=7, top=light(colour, .45))
        s.box(x + 7, y + d * .3, w - 14, d * .07, 23, 33.5, "#2C1A52", c=1)


def escape():
    s = Scene("#6A4AAE", "#1B0D38", "#C7A8FF", cy=266, yaw=-24, elev=53, scale=1.04)
    s.shadow(0, 0, -34, 175, 130, .6)
    s.box(-112, -112, 224, 224, -22, 0, "#33215E", c=14)
    for i in range(1, 5):
        s.line([(-106 + i * 42.4, -106, .5), (-106 + i * 42.4, 106, .5)], "#4C3480", 1.2)
        s.line([(-106, -106 + i * 42.4, .5), (106, -106 + i * 42.4, .5)], "#4C3480", 1.2)
    s.box(-118, 106, 236, 12, 0, 20, "#9A7DDC", c=4)
    s.box(106, 22, 12, 84, 0, 20, "#9A7DDC", c=4)
    car(s, -98, 60, 84, 38, SKY)
    car(s, 6, 20, 82, 38, MINT, along_x=False)
    car(s, 60, 58, 40, 40, "#E9E2FA", along_x=False)
    car(s, -100, -52, 88, 40, "#B992F4", along_x=False)
    s.box(-118, -118, 12, 236, 0, 20, "#9A7DDC", c=4)
    s.box(106, -118, 12, 92, 0, 20, "#9A7DDC", c=4)
    car(s, -46, -96, 94, 40, GOLD)
    a, b = s.p(-56, 0, 18)[:2], s.p(54, 0, 18)[:2]
    for dz in (-9, 4, 17):
        s.trail((a[0] - 14, a[1] + dz), (b[0], b[1] + dz - 6), .5, 5, "#FFD3DE", .8)
    s.glow(b[0] + 34, b[1], 62, 40, "#FF6B8B", .75)
    car(s, 44, -22, 92, 42, "#F7335B")
    s.box(-118, -118, 236, 12, 0, 20, "#9A7DDC", c=4)
    for x, y, r in ((272, 218, 10), (252, 150, 6), (38, 152, 8)):
        s.spark(x, y, r)
    return s


def ballrun():
    s = Scene("#34187A", "#05030F", "#7A4CFF", cy=340, yaw=0, elev=31, focal=420)
    s.glow(150, 168, 150, 46, "#FF5CA8", .7)
    for x, h in ((-170, 120), (-130, 70), (140, 90), (185, 140), (-215, 60), (225, 70)):
        s.box(x, 380, 34, 30, -120, h, "#2A1A6A", c=3)
        for z in range(-80, h, 22):
            s.line([(x + 3, 379, z), (x + 31, 379, z)], "#7A66FF", 1.6, 'opacity=".85"')

    def road(x, w, y0, y1):
        s.box(x, y0, w, y1 - y0, -18, 0, "#3A2596", c=2, bevel=False, top=s.linear("#241660", "#5B3FD0"))
        for i in range(1, 4):
            s.line([(x + w * i / 4, y0, .5), (x + w * i / 4, y1, .5)], "#8E7BFF", 1, 'opacity=".55"')
        y = y0 + 20
        while y < y1:
            s.line([(x, y, .5), (x + w, y, .5)], "#8E7BFF", 1, 'opacity=".55"')
            y += 34
        for edge in (x, x + w):
            s.line([(edge, y0, 1), (edge, y1, 1)], "#7FEBFF", 8, 'opacity=".28"')
            s.line([(edge, y0, 1), (edge, y1, 1)], "#BDF6FF", 2.4)

    road(-48, 96, 292, 600)
    road(-88, 150, -70, 238)
    s.box(22, 196, 40, 28, 0, 46, "#E0306E", c=4)
    s.box(-88, 96, 52, 30, 0, 52, "#E0306E", c=4)
    s.box(36, 40, 26, 26, 0, 30, "#E0306E", c=4)
    s.poly([(-20, 316, 1), (20, 316, 1), (0, 352, 1)], "#7FEBFF")
    s.shadow(-14, 10, 1, 46, 36, .6)
    a, b = s.p(26, -70, 8)[:2], s.p(-14, 10, 50)[:2]
    s.trail((a[0] + 8, a[1]), b, 6, 30, "#FFB520", .85)
    s.glow(b[0], b[1], 66, 62, "#FFC23D", .6)
    s.sphere(-14, 10, 50, 36, "#FFB018")
    for x, y, r in ((66, 312, 7), (92, 330, 4), (48, 340, 3.5), (236, 168, 8), (46, 142, 6)):
        s.spark(x, y, r)
    return s


def die(s, x, y, z, size, top, front):
    s.box(x, y, size, size, z, z + size, "#EEE8FC", c=size * .16)
    spots = {1: [(.5, .5)], 3: [(.25, .25), (.5, .5), (.75, .75)], 5: [(.25, .25), (.75, .25), (.5, .5), (.25, .75), (.75, .75)],
             4: [(.28, .28), (.72, .28), (.28, .72), (.72, .72)], 6: [(.28, .22), (.72, .22), (.28, .5), (.72, .5), (.28, .78), (.72, .78)]}
    ring = [(size * .085 * math.cos(i * math.pi / 8), size * .085 * math.sin(i * math.pi / 8)) for i in range(16)]
    for u, v in spots[top]:
        s.poly([(x + u * size + a, y + v * size + b, z + size + .6) for a, b in ring], "#3A1C6E")
    for u, v in spots[front]:
        s.poly([(x + u * size + a, y - .6, z + v * size + b) for a, b in ring], "#4C2A86")


def backgammon():
    s = Scene("#9C3E92", "#230A36", "#FFB0E0", cy=284, yaw=-12, elev=50, scale=1.07)
    s.shadow(0, 0, -36, 185, 130, .6)
    s.box(-130, -100, 260, 200, -24, 0, "#6B2A58", c=14)
    s.box(-117, -88, 234, 176, 0, 3, "#E7D6F6", c=6, bevel=False, top=s.linear("#CBB4E8", "#F4EAFF"))
    for i in range(12):
        x = -114 + i * 19 + (6 if i >= 6 else 0)
        c1, c2 = ("#8F63C8", "#F08A6C") if i % 2 == 0 else ("#F08A6C", "#8F63C8")
        s.poly([(x, 87, 3.5), (x + 18, 87, 3.5), (x + 9, 12, 3.5)], c1)
        s.poly([(x, -87, 3.5), (x + 18, -87, 3.5), (x + 9, -12, 3.5)], c2)
    s.box(-4, -92, 8, 184, 3, 12, "#6B2A58", c=2)

    def checker(x, y, z, colour):
        s.disc(x, y, 13, z, z + 8, colour)
        s.disc(x, y, 7.5, z + 8, z + 9.4, light(colour, .18), bevel=True)

    for x, y, n, colour in ((-105, 74, 3, "#FF6A55"), (-48, 74, 2, "#1FB3D1"), (92, 74, 4, "#1FB3D1"), (53, 74, 1, "#FF6A55"),
                            (-86, -72, 2, "#1FB3D1"), (-105, -72, 4, "#1FB3D1"), (34, -72, 3, "#FF6A55"), (92, -72, 2, "#FF6A55")):
        s.shadow(x + 4, y - 4, 4, 18, 16, .45)
        for k in range(n):
            checker(x, y - (0 if y < 0 else k * 3), 3 + k * 8, colour)
    s.shadow(-40, -4, 4, 38, 30, .45)
    s.shadow(52, 10, 4, 32, 26, .4)
    a, b = s.p(-96, -10, 140)[:2], s.p(-34, -8, 78)[:2]
    s.trail((a[0] - 20, a[1] - 6), b, 2, 24, "#FFE6A8", .65)
    s.glow(b[0], b[1], 64, 58, "#FFD98A", .55)
    die(s, -62, -26, 52, 52, 5, 3)
    a, b = s.p(122, 4, 150)[:2], s.p(62, 10, 100)[:2]
    s.trail((a[0] + 14, a[1] - 10), b, 2, 20, "#FFE6A8", .6)
    die(s, 30, -6, 80, 44, 6, 4)
    for x, y, r in ((150, 146, 11), (262, 232, 7), (30, 222, 6), (236, 140, 6)):
        s.spark(x, y, r)
    return s


GAMES = [("118_RINGSORT", "Nuts and Bolts", None), ("154_QUEENS", "Petdoku", petdoku), ("141_ARROWS", "Pointers", pointers),
         ("125_AMAZE", "Maze Paint", maze), ("158_SHIKAKU", "Shikaku", shikaku), ("152_MATCHINGNUMBERS", "Matching Numbers", matching),
         ("116_BLOCKBLAST", "Color Blocks", blocks), ("110_UNBLOCKME", "Escape", escape), ("132_SLOPE", "Ball Run", ballrun),
         ("87_BACKGAMMON", "Backgammon", backgammon)]
POSTERS = "Assets/Resources/ReferencePosters/"
ORIGINAL_REV = "26c5d9f"    # the untouched project: every BEFORE image comes from here


def original_poster(gid):
    """The poster as it was before the reskin. Never read it from the working tree: "apply" overwrites that."""
    data = subprocess.run(["git", "-C", str(ROOT), "show", ORIGINAL_REV + ":" + POSTERS + gid + ".png"], capture_output=True, check=True).stdout
    return Image.open(io.BytesIO(data)).convert("RGBA")


def main():
    for gid, _, draw in GAMES:
        if draw and (len(sys.argv) < 2 or gid in sys.argv[1:]):
            draw().render(Image.open(ROOT / (POSTERS + gid + ".png")).size, gid)
            print("rendered", gid)
    # comparison sheet: five games across, two rows, original above the new proposal
    w, h = 312, 400
    sheet = Image.new("RGB", (5 * (w + 20) + 20, 2 * (2 * h + 84)), "#222222")
    pen = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype("arial.ttf", 18)
    except OSError:
        font = ImageFont.load_default()
    for i, (gid, title, draw) in enumerate(GAMES):
        original = subprocess.run(["git", "-C", str(ROOT), "show", "9be5890:" + POSTERS + gid + ".png"], capture_output=True, check=True).stdout
        new = HERE / ((gid if draw else "nuts-poster") + ".png")
        x, y = 20 + (i % 5) * (w + 20), (i // 5) * (2 * h + 84)
        for k, (label, im) in enumerate((("ORIGINAL", Image.open(io.BytesIO(original))), ("NEW PROPOSAL", Image.open(new)))):
            top = y + k * (h + 34)
            pen.text((x, top + 8), "%s - %s" % (title, label), fill="white", font=font)
            im = im.convert("RGBA").resize((w, h))
            sheet.paste(im, (x, top + 32), im)
    sheet.save(HERE / "first10-compare.png")


if __name__ == "__main__":
    main()
