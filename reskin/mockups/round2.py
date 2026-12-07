"""Mock-ups only: second round. Rich 2D posters for four games, reworked 3D for four, and first10-new.png."""
import math, subprocess
from PIL import Image, ImageDraw, ImageFont
import first9 as f

HERE = f.HERE


class Flat(f.Scene):
    """Front view: drawing units are screen units."""

    def __init__(self, bg_in, bg_out, glow):
        super().__init__(bg_in, bg_out, glow)

    def add(self, s):
        self.body.append(s)

    def rays(self, x, y, r0, r1, n, colour, opacity):
        for i in range(n):
            a = i * 2 * math.pi / n
            self.add('<path d="M%.1f %.1fL%.1f %.1fL%.1f %.1fZ" fill="%s" opacity="%s"/>' % (
                x + r0 * math.cos(a), y + r0 * math.sin(a), x + r1 * math.cos(a - .09), y + r1 * math.sin(a - .09),
                x + r1 * math.cos(a + .09), y + r1 * math.sin(a + .09), colour, opacity))

    def soft(self, x, y, w, h, c, spread=7, strength=.32):
        for i in range(spread, 0, -1):
            self.add(path(x - i, y - i + 6, w + 2 * i, h + 2 * i, c + i, "#0A0320", 'opacity="%.3f"' % (strength / spread * 1.6)))

    def tile(self, x, y, w, h, colour, c=10, depth=7, shadow=True):
        """Bevelled front-facing tile: shadow, lip, gradient face, inner highlight and gloss."""
        if shadow:
            self.soft(x, y, w, h + depth, c)
        self.add(path(x, y + depth, w, h, c, f.dark(colour, .42)))
        self.add(path(x, y, w, h, c, self.linear(f.light(colour, .5), f.dark(colour, .1))))
        self.add(path(x + 3.5, y + 3.5, w - 7, h - 7, c - 2, self.linear(f.light(colour, .14), colour)))
        self.add(path(x + 6, y + 5.5, w - 12, h * .3, c - 3, "#FFFFFF", 'opacity=".2"'))

    def text(self, label, x, y, size, colour, shadow=None):
        old = (self.cx, self.cy, self.yaw, self.elev, self.scale, self.focal)
        self.cx, self.cy, self.yaw, self.elev, self.scale, self.focal = x, y, 0, math.radians(90), 1, 10 ** 9
        self.number(label, 0, 0, 0, size, colour, shadow=shadow)
        self.cx, self.cy, self.yaw, self.elev, self.scale, self.focal = old


def path(x, y, w, h, c, fill, extra=""):
    """Rounded-chamfer rectangle."""
    return ('<path d="M%.1f %.1fH%.1fL%.1f %.1fV%.1fL%.1f %.1fH%.1fL%.1f %.1fV%.1fZ" fill="%s" stroke="%s" stroke-width="3" stroke-linejoin="round" %s/>'
            % (x + c, y, x + w - c, x + w, y + c, y + h - c, x + w - c, y + h, x + c, x, y + h - c, y + c, fill, fill, extra))


def face(s, x, y, r, kind):
    fur, ear, inner = ("#FFE9C9", "#F59B2C", "#FF9DB8") if kind == "cat" else ("#D99B63", "#86492A", "#C9825A")
    if kind == "cat":
        for side in (-1, 1):
            s.add('<path d="M%.1f %.1fL%.1f %.1fL%.1f %.1fZ" fill="%s" stroke="%s" stroke-width="8" stroke-linejoin="round"/>' % (
                x + side * r * .95, y - r * .15, x + side * r * .86, y - r * 1.22, x + side * r * .12, y - r * .8, ear, ear))
            s.add('<path d="M%.1f %.1fL%.1f %.1fL%.1f %.1fZ" fill="%s"/>' % (
                x + side * r * .76, y - r * .5, x + side * r * .76, y - r * .98, x + side * r * .36, y - r * .74, inner))
    head = s.radial([(0, f.light(fur, .55), 1), (.6, fur, 1), (1, f.dark(fur, .22), 1)], .4, .32, .72)
    s.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="%s"/>' % (x, y, r * 1.06, r * .94, head))
    if kind == "cat":
        s.add('<path d="M%.1f %.1fQ%.1f %.1f %.1f %.1fQ%.1f %.1f %.1f %.1fQ%.1f %.1f %.1f %.1fZ" fill="%s"/>' % (
            x - r * .3, y - r * .9, x, y - r * .32, x + r * .06, y - r * .93, x + r * .16, y - r * .55, x + r * .34, y - r * .88, x, y - r * 1.02, x - r * .3, y - r * .9, ear))
    else:
        for side in (-1, 1):
            s.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="%s" transform="rotate(%d %.1f %.1f)"/>' % (
                x + side * r * .96, y + r * .04, r * .33, r * .72, s.linear(f.light(ear, .22), f.dark(ear, .2)), -side * 20, x + side * r * .96, y + r * .04))
    for side in (-1, 1):
        ex, ey = x + side * r * .4, y - r * .08
        s.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#fff"/><ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#2A1248"/>' % (
            ex, ey, r * .23, r * .27, ex, ey + r * .02, r * .17, r * .21))
        s.add('<circle cx="%.1f" cy="%.1f" r="%.1f" fill="#fff"/><circle cx="%.1f" cy="%.1f" r="%.1f" fill="#fff"/>' % (
            ex - r * .06, ey - r * .08, r * .075, ex + r * .07, ey + r * .09, r * .038))
        s.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#FF7FA6" opacity=".45"/>' % (x + side * r * .66, y + r * .3, r * .18, r * .11))
    s.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#FFF8EE"/>' % (x, y + r * .4, r * .42, r * .3))
    s.add('<path d="M%.1f %.1fh%.1fl%.1f %.1fz" fill="#2A1248" stroke="#2A1248" stroke-width="3" stroke-linejoin="round"/>' % (x - r * .11, y + r * .27, r * .22, -r * .11, r * .11))
    s.add('<path d="M%.1f %.1fq%.1f %.1f %.1f 0q%.1f %.1f %.1f 0" stroke="#2A1248" stroke-width="%.1f" fill="none" stroke-linecap="round"/>' % (
        x - r * .22, y + r * .46, r * .11, r * .17, r * .22, r * .11, r * .17, r * .22, r * .05))


def petdoku():
    s = Flat("#8E58DC", "#2A1250", "#EBC4FF")
    s.rays(150, 250, 40, 175, 14, "#FFFFFF", .07)
    s.soft(26, 142, 248, 228, 18, 10, .45)
    s.add(path(26, 142, 248, 228, 18, s.linear("#6B47B4", "#3C2178")))
    colours = {"a": "#A774F5", "b": "#F8618F", "c": "#45AEF7", "d": "#FFC53D"}
    for r, row in enumerate(("aabb", "accb", "dccb", "dddb")):
        for c, k in enumerate(row):
            x, y = 35 + c * 59, 151 + r * 53
            s.tile(x, y, 53, 42, colours[k], 8, 6, False)
            if (c, r) in ((0, 0), (3, 0), (0, 2), (3, 2), (1, 3)):
                for a, b in ((12, 30), (30, 12)):
                    s.add('<path d="M%d %dL%d %d" stroke="#fff" stroke-width="7" stroke-linecap="round" opacity=".92"/>' % (x + 17, y + a, x + 36, y + b))
    s.glow(100, 276, 76, 70, "#FFF3B0", .85)
    face(s, 100, 266, 42, "dog")
    # the cat drops into place
    s.glow(204, 214, 80, 76, "#FFF3B0", .95)
    for dx in (-30, 0, 30):
        s.trail((204 + dx, 118), (204 + dx, 168), 1, 6, "#FFF6C9", .85)
    face(s, 204, 214, 48, "cat")
    for x, y, r in ((266, 150, 11), (40, 134, 9), (150, 206, 7), (268, 300, 6)):
        s.spark(x, y, r)
    return s


def arrow_path(x, y, size, turn, fill, extra=""):
    p = f.arrow(0, 0, size, turn)
    return '<polygon points="%s" fill="%s" stroke="%s" stroke-width="5" stroke-linejoin="round" %s/>' % (
        " ".join("%.1f,%.1f" % (x + a, y - b) for a, b in p), fill, fill, extra)


def pointers():
    s = Flat("#1FA3B0", "#07243C", "#8DF8EC")
    s.rays(206, 170, 20, 150, 12, "#FFF3B0", .09)
    spots = [(26, 140, 180, "#F4F0FF"), (110, 140, 90, "#5BD6E4"), (26, 214, 270, "#5BD6E4"), (110, 214, 180, "#F4F0FF"), (194, 214, 0, "#B79CF6"),
             (26, 288, 0, "#B79CF6"), (110, 288, 270, "#F4F0FF"), (194, 288, 90, "#5BD6E4")]
    for x, y, turn, colour in spots:
        s.tile(x, y, 76, 62, colour, 14, 9)
        s.add(arrow_path(x + 38, y + 32.5, 45, turn, f.dark(colour, .62), 'opacity=".95"'))
        s.add(arrow_path(x + 38, y + 30, 45, turn, "#1B3552" if colour != "#B79CF6" else "#2D1760"))
    # empty socket left behind, and the launched arrow
    s.add(path(197, 146, 70, 56, 12, "#04202E", 'opacity=".55"'))
    s.add(path(197, 146, 70, 56, 12, "none", 'stroke="#BFFFF4" stroke-dasharray="7 8" opacity=".8"').replace('stroke="none" ', ''))
    s.trail((196, 214), (236, 160), 4, 34, "#FFE27A", .95)
    s.trail((168, 196), (214, 156), 1, 7, "#FFF6C9", .8)
    s.trail((232, 232), (264, 176), 1, 7, "#FFF6C9", .8)
    s.glow(232, 150, 72, 62, "#FFD34D", .9)
    g = '<g transform="rotate(-45 232 148)">'
    s.add(g + arrow_path(232, 157, 92, 0, "#8A5200") + arrow_path(232, 148, 92, 0, s.linear("#FFF0A8", "#FFAE12")) + "</g>")
    for x, y, r in ((276, 196, 10), (174, 134, 8), (262, 122, 6), (36, 124, 7)):
        s.spark(x, y, r)
    return s


def shikaku():
    s = Flat("#BFA2F6", "#472A86", "#FFFFFF")
    s.soft(28, 136, 244, 236, 18, 10, .45)
    s.add(path(28, 136, 244, 236, 18, s.linear("#4A2E8A", "#2A1660")))
    u, x0, y0 = 56, 38, 142
    for r in range(4):
        for c in range(4):
            s.add(path(x0 + c * u + 3, y0 + r * u + 3, u - 6, u - 6, 8, "#FFFFFF", 'opacity=".1"'))

    def block(cx, cy, w, h, colour):
        x, y = x0 + cx * u + 3, y0 + cy * u + 2
        s.tile(x, y, w * u - 6, h * u - 10, colour, 12, 7, False)
        s.text(str(w * h), x + (w * u - 6) / 2, y + (h * u - 10) / 2, 36, "#FFFFFF", f.dark(colour, .5))

    block(0, 0, 2, 2, "#A774F5")
    block(2, 0, 2, 1, "#FFB41F")
    block(0, 2, 1, 2, "#F8618F")
    block(1, 2, 1, 2, "#2FCB86")
    # the last rectangle is being dragged out
    x, y, w, h = x0 + 2 * u + 3, y0 + u + 3, 2 * u - 6, 3 * u - 8
    s.glow(x + w / 2, y + h / 2, 90, 112, "#8FE0FF", .75)
    s.add(path(x, y, w, h, 12, "#45AEF7", 'opacity=".55"'))
    s.add('<path d="M%d %dh%dv%dh-%dz" fill="none" stroke="#FFFFFF" stroke-width="5" stroke-dasharray="13 9" stroke-linecap="round"/>' % (x, y, w, h, w))
    s.text("6", x + w / 2, y + h / 2 - 18, 48, "#FFFFFF", "#12528F")
    for cx, cy in ((x, y), (x + w, y + h)):
        s.add('<circle cx="%d" cy="%d" r="9" fill="#FFCE5C" stroke="#fff" stroke-width="3"/>' % (cx, cy))
    # pointing hand at the dragged corner
    s.add('<g transform="translate(%d %d) rotate(-32) scale(.78)"><path d="M-9 4q0-11 9-11t9 11v26q6-5 11 0q7-4 11 2q10-3 11 8v20q-3 22-22 26h-22q-9-2-17-16l-14-22q-3-9 5-10q6 0 12 8l7 8z" fill="%s" stroke="#3A1C6E" stroke-width="3.5" stroke-linejoin="round"/></g>'
          % (x + w - 24, y + h - 40, s.linear("#FFE7C4", "#F2B57E")))
    for sx, sy, r in ((270, 130, 11), (30, 126, 8), (284, 196, 6)):
        s.spark(sx, sy, r)
    return s


def matching():
    s = Flat("#3189E6", "#0A1C48", "#9BDCFF")
    for c, r, n in ((0, 0, "5"), (4, 0, "1"), (0, 1, "8"), (4, 1, "4"), (0, 3, "2"), (1, 3, "6"), (2, 3, "9"), (3, 3, "4"), (4, 3, "5")):
        x, y = 22 + c * 52, 146 + r * 56
        s.tile(x, y, 46, 42, "#3D6FC4", 9, 5)
        s.text(n, x + 23, y + 21, 26, "#CFE3FF", "#1B3F7E")
    s.rays(150, 244, 20, 150, 16, "#FFF3B0", .16)
    s.glow(150, 244, 130, 80, "#FFF0A0", .8)
    for colour, x, y, n, ink, turn in (("#F4F0FF", 30, 206, "3", "#1D56A8", -9), ("#FFB81F", 170, 206, "7", "#FFFFFF", 9)):
        s.add('<g transform="rotate(%d %d %d)">' % (turn, x + 50, y + 46))
        s.tile(x, y, 100, 88, colour, 18, 12)
        s.text(n, x + 50, y + 44, 70, ink, "#9DB4E4" if n == "3" else "#8A5200")
        s.add("</g>")
    bolt = "M130 252L146 232L142 244L162 232L154 247L172 244"
    s.add('<path d="%s" fill="none" stroke="#FFE35C" stroke-width="12" stroke-linejoin="round" stroke-linecap="round" opacity=".55"/>' % bolt)
    s.add('<path d="%s" fill="none" stroke="#FFFFFF" stroke-width="4.5" stroke-linejoin="round" stroke-linecap="round"/>' % bolt)
    s.glow(150, 164, 52, 46, "#FF8FB0", .8)
    burst = " ".join("%.1f,%.1f" % (150 + (36 if i % 2 == 0 else 27) * math.cos(i * math.pi / 12), 164 + (36 if i % 2 == 0 else 27) * math.sin(i * math.pi / 12)) for i in range(24))
    s.add('<polygon points="%s" fill="%s" stroke="#FFF4B8" stroke-width="3" stroke-linejoin="round"/>' % (burst, s.radial([(0, "#FF86AC", 1), (1, "#C62660", 1)], .4, .3, .75)))
    s.text("10", 150, 164, 31, "#FFFFFF", "#7A1038")
    for x, y, r in ((96, 142, 10), (212, 138, 8), (150, 306, 7), (282, 254, 6)):
        s.spark(x, y, r)
    return s


# ---- reworked 3D ---------------------------------------------------------------------------------
def maze():
    """Thin low walls on a pale floor, so the paint trail is the subject."""
    s = f.Scene("#C02E6C", "#2B0A30", "#FF8FC0", cy=262, yaw=28, elev=57, scale=.9)
    rows = ["PPPPP", "P##.P", "P#PPP", "P#P#.", "PPP#."]
    size = 40
    pos = lambda c, r: (-100 + c * size, 60 - r * size)
    s.shadow(0, 0, -34, 150, 125, .6)
    s.box(-108, -108, 216, 216, -22, 0, "#4A1F62", c=12)
    for r in range(5):
        for c in range(5):
            x, y = pos(c, r)
            colour = {"P": "#FFBE2E", ".": "#EBDDF8", "#": "#5E2C76"}[rows[r][c]]
            s.box(x + 1.5, y + 1.5, size - 3, size - 3, 0, 2, colour, c=4, bevel=False)
    walls = [(c, r) for r in range(5) for c in range(5) if rows[r][c] == "#"]
    ball = (2, 2)
    tx, ty, _ = s.p(pos(2, 4)[0] + 20, pos(2, 4)[1] + 10, 6)
    bx, by, _ = s.p(pos(*ball)[0] + 20, pos(*ball)[1] + 20, 20)
    s.box(-108, 100, 216, 9, 0, 13, "#B98BF0", c=2)
    for c, r in sorted(walls, key=lambda w: -s.turn(*[v + 20 for v in pos(*w)])[1]):
        x, y = pos(c, r)
        s.box(x + 11, y + 11, 18, 18, 0, 14, "#9C6AD8", c=3)
        if (c + 1, r) in walls:
            s.box(x + 28, y + 11, 24, 18, 0, 14, "#9C6AD8", c=1)
        if (c, r + 1) in walls:
            s.box(x + 11, y - 29, 18, 41, 0, 14, "#9C6AD8", c=1)
    s.box(-108, -108, 9, 216, 0, 13, "#B98BF0", c=2)
    s.box(99, -108, 9, 216, 0, 13, "#B98BF0", c=2)
    s.box(-108, -108, 216, 9, 0, 13, "#B98BF0", c=2)
    s.shadow(pos(*ball)[0] + 26, pos(*ball)[1] + 12, 3, 28, 26)
    s.trail((tx, ty), (bx, by), 4, 24, "#FFF6CF", .95)
    s.glow(bx, by, 52, 46, "#FFF3C4", .75)
    s.sphere(pos(*ball)[0] + 20, pos(*ball)[1] + 20, 25, 27, "#F0467C")
    for dx, dy, dz, r, colour in ((-6, -44, 22, 6, "#FFBE2E"), (34, -56, 14, 4, "#FFBE2E"), (-4, -66, 30, 3.5, "#F0467C"), (34, -24, 34, 3, "#FFBE2E")):
        s.sphere(dx, dy, dz, r, colour, False)
    for x, y, r in ((252, 150, 11), (42, 156, 7), (262, 340, 6)):
        s.spark(x, y, r)
    return s


def escape():
    original = f.Scene
    class Inset(original):
        def __init__(self, *a, **kw):
            kw.update(scale=.9, cy=268)
            super().__init__(*a, **kw)
    f.Scene = Inset
    try:
        return f.escape()
    finally:
        f.Scene = original


def ballrun():
    """Airborne over a gap, banked camera, speed lines from the vanishing point."""
    s = f.Scene("#43208E", "#04020C", "#8A55FF", cy=336, yaw=0, elev=30, focal=330)
    vx, vy = 150, 160
    s.glow(vx, vy + 8, 150, 60, "#FF5CA8", .9)
    for i in range(46):
        a = i * 2.399
        r0, r1 = 34 + (i * 37) % 70, 170 + (i * 53) % 90
        y1 = vy + r1 * math.sin(a) * 1.1
        if y1 < 125 or abs(math.cos(a)) < .25:
            continue
        s.trail((vx + r0 * math.cos(a), vy + r0 * math.sin(a)), (vx + r1 * math.cos(a), y1), .2, 2.6, ("#8FE3FF", "#FF8FD0", "#FFFFFF")[i % 3], .75)
    s.body.append('<g transform="rotate(-9 150 300)">')

    def road(x, w, y0, y1):
        s.box(x, y0, w, y1 - y0, -20, 0, "#3A2596", c=2, bevel=False, top=s.linear("#1E1256", "#6A48E0"))
        for i in range(1, 4):
            s.line([(x + w * i / 4, y0, .5), (x + w * i / 4, y1, .5)], "#8E7BFF", 1, 'opacity=".6"')
        for y in range(int(y0) + 16, int(y1), 30):
            s.line([(x, y, .5), (x + w, y, .5)], "#8E7BFF", 1.2, 'opacity=".6"')
        for edge in (x, x + w):
            s.line([(edge, y0, 1), (edge, y1, 1)], "#7FEBFF", 11, 'opacity=".3"')
            s.line([(edge, y0, 1), (edge, y1, 1)], "#CFFAFF", 3)

    road(-34, 96, 330, 900)
    road(-64, 128, 130, 262)
    s.box(14, 172, 48, 30, 0, 66, "#F0306E", c=4)
    s.box(-62, 234, 38, 24, 0, 52, "#F0306E", c=4)
    road(-84, 156, -80, 52)
    s.box(40, 14, 30, 26, 0, 44, "#F0306E", c=4)
    for y in (-30, 6):
        s.poly([(-34, y, 1), (-6, y + 30, 1), (22, y, 1), (22, y + 13, 1), (-6, y + 43, 1), (-34, y + 13, 1)], "#8FE3FF", 'opacity=".85"')
    s.shadow(-34, 40, 1, 46, 34, .5)
    a, b = s.p(2, -78, 4)[:2], s.p(-38, 42, 78)[:2]
    for off, wide, colour, strength in ((0, 40, "#FF7A18", .8), (0, 24, "#FFC93D", .95), (-30, 4, "#FFF0A0", .9), (30, 4, "#FFF0A0", .9)):
        s.trail((a[0] + off * .5, a[1]), (b[0] + off, b[1] + 6), wide * .15, wide, colour, strength)
    s.glow(b[0], b[1], 92, 86, "#FFB520", .7)
    s.sphere(-38, 42, 78, 43, "#FFAE10")
    for dx, dy, r in ((-58, 36, 5), (-42, 62, 3.5), (50, 44, 4), (-20, 80, 3)):
        s.spark(b[0] + dx, b[1] + dy, r)
    s.body.append("</g>")
    return s


def nuts():
    """One long bolt across the frame with nuts spinning down it."""
    src = (HERE / "nuts.py").read_text(encoding="utf-8")
    kit = {"__file__": str(HERE / "nuts.py")}
    exec(src.split("# poster, same size")[0], kit)
    nut, spark = kit["nut"], kit["spark"]
    r = 54
    body = '<path d="M22 0H278L300 22V363L278 385H22L0 363V22Z" fill="url(#bg)"/>'
    body += '<ellipse cx="152" cy="250" rx="150" ry="140" fill="url(#glow)" opacity=".6"/>'
    for i in range(12):
        a = i * math.pi / 6
        body += '<path d="M150 252L%.0f %.0fL%.0f %.0fZ" fill="#FFFFFF" opacity=".04"/>' % (
            150 + 150 * math.cos(a - .1), 252 + 128 * math.sin(a - .1), 150 + 150 * math.cos(a + .1), 252 + 128 * math.sin(a + .1))
    body += '<ellipse cx="116" cy="358" rx="112" ry="20" fill="url(#shadow)"/>'
    # the bolt is built upright, then tipped over
    g = '<g transform="translate(92 318) rotate(42)">'
    g += kit["rod"](0, -222, 6, r)
    g += nut(0, 6, 62, "sky") + '<ellipse cx="0" cy="6" rx="20" ry="8" fill="#2A1844"/>'
    for y, colour in ((-24, "mint"), (-52, "gold"), (-80, "gold")):
        g += nut(0, y, r, colour)
        g += kit["rod"](0, y - 22, y, r) if y == -80 else ""
    for k, (rx, op) in enumerate(((70, .95), (58, .6))):
        g += '<path d="M%d %d A%d %d 0 0 0 %d %d" fill="none" stroke="#FFD45E" stroke-width="%d" stroke-linecap="round" opacity="%s"/>' % (
            -rx, -158 + k * 22, rx, 26, rx, -158 + k * 22, 6 - k * 2, op)
    g += '<ellipse cx="0" cy="-152" rx="86" ry="56" fill="url(#glow)"/>' + nut(0, -160, r + 3, "pink", 8)
    g += "</g>"
    body += g
    body += '<ellipse cx="232" cy="352" rx="62" ry="16" fill="url(#shadow)"/>'
    body += nut(246, 322, 32, "mint", -14) + nut(208, 338, 27, "sky", 10)
    body += spark(262, 128, 13) + spark(236, 214, 7) + spark(52, 158, 8) + spark(100, 132, 5)
    kit["HERE"] = HERE
    kit["render"]('<g transform="scale(%.4f %.4f)">%s</g>' % (624 / 300, 800 / 385, body), 624, 800, "nuts-poster-v2")


def main():
    nuts()
    for gid, draw in (("154_QUEENS", petdoku), ("141_ARROWS", pointers), ("158_SHIKAKU", shikaku), ("152_MATCHINGNUMBERS", matching),
                      ("125_AMAZE", maze), ("110_UNBLOCKME", escape), ("132_SLOPE", ballrun)):
        draw().render((624, 800), gid)
    names = ["nuts-poster-v2", "154_QUEENS", "141_ARROWS", "125_AMAZE", "158_SHIKAKU", "152_MATCHINGNUMBERS", "116_BLOCKBLAST",
             "110_UNBLOCKME", "132_SLOPE", "87_BACKGAMMON"]
    titles = [t for _, t, _ in f.GAMES]
    w, h = 312, 400
    sheet = Image.new("RGB", (5 * (w + 20) + 20, 2 * (h + 40) + 12), "#222222")
    pen = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("arial.ttf", 18)
    for i, (name, title) in enumerate(zip(names, titles)):
        x, y = 20 + (i % 5) * (w + 20), 8 + (i // 5) * (h + 40)
        pen.text((x, y + 6), title, fill="white", font=font)
        im = Image.open(HERE / (name + ".png")).convert("RGBA").resize((w, h))
        sheet.paste(im, (x, y + 32), im)
    sheet.save(HERE / "first10-new.png")


main()
