"""Mock-ups only (not used by the app): posters and BEFORE / AFTER screens for games 31-40.

AFTER screens are built only from what PocketArcadeApp.GrapeKit already does (flat page colour with pattern,
glow and shade; one bevel overlay; drop shadow; framed tray; thin gold line) plus recolouring, discs and
rotated squares. The functions below copy GrapeKit's numbers, so the drawing does not promise more.
BEFORE screens use the layout and colours of commit 26c5d9f; BEFORE posters are read from that commit.
Not screenshots. Original sprites (fruit, tiles, pieces) are redrawn approximately. Units: the 720 x 1612 page."""
import math

from PIL import Image, ImageChops, ImageDraw

import first9 as f9
from first9 import Scene, light, dark, mix, chamfered
import next10 as n
from next10 import Canvas, icon, flat_canvas, TMP
import next30 as k30

GOLD, PINK, SKY, MINT, VIOLET, ORANGE = "#FFC23D", "#F0508A", "#3FB4F0", "#3FD08A", "#9A63F0", "#FF8A4C"
TRIM = "#FFD66B"
OLD = False


def p(before, after):
    return before if OLD else after


# ---- GrapeKit, drawn --------------------------------------------------------------------------
def stops(c, items, x1=0, y1=0, x2=0, y2=1):
    c.n += 1
    c.defs.append('<linearGradient id="s%d" x1="%s" y1="%s" x2="%s" y2="%s">%s</linearGradient>' % (
        c.n, x1, y1, x2, y2, "".join('<stop offset="%.3f" stop-color="%s" stop-opacity="%.2f"/>' % s for s in items)))
    return "url(#s%d)" % c.n


def bevel(c, x, y, w, h, r):
    """GrapeBevelSprite, nine-sliced: dark lip below, light top edge, soft shade between."""
    r = min(r, w / 2, h / 2)
    lip, edge, top = r * 14 / 40, r * 5 / 40, min(h * .45, r * 40 / 40 + h * .2)
    a = lambda d: min(1, max(0, d / h))
    paint = stops(c, ((0, "#FFFFFF", .55), (a(edge), "#FFFFFF", .55), (a(edge), "#FFFFFF", .28), (a(top), "#FFFFFF", .04),
                      (a(top), "#000000", .0), (a(h - lip), "#000000", .12), (a(h - lip), "#000000", .38), (1, "#000000", .38)))
    c.poly(chamfered(x, y, w, h, r * .7), paint)


def drop(c, x, y, w, h, r, depth):
    c.poly(chamfered(x + 2, y + depth, w, h, min(r, w / 2, h / 2) * .7), "#00000059")


def plate(c, x, y, w, h, colour, r):
    c.poly(chamfered(x, y, w, h, min(r, w / 2, h / 2) * .7), colour)


def gem(c, x, y, w, h, colour, r=16, depth=6):
    drop(c, x, y, w, h, r, depth)
    plate(c, x, y, w, h, colour, r)
    bevel(c, x, y, w, h, r)


def trim(c, x, y, w, h, r, inset=3, colour=TRIM):
    c.poly(chamfered(x + inset, y + inset, w - 2 * inset, h - 2 * inset, max(1, r * .7)), "none",
           'stroke="%s" stroke-width="%.1f" stroke-opacity=".67"' % (colour, max(1.5, r * 5.5 / 40)))


def tray(c, x, y, w, h, inner, rim, pad=14, r=30):
    plate(c, x - pad, y - pad + 12, w + 2 * pad, h + 2 * pad, "#00000059", r)
    plate(c, x - pad, y - pad, w + 2 * pad, h + 2 * pad, rim, r)
    bevel(c, x - pad, y - pad, w + 2 * pad, h + 2 * pad, r)
    plate(c, x - 3, y - 3, w + 6, h + 6, GOLD, max(6, r - pad + 3))
    plate(c, x, y, w, h, inner, max(4, r - pad))


def shine(c, x, y, r):
    """The small white oval already used on Color Connect dots."""
    c.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="#FFFFFF" opacity=".5"/>' % (x - r * .15, y - r * .52, r * .45, r * .28))


def disc(c, x, y, r, colour, depth=7):
    c.circle(x + 2, y + depth, r, "#00000059")
    c.circle(x, y, r, colour)
    shine(c, x, y, r)


def backdrop(colour, motif, light_page=False):
    """GrapeBackdrop: the page colour, then three translucent layers."""
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, colour)
    ink = "#593399" if light_page else "#FFFFFF"
    for row in range(14):
        for col in range(7):
            for x, y, corner in ((col * 128 + 64, row * 128 + 64, False), (col * 128, row * 128, True)):
                if motif == "dots":
                    c.circle(x, y, 3 if corner else 6.5, ink, 'opacity=".12"')
                elif motif == "tiles":
                    c.poly(chamfered(x - 22, y - 22, 44, 44, 8), ink, 'opacity=".045"')
                elif motif == "diamonds":
                    c.poly([(x, y - 28), (x + 28, y), (x, y + 28), (x - 28, y)], "none", 'stroke="%s" stroke-width="3" opacity=".08"' % ink)
                else:
                    n.suit(c, "C" if corner else "H", x, y, 15, ink + "10")
    c.glow(360, 806, 600, 700, "#FFFFFF" if light_page else light(colour, .55), .8 if light_page else .75)
    k = .35 if light_page else 1
    c.rect(0, 0, 720, 1612, stops(c, ((0, "#FFFFFF", .12 * k), (.45, "#FFFFFF", 0), (.45, "#000000", 0), (1, "#000000", .5 * k))))
    return c


def start(old_bg, new_bg, motif, old_ink="#FFFFFF", light_page=False):
    if OLD:
        c = Canvas(720, 1612)
        c.rect(0, 0, 720, 1612, old_bg)
    else:
        c = backdrop(new_bg, motif, light_page)
    c.text("9:41", 40, 38, 26, p(old_ink, "#2F1D52" if light_page else "#FFFFFF"), "sans", "start")
    return c


def nav(c, restart=True):
    for cx, kind in ((66, "back"), (654, "restart")):
        if kind == "restart" and not restart:
            continue
        if OLD:
            c.circle(cx, 164, 48, "#00000022")
            c.circle(cx, 160, 48, "#FFFFFF")
        else:
            c.octagon(cx, 160, 96, "#F1EAFF", lip=6)
        icon(c, kind, cx, 160, 40, p("#CE89AB", "#5B2A9E"))


def mode_pills(c, mode, left, lv, right, rv, old_pill, teal):
    if mode:
        c.rect(257, 94, 206, 28, p(old_pill, "#6B3FB0"), 12)
        c.text(mode, 360, 108, 17, "#FFFFFF", "sans")
    for x, label, value, ink in ((160, left, lv, "#FFFFFF"), (376, right, rv, p(teal, GOLD))):
        if OLD:
            c.rect(x, 123, 184, 81, old_pill, 12)
        else:
            gem(c, x, 123, 184, 81, "#43287A", 18, 7)
        c.text(label, x + 92, 143, 18, "#FFFFFF", "sans")
        c.text(value, x + 92, 177, 34, ink)


def versus(c, tier, left, right):
    c.rect(290, 96, 140, 30, p("#1F252C", "#6B3FB0"), 12)
    c.text(tier, 360, 111, 17, "#FFFFFF", "sans")
    if OLD:
        c.rect(160, 123, 400, 81, "#00000055", 16)
    else:
        gem(c, 160, 123, 400, 81, "#43287A", 20, 8)
    for x, name, v, ink in ((225, "YOU", left, p("#FF5F57", "#FF8AA8")), (495, "BOT", right, p("#00BFF3", "#7FD8FF"))):
        c.text(name, x, 145, 20, ink, "sans")
        c.text(str(v), x, 178, 36)
    c.text("VS", 360, 164, 34)


def power(c, cx, cy, kind, label, size=106, old="#FEBB27", badge=None, caption="#FFFFFF"):
    if OLD:
        c.circle(cx, cy + 5, size / 2, "#00000030")
        c.circle(cx, cy, size / 2, old)
    else:
        c.octagon(cx, cy, size, "#8A4FD6")
        c.poly(chamfered(cx - size / 2, cy - size / 2, size, size, size * .29), "none", 'stroke="#FFD66B" stroke-width="3"')
    icon(c, kind, cx, cy, size * .42, "#FFFFFF")
    if label:
        c.text(label, cx, cy + size / 2 + 28, 24, caption, "sans")
    if badge is not None:
        c.circle(cx + size * .38, cy - size * .38, 21, "#FFFFFF" if OLD else GOLD, 'stroke="#FFFFFF" stroke-width="3"')
        c.text(str(badge), cx + size * .38, cy - size * .38, 23, "#3D2F5C")


# ---- screens -----------------------------------------------------------------------------------
def reversi():
    c = start("#414A53", "#12423F", "diamonds")
    nav(c)
    versus(c, "Easy", 3, 3)
    top, cell = 1612 / 2 - 328, 614 / 8
    if OLD:
        plate(c, 32, top, 656, 656, "#000000", 14)
        c.rect(53, top + 21, 614, 614, "#2FB748", 6)
    else:
        tray(c, 53, top + 21, 614, 614, "#1F9A6E", "#6B46B8", 21, 30)
    for i in range(1, 8):
        for rect in ((53 + i * cell - 2, top + 21, 4, 614), (53, top + 21 + i * cell - 2, 614, 4)):
            c.rect(*rect, p("#414B54", "#14664C"))
    for col, row, black in ((3, 3, False), (4, 4, False), (3, 4, True), (4, 3, True), (2, 4, True), (5, 3, False)):
        x, y = 53 + (col + .5) * cell, top + 21 + (row + .5) * cell
        c.circle(x + 3, y + 5, 33.5, p("#12642470", "#00000066"))
        c.circle(x, y, 33.5, ("#080808" if black else "#414852") if OLD else ("#12081F" if black else "#B9A8E0"))
        c.circle(x, y, 29, ("#2D2D2D" if black else "#FCFCFC") if OLD else ("#33224F" if black else "#FBF8FF"))
        c.circle(x, y, 20, "none", 'stroke="%s" stroke-width="3"' % (("#3E3E3E" if black else "#E2E4E7") if OLD else ("#4D3874" if black else TRIM)))
        if not OLD:
            shine(c, x, y, 29)
    for col, row in ((2, 2), (5, 5), (4, 2)):
        c.circle(53 + (col + .5) * cell, top + 21 + (row + .5) * cell, 12, p("#378C49", "#FFFFFF55"))
    return c


def fruit(c, kind, x, y, s):
    if kind == 0:
        for dx, dy in ((-9, 3), (9, 5), (0, -9)):
            c.circle(x + dx * s, y + dy * s, 11 * s, "#2F6BE0", 'stroke="#15306E" stroke-width="2"')
    elif kind == 1:
        c.path("M%.1f %.1fl%.1f %.1fq%.1f %.1f %.1f 0Z" % (x, y - 20 * s, 21 * s, 30 * s, -21 * s, 16 * s, -42 * s), "#EE3B4E", 'stroke="#1F7A34" stroke-width="3"')
    else:
        c.circle(x, y + 3 * s, 17 * s, "#FF9F2E", 'stroke="#9A5200" stroke-width="2"')
        c.poly([(x, y - 14 * s), (x + 12 * s, y - 22 * s), (x + 6 * s, y - 10 * s)], "#3FB04A")


def tap_match():
    c = start("#6F2D42", "#3D1650", "tiles")
    nav(c)
    if OLD:
        c.rect(271, 119, 178, 27, "#46303A", 13)
    else:
        gem(c, 206, 120, 308, 86, "#46303A", 24, 8)
        gem(c, 270, 107, 179, 29, GOLD, 13, 3)
    c.text("EASY", 360, 122, 17, p("#FFFFFF", "#4A2C00"), "sans")
    c.text("Level 1", 360, 173, 42)
    w, h = 118, 123

    def tile(x, y, kind, locked):
        c.poly(chamfered(x + 3, y + 8, w, h, 16), "#00000055")
        c.rect(x, y, w, h, p("#FFFFFF", "#FBF8FF"), 16, 'stroke="%s" stroke-width="3"' % p("#424952", "#5B3A9E"))
        fruit(c, kind, x + w / 2, y + h / 2, 1.9)
        if locked:
            c.rect(x, y, w, h, "#00000070", 16)
        if not OLD:
            trim(c, x, y, w, h, 18, 6)

    for row in range(3):
        for col in range(4):
            tile(112 + col * 126, 420 + row * 132, (row + col) % 3, (row + col) % 2 == 0)
    for col, kind in enumerate((0, 1, 2)):
        tile(175 + col * 126, 486, kind, False)
    ty = 1232
    if OLD:
        plate(c, 73, ty, 573, 115, "#0000003A", 46)
    else:
        tray(c, 83, ty + 8, 553, 99, "#1C0A30", "#7B52C0", 14, 40)
    for s in range(7):
        c.rect(360 + (s - 3) * 78 - 35, ty + 20, 70, 75, p("#FAFFD728", "#FFD66B22"), 16)
    for s, kind in enumerate((0, 0)):
        tile_x = 360 + (s - 3) * 78 - 35
        c.rect(tile_x, ty + 20, 70, 75, "#FBF8FF", 12, 'stroke="%s" stroke-width="3"' % p("#424952", "#5B3A9E"))
        fruit(c, kind, tile_x + 35, ty + 58, 1.15)
    for cx, kind, label in ((199, "undo", "Undo"), (360, "bulb", "Hint"), (521, "restart", "Reshuffle")):
        power(c, cx, 1480, kind, label, badge=1)
    return c


def slide():
    c = start("#CF806F", "#4A1F55", "dots")
    nav(c)
    mode_pills(c, "EASY MODE", "SCORE", "128", "ALL TIME", "2048", "#50312E", "#36C7B5")
    undo_cy = 1612 - 208
    top, bottom = 230, undo_cy - 93
    w = min(691, bottom - top)
    s = w / 691
    bx, by = (720 - w) / 2, top + (bottom - top - 688 * s) * .593
    if OLD:
        plate(c, bx, by, w, 688 * s, "#85555F", 14)
    else:
        tray(c, bx + 8, by + 8, w - 16, 688 * s - 16, "#2B1247", "#8A4FD6", 16, 32)
    old = {2: "#FFF2E2", 4: "#FFE9CD", 8: "#FFC477", 16: "#FFA762", 32: "#FF8456", 64: "#FF5F57", 128: "#C0C87D"}
    new = {2: "#F6F0FF", 4: "#E4D6FF", 8: "#FFC23D", 16: "#FF9F4C", 32: "#FF7A6B", 64: "#F0508A", 128: "#C05AE0"}
    values = [0, 2, 0, 0, 4, 8, 0, 2, 16, 32, 2, 0, 128, 64, 4, 2]
    for i, v in enumerate(values):
        x, y = bx + (24 + i % 4 * 166.5) * s, by + (24 + i // 4 * 165.5) * s
        c.rect(x, y, 144 * s, 143 * s, p("#9D7576", "#43266B"), 6 * s)
        if v:
            if OLD:
                c.rect(x, y, 144 * s, 143 * s, old[v], 6 * s)
            else:
                gem(c, x, y, 144 * s, 143 * s, new[v], 20 * s, 8)
            c.text(str(v), x + 72 * s, y + 72 * s, (64 if v < 100 else 54) * s, ("#424952" if v <= 8 else "#FFFFFF") if OLD else ("#3A2066" if v <= 8 else "#FFFFFF"))
    power(c, 360, undo_cy, "undo", "Undo", 126, badge=3)
    return c


def connect_four():
    c = start("#50596A", "#241A63", "dots")
    nav(c)
    versus(c, "Easy", 0, 0)
    top = 1612 / 2 - 279
    c.rect(14, top + 20, 692, 662, p("#545967", "#160C38"))
    discs = {(5, 2): 1, (5, 3): 2, (4, 3): 1, (5, 4): 2, (4, 2): 2, (3, 3): 1}
    red, blue = p("#FF5F57", "#FF4F78"), p("#00BFF3", "#2FC8F5")
    for (row, col), who in discs.items():
        x, y = 57 + col * 100.67, top + 63 + row * 101.9
        c.circle(x, y, 48, red if who == 1 else blue)
        if not OLD:
            c.circle(x, y, 30, "none", 'stroke="#FFFFFF" stroke-width="5" opacity=".35"')
            shine(c, x, y, 40)
    holes = "".join("M%.1f %.1fa38.5 38.5 0 1 0 77 0a38.5 38.5 0 1 0 -77 0Z" % (57 + col * 100.67 - 38.5, top + 63 + row * 101.9) for row in range(6) for col in range(7))
    slab = "M52 %.1fH668Q723 %.1f 723 %.1fV%.1fQ723 %.1f 668 %.1fH52Q-3 %.1f -3 %.1fV%.1fQ-3 %.1f 52 %.1fZ" % (
        top, top, top + 55, top + 633, top + 688, top + 688, top + 688, top + 633, top + 55, top, top)
    if not OLD:
        c.path(slab + holes, "#00000059", 'fill-rule="evenodd" transform="translate(2 14)"')
    c.path(slab + holes, p("#1E2730", "#4B32A8"), 'fill-rule="evenodd"')
    for row in range(6):
        for col in range(7):
            c.circle(57 + col * 100.67, top + 63 + row * 101.9, 42.5, "none", 'stroke="%s" stroke-width="8"' % p("#0B0F14", "#7A5CD8"))
    x = 57 + 3 * 100.67
    if OLD:
        c.circle(x, top - 52, 48, red)
    else:
        disc(c, x, top - 56, 48, red)
    return c


def tic_tac_toe():
    c = start("#414A53", "#2A1660", "diamonds")
    nav(c, restart=False)
    versus(c, "Easy", 1, 0)
    top = 1612 / 2 - 231.5
    if not OLD:
        tray(c, 118, top - 10, 484, 484, "#1B0E40", "#7B52C0", 16, 36)
    for x, y, w, h in ((267, top, 25, 464), (428, top, 25, 464), (128, top + 139, 464, 25), (128, top + 300, 464, 25)):
        if OLD:
            c.rect(x, y, w, h, "#000000", 12)
        else:
            gem(c, x, y, w, h, "#9A72E8", 12, 6)
    cx, cy = (198, 359.5, 520), (top + 70, top + 231.5, top + 392)
    for cell, who in ((4, 1), (0, 2), (2, 1), (6, 2), (5, 1)):
        x, y = cx[cell % 3], cy[cell // 3]
        for dx, dy, colour, show in ((2, 8, "#00000059", not OLD), (0, 0, p("#FF5F57", "#FF4F78") if who == 1 else p("#01ADF5", "#33C4FF"), True)):
            if not show:
                continue
            if who == 1:
                for sx in (1, -1):
                    c.path("M%.1f %.1fL%.1f %.1f" % (x - 40 * sx + dx, y - 40 + dy, x + 40 * sx + dx, y + 40 + dy), extra='stroke="%s" stroke-width="30" stroke-linecap="round"' % colour.replace("00000059", "000000"))
            else:
                c.circle(x + dx, y + dy, 45, "none", 'stroke="%s" stroke-width="27"' % colour.replace("00000059", "000000"))
    return c


def word_guess():
    c = start("#FFECCE", "#EFE9FF", "tiles", "#424952", True)
    if not OLD:
        c.octagon(66, 160, 108, "#8A5FD0", lip=7)
    nav(c, restart=False)
    c.circle(654, 164 if OLD else 160, 48, "#FFFFFF", 'stroke="#C3BAB2" stroke-width="2"')
    c.rect(620, 140, 68, 40, "#21468B", 4)
    c.path("M620 140l68 40M688 140l-68 40", extra='stroke="#FFFFFF" stroke-width="9"')
    c.path("M654 140v40M620 160h68", extra='stroke="#CF142B" stroke-width="10"')
    mode_pills(c, "", "CURRENT STREAK", "2", "ALL TIME", "5", "#4F3B32", "#36C7B5")
    h = 1612
    submit_cy = h - 257
    kb = submit_cy - 70 - (3 * 86 + 24)
    space = kb - 64 - 248
    t = min(100, (space - 50) / 6)
    bx, by = (720 - t * 5 - 40) / 2, 248 + (space - t * 6 - 50) / 2
    green, yellow, grey = p("#32B744", "#2FBE7A"), p("#FFBF2F", "#F5B22E"), p("#565758", "#6A5A8C")
    guesses = (("PLANT", (0, 1, 0, 2, 0)), ("SCORE", (2, 0, 0, 1, 0)))
    for row in range(6):
        for col in range(5):
            x, y = bx + col * (t + 10), by + row * (t + 10)
            if row < 2:
                fill = (grey, yellow, green)[guesses[row][1][col]]
                if OLD:
                    plate(c, x, y, t, t, fill, t * .12)
                else:
                    gem(c, x, y, t, t, fill, t * .16, 5)
                c.text(guesses[row][0][col], x + t / 2, y + t / 2, t * .6)
            else:
                plate(c, x, y, t, t, p("#F8E8D1", "#C9B8F0"), t * .12)
                plate(c, x + 3, y + 3, t - 6, t - 6, p("#FFECCE", "#FFFFFF"), t * .12 - 3)
    kw = (720 - 28 - 63) / 10
    state = {"A": green, "S": green, "O": yellow, "L": yellow, "P": grey, "N": grey, "T": grey, "C": grey, "R": grey, "E": grey}

    def key(x, y, w, label, fill, ink):
        if OLD:
            plate(c, x, y, w, 86, fill, 12)
        else:
            gem(c, x, y, w, 86, fill, 16, 6)
        c.text(label, x + w / 2, y + 44, 40, ink)

    for r, row in enumerate(("QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM")):
        total = len(row) * (kw + 7) - 7 + ((kw * 1.4 + 7) if r == 2 else 0)
        x, y = (720 - total) / 2, kb + r * 98
        for ch in row:
            fill = state.get(ch, p("#F1D7B9", "#FFFFFF"))
            ink = "#FFFFFF" if ch in state else p("#424952", "#3A2066")
            if ch in state and state[ch] == grey:
                ink = p("#A9AEB4", "#CFC4EA")
            key(x, y, kw, ch, fill, ink)
            x += kw + 7
        if r == 2:
            key(x, y, kw * 1.4, "<", p("#F1D7B9", "#FFFFFF"), p("#424952", "#3A2066"))
    if OLD:
        plate(c, 111, submit_cy - 35, 430, 80, "#92979E", 20)
        plate(c, 111, submit_cy - 40, 430, 80, "#AEB4BC", 20)
    else:
        gem(c, 111, submit_cy - 40, 430, 80, "#A89CC4", 22, 7)
    c.text("SUBMIT", 326, submit_cy, 40, p("#EEEEEE", "#FFFFFF"))
    power(c, 610, submit_cy, "bulb", "Hint", 100, "#E273A0", caption=p("#E273A0", "#6B3FB0"))
    return c


def minesweeper():
    c = start("#414A53", "#241C52", "tiles")
    nav(c)
    mode_pills(c, "EASY MODE", "SOLVED", "3", "BEST TIME", "41", "#1A191F", "#41D8B7")
    top, bottom = 290, 1347
    pitch = min(721 / 8, (bottom - top + 7) / 8)
    gap, t = pitch * .091, pitch * .909
    size = pitch * 8 - gap
    bx, by = (720 - size) / 2, top + (bottom - top - size) / 2
    if not OLD:
        tray(c, bx + 2, by - 4, size - 4, size + 8, "#171034", "#5B4AB0", 10, 24)
    opened = {(2, 2): 0, (3, 2): 1, (4, 2): 1, (2, 3): 1, (3, 3): 0, (4, 3): 2, (2, 4): 1, (3, 4): 3, (4, 4): 0, (5, 3): 1}
    inks = {1: p("#04BFEB", "#5FD8FF"), 2: p("#34B347", "#57E08A"), 3: p("#FF5E55", "#FF7A8F")}
    for row in range(8):
        for col in range(8):
            x, y = bx + col * pitch, by + row * pitch
            if (col, row) in opened:
                v = opened[(col, row)]
                if v:
                    c.text(str(v), x + t / 2, y + t / 2, t * .82, inks[v])
                continue
            c.rect(x + 2, y + 6, t, t, "#00000059", t * .12)
            c.rect(x, y, t, t, p("#EEF8FA", "#E6DCFF"), t * .12)
            c.rect(x + 4, y + t - 11, t - 8, 7, p("#CBD9DC", "#B3A0E4"), 3)
            if (col, row) in ((1, 2), (5, 5)):
                c.path("M%.1f %.1fV%.1f" % (x + t * .4, y + t * .2, y + t * .78), extra='stroke="#424952" stroke-width="6"')
                c.poly([(x + t * .43, y + t * .2), (x + t * .74, y + t * .34), (x + t * .43, y + t * .49)], p("#E5231B", "#F0326A"))
    y = 1402
    if OLD:
        plate(c, 28, y, 151, 77, "#76849F", 38)
    else:
        gem(c, 28, y, 151, 77, "#6B4BB8", 38, 7)
    c.circle(65, y + 38, 18, "#2C2F36")
    c.text("6", 128, y + 39, 52)
    if OLD:
        plate(c, 225, 1377, 268, 127, "#282B30", 16)
        plate(c, 233, 1385, 122, 111, "#78C63F", 6)
        plate(c, 363, 1385, 122, 111, "#50596A", 6)
    else:
        gem(c, 225, 1377, 268, 127, "#39246E", 22, 8)
        gem(c, 233, 1385, 122, 111, "#2FBE7A", 16, 4)
        gem(c, 363, 1385, 122, 111, "#5C4A8C", 16, 4)
    c.path("M268 1466l48 -48", extra='stroke="#FFFFFF" stroke-width="14" stroke-linecap="round"')
    c.path("M410 1470v-60l44 18 -44 18", "#FFFFFF", 'stroke="#FFFFFF" stroke-width="8" stroke-linejoin="round"')
    power(c, 618, 1437, "bulb", "", 100, "#FDC032", badge=1)
    return c


def line(c, a, b, colour, width, shadow):
    if shadow:
        c.path("M%.1f %.1fL%.1f %.1f" % (a[0] + 2, a[1] + 7, b[0] + 2, b[1] + 7), extra='stroke="#000000" stroke-opacity=".3" stroke-width="%d" stroke-linecap="round"' % width)
    c.path("M%.1f %.1fL%.1f %.1f" % (a + b), extra='stroke="%s" stroke-width="%d" stroke-linecap="round"' % (colour, width))


def hangman():
    c = start("#305872", "#1D1750", "dots")
    nav(c, restart=False)
    mode_pills(c, "", "CURRENT STREAK", "2", "ALL TIME", "5", "#131F2B", "#3FDBB9")
    plate(c, 24, 238, 686, 1128, p("#28485F", "#00000059"), 30)
    if OLD:
        plate(c, 16, 222, 687, 1123, "#814781", 30)
        plate(c, 16, 222, 679, 1115, "#915999", 30)
    else:
        gem(c, 16, 222, 679, 1115, "#7B46B8", 34, 10)
    plate(c, 38, 232, 640, 1092, p("#F8E1B3", GOLD), 22)
    plate(c, 62, 250, 594, 1058, p("#FDF5E4", "#F7F2FF"), 14)
    for x, y, w, h, col in ((120, 335, 190, 417, p("#FDEDCC", "#E9DEFF")), (368, 425, 232, 327, p("#FDEDCC", "#E9DEFF")),
                            (228, 578, 112, 174, p("#FBE4BE", "#DCCBFF")), (455, 528, 145, 224, p("#FBE4BE", "#DCCBFF"))):
        c.path("M%d %dv%dq0 -%d %d -%dq%d 0 %d %dv%dZ" % (x, y + h, -h + w // 2, w // 2, w // 2, w // 2, w // 2, w // 2, w // 2, h - w // 2), col)
    for x in (110, 600):
        c.circle(x, 276, 17, p("#542C5C", "#3A1C6E"))
        c.rect(x - 10, 204, 20, 80, p("#8E97A6", "#E9B33A"), 10)
        c.rect(x - 5, 212, 5, 40, p("#C4CAD4", "#FFE6A0"), 2)
    if OLD:
        plate(c, 114, 752, 491, 22, "#FD9441", 11)
    else:
        gem(c, 114, 752, 491, 22, "#FF9F4C", 11, 6)
    s = not OLD
    line(c, (216, 751), (216, 390), p("#CE1E2B", "#C8386A"), 19, s)
    line(c, (216, 390), (451, 390), p("#E75836", "#E0508A"), 20, s)
    line(c, (230, 495), (322, 405), p("#E02A36", "#C8386A"), 20, s)
    ink = p("#342624", "#2F1D52")
    line(c, (400, 384), (400, 463), ink, 12, s)
    c.circle(400, 500, 31.5, "none", 'stroke="%s" stroke-width="12"' % ink)
    line(c, (400, 538), (400, 632), ink, 12, s)
    word, pitch = "PLANET", min(89.5, 486 / 5)
    left = 360 - (5 * pitch + 64) / 2
    for i, ch in enumerate(word):
        c.rect(left + i * pitch, 968, 64, 10, p("#000000", "#2F1D52"), 1)
        if ch in "AE":
            c.text(ch, left + i * pitch + 32, 934, 58, p("#824780", "#7B3FC0"))
    for r, (row, x0, y) in enumerate((("QWERTYUIOP", 102.5, 1069), ("ASDFGHJKL", 131, 1134), ("ZXCVBNM", 188, 1199))):
        for k, ch in enumerate(row):
            x = x0 + k * 57.2
            if ch in "AE":
                c.rect(x - 26, y - 26, 52, 52, "#FFFFFF", 9)
            elif not OLD:
                gem(c, x - 26, y - 26, 52, 52, "#E4D8FF", 12, 4)
            c.text(ch, x, y - 2, 43, p("#32B747", "#1F9A55") if ch in "AE" else p("#424851", "#3A2066"))
            if ch in "SO":
                line(c, (x - 18, y + 20), (x + 18, y - 22), "#342825", 8, False)
    power(c, 360, 1315, "bulb", "", 95, "#FDBF2E", badge=1)
    return c


def sector(c, cx, cy, r0, r1, a0, a1, fill, extra=""):
    pt = lambda r, a: "%.1f %.1f" % (cx + r * math.cos(math.radians(a)), cy - r * math.sin(math.radians(a)))
    big = 1 if a1 - a0 > 180 else 0
    c.path("M%sA%d %d 0 %d 0 %sL%sA%d %d 0 %d 1 %sZ" % (pt(r1, a0), r1, r1, big, pt(r1, a1), pt(r0, a1), r0, r0, big, pt(r0, a0)), fill, extra)


def sound():
    c = start("#375874", "#1B1650", "diamonds")
    nav(c, restart=False)
    mode_pills(c, "EASY MODE", "SCORE", "4", "ALL TIME", "9", "#121F2C", "#3DDDB9")
    cy = 806
    c.circle(382, cy + 38, 328, p("#2E4A60", "#00000059"))
    if OLD:
        c.circle(360, cy, 328, "#18191C")
        c.circle(360, cy, 311, "#262528")
    else:
        c.circle(360, cy, 330, GOLD)
        c.circle(360, cy, 322, "#241249")
        c.circle(360, cy, 311, "#170C33")
    colours = p(("#16CFFC", "#78C63F", "#FC5F58"), ("#2FC8F5", "#3FD08A", "#FF4F78"))
    # Easy has three pads of 120 degrees: blue turned +120, green 0, red -120.
    for i, turn in enumerate((120, 0, -120)):
        if not OLD:
            sector(c, 360, cy + 9, 126, 296, turn - 27, turn + 87, "#00000059")
        sector(c, 360, cy, 126, 296, turn - 27, turn + 87, colours[i])
        mid = math.radians(turn + 30)
        c.path("M%.1f %.1fA265 265 0 0 0 %.1f %.1f" % (360 + 265 * math.cos(mid - .35), cy - 265 * math.sin(mid - .35), 360 + 265 * math.cos(mid + .35), cy - 265 * math.sin(mid + .35)),
               extra='stroke="#FFFFFF" stroke-width="16" stroke-linecap="round" opacity=".45"')
    c.circle(360, cy, 122, p("#1D1D1F", GOLD))
    c.circle(360, cy, 110, p("#28282A", "#2E1760"))
    c.text("SCORE:", 360, cy - 26, 37)
    c.text("4", 360, cy + 32, 58, p("#FFFFFF", GOLD))
    return c


def snake():
    c = start("#00C2F0", "#2B1860", "dots")
    nav(c)
    mode_pills(c, "EASY MODE", "SCORE", "7", "ALL TIME", "23", "#0E4C66" if OLD else "#43287A", "#36C7B5")
    cols, rows = 14, 21
    top, bottom = 232, 1612 - 28
    k = min((720 - 24) / (cols + 2), (bottom - top) / (rows + 2))
    bw, bh = k * (cols + 2), k * (rows + 2)
    bx, by = (720 - bw) / 2, top + (bottom - top - bh) / 2
    if OLD:
        plate(c, bx, by, bw, bh, "#16324C", .3 * k)
    else:
        gem(c, bx, by, bw, bh, "#6B46B8", .8 * k, 10)
        plate(c, bx + k - 3, by + k - 3, cols * k + 6, rows * k + 6, GOLD, 4)
    ax, ay = bx + k, by + k
    c.rect(ax, ay, cols * k, rows * k, p("#FFEAB0", "#EFE8FF"))
    stripe = p("#FFC578", "#8A63D8")
    for x in range(1, cols, 2):
        c.rect(ax + x * k, ay, k, rows * k, stripe, 0, 'opacity=".2"')
    for y in range(1, rows, 2):
        c.rect(ax, ay + y * k, cols * k, k, stripe, 0, 'opacity=".2"')
    body = [(9, 7), (8, 7), (7, 7), (6, 7), (6, 8), (6, 9), (6, 10), (6, 11), (6, 12), (5, 12), (4, 12)]
    at = lambda cell: (ax + (cell[0] + .5) * k, ay + (cell[1] + .5) * k)
    if not OLD:
        for cell in body:
            c.circle(at(cell)[0] + 2, at(cell)[1] + 7, k * .5, "#00000045")
    for cell in reversed(body):
        x, y = at(cell)
        c.circle(x, y, k * .55, p("#498251", "#1E8A5C"))
        c.circle(x, y, k * .43, p("#32B744", "#3FD08A"))
        c.circle(x, y, k * .18, p("#76CA3E", TRIM))
    hx, hy = at(body[0])
    for dy in (-.32, .32):
        c.circle(hx + k * .1, hy + dy * k, k * .3, "#F7EFD6", 'stroke="#3D994A" stroke-width="2"')
        c.circle(hx + k * .2, hy + dy * k, k * .13, "#1B1B1B")
    x, y = at((10, 13))
    if OLD:
        c.circle(x, y, k * .52, "#95413D")
        c.circle(x, y, k * .4, "#FF5F57")
    else:
        disc(c, x, y, k * .5, "#F0326A", 6)
    return c


# ---- posters (300 x 385, art kept below the title) ---------------------------------------------
sparks = k30.sparks


def p_reversi():
    s = Scene("#2AA47C", "#07302E", "#A8FFE0", cx=150, cy=262, yaw=-20, elev=48, scale=1.0)
    s.shadow(0, 0, -34, 165, 135, .6)
    s.box(-112, -112, 224, 224, -30, -6, "#6B46B8", c=16)
    for j in range(4):
        for i in range(4):
            s.box(-100 + i * 50, -100 + j * 50, 48, 48, -6, 0, "#1F9A6E", c=4)
    for i, j, col in ((0, 3, "#FBF8FF"), (3, 3, "#33224F"), (1, 2, "#FBF8FF"), (2, 2, "#33224F"), (1, 1, "#33224F"), (2, 1, "#FBF8FF"), (3, 0, "#FBF8FF"), (0, 0, "#33224F")):
        s.disc(-75 + i * 50, -75 + j * 50, 21, 0, 12, col)
    s.disc(75, -25, 22, 62, 74, "#33224F")   # a disc turning over
    s.disc(75, -25, 22, 74, 80, "#FBF8FF")
    return sparks(s, ((46, 146, 9), (260, 150, 11), (270, 352, 6)))


def p_tapmatch():
    s = Scene("#F0707E", "#561038", "#FFC0C8")
    c = flat_canvas(s)
    for x, y, rot, kind in ((48, 150, -14, 0), (168, 146, 11, 2), (62, 252, 8, 2), (158, 256, -10, 0), (104, 192, -2, 1)):
        c.add('<g transform="rotate(%d %d %d)">' % (rot, x + 45, y + 50))
        gem(c, x, y, 90, 98, "#FBF8FF", 22, 12)
        trim(c, x, y, 90, 98, 22, 7, "#E7A93A")
        fruit(c, kind, x + 45, y + 50, 1.7)
        c.add("</g>")
    return sparks(s, ((266, 270, 10), (34, 346, 8), (150, 146, 8)))


def p_2048():
    s = Scene("#9A5AC0", "#2A0C44", "#FFD66B", cx=150, cy=290, yaw=-18, elev=40, scale=1.05)
    s.shadow(0, 0, -30, 165, 100, .6)
    for x, y, col, v, size in ((-80, 40, "#F0508A", "512", 28), (82, 40, "#FF9F4C", "256", 28), (-76, -36, "#C05AE0", "128", 28), (80, -36, "#FF7A6B", "64", 34)):
        s.box(x - 36, y - 32, 72, 64, -16, 16, col, c=10)
        s.number(v, x, y, 17, size, "#FFFFFF", "top", dark(col, .45))
    s.glow(150, 232, 96, 96, "#FFF2B0", .85)
    s.box(-58, -36, 116, 62, 40, 142, "#FFB520", c=12)
    s.number("2048", 0, -36, 91, 40, "#FFFFFF", "front", "#8A5A00")
    return sparks(s, ((60, 150, 12), (244, 162, 14), (212, 132, 6), (270, 352, 6)))


def p_connect4():
    s = Scene("#5A48D0", "#120A44", "#B0A8FF")
    c = flat_canvas(s)
    c.add('<g transform="rotate(-6 150 268)">')
    gem(c, 40, 164, 220, 196, "#6A50D0", 26, 14)
    trim(c, 40, 164, 220, 196, 26, 6)
    fill = {(3, 0): "r", (3, 1): "b", (3, 2): "r", (3, 3): "b", (2, 1): "r", (2, 2): "b", (1, 2): "r", (3, 4): "r", (2, 3): "b"}
    for row in range(4):
        for col in range(5):
            x, y = 62 + col * 44, 188 + row * 48
            colour = {"r": "#FF4F78", "b": "#2FC8F5"}.get(fill.get((row, col)))
            c.circle(x, y, 18, "#160C38", 'stroke="#8A72E8" stroke-width="3"')
            if colour:
                c.circle(x, y, 16, c.grad(light(colour, .45), dark(colour, .22)))
                shine(c, x, y, 15)
    c.add("</g>")
    c.glow(196, 142, 40, 40, "#FFB0C0", .8)
    c.circle(196, 142, 20, c.grad("#FF9AB4", "#C92454"))
    shine(c, 196, 142, 19)
    return sparks(s, ((58, 142, 10), (266, 152, 8), (36, 354, 6)))


def p_tris():
    s = Scene("#2AA8E0", "#0A2260", "#A8E8FF", cx=150, cy=258, yaw=-20, elev=50, scale=1.0)
    s.shadow(0, 0, -34, 160, 135, .6)
    s.box(-108, -108, 216, 216, -24, -8, "#3A2A88", c=18)
    for t in (-36, 36):
        s.box(t - 6, -100, 12, 200, -8, 12, "#B9A8F0", c=5)
        s.box(-100, t - 6, 200, 12, -8, 12, "#B9A8F0", c=5)
    for x, y in ((0, 0), (70, -68), (-70, 68)):
        s.line([(x - 21, y - 21, 14), (x + 21, y + 21, 14)], "#8A1434", 19)
        s.line([(x - 21, y + 21, 14), (x + 21, y - 21, 14)], "#8A1434", 19)
        s.line([(x - 21, y - 21, 22), (x + 21, y + 21, 22)], "#FF5A82", 16)
        s.line([(x - 21, y + 21, 22), (x + 21, y - 21, 22)], "#FF5A82", 16)
    for x, y in ((70, 68), (-70, -68)):
        ring = [(x + 23 * math.cos(a * math.pi / 12), y + 23 * math.sin(a * math.pi / 12)) for a in range(25)]
        s.line([(a, b, 10) for a, b in ring], "#0A5A86", 15)
        s.line([(a, b, 20) for a, b in ring], "#5FD8FF", 12)
    return sparks(s, ((48, 148, 9), (260, 150, 11), (268, 354, 6)))


def p_wordle():
    s = Scene("#8A6AE8", "#231050", "#D8CCFF")
    c = flat_canvas(s)
    c.add('<g transform="rotate(-7 150 262)">')
    for row, (word, colours) in enumerate((("WORD", ("#6A5A8C", "#F5B22E", "#6A5A8C", "#2FBE7A")), ("GAME", ("#F5B22E", "#6A5A8C", "#2FBE7A", "#2FBE7A")), ("PLAY", ("#2FBE7A",) * 4))):
        for col, ch in enumerate(word):
            lift = 8 if row == 2 else 0
            x, y = 40 + col * 57, 158 + row * 64 - lift
            gem(c, x, y, 52, 54, colours[col], 12, 8 + lift)
            c.text(ch, x + 26, y + 27, 34, shadow="#00000055")
    c.add("</g>")
    return sparks(s, ((262, 138, 11), (34, 354, 9), (276, 346, 6)))


def p_minesweeper():
    s = Scene("#5060C8", "#101040", "#A8B8FF", cx=150, cy=268, yaw=-22, elev=50, scale=1.02)
    s.shadow(0, 0, -34, 165, 130, .6)
    raised = [(i, j) for j in range(3, -1, -1) for i in range(4)]
    for i, j in raised:
        x, y = -81 + i * 54, -81 + j * 54
        if (i, j) in ((1, 1), (2, 2), (0, 2)):
            s.box(x - 25, y - 25, 50, 50, -12, -4, "#2A2260", c=6)
            s.number({(1, 1): "1", (2, 2): "2", (0, 2): "3"}[(i, j)], x, y, -3, 34, {(1, 1): "#5FD8FF", (2, 2): "#57E08A", (0, 2): "#FF7A8F"}[(i, j)])
        else:
            s.box(x - 25, y - 25, 50, 50, -12, 14, "#E6DCFF", c=8)
    for x, y in ((27, -27), (-81, -81)):
        s.line([(x, y, 14), (x, y, 70)], "#2F1D52", 5)
        s.poly([(x, y, 70), (x + 30, y, 58), (x, y, 46)], "#F0326A", 'stroke="#8A1038" stroke-width="2"')
    s.sphere(81, 27, 32, 22, "#33293F")
    for a in range(8):
        c = flat_canvas(s)
        px, py, _ = s.p(81, 27, 32)
        c.path("M%.1f %.1fl%.1f %.1f" % (px + 18 * math.cos(a * .785), py + 18 * math.sin(a * .785), 9 * math.cos(a * .785), 9 * math.sin(a * .785)), extra='stroke="#33293F" stroke-width="5" stroke-linecap="round"')
    return sparks(s, ((46, 150, 10), (262, 154, 8), (268, 354, 6)))


def p_hangman():
    s = Scene("#FF9A5A", "#6A1E3A", "#FFE0B0")
    c = flat_canvas(s)
    gem(c, 44, 344, 212, 22, "#8A3FB0", 11, 8)
    for a, b, col, w in (((82, 346), (82, 150), "#A8245A", 18), ((82, 150), (216, 150), "#E0508A", 18), ((84, 206), (134, 154), "#C8386A", 14)):
        line(c, a, b, col, w, True)
    for a, b in (((194, 150), (194, 190)), ((194, 244), (194, 298)), ((194, 256), (228, 232)), ((194, 256), (160, 232)), ((194, 298), (222, 336)), ((194, 298), (166, 336))):
        line(c, a, b, "#2F1D52", 10, True)
    c.circle(196, 224, 27, "#00000040")
    c.circle(194, 217, 27, c.grad("#FFF6DC", "#F2CF9A"), 'stroke="#2F1D52" stroke-width="7"')
    for x in (184, 204):
        c.circle(x, 213, 4, "#2F1D52")
    c.path("M183 228q11 8 22 0", extra='stroke="#2F1D52" stroke-width="4" stroke-linecap="round"')
    for x, y, ch, rot in ((236, 176, "A", 12), (116, 262, "?", -10), (254, 288, "Z", -8)):
        c.add('<g transform="rotate(%d %d %d)">' % (rot, x, y))
        gem(c, x - 19, y - 19, 38, 38, "#F6F0FF", 9, 6)
        c.text(ch, x, y, 25, "#5B2A9E")
        c.add("</g>")
    return sparks(s, ((40, 146, 8), (262, 146, 10)))


def p_simon():
    s = Scene("#3A4CB8", "#0C0A36", "#8FB0FF", cx=150, cy=264, yaw=0, elev=52, scale=1.04)
    s.shadow(0, 0, -34, 165, 140, .6)
    s.disc(0, 0, 116, -34, -12, "#FFB520")
    s.disc(0, 0, 108, -12, -8, "#241249")
    for a0, col, lift in ((2, "#3FD08A", 6), (92, "#2FC8F5", 26), (182, "#FFB520", 6), (272, "#FF4F78", 6)):
        arc = [math.radians(a0 + i * 86 / 10) for i in range(11)]
        s.prism([(100 * math.cos(a), 100 * math.sin(a)) for a in arc] + [(42 * math.cos(a), 42 * math.sin(a)) for a in reversed(arc)], -8, lift, col, bevel=False)
    s.disc(0, 0, 34, -8, 20, "#2E1760")
    x, y, _ = s.p(-60, 62, 28)
    s.glow(x, y, 56, 44, "#D8F8FF", .85)
    c = flat_canvas(s)
    for x, y, sz in ((48, 150, 1), (254, 168, .8)):
        c.circle(x, y + 18 * sz, 9 * sz, GOLD)
        c.path("M%.1f %.1fv%.1fl%.1f %.1f" % (x + 8 * sz, y + 18 * sz, -34 * sz, 15 * sz, 8 * sz), extra='stroke="%s" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"' % GOLD)
    return sparks(s, ((248, 346, 8), (46, 352, 6)))


def p_snake():
    s = Scene("#3AA878", "#082A3C", "#B8FFD8", cx=150, cy=276, yaw=-18, elev=46, scale=1.02)
    s.shadow(0, 0, -30, 165, 120, .6)
    for j in range(5):
        for i in range(5):
            s.box(-110 + i * 44, -110 + j * 44, 44, 44, -22, -12, "#EFE8FF" if (i + j) % 2 else "#DCCBFF", c=3)
    path = [(-72, 72), (-36, 78), (0, 76), (36, 70), (66, 50), (74, 14), (66, -22), (36, -46), (0, -56), (-36, -52), (-66, -34)]
    for i in range(len(path) - 1, -1, -1):
        x, y = path[i]
        s.sphere(x, y, 8 + (46 if i == 0 else 0), 19 if i else 25, "#2FC478" if i % 2 else "#45E094")
    x, y, k = s.p(-72, 72, 54)
    c = flat_canvas(s)
    for dx in (-12, 10):
        c.circle(x + dx, y - 12, 10, "#FFFFFF", 'stroke="#1E6A48" stroke-width="2"')
        c.circle(x + dx + 2, y - 11, 4.5, "#1B1B1B")
    c.path("M%.1f %.1fq-8 12 -20 12m0 0l-9 -3m9 3l-4 9" % (x - 10, y + 12), extra='stroke="#FF4F78" stroke-width="4" stroke-linecap="round"')
    s.sphere(6, 8, 18, 22, "#F0326A")
    return sparks(s, ((50, 148, 9), (260, 152, 11), (266, 356, 6)))


GAMES = [("117_REVERSI", "Reversi", "3D", p_reversi, reversi),
         ("64_TAPMATCH", "Tap Match", "2D", p_tapmatch, tap_match),
         ("73_2048", "2048", "3D", p_2048, slide),
         ("44_CONNECT4", "4 in a Row", "2D", p_connect4, connect_four),
         ("4_TRIS", "Tic Tac Toe", "3D", p_tris, tic_tac_toe),
         ("74_WORDLE", "Word Guess", "2D", p_wordle, word_guess),
         ("80_MINESWEEPER", "Minesweeper", "3D", p_minesweeper, minesweeper),
         ("76_HANGMAN", "Hangman", "2D", p_hangman, hangman),
         ("78_SIMON", "Sound Memory", "3D", p_simon, sound),
         ("79_SNAKE2", "Snake", "3D", p_snake, snake)]


def main():
    global OLD
    posters, rows, poster_rows = [], [], []
    for gid, game, _, make, screen in GAMES:
        new = k30.poster(gid, make)
        posters.append(new)
        poster_rows.append((game, f9.original_poster(gid), new))
        shots = []
        for OLD in (True, False):
            shots.append(screen().save("%s-%d" % (gid, OLD), .5))
        rows.append((game, shots[0], shots[1]))
        print(game, flush=True)
    n.sheet(posters, ["%d. %s (%s)" % (31 + i, g[1], g[2]) for i, g in enumerate(GAMES)], 312, 400, "next-31-40-posters.png")
    k30.pairs(poster_rows, 260, 333, "before-after-posters-31-40.png", "BEFORE = original posters (commit 26c5d9f). Mock-ups only; nothing in the app has changed.", 31)
    k30.pairs(rows, 330, 739, "before-after-screens-31-40.png", "Drawings, not screenshots: original layout and colours against effects the shared code already has. Example positions and numbers.", 31)


if __name__ == "__main__":
    main()
