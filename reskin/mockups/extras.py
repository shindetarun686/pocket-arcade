"""Design drawing only: card details, settings extras, reset dialog, statistics, achievements."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from PIL import Image, ImageDraw, ImageFont

from home_variants import CAT_COL, icon, line, mascot, poster, status
from next10 import Canvas

INK, MUTED, P = "#221535", "#5C4C75", "#6B2FB3"


def page(title, back=True, right=None):
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, c.grad("#F6F1FF", "#E8DEFA"))
    c.rect(0, 0, 720, 190, c.grad("#4A2380", "#2E1A4F"))
    status(c)
    if back:
        c.octagon(70, 116, 76, "#FFFFFF", lip=6)
        line(c, "M80 98l-20 18l20 18", P, 8)
    c.text(title, 132 if back else 36, 116, 44, "#FFFFFF", "slab", "start")
    if right:
        c.octagon(646, 116, 76, "#FFFFFF", lip=6)
        right(c, 646, 116)
    return c


def cup(c, x, y, col, s=1.0):
    c.path("M%d %dh%dv%dq0 %d %d %dq%d 0 %d %dz" % (x - 18 * s, y - 20 * s, 36 * s, 12 * s, 22 * s, -18 * s, 24 * s, -18 * s, -18 * s, -24 * s), col)
    c.rect(x - 4 * s, y + 2 * s, 8 * s, 14 * s, col)
    c.rect(x - 14 * s, y + 14 * s, 28 * s, 8 * s, col, 3)
    for d in (-1, 1):
        line(c, "M%d %dq%d %d %d %d" % (x + d * 18 * s, y - 15 * s, d * 14 * s, 2 * s, -d * 3 * s, 18 * s), col, max(3, int(5 * s)))


def cards():
    c = page("Pocket Arcade", back=False, right=lambda c, x, y: icon(c, "search", x, y, P))
    c.octagon(554, 116, 76, "#FFC23D", lip=6)
    cup(c, 554, 116, "#5A3600")
    c.text("All games (60)", 36, 238, 32, INK, "slab", "start")
    items = (("141_ARROWS", "Arrows", "Puzzle", 1, "Level 4"), ("59_SUDOKU", "Sudoku", "Numbers", 3, "Best 04:12"), ("158_SHIKAKU", "Shikaku", "Logic", 2, None),
             ("73_2048", "2048", "Numbers", 3, "Best 3,420"), ("58_SOLITAIRE", "Solitaire", "Cards", 5, None), ("99_WATERSORT", "Water Sort", "Puzzle", 1, "Level 12"),
             ("66_CHESS2", "Chess", "Board", 6, "3 wins"), ("132_SLOPE", "Ball Run", "Arcade", 7, "Best 860"), ("74_WORDLE", "Wordle", "Word", 4, "5 wins"))
    for i, (gid, name, cat, k, best) in enumerate(items):
        x, y = 32 + (i % 3) * 224, 282 + (i // 3) * 394
        c.rect(x, y + 8, 208, 370, "#00000022", 28)
        c.rect(x, y, 208, 370, "#FFFFFF", 28)
        poster(c, gid, x + 8, y + 8, 192, 248, 22)
        w = 30 + len(cat) * 13
        c.rect(x + 16, y + 222, w, 36, CAT_COL[k], 18)
        c.text(cat, x + 16 + w / 2, y + 240, 19, "#FFFFFF", "slab")
        c.text(name, x + 104, y + 292, 27, INK, "slab")
        if best:
            c.rect(x + 20, y + 318, 168, 38, "#F0EAFB", 19)
            cup(c, x + 46, y + 337, "#E8A600", .55)
            c.text(best, x + 116, y + 337, 21, MUTED, "sans")
        else:
            c.text("Not played yet", x + 104, y + 337, 20, "#9A8CB5", "sans")
            c.poly([(x + 138, y - 8), (x + 214, y - 8), (x + 214, y + 40), (x + 138, y + 40), (x + 156, y + 16)], "#F0467C")
            c.text("NEW", x + 184, y + 17, 22, "#FFFFFF", "slab")
    c.text("The trophy button opens Statistics and Badges", 360, 1560, 22, MUTED, "sans")
    return c


def settings():
    c = page("Settings")
    c.text("GAMEPLAY", 40, 236, 26, P, "slab", "start")
    c.rect(32, 262, 656, 300, "#FFFFFF", 36)
    c.text("Default difficulty", 60, 304, 32, INK, "slab", "start")
    c.text("Used for games you have not set yet", 60, 342, 22, MUTED, "sans", "start")
    for i, (n, t) in enumerate((("Easy", "Easy"), ("Medium", "Medium"), ("Hard", "Hard"), ("ExtraHard", "Extra"), ("UltraHard", "Ultra"))):
        x = 112 + i * 124
        if i == 1:
            c.rect(x - 60, 368, 120, 178, "#FFF1CC", 30)
        mascot(c, n, x, 440, 150)
        c.text(t, x, 522, 22, "#9A6200" if i == 1 else MUTED, "slab")
    c.text("REMINDER", 40, 612, 26, P, "slab", "start")
    c.rect(32, 638, 656, 250, "#FFFFFF", 36)
    mascot(c, "Easy", 104, 706, 150)
    c.text("Daily reminder", 170, 688, 32, INK, "slab", "start")
    c.text("\"Your grape misses you!\"", 170, 726, 22, MUTED, "sans", "start")
    c.rect(548, 674, 112, 60, P, 30)
    c.circle(630, 704, 24, "#FFFFFF")
    line(c, "M60 782h600", "#ECE6F7", 3)
    c.text("Remind me at", 60, 836, 28, INK, "sans", "start")
    for x, t, on in ((372, "09:00", False), (476, "18:00", True), (580, "21:00", False)):
        c.rect(x, 808, 92, 54, P if on else "#F0EAFB", 20)
        c.text(t, x + 46, 835, 23, "#FFFFFF" if on else MUTED, "slab")
    c.text("ABOUT", 40, 938, 26, P, "slab", "start")
    c.rect(32, 964, 656, 330, "#FFFFFF", 36)
    for i, (t, v) in enumerate((("Privacy policy", ">"), ("Terms of use", ">"), ("App version", "1.0"))):
        y = 1018 + i * 110
        c.octagon(84, y, 56, (CAT_COL[2], CAT_COL[4], CAT_COL[7])[i], lip=4)
        c.text(("P", "T", "V")[i], 84, y, 28, "#FFFFFF", "slab")
        c.text(t, 134, y, 30, INK, "slab", "start")
        c.text(v, 640, y, 30, MUTED, "slab", "end")
        if i < 2:
            line(c, "M60 %dh600" % (y + 55), "#ECE6F7", 3)
    c.plate(60, 1346, 600, 104, "#F0467C", c=30, lip=10)
    c.text("RESET PROGRESS", 360, 1398, 36, "#FFFFFF", "slab")
    c.text("The settings you already have stay above these", 360, 1550, 22, MUTED, "sans")
    return c


def reset():
    c = settings()
    c.rect(0, 0, 720, 1612, "#150E22C0")
    c.rect(60, 470, 600, 700, "#FFFFFF", 48)
    mascot(c, "Hard", 360, 520, 360)
    c.text("Start over?", 360, 718, 52, INK, "slab")
    for i, s in enumerate(("Levels, scores, statistics and badges", "will be erased. Favourites and", "settings stay.", "This cannot be undone.")):
        c.text(s, 360, 788 + i * 40, 26, MUTED, "sans")
    c.plate(110, 972, 500, 90, "#3FB46A", c=26, lip=9)
    c.text("KEEP MY PROGRESS", 360, 1017, 32, "#FFFFFF", "slab")
    c.text("Erase everything", 360, 1116, 28, "#C93B68", "slab")
    return c


def tabs(c, active):
    c.rect(32, 218, 656, 84, "#FFFFFF", 42)
    c.rect(40 + active * 322, 226, 318, 68, P, 34)
    for i, t in enumerate(("Statistics", "Badges")):
        c.text(t, 200 + i * 322, 260, 30, "#FFFFFF" if i == active else MUTED, "slab")


def stats():
    c = page("My Vineyard")
    tabs(c, 0)
    # streak hero
    c.plate(32, 330, 656, 260, "#8A4FD6", c=40, lip=12)
    c.text("PLAY STREAK", 68, 378, 25, "#FFD25A", "slab", "start")
    c.text("5", 68, 466, 112, "#FFFFFF", "slab", "start")
    c.text("days in a row", 156, 488, 28, "#EADFFF", "sans", "start")
    mascot(c, "Medium", 570, 452, 280)
    for i, d in enumerate("MTWTFSS"):
        x = 86 + i * 54
        c.circle(x, 548, 22, "#FFC23D" if i < 5 else "#FFFFFF33")
        c.text(d, x, 548, 20, "#3A1E00" if i < 5 else "#FFFFFF", "slab")
    for i, (v, t, col) in enumerate((("48", "games played", CAT_COL[1]), ("17", "of 60 tried", CAT_COL[2]), ("36", "levels cleared", CAT_COL[4]), ("9", "favourites", CAT_COL[3]))):
        x, y = 32 + (i % 2) * 336, 626 + (i // 2) * 160
        c.plate(x, y, 320, 138, col, c=30, lip=9)
        c.text(v, x + 160, y + 56, 62, "#FFFFFF", "slab")
        c.text(t, x + 160, y + 108, 23, "#FFFFFF", "sans")
    c.text("Most played", 36, 980, 32, INK, "slab", "start")
    for i, (gid, name, n, f) in enumerate((("118_RINGSORT", "Nuts and Bolts", 14, 1.0), ("73_2048", "2048", 9, .64), ("59_SUDOKU", "Sudoku", 6, .43))):
        y = 1018 + i * 118
        c.rect(32, y, 656, 104, "#FFFFFF", 30)
        poster(c, gid, 46, y + 10, 76, 84, 20)
        c.text(name, 140, y + 34, 29, INK, "slab", "start")
        c.rect(140, y + 66, 420, 18, "#E4DBF6", 9)
        c.rect(140, y + 66, 420 * f, 18, "#8A4FD6", 9)
        c.text("%d plays" % n, 664, y + 76, 21, MUTED, "sans", "end")
    c.text("Best scores", 36, 1404, 32, INK, "slab", "start")
    for i, (gid, v) in enumerate((("73_2048", "3,420"), ("132_SLOPE", "860"), ("139_TOWER", "27"))):
        x = 32 + i * 224
        c.rect(x, 1440, 208, 120, "#FFFFFF", 30)
        poster(c, gid, x + 12, 1452, 76, 96, 18)
        c.text(v, x + 146, 1500, 30, INK, "slab")
    return c


BADGES = (("First sip", "Play 1 game", 1), ("Explorer", "Try 10 games", 1), ("Globetrotter", "Try all 7 categories", 1),
          ("On a roll", "3 day streak", 1), ("Faithful", "7 day streak", 0), ("Climber", "Clear 25 levels", 1),
          ("Summit", "Clear 100 levels", 0), ("Collector", "5 favourites", 1), ("Brave", "Play on Hard", 1),
          ("Fearless", "Play on Ultra Hard", 0), ("Marathon", "Play 100 games", 0), ("Grape King", "Earn all others", 0))


def badges():
    c = page("My Vineyard")
    tabs(c, 1)
    c.text("7 of 12 grapes ripened", 360, 350, 34, INK, "slab")
    line(c, "M40 410Q220 372 360 408T680 400", "#4FA35A", 9)
    for i, (name, how, got) in enumerate(BADGES):
        x, y = 140 + (i % 3) * 220, 494 + (i // 3) * 268
        col = CAT_COL[i % 7 + 1] if i < 11 else "#8A3CF0"
        line(c, "M%d %dq-4 -22 14 -34" % (x, y - 72), "#6B4A1F", 9)
        c.circle(x, y + 8, 78, "#00000022")
        c.circle(x, y, 76, col if got else "#D5CCE6")
        c.circle(x - 28, y - 34, 13, "#FFFFFF77")
        if got:
            for s in (-1, 1):
                c.circle(x + s * 24, y - 6, 9, INK)
            line(c, "M%d %dq24 24 48 0" % (x - 24, y + 22), INK, 8)
        else:
            for s in (-1, 1):
                line(c, "M%d %dq12 12 24 0" % (x + s * 24 - 12, y - 8), "#8F82A8", 6)
            c.text("z", x + 56, y - 56, 34, "#8F82A8", "slab")
        if name == "Grape King":
            c.poly([(x - 42, y - 66), (x - 48, y - 114), (x - 20, y - 90), (x, y - 124), (x + 20, y - 90), (x + 48, y - 114), (x + 42, y - 66)], "#FFC23D" if got else "#BFB4D3")
        c.text(name, x, y + 112, 27, INK, "slab")
        c.text(how, x, y + 146, 20, MUTED, "sans")
    c.text("A sleeping grape wakes up when you earn its badge", 360, 1560, 22, MUTED, "sans")
    return c


def main():
    items = (("1 Game cards", cards), ("2 Settings extras", settings), ("3 Reset check", reset), ("4 Statistics", stats), ("5 Badges", badges))
    w, h, gap = 400, 896, 24
    sheet = Image.new("RGB", (5 * w + 6 * gap, h + 90), "#222222")
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 24)
    for i, (t, f) in enumerate(items):
        x = gap + i * (w + gap)
        d.text((x, 22), "PROPOSED - " + t, fill="#FFCE5C", font=font)
        sheet.paste(f().save("extra-%d" % i, 1).resize((w, h)).convert("RGB"), (x, 66))
    sheet.save(HERE / "extras.png")


if __name__ == "__main__":
    main()
