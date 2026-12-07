"""Draws reskin/style-board.png and prints the contrast table used in style-guide.md."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).parent
DAY = dict(page="#E6EFEE", surface="#FFFFFF", ink="#10232C", muted="#48606A", primary="#0B6B5E",
           danger="#B33A22", reward="#F2B90C", info="#2447B8", on="#FFFFFF", shade="#10232C", shade2="#48606A")
NIGHT = dict(page="#0C1B22", surface="#172D37", ink="#EAF5F3", muted="#A8C1C6", primary="#63D6BA",
             danger="#FF9A80", reward="#F7C948", info="#A3B8FF", on="#0C1B22", shade="#04090C", shade2="#04090C")
PAIRS = [("ink", "page"), ("ink", "surface"), ("muted", "page"), ("muted", "surface"), ("on", "primary"),
         ("on", "danger"), ("ink@reward", "reward"), ("on", "info"), ("primary", "surface"), ("primary", "page"),
         ("danger", "surface"), ("danger", "page"), ("info", "surface"), ("info", "page")]


def lum(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    c = [v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c]
    return .2126 * c[0] + .7152 * c[1] + .0722 * c[2]


def ratio(a, b):
    hi, lo = sorted((lum(a), lum(b)), reverse=True)
    return (hi + .05) / (lo + .05)


def pair(t, fg, bg):
    # Text on the reward colour is always the dark day ink, in both modes.
    return (DAY["ink"] if fg == "ink@reward" else t[fg]), t[bg]


def font(size, display=True, weight=800):
    f = ImageFont.truetype(str(HERE / "fonts" / ("Bitter.ttf" if display else "SofiaSansSemiCondensed.ttf")), size)
    f.set_variation_by_axes([weight])
    return f


def chamfer(box, c):
    x0, y0, x1, y1 = box
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


def plate(d, box, fill, c=18, shadow=None, inset=None):
    if shadow:
        d.polygon(chamfer([box[0], box[1] + 10, box[2], box[3] + 10], c), fill=shadow)
    d.polygon(chamfer(box, c), fill=fill)
    if inset:
        k = [box[0] + 7, box[1] + 7, box[2] - 7, box[3] - 7]
        pts = chamfer(k, c - 4)
        d.line(pts + pts[:2], fill=inset, width=3, joint="curve")


def mid(d, xy, text, f, fill):
    d.text(xy, text, font=f, fill=fill, anchor="mm")


def icon(d, kind, x, y, s, col, hole="#FFFFFF"):
    w = max(5, s // 10)
    if kind == "hint":  # faceted lamp
        d.line(chamfer([x - s * .3, y - s * .45, x + s * .3, y + s * .15], s * .18) + [(x - s * .12, y - s * .45)], fill=col, width=w, joint="curve")
        for k in (.3, .46):
            d.line([(x - s * .16, y + s * k), (x + s * .16, y + s * k)], fill=col, width=w)
    elif kind == "undo":
        d.line([(x - s * .25, y - s * .2), (x + s * .2, y - s * .2), (x + s * .4, y), (x + s * .4, y + s * .15), (x + s * .2, y + s * .35), (x - s * .2, y + s * .35)], fill=col, width=w, joint="curve")
        d.polygon([(x - s * .48, y - s * .2), (x - s * .18, y - s * .45), (x - s * .18, y + s * .05)], fill=col)
    elif kind == "gear":
        for i in range(8):
            import math
            a = math.pi * i / 4
            d.line([(x, y), (x + math.cos(a) * s * .48, y + math.sin(a) * s * .48)], fill=col, width=w * 2)
        d.regular_polygon((x, y, s * .34), 8, rotation=22, fill=col)
        d.regular_polygon((x, y, s * .13), 8, rotation=22, fill=hole)
    elif kind == "star":
        import math
        d.polygon([(x + math.sin(i * math.pi / 5) * s * (.5 if i % 2 == 0 else .23), y - math.cos(i * math.pi / 5) * s * (.5 if i % 2 == 0 else .23)) for i in range(10)], fill=col)


def column(d, ox, t, name):
    d.rectangle([ox, 0, ox + 800, 1500], fill=t["page"])
    d.text((ox + 40, 30), "SIGNAL TILES / " + name, font=font(40), fill=t["ink"])
    for i, k in enumerate(("page", "surface", "ink", "muted", "primary", "danger", "reward", "info")):
        x, y = ox + 40 + (i % 4) * 182, 100 + (i // 4) * 120
        plate(d, [x, y, x + 166, y + 72], t[k], 12, inset=t["muted"])
        d.text((x, y + 78), "%s %s" % (k, t[k]), font=font(22, False, 600), fill=t["ink"])
    # HUD
    for i, (cap, val) in enumerate((("LEVEL", "13"), ("MOVES", "42"), ("TIME", "01:27"))):
        x = ox + 40 + i * 244
        plate(d, [x, 360, x + 230, 470], t["surface"], 16, shadow=t["shade2"])
        mid(d, (x + 115, 388), cap, font(24, False, 700), t["muted"])
        mid(d, (x + 115, 433), val, font(44), t["ink"])
    # panel
    plate(d, [ox + 40, 510, ox + 760, 880], t["surface"], 30, shadow=t["shade2"], inset=t["primary"])
    mid(d, (ox + 400, 575), "LEVEL COMPLETE", font(54), t["ink"])
    mid(d, (ox + 400, 640), "Neat work. Every row adds up.", font(32, False, 500), t["muted"])
    for i in range(3):
        icon(d, "star", ox + 310 + i * 90, 710, 72, t["reward"])
    plate(d, [ox + 80, 765, ox + 385, 850], t["primary"], 20, shadow=t["shade"], inset=t["on"])
    mid(d, (ox + 232, 807), "NEXT LEVEL", font(34), t["on"])
    plate(d, [ox + 415, 765, ox + 720, 850], t["danger"], 20, shadow=t["shade"])
    mid(d, (ox + 567, 807), "QUIT", font(34), t["on"])
    # icon buttons
    for i, (k, label) in enumerate((("hint", "Hint"), ("undo", "Undo"), ("gear", "Settings"))):
        x = ox + 90 + i * 150
        plate(d, [x, 925, x + 110, 1035], t["info"], 32, shadow=t["shade"])
        icon(d, k, x + 55, 980, 66, t["on"], t["info"])
        mid(d, (x + 55, 1068), label, font(28, False, 700), t["ink"])
    plate(d, [ox + 560, 950, ox + 750, 1010], t["reward"], 14)
    mid(d, (ox + 655, 980), "NEW", font(32), DAY["ink"])
    # board tiles
    for i, n in enumerate((2, 4, 8, 16, 32, 64)):
        x = ox + 40 + i * 122
        fill = [t["surface"], t["surface"], t["reward"], t["primary"], t["info"], t["danger"]][i]
        plate(d, [x, 1110, x + 106, 1216], fill, 20, shadow=t["shade2"])
        mid(d, (x + 53, 1163), str(n), font(44), t["ink"] if i < 2 else DAY["ink"] if i == 2 else t["on"])
    # launcher cards
    for i, (title, col) in enumerate((("CROSS SUMS", "primary"), ("SOLITAIRE", "info"), ("WATER SORT", "danger"))):
        x = ox + 40 + i * 244
        plate(d, [x, 1260, x + 230, 1450], t[col], 28, shadow=t["shade"], inset=t["on"])
        for j in range(9):
            cx, cy = x + 75 + (j % 3) * 40, 1292 + (j // 3) * 34
            plate(d, [cx - 16, cy - 13, cx + 16, cy + 13], t["on"] if (i + j) % 3 else t["reward"], 6)
        plate(d, [x + 14, 1390, x + 216, 1436], t["surface"], 10)
        mid(d, (x + 115, 1413), title, font(24), t["ink"])


if __name__ == "__main__":
    im = Image.new("RGB", (1600, 1500))
    d = ImageDraw.Draw(im)
    column(d, 0, DAY, "DAY")
    column(d, 800, NIGHT, "NIGHT")
    im.save(HERE / "style-board.png")
    print("| text on background | day | ratio | night | ratio |\n|---|---|---|---|---|")
    low = []
    for fg, bg in PAIRS:
        a, b = pair(DAY, fg, bg), pair(NIGHT, fg, bg)
        low += [ratio(*a), ratio(*b)]
        print("| %s on %s | %s / %s | %.2f | %s / %s | %.2f |" % (fg.split("@")[0], bg, *a, ratio(*a), *b, ratio(*b)))
    print("lowest", round(min(low), 2))
