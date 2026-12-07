"""Mock-ups only (not used by the app): Nuts and Bolts poster and game screen, Grape theme."""
import base64, io, subprocess, sys
from pathlib import Path
from PIL import Image, ImageDraw

HERE = Path(__file__).parent
ROOT = HERE.parent.parent
INK = "C:/Program Files/Inkscape/bin/inkscape.exe"
COL = {  # light, mid, dark
    "pink": ("#FF9DBB", "#F0467C", "#8E1B45"), "gold": ("#FFE08A", "#FFB81F", "#9A6200"),
    "mint": ("#8DF0BE", "#27C47C", "#0C6B43"), "sky": ("#9AD6FF", "#2F97F0", "#125089")}
DEFS = "".join(
    f'<linearGradient id="{n}L" x1="0" x2="1"><stop offset="0" stop-color="{d}"/><stop offset="1" stop-color="{m}"/></linearGradient>'
    f'<linearGradient id="{n}F" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="{l}"/><stop offset=".35" stop-color="{m}"/><stop offset="1" stop-color="{m}"/></linearGradient>'
    f'<linearGradient id="{n}T" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFFFFF"/><stop offset=".25" stop-color="{l}"/><stop offset="1" stop-color="{m}"/></linearGradient>'
    for n, (l, m, d) in COL.items()) + """
<linearGradient id="steel" x1="0" x2="1"><stop offset="0" stop-color="#5E5878"/><stop offset=".35" stop-color="#F4F2FF"/><stop offset=".6" stop-color="#B9B4D4"/><stop offset="1" stop-color="#4C4668"/></linearGradient>
<linearGradient id="base" x1="0" x2="0" y1="0" y2="1"><stop offset="0" stop-color="#A98BEB"/><stop offset="1" stop-color="#5B3B9E"/></linearGradient>
<radialGradient id="shadow"><stop offset="0" stop-color="#000" stop-opacity=".55"/><stop offset="1" stop-color="#000" stop-opacity="0"/></radialGradient>
<radialGradient id="glow"><stop offset="0" stop-color="#B98CFF" stop-opacity=".65"/><stop offset="1" stop-color="#B98CFF" stop-opacity="0"/></radialGradient>
<radialGradient id="bg" cx=".5" cy=".4" r=".8"><stop offset="0" stop-color="#4A2C80"/><stop offset="1" stop-color="#160B2C"/></radialGradient>"""

def P(pts, fill, edge, w):
    s = " ".join("%.1f,%.1f" % p for p in pts)
    return f'<polygon points="{s}" fill="{fill}" stroke="{edge}" stroke-width="{w:.1f}" stroke-linejoin="round"/>'

def nut(x, y, r, c, tilt=0):
    """x,y = centre of the top face; r = half width."""
    l, m, d = COL[c]
    k, h, w = r * .36, r * .46, r * .06
    a, b, e, f = (x - r, y), (x - r * .5, y + k), (x + r * .5, y + k), (x + r, y)
    down = lambda p: (p[0], p[1] + h)
    out = P([a, b, down(b), down(a)], f"url(#{c}L)", d, w)
    out += P([b, e, down(e), down(b)], f"url(#{c}F)", d, w)
    out += P([e, f, down(f), down(e)], d, d, w)
    out += P([a, (x - r * .5, y - k), (x + r * .5, y - k), f, e, b], f"url(#{c}T)", l, w)
    out += f'<ellipse cx="{x}" cy="{y}" rx="{r*.42}" ry="{k*.5}" fill="{d}"/><ellipse cx="{x}" cy="{y+k*.12}" rx="{r*.34}" ry="{k*.36}" fill="#2A1844"/>'
    return f'<g transform="rotate({tilt} {x} {y})">{out}</g>' if tilt else out

def rod(x, top, bottom, r):
    w = r * .5
    out = f'<rect x="{x-w/2}" y="{top}" width="{w}" height="{bottom-top}" fill="url(#steel)"/>'
    yy = top + r * .14
    while yy < bottom:
        out += f'<path d="M{x-w/2} {yy} Q{x} {yy+r*.14} {x+w/2} {yy-r*.04}" stroke="#554F74" stroke-width="{r*.045}" fill="none"/>'
        yy += r * .14
    return out + f'<ellipse cx="{x}" cy="{top}" rx="{w/2}" ry="{w*.17}" fill="#EDEBFA"/>'

def bolt(x, floor, r, nuts, height=4, selected=False):
    step = r * .48
    out = f'<ellipse cx="{x}" cy="{floor+r*.55}" rx="{r*1.7}" ry="{r*.55}" fill="url(#shadow)"/>'
    out += f'<ellipse cx="{x}" cy="{floor+r*.24}" rx="{r*1.18}" ry="{r*.42}" fill="#43297A"/><ellipse cx="{x}" cy="{floor+r*.06}" rx="{r*1.18}" ry="{r*.42}" fill="url(#base)"/>'
    top = floor - step * height - r * .35
    out += rod(x, top, floor, r)
    for i, c in enumerate(nuts):
        y = floor - step * (i + 1) + r * .04
        if selected and i == len(nuts) - 1:
            y = top - r * .85
            out += f'<ellipse cx="{x}" cy="{y+r*.2}" rx="{r*1.5}" ry="{r*.9}" fill="url(#glow)"/>' + nut(x, y, r, c)
        else:
            out += nut(x, y, r, c)
            if i == len(nuts) - 1 and top < y:
                out += rod(x, top, y, r)
    return out

def spark(x, y, s, c="#FFF2B8"):
    return f'<path d="M{x} {y-s} Q{x} {y} {x+s} {y} Q{x} {y} {x} {y+s} Q{x} {y} {x-s} {y} Q{x} {y} {x} {y-s}Z" fill="{c}"/>'

def render(body, w, h, name):
    svg = HERE / (name + ".svg")
    svg.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}"><defs>{DEFS}</defs>{body}</svg>', encoding="utf-8")
    png = HERE / (name + ".png")
    subprocess.run([INK, str(svg), "-w", str(w), "-h", str(h), "-o", str(png)], check=True, capture_output=True)
    return Image.open(png).convert("RGBA")

def chamfer(x, y, w, h, c, fill, extra=""):
    return f'<path d="M{x+c} {y}H{x+w-c}L{x+w} {y+c}V{y+h-c}L{x+w-c} {y+h}H{x+c}L{x} {y+h-c}V{y+c}Z" fill="{fill}" {extra}/>'

# poster, same size as the app's
ref = Image.open(ROOT / "Assets/Resources/ReferencePosters/118_RINGSORT.png")
W, H = ref.size
u = W / 300
body = chamfer(0, 0, 300, 385, 22, "url(#bg)")
body += '<ellipse cx="150" cy="230" rx="150" ry="130" fill="url(#glow)" opacity=".55"/>'
body += bolt(64, 322, 40, ["sky", "sky", "pink", "gold"])
body += bolt(150, 340, 44, ["mint", "gold", "pink"])
body += bolt(238, 322, 40, ["gold", "mint", "mint", "mint"])
body += '<path d="M70 150 Q100 66 150 98" stroke="#FFD45E" stroke-width="9" stroke-linecap="round" stroke-dasharray="2 17" fill="none"/>'
body += '<ellipse cx="158" cy="118" rx="76" ry="50" fill="url(#glow)"/>' + nut(158, 106, 42, "pink", 17)
body += spark(218, 76, 14) + spark(100, 64, 9) + spark(228, 136, 7) + spark(46, 108, 6)
poster = render(f'<g transform="scale({W/300} {H/385})">{body}</g>', W, H, "nuts-poster")

# game screen proposal
g = '<rect width="720" height="1280" fill="url(#bg)"/>'
def txt(x, y, s, t, fill="#FFFFFF", weight=800, family="Bitter"):
    return f'<text x="{x}" y="{y}" font-size="{s}" font-family="{family}, Georgia, serif" font-weight="{weight}" fill="{fill}" text-anchor="middle">{t}</text>'
def button(x, y, w, h, fill, lip):
    return chamfer(x, y + 9, w, h, 20, lip) + chamfer(x, y, w, h, 20, fill)
g += button(32, 54, 88, 88, "#6B2FB3", "#2C1456") + '<path d="M86 74 L62 98 L86 122" stroke="#fff" stroke-width="11" fill="none" stroke-linecap="round" stroke-linejoin="round"/>'
g += button(600, 54, 88, 88, "#6B2FB3", "#2C1456") + '<circle cx="644" cy="98" r="19" fill="none" stroke="#fff" stroke-width="11"/><circle cx="644" cy="98" r="29" fill="none" stroke="#fff" stroke-width="9" stroke-dasharray="9 13.8"/>'
g += button(218, 54, 284, 88, "#FFFFFF", "#8F78C0") + txt(360, 113, 40, "LEVEL 13", "#221535")
g += chamfer(28, 200, 664, 840, 40, "#FFFFFF", 'opacity=".07"') + chamfer(28, 200, 664, 840, 40, "none", 'stroke="#BE9BFF" stroke-opacity=".45" stroke-width="3"')
g += bolt(150, 570, 62, ["sky", "pink", "gold", "mint"])
g += bolt(360, 570, 62, ["gold", "mint", "sky", "pink"], selected=True)
g += bolt(570, 570, 62, ["pink", "gold", "mint", "sky"])
g += bolt(150, 940, 62, ["mint", "sky", "pink", "gold"])
g += bolt(360, 940, 62, [])
g += bolt(570, 940, 62, [])
for x, label, icon in ((70, "Undo", '<path d="M{a} 1118 h34 a22 22 0 0 1 0 44 h-30 M{a} 1118 l16 -16 M{a} 1118 l16 16" stroke="#fff" stroke-width="10" fill="none" stroke-linecap="round"/>'),
                       (295, "Hint", '<circle cx="360" cy="1124" r="22" fill="#FFCE5C"/><rect x="348" y="1150" width="24" height="16" rx="4" fill="#fff"/>'),
                       (520, "Restart", '<path d="M{b} 1118 a26 26 0 1 0 8 22" stroke="#fff" stroke-width="10" fill="none" stroke-linecap="round"/><path d="M{b} 1100 v20 h-20" stroke="#fff" stroke-width="9" fill="none" stroke-linecap="round" stroke-linejoin="round"/>')):
    g += button(x, 1085, 130, 112, "#6B2FB3", "#2C1456") + icon.format(a=x + 40, b=x + 85) + txt(x + 65, 1238, 28, label, "#D9CCF2", 700, "Sofia Sans")
screen = render(g, 720, 1280, "nuts-screen")

def old(rev):
    data = subprocess.run(["git", "-C", str(ROOT), "show", rev + ":Assets/Resources/ReferencePosters/118_RINGSORT.png"], capture_output=True).stdout
    return Image.open(io.BytesIO(data)).convert("RGBA")
tiles = [("THEIRS (original)", old("9be5890")), ("OURS BEFORE (flat)", old("HEAD")), ("NEW PROPOSAL", poster)]
sheet = Image.new("RGB", (3 * 420 + 40, 580), "#222222")
for i, (label, im) in enumerate(tiles):
    im = im.resize((400, round(400 * im.height / im.width)))
    sheet.paste(im, (20 + i * 420, 44), im)
    ImageDraw.Draw(sheet).text((20 + i * 420, 18), label, fill="white")
sheet.save(HERE / "nuts-compare.png")
print(poster.size, screen.size)
