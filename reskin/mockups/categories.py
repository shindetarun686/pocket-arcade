"""Design drawing only: Spotlight categories screen, one category opened, and the dark home."""
import re
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from PIL import Image, ImageDraw, ImageFont

from home_variants import CAT_COL, CATS, icon, line, poster, spotlight, status, toggle_sort
from next10 import Canvas

GAMES = {
    "Puzzle": "60_SLIDINGPUZZLE 99_WATERSORT 118_RINGSORT 141_ARROWS 125_AMAZE 92_FLOW 108_FILL 108_FILL2 110_UNBLOCKME 62_BLOCKPUZZLE 116_BLOCKBLAST 64_TAPMATCH",
    "Logic": "154_QUEENS 158_SHIKAKU 80_MINESWEEPER 49_MEMORY 78_SIMON 145_GUESS_THE_PERSON",
    "Numbers": "111_NUMBERSUMS 152_MATCHINGNUMBERS 59_SUDOKU 73_2048 115_NUMBERDROP 83_2248",
    "Word": "74_WORDLE 76_HANGMAN 75_WORDFINDER",
    "Cards": "58_SOLITAIRE 93_FREECELL 109_SPIDERSOLITAIRE 109_SPIDERETTE 102_CARDPARTY 98_HEARTS 134_SPADES",
    "Board": "4_TRIS 44_CONNECT4 117_REVERSI 57_DOTSBOXES 67_MANCALA 107_DOMINO 87_BACKGAMMON 70_LUDO 71_YAZY 66_CHESS2 81_CHESSPUZZLE 23_DAMA 84_BATTLESHIP",
    "Arcade": "79_SNAKE2 132_SLOPE 139_TOWER 1_PINGPONG 105_DARTS 3_POOL 82_SOCCERSTARS 112_ARCHERY2 95_WATERMELON 72_FLAPPYDUNK 121_SANDFALL 128_ANIMALTOWER 136_SNAKES",
}
GAMES = {k: v.split() for k, v in GAMES.items()}


def nav(c, active, bg="#FFFFFF"):
    c.rect(0, 1492, 720, 120, bg)
    for i, (k, t) in enumerate((("home", "Home"), ("cats", "Categories"), ("star", "Favourites"), ("gear", "Settings"))):
        col = "#6B2FB3" if i == active else "#9A8CB5"
        icon(c, k, 124 + i * 157, 1526, col)
        c.text(t, 124 + i * 157, 1568, 21, col, "sans")


def page(title, back=False):
    c = Canvas(720, 1612)
    c.rect(0, 0, 720, 1612, c.grad("#F6F1FF", "#E8DEFA"))
    c.rect(0, 0, 720, 190, c.grad("#4A2380", "#2E1A4F"))
    status(c)
    x = 36
    if back:
        c.octagon(70, 116, 76, "#FFFFFF", lip=6)
        line(c, "M80 98l-20 18l20 18", "#6B2FB3", 8)
        x = 132
    c.text(title, x, 116, 46, "#FFFFFF", "slab", "start")
    c.octagon(646, 116, 76, "#FFFFFF", lip=6)
    icon(c, "search", 646, 116, "#6B2FB3")
    return c


def categories():
    c = page("Categories")
    for i, name in enumerate(CATS[1:]):
        col, ids = CAT_COL[i + 1], GAMES[name]
        x, y = 32 + (i % 2) * 336, 222 + (i // 2) * 312
        c.plate(x, y, 320, 286, col, c=34, lip=10)
        for k, (dx, dy) in enumerate(((26, 40), (190, 40), (103, 22))):
            poster(c, ids[(k + 1) % len(ids)], x + dx, y + dy, 104 if k < 2 else 114, 124 if k < 2 else 150, 20)
        c.text(name, x + 28, y + 216, 38, "#FFFFFF", "slab", "start")
        c.text("%d games" % len(ids), x + 28, y + 256, 23, "#FFFFFF", "sans", "start")
    x, y = 368, 1158
    c.plate(x, y, 320, 286, CAT_COL[0], c=34, lip=10)
    c.text("60", x + 160, y + 110, 96, "#FFC23D", "slab")
    c.text("All games", x + 160, y + 216, 38, "#FFFFFF", "slab")
    nav(c, 1)
    return c


def opened():
    c = page("Board", back=True)
    c.text("13 games", 36, 238, 32, "#221535", "slab", "start")
    toggle_sort(c, 238, "#5C4C75", "#FFFFFF")
    for i, gid in enumerate(GAMES["Board"][:12]):
        poster(c, gid, 32 + (i % 3) * 224, 292 + (i // 3) * 296, 208, 268)
    nav(c, 1)
    return c


def dark_home():
    c = spotlight()
    swap = {"#F6F1FF": "#150E22", "#E8DEFA": "#150E22", "#221535": "#F3EEFC", "#5C4C75": "#BCAED6", "#E4DBF6": "#463663"}
    fix = lambda s: re.sub("|".join(swap), lambda m: swap[m[0]], s)
    c.defs = [fix(s) for s in c.defs]
    # white card backgrounds become dark surfaces; white text and icons stay white
    c.body = [fix(re.sub(r'^(<rect (?:[^>]*?)(?:width="(?:656|720|12[08]|159|166|176|193|2\d\d)(?:\.0)?")[^>]*?fill=)"#FFFFFF"', r'\1"#251A3A"', s)) for s in c.body]
    return c


def main():
    items = (("Categories", categories()), ("Inside a category", opened()), ("Home - dark mode", dark_home()))
    w, h, gap = 600, 1343, 36
    sheet = Image.new("RGB", (3 * w + 4 * gap, h + 100), "#222222")
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 30)
    for i, (t, c) in enumerate(items):
        x = gap + i * (w + gap)
        d.text((x, 26), t, fill="#FFCE5C", font=font)
        sheet.paste(c.save("cat-%d" % i, 1).resize((w, h)).convert("RGB"), (x, 76))
    sheet.save(HERE / "categories.png")
    assert sum(map(len, GAMES.values())) == 60 and len(set(sum(GAMES.values(), []))) == 60


if __name__ == "__main__":
    main()
