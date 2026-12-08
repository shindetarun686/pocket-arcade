"""Mock-ups only (not used by the app): posters and BEFORE / AFTER screens for games 21-30.
Both sides of a screen use the same geometry and piece counts, read from the screen code, so only the styling
differs. BEFORE is the original look (commit 26c5d9f). Not screenshots. Screen units are the 720 x 1612 page."""
import math, subprocess, sys
from PIL import Image, ImageChops, ImageDraw, ImageFont

import first9 as f9
from first9 import Scene, light, dark, mix, chamfered, die
import next10 as n
from next10 import Canvas, card, suit, icon, flat_canvas, TMP

GOLD, PINK, SKY, MINT, VIOLET, ORANGE = "#FFC23D", "#F0508A", "#3FB4F0", "#3FD08A", "#9A63F0", "#FF8A4C"
OLD = False


def p(before, after):
    return before if OLD else after


# ---- the richer kit: each piece is a few stacked sprites in Unity ------------------------------
def background(top, bottom, glow, motif):
    """Gradient, tiled pattern, soft light behind the board, darkened edges."""
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, c.grad(top, bottom))
    for row in range(19):
        for col in range(9):
            x, y = col * 90 + (45 if row % 2 else 0), row * 90
            if motif == "suits":
                suit(c, "SHCD"[(row + col) % 4], x, y, 17, "#FFFFFF10")
            elif motif == "diamonds":
                c.poly([(x, y - 30), (x + 30, y), (x, y + 30), (x - 30, y)], "none", 'stroke="#FFFFFF" stroke-width="2" opacity=".09"')
            elif motif == "tiles":
                c.poly(chamfered(x - 30, y - 30, 60, 60, 14), "#FFFFFF09")
            else:
                c.circle(x, y, 5, "#FFFFFF1C")
                c.circle(x + 45, y + 45, 2.5, "#FFFFFF16")
    c.glow(360, 800, 520, 680, glow, .5)
    c.glow(360, -80, 620, 380, "#000000", .45)
    c.glow(360, 1690, 620, 420, "#000000", .55)
    return c


def start(old_bg, top, bottom, glow, motif, old_ink="#FFFFFF"):
    if OLD:
        c = Canvas(720, 1612)
        c.rect(0, 0, 720, 1612, old_bg)
    else:
        c = background(top, bottom, glow, motif)
    c.text("9:41", 40, 38, 26, p(old_ink, "#FFFFFF"), "sans", "start")
    return c


def tray(c, x, y, w, h, inner="#140B28", rim="#7B52C0", pad=14, r=30):
    """Raised frame with a gold hairline around a sunken playing surface."""
    c.poly(chamfered(x - pad, y - pad + 16, w + 2 * pad, h + 2 * pad, r), "#00000066")
    c.poly(chamfered(x - pad, y - pad + 8, w + 2 * pad, h + 2 * pad, r), dark(rim, .45))
    c.poly(chamfered(x - pad, y - pad, w + 2 * pad, h + 2 * pad, r), c.grad(light(rim, .35), dark(rim, .12)))
    c.poly(chamfered(x - 3, y - 3, w + 6, h + 6, r - pad + 4), GOLD)
    c.poly(chamfered(x, y, w, h, r - pad), inner)
    c.rect(x + r, y + 2, w - 2 * r, 14, "#00000038", 7)


def gem(c, x, y, w, h, colour, r=16, lip=10):
    """Piece with volume: drop shadow, side lip, gradient face, gloss strip."""
    c.poly(chamfered(x + 2, y + lip + 3, w, h, r), "#00000050")
    c.poly(chamfered(x, y + lip, w, h, r), dark(colour, .42))
    c.poly(chamfered(x, y, w, h, r), c.grad(light(colour, .34), dark(colour, .06)))
    c.poly(chamfered(x + w * .09, y + h * .07, w * .82, h * .3, r * .6), "#FFFFFF38")


def orb(c, x, y, r, colour):
    c.circle(x + 2, y + r * .35, r, "#00000050")
    c.circle(x, y, r, c.grad(light(colour, .45), dark(colour, .3)))
    c.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#FFFFFF" opacity=".55"/>' % (x - r * .28, y - r * .42, r * .38, r * .22))


def nav(c, ink="#CC89AB"):
    for cx, kind in ((66, "back"), (654, "restart")):
        if OLD:
            c.circle(cx, 164, 48, "#00000022")
            c.circle(cx, 160, 48, "#FFFFFF")
        else:
            gem(c, cx - 48, 112, 96, 92, "#EFE8FF", r=28)
        icon(c, kind, cx, 158 if not OLD else 160, 40, p(ink, "#5B2A9E"))


def pills(c, mode, left, lv, rl, rv, old_pill, teal="#78ECC4"):
    if mode:
        c.rect(257, 100, 206, 30, p(old_pill, "#6B3FB0"), 14)
        c.text(mode, 360, 115, 17, "#FFFFFF", "sans")
    for x, label, value, ink in ((160, left, lv, "#FFFFFF"), (376, rl, rv, p(teal, GOLD))):
        if OLD:
            c.rect(x, 136, 184, 74, old_pill, 22)
        else:
            gem(c, x, 134, 184, 72, "#43287A", r=18, lip=7)
        c.text(label, x + 92, 153, 17, "#CFC0F4" if not OLD else "#FFFFFFB0", "sans")
        c.text(value, x + 92, 184, 32, ink)


def title(c, tier, level, old_pill, old_ink="#FFFFFF"):
    if OLD:
        c.rect(271, 119, 178, 27, old_pill, 13)
        c.text(tier, 360, 133, 18, "#FFFFFF", "sans")
        if level:
            c.text(level, 360, 180, 44, old_ink)
    else:
        if level:
            gem(c, 206, 118, 308, 92, "#43287A", r=26, lip=8)
        c.poly(chamfered(280, 102, 160, 32, 12), c.grad("#FFD66B", "#F0A52A"))
        c.text(tier, 360, 118, 18, "#4A2C00", "sans")
        if level:
            c.text(level, 360, 172, 42, shadow="#1A0A38")


def power(c, cx, cy, kind, label, badge=None, size=104, old="#FEBB27", label_ink="#FFFFFF"):
    if OLD:
        c.circle(cx, cy + 5, size / 2, "#00000030")
        c.circle(cx, cy, size / 2, old)
    else:
        gem(c, cx - size / 2, cy - size / 2, size, size - 8, "#8A4FD6", r=size * .3)
        c.poly(chamfered(cx - size / 2 + 7, cy - size / 2 + 7, size - 14, size - 22, size * .26), "none", 'stroke="#FFD66B" stroke-width="3" opacity=".8"')
    if kind in ("pen", "erase"):
        c.path("M%d %dl30 -30 14 14 -30 30h-14z" % (cx - 22, cy + 6), "#FFFFFF")
    else:
        icon(c, kind, cx, cy - p(0, 4), size * .42, "#FFFFFF")
    c.text(label, cx, cy + size / 2 + 28, 24, label_ink if OLD else "#FFFFFF", "sans")
    if badge is not None:
        c.circle(cx + size * .38, cy - size * .38, 21, p("#FFFFFF", GOLD), 'stroke="%s" stroke-width="3"' % p("#C3BAB2", "#FFFFFF"))
        c.text(str(badge), cx + size * .38, cy - size * .38, 23, "#3D2F5C")


def face(c, x, y, w, rank, s, back=False, old_back="#00C2F0", dim=False):
    """Playing card: original flat style or the proposed one with gold-framed back."""
    h = w * n.ASPECT
    ink = ("#FF5F57" if s in "HD" else "#283939") if OLD else ("#D6304A" if s in "HD" else "#2B1D45")
    c.rect(x + 1, y + p(3, 6), w, h, p("#00000044", "#00000066"), w * .12)
    if back:
        c.rect(x, y, w, h, "#FFFFFF", w * .12, 'stroke="%s" stroke-width="2"' % p("#1F3030", "#4A3478"))
        if OLD:
            c.rect(x + w * .09, y + w * .09, w * .82, h - w * .18, old_back, w * .07)
        else:
            c.rect(x + w * .07, y + w * .07, w * .86, h - w * .14, c.grad("#8A4FD6", "#3E1C78"), w * .08, 'stroke="#FFD66B" stroke-width="%.1f"' % (w * .035))
            m, k = x + w / 2, y + h / 2
            for q, col in ((.3, "#FFD66B"), (.2, "#5B2A9E"), (.09, "#FFD66B")):
                c.poly([(m, k - w * q * 1.3), (m + w * q, k), (m, k + w * q * 1.3), (m - w * q, k)], col)
        return
    c.rect(x, y, w, h, p("#FFFFFF", c.grad("#FFFFFF", "#EDE4FB")), w * .12, 'stroke="%s" stroke-width="2"' % p("#1F3030", "#8C74BC"))
    if not OLD:
        c.rect(x + w * .05, y + w * .05, w * .9, h - w * .1, "none", w * .09, 'stroke="#E7C25A" stroke-width="1.5" opacity=".7"')
    c.text(rank, x + w * .1, y + w * .23, w * .36, ink, anchor="start")
    suit(c, s, x + w * .75, y + w * .23, w * .14, ink)
    suit(c, s, x + w / 2, y + h * .66, w * .27, ink)
    if dim:
        c.rect(x, y, w, h, "#00000055", w * .12)


def slot(c, x, y, w, s=None):
    h = w * n.ASPECT
    if OLD:
        c.rect(x, y, w, h, "#00000045", w * .12)
    else:
        c.rect(x, y, w, h, "#00000050", w * .12, 'stroke="#FFD66B" stroke-width="2.5" stroke-opacity=".75"')
        c.rect(x + 4, y + 4, w - 8, h * .18, "#00000040", w * .08)
    if s:
        suit(c, s, x + w / 2, y + h / 2, w * .24, p("#00000055", "#FFD66B70"))


# ---- screens -----------------------------------------------------------------------------------
def number_drop():
    c = start("#2D2F37", "#3A2268", "#160A2E", "#7B4FD0", "dots")
    nav(c)
    pills(c, "EASY MODE", "SCORE", "184", "ALL TIME", "1024", "#232529")
    power(c, 78, 266, "undo", "", 2, 100)
    colours = p({2: "#FF7777", 4: "#A976F3", 8: "#FFC801", 16: "#82CD64", 32: "#64C7FE", 64: "#FFB177"},
                {2: "#F0508A", 4: "#9A63F0", 8: "#FFB520", 16: "#3FC47E", 32: "#33A8EE", 64: "#FF8A4C"})
    x, y, col, w, h = 17, 394, 129.2, 686, 1074
    if OLD:
        c.rect(x, y, w, h, "#232529", 24)
    else:
        tray(c, x, y, w, h, "#150C2A", pad=12, r=34)
    for i in range(5):
        c.rect(x + 20 + i * col, y + 20, col, h - 40, p("#303437" if i % 2 == 0 else "#35393E", "#2A1B4C" if i % 2 == 0 else "#241643"))
        if not OLD:
            c.rect(x + 20 + i * col + 4, y + 20 + col, 3, h - 60 - col, "#FFFFFF12")

    def block(i, j, v, top=False):
        s = col * .92
        bx, by = x + 20 + i * col + col * .04, y + 20 + j * col + col * .04
        if OLD:
            c.rect(bx, by, s, s, colours[v], s * .2)
        else:
            gem(c, bx + 3, by + 1, s - 6, s - 12, colours[v], r=22, lip=11)
        c.text(str(v), bx + s / 2, by + s / 2 - p(0, 4), 52, "#FFFFFF", shadow=p(None, "#00000055"))

    if not OLD:
        c.glow(x + 20 + 2.5 * col, y + 20 + col * 2.6, col * .55, col * 2.4, "#C9A6FF", .6)
    block(2, 0, 4)
    for i, stack in enumerate(([32, 8], [4], [2, 64, 16], [8, 2], [32])):
        for k, v in enumerate(stack):
            block(i, 7 - k, v)
    return c


def number_sums():
    c = start("#E1EEF6", "#2B2E6E", "#12103A", "#5A6CE0", "tiles", old_ink="#444444")
    nav(c)
    title(c, "EASY", "Level 1", "#8FB6CC", "#34353B")
    if not OLD:
        tray(c, 30, 410, 668, 680, "#E9E2FA", "#5B62C8", pad=14, r=34)
    for k, v in enumerate((8, 6, 4, 11, 9)):
        if OLD:
            c.rect(143 + k * 112.5, 417, 96, 95, "#B4D7F3", 10)
        else:
            gem(c, 143 + k * 112.5, 418, 96, 86, "#7C86F0", r=16, lip=8)
        c.text(str(v), 191 + k * 112.5, 461, 52, p("#34353B", "#FFFFFF"))
    for k, v in enumerate((1, 7, 10, 3, 12)):
        if OLD:
            c.rect(30, 529 + k * 112, 96, 94, "#B4D7F3", 10)
        else:
            gem(c, 33, 530 + k * 112, 92, 86, "#7C86F0", r=16, lip=8)
        c.text(str(v), 79 if not OLD else 78, 573 + k * 112, 52, p("#34353B", "#FFFFFF"))
    if OLD:
        c.rect(135, 522, 561, 558, "#DCE6EB", 8)
    values = ((1, 5, 4, 2, 8), (3, 7, 2, 6, 1), (4, 2, 9, 3, 5), (8, 1, 3, 7, 2), (6, 4, 5, 1, 9))
    for r in range(5):
        for k in range(5):
            x, y = 143 + k * 112.5, 530 + r * 111
            circled = (r, k) in ((0, 0), (1, 3), (3, 4))
            gone = (r, k) in ((2, 2), (4, 0))
            if OLD:
                c.rect(x, y, 104, 104, "#FFFFFF", 6)
            elif gone:
                c.poly(chamfered(x + 4, y + 4, 96, 96, 16), "#00000018")
            else:
                gem(c, x + 3, y + 1, 98, 92, "#FFC23D" if circled else "#FBF8FF", r=16, lip=9)
            if circled:
                c.circle(x + 52, y + p(52, 47), 40, "none", 'stroke="%s" stroke-width="7"' % p("#3E444E", "#4A2C00"))
            if not gone:
                c.text(str(values[r][k]), x + 52, y + p(50, 46), 60, p("#34353B", "#2F1D52"))
    if OLD:
        c.rect(252, 1201, 212, 98, "#ACD2E9", 49)
        c.circle(305, 1250, 60, "#FFFFFF", 'stroke="#96C4E2" stroke-width="6"')
    else:
        tray(c, 260, 1208, 196, 84, "#1C1444", "#5B62C8", pad=10, r=30)
        gem(c, 256, 1196, 106, 98, "#FFC23D", r=30)
    c.path("M284 1262l30 -30 14 14 -30 30h-14z", p("#7CB0D6", "#4A2C00"))
    c.path("M398 1238l36 36M434 1238l-36 36", extra='stroke="%s" stroke-width="9" stroke-linecap="round"' % p("#7CB0D6", "#8E7FC0"))
    power(c, 627, 1249, "bulb", "Hint", 2, 98, "#FF6F91", "#34353B")
    return c


def number_connect():
    c = start("#325873", "#123F66", "#0A1634", "#2FA0D0", "diamonds")
    nav(c)
    pills(c, "EASY MODE", "SCORE", "96", "ALL TIME", "2248", "#234054")
    cell, gx, gy = 107.3, 92, 448
    colours = p({2: "#FF7777", 4: "#64C7FE", 8: "#00C86F", 16: "#A976F3", 32: "#FFB177"},
                {2: "#F0508A", 4: "#33A8EE", 8: "#2FC47E", 16: "#9A63F0", 32: "#FF8A4C"})
    if not OLD:
        tray(c, gx - 10, gy - 8, cell * 5 + 20, cell * 8 + 22, "#0C1D3C", "#2E7CB8", pad=14, r=32)
        c.poly(chamfered(300, 352, 120, 74, 20), "#00000050")
    c.text("8", 360, 392, 44, p("#FFFFFF", GOLD))
    grid = ((2, 4, 8, 2, 16), (8, 2, 2, 4, 4), (4, 4, 16, 8, 2), (2, 32, 8, 4, 8), (16, 2, 4, 2, 32), (4, 8, 2, 16, 2), (32, 4, 8, 8, 4), (2, 16, 4, 32, 8))
    at = lambda r, k: (gx + k * cell + cell / 2, gy + r * cell + cell / 2)
    path = [(1, 1), (1, 2), (2, 1), (2, 0)]
    pts = "M" + "L".join("%.1f %.1f" % at(*q) for q in path)

    def link():
        if not OLD:
            c.path(pts, extra='stroke="#FFD66B" stroke-width="30" opacity=".3" stroke-linecap="round" stroke-linejoin="round"')
        c.path(pts, extra='stroke="#FFBF2F" stroke-width="16" stroke-linecap="round" stroke-linejoin="round"')

    link()
    for r in range(8):
        for k in range(5):
            x, y = at(r, k)
            s = cell * .86
            if (r, k) in path:
                c.poly(chamfered(x - s / 2 - 6, y - s / 2 - 6, s + 12, s + 14, 24), "#FFFFFF")
            if OLD:
                c.rect(x - s / 2, y - s / 2, s, s, colours[grid[r][k]], s * .2)
            else:
                gem(c, x - s / 2, y - s / 2, s, s - 9, colours[grid[r][k]], r=22, lip=9)
            c.text(str(grid[r][k]), x, y - p(0, 4), 46, p("#424952", "#FFFFFF"), shadow=p(None, "#00000055"))
    power(c, 600, 1505, "undo", "Undo", 2, 105)
    return c


def card_party():
    c = start("#934A32", "#43206E", "#160930", "#9A50D8", "suits")
    cy, u = 790, 144
    if OLD:
        c.circle(360, cy, 290, "#BF444A")
    else:
        for r, col in ((306, "#00000055"), (298, "#FFD66B"), (290, "#5A2C94"), (262, "#6E35AE")):
            c.circle(360, cy + (10 if col == "#00000055" else 0), r, col)
        c.glow(360, cy, 250, 250, "#FF8CC0", .55)
    for a0 in (20, 200):
        a, b = math.radians(a0), math.radians(a0 + 120)
        d = "M%.1f %.1fA232 232 0 0 1 %.1f %.1f" % (360 + 232 * math.cos(a), cy + 232 * math.sin(a), 360 + 232 * math.cos(b), cy + 232 * math.sin(b))
        c.path(d, extra='stroke="%s" stroke-width="18" stroke-linecap="round"' % p("#3D170A", "#FFD66B"))
        ex, ey = 360 + 232 * math.cos(b), cy + 232 * math.sin(b)
        t = b + math.pi / 2
        c.poly([(ex + 30 * math.cos(t), ey + 30 * math.sin(t)), (ex + 24 * math.cos(b), ey + 24 * math.sin(b)), (ex - 24 * math.cos(b), ey - 24 * math.sin(b))], p("#3D170A", "#FFD66B"))
    nav(c)
    title(c, "EASY", "", "#6E3422")
    colours = p(["#FF5F57", "#FFBF2F", "#32B846", "#1068B8"], ["#F0446C", "#FFB520", "#27B573", "#2F7BE8"])

    def cc(x, y, w, rank, suit_, rot=0, back=False, dim=False):
        h = w * 1.45
        c.add('<g transform="rotate(%.1f %.1f %.1f)">' % (rot, x, y))
        c.rect(x - w / 2 + 2, y - h / 2 + 6, w, h, "#00000055", w * .13)
        c.rect(x - w / 2, y - h / 2, w, h, "#FFFFFF", w * .13, 'stroke="%s" stroke-width="2.5"' % p("#0C0A0A", "#3A2460"))
        base = p("#0C0A0A", "#3E1C78") if back else colours[suit_]
        c.rect(x - w * .43, y - h * .45, w * .86, h * .9, p(base, c.grad(light(base, .3), dark(base, .2))), w * .09,
               "" if OLD else 'stroke="#FFD66B" stroke-width="2"')
        c.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="%s" transform="rotate(-24 %.1f %.1f)"/>' % (x, y, w * .33, h * .27, p("#84716B" if back else "#FFFFFF", "#FFD66B" if back else "#FFFFFF"), x, y))
        if back:
            c.text("CC", x, y, w * .26, p("#FFFFFF", "#3E1C78"))
        else:
            c.text(rank, x, y, w * .48, dark(base, .1))
            c.text(rank, x - w * .26, y - h * .33, w * .2, "#FFFFFF")
        if dim:
            c.rect(x - w / 2, y - h / 2, w, h, "#22222299", w * .13)
        c.add("</g>")

    cw = 92
    for i in range(7):
        d = (i - 3) * .3 * u
        cc(360 - 2.7 * u + 40, cy + d, cw, "", 0, -90 + 180 * 0, True)
        cc(360 + 2.7 * u - 40, cy - d, cw, "", 0, 90, True)
        cc(360 - d, cy - 3.24 * u + 30, cw, "", 0, 180, True)
    for k in (2, 1, 0):
        cc(360 - .7 * u, cy + k * 7, 116, "", 0, 0, True)
    cc(360 + .7 * u, cy + 14, 116, "7", 2, 5)
    hand = (("3", 0), ("9", 0), ("5", 1), ("7", 1), ("1", 2), ("4", 3), ("8", 3))
    for i, (rank, s) in enumerate(hand):
        off = i - 3
        ok = s == 2 or rank == "7"
        cc(360 + off * 69, cy + 3.41 * u + off * off * 1.5 - (28 if ok else 0), 138, rank, s, off * 3, False, not ok)
    for name, x, y, me in (("You", 360, cy + 2.0 * u, True), ("Bot 1", 120, cy, False), ("Bot 2", 360, cy - 2.0 * u, False), ("Bot 3", 600, cy, False)):
        if OLD:
            c.text(name, x, y, 30, "#F48965" if me else "#301919")
        else:
            gem(c, x - 56, y - 22, 112, 38, GOLD if me else "#43287A", r=13, lip=6)
            c.text(name, x, y - 3, 24, "#4A2C00" if me else "#FFFFFF", "sans")
    return c


def flow():
    c = start("#2A2E39", "#241150", "#0C0620", "#4A3AB0", "dots")
    nav(c)
    title(c, "EASY", "Level 1", "#4A3A5A")
    bx = by = None
    bx, by = 70.5, 476.5
    colours = p(["#F44D45", "#A14AA9", "#FDF800", "#00B518"], ["#FF4F78", "#B45CF0", "#FFD21E", "#2FD07A"])
    if not OLD:
        tray(c, bx - 10, by - 10, 599, 599, "#120A26", "#5A46B0", pad=16, r=34)
    at = lambda k, r: (bx + k * 118 + 53.5, by + r * 118 + 53.5)
    paths = (((0, 0), (0, 1), (0, 2), (0, 3)), ((1, 0), (2, 0), (3, 0), (3, 1)), ((1, 2), (2, 2), (2, 3), (2, 4)), ((4, 0), (4, 1), (4, 2), (3, 2), (3, 3)))
    for r in range(5):
        for k in range(5):
            x, y = bx + k * 118, by + r * 118
            owner = next((i for i, q in enumerate(paths) if (k, r) in q), None)
            if OLD:
                c.rect(x, y, 107, 107, "#1D2027", 6)
            else:
                c.poly(chamfered(x, y, 107, 107, 18), "#2D1F55")
                c.poly(chamfered(x + 4, y + 8, 99, 95, 15), "#231744")
            if owner is not None:
                c.poly(chamfered(x + 4, y + 4, 99, 99, 15), colours[owner] + p("30", "3A"))
    for i, q in enumerate(paths):
        d = "M" + "L".join("%.1f %.1f" % at(*a) for a in q)
        st = 'stroke="%s" stroke-width="%d" stroke-linecap="round" stroke-linejoin="round"'
        if OLD:
            c.path(d, extra=st % (colours[i], 40))
        else:
            c.path(d, extra=st % (dark(colours[i], .45), 46) + ' transform="translate(0 7)"')
            c.path(d, extra=st % (colours[i], 44))
            c.path(d, extra=st % ("#FFFFFF", 10) + ' opacity=".45" transform="translate(0 -9)"')
        for a in (q[0], q[-1]):
            x, y = at(*a)
            if OLD:
                c.circle(x, y, 36, colours[i])
            else:
                orb(c, x, y - 3, 41, colours[i])
    c.text("Pipe 80%", 360, 1135, 30, p("#FFFFFF", "#DCCBFF"), "sans")
    power(c, 625, 1407, "bulb", "Hint", 2, 100)
    return c


def freecell():
    c = start("#09588A", "#17406E", "#0A1430", "#3A8AD0", "suits")
    nav(c)
    pills(c, None, "CURRENT STREAK", "2", "ALL TIME", "5", "#043454")
    u, w, y0 = 720 / 5.2, .57 * 720 / 5.2, 238
    X = lambda g: 360 + g * u - w / 2
    h = w * n.ASPECT
    if not OLD:
        c.poly(chamfered(8, y0 - 10, 346, h + 24, 20), "#00000040")
        c.poly(chamfered(366, y0 - 10, 346, h + 24, 20), "#00000040")
    for g in (-2.27, -1.63, -.99, -.35):
        slot(c, X(g), y0, w)
    for g, s in zip((.35, .99, 1.63, 2.27), "SHCD"):
        slot(c, X(g), y0, w, s)
    ranks = "A 2 3 4 5 6 7 8 9 10 J Q K".split()
    deck = [(ranks[(i * 7 + 3) % 13], "SHCD"[(i * 3 + i // 5) % 4]) for i in range(52)]
    i = 0
    for col in range(8):
        for row in range(7 if col < 4 else 6):
            face(c, X(-2.24 + .64 * col), 440 + row * 44, w, *deck[i])
            i += 1
    power(c, 620, 1480, "undo", "Undo")
    return c


def ludo():
    c = start("#325873", "#2E1A5E", "#0E0724", "#6A48C8", "diamonds")
    nav(c)
    if OLD:
        c.rect(161, 124, 397, 79, "#46303AC8", 16)
    else:
        gem(c, 161, 120, 397, 80, "#43287A", r=22, lip=8)
    c.text("EASY", 360, 128, 16, p("#CEBFC4", GOLD), "sans")
    for x, name, v, ink in ((252, "YOU", "0", "#FF7A78"), (468, "BOT", "0", "#4FD0F4")):
        c.text(name, x, 146, 22, ink, "sans")
        c.text(v, x, 178, 34, ink)
    c.text("VS", 360, 170, 30)
    cell = 720 / 16.4
    side = 15 * cell
    x0, y0 = 360 - side / 2, 806 - side / 2
    colours = p(["#F2635A", "#F6B93B", "#2BB3E6", "#66BE46"], ["#EE4468", "#FFB520", "#2F9CF0", "#35C071"])
    if OLD:
        c.rect(x0 - 10, y0 - 10, side + 20, side + 20, "#24282E", 18)
        c.rect(x0, y0, side, side, "#404751", 12)
    else:
        tray(c, x0, y0, side, side, "#2A1A52", "#8A5A2E", pad=18, r=30)
    sq = lambda col, row: (x0 + col * cell, y0 + row * cell)
    # bases: red bottom-left, yellow top-left, blue top-right, green bottom-right
    for k, (ox, oy) in enumerate(((0, 9), (0, 0), (9, 0), (9, 9))):
        bx, by = sq(ox + .12, oy + .12)
        s = 5.76 * cell
        if OLD:
            c.rect(bx, by, s, s, colours[k], 14)
        else:
            gem(c, bx, by, s, s - 8, colours[k], r=24, lip=8)
        mx, my = sq(ox + 3, oy + 3)
        c.circle(mx, my, 1.86 * cell, "#FFFFFF" + p("80", "D8"))
        for j in range(4):
            px, py = mx + (j % 2 * 2 - 1) * .72 * cell, my + (j // 2 * 2 - 1) * .72 * cell
            c.circle(px, py, .56 * cell, p("#FFFFFFB0", colours[k] + "66"))
            if OLD:
                c.circle(px, py, .45 * cell, colours[k], 'stroke="#24282E" stroke-width="4"')
                c.circle(px, py - 3, .2 * cell, light(colours[k], .3))
            else:
                c.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="7" fill="#00000055"/>' % (px, py + 17, .42 * cell))
                c.path("M%.1f %.1fL%.1f %.1fL%.1f %.1fL%.1f %.1fZ" % (px - 17, py + 16, px - 7, py - 12, px + 7, py - 12, px + 17, py + 16), c.grad(light(colours[k], .2), dark(colours[k], .4)))
                orb(c, px, py - 16, 13, colours[k])
    ring = [(i, 6) for i in range(15)] + [(i, 8) for i in range(15)] + [(6, i) for i in range(15)] + [(8, i) for i in range(15)] + [(0, 7), (14, 7), (7, 0), (7, 14)]
    starts = {(1, 6): 1, (8, 1): 2, (13, 8): 3, (6, 13): 0}
    lanes = {**{(i, 7): 1 for i in range(1, 6)}, **{(7, i): 2 for i in range(1, 6)}, **{(i, 7): 3 for i in range(9, 14)}, **{(7, i): 0 for i in range(9, 14)}}
    for col, row in set(ring) | set(lanes):
        if 6 <= col <= 8 and 6 <= row <= 8:
            continue
        x, y = sq(col + .035, row + .035)
        fill = colours[starts[(col, row)]] if (col, row) in starts else colours[lanes[(col, row)]] if (col, row) in lanes else "#FFFFFF"
        if OLD:
            c.rect(x, y, .93 * cell, .93 * cell, fill, 7)
        else:
            gem(c, x, y, .93 * cell, .93 * cell - 4, fill if fill != "#FFFFFF" else "#F4EEFF", r=7, lip=4)
        if (col, row) in starts:
            c.text("*", x + .47 * cell, y + .55 * cell, 38)
    ax, ay = sq(6, 6)
    mx, my = sq(7.5, 7.5)
    for k, (a, b) in enumerate((((0, 3), (3, 3)), ((0, 0), (0, 3)), ((0, 0), (3, 0)), ((3, 0), (3, 3)))):
        pts = [(ax + a[0] * cell, ay + a[1] * cell), (ax + b[0] * cell, ay + b[1] * cell), (mx, my)]
        c.poly(pts, colours[k], "" if OLD else 'stroke="#FFD66B" stroke-width="3"')
    if not OLD:
        orb(c, mx, my, 20, GOLD)
    if OLD:
        c.circle(120, 1250, 54, "#24282E")
        c.rect(84, 1214, 72, 72, "#FFFFFF", 14)
        c.rect(196, 1222, 150, 60, "#F2635A", 30)
    else:
        tray(c, 74, 1204, 92, 92, "#4A1830", "#8A4FD6", pad=10, r=28)
        gem(c, 84, 1208, 72, 66, "#FFFFFF", r=16)
        gem(c, 196, 1216, 170, 66, "#EE4468", r=22)
    for dx, dy in ((-18, -18), (18, -18), (-18, 0), (18, 0), (-18, 18), (18, 18)):
        c.circle(120 + dx, 1250 + dy - p(0, 6), 7, "#2F1D52")
    c.text("ROLL", p(271, 281), p(1252, 1246), 34)
    return c


def solitaire():
    c = start("#087904", "#0F5A4C", "#07221F", "#2FB08A", "suits")
    nav(c)
    pills(c, "EASY MODE", "SCORE", "40", "ALL TIME", "710", "#054A03")
    u = 720 / 4.46
    w, y0 = .57 * u, 238
    X = lambda g: 360 + g * u - w / 2
    h = w * n.ASPECT
    if not OLD:
        c.poly(chamfered(8, y0 - 10, 424, h + 26, 22), "#00000045")
    for g, s in zip((-1.89, -1.25, -.61, .03), "SHCD"):
        slot(c, X(g), y0, w, s)
    face(c, X(-1.89), y0, w, "A", "S")
    face(c, X(1.89), y0, w, "", "S", back=True)
    for k, (rank, s) in enumerate((("9", "C"), ("4", "H"), ("J", "D"))):
        face(c, X((1.25, 1.03, .81)[2 - k]), y0, w, rank, s)
    tops = (("K", "H"), ("7", "S"), ("Q", "C"), ("5", "D"), ("10", "S"), ("3", "H"), ("8", "C"))
    for col in range(7):
        for row in range(col + 1):
            up = row == col
            face(c, X(-1.89 + .63 * col), 412 + row * 34, w, *(tops[col] if up else ("", "S")), back=not up)
    power(c, 620, 1480, "undo", "Undo")
    return c


def sudoku():
    c = start("#1DA4EF", "#2C1C6A", "#0E0A2C", "#5B5CE0", "tiles")
    nav(c)
    pills(c, None, "CURRENT STREAK", "3", "ALL TIME", "12", "#0D3D5E", "#3FDBB9")
    for k in range(3):
        if not OLD:
            c.circle(318 + k * 55, 289, 25, "#00000045")
        n_heart = "#BB2A27" if OLD else "#FF4F78"
        suit(c, "H", 318 + k * 55, 289 - p(0, 2), 19, n_heart)
    side, gx, gy = 696, 12, 330
    cell = (side - 6 * 3 - 2 * 5) / 9
    off = lambda i: i * cell + (i - i // 3) * 3 + (i // 3) * 5
    if OLD:
        c.rect(gx - 12, gy - 12, side + 24, side + 24, "#414A53", 14)
    else:
        tray(c, gx, gy, side, side, "#4A3490", "#6A50C8", pad=11, r=26)
    puzzle = ("53..7....", "6..195...", ".98....6.", "8...6...3", "4..8.3..1", "7...2...6", ".6....28.", "...419..5", "....8..79")
    for b in range(9):
        bx, by = gx + off(b % 3 * 3), gy + off(b // 3 * 3)
        if OLD:
            c.rect(bx, by, 3 * cell + 6, 3 * cell + 6, "#C3D9E7")
    for r in range(9):
        for k in range(9):
            x, y = gx + off(k), gy + off(r)
            selected = (r, k) == (4, 4)
            peer = (r == 4 or k == 4 or (3 <= r < 6 and 3 <= k < 6))
            if OLD:
                c.rect(x, y, cell, cell, "#A5E6FF" if selected else "#E3F3FF" if peer else "#FFFFFF")
            elif selected:
                gem(c, x + 1, y, cell - 2, cell - 6, GOLD, r=12, lip=6)
            else:
                box = (r // 3 + k // 3) % 2
                c.rect(x, y, cell, cell, "#DCCFFB" if peer else ("#FFFFFF" if box else "#F1ECFC"), 7)
                c.rect(x + 2, y + cell - 7, cell - 4, 5, "#2F1D5218", 2)
            if puzzle[r][k] != ".":
                c.text(puzzle[r][k], x + cell / 2, y + cell / 2, 44, p("#424952", "#2F1D52"), "sans")
    for x, label, kind in ((110, "Undo", "undo"), (277, "Erase", "erase"), (443, "Notes", "pen"), (609, "Hint", "bulb")):
        power(c, x, 1135, kind, label, 2 if kind == "bulb" else None, 100, "#14B5F3", "#A0F0FE")
    for d in range(1, 10):
        x = 9 + (d - 1) * 79
        if OLD:
            c.rect(x, 1265, 74, 110, "#14B5F3D7", 12)
        else:
            gem(c, x + 2, 1264, 70, 102, "#7552D0", r=18, lip=10)
        c.text(str(d), x + 37, 1316, 60, p("#8FDFFFA8", "#FFFFFF"), "sans", shadow=p(None, "#00000055"))
    return c


def hearts():
    c = start("#0C3D51", "#4A1038", "#1A0418", "#C03A6A", "suits")
    cy, u = 806, 110
    top, bottom = 236, cy + 3.3 * u
    if OLD:
        c.rect(14, top, 692, bottom - top, "#F4A842", 60)
        c.rect(26, top + 12, 668, bottom - top - 24, "#145771", 50)
        suit(c, "H", 360, cy, 150, "#13526A")
    else:
        tray(c, 34, top + 20, 652, bottom - top - 40, "#7A1E52", "#8A5A2E", pad=20, r=70)
        c.glow(360, cy, 320, 420, "#FF6A9A", .5)
        c.poly(chamfered(54, top + 40, 612, bottom - top - 80, 44), "none", 'stroke="#FFD66B" stroke-width="2.5" stroke-dasharray="2 12" opacity=".8"')
        suit(c, "H", 360, cy + 6, 156, "#00000030")
        suit(c, "H", 360, cy, 150, "#8E2860")
    nav(c)
    title(c, "EASY", "Round 1", "#192C36")
    for i in range(13):
        face(c, 150 + i * 4 * 0 + (i - 6) * 20 + 178, cy - 2.5 * u - 105, 64, "", "S", True, "#00C2F0")
        for x in (24, 632):
            face(c, x, cy - 175 + i * 22, 64, "", "S", True, "#00C2F0")
    for (rank, s), (dx, dy) in zip((("Q", "S"), ("9", "H"), ("4", "S")), ((-.9, 0), (0, .9), (.9, 0))):
        face(c, 360 + dx * u - 42, cy - dy * u - 58, 84, rank, s)
    for seat, (name, dx, dy) in enumerate((("You", 0, -2.5), ("Bot 1", -1.9, 0), ("Bot 2", 0, 2.5), ("Bot 3", 1.9, 0))):
        x, y = 360 + dx * u, cy - dy * u
        w = 132 if seat == 0 else 100
        if OLD:
            c.rect(x - w / 2, y - 39, w, 78, "#FFD317" if seat == 0 else "#F4A842", 39)
            c.rect(x - w / 2 + 7, y - 32, w - 14, 64, "#FFCF8F", 32)
        else:
            gem(c, x - w / 2, y - 36, w, 66, GOLD if seat == 0 else "#43287A", r=22, lip=8)
        c.text(name, x, y - p(0, 3), 24, p("#BB4242", "#4A2C00" if seat == 0 else "#FFFFFF"), "sans")
    hand = [("2", "C"), ("7", "C"), ("J", "C"), ("3", "D"), ("8", "D"), ("K", "D"), ("5", "S"), ("10", "S"), ("A", "S"), ("4", "H"), ("6", "H"), ("Q", "H"), ("A", "H")]
    for i, (rank, s) in enumerate(hand):
        row, k = (0, i) if i < 6 else (1, i - 6)
        count = 6 if row == 0 else 7
        face(c, 360 - (104 + (count - 1) * 88) / 2 + k * 88, 1262 + row * 112, 104, rank, s)
    return c


# ---- posters (300 x 385, art kept below the title) ---------------------------------------------
def sparks(s, spots):
    for x, y, r in spots:
        s.spark(x, y, r)
    return s


def p_numberdrop():
    s = Scene("#6A3CC0", "#170A38", "#C9A6FF", cx=150, cy=315, yaw=-26, elev=24, scale=1.0)
    s.shadow(0, 0, -10, 150, 80, .6)
    for x, z, w, col, v in ((-66, 0, 62, "#33A8EE", "32"), (2, 0, 62, "#F0508A", "2"), (70, 0, 62, "#FFB520", "8"), (-32, 58, 62, "#FF8A4C", "64")):
        s.box(x - w / 2, -30, w, 56, z, z + 54, col, c=7)
        s.number(v, x, -30, z + 27, 32, "#FFFFFF", "front", dark(col, .45))
    s.trail((150, 140), (150, 205), 4, 34, "#D9C0FF", .8)
    s.box(-34, -30, 68, 56, 146, 206, "#9A63F0", c=8)
    s.number("4", 0, -30, 176, 40, "#FFFFFF", "front", "#3E1C78")
    return sparks(s, ((44, 168, 9), (262, 190, 11), (250, 358, 6)))


def p_numbersums():
    s = Scene("#4E7BF0", "#10164A", "#A8C8FF")
    c = flat_canvas(s)
    c.add('<g transform="translate(21 20) scale(.86) rotate(-8 150 262)">')
    tray(c, 42, 156, 216, 216, "#E9E2FA", "#6A72E0", pad=12, r=26)
    for r, row in enumerate(((1, 5, 4), (7, 2, 6), (3, 8, 9))):
        for k, v in enumerate(row):
            circled = (r, k) in ((0, 0), (1, 1), (2, 2))
            gem(c, 50 + k * 68, 164 + r * 68, 62, 56, GOLD if circled else "#FBF8FF", r=11, lip=7)
            if circled:
                c.circle(81 + k * 68, 192 + r * 68, 24, "none", 'stroke="#4A2C00" stroke-width="5"')
            c.text(str(v), 81 + k * 68, 192 + r * 68, 36, "#2F1D52")
    c.add("</g>")
    return sparks(s, ((266, 140, 11), (30, 150, 7), (278, 356, 7)))


def p_2248():
    s = Scene("#1FA6C8", "#07284A", "#A8F0FF", cx=150, cy=268, yaw=-12, elev=54, scale=1.02)
    s.shadow(0, 0, -30, 160, 140, .55)
    tiles = ((-62, 70, "#F0508A", "2"), (38, 52, "#33A8EE", "4"), (-38, -24, "#2FC47E", "8"), (60, -66, "#FF8A4C", "16"))
    s.line([(x, y, 24) for x, y, _, _ in tiles], "#8A5A00", 18)
    s.line([(x, y, 28) for x, y, _, _ in tiles], "#FFD66B", 12)
    for x, y, col, v in tiles:
        s.box(x - 35, y - 35, 70, 70, 0, 30, col, c=12)
        s.number(v, x, y, 31, 40, "#FFFFFF", "top", dark(col, .45))
    return sparks(s, ((48, 140, 10), (264, 150, 8), (40, 350, 7)))


def p_cardparty():
    s = Scene("#B045C8", "#2A0A52", "#FFB0E8")
    c = flat_canvas(s)
    for i in range(14):
        a = i * math.pi / 7
        c.poly([(150, 262), (150 + 300 * math.cos(a), 262 + 300 * math.sin(a)), (150 + 300 * math.cos(a + .2), 262 + 300 * math.sin(a + .2))], "#FFFFFF", 'opacity=".07"')
    c.add('<g transform="translate(6 -16) scale(.96)">')
    for rot, col, v in ((-36, "#2F7BE8", "4"), (-12, "#27B573", "1"), (12, "#F0446C", "9"), (36, "#FFB520", "7")):
        c.add('<g transform="rotate(%d 150 410)">' % rot)
        c.rect(100, 176, 108, 160, "#00000055", 16)
        c.rect(96, 168, 108, 160, "#FFFFFF", 16, 'stroke="#3A2460" stroke-width="3"')
        c.rect(104, 176, 92, 144, c.grad(light(col, .3), dark(col, .2)), 11)
        c.poly([(150, 200), (188, 248), (150, 296), (112, 248)], "#FFFFFF")
        c.text(v, 150, 248, 46, dark(col, .15))
        c.text(v, 118, 196, 24, "#FFFFFF")
        c.add("</g>")
    c.add("</g>")
    for x, y, col in ((46, 170, GOLD), (252, 156, MINT), (268, 340, SKY), (34, 330, PINK)):
        c.poly(chamfered(x, y, 13, 13, 4), col)
    return sparks(s, ((150, 142, 10), (264, 196, 7)))


def p_flow():
    s = Scene("#4A34A8", "#0C0626", "#A890FF", cx=150, cy=256, yaw=-20, elev=56, scale=.96)
    s.shadow(0, 0, -34, 165, 140, .6)
    for j in range(4):
        for i in range(4):
            s.box(-110 + i * 55, -110 + j * 55, 52, 52, -14, 0, "#3A2A78", c=8)
    for path, col in ((((0, 3), (0, 0), (1, 0)), "#2FD07A"), (((1, 3), (2, 3), (2, 1), (1, 1)), "#FFD21E"), (((3, 3), (3, 0), (2, 0)), "#FF4F78")):
        pts = [(-84 + i * 55, -84 + j * 55) for i, j in path]
        s.line([(x, y, 8) for x, y in pts], dark(col, .45), 22)
        s.line([(x, y, 15) for x, y in pts], col, 19)
        s.line([(x - 3, y + 3, 19) for x, y in pts], light(col, .55), 4)
        for x, y in (pts[0], pts[-1]):
            s.sphere(x, y, 18, 19, col)
    return sparks(s, ((44, 148, 9), (262, 152, 11), (270, 352, 6)))


def p_freecell():
    s = Scene("#2A78C0", "#08183C", "#9FD8FF")
    c = flat_canvas(s)
    for k in range(4):
        x = 20 + k * 67
        c.rect(x, 152, 60, 84, "#00000055", 9, 'stroke="#FFD66B" stroke-width="3"')
        if k != 2:
            suit(c, "SHCD"[k], x + 30, 194, 15, "#FFD66B80")
    c.glow(180, 200, 70, 80, "#FFF2B0", .8)
    c.add('<g transform="rotate(9 185 190)">')
    card(c, 147, 140, 74, "A", "H")
    c.add("</g>")
    for rot, rank, s_ in ((-22, "J", "C"), (-7, "Q", "H"), (8, "K", "S")):
        c.add('<g transform="rotate(%d 140 430)">' % rot)
        card(c, 90, 226, 104, rank, s_)
        c.add("</g>")
    return sparks(s, ((262, 262, 11), (36, 256, 8), (276, 128, 6)))


def p_ludo():
    s = Scene("#7A4AD0", "#1C0A44", "#D0B0FF", cx=150, cy=300, yaw=-18, elev=38, scale=1.05)
    s.shadow(0, 0, -20, 160, 100, .6)
    for x, y, col in ((-62, 55, "#2F9CF0"), (4, 55, "#FFB520"), (-62, -11, "#EE4468"), (4, -11, "#35C071")):
        s.box(x, y - 44, 62, 62, -16, 0, col, c=8)

    def pawn(x, y, col):
        s.disc(x, y, 22, 0, 10, col)
        for i in range(5):
            s.disc(x, y, 18 - i * 2.6, 10 + i * 8, 20 + i * 8, col, bevel=False)
        s.sphere(x, y, 62, 17, col)

    pawn(-70, 40, "#EE4468")
    pawn(78, 34, "#2F9CF0")
    c = flat_canvas(s)
    c.add('<g transform="rotate(-14 158 190)">')
    gem(c, 112, 148, 92, 84, "#FBF8FF", r=18, lip=18)
    for dx, dy in ((-24, -22), (24, -22), (0, 0), (-24, 22), (24, 22)):
        c.circle(158 + dx, 190 + dy, 9, "#3E1C78")
    c.add("</g>")
    return sparks(s, ((52, 150, 10), (256, 164, 9), (262, 356, 6)))


def p_solitaire():
    s = Scene("#1E9A78", "#05291F", "#A8FFDC")
    c = flat_canvas(s)
    c.add('<g transform="translate(18 16) scale(.88)">')
    for k, (rank, s_) in enumerate((("K", "S"), ("Q", "D"), ("J", "C"), ("10", "H"))):
        c.add('<g transform="rotate(%d %d %d)">' % (-9 + k * 6, 80 + k * 46, 230 + k * 24))
        card(c, 32 + k * 46, 168 + k * 30, 104, rank, s_)
        c.add("</g>")
    c.poly([(52, 168), (44, 128), (66, 146), (84, 118), (102, 146), (126, 128), (116, 170)], GOLD, 'stroke="#8A5A00" stroke-width="4" stroke-linejoin="round"')
    c.add("</g>")
    return sparks(s, ((240, 152, 12), (38, 340, 9), (188, 138, 6)))


def p_sudoku():
    s = Scene("#5A4CD8", "#120A3C", "#B8B0FF", cx=150, cy=254, yaw=-22, elev=55, scale=1.0)
    s.shadow(0, 0, -34, 160, 135, .6)
    s.box(-106, -106, 212, 212, -22, -4, "#6A50C8", c=14)
    values = {(0, 2): "5", (1, 2): "3", (2, 1): "8", (0, 0): "9", (2, 2): "1"}
    for j in range(2, -1, -1):
        for i in range(3):
            x, y = -66 + i * 66, -66 + j * 66
            lifted = (i, j) == (1, 1)
            s.box(x - 30, y - 30, 60, 60, -4, 34 if lifted else 8, GOLD if lifted else "#F4EEFF", c=9)
            if lifted:
                s.number("7", x, y, 35, 44, "#4A2C00")
            elif (i, j) in values:
                s.number(values[(i, j)], x, y, 9, 40, "#3E1C78")
    return sparks(s, ((48, 140, 9), (258, 146, 11), (268, 354, 6)))


def p_hearts():
    s = Scene("#D8406A", "#2E0620", "#FFA0C0")
    c = flat_canvas(s)
    c.add('<g transform="rotate(14 216 250)">')
    card(c, 164, 156, 112, "Q", "S")
    c.add("</g>")
    suit(c, "H", 134, 282, 98, "#6E0A30")
    suit(c, "H", 128, 270, 96, c.grad("#FF8AA8", "#E01E56"))
    c.add('<ellipse cx="92" cy="234" rx="24" ry="15" fill="#FFFFFF" opacity=".55" transform="rotate(-36 92 234)"/>')
    c.poly([(100, 184), (92, 146), (114, 162), (132, 134), (150, 162), (174, 146), (164, 186)], GOLD, 'stroke="#8A5A00" stroke-width="4" stroke-linejoin="round"')
    return sparks(s, ((42, 152, 10), (258, 352, 9), (276, 138, 6)))


GAMES = [("115_NUMBERDROP", "Number Drop", "3D", p_numberdrop, number_drop),
         ("111_NUMBERSUMS", "Number Sums", "2D", p_numbersums, number_sums),
         ("83_2248", "2248", "3D", p_2248, number_connect),
         ("102_CARDPARTY", "Card Party", "2D", p_cardparty, card_party),
         ("92_FLOW", "Flow", "3D", p_flow, flow),
         ("93_FREECELL", "FreeCell", "2D", p_freecell, freecell),
         ("70_LUDO", "Ludo", "3D", p_ludo, ludo),
         ("58_SOLITAIRE", "Solitaire", "2D", p_solitaire, solitaire),
         ("59_SUDOKU", "Sudoku", "3D", p_sudoku, sudoku),
         ("98_HEARTS", "Hearts", "2D", p_hearts, hearts)]


BIGGER = {"115_NUMBERDROP": (1.0, 355), "83_2248": (1.12, 370), "70_LUDO": (1.09, 361)}


def poster(gid, make):
    original = f9.HERE
    f9.HERE = TMP
    s = make()
    if gid in BIGGER:  # enlarge the art (not the background) so it fills the card below the title
        k, bottom = BIGGER[gid]
        s.body.insert(2, '<g transform="translate(150 378) scale(%.2f) translate(-150 %d)">' % (k, -bottom))
        s.body.append("</g>")
    s.render((624, 800), gid)
    f9.HERE = original
    im = Image.open(TMP / (gid + ".png")).convert("RGBA")
    mask = Image.new("L", im.size, 0)
    ImageDraw.Draw(mask).polygon([(x * im.width / 300, y * im.height / 385) for x, y in ((22, 0), (278, 0), (300, 22), (300, 363), (278, 385), (22, 385), (0, 363), (0, 22))], fill=255)
    im.putalpha(ImageChops.multiply(im.getchannel("A"), mask))
    return im


def pairs(rows, w, h, name, note):
    """Five games a row, each BEFORE then AFTER."""
    block = 2 * w + 44
    out = Image.new("RGB", (5 * block + 16, 2 * (h + 70) + 40), "#222222")
    pen = ImageDraw.Draw(out)
    big, small = ImageFont.truetype("arialbd.ttf", 20), ImageFont.truetype("arialbd.ttf", 18)
    for i, (game, before, after) in enumerate(rows):
        x, y = 16 + (i % 5) * block, 10 + (i // 5) * (h + 70)
        pen.text((x, y + 4), "%d. %s" % (21 + i, game), fill="white", font=big)
        for k, (im, label, ink) in enumerate(((before, "BEFORE", "#BBBBBB"), (after, "AFTER", "#FFD66B"))):
            px = x + k * (w + 10)
            pen.text((px, y + 32), label, fill=ink, font=small)
            im = im.resize((w, h), Image.LANCZOS)
            out.paste(im, (px, y + 58), im)
    pen.text((16, out.height - 28), note, fill="#BBBBBB", font=small)
    out.save(f9.HERE / name)


def main():
    global OLD
    posters, rows, poster_rows = [], [], []
    for gid, game, _, make, screen in GAMES:
        new = poster(gid, make)
        posters.append(new)
        old = Image.open(f9.ROOT / (f9.POSTERS + gid + ".png")).convert("RGBA")
        poster_rows.append((game, old, new))
        if "apply" in sys.argv:
            new.resize(old.size, Image.LANCZOS).save(f9.ROOT / (f9.POSTERS + gid + ".png"))
        if "posters" not in sys.argv:
            shots = []
            for OLD in (True, False):
                shots.append(screen().save("%s-%d" % (gid, OLD), .5))
            rows.append((game, shots[0], shots[1]))
    n.sheet(posters, ["%d. %s (%s)" % (21 + i, g[1], g[2]) for i, g in enumerate(GAMES)], 312, 400, "next-21-30-posters.png")
    pairs(poster_rows, 260, 333, "before-after-posters-21-30.png", "Mock-ups only; nothing in the app has changed.")
    if rows:
        pairs(rows, 330, 739, "before-after-screens-21-30.png", "Drawings from the code's layout and colours, not screenshots. Example positions and numbers.")


if __name__ == "__main__":
    main()
