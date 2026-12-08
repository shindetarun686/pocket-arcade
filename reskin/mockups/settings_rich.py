"""Design drawing only: rich Settings screen. Items tagged NEW do not exist in the app yet."""
import math
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from PIL import Image, ImageDraw, ImageFont

import next40 as k
import shared
from next10 import Canvas

W, H = 1080, 2420
THEMES = {
    "light": dict(bg=("#7F55D9", "#E7DFFB"), card=("#FFFFFF", "#F4EEFF"), inner="#FFFFFF", ink="#1E0F4A",
                  muted="#53448A", line="#E4DBF6", track="#D3CBE8", edge="#FFFFFF", sel="#EBDDFF"),
    "dark": dict(bg=("#3A1F78", "#120A24"), card=("#2C1E4C", "#231741"), inner="#34245A", ink="#F5F0FF",
                 muted="#BFB0E4", line="#46346E", track="#52407E", edge="#5A4492", sel="#4A2E86"),
}


def draw(mode, tab=None):
    t = THEMES[mode]
    c = Canvas(W, H)
    c.rect(0, 0, W, H, c.grad(*t["bg"]))
    c.rect(0, 0, W, 460, c.grad("#3A1590", t["bg"][0]))
    for d, col, o in (("M0 190C260 90 520 300 780 170S1010 60 1080 90V0H0Z", "#5B2BC4", ".55"),
                      ("M330 250C600 300 760 90 1080 200V120C820 60 640 250 330 250Z", "#A878FF", ".4")):
        c.path(d, col, 'opacity="%s"' % o)
    c.glow(390, 66 + 20, 150, 130, "#B58CFF", .9)

    P = c.grad("#A35CFF", "#5A17C9")

    # game theme: cut corners and octagons, as on the other screens
    plain_circle = c.circle

    def cut_rect(x, y, w, h, fill, r=0, extra=""):
        if r < 10:
            Canvas.rect(c, x, y, w, h, fill, r, extra)
            return
        k_ = min(r * .75, h * .3, w * .3)
        c.poly([(x + k_, y), (x + w - k_, y), (x + w, y + k_), (x + w, y + h - k_), (x + w - k_, y + h),
                (x + k_, y + h), (x, y + h - k_), (x, y + k_)], fill, extra)

    def octa(x, y, r, fill, extra=""):
        if r < 17 or fill == "none":
            plain_circle(x, y, r, fill, extra)
            return
        c.poly([(x + r * 1.06 * math.cos(math.pi / 8 + i * math.pi / 4), y + r * 1.06 * math.sin(math.pi / 8 + i * math.pi / 4))
                for i in range(8)], fill, extra)

    c.rect, c.circle = cut_rect, octa

    def line_style(col, w):
        return 'stroke="%s" stroke-width="%s" fill="none" stroke-linecap="round" stroke-linejoin="round"' % (col, w)

    def ico(kind, x, y, s, col):
        u = s / 48
        g = lambda d, w=0: c.add('<g transform="translate(%.1f %.1f) scale(%.3f)"><path d="%s" %s/></g>'
                                 % (x - 24 * u, y - 24 * u, u, d, line_style(col, w) if w else 'fill="%s"' % col))
        if kind == "speaker":
            g("M6 18h8l12-10v32l-12-10H6z"); g("M32 16q7 8 0 16M38 9q13 15 0 30", 4)
        elif kind == "mute":
            g("M6 18h8l12-10v32l-12-10H6z"); g("M32 18l12 12M44 18l-12 12", 4)
        elif kind == "note":
            g("M18 36V10l24-5v26", 5); g("M12 30a7 6 0 1 0 .1 0zM36 25a7 6 0 1 0 .1 0z")
        elif kind == "vibe":
            g("M15 7h18v34H15zM8 15v18M2 20v8M40 15v18M46 20v8", 4)
        elif kind == "phones":
            g("M7 30v-6a17 17 0 0 1 34 0v6", 5); g("M5 26h10v16H5zM33 26h10v16H33z")
        elif kind == "gear":
            for i in range(8):
                a = i * math.pi / 4
                c.circle(x + 18 * u * math.cos(a), y + 18 * u * math.sin(a), 6 * u, col)
            c.circle(x, y, 17 * u, col); c.circle(x, y, 7 * u, "#5A17C9")
        elif kind == "palette":
            g("M24 5C11 5 4 14 4 24s9 19 20 19c6 0 3-7 7-9s13 2 13-10S36 5 24 5z")
            for dx, dy in ((-10, -4), (-2, -11), (9, -8)):
                c.circle(x + dx * u, y + dy * u, 3.6 * u, "#7A2FE0")
        elif kind == "screen":
            g("M5 9h38v26H5zM16 43h16M24 35v8", 4)
        elif kind == "game":
            g("M12 13h24q10 0 10 16t-8 11q-5-1-7-7H17q-2 6-7 7t-8-11q0-16 10-16z")
            c.path("M%f %fh%fM%f %fv%f" % (x - 15 * u, y - u, 10 * u, x - 10 * u, y - 6 * u, 10 * u), extra=line_style("#7A2FE0", 4 * u))
            c.circle(x + 10 * u, y - 4 * u, 3 * u, "#7A2FE0"); c.circle(x + 15 * u, y + 2 * u, 3 * u, "#7A2FE0")
        elif kind == "bars":
            g("M6 30h8v12H6zM20 19h8v23h-8zM34 7h8v35h-8z")
        elif kind == "calendar":
            g("M6 11h36v31H6zM6 20h36M15 5v10M33 5v10", 4); g("M13 26h6v6h-6zM29 26h6v6h-6z")
        elif kind == "globe":
            g("M24 5a19 19 0 1 0 .1 0zM5 24h38M24 5q-18 19 0 38q18-19 0-38", 3.5)
        elif kind == "shield":
            g("M24 4l17 6v13q-2 15-17 21Q9 38 7 23V10z", 4); g("M24 12v24q9-5 10-13v-8z")
        elif kind == "doc":
            g("M10 5h28v38H10zM17 16h14M17 24h14M17 32h9", 4)
        elif kind == "reset":
            g("M12 14a17 17 0 1 1-4 15M12 4v12h12", 5)
        elif kind == "sun":
            c.circle(x, y, 10 * u, "none", 'stroke="%s" stroke-width="%.1f"' % (col, 4 * u))
            for i in range(8):
                a = i * math.pi / 4
                c.path("M%f %fL%f %f" % (x + 16 * u * math.cos(a), y + 16 * u * math.sin(a), x + 22 * u * math.cos(a), y + 22 * u * math.sin(a)), extra=line_style(col, 4 * u))
        elif kind == "moon":
            g("M28 5A20 20 0 1 0 43 33A16 16 0 0 1 28 5z")
        elif kind == "ads":
            g("M6 18h10l22-10v32L16 30H6zM14 31v11", 4)

    def tick(x, y, s, col="#FFFFFF"):
        c.path("M%f %fl%f %f %f %f" % (x - s, y, s * .7, s * .7, s * 1.3, -s * 1.4), extra=line_style(col, s * .42))

    def text(s, x, y, size, col=None, anchor="start", face="sans"):
        c.text(s, x, y, size, col or t["ink"], face, anchor)

    def new_tag(x, y):
        c.rect(x, y - 17, 78, 34, c.grad("#FFD45E", "#F2A60C"), 17)
        c.text("NEW", x + 39, y, 21, "#3A2200", "slab")

    def box(x, y, w, h, r=34, fill=None, glow=True):
        if glow:
            c.rect(x, y + 10, w, h, "#2A0F6E", r, 'opacity=".16"')
        c.rect(x, y, w, h, fill or t["inner"], r, 'stroke="%s" stroke-width="3"' % t["edge"])

    def card(y, h, title, icon_kind):
        box(40, y, 1000, h, 44, c.grad(*t["card"]))
        c.rect(70, y + 28, 78, 64, "#3A1590", 22)
        c.rect(70, y + 22, 78, 64, P, 22)
        ico(icon_kind, 109, y + 54, 46, "#FFFFFF")
        text(title, 172, y + 56, 42, face="slab")

    def switch(x, y, on, dim=False):
        o = ' opacity=".5"' if dim else ""
        c.rect(x, y - 30, 108, 60, P if on else t["track"], 30, o)
        c.circle(x + (78 if on else 30), y + 3, 25, "#00000030")
        c.circle(x + (78 if on else 30), y, 25, "#FFFFFF")

    def slider(x, y, w, frac):
        c.rect(x, y - 11, w, 22, t["track"], 11)
        c.rect(x, y - 11, w * frac, 22, P, 11)
        c.circle(x + w * frac, y + 5, 33, "#2A0F6E40")
        c.circle(x + w * frac, y, 33, "#FFFFFF")
        c.circle(x + w * frac, y, 18, P)

    def pill(x, y, s):
        c.rect(x, y - 33, 150, 66, t["sel"], 33)
        c.text(s, x + 75, y, 34, "#6B1FD6" if mode == "light" else "#E2D2FF", "slab")

    # header
    box(56, 56, 98, 98, 30, c.grad("#7C45DE", "#4A1BA8"))
    c.path("M117 82l-24 23 24 23", extra=line_style("#FFFFFF", 12))
    c.circle(390, 106, 68, c.grad("#8E56EE", "#3F149B"), 'stroke="#B999FF" stroke-width="4"')
    ico("gear", 390, 106, 92, "#FFFFFF")
    c.text("Settings", 490, 108, 82, "#FFFFFF", "slab", "start")

    if tab:
        tx = 0 if tab == "basics" else 1
        box(40, 208, 1000, 112, 56)
        c.rect(52 + tx * 488, 220, 488, 88, P, 44)
        for i, s_ in enumerate(("Basics", "Play & About")):
            c.text(s_, 296 + i * 488, 264, 40, "#FFFFFF" if i == tx else t["muted"], "slab")
        c.add('<g transform="translate(0 150)">')
    if tab == "more":
        more(c, t, card, box, switch, text, ico, line_style, P, mode)
        c.add("</g>")
        return c

    # sound
    card(200, 460, "Sound & Feedback", "speaker")
    for i, (label, kind, on, dim) in enumerate((("Music", "note", False, True), ("Sound", "speaker", True, False), ("Vibration", "vibe", True, False))):
        x = 70 + i * 316
        box(x, 312, 300, 168, 30, t["sel"] if label == "Sound" else None)
        ico(kind, x + 52, 358, 54, "#7A2FE0" if mode == "light" else "#C7A6FF")
        text(label, x + 94, 358, 34)
        switch(x + 166, 430, on, dim)
        if label == "Sound" and not tab:
            new_tag(x + 26, 432)
        if dim:
            text("Coming soon", x + 26, 432, 23, t["muted"])
    box(70, 500, 940, 132, 30)
    ico("mute", 126, 566, 52, t["muted"])
    slider(180, 566, 560, .8)
    ico("speaker", 798, 566, 52, t["muted"])
    pill(836, 566, "80%")

    # appearance
    card(690, 300, "Appearance", "palette")
    for i, (label, kind, fill, ink, selected, new) in enumerate((
            ("Light", "sun", "#FFF9EC", "#1E0F4A", mode == "light", False),
            ("Dark", "moon", "#221A4E", "#FFFFFF", mode == "dark", False))):
        x = 100 + i * 458
        c.rect(x, 808, 422, 150, "#2A0F6E30", 30)
        c.rect(x, 800, 422, 150, fill or c.grad("#B06CFF", "#4B16B5"), 30,
               'stroke="%s" stroke-width="%d"' % (("#8A3CF0", 8) if selected else (t["edge"], 3)))
        ico(kind, x + 211, 855, 70, "#F5A300" if label == "Light" else "#FFD45E" if label == "Dark" else "#FFFFFF")
        text(label, x + 211, 915, 36, ink, "middle", "slab")
        if selected:
            c.circle(x + 416, 806, 30, P, 'stroke="#FFFFFF" stroke-width="5"')
            tick(x + 416, 806, 13)

    # display
    card(1020, 380, "Display", "screen")
    box(70, 1132, 940, 244, 30)
    text("Resolution", 108, 1194, 36)
    slider(370, 1194, 430, 1)
    pill(836, 1194, "100%")
    c.rect(108, 1254, 864, 3, t["line"])
    text("Max FPS", 108, 1314, 36)
    for x, o, r in ((276, ".2", 14), (304, ".45", 15), (338, "1", 18)):
        c.circle(x, 1314, r, "#8A3CF0", 'opacity="%s"' % o)
    slider(390, 1314, 410, .33)
    pill(836, 1314, "60")

    if not tab:
        card(1430, 300, "Gameplay", "game")
        box(70, 1542, 940, 164, 30)
        ico("bars", 126, 1582, 48, "#8A3CF0")
        text("Difficulty", 172, 1582, 34)
        new_tag(340, 1582)
        c.rect(468, 1550, 516, 66, t["track"], 33, 'opacity=".6"')
        c.rect(640, 1552, 172, 62, P, 31)
        for i, s in enumerate(("Easy", "Medium", "Hard")):
            text(s, 554 + i * 172, 1583, 31, "#FFFFFF" if i == 1 else t["ink"], "middle", "slab")
        c.rect(108, 1626, 864, 3, t["line"])
        ico("calendar", 126, 1668, 48, "#8A3CF0")
        text("Daily reminder", 172, 1668, 34)
        new_tag(440, 1668)
        switch(864, 1668, True)


    # general
    rows = (("Language", "globe", "English", False), ("Targeted Ads", "ads", None, False),
            ("Additional settings", "gear", "", False), ("Privacy policy", "shield", "", True),
            ("Terms of use", "doc", "", True), ("Reset progress", "reset", "", True))
    if tab:
        rows = rows[:3]
        c.add('<g transform="translate(0 -330)">')
    card(1760, 100 + len(rows) * 86 + 30, "General", "gear")
    box(70, 1872, 940, len(rows) * 86, 30)
    for i, (label, kind, value, new) in enumerate(rows):
        y = 1915 + i * 86
        red = label == "Reset progress"
        col = "#E0233B" if red else "#7A2FE0" if mode == "light" else "#C7A6FF"
        if kind == "gear":
            c.circle(126, y, 21, col)
            c.circle(126, y, 8, t["inner"])
        else:
            ico(kind, 126, y, 46, col)
        text(label, 172, y, 34, "#E0233B" if red else t["ink"])
        if new:
            new_tag(560, y)
        if value is None:
            switch(864, y, False, True)
        else:
            if value:
                text(value, 920, y, 32, t["muted"], "end")
            c.path("M948 %dl18 17-18 17" % (y - 17), extra=line_style(t["ink"], 7))
        if i:
            c.rect(172, y - 43, 800, 3, t["line"])
    if tab:
        c.add("</g></g>")
    c.text("Pocket Arcade · plays offline", W / 2, H - 46, 28, t["ink"], "sans")
    return c


def more(c, t, card, box, switch, text, ico, line_style, P, mode):
    """Second tab: gameplay, reminder, about and reset."""
    mascots = HERE.parent.parent / "Assets/Resources/ReferenceUI"
    card(200, 470, "Gameplay", "game")
    box(70, 312, 940, 330, 30)
    text("Default difficulty", 108, 360, 38, face="slab")
    text("Used for games you have not set yet", 108, 406, 28, t["muted"])
    for i, (n, label) in enumerate((("Easy", "Easy"), ("Medium", "Medium"), ("Hard", "Hard"), ("ExtraHard", "Extra"), ("UltraHard", "Ultra"))):
        x = 180 + i * 180
        if i == 1:
            c.rect(x - 86, 430, 172, 200, t["sel"], 40)
        c.add('<image href="%s" x="%d" y="400" width="210" height="210"/>' % ((mascots / ("Difficulty%s.png" % n)).as_uri(), x - 105))
        text(label, x, 598, 30, None, "middle", "slab")
    card(700, 380, "Reminder", "calendar")
    box(70, 812, 940, 244, 30)
    text("Daily reminder", 108, 856, 38, face="slab")
    text('"Your grape misses you!"', 108, 902, 28, t["muted"])
    switch(864, 876, True)
    c.rect(108, 938, 864, 3, t["line"])
    text("Remind me at", 108, 998, 34)
    for i, s_ in enumerate(("09:00", "18:00", "21:00")):
        x = 540 + i * 150
        c.rect(x, 964, 132, 68, P if i == 1 else t["sel"], 30)
        text(s_, x + 66, 998, 30, "#FFFFFF" if i == 1 else None, "middle", "slab")
    card(1110, 386, "About", "shield")
    box(70, 1222, 940, 258, 30)
    for i, (label, kind, value) in enumerate((("Privacy policy", "shield", None), ("Terms of use", "doc", None), ("App version", "gear", "1.0"))):
        y = 1265 + i * 86
        ico(kind, 126, y, 46, "#7A2FE0" if mode == "light" else "#C7A6FF")
        text(label, 172, y, 34)
        if value:
            text(value, 970, y, 32, t["muted"], "end")
        else:
            c.path("M948 %dl18 17-18 17" % (y - 17), extra=line_style(t["ink"], 7))
        if i:
            c.rect(172, y - 43, 800, 3, t["line"])
    c.rect(70, 1544, 940, 130, "#8E1B45", 44)
    c.rect(70, 1532, 940, 130, c.grad("#F86A98", "#E0356C"), 44)
    ico("reset", 322, 1597, 56, "#FFFFFF")
    text("RESET PROGRESS", 580, 1597, 44, "#FFFFFF", "middle", "slab")


def tabs_sheet():
    items = [(m, tb) for m in ("light", "dark") for tb in ("basics", "more")]
    w, gap = 500, 30
    h = round(w * H / W)
    sheet = Image.new("RGB", (4 * w + 5 * gap, h + 90), "#222222")
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 26)
    for i, (m, tb) in enumerate(items):
        x = gap + i * (w + gap)
        d.text((x, 22), "PROPOSED - %s, tab %d" % (m, 1 if tb == "basics" else 2), fill="#FFCE5C", font=font)
        sheet.paste(draw(m, tb).save("settings-%s-%s" % (tb, m), 1).resize((w, h)).convert("RGB"), (x, 66))
    sheet.save(HERE / "settings-tabs.png")


def main():
    k.OLD = True
    before = shared.settings().save("settings-before", 1)
    light, dark = (draw(m).save("settings-rich-" + m, 1) for m in ("light", "dark"))
    light.save(HERE / "settings-rich-light.png")
    dark.save(HERE / "settings-rich-dark.png")
    w, gap = 640, 40
    h = round(w * H / W)
    sheet = Image.new("RGB", (3 * w + 4 * gap, h + 130), "#222222")
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 30)
    for i, (title, im) in enumerate((("BEFORE", before), ("PROPOSED - light", light), ("PROPOSED - dark", dark))):
        x = gap + i * (w + gap)
        d.text((x, 24), title, fill="white" if i == 0 else "#FFCE5C", font=font)
        im = im.resize((w, round(w * im.height / im.width)))
        sheet.paste(im.convert("RGB"), (x, 72))
    d.text((gap, h + 90), "NEW = a feature the app does not have yet. The proposed screen scrolls on a phone.", fill="white", font=font)
    sheet.save(HERE / "before-after-settings.png")


if __name__ == "__main__":
    tabs_sheet()
