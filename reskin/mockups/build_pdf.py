"""Builds reskin/Pocket-Arcade-UI-proposal.pdf and keeps every proposed design's source in
reskin/design-assets (posters/screens as PNG, their SVG sources, and the picture files the build needs).
Run from this folder:  python build_pdf.py <scratch folder for BEFORE renders>"""
import shutil
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

import first9 as f9
import next10 as n
import next30 as k30
import next40 as k
import next60 as g6
import rework as r
import settings_rich
import shared as s

RESKIN = f9.HERE.parent
ASSETS = RESKIN / "design-assets"
SCRATCH = Path(sys.argv[1])
BEFORE, SRC = SCRATCH / "before", ASSETS / "svg"
POSTERS, SCREENS, SPRITES = ASSETS / "posters", ASSETS / "screens", ASSETS / "sprites"
for folder in (BEFORE, SRC, POSTERS, SCREENS, SPRITES):
    folder.mkdir(parents=True, exist_ok=True)


def use(folder):
    n.TMP = folder
    k30.TMP = folder


GAMES = []          # (number, id, name)
FIRST = [(g[0], g[1]) for g in f9.GAMES]
SECOND = [(g[0], g[1]) for g in n.GAMES]
for i, (gid, name) in enumerate(FIRST + SECOND + [(g[0], g[1]) for g in k30.GAMES + k.GAMES + g6.GAMES]):
    GAMES.append((i + 1, gid, "Fruit Merge" if gid == "95_WATERMELON" else name))
assert len(GAMES) == 60

# ---- posters ------------------------------------------------------------------------------------
REUSE = "reuse" in sys.argv[2:]        # keep the posters and game screens already rendered
use(SRC)
reworked = {g: None for g in ("108_FILL2", "116_BLOCKBLAST", "115_NUMBERDROP", "83_2248", "92_FLOW", "117_REVERSI", "74_WORDLE", "44_CONNECT4",
                             "64_TAPMATCH", "73_2048", "125_AMAZE", "132_SLOPE", "118_RINGSORT")} if REUSE else r.posters()
new_posters, poster_built = {}, {}
makes = {g[0]: g[3] for g in k.GAMES + g6.GAMES}
for num, gid, name in GAMES:
    if REUSE:
        new_posters[gid] = Image.open(POSTERS / (gid + ".png")).convert("RGBA")
        poster_built[gid] = True               # every proposed poster is now in the app
        continue
    if gid in reworked:
        im, built = reworked[gid], False
    elif num <= 30:
        im, built = Image.open(f9.HERE.parent.parent / (f9.POSTERS + gid + ".png")).convert("RGBA"), True
    else:
        k.OLD = False
        im, built = g6.poster(gid, makes[gid]), False
    im.resize((624, 800), Image.LANCZOS).save(POSTERS / (gid + ".png"))
    new_posters[gid], poster_built[gid] = im, built
    print("poster", num, name, flush=True)
assert set(reworked) <= {g[1] for g in GAMES}, set(reworked) - {g[1] for g in GAMES}

# ---- inside screens -----------------------------------------------------------------------------
if not REUSE:
    subprocess.run([sys.executable, "export_built.py", str(BEFORE), str(SRC)], check=True, cwd=f9.HERE)
screen_built = {gid: True if num <= 30 else "part" for num, gid, _ in GAMES}
draws = {g[0]: g[4] for g in k30.GAMES + k.GAMES + g6.GAMES}
for num, gid, name in ([] if REUSE else GAMES[20:]):
    for old in (True, False):
        k30.OLD = k.OLD = old
        use(BEFORE if old else SRC)
        draws[gid]().save("screen-%02d" % num, .5)
    print("screen", num, name, flush=True)
use(SRC)
numbers = {gid: num for num, gid, _ in GAMES}
for gid, draw in r.SCREENS.items():
    screen_built[gid] = True if numbers[gid] <= 30 else "part"
    if not REUSE:
        k.OLD = False
        draw().save("screen-%02d" % numbers[gid], .5)
for num, gid, _ in ([] if REUSE else GAMES):
    shutil.copy(SRC / ("screen-%02d.png" % num), SCREENS / ("%02d-%s.png" % (num, gid)))

# ---- shared screens -----------------------------------------------------------------------------
HOME = ["118_RINGSORT", "154_QUEENS", "141_ARROWS", "125_AMAZE"]
names = {gid: name for _, gid, name in GAMES}
SHARED = [
    ("home", "Home", "The game list: same two-column grid and order, new colours and posters.", "built",
     lambda old: s.home([(f9.original_poster(g) if old else new_posters[g], names[g]) for g in HOME])),
    ("setup", "Before a game", "Difficulty choice and Play button, shown for Nuts and Bolts.", "built",
     lambda old: s.setup(f9.original_poster("118_RINGSORT") if old else new_posters["118_RINGSORT"])),
    ("complete", "Level complete", "The praise word over the finished board.", "built", lambda old: s.complete()),
    ("failed", "Level failed", "The extra-life offer, with the same two buttons.", "built", lambda old: s.failed()),
    ("confirm", "Are you sure?", "Restart confirmation. Colours only.", "built", lambda old: s.confirm()),
]
shared_images = {}
for key, title, caption, state, draw in SHARED:
    for old in (True, False):
        k.OLD = old
        use(BEFORE if old else SRC)
        shared_images[key, old] = draw(old).save("shared-" + key, .5)
    shared_images[key, False].save(SCREENS / ("shared-%s.png" % key))

# Settings: the approved richer design (settings_rich.py), shown before / light / dark.
k.OLD = True
use(BEFORE)
settings_images = [s.settings().save("settings-before", 1)]
use(SRC)
for mode in ("light", "dark"):
    settings_images.append(settings_rich.draw(mode).save("shared-settings-" + mode, 1))
    settings_images[-1].save(SCREENS / ("shared-settings-%s.png" % mode))
for stale in (SCREENS / "shared-settings.png", SRC / "shared-settings.svg"):
    stale.unlink(missing_ok=True)

# ---- picture files the build will ship ------------------------------------------------------------
use(SRC)
for name, canvas in r.scenery().items():
    canvas.save("sprite-" + name, 1).save(SPRITES / (name + ".png"))
for png in SRC.glob("*.png"):
    png.unlink()

# ---- PDF ------------------------------------------------------------------------------------------
W, H = 1754, 1240
INK, MUTED, ACCENT = "#221535", "#5C4C75", "#6B2FB3"


def font(size, bold=False):
    return ImageFont.truetype("arialbd.ttf" if bold else "arial.ttf", size)


def page(title, note=""):
    im = Image.new("RGB", (W, H), "#FFFFFF")
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, W, 12), fill=ACCENT)
    d.text((48, 34), title, font=font(40, True), fill=INK)
    if note:
        d.text((W - 48, 48), note, font=font(24), fill=MUTED, anchor="ra")
    return im, d


def put(im, art, x, y, w, h):
    art = art.convert("RGBA").resize((w, h), Image.LANCZOS)
    im.paste(art, (x, y), art)


def tag(d, x, y, built):
    text, fill = {True: ("Already built", "#2E8450"), False: ("Proposed", "#A86200"), "part": ("Built in part", "#1C5FA8")}[built]
    d.text((x, y), text, font=font(20, True), fill=fill, anchor="ra")


def pair(im, d, x, y, title, before, after, w, h, built):
    gap = 6 if h > 400 and w < 200 else 10
    d.text((x, y), title, font=font(24, True), fill=INK)
    tag(d, x + 2 * w + gap, y + 34, built)
    d.text((x, y + 34), "Before", font=font(20), fill=MUTED)
    d.text((x + w + gap, y + 34), "After", font=font(20, True), fill=ACCENT)
    put(im, before, x, y + 64, w, h)
    put(im, after, x + w + gap, y + 64, w, h)


pages = []
cover, d = page("")
d.text((96, 120), "Pocket Arcade", font=font(92, True), fill=ACCENT)
d.text((96, 236), "New look: before and after", font=font(50), fill=INK)
text = [
    "All 60 games (menu poster and in-game screen) and the shared screens.",
    "The aim is one consistent, richer style. Game rules, piece counts and controls stay the same.",
    "The Settings page also proposes some new options, tagged NEW.",
    "These pictures are design drawings, not screenshots of the app.",
    "\"Already built\" means the change is in the app's code but has not yet been built and tested on a phone.",
    "\"Built in part\" means colours and main pictures are in the code, but not every detail of the drawing.",
]
for i, line in enumerate(text):
    d.text((96, 360 + i * 52), line, font=font(30), fill=INK)
for i, gid in enumerate(("73_2048", "64_TAPMATCH", "66_CHESS2", "95_WATERMELON", "132_SLOPE", "136_SNAKES")):
    put(cover, new_posters[gid], 96 + i * 264, 760, 240, 308)
pages.append(cover)

for start, title in ((0, "Shared screens (1 of 2)"), (2, "Shared screens (2 of 2)")):
    im, d = page(title)
    for i, (key, name, caption, state, _) in enumerate(SHARED[start:start + (2 if start == 0 else 3)]):
        x = 48 + i * 568
        pair(im, d, x, 150, name, shared_images[key, True], shared_images[key, False], 256, 573, state == "built")
        words, line, y = caption.split(), "", 810
        for word in words + [None]:
            if word is None or d.textlength(line + " " + word, font=font(24)) > 522:
                d.text((x, y), line.strip(), font=font(24), fill=INK)
                y += 34
                line = word or ""
            else:
                line += " " + word
    pages.append(im)

im, d = page("Settings")
x = 150
for label, art in zip(("Before", "After: light", "After: dark"), settings_images):
    w = round(art.width * 960 / art.height)
    d.text((x, 108), label, font=font(24, True), fill=MUTED if label == "Before" else ACCENT)
    if label != "Before":
        tag(d, x + w, 110, "part")
    put(im, art, x, 144, w, 960)
    x += w + 90
for i, line in enumerate(("Items tagged NEW are new features: they need development and are NOT in the app. The screen scrolls on a phone.",
                          "(A sound on/off switch already exists today under Additional settings; here it moves to this page.)")):
    d.text((W / 2, 1136 + i * 38), line, font=font(26, i == 0), fill=INK, anchor="ma")
pages.append(im)

for start in range(0, 60, 12):
    chunk = GAMES[start:start + 12]
    im, d = page("Menu posters: games %d to %d" % (chunk[0][0], chunk[-1][0]))
    for i, (num, gid, name) in enumerate(chunk):
        x, y = 48 + (i % 4) * 424, 112 + (i // 4) * 372
        pair(im, d, x, y, "%d. %s" % (num, name), f9.original_poster(gid), new_posters[gid], 196, 251, poster_built[gid])
    pages.append(im)

for start in range(0, 60, 8):
    chunk = GAMES[start:start + 8]
    im, d = page("In-game screens: games %d to %d" % (chunk[0][0], chunk[-1][0]), "Example positions and scores")
    for i, (num, gid, name) in enumerate(chunk):
        x, y = 48 + (i % 4) * 424, 112 + (i // 4) * 560
        before = Image.open(BEFORE / ("screen-%02d.png" % num))
        after = Image.open(SCREENS / ("%02d-%s.png" % (num, gid)))
        pair(im, d, x, y, "%d. %s" % (num, name), before, after, 194, 434, screen_built[gid])
    pages.append(im)

out = RESKIN / "Pocket-Arcade-UI-proposal.pdf"
pages[0].save(out, save_all=True, append_images=pages[1:], resolution=150, quality=90)
check = SCRATCH / "pages"
check.mkdir(exist_ok=True)
for i, im in enumerate(pages):
    im.save(check / ("page-%02d.png" % (i + 1)))
print("pages", len(pages), out.stat().st_size)
print("proposed posters among 1-30:", [num for num, gid, _ in GAMES[:30] if not poster_built[gid]])
print("proposed screens among 1-30:", [num for num, gid, _ in GAMES[:30] if not screen_built[gid]])
