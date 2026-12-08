"""Design drawing only: the setup screen at all five difficulty levels, with new faces."""
import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from PIL import Image, ImageDraw, ImageFont

from next10 import Canvas, icon

TIERS = [("Easy", "#3FB46A", "#1F6B3C"), ("Medium", "#FFB81F", "#9A6200"), ("Hard", "#FF7A45", "#A23A12"),
         ("Extra Hard", "#F0467C", "#8E1B45"), ("Ultra Hard", "#8A3CF0", "#43168A")]
INK = "#221535"


def octa(c, x, y, r, fill, extra=""):
    c.poly([(x + r * math.cos(math.pi / 8 + i * math.pi / 4), y + r * math.sin(math.pi / 8 + i * math.pi / 4))
            for i in range(8)], fill, extra)


def stroke(w, col=INK):
    return 'stroke="%s" stroke-width="%d" fill="none" stroke-linecap="round" stroke-linejoin="round"' % (col, w)


def berry(c, x, y, r, col, dark):
    c.circle(x, y + r * .08, r, dark)
    c.circle(x, y - r * .03, r * .95, c.grad(col, dark))
    c.path("M%d %dq%d %d %d %d" % (x - r * .6, y - r * .35, r * .15, -r * .4, r * .55, -r * .48),
           extra=stroke(max(5, int(r * .1)), "#FFFFFF77"))


def face(c, tier, x, y):
    """Grape mascot: gains a power-up and one more little helper at each level."""
    _, col, dark = TIERS[tier]
    c.glow(x, y, 270, 210, col, .6)
    if tier >= 3:      # flames behind
        for dx, h, f in ((-120, 150, "#FF7A1F"), (-62, 205, "#FFB81F"), (8, 235, "#FF7A1F"), (74, 200, "#FFB81F"), (126, 145, "#FF7A1F")):
            c.path("M%d %dQ%d %d %d %dQ%d %d %d %dz" % (x + dx - 42, y, x + dx - 46, y - h * .55, x + dx + 6, y - h,
                                                       x + dx + 50, y - h * .5, x + dx + 42, y), f)
    # one helper berry per level above Easy
    for i, (dx, dy) in enumerate(((-168, 70), (168, 70), (-190, -50), (190, -50))[:tier]):
        bx, by = x + dx, y + dy
        berry(c, bx, by, 36, col, dark)
        for s in (-1, 1):
            c.circle(bx + s * 12, by - 2, 7, INK)
        c.path("M%d %dq10 %d 20 0" % (bx - 10, by + 14, 10 if tier < 2 else -8), extra=stroke(5))
    berry(c, x, y + 8, 128, col, dark)
    if tier < 4:       # stem and leaf
        c.path("M%d %dq-4 -34 20 -48" % (x, y - 112), extra=stroke(16, "#6B4A1F"))
        c.path("M%d %dq50 -52 98 -14q-48 40 -98 14z" % (x + 8, y - 136), "#4FC96B")
    if tier == 3:      # horns
        for s in (-1, 1):
            c.path("M%d %dq%d -20 %d -88q%d 34 %d 62z" % (x + s * 60, y - 96, s * 52, s * 58, s * 24, -s * 4), "#FFF1D6")
    if tier == 4:      # crown
        c.poly([(x - 86, y - 98), (x - 100, y - 188), (x - 46, y - 142), (x, y - 212), (x + 46, y - 142),
                (x + 100, y - 188), (x + 86, y - 98)], "#FFC23D", 'stroke="#9A6200" stroke-width="7"')
        c.circle(x, y - 134, 15, "#F0467C")
    for s in (-1, 1):
        ex = x + s * 46
        if tier == 0:  # cool shades
            c.path("M%d %dh74q-4 56 -38 56q-34 0 -36 -56z" % (ex - 37, y - 36), INK)
            c.path("M%d %dl22 -4" % (ex - 18, y - 18), extra=stroke(8, "#FFFFFF"))
            continue
        c.circle(ex, y - 8, 28, "#FFFFFF")
        c.circle(ex - s * 6, y - 4, 13, INK if tier < 4 else "#E0233B")
        c.circle(ex - s * 6 + 5, y - 10, 4, "#FFFFFF")
        if tier >= 2:
            tilt = {2: 14, 3: 26, 4: 34}[tier]
            c.path("M%d %dL%d %d" % (ex + s * 32, y - 44 - tilt, ex - s * 28, y - 40), extra=stroke(15))
    if tier == 0:
        c.path("M%d %dh30" % (x - 15, y - 28), extra=stroke(10))
        c.path("M%d %dq44 40 80 -8" % (x - 36, y + 52), extra=stroke(14))
    elif tier == 1:    # sweatband and determined grin
        c.path("M%d %dq112 -34 224 0" % (x - 112, y - 58), extra=stroke(30, "#FFFFFF"))
        c.path("M%d %dq112 -34 224 0" % (x - 112, y - 58), extra=stroke(8, "#F0467C"))
        c.path("M%d %dq40 40 80 0z" % (x - 40, y + 48), INK)
    elif tier == 2:    # war paint and clenched teeth
        for s in (-1, 1):
            c.path("M%d %dl%d 8" % (x + s * 66, y + 36, s * 34), extra=stroke(12, "#FFFFFF"))
        c.rect(x - 46, y + 46, 92, 38, INK, 14)
        c.rect(x - 38, y + 54, 76, 22, "#FFFFFF", 6)
        for dx in (-18, 0, 18):
            c.rect(x + dx - 2, y + 54, 4, 22, INK)
    else:
        c.path("M%d %dq58 -40 116 0q-20 48 -58 48q-38 0 -58 -48z" % (x - 58, y + 56), INK)
        for dx in (-34, 12):
            c.poly([(x + dx, y + 44), (x + dx + 11, y + 68), (x + dx + 22, y + 40)], "#FFFFFF")


def screen(tier, poster):
    name, col, dark = TIERS[tier]
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, c.grad("#F6F1FF", "#E6DBF8"))
    c.rect(0, 0, 720, 620, "#2E1A4F")
    c.add('<image href="%s" x="0" y="-240" width="720" height="923" opacity=".3"/>' % poster.as_uri())
    c.rect(0, 620, 720, 992, c.grad("#F6F1FF", "#E6DBF8"))
    c.rect(0, 612, 720, 12, col)
    c.text("9:41", 40, 38, 26, "#FFFFFF", "sans", "start")
    for x, kind in ((70, "back"), (650, "gear")):
        c.octagon(x, 152, 96, "#FFFFFF", lip=7)
        if kind == "back":
            icon(c, "back", x, 152, 40, "#6B2FB3")
        else:
            for i in range(8):
                a = i * math.pi / 4
                c.circle(x + 24 * math.cos(a), 152 + 24 * math.sin(a), 8, "#6B2FB3")
            c.circle(x, 152, 23, "#6B2FB3")
            c.circle(x, 152, 10, "#FFFFFF")
    c.text("PETDOKU", 360, 156, 54, "#FFFFFF")
    for i, s in enumerate(("Solve the puzzle by working out how", "to place one pet per column and row,",
                           "and one pet per color, without", "any pets touching.")):
        c.text(s, 360, 262 + i * 46, 32, "#FFFFFF", "sans")
    c.octagon(650, 530, 92, "#FFFFFF", lip=7)
    c.poly([(650 + math.sin(i * math.pi / 5) * (30 if i % 2 == 0 else 13), 530 - math.cos(i * math.pi / 5) * (30 if i % 2 == 0 else 13))
            for i in range(10)], "#C9BEDD")
    face(c, tier, 360, 690)
    c.text(name.upper(), 360, 912, 70, dark if tier == 1 else col)
    # five-stop slider
    c.rect(52, 996, 616, 104, "#FFFFFF", 36)
    kx = 118 + tier * 121
    c.rect(66, 1010, kx - 66 + 40, 76, c.grad(col, dark), 28)
    for i in range(5):
        c.circle(118 + i * 121, 1048, 10, "#FFFFFF" if i < tier else "#BCAED6")
    c.octagon(kx, 1048, 128, "#FFFFFF", lip=8)
    c.octagon(kx, 1048, 68, col, lip=0)
    c.text("Swipe to change difficulty", 360, 1146, 27, "#5C4C75", "sans")
    c.plate(140, 1240, 440, 136, col, c=36, lip=12)
    c.text("PLAY", 360, 1292, 66, "#FFFFFF", shadow=dark)
    c.text("Level 4", 360, 1350, 32, "#FFFFFF", "sans")
    c.plate(598, 1260, 104, 96, "#8A4FD6", c=24, lip=9)
    c.text("?", 650, 1308, 66, "#FFFFFF")
    for i in range(8):
        octa(c, 71 + i * 94, 1560, 26, "#CFC0EE")
    return c


def main():
    poster = HERE.parent.parent / "Assets/Resources/ReferencePosters/154_QUEENS.png"
    shots = [screen(i, poster).save("difficulty-%d" % i, 1) for i in range(5)]
    w, h, gap = 400, 896, 24
    sheet = Image.new("RGB", (5 * w + 6 * gap, h + 90), "#222222")
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 24)
    for i, im in enumerate(shots):
        x = gap + i * (w + gap)
        d.text((x, 22), "PROPOSED - " + TIERS[i][0], fill="#FFCE5C", font=font)
        sheet.paste(im.resize((w, h)).convert("RGB"), (x, 66))
    sheet.save(HERE / "difficulty-screens.png")


if __name__ == "__main__":
    main()
