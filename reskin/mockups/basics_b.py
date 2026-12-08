"""Design drawing only: second Basics variant, "Grape Control Room"."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from PIL import Image, ImageDraw, ImageFont

from home_variants import icon, line, mascot, status
from next10 import Canvas


def draw(dark):
    ink, muted, card = ("#F3EEFC", "#BCAED6", "#251A3A") if dark else ("#221535", "#5C4C75", "#FFFFFF")
    off = "#463663" if dark else "#E4DBF6"
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, c.grad("#150E22", "#150E22") if dark else c.grad("#F6F1FF", "#E8DEFA"))
    c.rect(0, 0, 720, 190, c.grad("#4A2380", "#2E1A4F"))
    status(c)
    c.octagon(70, 116, 76, "#FFFFFF", lip=6)
    line(c, "M80 98l-20 18l20 18", "#6B2FB3", 8)
    c.text("Settings", 132, 116, 44, "#FFFFFF", "slab", "start")
    c.rect(32, 210, 656, 80, card, 40)
    c.rect(40, 218, 318, 64, "#6B2FB3", 32)
    c.text("Basics", 199, 250, 29, "#FFFFFF", "slab")
    c.text("Play & About", 521, 250, 29, muted, "slab")

    # volume: the mascot sings, beads fill up
    c.plate(32, 316, 656, 250, "#8A4FD6", c=40, lip=12)
    mascot(c, "Easy", 138, 436, 250)
    for x, y in ((212, 356), (236, 392)):
        c.circle(x, y, 10, "#FFD25A")
        line(c, "M%d %dv-34l18 8" % (x + 9, y), "#FFD25A", 6)
    c.text("VOLUME", 268, 360, 26, "#FFD25A", "slab", "start")
    c.text("80%", 652, 362, 44, "#FFFFFF", "slab", "end")
    for i in range(10):
        x, h = 280 + i * 40, 30 + i * 9
        c.rect(x - 15, 516 - h, 30, h, "#FFC23D" if i < 8 else "#FFFFFF44", 15)
    c.circle(560, 438, 24, "#FFFFFF")
    c.circle(560, 438, 12, "#6B2FB3")

    # three big switches
    for i, (t, col, on) in enumerate((("Music", "#2F9BE8", False), ("Sound", "#F0467C", True), ("Vibration", "#FF7A45", True))):
        x = 32 + i * 224
        c.plate(x, 598, 208, 218, col if on else off, c=30, lip=10)
        fg = "#FFFFFF" if on else muted
        if i == 0:
            c.circle(x + 90, 688, 14, fg)
            c.circle(x + 130, 678, 14, fg)
            line(c, "M%d 688v-46l40 -10v46" % (x + 101), fg, 7)
        elif i == 1:
            c.poly([(x + 68, 650), (x + 90, 650), (x + 116, 628), (x + 116, 698), (x + 90, 676), (x + 68, 676)], fg)
            line(c, "M%d 644q16 19 0 38M%d 632q30 31 0 62" % (x + 130, x + 144), fg, 7)
        else:
            c.rect(x + 82, 630, 44, 68, fg, 10)
            line(c, "M%d 646v36M%d 654v20M%d 646v36M%d 654v20" % (x + 64, x + 48, x + 144, x + 160), fg, 7)
        c.text(t, x + 104, 736, 29, fg, "slab")
        c.rect(x + 54, 760, 100, 36, "#FFFFFF" if on else "#00000022", 18)
        c.text("ON" if on else "SOON", x + 104, 778, 20, col if on else fg, "slab")

    # appearance: two skies
    c.text("Appearance", 36, 868, 32, ink, "slab", "start")
    for i, (t, top, bot) in enumerate((("Day", "#8FD3FF", "#FFE9A8"), ("Night", "#2B1B66", "#6B3FA8"))):
        x = 32 + i * 336
        sel = (i == 1) == dark
        if sel:
            c.rect(x - 8, 894, 336, 216, "#FFC23D", 38)
        c.rect(x, 902, 320, 200, c.grad(top, bot), 32)
        if i == 0:
            c.circle(x + 236, 960, 38, "#FFC23D")
            for dx, dy, r in ((60, 962, 22), (92, 952, 30), (124, 964, 20)):
                c.circle(x + dx, dy, r, "#FFFFFF")
        else:
            c.circle(x + 236, 960, 38, "#FFF1C2")
            c.circle(x + 256, 946, 32, "#43288A")
            for dx, dy in ((50, 940), (110, 975), (150, 932), (80, 1005)):
                c.circle(x + dx, dy, 5, "#FFFFFF")
        mascot(c, "Easy" if i == 0 else "UltraHard", x + 80, 1046, 124)
        c.text(t, x + 230, 1064, 34, "#3A2200" if i == 0 else "#FFFFFF", "slab")

    # display
    c.rect(32, 1134, 656, 196, card, 36)
    for i, (t, v, frac, col) in enumerate((("Resolution", "100%", 1.0, "#2FB67C"), ("Max FPS", "60", .5, "#2F9BE8"))):
        y = 1186 + i * 92
        c.text(t, 60, y, 28, ink, "slab", "start")
        n = int(round(frac * 8))
        for k in range(8):
            c.octagon(262 + k * 42, y, 34, col if k < n else off, lip=0)
        c.text(v, 660, y, 30, col, "slab", "end")

    # general tiles
    for i, (t, v, col) in enumerate((("Language", "English", "#6B2FB3"), ("Targeted Ads", "Off", "#9A6B3F"), ("More", "Settings", "#E8A600"))):
        x = 32 + i * 224
        c.plate(x, 1362, 208, 150, col, c=28, lip=9)
        c.text(t, x + 104, 1416, 25, "#FFFFFF", "slab")
        c.rect(x + 34, 1448, 140, 40, "#FFFFFF", 20)
        c.text(v, x + 104, 1468, 21, col, "slab")
    c.text("Pocket Arcade - plays offline", 360, 1566, 22, muted, "sans")
    return c


def main():
    w, h, gap = 520, 1164, 30
    sheet = Image.new("RGB", (2 * w + 3 * gap, h + 90), "#222222")
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 26)
    for i, name in enumerate(("light", "dark")):
        x = gap + i * (w + gap)
        d.text((x, 22), "BASICS variant B - " + name, fill="#FFCE5C", font=font)
        sheet.paste(draw(i == 1).save("basics-b-" + name, 1).resize((w, h)).convert("RGB"), (x, 66))
    sheet.save(HERE / "basics-variant-b.png")


if __name__ == "__main__":
    main()
