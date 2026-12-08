"""New artwork drawn for the proposal. Nothing here reads any picture from the app or the original.
Animals follow the app's own physics outlines (AnimalStackRefModels.cs) so they can be built without
changing how they stack; people follow the app's own 30 names and traits (GuessPersonRefModels.cs)."""
import math
import re

import first9 as f9
from first9 import light, dark

SCRIPTS = f9.HERE.parent.parent / "Assets/Scripts"
INK = "#2F1D52"


# ---- animals ------------------------------------------------------------------------------------
def rect(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def octo(cx, cy, w, h, c):
    x0, x1, y0, y1 = cx - w / 2, cx + w / 2, cy - h / 2, cy + h / 2
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


def load_animals():
    """Reads the outlines out of the C# source: {name: (parts, tones, eye)}, y up."""
    text = (SCRIPTS / "AnimalStackRefModels.cs").read_text(encoding="utf-8")
    block = text[text.index("Animals =\n") if "Animals =\n" in text else text.index("Animals ="):text.index("private static double[] Rect")]
    out = {}
    for kind, body in re.findall(r"(Custom|Quad)\((.*?)\)(?=,\s*\n\s*(?:Custom|Quad)\(|\s*\n\s*\};)", block, re.S):
        name = re.match(r'"(\w+)"', body).group(1)
        if kind == "Custom":
            head, rest = body.split("new[] {", 1)
            ex, ey = [float(v) for v in head.split(",")[2:4]]
            tones_text, parts_text = rest.split("}", 1)
            tones = [int(v) for v in tones_text.split(",")]
            parts = []
            for m in re.finditer(r"new double\[\] \{([^}]*)\}|Rect\(([^)]*)\)|Oct\(([^)]*)\)", parts_text):
                nums = [float(v) for v in next(g for g in m.groups() if g is not None).split(",")]
                if m.group(1) is not None:
                    parts.append(list(zip(nums[0::2], nums[1::2])))
                else:
                    parts.append(rect(*nums) if m.group(2) is not None else octo(*nums))
            out[name] = (parts, tones, (ex, ey))
        else:
            v = [x.strip() for x in body.split(",")][2:]
            bw, bh, leg, legw, hw, hh, neck, deg, tail = [float(x) for x in v[:9]]
            trunk, humps, ear, darklegs = v[9] == "true", int(v[10]), v[11] == "true", v[12] == "true"
            top = leg + bh
            parts = [octo(0, leg + bh / 2, bw, bh, min(bw, bh) * .3), rect(-bw / 2 + .03, 0, -bw / 2 + .03 + legw, leg + .08), rect(bw / 2 - .03 - legw, 0, bw / 2 - .03, leg + .08)]
            tones = [0, 2 if darklegs else 0, 2 if darklegs else 0]
            if neck > 0:
                a, bx, by, nw = math.radians(deg), bw / 2 - hh * .35, leg + bh * .75, max(.1, hh * .55)
                tx, ty, px, py = bx + math.cos(a) * neck, by + math.sin(a) * neck, -math.sin(a) * nw / 2, math.cos(a) * nw / 2
                parts.append([(bx + px, by + py), (bx - px, by - py), (tx - px * .8, ty - py * .8), (tx + px * .8, ty + py * .8)])
                tones.append(0)
                hx, hy = tx + hw * .25, ty + hh * .15
            else:
                hx, hy = bw / 2 + hw * .2, leg + bh * .72
            parts.append(octo(hx, hy, hw, hh, min(hw, hh) * .35))
            tones.append(0)
            if ear:
                ex, ey = hx - hw * .15, hy + hh / 2
                parts.append([(ex - .06, ey - .03), (ex + .06, ey - .03), (ex - .02, ey + .12)])
                tones.append(2 if darklegs else 0)
            if tail > 0:
                x0, y0, x1, y1 = -bw / 2 + .04, top - .08, -bw / 2 - tail * .8, top - .1 - tail * .55
                parts.append([(x0, y0), (x0, y0 - .09), (x1, y1 - .03), (x1 - .02, y1 + .04)])
                tones.append(2)
            if trunk:
                parts.append([(hx + hw * .22, hy - .05), (hx + hw * .46, hy - .05), (hx + hw * .5, hy - hh * 1.05), (hx + hw * .34, hy - hh * 1.05)])
                tones.append(0)
            for i in range(humps):
                cx = -bw * .22 + i * bw * .3
                parts.append([(cx - .17, top - .04), (cx + .17, top - .04), (cx + .09, top + .2), (cx - .09, top + .2)])
                tones.append(0)
            out[name] = (parts, tones, (hx + hw * .2, hy + hh * .12))
    assert len(out) == 15, sorted(out)
    return out


ANIMALS = load_animals()
# new colours: (body, belly, accent)
COATS = {"Seal": ("#8C7CF0", "#CFC6FF", "#6252C8"), "Turtle": ("#3FD08A", "#C8F7A8", "#1E8A6A"), "Koala": ("#A9B4E8", "#F4F0FF", "#6E78B8"),
         "Cow": ("#FFF1E4", "#FF9FC0", "#7A3A8A"), "Elephant": ("#7FC4F5", "#C4E6FF", "#4A86CC"), "Giraffe": ("#FFC23D", "#FFE49A", "#E0662E"),
         "Panda": ("#F7F4FF", "#FFFFFF", "#4A2C86"), "Orca": ("#43307E", "#FFFFFF", "#2C1E58"), "Wolf": ("#B58AE0", "#E4CCFF", "#7A52B0"),
         "Horse": ("#FF7A66", "#FFC0A8", "#B83A52"), "Camel": ("#FFAA55", "#FFD29A", "#D8702E"), "Dolphin": ("#2FC8F5", "#B8EEFF", "#1A82C0"),
         "Ounce": ("#FFE066", "#FFF4B8", "#D8942E"), "Ostrich": ("#F0508A", "#FFC4DA", "#9A2A66"), "Capybara": ("#C98A5A", "#EDBC8E", "#8A4A32")}


def animal(c, name, x, foot, unit):
    """Draws one animal standing with its lowest point at height `foot`, centred on x."""
    parts, tones, eye = ANIMALS[name]
    low = min(p[1] for part in parts for p in part)
    mid = (min(p[0] for part in parts for p in part) + max(p[0] for part in parts for p in part)) / 2
    at = lambda p: (x + (p[0] - mid) * unit, foot - (p[1] - low) * unit)
    for part in parts:                                   # one outline behind all parts
        c.poly([at(p) for p in part], INK, 'stroke="%s" stroke-width="%.1f" stroke-linejoin="round"' % (INK, unit * .1))
    for part, tone in zip(parts, tones):
        col = COATS[name][min(tone, 2)]
        c.poly([at(p) for p in part], c.grad(light(col, .22), dark(col, .1)))
    body = parts[0]
    bx, by = at((sum(p[0] for p in body) / len(body), sum(p[1] for p in body) / len(body)))
    c.add('<ellipse cx="%.1f" cy="%.1f" rx="%.1f" ry="%.1f" fill="%s"/>' % (bx, by + unit * .07, unit * .2, unit * .09, COATS[name][1]))
    if name in ("Cow", "Giraffe", "Panda", "Turtle"):
        for dx, dy in ((-.22, -.05), (.04, -.1), (.22, 0)):
            c.circle(bx + dx * unit, by + dy * unit, unit * .065, COATS[name][2])
    ex, ey = at(eye)
    c.circle(ex, ey, unit * .1, "#FFFFFF", 'stroke="%s" stroke-width="%.1f"' % (INK, unit * .02))
    c.circle(ex + unit * .018, ey + unit * .008, unit * .058, INK)
    c.circle(ex + unit * .035, ey - unit * .02, unit * .022, "#FFFFFF")
    c.circle(ex + unit * .03, ey + unit * .15, unit * .05, "#FF6F9C", 'opacity=".55"')


# ---- people -------------------------------------------------------------------------------------
def load_people():
    text = (SCRIPTS / "GuessPersonRefModels.cs").read_text(encoding="utf-8")
    rows = re.findall(r'new GuessPersonRefPerson\("(\w+)", ([^)]*)\)', text)
    assert len(rows) == 30
    return [(name,) + tuple(int(v) for v in values.split(",")) for name, values in rows]


PEOPLE = load_people()
SKIN = {1: "#FFD9C2", 0: "#D99A6C", 2: "#8A5138"}
EYES = ["#2F7BE8", "#2EA860", "#8A4A20", "#17101F"]
HAIR = {0: "#8A4B26", 1: "#241A33", 2: "#FFCF3F", 3: "#E8E6F4", 4: "#E8502E", -1: None}
TOPS = ["#F0508A", "#2FC8F5", "#3FD08A", "#9A63F0", "#FFAA30"]


def face(c, i, x, y, s):
    """Person i in a box of side s with its top left at (x, y)."""
    name, gender, skin, eyes, length, colour, extras, beard = PEOPLE[i]
    skin, hair, top = SKIN[skin], HAIR[colour], TOPS[i % 5]
    u = s / 100.0
    P = lambda d, fill, extra="": c.add('<path d="%s" fill="%s" transform="translate(%.2f %.2f) scale(%.4f)" %s/>' % (d, fill, x, y, u, extra))
    O = lambda cx, cy, r, fill, extra="": c.circle(x + cx * u, y + cy * u, r * u, fill, extra)
    if length == 2:                                       # long hair falls behind the head
        P("M20 44Q18 6 50 8Q82 6 80 44L86 90Q70 98 66 80L34 80Q30 98 14 90Z", dark(hair, .12))
    P("M16 100Q18 74 50 74Q82 74 84 100Z", top)
    P("M40 62H60V78Q50 88 40 78Z", dark(skin, .14))
    for cx in (22, 78):
        O(cx, 46, 8, skin)
    P("M24 40Q24 14 50 14Q76 14 76 40V50Q76 76 50 76Q24 76 24 50Z", skin)
    if length == 1:
        P("M23 42Q18 10 52 10Q82 10 77 42Q70 24 58 22Q44 34 23 42Z", hair)
    elif length == 2:
        P("M23 46Q18 10 50 10Q82 10 77 46Q68 20 50 20Q34 22 23 46Z", hair)
    else:
        P("M36 20Q46 15 56 18", "none", 'stroke="#FFFFFF" stroke-width="5" stroke-linecap="round" opacity=".55"')
    for cx in (39, 61):
        O(cx, 45, 7.4, "#FFFFFF")
        O(cx, 46, 5, EYES[eyes])
        O(cx + 1.6, 44, 1.7, "#FFFFFF")
        P("M%d 34q7-4 14 0" % (cx - 7), "none", 'stroke="%s" stroke-width="%s" stroke-linecap="round"' % (dark(hair, .3) if hair else "#5A3A30", 2.4 if gender == 1 else 4.2))
        if gender == 1:                                   # lashes: the women/men question must be visible
            side = -1 if cx < 50 else 1
            P("M%d 42l%d-4M%d 46l%d-1" % (cx + side * 6, side * 6, cx + side * 7, side * 6), "none", 'stroke="#2F1D52" stroke-width="2.6" stroke-linecap="round"')
    for cx in (31, 69):
        O(cx, 56, 4.5, "#FF6F8A", 'opacity=".45"')
    if beard == 2:
        P("M24 50Q28 62 40 60Q50 54 60 60Q72 62 76 50Q80 90 50 90Q20 90 24 50Z", dark(hair, .1) if hair else "#4A2E26")
    lips = "#E8336E" if gender == 1 else "#7A1E3C"
    P("M42 62Q50 70 58 62Z", lips, 'stroke="%s" stroke-width="%s" stroke-linejoin="round"' % (lips, 4 if gender == 1 else 2))
    if beard == 1:
        P("M50 56Q40 52 33 62Q43 65 50 60Q57 65 67 62Q60 52 50 56Z", dark(hair, .15) if hair else "#4A2E26")
    if extras & 1:
        for cx in (39, 61):
            P("M%d 36h20v15q0 4-4 4h-12q-4 0-4-4Z" % (cx - 10), "none", 'stroke="#5B2A9E" stroke-width="3.4" stroke-linejoin="round"')
        P("M49 43h2", "none", 'stroke="#5B2A9E" stroke-width="3.4"')
    if extras & 2:                                        # knitted hat with a bobble
        P("M22 21Q24 1 50 1Q76 1 78 21Z", top if top != "#FFAA30" else "#9A63F0")
        P("M19 18h62v9H19Z", "#FFC23D")
        O(50, 5, 6, "#FFFFFF", 'stroke="#5B2A9E" stroke-width="%.1f"' % (1.6 * u))
    if extras & 4:
        for cx in (22, 78):
            O(cx, 57, 4.4, "#FFC23D", 'stroke="#A86200" stroke-width="%.1f"' % u)
        P("M38 80Q50 94 62 80", "none", 'stroke="#FFC23D" stroke-width="3"')
        O(50, 88, 4, "#FFC23D")


# ---- small pictures -----------------------------------------------------------------------------
def fruit_icon(c, kind, x, y, s):
    u = s / 100.0
    P = lambda d, fill, extra="": c.add('<path d="%s" fill="%s" transform="translate(%.2f %.2f) scale(%.4f)" %s/>' % (d, fill, x, y, u, extra))
    O = lambda cx, cy, r, fill, extra="": c.circle(x + cx * u, y + cy * u, r * u, fill, extra)
    if kind == "melon":
        P("M6 38H94Q90 90 50 92Q10 90 6 38Z", "#1E9A5A")
        P("M14 38H86Q82 80 50 82Q18 80 14 38Z", "#E4FFD0")
        P("M19 38H81Q76 73 50 74Q24 73 19 38Z", "#FF3C6E")
        for cx, cy in ((34, 48), (50, 54), (66, 48), (42, 63), (58, 63)):
            O(cx, cy, 3.4, "#2F1D52")
    elif kind == "berry":
        for cx, cy, r in ((34, 60, 25), (68, 62, 22), (54, 34, 23)):
            O(cx, cy, r, c.grad("#7AA8FF", "#2E48C0"))
            O(cx - r * .35, cy - r * .4, r * .22, "#FFFFFF", 'opacity=".7"')
            O(cx + r * .1, cy - r * .1, r * .16, "#1C2468")
        P("M66 22Q80 2 96 12Q90 30 66 22Z", "#3FD08A")
    else:                                                 # strawberry
        P("M50 94Q8 66 14 38Q22 18 50 28Q78 18 86 38Q92 66 50 94Z", c.grad("#FF6A8A", "#D8104E"))
        for cx, cy in ((32, 46), (52, 44), (70, 46), (40, 62), (62, 62), (50, 77)):
            O(cx, cy, 3, "#FFE27A")
        P("M50 30L26 22L42 20L50 6L58 20L74 22Z", "#2FB060")


def picture(c, x, y, s):
    """A new sliding-puzzle picture: a rocket over a ringed planet."""
    u = s / 300.0
    P = lambda d, fill, extra="": c.add('<path d="%s" fill="%s" transform="translate(%.2f %.2f) scale(%.4f)" %s/>' % (d, fill, x, y, u, extra))
    O = lambda cx, cy, r, fill, extra="": c.circle(x + cx * u, y + cy * u, r * u, fill, extra)
    P("M0 0H300V300H0Z", c.grad("#2A1668", "#E0568A"))
    for cx, cy, r in ((30, 36, 5), (92, 18, 3), (262, 40, 6), (150, 60, 3), (276, 150, 4), (24, 150, 3), (206, 24, 4)):
        O(cx, cy, r, "#FFF3C4")
    O(66, 232, 74, c.grad("#FFD66B", "#F07A30"))
    P("M-6 246Q66 292 150 218", "none", 'stroke="#BFF4FF" stroke-width="14" stroke-linecap="round"')
    O(246, 252, 40, c.grad("#5FE0B0", "#1E8A8A"))
    P("M118 214Q132 262 106 292Q96 252 84 262Q90 224 118 214Z", "#FFC23D")
    P("M112 206Q120 96 232 52Q236 168 146 240Z", c.grad("#FFFFFF", "#C8C0F0"))
    P("M232 52Q204 62 188 80Q204 104 230 104Q238 78 232 52Z", "#FF4F78")
    P("M116 170Q80 180 74 228Q100 214 122 214ZM178 218Q186 258 152 280Q156 250 142 238Z", "#FF4F78")
    O(176, 138, 25, "#2FC8F5", 'stroke="#43287A" stroke-width="%.1f"' % (8 * u))


def memory_icon(c, kind, x, y, s):
    u = s / 100.0
    P = lambda d, fill, extra="": c.add('<path d="%s" fill="%s" transform="translate(%.2f %.2f) scale(%.4f)" %s/>' % (d, fill, x, y, u, extra))
    c.rect(x, y, s, s, "#FFE49A" if kind == "moon" else "#C8F7D8", s * .16)
    if kind == "moon":
        P("M62 14A38 38 0 1 0 86 68A30 30 0 0 1 62 14Z", "#7B3FC0")
        P("M70 26l4 9 9 4-9 4-4 9-4-9-9-4 9-4Z", "#FF4F78")
    else:
        P("M18 82Q10 22 84 16Q90 84 18 82Z", "#1E9A5A")
        P("M18 82Q46 56 70 32", "none", 'stroke="#C8F7D8" stroke-width="7" stroke-linecap="round"')


def heart(c, x, y, s, fill):
    c.add('<path d="M50 90C-6 52 6 10 30 10C42 10 50 20 50 28C50 20 58 10 70 10C94 10 106 52 50 90Z" fill="%s" transform="translate(%.1f %.1f) scale(%.3f)"/>' % (fill, x, y, s / 100.0))
