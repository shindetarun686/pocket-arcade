"""Design drawing only: three home page variants with features 1-8."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from PIL import Image, ImageDraw, ImageFont

from next10 import Canvas

RES = HERE.parent.parent / "Assets/Resources"
CATS = ["All", "Puzzle", "Logic", "Numbers", "Word", "Cards", "Board", "Arcade"]
CAT_COL = ["#6B2FB3", "#F0467C", "#2F9BE8", "#FF7A45", "#2FB67C", "#D93A4A", "#9A6B3F", "#E8A600"]


def poster(c, gid, x, y, w, h, r=28):
    c.n += 1
    c.defs.append('<clipPath id="p%d"><rect x="%d" y="%d" width="%d" height="%d" rx="%d"/></clipPath>' % (c.n, x, y, w, h, r))
    c.add('<image href="%s" x="%d" y="%d" width="%d" height="%d" preserveAspectRatio="xMidYMid slice" clip-path="url(#p%d)"/>'
          % ((RES / "ReferencePosters" / (gid + ".png")).as_uri(), x, y, w, h, c.n))


def mascot(c, name, x, y, size):
    c.add('<image href="%s" x="%d" y="%d" width="%d" height="%d"/>'
          % ((RES / "ReferenceUI" / ("Difficulty%s.png" % name)).as_uri(), x - size / 2, y - size / 2, size, size))


def line(c, d, col, w=5):
    c.path(d, extra='stroke="%s" stroke-width="%d" fill="none" stroke-linecap="round" stroke-linejoin="round"' % (col, w))


def icon(c, kind, x, y, col):
    if kind == "search":
        c.circle(x - 4, y - 4, 13, "none", 'stroke="%s" stroke-width="5"' % col)
        line(c, "M%d %dl11 11" % (x + 6, y + 6), col, 6)
    elif kind == "home":
        line(c, "M%d %dl18 -17l18 17v18h-36z" % (x - 18, y - 1), col)
    elif kind == "cats":
        for dx in (-17, 4):
            for dy in (-17, 4):
                c.rect(x + dx, y + dy, 14, 14, col, 4)
    elif kind == "star":
        line(c, "M%d %dl6 13l14 1l-11 9l4 14l-13 -8l-13 8l4 -14l-11 -9l14 -1z" % (x, y - 20), col, 4)
    elif kind == "gear":
        c.circle(x, y, 17, "none", 'stroke="%s" stroke-width="7" stroke-dasharray="8 5.3"' % col)
        c.circle(x, y, 8, "none", 'stroke="%s" stroke-width="5"' % col)
    elif kind in ("grid", "list"):
        if kind == "grid":
            for dx in (-12, 3):
                for dy in (-12, 3):
                    c.rect(x + dx, y + dy, 10, 10, col, 2)
        else:
            for dy in (-11, -1, 9):
                c.rect(x - 13, y + dy, 26, 5, col, 2)


def toggle_sort(c, y, ink, card, active="grid"):
    c.rect(432, y - 28, 128, 56, card, 18)
    for i, k in enumerate(("grid", "list")):
        x = 464 + i * 64
        if k == active:
            c.rect(x - 28, y - 24, 56, 48, "#6B2FB3", 14)
        icon(c, k, x, y, "#FFFFFF" if k == active else ink)
    c.rect(572, y - 28, 120, 56, card, 18)
    c.text("A-Z", 618, y, 26, ink, "slab")
    line(c, "M657 %dl9 9l9 -9" % (y - 4), ink, 5)


def nav(c, bg, on, off, floating=False):
    y = 1500
    if floating:
        c.rect(40, y - 12, 640, 108, bg, 54)
    else:
        c.rect(0, y - 8, 720, 120, bg)
    for i, (k, t) in enumerate((("home", "Home"), ("cats", "Categories"), ("star", "Favourites"), ("gear", "Settings"))):
        x = 124 + i * 157
        col = on if i == 0 else off
        icon(c, k, x, y + 26, col)
        c.text(t, x, y + 68, 21, col, "sans")


def status(c, col="#FFFFFF"):
    c.text("9:41", 40, 36, 26, col, "sans", "start")


# ---- A: Spotlight --------------------------------------------------------------------------
def spotlight(header=None):
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, c.grad("#F6F1FF", "#E8DEFA"))
    c.rect(0, 0, 720, 470, c.grad("#4A2380", "#2E1A4F"))
    status(c)
    if header:
        header(c)
    else:
        c.text("Pocket Arcade", 36, 96, 46, "#FFFFFF", "slab", "start")
        c.octagon(646, 96, 78, "#FFFFFF", lip=6)
        icon(c, "search", 646, 96, "#6B2FB3")
    # today's pick
    c.plate(32, 156, 656, 340, "#8A4FD6", c=40, lip=12)
    c.glow(520, 320, 220, 190, "#FFD25A", .55)
    c.text("TODAY'S PICK", 68, 204, 26, "#FFD25A", "slab", "start")
    c.text("Petdoku", 68, 270, 62, "#FFFFFF", "slab", "start")
    c.text("One pet per row and colour", 68, 328, 24, "#EADFFF", "sans", "start")
    c.plate(68, 382, 210, 76, "#FFC23D", c=22, lip=8)
    c.text("PLAY", 173, 420, 38, "#3A1E00")
    poster(c, "154_QUEENS", 440, 190, 216, 272, 30)
    # categories
    x = 32
    for i, t in enumerate(CATS[:5]):
        w = 74 + len(t) * 17
        c.rect(x, 532, w, 66, CAT_COL[i] if i == 0 else "#FFFFFF", 33)
        if i:
            c.circle(x + 28, 565, 9, CAT_COL[i])
        c.text(t, x + w / 2 + (12 if i else 0), 565, 27, "#FFFFFF" if i == 0 else "#221535", "slab")
        x += w + 12
    # continue
    c.rect(32, 626, 656, 156, "#FFFFFF", 36)
    poster(c, "118_RINGSORT", 50, 642, 108, 124, 22)
    c.text("CONTINUE PLAYING", 184, 662, 21, "#8A4FD6", "slab", "start")
    c.text("Nuts and Bolts", 184, 704, 36, "#221535", "slab", "start")
    c.rect(184, 740, 300, 16, "#E4DBF6", 8)
    c.rect(184, 740, 190, 16, "#3FB46A", 8)
    c.text("Level 12", 504, 748, 21, "#5C4C75", "sans", "start")
    c.octagon(636, 692, 70, "#3FB46A", lip=6)
    c.poly([(625, 674), (625, 710), (656, 692)], "#FFFFFF")
    # recent
    c.text("Recently played", 36, 826, 32, "#221535", "slab", "start")
    for i, gid in enumerate(("73_2048", "59_SUDOKU", "92_FLOW", "44_CONNECT4", "74_WORDLE")):
        poster(c, gid, 32 + i * 134, 858, 120, 120, 36)
    c.text("All games (60)", 36, 1034, 32, "#221535", "slab", "start")
    toggle_sort(c, 1034, "#5C4C75", "#FFFFFF")
    for i, gid in enumerate(("141_ARROWS", "80_MINESWEEPER", "49_MEMORY", "132_SLOPE", "99_WATERSORT", "66_CHESS2")):
        px, py = 32 + (i % 3) * 224, 1084 + (i // 3) * 288
        poster(c, gid, px, py, 208, 268)
    nav(c, "#FFFFFF", "#6B2FB3", "#9A8CB5")
    return c


# ---- B: Grape Vine -------------------------------------------------------------------------
def vine():
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, c.grad("#FFF7EC", "#F3E7FF"))
    status(c, "#2E1A4F")
    mascot(c, "Easy", 96, 124, 190)
    c.text("Hi, player!", 176, 104, 42, "#2E1A4F", "slab", "start")
    c.text("What shall we play today?", 176, 150, 25, "#6C5A86", "sans", "start")
    c.rect(32, 206, 656, 82, "#FFFFFF", 41)
    icon(c, "search", 82, 247, "#8A4FD6")
    c.text("Search 60 games", 122, 247, 28, "#9A8CB5", "sans", "start")
    # categories as a grape bunch: a vine of bubbles
    line(c, "M20 372Q200 300 360 380T700 360", "#4FA35A", 8)
    for i, t in enumerate(CATS):
        x, y = 74 + i * 82 + (4 if i % 2 else 0), 360 if i % 2 == 0 else 424
        r = 62 if i == 0 else 52
        c.circle(x, y + 7, r, "#00000022")
        c.circle(x, y, r, CAT_COL[i])
        c.circle(x - r * .35, y - r * .42, r * .17, "#FFFFFF88")
        c.text(t, x, y + 2, 19 if len(t) > 5 else 23, "#FFFFFF", "slab")
    # today's pick ticket
    c.rect(32, 516, 656, 190, c.grad("#FF8A4C", "#F0467C", 0, 0, 1, 0), 34)
    c.circle(468, 516, 22, "#FFF7EC")
    c.circle(468, 706, 22, "#FFF7EC")
    line(c, "M468 550v122", "#FFFFFF99", 4)
    c.text("TODAY'S PICK", 66, 556, 23, "#FFE9B0", "slab", "start")
    c.text("Block Blast", 66, 608, 46, "#FFFFFF", "slab", "start")
    c.rect(66, 642, 170, 48, "#FFFFFF", 24)
    c.text("Play now", 151, 666, 25, "#C4285C", "slab")
    poster(c, "116_BLOCKBLAST", 512, 532, 150, 158, 24)
    # continue + recent as a trail
    c.text("Jump back in", 36, 758, 32, "#2E1A4F", "slab", "start")
    poster(c, "118_RINGSORT", 32, 792, 250, 250, 40)
    c.rect(48, 966, 218, 62, "#2E1A4FDD", 31)
    c.text("Continue - Lv 12", 157, 997, 22, "#FFFFFF", "slab")
    for i, gid in enumerate(("73_2048", "59_SUDOKU", "92_FLOW", "74_WORDLE")):
        px, py = 304 + (i % 2) * 196, 792 + (i // 2) * 130
        poster(c, gid, px, py, 120 + 68, 120, 28)
    c.text("All games", 36, 1098, 32, "#2E1A4F", "slab", "start")
    toggle_sort(c, 1098, "#6C5A86", "#FFFFFF", "list")
    for i, (gid, name, cat, col) in enumerate((("141_ARROWS", "Arrows", "Puzzle - Level 4", 1), ("59_SUDOKU", "Sudoku", "Numbers - Best 3,420", 3),
                                              ("80_MINESWEEPER", "Minesweeper", "Logic - Easy", 2))):
        y = 1148 + i * 116
        c.rect(32, y, 656, 102, "#FFFFFF", 30)
        poster(c, gid, 44, y + 10, 82, 82, 22)
        c.text(name, 148, y + 36, 31, "#221535", "slab", "start")
        c.circle(156, y + 74, 8, CAT_COL[col])
        c.text(cat, 174, y + 74, 22, "#6C5A86", "sans", "start")
        c.circle(634, y + 51, 30, CAT_COL[col])
        c.poly([(624, y + 36), (624, y + 66), (650, y + 51)], "#FFFFFF")
    nav(c, "#2E1A4F", "#FFC23D", "#BCAED6", floating=True)
    return c


# ---- C: Neon Cabinet -----------------------------------------------------------------------
def neon():
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, c.grad("#1B0F33", "#0E0820"))
    c.glow(120, 240, 340, 280, "#8A3CF0", .5)
    c.glow(640, 760, 340, 300, "#F0467C", .28)
    status(c)
    c.text("POCKET", 36, 98, 46, "#FFFFFF", "slab", "start")
    c.text("ARCADE", 250, 98, 46, "#37E0D0", "slab", "start")
    c.octagon(646, 98, 76, "#2E1A4F", lip=6)
    icon(c, "search", 646, 98, "#37E0D0")
    # recently played as story rings; first one is "continue"
    for i, (gid, t) in enumerate((("118_RINGSORT", "Continue"), ("73_2048", "2048"), ("59_SUDOKU", "Sudoku"), ("92_FLOW", "Flow"), ("74_WORDLE", "Wordle"))):
        x = 92 + i * 134
        c.circle(x, 224, 62, "#37E0D0" if i == 0 else "#8A4FD6")
        c.circle(x, 224, 55, "#1B0F33")
        poster(c, gid, x - 49, 175, 98, 98, 49)
        c.text(t, x, 314, 21, "#37E0D0" if i == 0 else "#BCAED6", "slab")
    # cabinet screen: today's pick
    c.plate(32, 356, 656, 420, "#3A2068", c=52, lip=14)
    poster(c, "132_SLOPE", 56, 380, 608, 296, 30)
    c.rect(56, 380, 262, 54, "#FFC23D", 20)
    c.text("TODAY'S PICK", 187, 407, 24, "#2E1A4F", "slab")
    c.text("Ball Run", 64, 724, 42, "#FFFFFF", "slab", "start")
    c.plate(470, 692, 196, 66, "#37E0D0", c=20, lip=8)
    c.text("PLAY", 568, 725, 34, "#0E2A2A")
    # category keys
    for i, t in enumerate(CATS):
        x, y = 32 + (i % 4) * 168, 808 + (i // 4) * 92
        c.plate(x, y, 152, 74, CAT_COL[i] if i == 0 else "#2A1A4A", c=18, lip=7)
        c.rect(x + 20, y + 62, 112, 5, CAT_COL[i], 2)
        c.text(t, x + 76, y + 35, 26, "#FFFFFF", "slab")
    c.text("All games", 36, 1034, 32, "#FFFFFF", "slab", "start")
    toggle_sort(c, 1034, "#BCAED6", "#2A1A4A")
    for i, (gid, name) in enumerate((("141_ARROWS", "Arrows"), ("154_QUEENS", "Petdoku"), ("99_WATERSORT", "Water Sort"), ("44_CONNECT4", "4 in a row"))):
        px, py = 32 + (i % 2) * 336, 1082 + (i // 2) * 222
        poster(c, gid, px, py, 320, 206, 30)
        c.rect(px, py + 150, 320, 56, "#0E0820CC", 24)
        c.text(name, px + 20, py + 178, 25, "#FFFFFF", "slab", "start")
        c.octagon(px + 288, py + 34, 46, "#FFFFFF", lip=0)
        icon(c, "star", px + 288, py + 35, "#E8A600" if i < 2 else "#9A8CB5")
    nav(c, "#241640", "#37E0D0", "#8F7FB0")
    return c


def main():
    shots = [(t, f().save("home-%s" % t[0].lower(), 1)) for t, f in (("A - Spotlight", spotlight), ("B - Grape Vine", vine), ("C - Neon Arcade", neon))]
    w, h, gap = 600, 1343, 36
    sheet = Image.new("RGB", (3 * w + 4 * gap, h + 100), "#222222")
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 30)
    for i, (t, im) in enumerate(shots):
        x = gap + i * (w + gap)
        d.text((x, 26), t, fill="#FFCE5C", font=font)
        sheet.paste(im.resize((w, h)).convert("RGB"), (x, 76))
    sheet.save(HERE / "home-variants.png")


if __name__ == "__main__":
    main()
