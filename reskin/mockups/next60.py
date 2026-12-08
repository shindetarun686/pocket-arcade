"""Design drawings only (not used by the app): posters and BEFORE / AFTER screens for games 41-60.
BEFORE uses the original colours and piece counts; AFTER keeps the same counts and controls."""
import io
import math
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter

import first9 as f9
from first9 import Scene, light, dark, mix, chamfered
import next10 as n
from next10 import Canvas, icon, suit, flat_canvas, TMP
import next30 as k30
import next40 as k
import newart as na
from next40 import gem, tray, plate, trim, shine, disc, line, stops

GOLD, PINK, SKY, MINT, VIOLET = "#FFC23D", "#FF4F78", "#2FC8F5", "#3FD08A", "#9A63F0"


def p(before, after):
    return before if k.OLD else after


def head(c, kind, *a):
    k.nav(c, restart=kind != "norestart")
    if kind == "versus":
        k.versus(c, "EASY", a[0], a[1])


def level(c, tier, text, pill):
    if k.OLD:
        c.rect(271, 119, 178, 27, pill, 13)
    else:
        gem(c, 206, 120, 308, 86, "#43287A", 24, 8)
        gem(c, 270, 107, 179, 29, GOLD, 13, 3)
    c.text(tier, 360, 122, 17, p("#FFFFFF", "#4A2C00"), "sans")
    c.text(text, 360, 173, 42)


def orb(c, x, y, r, col, depth=7):
    c.circle(x + 2, y + depth, r, "#00000055")
    c.circle(x, y, r, col if k.OLD else c.grad(light(col, .35), dark(col, .22)))
    if not k.OLD:
        shine(c, x, y, r)


def chess_piece(c, kind, x, y, s, white):
    fill = "#FFFFFF" if white else p("#424952", "#3A2260")
    edge = "#1B1B1B" if k.OLD else ("#6A4AA8" if white else "#F0E6FF")
    st = 'stroke="%s" stroke-width="%.1f" stroke-linejoin="round"' % (edge, s * .06)
    if not k.OLD:
        c.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#000000" opacity=".3"/>' % (x + 3, y + s * .44, s * .36, s * .1))
    P = lambda pts: c.poly([(x + a * s, y + b * s) for a, b in pts], fill, st)
    P([(-.34, .42), (-.28, .3), (.28, .3), (.34, .42)])
    if kind == "P":
        P([(-.2, .3), (-.08, -.05), (.08, -.05), (.2, .3)])
        c.circle(x, y - s * .15, s * .15, fill, st)
    elif kind == "R":
        P([(-.22, .3), (-.18, -.14), (-.27, -.14), (-.27, -.38), (-.13, -.38), (-.13, -.27), (-.06, -.27), (-.06, -.38), (.06, -.38), (.06, -.27), (.13, -.27), (.13, -.38), (.27, -.38), (.27, -.14), (.18, -.14), (.22, .3)])
    elif kind == "N":
        P([(-.22, .3), (-.1, .02), (-.3, .06), (-.3, -.08), (-.04, -.4), (.06, -.46), (.1, -.34), (.26, -.18), (.24, .3)])
        c.circle(x - s * .04, y - s * .22, s * .035, edge)
    elif kind == "B":
        P([(-.2, .3), (-.1, .06), (-.18, -.14), (0, -.38), (.18, -.14), (.1, .06), (.2, .3)])
        c.circle(x, y - s * .42, s * .06, fill, st)
    elif kind == "Q":
        P([(-.22, .3), (-.32, -.3), (-.14, -.08), (0, -.4), (.14, -.08), (.32, -.3), (.22, .3)])
    else:
        P([(-.22, .3), (-.3, -.14), (-.06, -.18), (-.06, -.28), (-.13, -.28), (-.13, -.36), (-.06, -.36), (-.06, -.45), (.06, -.45), (.06, -.36), (.13, -.36), (.13, -.28), (.06, -.28), (.06, -.18), (.3, -.14), (.22, .3)])


def board8(c, x, y, cell):
    lt, dk = p(("#F1DCC0", "#BC9774"), ("#F4EEFF", "#9A78D8"))
    if not k.OLD:
        tray(c, x, y, cell * 8, cell * 8, "#2A1650", "#8A5A2E", 16, 30)
    for r in range(8):
        for col in range(8):
            c.rect(x + col * cell, y + r * cell, cell + .5, cell + .5, lt if (r + col) % 2 == 0 else dk)


def chess_screen(puzzle=False):
    c = k.start(p("#414A53", "#414A53") if not puzzle else p("#2F5474", ""), "#241550", "diamonds") if k.OLD else k.start("", "#241550", "diamonds")
    if puzzle:
        k.nav(c, restart=False)
        level(c, "EASY", "Level 1", "#394865")
        c.text("Current Streak: 3", 360, 232, 31, p("#13A1DE", GOLD), "sans")
    else:
        head(c, "versus", 16, 16)
    cell = 84
    x, y = 24, 473 if puzzle else 470
    board8(c, x, y, cell)
    if puzzle:
        pieces = [("K", 4, 0, False), ("R", 0, 0, False), ("P", 3, 1, False), ("P", 5, 1, False), ("P", 6, 1, False), ("N", 4, 4, True), ("Q", 3, 7, True), ("K", 6, 7, True), ("P", 5, 6, True), ("P", 6, 6, True), ("R", 5, 7, True)]
        c.rect(x + 4 * cell, y + 4 * cell, cell, cell, p("#F3986C", "#FFC23D"), 0, 'opacity=".85"')
    else:
        order = "RNBQKBNR"
        pieces = [(ch, i, 0, False) for i, ch in enumerate(order)] + [("P", i, 1, False) for i in range(8)]
        pieces += [("P", i, 6, True) for i in range(8) if i != 4] + [("P", 4, 4, True)] + [(ch, i, 7, True) for i, ch in enumerate(order)]
    for ch, col, r, white in pieces:
        chess_piece(c, ch, x + (col + .5) * cell, y + (r + .5) * cell, cell * .86, white)
    if puzzle:
        for cx, kind in ((150, "back"), (570, "restart")):
            if k.OLD:
                c.rect(cx - 60, 1290, 120, 90, "#50616A", 20)
            else:
                gem(c, cx - 60, 1290, 120, 90, "#5C3AA8", 22, 8)
            icon(c, kind, cx, 1335, 36, "#FFFFFF")
    else:
        k.power(c, 360, 1440, "undo", "Undo")
    return c


def checkers_screen():
    c = k.start("#414A53", "#241550", "diamonds")
    head(c, "versus", 12, 12)
    cell, x, y = 84, 24, 470
    board8(c, x, y, cell)
    for r in (0, 1, 2, 5, 6, 7):
        for col in range(8):
            if (r + col) % 2 == 1:
                cx, cy = x + (col + .5) * cell, y + (r + .5) * cell
                base = ("#424952" if r < 3 else "#FFFFFF") if k.OLD else ("#3A2260" if r < 3 else "#FFD66B")
                orb(c, cx, cy, cell * .38, base, 6)
                c.circle(cx, cy, cell * .22, "none", 'stroke="%s" stroke-width="4" opacity=".45"' % ("#FFFFFF" if r < 3 else "#7A4A00"))
    return c


BALLS = ["R", "B", "R", "B", "K", "R", "B", "R", "B", "R", "B", "R", "B", "R", "B"]


def pool_screen():
    c = k.start("#7D7D7D", "#1F1648", "dots")
    head(c, "versus", 0, 0)
    x, y, w, h = 130, 250, 460, 1300
    if k.OLD:
        c.rect(x - 52, y - 40, w + 104, h + 80, "#93523D", 50)
        c.rect(x - 14, y - 6, w + 28, h + 12, "#08A444", 20)
    else:
        tray(c, x - 14, y - 6, w + 28, h + 12, "#17806A", "#8A4A2E", 40, 66)
    c.rect(x, y, w, h, p("#3D9A49", "#1F9A82"))
    if not k.OLD:
        c.glow(360, 700, 250, 520, "#9FFFE0", .22)
    for px, py in ((x, y), (x + w, y), (x, y + h / 2), (x + w, y + h / 2), (x, y + h), (x + w, y + h)):
        c.circle(px, py, 30, "#0C0A12", "" if k.OLD else 'stroke="#FFC23D" stroke-width="5"')
    i = 0
    for row in range(5):
        for j in range(row + 1):
            col = {"R": p("#E84C46", PINK), "B": p("#2888D6", SKY), "K": "#171420"}[BALLS[i]]
            bx, by = 360 + (j - row / 2) * 48, 640 - row * 42
            orb(c, bx, by, 23, col, 5)
            c.circle(bx, by, 9, "#FFFFFF")
            i += 1
    orb(c, 360, 1160, 23, "#FFF0CE", 5)
    line(c, (360, 1200), (360, 1520), p("#C99B62", "#E0A85A"), 16, not k.OLD)
    line(c, (360, 1200), (360, 1214), "#2888D6", 16, False)
    return c


def sprite(name):
    return Image.open(f9.HERE.parent.parent / "Assets/Resources/ReferenceUI" / (name + ".png")).convert("RGBA")


def memory_screen():
    c = k.start("#E2936C", "#3D1650", "tiles")
    head(c, "versus", 2, 1)
    w, h, gap = 150, 150, 18
    shown = {5: "M_Icon_01", 9: "M_Icon_02"}
    back = sprite("M_Icon_Background")
    for i in range(14):                      # Easy deals 14 cards
        col, row = (i % 4, i // 4) if i < 12 else (i - 12 + 1, 3)
        x, y = 33 + col * (w + gap), 480 + row * (h + gap)
        if k.OLD:
            c.rect(x, y + 6, w, h, "#00000033", 18)
            c.rect(x, y, w, h, "#FFFFFF", 18)
            if i not in shown:
                embed(c, back, x + 10, y + 10, w - 20, h - 20)
        else:
            gem(c, x, y, w, h, "#FBF8FF" if i in shown else "#8A4FD6", 26, 9)
            if i not in shown:
                trim(c, x, y, w, h, 26, 10)
                c.poly([(x + 75, y + 40), (x + 108, y + 75), (x + 75, y + 110), (x + 42, y + 75)], GOLD)
        if i in shown:
            if k.OLD:
                embed(c, sprite(shown[i]), x + 14, y + 14, w - 28, h - 28)
            else:
                na.memory_icon(c, "moon" if i == 5 else "leaf", x + 14, y + 14, w - 28)
    return c


def sliding_screen():
    c = k.start("#305873", "#24195A", "tiles")
    k.nav(c)
    level(c, "EASY", "Level 1", "#243F54")
    x, y, side = 40, 440, 640
    if k.OLD:
        c.rect(x - 14, y - 14, side + 28, side + 28, "#2B3136", 20)
    else:
        tray(c, x, y, side, side, "#1A0F3A", "#7B52C0", 18, 36)
    cell = side / 3
    picture = sprite("SlidingPuzzle_Image_1")
    pw, ph = picture.width / 3, picture.height / 3
    for i, tile in enumerate((2, 4, 6, 8, 1, 3, 5, 7)):
        col, row = i % 3, i // 3
        tx, ty, s = x + col * cell + 4, y + row * cell + 4, cell - 8
        sc, sr = (tile - 1) % 3, (tile - 1) // 3
        if k.OLD:
            embed(c, picture.crop((int(sc * pw), int(sr * ph), int((sc + 1) * pw), int((sr + 1) * ph))), tx, ty, s, s)
            digit = sprite("Numbers_%d" % tile)            # the app tints these digits dark
            ink = Image.new("RGBA", digit.size, "#3B3941")
            ink.putalpha(digit.getchannel("A"))
            embed(c, ink, tx + s * .11, ty + s * .665, s * .26 * ink.width / ink.height, s * .26)
        else:
            gem(c, tx, ty, s, s, "#FBF8FF", 22, 9)
            clip = "tile%d" % tile
            inner = s - 14
            c.add('<clipPath id="%s"><rect x="%.1f" y="%.1f" width="%.1f" height="%.1f" rx="14"/></clipPath><g clip-path="url(#%s)">' % (clip, tx + 7, ty + 7, inner, inner, clip))
            na.picture(c, tx + 7 - sc * inner, ty + 7 - sr * inner, inner * 3)
            c.add("</g>")
            c.circle(tx + 42, ty + s - 42, 27, "#43287A")
            c.text(str(tile), tx + 42, ty + s - 42, 36)
    k.power(c, 360, 1300, "bulb", "Hint", badge=1)
    return c


def pingpong_screen():
    c = k.start("#FBCF6E", "#2A1860", "dots")
    head(c, "versus", 2, 3)
    x, y, w, h = 80, 270, 560, 1220
    if k.OLD:
        c.rect(x - 12, y - 12, w + 24, h + 24, "#1B1B1B", 16)
        c.rect(x, y, w, h, "#76CA3E", 8)
    else:
        tray(c, x, y, w, h, "#178A74", "#6B46B8", 18, 34)
        c.glow(360, 880, 300, 560, "#A8FFE8", .2)
    c.rect(356, y, 8, h, "#FFFFFF", 0, 'opacity=".9"')
    c.rect(x, y + h / 2 - 6, w, 12, p("#1B1B1B", "#F4EEFF"))
    for cx, cy, col in ((250, 390, p("#FF5F57", PINK)), (450, 1360, p("#00D0FF", SKY))):
        line(c, (cx, cy), (cx + 40, cy + 60), p("#1B1B1B", "#8A5A2E"), 24, not k.OLD)
        orb(c, cx, cy, 62, col, 9)
    orb(c, 392, 872, 22, "#FFD21E", 8)
    return c


def wood_screen():
    c = k.start("#7D535F", "#3A1D36", "tiles")
    k.nav(c)
    k.mode_pills(c, "EASY MODE", "SCORE", "64", "ALL TIME", "210", "#4B2F3D", "#36C7B5")
    x, y, side = 36, 330, 648
    cell = side / 9
    if k.OLD:
        c.rect(x - 14, y - 14, side + 28, side + 28, "#FFAC78", 18)
        c.rect(x, y, side, side, "#A4593F", 8)
    else:
        tray(c, x, y, side, side, "#4A2018", "#C87A3A", 18, 34)
    filled = {(0, 8), (1, 8), (2, 8), (2, 7), (4, 4), (5, 4), (6, 4), (7, 8), (8, 8), (8, 7), (8, 6), (3, 8)}
    for r in range(9):
        for col in range(9):
            box = (r // 3 + col // 3) % 2
            c.rect(x + col * cell + 2, y + r * cell + 2, cell - 4, cell - 4, p("#954931" if box else "#783823", "#6E3426" if box else "#5A281E"), 6)
            if (col, r) in filled:
                if k.OLD:
                    c.rect(x + col * cell + 2, y + r * cell + 2, cell - 4, cell - 4, "#FFC578", 6)
                else:
                    gem(c, x + col * cell + 3, y + r * cell + 2, cell - 6, cell - 9, "#FFB45A", 14, 6)
    for cx, shape in ((140, ((0, 0), (1, 0), (2, 0))), (360, ((0, 0), (0, 1), (1, 1))), (590, ((0, 0), (1, 0), (0, 1), (1, 1)))):
        for a, b in shape:
            tx, ty = cx - 60 + a * 44, 1080 + b * 44
            if k.OLD:
                c.rect(tx, ty, 42, 42, "#FFC578", 6)
            else:
                gem(c, tx, ty, 42, 40, "#FFB45A", 10, 6)
    for cx, kind, label in ((199, "undo", "Undo"), (360, "restart", "Reshuffle"), (521, "bulb", "Hint")):
        k.power(c, cx, 1400, kind, label, badge=3)
    return c


def dots_screen():
    c = k.start("#E1D2FD", "#EDE6FF", "diamonds", "#424952", True)
    if not k.OLD:
        for cx in (66, 654):
            c.octagon(cx, 160, 108, "#8A5FD0", lip=7)
    head(c, "versus", 1, 1)
    x, y, step = 80, 540, 112
    if not k.OLD:
        tray(c, x - 30, y - 30, step * 5 + 60, step * 5 + 60, "#FFFFFF", "#8A5FD0", 14, 30)
    red, blue = p("#FF746D", PINK), p("#0DD1FF", SKY)
    for col, row, who in ((0, 0, red), (3, 2, blue)):
        gem(c, x + col * step + 8, y + row * step + 8, step - 16, step - 16, who, 18, 5) if not k.OLD else c.rect(x + col * step, y + row * step, step, step, who)
    for (a, b), col in (((0, 0, 1, 0), red), ((0, 1, 1, 1), red)), (((0, 0, 0, 1), red), ((1, 0, 1, 1), red)):
        pass
    edges = [(0, 0, 1, 0, red), (0, 1, 1, 1, red), (0, 0, 0, 1, red), (1, 0, 1, 1, red), (3, 2, 4, 2, blue), (3, 3, 4, 3, blue), (3, 2, 3, 3, blue), (4, 2, 4, 3, blue), (2, 4, 3, 4, red), (1, 3, 1, 4, blue)]
    for x0, y0, x1, y1, col in edges:
        line(c, (x + x0 * step, y + y0 * step), (x + x1 * step, y + y1 * step), col, 16, not k.OLD)
    for row in range(6):                      # 5 x 5 boxes
        for col in range(6):
            orb(c, x + col * step, y + row * step, 17, p("#434343", "#4A2C86"), 5)
    return c


def mancala_screen():
    c = k.start("#424952", "#2B1758", "dots")
    head(c, "versus", 0, 0)
    x, y, w, h = 150, 250, 420, 1280
    if k.OLD:
        c.rect(x, y, w, h, "#FFC477", 90, 'stroke="#F1AD55" stroke-width="16"')
    else:
        tray(c, x + 18, y + 18, w - 36, h - 36, "#E0A45E", "#9A5A2A", 22, 90)
    rnd = random.Random(7)

    def stones(cx, cy, count, spread):
        for i in range(count):
            a, r = i * 2.4, spread * math.sqrt((i + .5) / max(count, 4))
            orb(c, cx + r * math.cos(a), cy + r * math.sin(a), 15, p("#FFE9BD", ("#FF4F78", "#2FC8F5", "#3FD08A", "#9A63F0")[i % 4]), 4)

    for cy, col in ((y + 110, p("#00C2F0", "#1C6E9A")), (y + h - 110, p("#FF5F57", "#9A2A50"))):
        c.rect(x + 50, cy - 70, w - 100, 140, col, 66)
        c.text("0", 360, cy, 52)
    for row in range(6):
        for side, col, num in ((0, p("#FF5F57", "#8A4A22"), 1), (1, p("#00C2F0", "#8A4A22"), 1)):
            cx, cy = x + 110 + side * 200, y + 270 + row * 150
            c.circle(cx, cy, 64, col, "" if k.OLD else 'stroke="#FFD98A" stroke-width="5"')
            stones(cx, cy, 4, 40)             # 6 pits a side, 4 stones each
            c.text("4", cx + (-92 if side == 0 else 92), cy, 36, p("#BE6227", "#5A2A06"))
    return c


def star(c, x, y, r, fill):
    c.poly([(x + (r if i % 2 == 0 else r * .45) * math.cos(-math.pi / 2 + i * math.pi / 5), y + (r if i % 2 == 0 else r * .45) * math.sin(-math.pi / 2 + i * math.pi / 5)) for i in range(10)], fill)


def soccer_screen():
    c = k.start("#51B144", "#123F36", "diamonds")
    x, y, w, h = 40, 270, 640, 1260
    if not k.OLD:
        tray(c, x, y, w, h, "#2E9A52", "#6B46B8", 16, 30)
    for i in range(10):
        c.rect(x, y + i * h / 10, w, h / 10, p("#51B144" if i % 2 else "#4DA741", "#35A85C" if i % 2 else "#2E9A52"))
    if not k.OLD:
        c.glow(360, 900, 340, 600, "#D8FFE0", .22)
    for gy, col in ((y - 20, p("#FF5F57", PINK)), (y + h - 40, p("#00C2F0", SKY))):
        c.rect(240, gy, 240, 60, col, 10, 'stroke="#FFFFFF" stroke-width="6"')
    c.rect(x, y + h / 2 - 3, w, 6, "#FFFFFF", 0, 'opacity=".8"')
    c.circle(360, y + h / 2, 100, "none", 'stroke="#FFFFFF" stroke-width="6" opacity=".8"')
    for top, col in ((True, p("#FF5F57", PINK)), (False, p("#00C2F0", SKY))):
        for px, py in ((360, 120), (200, 260), (520, 260), (250, 430), (470, 430)):   # 5 a side
            cy = y + py if top else y + h - py
            orb(c, px, cy, 52, col, 9)
            star(c, px, cy, 26, "#FFFFFF")
    orb(c, 360, y + h / 2, 30, "#FFFFFF", 7)
    star(c, 360, y + h / 2, 15, "#1B1430")
    head(c, "versus", 0, 0)
    return c


def target(c, x, y, r):
    for i, col in enumerate(("#FFFFFF", p("#424952", "#3A2260"), p("#00C2F0", SKY), p("#FF5F57", PINK), p("#FFBF2F", GOLD))):
        c.circle(x, y, r * (1 - i * .19), col)


def tree(c, x, y, s, col):
    c.rect(x - 8 * s, y, 16 * s, 70 * s, p("#B5745E", "#3A1E50"))
    for dx, dy, r in ((0, -10, 46), (-34, 10, 32), (34, 10, 32)):
        c.circle(x + dx * s, y + dy * s, r * s, col)


def archery_screen():
    c = k.start("#D8FDFD", "#3A2272", "dots", "#424952", True) if k.OLD else Canvas(720, 1612)
    if not k.OLD:
        c.rect(0, 0, 720, 900, c.grad("#2A1660", "#F08A9A"))
        c.glow(360, 760, 460, 280, "#FFD98A", .85)
        c.text("9:41", 40, 38, 26, "#FFFFFF", "sans", "start")
    for x, s in ((80, 1.4), (200, 1.0), (560, 1.1), (660, 1.5)):
        tree(c, x, 760, s, p("#59C36A", "#2E6A62"))
    c.rect(0, 860, 720, 752, p("#76CA3E", c.grad("#3E9A66", "#14463C")))
    for a, b in (((300, 860), (110, 1612)), ((420, 860), (610, 1612))):
        line(c, a, b, "#FFFFFF", 8, False)
    for x in (258, 462):
        c.rect(x - 12, 940, 24, 90, p("#8A5A3A", "#7A3E22"))
    if k.OLD:
        c.rect(200, 640, 320, 320, "#93523D", 20)
    else:
        gem(c, 200, 640, 320, 320, "#A85A34", 34, 14)
        trim(c, 200, 640, 320, 320, 34, 12)
    target(c, 360, 800, 138)
    line(c, (360, 1560), (360, 1220), p("#C99B62", "#F4EEFF"), 14, not k.OLD)
    c.poly([(360, 1176), (336, 1236), (384, 1236)], p("#424952", GOLD))
    for s in (-1, 1):
        c.poly([(360, 1520), (360 + s * 44, 1576), (360, 1560)], p("#FF5F57", PINK))
    head(c, "versus", 0, 0)
    return c


def word_screen():
    c = k.start("#935B98", "#0F3E4A", "tiles")
    k.nav(c, restart=False)
    level(c, "EASY", "Level 1", "#6E4274")
    t = 96
    if not k.OLD:
        tray(c, 120, 300, 480, 288, "#0A2A36", "#2FA6A0", 14, 30)
    cells = {(0, 0): "W", (1, 0): "I", (2, 0): "N", (2, 1): "", (2, 2): "", (3, 2): "", (4, 2): "", (0, 1): "", (0, 2): ""}
    for (col, row), ch in cells.items():
        x, y = 120 + col * t, 300 + row * t
        if k.OLD:
            c.rect(x + 4, y + 4, t - 8, t - 8, "#FFFFFF", 14)
        else:
            gem(c, x + 4, y + 4, t - 8, t - 12, "#FF7A59" if ch else "#EAFBF8", 22, 7)
        if ch:
            c.text(ch, x + t / 2, y + t / 2, 54, p("#424952", "#FFFFFF"))
    if k.OLD:
        c.circle(360, 1150, 232, "#CE8AAA")
    else:
        c.octagon(360, 1150, 484, "#2FA6A0", lip=12)
        c.octagon(360, 1150, 456, "#0A2A36", lip=0)
        c.octagon(360, 1150, 150, "#17606A", lip=0)
    pts = {ch: (360 + 160 * math.cos(math.radians(a)), 1150 - 160 * math.sin(math.radians(a))) for ch, a in zip("IRNOW", (90, 18, -54, -126, 162))}
    for a, b in (("W", "I"), ("I", "N")):
        line(c, pts[a], pts[b], p("#FFBF2F", "#FF7A59"), 18, False)
    for ch, (x, y) in pts.items():
        on = ch in "WIN"
        if k.OLD:
            if on:
                orb(c, x, y, 52, "#FFBF2F", 6)
            c.text(ch, x, y, 60, "#433A4D")
        else:
            c.octagon(x, y, 108, "#FF7A59" if on else "#EAFBF8", lip=7)
            c.text(ch, x, y, 60, "#FFFFFF" if on else "#0F3E4A")
    for cx, kind, label in ((70, "restart", "Reshuffle"), (650, "bulb", "Hint")):
        k.power(c, cx, 1450, kind, label, old="#DE669E", badge=1 if kind == "bulb" else None)
    return c


def fruit(c, x, y, r, col, melon=False):
    c.circle(x + 3, y + r * .14, r, "#00000044")
    c.circle(x, y, r, col if k.OLD else c.grad(light(col, .3), dark(col, .2)), 'stroke="%s" stroke-width="%.1f"' % (dark(col, .45), max(2, r * .07)))
    if melon:
        for dx in (-.55, -.18, .2, .56):
            c.path("M%.1f %.1fq%.1f %.1f 0 %.1f" % (x + dx * r, y - r * .78, r * .22, r * .78, r * 1.56), extra='stroke="%s" stroke-width="%.1f" fill="none"' % (dark(col, .3), r * .1))
    for s in (-1, 1):
        c.circle(x + s * r * .3, y - r * .06, r * .09, "#1B1430")
    c.path("M%.1f %.1fq%.1f %.1f %.1f 0" % (x - r * .2, y + r * .22, r * .2, r * .24, r * .4), extra='stroke="#1B1430" stroke-width="%.1f" fill="none" stroke-linecap="round"' % max(2, r * .07))
    if not k.OLD:
        shine(c, x, y, r * .9)


def fruit_screen():
    c = k.start("#C0DDBE", "#1F4A52", "dots", "#424952")
    k.nav(c)
    k.mode_pills(c, "EASY MODE", "SCORE", "42", "ALL TIME", "318", "#7CAA7A" if k.OLD else "#43287A", "#36C7B5")
    x, y, w, h = 60, 400, 600, 880
    if k.OLD:
        c.rect(x - 20, y, w + 40, h + 20, "#CA6442", 30)
    else:
        tray(c, x, y, w, h, "#2A1650", "#C0663A", 20, 40)
    c.rect(x, y, w, h, p("#FFEAB0", c.grad("#F8F0FF", "#E4D6FF")), 6)
    c.rect(x, y + 120, w, 6, p("#E37A58", "#F0508A"), 0, 'stroke-dasharray="20 14"')
    for fx, fy, r, col, m in ((190, 1150, 125, "#3FB04A", True), (440, 1180, 96, "#FF9F2E", False), (590, 1210, 66, "#EE3B4E", False), (390, 1030, 52, "#FFD21E", False), (540, 1090, 40, "#9A63F0", False), (330, 1220, 44, "#3F7BE0", False), (360, 470, 40, "#EE3B4E", False)):
        fruit(c, fx, fy, r, col, m)
    for cx, kind, label in ((199, "restart", "Broom"), (360, "undo", "Undo"), (521, "bulb", "Hint")):
        k.power(c, cx, 1430, kind, label, old="#DE669E", badge=1)
    return c


def basketball(c, x, y, r):
    orb(c, x, y, r, p("#FF8B36", "#FF8A2E"), 8)
    st = 'stroke="#3A1400" stroke-width="%.1f" fill="none"' % (r * .08)
    c.circle(x, y, r, "none", st)
    for d in ("M%.1f %.1fh%.1f" % (x - r, y, 2 * r), "M%.1f %.1fv%.1f" % (x, y - r, 2 * r),
              "M%.1f %.1fq%.1f %.1f 0 %.1f" % (x - r * .6, y - r * .8, r * .55, r * .8, r * 1.6), "M%.1f %.1fq%.1f %.1f 0 %.1f" % (x + r * .6, y - r * .8, -r * .55, r * .8, r * 1.6)):
        c.path(d, extra=st)


def hoop(c, x, y, rx, col):
    for dy, colour, wd in ((7, "#00000044", 26), (0, col, 24), (-5, light(col, .35), 7)):
        c.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="none" stroke="%s" stroke-width="%d" %s/>' % (x, y + dy, rx, rx * .28, colour[:7], wd, 'stroke-opacity=".3"' if len(colour) > 7 else ""))


def flappy_screen():
    c = Canvas(720, 1612)
    if k.OLD:
        c.rect(0, 0, 720, 1612, "#E3E0C4")
    else:
        c.rect(0, 0, 720, 1612, c.grad("#27155C", "#F5917A"))
        c.glow(360, 1330, 520, 320, "#FFE0A0", .8)
    for x, y, s in ((110, 420, 1.0), (560, 300, .8), (590, 960, 1.2), (130, 1060, .7)):
        for dx, r in ((-60, 40), (0, 60), (62, 36)):
            c.circle(x + dx * s, y, r * s, p("#F1EFD9", "#FFFFFF"), 'opacity="%s"' % p("1", ".18"))
    c.path("M0 1360Q180 1280 360 1360T720 1340V1612H0Z", p("#D3CAA5", "#6A2E66"))
    c.rect(0, 1470, 720, 142, p("#93462E", "#331A4E"))
    hoop(c, 470, 800, 110, p("#FF5F57", PINK))
    hoop(c, 720, 560, 96, p("#00C2F0", SKY))
    basketball(c, 260, 740, 66)
    for dx, dy in ((0, 0), (14, 24), (22, 48)):
        c.add('<ellipse cx="%d" cy="%d" rx="46" ry="17" fill="#FFFFFF" stroke="#2F1D52" stroke-width="5" transform="rotate(-20 %d %d)"/>' % (185 + dx, 700 + dy, 185 + dx, 700 + dy))
    c.text("9:41", 40, 38, 26, p("#424952", "#FFFFFF"), "sans", "start")
    k.nav(c)
    k.mode_pills(c, "EASY MODE", "SCORE", "6", "ALL TIME", "19", "#6B2E1D" if k.OLD else "#43287A", "#36C7B5")
    return c


def ship(c, x, y, length, vertical, col):
    w, h = (62, length * 74 - 10) if vertical else (length * 74 - 10, 62)
    if k.OLD:
        c.rect(x, y, w, h, col, 30)
    else:
        gem(c, x, y, w, h, col, 36, 9)
    for i in range(length - 1):
        c.circle(x + (31 if vertical else 56 + i * 74), y + (56 + i * 74 if vertical else 31), 13, "#2F1D52", 'opacity=".75"')


def sea_screen():
    c = k.start("#404A64", "#0E2A52", "diamonds")
    k.nav(c)
    k.versus(c, "EASY", 0, 0)
    cell = 74
    x = 360 - cell * 9 / 2
    for y in (270, 900):                       # two 9 x 7 grids
        if k.OLD:
            c.rect(x, y, cell * 9, cell * 7, "#305874")
        else:
            tray(c, x, y, cell * 9, cell * 7, "#12447A", "#4A62C0", 12, 24)
            c.glow(360, y + cell * 3.5, 300, 240, "#7FE0FF", .25)
        for i in range(10):
            c.rect(x + i * cell - 1, y, 2, cell * 7, p("#00B4E0", "#6FD0FF"), 0, 'opacity=".55"')
        for i in range(8):
            c.rect(x, y + i * cell - 1, cell * 9, 2, p("#00B4E0", "#6FD0FF"), 0, 'opacity=".55"')
    for col, row, length, vert in ((0, 0, 2, False), (3, 1, 3, False), (7, 1, 3, True), (1, 3, 4, False), (0, 5, 5, False)):
        ship(c, x + col * cell + 6, 900 + row * cell + 6, length, vert, p("#E8645A", "#8A6AE0"))
    for col, row, hit in ((2, 1, False), (5, 3, True), (6, 3, True), (3, 5, False)):
        cx, cy = x + (col + .5) * cell, 270 + (row + .5) * cell
        if hit:
            orb(c, cx, cy, 24, p("#E0443C", "#FF6A3C"), 4)
        else:
            for s in (-1, 1):
                line(c, (cx - 18, cy - 18 * s), (cx + 18, cy + 18 * s), p("#00C2F0", "#BDEBFF"), 10, False)
    return c


def sand_screen():
    c = k.start("#2D2F37", "#1D1448", "dots")
    k.nav(c)
    k.mode_pills(c, "EASY MODE", "SCORE", "120", "ALL TIME", "860", "#1E2026" if k.OLD else "#43287A", "#36C7B5")
    x, y, w, h = 40, 300, 520, 1180
    if k.OLD:
        c.rect(x - 14, y - 14, w + 28, h + 28, "#2C3E73", 20)
    else:
        tray(c, x, y, w, h, "#171A4A", "#5B4AC0", 18, 34)
    c.rect(x, y, w, h, p("#2C365D", c.grad("#1E1C58", "#10102E")))
    c.rect(x, y + 190, w, 4, "#B5F4F2", 0, 'stroke-dasharray="16 12"')
    rnd = random.Random(4)
    for col, top_at, left, right in (("#FF0A62", 900, 40, 330), ("#FFDD00", 980, 260, 560), ("#6B22E8", 1180, 130, 460)):
        mid, base = (left + right) / 2, y + h
        yy = top_at
        while yy < base:
            half = min((yy - top_at) * .9 + 18, (right - left) / 2)
            xx = mid - half
            while xx < mid + half:
                shade = rnd.random()
                c.rect(xx, yy, 20, 20, mix(col, "#FFFFFF", shade * .22) if not k.OLD else mix(col, "#FFFFFF", shade * .12))
                xx += 20
            yy += 20
    for a, b in ((0, 0), (1, 0), (1, 1), (2, 1)):
        c.rect(220 + a * 60, 380 + b * 60, 60, 60, p("#FF0A62", c.grad("#FF6A9A", "#E0004E")), 0)
    for i, (kind, label) in enumerate((("bulb", ""), ("restart", ""), ("column", ""), ("undo", ""))):
        k.power(c, 640, 640 + i * 190, kind, label, 100, "#DE669E", badge=1)
    return c


def embed(c, im, x, y, w, h=None):
    """Places a picture in a drawing. Used only for BEFORE pictures and for our own new posters."""
    import base64
    h = h or w * im.height / im.width
    buf = io.BytesIO()
    im.save(buf, "PNG")
    c.add('<image x="%.1f" y="%.1f" width="%.1f" height="%.1f" preserveAspectRatio="none" xlink:href="data:image/png;base64,%s" xmlns:xlink="http://www.w3.org/1999/xlink"/>' % (x, y, w, h, base64.b64encode(buf.getvalue()).decode()))


# (animal, centre x, height of its feet) for a small stack on the platform
STACK = (("Elephant", 250, 1300), ("Turtle", 480, 1300), ("Panda", 450, 1200), ("Camel", 270, 1108), ("Koala", 470, 1030), ("Seal", 290, 920))


def animal_screen():
    c = k.start("#00C2F0", "#25306E", "dots")
    if not k.OLD:
        c.glow(360, 900, 420, 520, "#9FE8FF", .45)
    k.nav(c)
    k.mode_pills(c, "EASY MODE", "SCORE", "5", "ALL TIME", "14", "#0E6C8C" if k.OLD else "#43287A", "#36C7B5")
    if k.OLD:
        c.rect(110, 1300, 500, 46, "#76CA3E", 20, 'stroke="#1B1B1B" stroke-width="8"')
        tones = {"Elephant": "#9C9C9C", "Turtle": "#499878", "Panda": "#F7F9F8", "Camel": "#F7A900", "Koala": "#A3B8BB", "Seal": "#1398E2"}
        for name, x, foot in STACK:                     # the app's present animals: flat shapes, black outline
            parts, _, eye = na.ANIMALS[name]
            low = min(q[1] for part in parts for q in part)
            mid = (min(q[0] for part in parts for q in part) + max(q[0] for part in parts for q in part)) / 2
            at = lambda q: (x + (q[0] - mid) * 130, foot - (q[1] - low) * 130)
            for part in parts:
                c.poly([at(q) for q in part], tones[name], 'stroke="#000000" stroke-width="7"')
            c.circle(*at(eye), 6, "#000000")
    else:
        gem(c, 110, 1300, 500, 56, "#3FC47E", 28, 16)
        c.add('<ellipse cx="360" cy="1420" rx="300" ry="34" fill="#000000" opacity=".3"/>')
        for name, x, foot in STACK:
            na.animal(c, name, x, foot, 130)
    return c


def snakes_screen():
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, p("#2D2F37", "#1A1040"))
    rnd = random.Random(11)
    for row in range(22):
        for col in range(10):
            x, y = col * 80 + (40 if row % 2 else 0), row * 76
            c.poly([(x + 36 * math.cos(i * math.pi / 3), y + 36 * math.sin(i * math.pi / 3)) for i in range(6)], p("#32353F", "#241858"))
    if not k.OLD:
        c.glow(360, 806, 500, 700, "#7A4CE0", .3)

    def worm(points, col, r, hue=False):
        pts = []
        for (ax, ay), (bx, by) in zip(points, points[1:]):
            d = max(1, int(math.hypot(bx - ax, by - ay) / (r * .55)))
            pts += [(ax + (bx - ax) * i / d, ay + (by - ay) * i / d) for i in range(d)]
        rainbow = ["#FF4F78", "#FF9F2E", "#FFD21E", "#3FD08A", "#2FC8F5", "#9A63F0"]
        for i in range(len(pts) - 1, -1, -1):
            x, y = pts[i]
            cc = rainbow[(i // 2) % 6] if hue else col
            if not k.OLD:
                c.circle(x, y, r * 1.45, cc, 'opacity=".12"')
            c.circle(x, y, r, c.grad(light(cc, .3), dark(cc, .22)))
        x, y = pts[0]
        for s in (-1, 1):
            c.circle(x + s * r * .45, y - r * .2, r * .36, "#FFFFFF")
            c.circle(x + s * r * .45, y - r * .26, r * .17, "#14101E")

    worm([(380, 820), (300, 940), (160, 980), (90, 1130), (200, 1300)], "#A8E040", 40, True)
    worm([(560, 520), (640, 400), (560, 260), (400, 300), (290, 240)], "#2F8CF0", 34)
    worm([(560, 1250), (640, 1380), (520, 1500)], "#E040C8", 30)
    for i in range(40):
        col = ["#FFD21E", "#3FD08A", "#FF4F78", "#2FC8F5"][i % 4]
        x, y = rnd.randint(20, 700), rnd.randint(230, 1580)
        c.glow(x, y, 22, 22, col, .7)
        c.circle(x, y, 6, col)
    c.text("9:41", 40, 38, 26, "#FFFFFF", "sans", "start")
    k.nav(c, restart=False)
    k.mode_pills(c, "EASY MODE", "LENGTH", "12", "ALL TIME", "86", "#1B1D24" if k.OLD else "#43287A", "#36C7B5")
    return c


def cutout(im, tol=40):
    im = im.convert("RGBA")
    key = im.getpixel((3, im.height // 2))[:3]
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if abs(r - key[0]) + abs(g - key[1]) + abs(b - key[2]) < tol:
                px[x, y] = (r, g, b, 0)
    return im


def old_face(i):
    boxes = ((88, 268, 232, 456), (242, 268, 380, 456), (400, 268, 532, 456), (88, 476, 232, 646), (242, 476, 380, 646), (400, 476, 532, 646))
    return cutout(f9.original_poster("145_GUESS_THE_PERSON").crop(boxes[i % 6]), 75)


def guess_screen():
    c = k.start("#935B98", "#3A1B60", "tiles")
    k.nav(c)
    level(c, "EASY", "Your turn", "#34383D")
    for i in range(30):                        # 5 x 6 cards
        col, row = i % 5, i // 5
        x, y = 22 + col * 138, 250 + row * 178
        if k.OLD:
            c.rect(x, y + 6, 124, 164, "#9C9C9C", 14)
            c.rect(x, y, 124, 164, "#FFFFFF", 14)
            c.rect(x, y + 124, 124, 40, "#34383D", 10)
        else:
            gem(c, x, y, 124, 164, "#F7F2FF", 20, 8)
            plate(c, x + 6, y + 6, 112, 114, ("#FFD9E4", "#D9ECFF", "#E4FFD9", "#FFF0C8")[i % 4], 16)
            plate(c, x + 6, y + 126, 112, 32, "#43287A", 12)
        if k.OLD:
            embed(c, old_face(i), x + 12, y + 14, 100, 106)     # BEFORE only: the original look
        else:
            na.face(c, i, x + 12, y + 14, 100)
        c.text(na.PEOPLE[i][0], x + 62, y + 143, 22, "#FFFFFF", "sans")
    for cx, text, col in ((200, "ASK", p("#44AB58", "#2FBE7A")), (520, "GUESS", p("#FE5E57", PINK))):
        if k.OLD:
            c.rect(cx - 140, 1380, 280, 96, col, 24)
        else:
            gem(c, cx - 140, 1380, 280, 96, col, 30, 9)
        c.text(text, cx, 1428, 42)
    return c


# ---- posters: one large subject each, filling the card below the title --------------------------
sparks = k30.sparks


def art(top, bottom, glow, rays=False):
    s = Scene(top, bottom, glow)
    c = flat_canvas(s)
    if rays:
        for i in range(14):
            a = i * math.pi / 7
            c.poly([(150, 262), (150 + 300 * math.cos(a), 262 + 300 * math.sin(a)), (150 + 300 * math.cos(a + .2), 262 + 300 * math.sin(a + .2))], "#FFFFFF", 'opacity=".08"')
    return s, c


def after_mode(fn):
    def run(*a):
        k.OLD = False
        return fn(*a)
    return run


def p_chess(puzzle=False):
    s, c = art("#C8703A", "#3A1430", "#FFD0A0", True) if not puzzle else art("#3A7AC8", "#10143E", "#A8D8FF", True)
    for r in range(3):
        for col in range(5):
            x, y = -22 + col * 70 + r * 6, 296 + r * 34
            c.poly([(x, y), (x + 70, y), (x + 76, y + 34), (x + 6, y + 34)], "#F4EEFF" if (r + col) % 2 else "#8A5FD0")
    if puzzle:
        for a, b in (((150, 270), (62, 176)), ((150, 270), (250, 200))):
            line(c, a, b, "#FF4F78", 17, True)
            ang = math.atan2(b[1] - a[1], b[0] - a[0])
            c.poly([(b[0] + 20 * math.cos(ang), b[1] + 20 * math.sin(ang)), (b[0] + 18 * math.cos(ang + 2.4), b[1] + 18 * math.sin(ang + 2.4)), (b[0] + 18 * math.cos(ang - 2.4), b[1] + 18 * math.sin(ang - 2.4))], "#FF4F78", 'stroke="#FFFFFF" stroke-width="4"')
        chess_piece(c, "N", 150, 268, 160, True)
    else:
        chess_piece(c, "K", 112, 252, 200, True)
        chess_piece(c, "N", 214, 280, 156, False)
    return sparks(s, ((262, 146, 12), (36, 150, 8)))


def p_checkers():
    s, c = art("#B04A78", "#2A0C34", "#FFB0D0", True)
    for r in range(4):
        for col in range(5):
            x, y = -20 + col * 70 + r * 6, 268 + r * 34
            c.poly([(x, y), (x + 70, y), (x + 76, y + 34), (x + 6, y + 34)], "#F4EEFF" if (r + col) % 2 else "#7A4AB8")

    def piece(x, y, r, col, crown=False):
        for i in range(3):
            c.add('<ellipse cx="%d" cy="%d" rx="%d" ry="%d" fill="%s" stroke="%s" stroke-width="3"/>' % (x, y - i * r * .22, r, r * .56, col if i == 2 else dark(col, .3), dark(col, .45)))
        c.add('<ellipse cx="%d" cy="%d" rx="%d" ry="%d" fill="none" stroke="%s" stroke-width="5"/>' % (x, y - r * .44, r * .6, r * .32, light(col, .5)))
        if crown:
            c.poly([(x - 34, y - 30), (x - 40, y - 78), (x - 18, y - 58), (x, y - 88), (x + 18, y - 58), (x + 40, y - 78), (x + 34, y - 30)], GOLD, 'stroke="#8A5A00" stroke-width="4" stroke-linejoin="round"')

    piece(76, 334, 56, "#3A2260")
    piece(228, 346, 56, "#F4EEFF")
    piece(150, 262, 80, "#FF4F78", True)
    return sparks(s, ((262, 160, 12), (40, 190, 8)))


def p_pool():
    s, c = art("#1FA878", "#052A2E", "#A8FFD8")
    k.OLD = False
    i = 0
    for row in range(5):                        # 15 balls: 7 red, 7 blue and the 8
        for j in range(5 - row):
            col = {"R": "#FF4F78", "B": "#2FC8F5", "K": "#171420"}["RBRBRBRKBRBRBRB"[i]]
            x, y = 150 + (j - (4 - row) / 2) * 55, 160 + row * 47
            orb(c, x, y, 27, col, 8)
            c.circle(x, y, 12, "#FFFFFF")
            if col == "#171420":
                c.text("8", x, y, 22, "#171420")
            i += 1
    orb(c, 52, 346, 27, "#FFF6E0", 8)
    line(c, (84, 356), (262, 404), "#E0A85A", 14, True)
    return sparks(s, ((264, 142, 11), (34, 300, 8)))


def p_memory():
    s, c = art("#8A4FD6", "#1E0A40", "#E0B8FF", True)
    for x, y, rot, face_up in ((26, 160, -14, False), (164, 150, 12, False), (84, 196, -2, True)):
        c.add('<g transform="rotate(%d %d %d)">' % (rot, x + 62, y + 80))
        gem(c, x, y, 124, 162, "#FBF8FF" if face_up else "#9A63F0", 24, 12)
        if face_up:
            plate(c, x + 12, y + 12, 100, 138, "#3FD08A", 18)
            for a in range(6):
                c.circle(x + 62 + 24 * math.cos(a), y + 81 + 24 * math.sin(a), 17, "#FFFFFF")
            c.circle(x + 62, y + 81, 15, GOLD)
        else:
            trim(c, x, y, 124, 162, 24, 10)
            c.text("?", x + 62, y + 80, 74, GOLD, shadow="#3A1C6E")
        c.add("</g>")
    return sparks(s, ((150, 150, 12), (262, 340, 8), (36, 346, 8)))


def p_sliding():
    s, c = art("#2A78C8", "#0A1648", "#A8D8FF")
    c.add('<g transform="rotate(-7 150 262)">')
    tray(c, 38, 150, 224, 224, "#12104A", "#7B52C0", 14, 30)
    for i in range(8):
        col, row = i % 3, i // 3
        x, y = 40 + col * 74, 152 + row * 74
        if i == 7:
            x += 74
        gem(c, x, y, 70, 68, ("#FFC23D", "#F0508A", "#FBF8FF")[(i + i // 3) % 3], 14, 7)
        c.text(str(i + 1), x + 35, y + 34, 38, "#2F1D52")
    c.add("</g>")
    return sparks(s, ((266, 146, 11), (30, 360, 7)))


def p_pingpong():
    s, c = art("#FFB02E", "#7A1E3A", "#FFE8A0", True)
    for x, y, rot, col in ((98, 240, -32, "#FF4F78"), (206, 264, 34, "#2FC8F5")):
        c.add('<g transform="rotate(%d %d %d)">' % (rot, x, y))
        gem(c, x - 18, y + 52, 36, 66, "#7A3418", 14, 8)
        orb(c, x, y, 70, col, 12)
        c.circle(x, y, 60, "none", 'stroke="#FFFFFF" stroke-width="4" opacity=".5"')
        c.add("</g>")
    c.path("M64 150Q130 130 196 168", extra='stroke="#FFFFFF" stroke-width="22" stroke-linecap="round" opacity=".4"')
    orb(c, 204, 176, 30, "#FFE23D", 8)
    return sparks(s, ((262, 142, 11), (40, 360, 8)))


def p_wood():
    s, c = art("#B4663A", "#2E0E18", "#FFD0A0", True)
    c.add('<g transform="rotate(-9 150 270)">')
    tray(c, 36, 170, 228, 196, "#4A2018", "#C87A3A", 14, 28)
    for col, row in ((0, 2), (1, 2), (2, 2), (2, 1), (3, 2), (0, 1), (3, 1), (4, 2)):
        gem(c, 38 + col * 45, 218 + row * 48, 43, 40, "#FFB45A", 10, 8)
    c.add("</g>")
    for col, row in ((0, 0), (1, 0), (2, 0), (1, 1)):
        gem(c, 84 + col * 50, 138 + row * 50, 48, 44, "#FFD27A", 12, 10)
    return sparks(s, ((266, 150, 11), (34, 156, 8)))


def p_dots():
    s, c = art("#7A5AE0", "#1C0A52", "#D8CCFF")
    c.add('<g transform="translate(0 -20) rotate(-8 150 264)">')
    gem(c, 62, 192, 86, 86, "#FF4F78", 18, 7)
    gem(c, 152, 282, 86, 86, "#2FC8F5", 18, 7)
    for a, b, col in (((58, 188), (150, 188), "#FF4F78"), ((58, 188), (58, 280), "#FF4F78"), ((150, 188), (150, 280), "#FF4F78"), ((58, 280), (150, 280), "#FF4F78"), ((150, 280), (242, 280), "#2FC8F5"), ((242, 280), (242, 372), "#2FC8F5"), ((150, 372), (242, 372), "#2FC8F5"), ((150, 188), (242, 188), "#FFC23D")):
        line(c, a, b, col, 15, True)
    for y in (188, 280, 372):
        for x in (58, 150, 242):
            orb(c, x, y, 19, "#F4EEFF", 6)
    c.add("</g>")
    return sparks(s, ((262, 140, 11), (36, 150, 8)))


def p_mancala():
    s, c = art("#C8783A", "#2A0C30", "#FFD8A0")
    c.add('<g transform="rotate(-10 150 266)">')
    tray(c, 30, 176, 240, 180, "#E0A45E", "#8A4A22", 16, 70)
    i = 0
    for row in range(2):
        for col in range(3):
            x, y = 76 + col * 74, 220 + row * 92
            c.circle(x, y, 34, "#8A4A22", 'stroke="#FFD98A" stroke-width="4"')
            for a in range(4):
                orb(c, x + 15 * math.cos(a * 1.57 + .6), y + 15 * math.sin(a * 1.57 + .6), 12, ("#FF4F78", "#2FC8F5", "#3FD08A", "#9A63F0")[(a + i) % 4], 4)
            i += 1
    c.add("</g>")
    for x, y, col in ((118, 148, "#FF4F78"), (162, 136, "#2FC8F5"), (200, 158, "#3FD08A")):
        orb(c, x, y, 17, col, 6)
    return sparks(s, ((264, 142, 11), (36, 362, 7)))


def p_soccer():
    s, c = art("#2FA860", "#06302A", "#C8FFD0", True)
    for x, y, r, col in ((72, 322, 52, "#FF4F78"), (232, 330, 58, "#2FC8F5"), (240, 196, 40, "#FF4F78")):
        orb(c, x, y, r, col, 12)
        star(c, x, y, r * .55, "#FFFFFF")
    c.path("M40 262Q76 190 116 192", extra='stroke="#FFFFFF" stroke-width="40" stroke-linecap="round" opacity=".28"')
    orb(c, 128, 204, 62, "#F4F0FF", 12)
    star(c, 128, 204, 24, "#241548")
    for a in range(5):
        an = -math.pi / 2 + a * 2 * math.pi / 5
        c.circle(128 + 48 * math.cos(an), 204 + 48 * math.sin(an), 11, "#241548")
    return sparks(s, ((262, 140, 11), (150, 362, 8)))


def p_archery():
    s, c = art("#FF9A70", "#3A1660", "#FFE0A0", True)
    for x, w in ((20, 40), (264, 40)):
        c.circle(x, 332, w, "#2E6A62")
    c.rect(0, 340, 300, 45, "#1F5A46")
    for x in (96, 204):
        c.rect(x - 10, 330, 20, 44, "#7A3E22")
    gem(c, 56, 160, 188, 188, "#A85A34", 28, 12)
    for i, col in enumerate(("#FFFFFF", "#3A2260", "#2FC8F5", "#FF4F78", "#FFC23D")):
        c.circle(150, 254, 84 - i * 16, col)
    line(c, (156, 250), (272, 152), "#F4EEFF", 11, True)
    for d in (0, 18):
        c.poly([(262 - d, 160 + d * .85), (258 - d, 132 + d * .85), (284 - d, 142 + d * .85)], "#FF4F78")
    return sparks(s, ((40, 150, 11), (260, 300, 8)))


def p_word():
    s, c = art("#1FA6A0", "#06283C", "#B0FFF0", True)
    c.add('<g transform="rotate(-9 150 262)">')
    for ch, col, row in (("W", 0, 1), ("O", 1, 1), ("R", 2, 1), ("D", 3, 1), ("F", 1, 0), ("X", 1, 2)):
        x, y = 22 + col * 66, 138 + row * 62
        hot = row == 1
        gem(c, x, y, 62, 54, "#FF7A59" if hot else "#EAFBF8", 12, 11)
        c.text(ch, x + 31, y + 27, 40, "#FFFFFF" if hot else "#0F3E4A")
    c.add("</g>")
    line(c, (236, 332), (282, 376), "#FFC23D", 24, True)
    c.circle(212, 308, 48, "#BFF4FF", 'opacity=".35"')
    c.circle(212, 308, 48, "none", 'stroke="#FFC23D" stroke-width="12"')
    c.path("M184 292q10-20 32-22", extra='stroke="#FFFFFF" stroke-width="8" stroke-linecap="round" fill="none"')
    return sparks(s, ((262, 150, 11), (34, 340, 8)))


def p_melon():
    s, c = art("#FFC85A", "#9A3A3A", "#FFF0B0", True)
    k.OLD = False
    fruit(c, 168, 284, 102, "#2FA844", True)
    fruit(c, 72, 188, 52, "#FFD21E")
    fruit(c, 52, 316, 40, "#EE3B4E")
    fruit(c, 244, 170, 28, "#3F7BE0")
    fruit(c, 96, 358, 30, "#FF8A2E")
    return sparks(s, ((156, 148, 10), (270, 366, 8)))


def p_flappy():
    s, c = art("#5A3AB0", "#E8707A", "#FFD0A0", True)
    k.OLD = False
    for x, y in ((40, 340), (250, 150)):
        for dx, r in ((-30, 22), (0, 32), (32, 20)):
            c.circle(x + dx, y, r, "#FFFFFF", 'opacity=".25"')
    hoop(c, 178, 322, 100, "#FF4F78")
    c.path("M30 300Q80 224 124 212", extra='stroke="#FFE0A0" stroke-width="50" stroke-linecap="round" opacity=".35"')
    basketball(c, 164, 208, 66)
    for dx, dy in ((0, 0), (12, 24), (20, 48)):
        c.add('<ellipse cx="%d" cy="%d" rx="48" ry="17" fill="#FFFFFF" stroke="#2F1D52" stroke-width="5" transform="rotate(-24 %d %d)"/>' % (86 + dx, 170 + dy, 86 + dx, 170 + dy))
    return sparks(s, ((262, 250, 11), (40, 142, 7)))


def p_battle():
    s, c = art("#1FA0D8", "#06204C", "#B0F0FF", True)
    for i in range(7):
        c.rect(0, 190 + i * 34, 300, 2, "#9FE8FF", 0, 'opacity=".35"')
        c.rect(18 + i * 44, 150, 2, 235, "#9FE8FF", 0, 'opacity=".35"')
    c.add('<g transform="rotate(-13 150 290)">')
    gem(c, 20, 268, 262, 62, "#8A6AE0", 40, 18)
    gem(c, 90, 232, 96, 42, "#A890F0", 14, 8)
    gem(c, 118, 202, 40, 32, "#B8A4F4", 10, 6)
    for x in (58, 214, 244):
        line(c, (x, 268), (x + 40, 236), "#3A2470", 11, False)
    for x in (70, 120, 170, 220):
        c.circle(x, 300, 9, "#2F1D52")
    c.add("</g>")
    c.glow(222, 174, 60, 60, "#FFD98A", .9)
    c.poly([(222 + (46 if i % 2 == 0 else 20) * math.cos(i * math.pi / 8), 174 + (46 if i % 2 == 0 else 20) * math.sin(i * math.pi / 8)) for i in range(16)], "#FFE23D", 'stroke="#FF6A3C" stroke-width="5"')
    orb(c, 222, 174, 19, "#2F1D52", 4)
    return sparks(s, ((44, 160, 10), (268, 352, 8)))


def p_sand():
    s, c = art("#3A2A88", "#0C0830", "#B090FF")
    rnd = random.Random(9)
    for col, top, left, right in (("#FF2A76", 236, -10, 196), ("#FFDD1E", 268, 118, 320), ("#7A3AF0", 322, 60, 250)):
        mid, yy = (left + right) / 2, top
        while yy < 385:
            half = min((yy - top) * .95 + 8, (right - left) / 2)
            xx = mid - half
            while xx < mid + half:
                c.rect(xx, yy, 9.6, 9.6, mix(col, "#FFFFFF", rnd.random() * .28))
                xx += 9.6
            yy += 9.6
    for a, b in ((0, 0), (1, 0), (1, 1), (2, 1)):
        gem(c, 92 + a * 40, 138 + b * 40, 39, 36, "#FF2A76", 6, 7)
    for i in range(14):
        c.rect(110 + rnd.random() * 100, 224 + rnd.random() * 46, 7, 7, "#FF6AA0")
    return sparks(s, ((262, 160, 11), (40, 156, 8)))


def p_animal():
    s, c = art("#2AB8E8", "#1A2468", "#C0F4FF", True)
    gem(c, 24, 348, 252, 26, "#3FC47E", 12, 9)
    na.animal(c, "Elephant", 138, 348, 104)
    na.animal(c, "Panda", 150, 252, 66)
    na.animal(c, "Turtle", 250, 346, 56)
    na.animal(c, "Koala", 168, 190, 52)
    return sparks(s, ((266, 144, 10), (28, 190, 8), (46, 280, 7)))


def p_snakes():
    s, c = art("#3A2490", "#08041C", "#9A70FF")

    def worm(points, r, cols):
        pts = []
        for (ax, ay), (bx, by) in zip(points, points[1:]):
            d = max(1, int(math.hypot(bx - ax, by - ay) / (r * .5)))
            pts += [(ax + (bx - ax) * i / d, ay + (by - ay) * i / d) for i in range(d)]
        pts.append(points[-1])
        for i in range(len(pts) - 1, -1, -1):
            x, y = pts[i]
            col = cols[(i // 2) % len(cols)]
            c.circle(x, y, r * 1.35, col, 'opacity=".14"')
            c.circle(x, y, r, c.grad(light(col, .4), dark(col, .22)))
        x, y = pts[0]
        for dx in (-.42, .42):
            c.circle(x + dx * r, y - r * .22, r * .38, "#FFFFFF")
            c.circle(x + dx * r, y - r * .3, r * .18, "#14101E")

    worm([(222, 190), (284, 250), (250, 340), (290, 400)], 24, ["#2F8CF0", "#2FC8F5"])
    worm([(126, 250), (66, 300), (86, 356), (180, 366), (236, 420)], 36, ["#FF4F78", "#FF9F2E", "#FFD21E", "#3FD08A", "#2FC8F5", "#9A63F0"])
    worm([(80, 152), (20, 196), (-20, 260)], 22, ["#E040C8", "#F080E0"])
    for x, y, col in ((170, 150, "#FFD21E"), (40, 250, "#3FD08A"), (190, 300, "#2FC8F5"), (270, 150, "#FF4F78")):
        c.glow(x, y, 20, 20, col, .9)
        c.circle(x, y, 6, col)
    return s


def p_guess():
    s, c = art("#B060C0", "#2A0C4C", "#FFC8F8", True)
    for who, x, y, rot, back in ((17, 12, 152, -10, "#D9ECFF"), (13, 172, 148, 10, "#FFD9E4"), (22, 84, 200, 0, "#FFF0C8")):
        c.add('<g transform="rotate(%d %d %d)">' % (rot, x + 66, y + 82))
        gem(c, x, y, 132, 166, "#FBF8FF", 24, 12)
        plate(c, x + 8, y + 8, 116, 124, back, 18)
        na.face(c, who, x + 12, y + 20, 108)
        c.text("?", x + 66, y + 149, 32, "#7B3FC0")
        c.add("</g>")
    return sparks(s, ((150, 150, 12), (272, 350, 8), (26, 350, 7)))


GAMES = [("66_CHESS2", "Chess", "2D", p_chess, lambda: chess_screen(False)),
         ("81_CHESSPUZZLE", "Chess Puzzles", "2D", lambda: p_chess(True), lambda: chess_screen(True)),
         ("23_DAMA", "Checkers", "2D", p_checkers, checkers_screen),
         ("3_POOL", "Pool", "2D", p_pool, pool_screen),
         ("49_MEMORY", "Memory", "2D", p_memory, memory_screen),
         ("60_SLIDINGPUZZLE", "Sliding Puzzle", "2D", p_sliding, sliding_screen),
         ("1_PINGPONG", "Ping Pong", "2D", p_pingpong, pingpong_screen),
         ("62_BLOCKPUZZLE", "Wooden Blocks", "2D", p_wood, wood_screen),
         ("57_DOTSBOXES", "Dots and Boxes", "2D", p_dots, dots_screen),
         ("67_MANCALA", "Mancala", "2D", p_mancala, mancala_screen),
         ("82_SOCCERSTARS", "Soccer", "2D", p_soccer, soccer_screen),
         ("112_ARCHERY2", "Archery", "2D", p_archery, archery_screen),
         ("75_WORDFINDER", "Word Finder", "2D", p_word, word_screen),
         ("95_WATERMELON", "Watermelon Merge", "2D", p_melon, fruit_screen),
         ("72_FLAPPYDUNK", "Flappy Dunk", "2D", p_flappy, flappy_screen),
         ("84_BATTLESHIP", "Sea Battle", "2D", p_battle, sea_screen),
         ("121_SANDFALL", "Sand Blocks", "2D", p_sand, sand_screen),
         ("128_ANIMALTOWER", "Animal Tower", "2D", p_animal, animal_screen),
         ("136_SNAKES", "Snake Arena", "2D", p_snakes, snakes_screen),
         ("145_GUESS_THE_PERSON", "Guess the Person", "2D", p_guess, guess_screen)]


def poster(gid, make):
    k.OLD = False
    return k30.poster(gid, make)


def screens(draw, name):
    out = []
    for old in (True, False):
        k.OLD = old
        out.append(draw().save("%s-%d" % (name, old), .5))
    return out


if __name__ == "__main__":
    import sys
    ims = [poster(g[0], g[3]) for g in GAMES]
    n.sheet(ims[:10], ["%d. %s" % (41 + i, g[1]) for i, g in enumerate(GAMES[:10])], 312, 400, "next-41-50-posters.png")
    n.sheet(ims[10:], ["%d. %s" % (51 + i, g[1]) for i, g in enumerate(GAMES[10:])], 312, 400, "next-51-60-posters.png")
    for start, name in ((0, "41-50"), (10, "51-60")):
        rows = []
        for g in GAMES[start:start + 10]:
            b, a = screens(g[4], g[0])
            rows.append((g[1], b, a))
            print(g[1], flush=True)
        k30.pairs(rows, 330, 739, "before-after-screens-%s.png" % name, "Design drawings, not screenshots.", 41 + start)
