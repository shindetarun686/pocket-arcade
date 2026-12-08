"""Design drawings only (not used by the app): the shared screens. Colours and positions follow the app
code; BEFORE is the original project, AFTER the Grape look."""
import math

import first9 as f9
import next10 as n
from next10 import Canvas, icon
import next40 as k
import next60 as g6
import newart as na
from next40 import gem, plate, trim

U = 1612 / 600          # settings units, as in the code


def p(before, after):
    return before if k.OLD else after


def clock(c, ink):
    c.text("9:41", 40, 38, 26, ink, "sans", "start")


def circle_button(c, cx, cy, size, kind, ink):
    if k.OLD:
        c.circle(cx, cy + 5, size / 2, "#00000022")
        c.circle(cx, cy, size / 2, "#FFFFFF")
    else:
        c.octagon(cx, cy, size, "#FFFFFF", lip=6)
    if kind == "gear":
        for i in range(8):
            a = i * math.pi / 4
            c.circle(cx + 24 * math.cos(a), cy + 24 * math.sin(a), 8, ink)
        c.circle(cx, cy, 23, ink)
        c.circle(cx, cy, 10, "#FFFFFF")
    elif kind == "star":
        g6.star(c, cx, cy, size * .32, ink)
    else:
        icon(c, kind, cx, cy, 40, ink)


def home(posters):
    """posters: four (image, title) pairs."""
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, p("#FEF2E1", "#F1ECFA"))
    if k.OLD:
        for x in range(0, 800, 140):
            c.add('<ellipse cx="%d" cy="1545" rx="160" ry="80" fill="#FEE8D7"/>' % x)
        c.rect(0, 1532, 720, 80, "#FED7BE")
    else:
        for row in range(10):
            for col in range(5):
                c.octagon(87 + col * 160 + (row % 2) * 40, 297 + row * 150, 54, "#FFFFFF", lip=0)
        c.rect(0, 1532, 720, 80, "#DCCFF3")
    for i, (im, title) in enumerate(posters):
        x, y = 11 + (i % 2) * 359.75, 253 + (i // 2) * 451
        if k.OLD:
            c.rect(x, y, 338, 429, "#FFFFFF", 43)
            g6.embed(c, im, x + 10, y + 11, 318, 407)
        else:
            gem(c, x, y, 338, 422, "#FFFFFF", 40, 8)
            g6.embed(c, im, x + 10, y + 11, 318, 407)
        ink = {"Nuts and Bolts": "#FD6184", "Petdoku": "#D5457C", "Pointers": "#00A2C8", "Maze Paint": "#FF3976"}.get(title, "#FFFFFF") if k.OLD else {"Nuts and Bolts": "#FFC23D"}.get(title, "#FFFFFF")
        c.text(title, x + 169, y + 66, 36 if len(title) < 14 else 29, ink)
    c.rect(0, 0, 720, 209, "#FFFFFF")
    c.rect(0, 209, 720, 9, p("#CB805E", "#8A4FD6"), 0, 'opacity=".7"')
    clock(c, "#221535")
    for y, w in ((140, 66), (164, 41)):
        c.rect(38, y, w, 10, p("#CD89AB", "#6B2FB3"), 5)
    return c


def settings():
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, p("#FEF2E1", "#F1ECFA"))
    ink, title, knob, shadow = p(("#46494F", "#B7643F", "#935B98", "#8D5590"), ("#221535", "#6B2FB3", "#6B2FB3", "#52288F"))
    c.rect(0, 0, 720, 209, "#FFFFFF")
    c.rect(0, 209, 720, 9, p("#D89F7F", "#8A4FD6"))
    clock(c, "#221535")
    c.text("‹", 60, 148, 68, p("#CC89AB", "#6B2FB3"), "sans")
    c.text("Settings", 360, 152, 56, title)
    mid = 806

    def at(x, y):
        return 360 + x * U, mid - y * U

    def label(text, x, y):
        cx, cy = at(x, y)
        c.text(text, cx, cy, 36, ink, "sans")

    def slider(x, y, w, frac):
        cx, cy = at(x, y)
        w *= U
        c.rect(cx - w / 2, cy - 13, w, 26, p("#D2D2D2", "#CFC6DE"), 13)
        c.rect(cx - w / 2, cy - 13, w * frac, 26, p("#CD89AB", "#8A4FD6"), 13)
        hx = cx - w / 2 + w * frac
        if k.OLD:
            c.circle(hx, cy, 34, "#FFFFFF")
            c.circle(hx, cy, 18, knob)
        else:
            c.octagon(hx, cy, 70, "#FFFFFF", lip=4)
            c.octagon(hx, cy, 36, knob, lip=0)

    def toggle(text, y, on):
        label(text, -36, y)
        cx, cy = at(60, y)
        c.rect(cx - 70, cy - 34, 140, 68, p("#E5BFD2", "#D6C2F5") if on else p("#D2D2D2", "#CFC6DE"), 34)
        dx = cx + (36 if on else -36)
        col = knob if on else p("#606060", "#5C4C75")
        if k.OLD:
            c.circle(dx, cy, 40, col)
        else:
            c.octagon(dx, cy, 80, col, lip=5)
        for d in (("M%d %dl12 12 22-24",) if on else ("M%d %dl26 26", "M%d %dm26 0l-26 26")):
            x0, y0 = (dx - 17, cy) if on else (dx - 13, cy - 13)
            c.path(d % (x0, y0), extra='stroke="#FFFFFF" stroke-width="9" fill="none" stroke-linecap="round" stroke-linejoin="round"')

    label("Volume", -28, 187)
    slider(0, 167, 231, .8)
    toggle("Music", 126, False)
    toggle("Dark Mode", 89, False)
    toggle("Vibration", 51, True)
    toggle("Targeted Ads", 13, False)
    label("Resolution", -45, -27)
    slider(-49, -46, 135, 1)
    label("Maximum FPS", -45, -83)
    slider(-49, -102, 135, .33)
    cx, cy = at(78, -74)
    c.rect(cx - 113, cy - 158, 226, 316, p("#EDCAB1", "#DCCFF3"), 36)
    c.text("60", cx, cy - 112, 48, p("#B7643F", "#6B2FB3"))
    c.text("FPS", cx, cy - 64, 33, p("#B7643F", "#6B2FB3"), "sans")
    c.circle(cx, cy + 70, 53, "#FFFFFF")
    label("Language", -45, -132)
    for x, text in ((-62, "English"), (63, "ADDITIONAL")):
        cx, cy = at(x, -163)
        c.rect(cx - 144, cy - 50, 288, 108, shadow, 16)
        c.rect(cx - 144, cy - 55, 288, 105, knob, 16)
        if x < 0:
            c.rect(cx - 128, cy - 25, 62, 45, p("#FEF2E1", "#F1ECFA"), 9)
            c.rect(cx - 124, cy - 21, 54, 37, "#B22234")
            c.rect(cx - 124, cy - 21, 24, 20, "#3C3B6E")
            c.text(text, cx + 32, cy - 3, 32, "#FFFFFF", "sans")
        else:
            c.text(text, cx, cy - 20, 29, "#FFFFFF", "sans")
            c.text("SETTINGS", cx, cy + 14, 29, "#FFFFFF", "sans")
    c.text("Pocket Arcade · plays offline", *at(0, -255), 30, ink, "sans")
    return c


def setup(poster):
    """The screen before a game, shown for Nuts and Bolts (five difficulty stops)."""
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, p("#FEF2E1", "#F1ECFA"))
    c.rect(0, 1290, 720, 322, p("#FDDFC8", "#DDD2F2"))
    for i in range(8):
        c.octagon(71 + i * 94, 1575, 34, p("#FAD4B8", "#C9B8EC"), lip=0)
    band = p("#483452", "#3B2562")
    c.add('<clipPath id="band"><rect width="720" height="595"/></clipPath><g clip-path="url(#band)">')
    c.rect(0, 0, 720, 595, band)
    g6.embed(c, poster, 0, 283 - 461, 720, 923)
    c.rect(0, 0, 720, 595, band, 0, 'opacity=".7"')
    c.rect(0, 0, 720, 595, "#000000", 0, 'opacity=".235"')
    c.add("</g>")
    clock(c, "#FFFFFF")
    pink = p("#CC89AB", "#6B2FB3")
    circle_button(c, 66, 160, 96, "back", pink)
    circle_button(c, 654, 160, 96, "gear", pink)
    c.text("NUTS AND BOLTS", 360, 164, 47)
    for i, text in enumerate(("Move nuts between the bolts until all the", "nuts on each bolt are the same colour!", "", "You can only move nuts onto other nuts", "of the same colour.")):
        if text:
            c.text(text, 360, 258 + i * 43, 31, "#FFFFFF", "sans")
    circle_button(c, 654, 525, 92, "star", "#CDCDCD")
    green = p("#31B743", "#2E8450")
    c.circle(360, 663, 115, "#00000022")          # the difficulty face is the app's own picture
    c.circle(360, 658, 115, p("#31B743", "#3FB46A"))
    for dx in (-38, 38):
        c.circle(360 + dx, 636, 17, "#FFFFFF")
        c.circle(360 + dx, 639, 8, "#1B1430")
    c.path("M310 690q50 48 100 0", extra='stroke="#1B1430" stroke-width="12" fill="none" stroke-linecap="round"')
    c.text("Easy", 360, 862, 86, green)
    c.rect(54, 957, 612, 104, p("#FFFFFF", "#E4DBF6"), 52)
    for i in range(1, 5):
        c.circle(54 + 90 + i * 108, 1009, 14, p("#E0D4D0", "#BCAED6"))
    if k.OLD:
        c.circle(144, 1009, 61, "#FFFFFF", 'stroke="#DDDDDD" stroke-width="3"')
        c.circle(144, 1009, 33, green)
    else:
        c.octagon(144, 1009, 123, "#FFFFFF", lip=6)
        c.octagon(144, 1009, 66, green, lip=0)
    if k.OLD:
        c.rect(140, 1254, 440, 136, "#238A32", 30)
        c.rect(140, 1247, 440, 134, green, 30)
    else:
        gem(c, 140, 1247, 440, 130, green, 34, 9)
    c.text("PLAY", 360, 1297, 69)
    c.text("Level 1", 360, 1352, 32, "#FFFFFF", "sans")
    help_colour = p("#96639D", "#8A4FD6")
    if k.OLD:
        c.rect(600, 1264, 107, 101, help_colour, 16)
    else:
        gem(c, 600, 1264, 107, 96, help_colour, 22, 7)
    c.text("?", 653, 1314, 72)
    return c


def lip_button(c, x, y, w, h, fill, lip):
    if k.OLD:
        c.rect(x, y + 5, w, h, lip, 16)
        c.rect(x, y, w, h - 5, fill, 16)
    else:
        gem(c, x, y, w, h - 8, fill, 22, 9)


def backdrop_board():
    """A finished board seen behind the level-complete cover."""
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, p("#28323B", "#241250"))
    cols = ("#FF5F57", "#FFBF2F", "#00C2F0", "#76CA3E") if k.OLD else ("#FF4F78", "#FFC23D", "#2FC8F5", "#3FD08A")
    for r in range(5):
        for col in range(5):
            c.rect(70 + col * 118, 480 + r * 118, 106, 106, cols[(r + col // 2) % 4], 18)
    clock(c, "#FFFFFF")
    circle_button(c, 66, 160, 96, "back", p("#CC89AB", "#6B2FB3"))
    c.text("Level 3", 360, 164, 42)
    return c


def complete():
    c = backdrop_board()
    c.rect(0, 0, 720, 1612, p("#594064", "#2E1A4F"), 0, 'opacity="%s"' % p(".77", ".84"))
    c.glow(360, 806, 400, 170, p("#37275E", "#3A1F6B"), .9)
    gold = p("#FCCA43", "#FFCE5C")
    c.text("AMAZING!", 363, 810, 96, "#44271B")
    c.text("AMAZING!", 360, 806, 96, gold)
    for x, y, s, col in ((90, 600, 16, gold), (620, 660, 12, "#FFFFFF"), (120, 1010, 12, "#FF6EE6"), (600, 990, 18, gold), (360, 540, 10, "#FFFFFF")):
        g6.star(c, x, y, s, col)
    return c


def failed():
    c = backdrop_board()
    c.rect(0, 0, 720, 1612, p("#352A3C", "#150E22"), 0, 'opacity=".95"')
    c.text("Level Failed", 360, 430, 79)
    c.text("Tap 'Save Me' to receive an", 360, 826, 33, "#FFFFFF", "sans")
    c.text("extra life to finish the level", 360, 866, 33, "#FFFFFF", "sans")
    lip_button(c, 27, 1069, 241, 119, p("#936199", "#3A74C4"), p("#8A5590", "#244D87"))
    c.text("NO", 147, 1106, 43)
    c.text("THANKS", 147, 1148, 43)
    lip_button(c, 303, 1069, 389, 119, p("#25A241", "#8A4FD6"), p("#1E9238", "#52288F"))
    c.circle(364, 1126, 42, "#FFFFFF")
    if k.OLD:
        from PIL import Image
        shape = Image.open(f9.HERE.parent.parent / "Assets/Resources/ReferenceUI/Heart.png").convert("RGBA")
        ink = Image.new("RGBA", shape.size, "#EC4E3C")
        ink.putalpha(shape.getchannel("A"))
        g6.embed(c, ink, 338, 1102, 52, 52 * ink.height / ink.width)
    else:
        na.heart(c, 338, 1100, 52, "#C93B68")
    c.text("SAVE ME!", 542, 1125, 43)
    return c


def confirm():
    c = backdrop_board()
    c.rect(0, 0, 720, 1612, p("#332A3A", "#150E22"), 0, 'opacity=".95"')
    c.text("Restart game?", 360, 442, 74, p("#FFBF2F", "#FFCE5C"))
    c.text("This game will be lost.", 360, 848, 44, "#FFFFFF", "sans")
    lip_button(c, 84, 1068, 259, 121, p("#D46860", "#C93B68"), p("#BC5650", "#86203F"))
    c.text("NO", 213, 1125, 46)
    lip_button(c, 377, 1068, 259, 121, p("#91589B", "#8A4FD6"), p("#7A4684", "#52288F"))
    c.text("YES", 506, 1125, 46)
    return c
