"""Mock-ups only: BEFORE | AFTER in-game drawings for games 1-20. Both sides are drawn from code colours
(BEFORE: commit 26c5d9f; AFTER 1-10: this branch; AFTER 11-20: the proposals in next10.py). Not screenshots."""
import math, subprocess
from PIL import Image, ImageDraw, ImageFont
from fontTools.ttLib import TTFont

import first9 as f9
import next10 as n
import next30 as kit
from next10 import Canvas, card, suit, pips, tile, icon, TMP

OLD = False          # drawing the original look
CMAP = {}            # games 11-20: proposal colour -> original colour
REAL = dict(level_header=n.level_header, screen=n.screen, light=n.light, dark=n.dark, plate=Canvas.plate, octagon=Canvas.octagon, add=Canvas.add, grad=Canvas.grad, glow=Canvas.glow, outline=n.outline)


def m(c):
    return CMAP.get(c.upper(), c) if OLD and isinstance(c, str) else c


def p(before, after):
    return before if OLD else after


def old_plate(self, x, y, w, h, colour, c=14, lip=7, face=None):
    r = min(c * 1.25, w / 2, h / 2)
    if lip:
        self.rect(x, y + lip * .6, w, h, "#000000", r, 'opacity=".16"')
    self.rect(x, y, w, h, m(face) if face else m(colour), r)


def mode(old):
    global OLD
    OLD = old
    n.light = (lambda c, t: m(c)) if old else REAL["light"]
    n.dark = (lambda c, t: m(c)) if old else REAL["dark"]
    Canvas.plate = old_plate if old else REAL["plate"]
    Canvas.octagon = (lambda self, cx, cy, s, colour, lip=8: self.circle(cx, cy, s / 2, m(colour))) if old else REAL["octagon"]

    def add(self, s):
        if OLD:
            for a, b in CMAP.items():
                s = s.replace('"%s' % a, '"%s' % b)
        REAL["add"](self, s)

    Canvas.add = add
    n.screen = REAL["screen"]
    n.level_header = REAL["level_header"]
    n.TOWER_TOP = "#FFC23D"
    n.BOARD_HOOK = None
    Canvas.grad = lambda self, a, b, *k: REAL["grad"](self, m(a), m(b), *k)
    Canvas.glow = lambda self, x, y, rx, ry, colour, strength=.6: None if old else REAL["glow"](self, x, y, rx, ry, colour, strength)


# the original UI font, taken from the first commit
raw = subprocess.run(["git", "-C", str(f9.ROOT), "show", "26c5d9f:Assets/Resources/Fonts/CocogooseNarrow-Regular-SDFTrace.ttf"], capture_output=True, check=True).stdout
(TMP / "old.ttf").write_bytes(raw)
OLDFONT = TTFont(TMP / "old.ttf")


def outline(text, cx, cy, size, face="slab", anchor="middle"):
    if OLD and all(ord(ch) in OLDFONT.getBestCmap() for ch in text):
        n._fonts["old"] = OLDFONT
        face = "old"
    return REAL["outline"](text, cx, cy, size, face, anchor)


n.outline = outline

# ---- what the code now adds (PocketArcadeApp.GrapeKit.cs) --------------------------------------
GAME = ""
MOTIF = {"Nuts and Bolts": "dots", "Petdoku": "tiles", "Pointers": "diamonds", "Maze Paint": "diamonds", "Shikaku": "tiles",
         "Matching Numbers": "tiles", "Color Blocks": "tiles", "Escape": "diamonds", "Backgammon": "diamonds", "Multi-Color Fill": "dots",
         "Block Fill": "dots", "Water Sort": "dots", "Domino": "diamonds", "Spades": "suits", "Spiderette": "suits",
         "Spider Solitaire": "suits", "Yatzy": "dots"}
GLOSSED = {"Petdoku", "Multi-Color Fill", "Block Fill", "Domino", "Spades", "Yatzy"}   # pieces and panels with bevels
PLATED = {"Petdoku", "Pointers", "Shikaku", "Maze Paint", "Escape"}                    # games 1-10 with the new level plate


def backdrop(c, colour):
    if GAME not in MOTIF:
        return
    pale = int(colour[1:3], 16) > 180
    ink = "#5A3399" if pale else "#FFFFFF"
    for row in range(26):
        for col in range(7):
            x, y = col * 128 + (64 if row % 2 else 0), row * 64
            if MOTIF[GAME] == "suits":
                n.suit(c, "H" if row % 2 else "S", x, y, 18, ink + "10")
            elif MOTIF[GAME] == "diamonds":
                c.poly([(x, y - 28), (x + 28, y), (x, y + 28), (x - 28, y)], "none", 'stroke="%s" stroke-width="2.5" opacity=".08"' % ink)
            elif MOTIF[GAME] == "tiles":
                c.poly(f9.chamfered(x - 22, y - 22, 44, 44, 8), ink + "0C")
            else:
                c.circle(x, y, 4 if row % 2 else 7, ink + "1C")
    REAL["glow"](c, 360, 806, 600, 700, "#FFFFFF" if pale else REAL["light"](colour, .55), .55)
    REAL["glow"](c, 360, 1700, 700, 700, "#000000", .15 if pale else .5)


def raised(c, x, y, w, h):
    kit.tray(c, x, y, w, h, "#150C2A", "#7B52C0", pad=14, r=32)


def framed(c, x, y, w, h):
    if not OLD:
        kit.tray(c, x, y, w, h, "#FFFFFF", "#8A5FD0", pad=12, r=26)


# ---- shared pieces for games 1-10 ----------------------------------------------------------------
def page(before, after):
    c = REAL["screen"](p(before, after), p(before, after))
    if int(p(before, after)[1:3], 16) > 180:  # dark status bar on light pages
        c.body[-3:] = []
        c.text("9:41", 40, 38, 26, "#444444", "sans", "start")
    if not OLD:
        backdrop(c, after)
    return c


def button(c, x, y, size, kind, ink_before="#CC89AB", greyed=False):
    c.octagon(x + size / 2, y + size / 2, size, p("#FFFFFF", "#FFFFFF"))
    if OLD:
        c.circle(x + size / 2, y + size / 2, size / 2, "#FFFFFF", 'stroke="#00000022" stroke-width="3"')
    icon(c, kind, x + size / 2, y + size / 2, size * .42, p(ink_before, "#6B2FB3"))


def navs(c, back=(18, 112), restart=(604, 112), size=97, ink="#CC89AB"):
    button(c, back[0], back[1], size, "back", ink)
    if restart:
        button(c, restart[0], restart[1], size, "restart", ink)


def header(c, tier, level, pill_before, ink_before, ink_after, pill_after="#6E5E8A", size=44):
    if not OLD and GAME in PLATED:
        kit.gem(c, 206, 120, 308, 78, "#43287A", r=24, lip=8)
        c.poly(f9.chamfered(270, 106, 180, 29, 13), "#FFC23D")
        c.text(tier, 360, 121, 18, "#4A2C00", "sans")
        c.text(level, 360, 172, size, "#FFFFFF")
        return
    c.plate(271, 119, 178, 27, p(pill_before, pill_after), c=10, lip=0)
    c.text(tier, 360, 133, 18, "#FFFFFF", "sans")
    c.text(level, 360, 176, size, p(ink_before, ink_after))


def pw(c, cx, cy, size, kind, label, badge=None, video=False, label_ink=None):
    c.octagon(cx, cy, size, p("#FEBB27", "#8A4FD6"), 8)
    if kind == "plus":
        c.path("M%.1f %.1fh%.1fM%.1f %.1fv%.1f" % (cx - size * .2, cy, size * .4, cx, cy - size * .2, size * .4), extra='stroke="#FFFFFF" stroke-width="%.1f" stroke-linecap="round"' % (size * .09))
    elif kind == "shuffle":
        c.path("M{a} {b}C{c} {b} {d} {e} {f} {e}M{a} {e}C{c} {e} {d} {b} {f} {b}".format(a=cx - size * .24, b=cy - size * .13, c=cx, d=cx, e=cy + size * .13, f=cx + size * .24),
               extra='stroke="#FFFFFF" stroke-width="%.1f" fill="none" stroke-linecap="round"' % (size * .08))
    else:
        icon(c, kind, cx, cy, size * .44, "#FFFFFF")
    c.text(label, cx, cy + size / 2 + 28, 24, label_ink or "#FFFFFF", "sans")
    if badge is not None or video:
        bx, by = cx + size * .38, cy - size * .38
        c.circle(bx, by, 21, "#FFFFFF" if badge is not None else p("#2FB745", "#1D8A60"), 'stroke="#C3BAB2" stroke-width="3"')
        if badge is not None:
            c.text(str(badge), bx, by, 24, p("#434A53", "#3D2F5C"))
        else:
            c.poly([(bx - 6, by - 9), (bx + 10, by), (bx - 6, by + 9)], "#FFFFFF")


def heart(c, x, y, r, colour):
    c.path("M{x} {a}C{b} {c} {d} {e} {f} {g}C{h} {i} {x} {i} {x} {j}C{x} {i} {k} {i} {l} {g}C{m} {e} {nn} {c} {x} {a}Z".format(
        x=x, y=y, a=y + r, b=x - r * .3, c=y + r * .8, d=x - r * 1.2, e=y + r * .2, f=x - r * 1.05, g=y - r * .35,
        h=x - r * .9, i=y - r * 1.1, j=y - r * .35, k=x + r * .9, l=x + r * 1.05, m=x + r * 1.2, nn=x + r * .3), colour)


# ---- games 1-10 ----------------------------------------------------------------------------------
def nuts():
    c = page("#261541", "#2E1B52")
    navs(c, (19, 111), (604, 111))
    header(c, "EASY", "Level 1", "#331B3B", "#FFFFFF", "#FFFFFF", "#372955", 45)
    cols = p(["#FFC000", "#E81C40", "#106EF0"], ["#FFC23D", "#F0345C", "#2F7BF0"])
    stacks = [[0, 1, 2, 0], [1, 2, 0, 1], [2, 0, 1, 2], [], [], None]
    for t, stack in enumerate(stacks):
        cx, base = 360 + (t % 3 - 1) * 187, 700 + (t // 3) * 373
        faded = ' opacity=".4"' if stack is None else ""
        c.add('<ellipse cx="%d" cy="%d" rx="80" ry="26" fill="#8C8598"%s/>' % (cx, base + 8, faded))
        c.add('<ellipse cx="%d" cy="%d" rx="80" ry="26" fill="#B9B3C6"%s/>' % (cx, base, faded))
        c.rect(cx - 17, base - 250, 34, 250, c.grad("#E8E4F2", "#8A82A0", 0, 0, 1, 0), 12, faded)
        for i, k in enumerate(stack or []):
            y = base - 40 - i * 48
            col = cols[k]
            c.poly([(cx - 56, y), (cx - 28, y + 22), (cx + 28, y + 22), (cx + 56, y), (cx + 56, y + 30), (cx + 28, y + 52), (cx - 28, y + 52), (cx - 56, y + 30)], REAL["dark"](col, .3))
            c.poly([(cx - 28, y + 22), (cx + 28, y + 22), (cx + 28, y + 52), (cx - 28, y + 52)], col)
            c.poly([(cx - 56, y), (cx - 28, y - 22), (cx + 28, y - 22), (cx + 56, y), (cx + 28, y + 22), (cx - 28, y + 22)], REAL["light"](col, .22))
            c.add('<ellipse cx="%d" cy="%d" rx="19" ry="9" fill="#2A1A3A"/>' % (cx, y))
        if stack is None:
            c.rect(cx - 22, base - 130, 44, 36, "#FFC23D", 8)
            c.path("M%d %dv-14a13 13 0 0 1 26 0v14" % (cx - 13, base - 130), extra='stroke="#FFC23D" stroke-width="7"')
    pw(c, 93, 1477, 106, "undo", "Undo")
    pw(c, 463, 1477, 106, "bulb", "Hint", badge=2)
    pw(c, 628, 1477, 106, "plus", "Add", video=True)
    return c


def petdoku():
    c = page("#FDF0ED", "#F6F1FF")
    navs(c, (19, 112), (604, 112))
    header(c, "EASY", "Level 1", "#B1A5AA", "#9A577A", "#5C4C75")
    c.plate(184, 290, 154, 53, "#FFFFFF", c=18, lip=0, face="#FFFFFF")
    c.circle(220, 316, 17, p("#383840", "#4A3274"))
    c.text("0/", 272, 317, 36, p("#14B42D", "#1D8A60"))
    c.text("5", 308, 317, 36, p("#925C5A", "#4A2E6B"))
    c.plate(408, 290, 173, 53, "#FFFFFF", c=18, lip=0, face="#FFFFFF")
    for i in range(3):
        heart(c, 452 + i * 43, 316, 17, p("#B50006", "#C22A5A"))
    for x, lines in ((32, ["1 Cat per", "color"]), (253, ["1 Cat per", "column", "and row"]), (473, ["Cats", "cannot", "touch"])):
        c.plate(x, 362, 214, 104, p("#F4E0D2", "#E9E0FA"), c=10, lip=0, face=p("#F4E0D2", "#E9E0FA"))
        for k in range(9):
            c.rect(x + 14 + k % 3 * 26.4, 376 + k // 3 * 26.4, 24, 24, p("#B27C60", "#8A6FC4") if k in (1, 3, 4, 5, 7) else p("#E2C2B2", "#CDBDEE"), 4)
        for i, line in enumerate(lines):
            c.text(line, x + 156, 414 + (i - (len(lines) - 1) / 2) * 27, 22, p("#7A5049", "#4A2E6B"), "sans")
    framed(c, 34, 562, 652, 652)
    count, cols = 5, ["#709D38", "#7842B2", "#B43B8B", "#2358A8", "#A83C4C"]
    grid = ["AABBB", "AACCB", "DACCB", "DAEEB", "DDEEE"]
    board, top = 648, 564
    pitch = (board + 8.4) / count
    for r in range(count):
        for k in range(count):
            c.plate(36 + k * pitch, top + r * pitch, pitch - 8.4, pitch - 8.4, cols[ord(grid[r][k]) - 65], c=10, lip=0, face=cols[ord(grid[r][k]) - 65])
    for cx, kind, label, badge in ((92, "undo", "Undo", None), (628, "bulb", "Hint", 1)):
        c.octagon(cx, 1393, 122, p("#E8AE32", "#FFC23D"), 4)
        pw(c, cx, 1393, 108, kind, label, badge=badge, label_ink=p("#46494F", "#221535"))
    return c


def pointers():
    c = page("#D4E8E6", "#EFE9FB")
    navs(c, (20, 112), (604, 112))
    header(c, "EASY", "Level 1", "#9DA3A1", "#9A577A", "#5C4C75")
    for i in range(3):
        heart(c, 300 + i * 60, 265, 22, p("#BE1E24", "#E0426E"))
    c.rect(0, 320, 150, 12, p("#A2B6B4", "#8A4FD6"))
    c.rect(0, 332, 720, 8, p("#C5DCD6", "#D9CFEF"))
    cell = 720 / 15
    top = 360 + (967 - 13 * cell) / 2
    if not OLD:
        c.plate(-4, top - 10, 728, 13 * cell + 20, "#FFFFFF", c=28, lip=0, face="#FFFFFF")
    for r in range(13):
        for k in range(15):
            c.circle((k + .5) * cell, top + (r + .5) * cell, 4, p("#A0B6B6", "#C9BCE6"))
    ink = p("#2E3E4E", "#2E1B52")
    paths = [[(1, 1), (1, 4), (4, 4)], [(3, 2), (7, 2)], [(9, 1), (9, 5), (6, 5)], [(11, 2), (13, 2), (13, 6)], [(2, 6), (2, 9)], [(4, 7), (8, 7), (8, 9)],
             [(10, 8), (10, 4)], [(12, 8), (12, 11), (9, 11)], [(1, 11), (5, 11)], [(6, 9), (6, 11), (7, 11)], [(4, 9), (4, 8), (3, 8)], [(11, 6), (11, 3)]]
    for path in paths:
        pts = [((x + .5) * cell, top + (y + .5) * cell) for x, y in path]
        c.path("M" + "L".join("%.1f %.1f" % q for q in pts), extra='stroke="%s" stroke-width="11" stroke-linejoin="round" stroke-linecap="round"' % ink)
        (ax, ay), (bx, by) = pts[-2], pts[-1]
        a = math.atan2(by - ay, bx - ax)
        c.poly([(bx + 20 * math.cos(a), by + 20 * math.sin(a)), (bx + 17 * math.cos(a + 2.3), by + 17 * math.sin(a + 2.3)), (bx + 17 * math.cos(a - 2.3), by + 17 * math.sin(a - 2.3))], ink)
    pw(c, 625, 1407, 100, "bulb", "Hint", label_ink=p("#46494F", "#221535"))
    return c


def maze():
    c = page("#FEF9ED", "#F6F1FF")
    navs(c, (20, 112), None, 96)
    header(c, "EASY", "Level 4", "#B4ABA7", "#9A5879", "#5C4C75")
    paint = p("#FE73DE", "#F265D8")
    rows = ["PPPP.", "P##P.", "P#..P", "PPP#.", "#.P#.", "..B.."]
    size, x0, y0 = 100, 110, 540
    for r, row in enumerate(rows):
        for k, ch in enumerate(row):
            x, y = x0 + k * size, y0 + r * 108
            if ch == "#":
                c.rect(x, y, size, 108, c.page_colour if hasattr(c, "page_colour") else p("#FEF9ED", "#F6F1FF"))
                c.rect(x, y, size, 26, p("#D1CBBD", "#CDC1EA"))
                continue
            c.rect(x, y, size, 109, paint if ch in "PB" else p("#4F596A", "#4F4272"), 0, 'stroke="%s" stroke-width="5"' % (REAL["dark"](paint, .18) if ch in "PB" else p("#3F4A5A", "#3E335C")))
            if ch == "B":
                c.circle(x + 50, y + 46, 44, c.grad("#FFFFFF", paint, 0, 0, 1, 1))
    c.rect(x0 - 10, y0 + 6 * 108, 520, 24, p("#827971", "#7E6CA8"))
    pw(c, 626, 1458, 100, "bulb", "Hint", label_ink=p("#46494F", "#221535"))
    if not OLD:
        pass
    return c


def shikaku():
    c = page("#F5E0D3", "#EFE9FB")
    navs(c, (18, 111), (604, 111), 98)
    header(c, "EASY", "Level 1", "#B39E9A", "#3A3740", "#221535", size=42)
    c.text("4 × 5", 360, 241, 34, p("#66655D", "#5C4C75"))
    cols, rows = 4, 5
    pitch = min(161, 643 / cols, (959 + 7.65) / rows)
    cell = pitch * .9525
    bx, by = 360 - cols * pitch / 2, 312 + (959 - rows * pitch) / 2
    solved = {(0, 0): "#FDD0CD", (1, 0): "#FDD0CD", (2, 3): "#AED4EE", (3, 3): "#AED4EE", (2, 4): "#AED4EE", (3, 4): "#AED4EE"}
    clues = {(1, 0): "2", (3, 1): "4", (0, 2): "3", (2, 3): "4", (1, 4): "4", (2, 1): "3"}
    framed(c, bx - 6, by - 6, cols * pitch + 4, rows * pitch + 4)
    for r in range(rows):
        for k in range(cols):
            colour = solved.get((k, r), "#FFFFFF")
            c.plate(bx + k * pitch, by + r * pitch, cell, cell, colour, c=10, lip=0, face=colour)
            if (k, r) in clues:
                c.text(clues[(k, r)], bx + k * pitch + cell / 2, by + r * pitch + cell / 2, 62, p("#595959", "#4A3D66"))
    pw(c, 83, 1402, 104, "undo", "Undo", label_ink=p("#46494F", "#221535"))
    pw(c, 637, 1402, 104, "bulb", "Hint", badge=1, label_ink=p("#46494F", "#221535"))
    return c


def matching():
    c = page("#FFFFFF", "#FFFFFF")
    for x, kind in ((66, "back"), (649, "restart")):
        icon(c, kind, x, 159, 44, p("#CC89AB", "#6B2FB3"))
    for x, label, value, ink in ((161, "EASY MODE", "0", "#FFFFFF"), (376, "ALL TIME", "0", p("#37E3BA", "#7DF5D4"))):
        c.plate(x, 124, 183, 79, p("#60625F", "#4B3478"), c=12, lip=0, face=p("#60625F", "#4B3478"))
        c.text(label, x + 91, 144, 22, ink, "sans")
        c.text(value, x + 91, 178, 40, ink)
    c.poly([(443, 126), (443, 93), (455, 108), (467, 93), (479, 108), (491, 93), (491, 126)], "#FFC23D")
    c.text("Stage 1", 360, 272, 31, p("#ABACC3", "#6E5E8A"))
    digits = ["123456789", "111213141", "5161718"]
    for r in range(13):
        c.rect(30, 298 + r * 73, 660, 3, p("#E6E6E6", "#E4DFF0"))
    for k in range(10):
        c.rect(30 + k * 73, 298, 3, 876, p("#E6E6E6", "#E4DFF0"))
    c.rect(30 + 73 * 0 + 3, 298 + 73 + 3, 70, 70, p("#B4DFFC", "#D6C6F7"))
    for r, row in enumerate(digits):
        for k, d in enumerate(row):
            c.text(d, 30 + k * 73 + 38, 298 + r * 73 + 39, 40, p("#181A21", "#221535"))
    c.rect(30, 298, 660, 876, "none", 0, 'stroke="%s" stroke-width="3"' % p("#AAABC2", "#A99CC8"))
    pw(c, 465, 1394, 110, "bulb", "Hint", badge=5, label_ink=p("#46494F", "#221535"))
    pw(c, 632, 1394, 110, "plus", "Add", badge=5, label_ink=p("#46494F", "#221535"))
    return c


def colorblocks():
    c = page("#382844", "#2E1F52")
    navs(c, (18, 112), (605, 112), 96)
    for x, label, value, ink in ((160, "SCORE", "120", "#FFFFFF"), (376, "ALL TIME", "860", "#7DF5D4" if not OLD else "#37E3BA")):
        c.plate(x, 124, 184, 81, p("#23172A", "#1D1233"), c=14, lip=0, face=p("#23172A", "#1D1233"))
        c.text(label, x + 92, 146, 20, "#C9C0D6", "sans")
        c.text(value, x + 92, 179, 36, ink)
    cols = p(["#FDBB18", "#FB710D", "#E2322B", "#00DCE3", "#2657A4", "#884BE5", "#7EDB36", "#EB45F5"],
             ["#FFC23D", "#FF8A3D", "#F0436A", "#2FD6E0", "#3F6FD8", "#9A63F0", "#63D68A", "#F265D8"])
    cell, x0, y0 = 82, 32, 300
    c.plate(x0 - 12, y0 - 12, 680, 680, p("#1C111F", "#120A20"), c=20, lip=0, face=p("#1C111F", "#120A20"))

    if not OLD:
        raised(c, x0 - 6, y0 - 6, 668, 668)

    def block(x, y, s, k):
        col = cols[k]
        c.rect(x + 1, y + 1, s - 2, s - 2, col, s * .1)
        c.poly([(x + 3, y + 3), (x + s - 3, y + 3), (x + s - 14, y + 14), (x + 14, y + 14)], REAL["light"](col, .45))
        c.poly([(x + 3, y + s - 3), (x + s - 3, y + s - 3), (x + s - 14, y + s - 14), (x + 14, y + s - 14)], REAL["dark"](col, .35))

    filled = {(0, 7): 0, (1, 7): 0, (2, 7): 5, (3, 7): 5, (5, 7): 2, (6, 7): 2, (7, 7): 2, (0, 6): 3, (2, 6): 5, (7, 6): 6, (7, 5): 6, (6, 6): 1, (0, 5): 3}
    for r in range(8):
        for k in range(8):
            c.rect(x0 + k * cell + 2, y0 + r * cell + 2, cell - 4, cell - 4, p("#281A30", "#281C44"), 7)
            if (k, r) in filled:
                block(x0 + k * cell, y0 + r * cell, cell, filled[(k, r)])
    for bx, shape, k in ((60, [(0, 0), (1, 0), (2, 0)], 7), (300, [(0, 0), (0, 1), (1, 1)], 4), (530, [(0, 0), (1, 0), (0, 1), (1, 1)], 6)):
        for dx, dy in shape:
            block(bx + dx * 46, 1060 + dy * 46, 46, k)
    pw(c, 124, 1360, 109, "undo", "Undo", badge=3)
    pw(c, 360, 1360, 109, "shuffle", "Reshuffle", badge=3)
    pw(c, 596, 1360, 109, "bulb", "Hint", badge=3)
    return c


def escape():
    c = page("#262D26", "#2E2150")
    navs(c, (18, 112), (605, 112), 96)
    header(c, "EASY", "Level 1", "#312F30", "#FFFFFF", "#FFFFFF", "#4B3478", 40)
    cell = 655 / 6
    ow = cell * 6 + 31
    ox, oy = 360 - ow / 2, (262 + 1255) / 2 - ow / 2
    c.plate(ox, oy, ow, ow, p("#7E7A7E", "#8F79B8"), c=18, lip=0, face=p("#7E7A7E", "#8F79B8"))
    c.rect(ox + 12, oy + 12, ow - 24, ow - 24, p("#1E2128", "#1D1233"), 10)
    gx, gy = ox + 15.5, oy + 15.5
    if not OLD:
        c.rect(ox + 9, oy + 9, ow - 18, ow - 18, "none", 10, 'stroke="#FFC23D" stroke-width="5"')
    c.rect(ox + ow - 16, gy + 2 * cell, 40, cell, p("#1E2128", "#1D1233"), 8)
    c.path("M%.1f %.1fl24 26 -24 26" % (ox + ow - 14, gy + 2.5 * cell - 26), extra='stroke="%s" stroke-width="10"' % p("#707074", "#8F79B8"))
    pal = p(["#FFFFFF", "#B4D4E8", "#D6C8AE", "#B09C8B", "#F6CE5C", "#9CD084"], ["#FFFFFF", "#9ED8F5", "#D9CFF0", "#B79CF2", "#FFD27A", "#A7E3B4"])
    cars = [(1, 2, 2, 1, None), (0, 0, 3, 1, 1), (3, 1, 1, 3, 4), (4, 0, 2, 1, 0), (5, 2, 1, 2, 2), (0, 3, 1, 3, 3), (2, 4, 3, 1, 5), (1, 5, 2, 1, 0)]
    for x, y, w, h, k in cars:
        col = p("#FD584D", "#FF4D6D") if k is None else pal[k]
        px, py, pwid, phei = gx + x * cell + 6, gy + y * cell + 6, w * cell - 12, h * cell - 12
        c.rect(px + 4, py + 8, pwid, phei, "#18191D", 24)
        c.rect(px, py, pwid, phei, col, 24)
        if w > h:
            c.rect(px + pwid * .28, py + 14, pwid * .4, phei - 28, REAL["dark"](col, .45), 12)
            c.rect(px + pwid * .34, py + 18, pwid * .26, phei - 36, REAL["light"](col, .3), 8)
        else:
            c.rect(px + 14, py + phei * .28, pwid - 28, phei * .4, REAL["dark"](col, .45), 12)
            c.rect(px + 18, py + phei * .34, pwid - 36, phei * .26, REAL["light"](col, .3), 8)
    pw(c, 94, 1345, 100, "undo", "Undo")
    pw(c, 628, 1345, 100, "bulb", "Hint", badge=3)
    return c


def ballrun():
    c = n.screen("#05030F", p("#1A0B52", "#150B3A"))
    line = p("#5864FD", "#8268F5")
    for x, y, w, h in ((0, 520, 90, 560), (110, 640, 60, 320), (560, 600, 70, 360), (640, 480, 80, 640)):
        c.rect(x, y, w, h, p("#06071C", "#0B0720"), 0, 'stroke="%s" stroke-width="3"' % p("#4260FF", "#5A48C8"))
        for k in range(1, int(h / 60)):
            c.rect(x, y + k * 60, w, 2, p("#4260FF", "#5A48C8"))
    c.poly([(300, 640), (420, 640), (760, 1612), (-40, 1612)], p("#0B0F39", "#150F3D"))
    for k in range(7):
        c.path("M%.1f 640L%.1f 1612" % (300 + k * 20, -40 + k * 133.3), extra='stroke="%s" stroke-width="3"' % line)
    for y in (680, 740, 830, 960, 1150, 1420):
        t = (y - 640) / 972
        c.path("M%.1f %dL%.1f %d" % (300 - 340 * t, y, 420 + 340 * t, y), extra='stroke="%s" stroke-width="3"' % line)
    for x, y, s in ((372, 760, 62), (210, 920, 120)):
        c.rect(x, y, s, s, p("#7706FD", "#A81F5A"), 4, 'stroke="%s" stroke-width="5"' % p("#D61BEF", "#FF93B4"))
    c.poly([(360, 690), (392, 730), (328, 730)], p("#00F1FF", "#8FE3FF"))
    c.path("M350 1612L360 1260", extra='stroke="%s" stroke-width="70" opacity=".35" stroke-linecap="round"' % p("#EE5CFF", "#FFCE5C"))
    c.circle(360, 1225, 80, c.grad(p("#FF00CB", "#FFC23D"), p("#430763", "#7A4A00")), 'stroke="%s" stroke-width="5"' % p("#F64EF6", "#FFE08A"))
    navs(c, (18, 112), (606, 112), 96)
    c.plate(270, 100, 180, 28, p("#14184A", "#251A3A"), c=10, lip=0, face=p("#14184A", "#251A3A"))
    c.text("EASY MODE", 360, 114, 17, "#FFFFFF", "sans")
    for x, label, value in ((160, "SCORE", "0"), (376, "ALL TIME", "34")):
        c.plate(x, 133, 184, 76, p("#14184A", "#251A3A"), c=14, lip=0, face=p("#14184A", "#251A3A"))
        c.text(label, x + 92, 153, 19, "#C9C0E8", "sans")
        c.text(value, x + 92, 185, 34)
    c.text("Drag your finger to move", 360, 1385, 46, shadow="#221535")
    return c


def backgammon():
    c = page("#325873", "#3D2A63")
    button(c, 18, 111, 97, "back")
    if OLD:
        c.plate(161, 124, 397, 79, "#46303A", c=16, lip=0, face="#46303A")
    else:
        c.plate(161, 124, 397, 79, "#46303A", c=16, lip=0, face="#46303A")
    c.text("EASY", 360, 122, 16, "#CEBFC4", "sans")
    for x, name, ink in ((252, "YOU", "#FF5F57"), (468, "BOT", "#00C2F0")):
        c.text(name, x, 144, 22, ink, "sans")
        c.text("0", x, 178, 36, ink)
    c.text("VS", 360, 172, 32)
    u = 720 / 13.4
    cy = 836
    wx, wy = lambda x: 360 + x * u, lambda y: cy - y * u
    c.plate(wx(-6.6), wy(5.96), 13.2 * u, 11.93 * u, p("#8A3620", "#6E2F78"), c=24, lip=10, face=p("#8A3620", "#6E2F78"))
    c.rect(wx(-6.33), wy(5.665), 12.66 * u, 11.33 * u, p("#FFCA98", "#E9DCFA"), 14, "" if OLD else 'stroke="#FFC23D" stroke-width="6"')
    xs = {}
    for a in range(1, 25):
        x = 6.7 - a if a <= 6 else 6.3 - a if a <= 12 else a - 18.7 if a <= 18 else a - 18.3
        top = a >= 13
        xs[a] = (x, top)
        base, tip = (5.6, 1.05) if top else (-5.6, -1.05)
        c.poly([(wx(x - .48), wy(base)), (wx(x + .48), wy(base)), (wx(x), wy(tip))], p("#867E7C", "#8A6FC4") if a % 2 == 0 else p("#FFF6E8", "#FFFFFF"))
    c.rect(wx(-.18), wy(5.68), .36 * u, 11.36 * u, p("#8A3620", "#6E2F78"), 9)
    checkers = p(["#F2635A", "#2BB3E6"], ["#FF6F59", "#1FA9C9"])
    for point, count, side in ((24, 2, 0), (13, 5, 0), (8, 3, 0), (6, 5, 0), (1, 2, 1), (12, 5, 1), (17, 3, 1), (19, 5, 1)):
        x, top = xs[point]
        for k in range(count):
            y = (5.14 - k * .92) if top else (-5.14 + k * .92)
            c.circle(wx(x), wy(y), .45 * u, REAL["dark"](checkers[side], .3))
            c.circle(wx(x), wy(y) - 3, .45 * u, checkers[side])
            c.circle(wx(x), wy(y) - 3, .24 * u, REAL["light"](checkers[side], .25))
    c.plate(240, 1262, 240, 92, checkers[0], c=30, lip=8, face=checkers[0])
    c.text("ROLL", 360, 1308, 42)
    return c


FIRST = [("1. Nuts and Bolts", nuts), ("2. Petdoku", petdoku), ("3. Pointers", pointers), ("4. Maze Paint", maze), ("5. Shikaku", shikaku),
         ("6. Matching Numbers", matching), ("7. Color Blocks", colorblocks), ("8. Escape", escape), ("9. Ball Run", ballrun), ("10. Backgammon", backgammon)]

# games 11-20: how each proposal colour looked in the original code
HUD = {"#F7F4FF": "#FFFFFF", "#6B2FB3": "#CC89AB", "#8A4FD6": "#FEBB27", "#43306A": "#372F3C", "#372955": "#46303A"}
SECOND_MAPS = {
    "Multi-Color Fill": {"#2A1C47": "#28323B", "#160D28": "#28323B", "#554278": "#5E5C5F"},
    "Tower": {"#3B1D6E": "#E8689C", "#E8719A": "#B574C8", "#4B2F94": "#33307A", "#5B3AB0": "#3A388C", "#6B46C8": "#43419E", "#7E55D8": "#4B4AB0", "#9566E4": "#5453BE",
              "#AD78EA": "#5C5CCB", "#C88AE6": "#6665D5", "#E69AD8": "#7070DD", "#FFC23D": "#4A86C8", "#FFF3C4": "#FFFFFF", "#6A3E9C": "#8A5AA8", "#4B2A7E": "#6E4690", "#FFC27A": "#FFC27A"},
    "Water Sort": {"#2A1C47": "#281F39", "#120A22": "#281F39", "#4A3770": "#281F39", "#D9C8FF": "#C9C4D4", "#E9DEFF": "#C9C4D4"},
    "Domino": {"#241838": "#3B343D", "#1B5F9E": "#00C2F0", "#2478B8": "#00C2F0", "#12426E": "#0090B4", "#B23A68": "#FF5F57", "#7E2250": "#FF5F57", "#E0608E": "#C4443F",
               "#C93B68": "#FF5E57", "#2C8FC9": "#00C2F0", "#FFC23D": "#FEEECF", "#4A2C00": "#FFFFFF", "#2F1D52": "#23232C", "#A877EC": "#FEEECF", "#5A2E9E": "#FEEECF",
               "#D9C4FF": "#D8C8A8", "#FFF9EC": "#FEEECF", "#F8E9C8": "#FEEECF"},
    "Block Fill": {"#2A1C47": "#28323B", "#160D28": "#28323B", "#554278": "#5E5C5F"},
    "Spades": {"#1D1233": "#1A1D2B", "#120A22": "#1A1D2B", "#8A4FD6": "#874D69", "#35245A": "#262B3E", "#221640": "#262B3E", "#4A3478": "#30364C", "#F1ECFA": "#FFFFFF",
               "#4A2C80": "#262B3E", "#2C7FC0": "#0096C4", "#B93A6A": "#FF5F57", "#2B1D45": "#283939"},
    "Spiderette": {"#1E3560": "#244E6D", "#0F1B36": "#244E6D", "#6B2FB3": "#8045A4", "#372955": "#10283A", "#2B1D45": "#283939"},
    "Spider Solitaire": {"#25164A": "#00743A", "#12092A": "#00743A", "#B93A6A": "#FF5F57", "#372955": "#00401F", "#2B1D45": "#283939"},
    "Yatzy": {"#3A2160": "#A3563F", "#1C0F33": "#A3563F", "#6B4BA8": "#3E454F", "#F6F1FF": "#FDEDD2", "#E8DEFB": "#FEE7BA", "#C9B8EC": "#E0C4A0", "#D8CCF2": "#F8DFC3",
              "#4A2C80": "#424952", "#4A3478": "#F8DFC3", "#8A6BC8": "#3E454F", "#C93B68": "#F2635A", "#1FA77A": "#4CBA5C", "#2F1D52": "#363A42", "#FDFBFF": "#FFFBF3"},
    "Darts": {"#3C2766": "#38627E", "#46307A": "#3F6C8A", "#8A4660": "#AA5A41", "#4E2238": "#AA5A41", "#2A1646": "#71331F", "#8A4FD6": "#1B1B1B", "#1B1030": "#111111",
              "#241838": "#111111", "#FDF4E4": "#FDF7E8", "#E83D55": "#EB3D45", "#14A06A": "#0D9739", "#1D1233": "#372E37", "#8A6BC8": "#372E37", "#FFC23D": "#FFFFFF"},
}


def second(index):
    name, draw = n.GAMES[index][1], n.GAMES[index][4]

    def run():
        CMAP.clear()
        if OLD:
            CMAP.update(HUD)
            CMAP.update(SECOND_MAPS[name])
        if not OLD:
            return draw()
        keep = n.card
        if name == "Spades":
            n.card = lambda c, x, y, w, rank, s="S", back=False, back_colour="": keep(c, x, y, w, rank, s, back, "#00C2F0")
        c = draw()
        n.card = keep
        if name == "Domino":  # original score bar: plum plates, navy goal box
            c.rect(165, 90, 390, 106, "#00C2F0")
            c.rect(265, 91, 190, 30, "#46303A", 12)
            c.text("Easy", 360, 106, 17, "#CEBFC4", "sans")
            for cx, label, value, ink in ((254, "YOU", "15", "#FF5E57"), (466, "BOT", "10", "#00C2F0")):
                c.rect(cx - 80, 120, 160, 60, "#46303A", 18)
                c.text(label, cx - (37 if cx < 360 else -37), 150, 20, ink, "sans")
                c.text(value, cx + (31 if cx < 360 else -31), 150, 38, "#FFFFFF")
            c.rect(312, 120, 96, 72, "#16273A", 18)
            c.text("GOAL", 360, 137, 17, "#AABACC", "sans")
            c.text("150", 360, 166, 32, "#FFFFFF")
        if name == "Yatzy":  # original category tiles: white with slate tags
            u, cy = 43.9, 806
            for k, label in enumerate(["3x", "4x", "3+2", "1-4", "1-5", "5x", "Sum"]):
                x, y = 360 + (3.86 - 2.37) * u, cy - [10.85, 8.23, 5.61, 2.98, .36, -2.26, -4.69][k] * u
                c.rect(x - .99 * u, y - .99 * u, 1.98 * u, 1.98 * u, "#FFFFFF", .4 * u)
                c.text(label, x, y, 28, "#424952")
        return c

    return "%d. %s" % (11 + index, name), run


def after_code():
    """Buttons, headers and (for some games) panels as the code now styles them."""
    Canvas.octagon = lambda self, cx, cy, s, colour, lip=8: kit.gem(self, cx - s / 2, cy - s / 2, s, s - 6, colour, r=s * .29, lip=7)

    def plate(self, x, y, w, h, colour, c=14, lip=7, face=None):
        if GAME in GLOSSED and w > 20 and h > 20 and h < 700:
            kit.gem(self, x, y, w, h, face if face and face.startswith("#") else colour, r=min(c, w / 2, h / 2), lip=max(lip, 5))
        else:
            REAL["plate"](self, x, y, w, h, colour, c, lip, face)

    Canvas.plate = plate
    n.BOARD_HOOK = raised

    def screen(top, bottom, glow=None):
        c = REAL["screen"](top, top if GAME in MOTIF else bottom, None)
        c.body[1:1] = []
        if GAME in MOTIF:
            status = c.body[-3:]
            del c.body[-3:]
            backdrop(c, top)
            c.body.extend(status)
        return c

    n.screen = screen
    n.TOWER_TOP = "#F0AEE0"

    def level_header(c, tier, level):
        kit.gem(c, 206, 120, 308, 78, "#43287A", r=24, lip=8)
        c.poly(f9.chamfered(270, 106, 180, 29, 13), "#FFC23D")
        c.text(tier, 360, 121, 18, "#4A2C00", "sans")
        c.text("Level %d" % level, 360, 172, 42, "#FFFFFF")

    n.level_header = level_header


def sheet(games, name):
    w, h = 300, 672
    out = Image.new("RGB", (5 * (2 * w + 40) + 20, 2 * (h + 90) + 20), "#222222")
    pen = ImageDraw.Draw(out)
    big, small = ImageFont.truetype("arialbd.ttf", 24), ImageFont.truetype("arial.ttf", 17)
    global GAME
    for i, (label, draw) in enumerate(games):
        GAME = label.split(". ", 1)[1]
        x, y = 20 + (i % 5) * (2 * w + 40), 14 + (i // 5) * (h + 90)
        pen.text((x, y), label, fill="white", font=big)
        for k, old in enumerate((True, False)):
            mode(old)
            if not old:
                after_code()
            im = draw().save("ba%d%d" % (i, k), w / 720).resize((w, h), Image.LANCZOS)
            out.paste(im, (x + k * (w + 8), y + 60), im)
            pen.text((x + k * (w + 8), y + 36), "BEFORE (original)" if old else "AFTER (current code)",
                     fill="#FFC23D" if not old else "#BBBBBB", font=small)
        if i % 5 < 4:
            pen.line([(x + 2 * w + 28, y), (x + 2 * w + 28, y + h + 60)], fill="#555555", width=3)
        print(label, flush=True)
    out.save(f9.HERE / name)


if __name__ == "__main__":
    sheet(FIRST, "before-after-screens-1-10.png")
    sheet([second(i) for i in range(10)], "before-after-screens-11-20.png")
