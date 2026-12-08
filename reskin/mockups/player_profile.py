"""Design drawing only: home greeting and the player profile."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from PIL import Image, ImageDraw, ImageFont

from extras import INK, MUTED, P, cup, page
from home_variants import RES, icon, line, spotlight


def pencil(c, x, y, r=22):
    c.circle(x, y, r, "#FFC23D")
    line(c, "M%d %dl%d %d" % (x - r * .4, y + r * .4, r * .8, -r * .8), "#4A2A00", max(4, int(r * .28)))


def avatar(c, i, x, y, size):
    c.add('<image href="%s" x="%d" y="%d" width="%d" height="%d"/>'
          % ((RES / "ReferenceUI" / ("Avatar_%d.png" % i)).as_uri(), x - size / 2, y - size / 2, size, size))


def header(name, grape=0):
    def draw(c):
        c.circle(84, 104, 47, "#FFC23D")
        c.circle(84, 104, 41, "#F6F1FF")
        avatar(c, grape, 84, 104, 84)
        pencil(c, 120, 134, 17)
        c.text("Hi, %s!" % name, 150, 86, 42, "#FFFFFF", "slab", "start")
        c.text("Ready to play?", 150, 130, 25, "#D9C8FF", "sans", "start")
        c.octagon(554, 100, 76, "#FFC23D", lip=6)
        cup(c, 554, 100, "#5A3600")
        c.octagon(646, 100, 76, "#FFFFFF", lip=6)
        icon(c, "search", 646, 100, P)
    return draw


def profile(name, grape=0):
    c = page("My Profile")
    c.glow(360, 340, 210, 170, "#B58CFF", .55)
    c.circle(360, 340, 126, "#FFC23D")
    c.circle(360, 340, 114, "#FFFFFF")
    avatar(c, grape, 360, 340, 224)
    c.text("PICK YOUR GRAPE", 40, 500, 26, P, "slab", "start")
    c.rect(32, 526, 656, 512, "#FFFFFF", 36)
    for i in range(20):
        x, y = 108 + (i % 5) * 126, 594 + (i // 5) * 124
        if i == grape:
            c.rect(x - 59, y - 59, 118, 118, "#FFF1CC", 30)
        avatar(c, i, x, y, 108)
    c.text("WHAT SHOULD WE CALL YOU?", 40, 1078, 26, P, "slab", "start")
    c.rect(32, 1102, 656, 100, "#8A4FD6", 32)
    c.rect(38, 1108, 644, 88, "#FFFFFF", 27)
    c.text(name, 68, 1152, 40, INK, "slab", "start")
    pencil(c, 640, 1152, 27)
    c.text("Up to 12 letters. Stays on this phone only.", 40, 1232, 23, MUTED, "sans", "start")
    c.plate(60, 1310, 600, 104, "#3FB46A", c=30, lip=10)
    c.text("SAVE", 360, 1362, 40, "#FFFFFF", "slab")
    return c


def main():
    shots = (("1. Home, before editing", spotlight(header("Player")).save("profile-home", 1)),
             ("2. Tap the grape: My Profile", profile("Player").save("profile-edit", 1)),
             ("3. After saving (example name)", spotlight(header("Sneha", 1)).save("profile-home-named", 1)))
    w, h, gap = 600, 1343, 36
    sheet = Image.new("RGB", (3 * w + 4 * gap, h + 100), "#222222")
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 30)
    for i, (t, im) in enumerate(shots):
        x = gap + i * (w + gap)
        d.text((x, 26), t, fill="#FFCE5C", font=font)
        sheet.paste(im.resize((w, h)).convert("RGB"), (x, 76))
    sheet.save(HERE / "profile.png")


if __name__ == "__main__":
    main()
