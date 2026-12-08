"""Design drawings only (not used by the app): reworked versions of proposals that looked weak next to
the originals. Games 1-30 that are reworked here no longer match what is built (see ../build-spec.md)."""
import io
import math
import random
import subprocess

from PIL import Image

import first9 as f9
from first9 import light, dark, mix
import next10 as n
from next10 import Canvas, icon
import next30 as k30
import next40 as k
import next60 as g6
import newart as na
from next40 import gem, tray, plate, trim, shine, line
from next60 import art, embed, orb, sparks, GOLD, PINK, SKY, MINT, VIOLET

ROOT = f9.HERE.parent.parent


def p_tapmatch():
    s, c = art("#FF6A6A", "#7A1646", "#FFD0B0", True)
    k.OLD = False
    for name, x, y, size, rot in (("04", 12, 150, 124, -13), ("23", 166, 146, 124, 12), ("04", 6, 270, 108, 9), ("23", 190, 268, 108, -9), ("34", 66, 196, 170, -3)):
        c.add('<g transform="rotate(%d %d %d)">' % (rot, x + size / 2, y + size / 2))
        gem(c, x, y, size, size, "#FFFFFF", size * .16, size * .1)
        na.fruit_icon(c, {"04": "berry", "23": "straw", "34": "melon"}[name], x + size * .12, y + size * .12, size * .76)
        c.add("</g>")
    return sparks(s, ((150, 150, 13), (276, 372, 8), (28, 140, 8)))


def p_2048():
    s, c = art("#FFA23D", "#6A1E50", "#FFF0B0", True)
    k.OLD = False
    for x, y, w, col, text, rot in ((4, 132, 104, "#FF7A66", "512", -12), (192, 132, 104, "#F0508A", "1024", 12), (4, 296, 100, "#9A63F0", "128", 8), (196, 296, 100, "#2FC8F5", "256", -9)):
        c.add('<g transform="rotate(%d %d %d)">' % (rot, x + w / 2, y + w / 2))
        gem(c, x, y, w, w, col, 20, 11)
        c.text(text, x + w / 2, y + w / 2, w * .32, "#FFFFFF", shadow="#00000055")
        c.add("</g>")
    c.glow(150, 262, 160, 150, "#FFF3B0", .9)
    c.add('<g transform="rotate(-5 150 262)">')
    gem(c, 63, 184, 174, 164, "#FFBE1E", 32, 17)
    trim(c, 63, 184, 174, 164, 32, 10)
    c.text("2048", 150, 266, 68, "#FFFFFF", shadow="#9A5A00")
    c.add("</g>")
    return sparks(s, ((150, 138, 15), (256, 262, 10), (44, 250, 9)))


def p_maze():
    s, c = art("#E0307A", "#32083A", "#FFB0D8", True)
    k.OLD = False
    rows = ["PPPD", "P#P#", "P#PP", "##.#"]
    c.add('<g transform="rotate(-7 150 262)">')
    tray(c, 34, 146, 232, 232, "#2A0F48", "#9A5FD0", 14, 28)
    for r, row in enumerate(rows):
        for col, ch in enumerate(row):
            x, y = 34 + col * 58, 146 + r * 58
            if ch == "#":
                continue
            gem(c, x + 2, y + 2, 54, 50, GOLD if ch == "P" else "#EBD9FF", 10, 6)
    c.add('<path d="M179 349V175H63" fill="none" stroke="#FFF6CF" stroke-width="20" stroke-linecap="round" stroke-linejoin="round" opacity=".6"/>')
    c.glow(179, 320, 70, 70, "#FFF3C4", .9)
    orb(c, 179, 314, 44, "#FF3C78", 11)
    c.add("</g>")
    return sparks(s, ((262, 140, 12), (30, 150, 9), (270, 330, 7)))


def p_blocks():
    s, c = art("#8A4AE0", "#1C0840", "#D8B8FF", True)
    k.OLD = False
    size = 62
    for col, row, colour in ((0, 1, VIOLET), (0, 2, VIOLET), (0, 3, VIOLET), (1, 2, MINT), (1, 3, MINT), (2, 3, MINT), (3, 2, PINK), (3, 3, PINK), (4, 3, SKY), (4, 2, SKY)):
        gem(c, -4 + col * size, 142 + row * size, size - 3, size - 10, colour, 12, 10)
    c.glow(150, 200, 120, 90, "#FFE6A0", .8)
    for col, row in ((0, 0), (1, 0), (1, 1)):
        gem(c, 86 + col * 68, 132 + row * 68, 65, 55, GOLD, 13, 12)
    return sparks(s, ((262, 150, 13), (36, 156, 10), (264, 244, 8)))


def p_ballrun():
    s, c = art("#2A0F6A", "#FF4F90", "#FFD070")
    k.OLD = False
    c.circle(150, 196, 70, c.grad("#FFE66A", "#FF6A8A"))
    for i in range(5):
        c.rect(70, 196 + i * 13, 160, 2 + i * .9, "#8A2478")
    for x, w, h in ((0, 34, 70), (36, 26, 44), (238, 28, 50), (268, 34, 80)):
        c.rect(x, 240 - h, w, h, "#2A0F5A")
        for yy in range(int(240 - h) + 8, 236, 12):
            c.rect(x + 5, yy, w - 10, 3, "#7FEBFF", 0, 'opacity=".8"')
    c.rect(0, 238, 300, 150, c.grad("#3A126A", "#120428"))
    c.poly([(126, 238), (174, 238), (318, 385), (-18, 385)], c.grad("#4A2AA8", "#241068"))
    for a, b in (((126, 238), (-18, 385)), ((174, 238), (318, 385))):
        line(c, a, b, "#7FEBFF", 7, False)
    for y in (252, 274, 308, 356):
        c.rect(150 - (y - 238) * .98 - 24, y, (y - 238) * 1.96 + 48, 2, "#9A86FF", 0, 'opacity=".7"')
    gem(c, 192, 224, 54, 50, "#FF2A76", 10, 9)
    c.poly([(124, 385), (176, 385), (172, 320), (112, 320)], "#FFD23D", 'opacity=".45"')
    c.glow(122, 302, 105, 96, "#FFE08A", .85)
    orb(c, 120, 298, 68, "#FFB018", 12)
    return sparks(s, ((262, 140, 11), (34, 150, 8), (236, 320, 9)))


# existing drawings that only needed to be larger: scale the art (not the background) about its foot
LARGER = {"108_FILL2": (n.p_multifill, 1.17), "115_NUMBERDROP": (k30.p_numberdrop, 1.24),
          "83_2248": (k30.p_2248, 1.22), "92_FLOW": (k30.p_flow, 1.18), "117_REVERSI": (None, 1.09), "74_WORDLE": (None, 1.13), "44_CONNECT4": (None, 1.1)}


def enlarged(gid, make, factor, foot=372):
    def run():
        k.OLD = False
        s = make()
        s.body.insert(2, '<g transform="translate(150 %d) scale(%.2f) translate(-150 %d)">' % (foot, factor, -foot))
        s.body.append("</g>")
        return s
    return run


def larger_posters():
    makes = {"74_WORDLE": k.p_wordle, "117_REVERSI": k.p_reversi, "44_CONNECT4": k.p_connect4}
    out = {}
    for gid, (make, factor) in LARGER.items():
        real = make or makes[gid]
        out[gid] = render(gid, enlarged(gid, real, factor))
    return out


def render(gid, make):
    """k30.poster without its own per-game enlargement (the factor above already includes it)."""
    saved = dict(k30.BIGGER)
    k30.BIGGER.clear()
    try:
        return g6.poster(gid, make)
    finally:
        k30.BIGGER.update(saved)


def nuts_poster():
    """The Nuts and Bolts drawing, drawn smaller about its foot so no bolt touches the card edge."""
    text = (f9.HERE / "nuts-poster-v2.svg").read_text(encoding="utf-8")
    start = text.index("<ellipse", text.index("</defs>"))
    start = text.index("/>", start) + 2
    end = text.rindex("</g></svg>")
    text = text[:start] + '<g transform="translate(150 378) scale(.86) translate(-150 -378)">' + text[start:end] + "</g>" + text[end:]
    svg = n.TMP / "118_RINGSORT.svg"
    svg.write_text(text, encoding="utf-8")
    png = n.TMP / "118_RINGSORT.png"
    subprocess.run([f9.INK, str(svg), "-w", "624", "-h", "800", "-o", str(png)], check=True, capture_output=True)
    return Image.open(png).convert("RGBA")


def posters():
    out = larger_posters()
    for gid, make in (("64_TAPMATCH", p_tapmatch), ("73_2048", p_2048), ("125_AMAZE", p_maze), ("116_BLOCKBLAST", p_blocks), ("132_SLOPE", p_ballrun)):
        out[gid] = render(gid, make)
    out["118_RINGSORT"] = nuts_poster()
    return out


# ---- inside screens -----------------------------------------------------------------------------
MAZE = ["PPPPD", "P##PD", "P#DDP", "PPP#D", "#DP#D", "DDPDD"]


def maze_screen():
    k.OLD = False
    c = k.start("", "#241250", "diamonds")
    k.nav(c, restart=False)
    g6.level(c, "EASY", "Level 4", "")
    cell, x, y = 118, 65, 440
    tray(c, x, y, cell * 5, cell * 6, "#150A38", "#8A5FD0", 22, 40)
    for r, row in enumerate(MAZE):
        for col, ch in enumerate(row):
            if ch != "#":
                gem(c, x + col * cell + 3, y + r * cell + 3, cell - 6, cell - 12, "#FF4FA8" if ch == "P" else "#6A52A8", 18, 9)
    bx, by = x + 2.5 * cell, y + 5.5 * cell - 6
    c.glow(bx, by, 110, 110, "#FFE0F4", .8)
    orb(c, bx, by, 46, "#FFD23D", 9)
    k.power(c, 628, 1458, "bulb", "Hint")
    return c


def sunset_sky(c):
    c.rect(0, 0, 720, 660, c.grad("#1A0A52", "#FF5C9A"))
    c.glow(360, 640, 520, 260, "#FFB060", .8)
    c.circle(360, 560, 170, c.grad("#FFE66A", "#FF5C7A"))
    for i in range(6):
        c.rect(180, 566 + i * 18, 360, 3 + i * 1.6, "#C23C8A")
    rnd = random.Random(5)
    x = 0
    while x < 720:
        w, h = rnd.randint(44, 84), rnd.randint(40, 190)
        if 190 < x + w / 2 < 530:
            h = rnd.randint(16, 56)
        c.rect(x, 660 - h, w - 6, h, "#2A0F5A")
        for yy in range(660 - h + 12, 650, 20):
            c.rect(x + 8, yy, w - 24, 4, "#7FEBFF", 0, 'opacity=".75"')
        x += w
    c.rect(0, 660, 720, 952, c.grad("#321066", "#0E0422"))


def ballrun_screen():
    k.OLD = False
    c = Canvas(720, 1612)
    sunset_sky(c)
    c.poly([(306, 660), (414, 660), (790, 1612), (-70, 1612)], c.grad("#4A2AB0", "#1E0C5A"))
    for i in range(1, 4):
        line(c, (306 + 27 * i, 660), (-70 + 215 * i, 1612), "#8E7BFF", 3, False)
    for y in (676, 704, 750, 822, 930, 1092, 1330):
        t = (y - 660) / 952
        c.rect(306 - 376 * t, y, 108 + 752 * t, 3, "#8E7BFF")
    for a, b in (((306, 660), (-70, 1612)), ((414, 660), (790, 1612))):
        line(c, a, b, "#7FEBFF", 14, False)
    for cx, cy, s in ((405, 790, 70), (267, 978, 128)):
        gem(c, cx - s / 2, cy - s / 2, s, s - s * .12, "#FF2A76", s * .16, s * .14)
    c.poly([(360, 690), (330, 726), (390, 726)], "#7FEBFF")
    c.poly([(332, 1612), (388, 1612), (396, 1230), (324, 1230)], "#FFD23D", 'opacity=".4"')
    c.glow(360, 1220, 190, 180, "#FFE08A", .75)
    orb(c, 360, 1210, 88, "#FFB018", 12)
    c.text("9:41", 40, 38, 26, "#FFFFFF", "sans", "start")
    k.nav(c)
    k.mode_pills(c, "EASY MODE", "SCORE", "0", "ALL TIME", "34", "#43287A", "#36C7B5")
    c.text("Drag your finger to move", 360, 1404, 44)
    return c


def darts_wall(c):
    c.rect(0, 0, 720, 1190, c.grad("#14323E", "#1F5A62"))
    for row in range(20):                                   # brick wall
        for col in range(-1, 7):
            c.rect(col * 128 + (64 if row % 2 else 0) + 4, row * 60 + 4, 120, 52, "#FFFFFF", 8, 'opacity=".05"')
    c.poly([(290, 0), (430, 0), (700, 1190), (20, 1190)], "#FFF3C4", 'opacity=".12"')
    c.glow(360, 640, 400, 400, "#FFE6A0", .7)
    for i in range(12):                                     # string of lamps
        x, y = 20 + i * 62, 262 + 34 * math.sin(i / 11 * math.pi)
        col = (GOLD, PINK, SKY, MINT)[i % 4]
        c.glow(x, y, 34, 34, col, .9)
        c.circle(x, y, 11, col)
    c.rect(0, 1190, 720, 422, c.grad("#B0663A", "#4E2616"))
    for x in range(-200, 920, 124):
        line(c, (360 + (x - 360) * .62, 1196), (x, 1612), "#6A321C", 4, False)
    c.rect(0, 1166, 720, 34, "#2A1646")
    c.rect(0, 1166, 720, 5, GOLD)


def darts_backing(c):
    c.circle(360, 656, 262, "#000000", 'opacity=".35"')
    c.circle(360, 639, 258, c.grad("#C8803A", "#6A3418"))
    c.circle(360, 639, 236, "#1D1233", 'stroke="%s" stroke-width="8"' % GOLD)


def darts_screen():
    k.OLD = False
    c = Canvas(720, 1612)
    darts_wall(c)
    darts_backing(c)
    n.darts_board(c, 360, 639, 185.7)
    c.text("9:41", 40, 38, 26, "#FFFFFF", "sans", "start")
    k.nav(c)
    k.versus(c, "EASY", 301, 301)
    for horizontal, x, y, knob in ((True, 360, 985, 70), (False, 663, 639, -60)):
        w, h = (381, 25) if horizontal else (25, 381)
        c.rect(x - w / 2, y - h / 2, w, h, "#1D1233", 12, 'stroke="%s" stroke-width="4"' % GOLD)
        c.rect(x - (2 if horizontal else w / 2), y - (h / 2 if horizontal else 2), 4 if horizontal else w, h if horizontal else 4, "#FFFFFF")
        mx, my = (x + knob, y) if horizontal else (x, y + knob)
        c.rect(mx - (8 if horizontal else 26), my - (26 if horizontal else 8), 16 if horizontal else 52, 52 if horizontal else 16, GOLD, 6)
    gem(c, 73, 1092, 80, 80, "#8A4FD6", 22, 7)
    c.circle(108, 1127, 17, "none", 'stroke="#FFFFFF" stroke-width="7"')
    c.path("M121 1140l13 13", extra='stroke="#FFFFFF" stroke-width="8" stroke-linecap="round"')
    c.add('<ellipse cx="372" cy="1440" rx="80" ry="18" fill="#000000" opacity=".35"/>')
    for pts, colour in (([(360, 1330), (268, 1288), (336, 1348)], "#FF6F8A"), ([(360, 1330), (452, 1288), (384, 1348)], "#F0407A"),
                        ([(360, 1330), (292, 1416), (360, 1360)], "#C92F66"), ([(360, 1330), (428, 1416), (360, 1360)], "#A91F52")):
        c.poly(pts, colour)
    c.rect(350, 1214, 20, 118, c.grad("#FFE9A0", "#B07A10", 0, 0, 1, 0), 9)
    c.poly([(354, 1216), (366, 1216), (360, 1170)], "#E9E2F8")
    return c


SCREENS = {"125_AMAZE": maze_screen, "132_SLOPE": ballrun_screen, "105_DARTS": darts_screen}

# art that the build would ship as picture files, drawn without any button or text
def scenery():
    k.OLD = False
    sky = Canvas(720, 1612)
    sunset_sky(sky)
    wall = Canvas(720, 1612)
    darts_wall(wall)
    backing = Canvas(540, 560)                      # the board's wooden surround, centred on the board
    backing.add('<g transform="translate(-90 -359)">')
    darts_backing(backing)
    backing.add("</g>")
    card = Canvas(150, 160)
    gem(card, 0, 0, 150, 150, "#8A4FD6", 26, 9)
    trim(card, 0, 0, 150, 150, 26, 10)
    card.poly([(75, 40), (108, 75), (75, 110), (42, 75)], GOLD)
    puzzle = Canvas(900, 900)
    na.picture(puzzle, 0, 0, 900)
    return {"ballrun_sky": sky, "darts_wall": wall, "darts_board_surround": backing, "memory_card_back": card, "sliding_picture_1": puzzle}
