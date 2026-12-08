"""Design drawing only: reorganised Settings screen with the same options, day and night."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from PIL import Image, ImageDraw, ImageFont

import next40 as k
import shared
from next10 import Canvas, icon

DAY = dict(page="#F1ECFA", card="#FFFFFF", ink="#221535", muted="#5C4C75", accent="#6B2FB3",
           track="#D6CDE8", line="#ECE6F7", off="#B9AECF", head="#6B2FB3")
NIGHT = dict(page="#150E22", card="#251A3A", ink="#F3EEFC", muted="#BCAED6", accent="#BE9BFF",
             track="#463663", line="#382A52", off="#6D5C8C", head="#2E1A4F")


def screen(t, night):
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, t["page"])
    c.rect(0, 0, 720, 196, t["head"])
    c.text("9:41", 40, 38, 26, "#FFFFFF", "sans", "start")
    c.octagon(76, 128, 88, "#FFFFFF", lip=6)
    icon(c, "back", 76, 128, 36, "#6B2FB3")
    c.text("Settings", 360, 130, 52, "#FFFFFF")

    def card(title, y, h):
        c.text(title, 48, y, 30, t["muted"], "slab", "start")
        c.rect(32, y + 34, 656, h, "#00000018", 32)
        c.rect(32, y + 28, 656, h, t["card"], 32)
        return y + 28

    def line(y):
        c.rect(64, y, 592, 3, t["line"])

    def label(text, y, note=None, dim=False):
        c.text(text, 66, y - (14 if note else 0), 36, t["off"] if dim else t["ink"], "sans", "start")
        if note:
            c.text(note, 66, y + 24, 24, t["muted"], "sans", "start")

    def toggle(y, on, dim=False):
        c.rect(536, y - 30, 116, 60, t["accent"] if on else t["track"], 30, 'opacity="%s"' % (".5" if dim else "1"))
        c.circle(622 if on else 566, y, 24, "#FFFFFF" if not (night and on) else "#150E22")

    def slider(y, frac):
        c.rect(66, y - 9, 586, 18, t["track"], 9)
        c.rect(66, y - 9, 586 * frac, 18, t["accent"], 9)
        c.octagon(66 + 586 * frac, y, 54, "#FFFFFF", lip=5)
        c.octagon(66 + 586 * frac, y, 24, "#6B2FB3", lip=0)

    top = card("SOUND AND FEEL", 246, 392)
    label("Volume", top + 55)
    c.text("80%", 652, top + 55, 30, t["muted"], "sans", "end")
    slider(top + 112, .8)
    line(top + 160)
    label("Music", top + 214, "Not in this version", True)
    toggle(top + 214, False, True)
    line(top + 272)
    label("Vibration", top + 330)
    toggle(top + 330, True)

    top = card("DISPLAY", 706, 410)
    label("Dark Mode", top + 62)
    toggle(top + 62, night)
    line(top + 122)
    label("Resolution", top + 172)
    c.text("100%", 652, top + 172, 30, t["muted"], "sans", "end")
    slider(top + 232, 1)
    line(top + 280)
    label("Maximum FPS", top + 322)
    c.text("60 FPS", 652, top + 322, 30, t["accent"], "slab", "end")
    slider(top + 372, .33)
    # the app's moving-dot frame-rate preview
    c.rect(372, top + 296, 138, 52, t["line"], 26)
    for x, o in ((406, ".2"), (436, ".45")):
        c.circle(x, top + 322, 17, t["accent"], 'opacity="%s"' % o)
    c.circle(472, top + 322, 19, t["accent"])

    top = card("GENERAL", 1184, 268)
    label("Language", top + 66)
    c.text("English  ›", 652, top + 66, 32, t["muted"], "sans", "end")
    line(top + 132)
    label("Targeted Ads", top + 198, "Not in this version", True)
    toggle(top + 198, False, True)

    c.rect(32, 1500, 656, 70, "#6B2FB3", 24)
    c.text("ADDITIONAL SETTINGS", 360, 1535, 30, "#FFFFFF")
    c.text("Pocket Arcade · plays offline", 360, 1592, 22, t["muted"], "sans")
    return c


def main():
    k.OLD = True
    before = shared.settings().save("settings-before", 1)
    k.OLD = False
    items = [("BEFORE", before),
             ("PROPOSED - light", screen(DAY, False).save("settings-day", 1)),
             ("PROPOSED - dark", screen(NIGHT, True).save("settings-night", 1))]
    w, h, gap = 540, 1209, 40
    sheet = Image.new("RGB", (3 * w + 4 * gap, h + 100), "#222222")
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 28)
    d = ImageDraw.Draw(sheet)
    for i, (title, im) in enumerate(items):
        x = gap + i * (w + gap)
        d.text((x, 24), title, fill="white" if i == 0 else "#FFCE5C", font=font)
        sheet.paste(im.resize((w, h)).convert("RGB"), (x, 72))
    sheet.save(HERE / "before-after-settings.png")


if __name__ == "__main__":
    main()
