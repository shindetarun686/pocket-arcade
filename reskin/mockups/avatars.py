"""The 20 profile grapes: writes Avatar_0..19 for the app and the preview sheet."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from PIL import Image, ImageDraw, ImageFont

from difficulty import INK, berry, stroke
from next10 import Canvas, dark

OUT = HERE.parent.parent / "Assets/Resources/ReferenceUI"
# Order is saved on the phone, so only ever add to the end.
GRAPES = (("Cool", "#3FB46A"), ("Happy", "#FFB81F"), ("Laughing", "#FF7A45"), ("Winking", "#F0467C"), ("In love", "#E0457B"),
          ("Surprised", "#2F9BE8"), ("Sad", "#5B73C9"), ("Crying", "#3FA9D6"), ("Angry", "#D93A4A"), ("Sleepy", "#7A68B8"),
          ("Silly", "#8CC63F"), ("Shy", "#F58CB4"), ("Starry", "#8A3CF0"), ("Clever", "#1FA98F"), ("Party", "#C64FD6"),
          ("Royal", "#6B2FB3"), ("Thinking", "#A9744F"), ("Scared", "#7FA8B8"), ("Kissing", "#FF6F6F"), ("Dizzy", "#9AA33A"))


def heart(c, x, y, s, col):
    c.path("M%.1f %.1fC%.1f %.1f %.1f %.1f %.1f %.1fC%.1f %.1f %.1f %.1f %.1f %.1fz" % (
        x, y + s, x - s * 1.8, y - s * .2, x - s * .7, y - s * 1.4, x, y - s * .4,
        x + s * .7, y - s * 1.4, x + s * 1.8, y - s * .2, x, y + s), col)


def star(c, x, y, r, col):
    import math
    c.poly([(x + (r if i % 2 == 0 else r * .45) * math.sin(i * math.pi / 5),
             y - (r if i % 2 == 0 else r * .45) * math.cos(i * math.pi / 5)) for i in range(10)], col)


def eye(c, x, y, r=32, look=0, down=0):
    c.circle(x, y, r, "#FFFFFF")
    c.circle(x + look, y + down + 3, r * .5, INK)
    c.circle(x + look + 6, y + down - 4, r * .16, "#FFFFFF")


def arc(c, x, y, w, bend, width=15, col=INK):
    c.path("M%.1f %.1fq%.1f %.1f %.1f 0" % (x - w / 2, y, w / 2, bend, w), extra=stroke(width, col))


def face(c, i, x=240, y=262):
    kind, col = GRAPES[i]
    shade = dark(col, .35)
    berry(c, x, y, 170, col, shade)
    if kind not in ("Royal", "Party"):
        c.path("M%d %dq-4 -34 20 -46" % (x, y - 160), extra=stroke(20, "#6B4A1F"))
        c.path("M%d %dq56 -60 112 -16q-56 46 -112 16z" % (x + 12, y - 190), "#4FC96B")
    l, r, e, m = x - 62, x + 62, y - 20, y + 68
    if kind == "Cool":
        for ex in (l, r):
            c.path("M%d %dh96q-5 72 -49 72q-44 0 -47 -72z" % (ex - 48, e - 28), INK)
            c.path("M%d %dl28 -5" % (ex - 24, e - 6), extra=stroke(10, "#FFFFFF"))
        c.path("M%d %dh36" % (x - 18, e - 18), extra=stroke(12))
        c.path("M%d %dq54 50 100 -10" % (x - 45, m), extra=stroke(17))
    elif kind == "Happy":
        eye(c, l, e); eye(c, r, e)
        arc(c, x, m - 4, 110, 66, 17)
    elif kind == "Laughing":
        for ex in (l, r):
            arc(c, ex, e + 10, 62, -50, 16)
        c.path("M%d %dh152q-8 96 -76 96q-68 0 -76 -96z" % (x - 76, m - 22), INK)
        c.path("M%d %dq32 -30 70 0q-34 24 -70 0z" % (x - 35, m + 58), "#FF6F8F")
    elif kind == "Winking":
        eye(c, l, e)
        arc(c, r, e + 6, 60, -38, 16)
        arc(c, x, m - 4, 104, 62, 17)
    elif kind == "In love":
        heart(c, l, e, 32, "#FFFFFF"); heart(c, r, e, 32, "#FFFFFF")
        heart(c, l, e, 21, "#FF2E63"); heart(c, r, e, 21, "#FF2E63")
        arc(c, x, m, 96, 56, 17)
    elif kind == "Surprised":
        eye(c, l, e, 36); eye(c, r, e, 36)
        arc(c, l, e - 54, 56, -22, 11); arc(c, r, e - 54, 56, -22, 11)
        c.circle(x, m + 20, 32, INK)
    elif kind in ("Sad", "Crying"):
        eye(c, l, e, 32, down=5); eye(c, r, e, 32, down=5)
        for s in (-1, 1):
            c.path("M%d %dL%d %d" % (x + s * 34, e - 58, x + s * 94, e - 38), extra=stroke(12))
        arc(c, x, m + 34, 94, -54, 17)
        if kind == "Crying":
            for ex in (l - 10, r + 10):
                c.path("M%d %dq-24 54 0 70q24 -16 0 -70z" % (ex, e + 34), "#BDEBFF")
        else:
            c.path("M%d %dq-20 36 0 50q20 -14 0 -50z" % (r + 22, e + 36), "#BDEBFF")
    elif kind == "Angry":
        eye(c, l, e); eye(c, r, e)
        for s in (-1, 1):
            c.path("M%d %dL%d %d" % (x + s * 104, e - 64, x + s * 26, e - 30), extra=stroke(18))
        c.rect(x - 56, m - 4, 112, 46, "#FFFFFF", 18, stroke(11))
        c.path("M%d %dh112M%d %dv46M%d %dv46" % (x - 56, m + 19, x - 19, m - 4, x + 19, m - 4), extra=stroke(7))
    elif kind == "Sleepy":
        arc(c, l, e, 62, 34, 15); arc(c, r, e, 62, 34, 15)
        c.circle(x, m + 16, 19, INK)
        for zx, zy, s in ((x + 122, y - 118, 34), (x + 166, y - 162, 22)):
            c.path("M%d %dh%dl%d %dh%d" % (zx, zy, s, -s, s, s), extra=stroke(11, "#FFFFFF"))
    elif kind == "Silly":
        eye(c, l, e, 38, 9); eye(c, r, e, 26, -8)
        arc(c, x, m, 118, 42, 17)
        c.path("M%d %dv34q28 40 56 0v-30z" % (x - 4, m + 20), "#FF6F8F", stroke(8))
    elif kind == "Shy":
        eye(c, l, e, 29, -9, 6); eye(c, r, e, 29, -9, 6)
        for s in (-1, 1):
            c.circle(x + s * 108, y + 40, 30, "#E0335F99")
        arc(c, x, m + 8, 54, 30, 14)
    elif kind == "Starry":
        for ex in (l, r):
            star(c, ex, e, 46, "#FFD43D")
        c.path("M%d %dh124q-8 76 -62 76q-54 0 -62 -76z" % (x - 62, m - 8), INK)
    elif kind == "Clever":
        eye(c, l, e, 27); eye(c, r, e, 27)
        for ex in (l, r):
            c.circle(ex, e, 47, "none", 'stroke="%s" stroke-width="13"' % INK)
        c.path("M%d %dh30" % (x - 15, e), extra=stroke(13))
        arc(c, x, m + 8, 82, 40, 15)
    elif kind == "Party":
        c.poly([(x - 70, y - 146), (x + 22, y - 244), (x + 70, y - 140)], "#FFD43D", 'stroke="#9A6200" stroke-width="8"')
        c.path("M%d %dl78 22M%d %dl52 14" % (x - 36, y - 184, x - 6, y - 220), extra=stroke(13, "#2F9BE8"))
        c.circle(x + 22, y - 242, 17, "#FF2E63")
        eye(c, l, e); arc(c, r, e + 6, 60, -38, 16)
        c.path("M%d %dh118q-8 70 -59 70q-51 0 -59 -70z" % (x - 59, m - 8), INK)
        for dx, dy, f in ((-178, -90, "#FFD43D"), (176, -70, "#37E0D0"), (-196, 40, "#FF6F8F")):
            c.rect(x + dx, y + dy, 20, 20, f, 5)
    elif kind == "Royal":
        c.poly([(x - 100, y - 136), (x - 112, y - 242), (x - 52, y - 190), (x, y - 256), (x + 52, y - 190),
                (x + 112, y - 242), (x + 100, y - 136)], "#FFC23D", 'stroke="#9A6200" stroke-width="8"')
        c.circle(x, y - 176, 17, "#F0467C")
        eye(c, l, e); eye(c, r, e)
        arc(c, l, e - 46, 62, -18, 11); arc(c, r, e - 46, 62, -18, 11)
        arc(c, x, m, 92, 48, 16)
    elif kind == "Thinking":
        eye(c, l, e, 30, 8, -8); eye(c, r, e, 30, 8, -8)
        c.path("M%d %dl62 6" % (l - 30, e - 46), extra=stroke(12))
        c.path("M%d %dq30 -26 62 -10" % (r - 30, e - 54), extra=stroke(12))
        c.path("M%d %dl66 -14" % (x - 30, m + 20), extra=stroke(15))
        c.circle(x - 46, m + 56, 30, col, 'stroke="%s" stroke-width="9"' % shade)
    elif kind == "Scared":
        c.circle(l, e, 40, "#FFFFFF"); c.circle(r, e, 40, "#FFFFFF")
        c.circle(l, e, 9, INK); c.circle(r, e, 9, INK)
        c.path("M%d %dq16 -28 32 0t32 0t32 0t32 0" % (x - 64, m + 20), extra=stroke(13))
        c.path("M%d %dq-18 34 0 46q18 -12 0 -46z" % (x + 130, y - 84), "#BDEBFF")
    elif kind == "Kissing":
        arc(c, l, e + 6, 60, -38, 16); eye(c, r, e)
        c.path("M%d %dq44 4 8 30q40 24 -8 32" % (x - 14, m - 4), extra=stroke(15))
        heart(c, x + 104, m + 22, 28, "#FF2E63")
    else:   # Dizzy
        for ex in (l, r):
            c.circle(ex, e, 36, "#FFFFFF")
            c.path("M%d %da6 6 0 0 1 12 0a12 12 0 0 1 -24 0a18 18 0 0 1 36 0a24 24 0 0 1 -48 0" % (ex - 6, e), extra=stroke(7))
        c.path("M%d %dq20 26 40 0t40 0t40 0" % (x - 60, m + 18), extra=stroke(13))


def main():
    shots = []
    for i in range(len(GRAPES)):
        c = Canvas(480, 480)
        face(c, i)
        shot = c.save("Avatar_%d" % i, 1)
        shot.resize((256, 256), Image.LANCZOS).save(OUT / ("Avatar_%d.png" % i))
        shots.append(shot)
    sheet = Image.new("RGB", (5 * 300, 4 * 330), "#F3EDFD")
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 28)
    for i, shot in enumerate(shots):
        x, y = (i % 5) * 300, (i // 5) * 330
        small = shot.resize((284, 284), Image.LANCZOS)
        sheet.paste(small, (x + 8, y + 4), small)
        d.text((x + 150, y + 304), GRAPES[i][0], fill="#221535", font=font, anchor="mm")
    sheet.save(HERE / "avatars.png")


if __name__ == "__main__":
    main()
