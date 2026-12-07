"""Writes the shared UI icons as SVG (reskin/svg) and renders them over the old PNGs at the same size."""
import json, math, subprocess, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RENDER = Path.home() / ".claude/skills/app-ui-reskin/scripts/render_svg.py"
W = 'fill="#FFFFFF"'


def poly(points, attrs=W):
    return '<polygon points="%s" %s/>' % (" ".join("%.2f,%.2f" % p for p in points), attrs)


def octagon(x0, y0, x1, y1, c):
    return [(x0 + c, y0), (x1 - c, y0), (x1, y0 + c), (x1, y1 - c), (x1 - c, y1), (x0 + c, y1), (x0, y1 - c), (x0, y0 + c)]


def ring(x0, y0, x1, y1, c, t, attrs=W):
    def path(p):
        return "M" + " L".join("%.2f %.2f" % q for q in p) + " Z"
    return '<path fill-rule="evenodd" d="%s %s" %s/>' % (path(octagon(x0, y0, x1, y1, c)),
                                                        path(octagon(x0 + t, y0 + t, x1 - t, y1 - t, c - t * .41)), attrs)


# Each icon is drawn in a 100 x 100 box, then stretched into the old visible box.
def star(cx, cy, r, inner):
    return [(cx + math.sin(i * math.pi / 5) * (r if i % 2 == 0 else inner), cy - math.cos(i * math.pi / 5) * (r if i % 2 == 0 else inner)) for i in range(10)]


stroke = 'fill="none" stroke="#FFFFFF" stroke-width="13" stroke-linejoin="miter" stroke-linecap="butt"'
ICONS = {
    "Home": poly([(50, 0), (100, 42), (87, 42), (87, 88), (75, 100), (62, 100), (62, 66), (38, 66), (38, 100), (25, 100), (13, 88), (13, 42), (0, 42)]),
    "HeartPower": poly([(25, 0), (40, 0), (50, 14), (60, 0), (75, 0), (100, 26), (100, 46), (50, 100), (0, 46), (0, 26)]),
    "NextStep": poly([(0, 40), (46, 40), (30, 14), (50, 0), (80, 50), (50, 100), (30, 86), (46, 60), (0, 60)]) + poly(octagon(84, 0, 100, 100, 6)),
    "StarCollect": poly([(50 + (x - 50) * 1.0514, y * 1.1056) for x, y in star(50, 50, 50, 25)]),
    "Settings": '<path fill-rule="evenodd" d="M38 0 H62 L66 16 L78 22 L92 14 L100 36 L88 44 V56 L100 64 L92 86 L78 78 L66 84 L62 100 H38 L34 84 L22 78 L8 86 L0 64 L12 56 V44 L0 36 L8 14 L22 22 L34 16 Z M42 32 H58 L68 42 V58 L58 68 H42 L32 58 V42 Z" fill="#FFFFFF"/>',
    "Hint": ring(18, 0, 82, 66, 19, 12) + poly(octagon(32, 71, 68, 83, 4)) + poly(octagon(36, 88, 64, 100, 4)),
    "Undo": '<path d="M22 30 H70 L93 53 V68 L70 91 H24" %s/>' % stroke + poly([(0, 30), (34, 0), (34, 60)]),
    "RestartIcon": '<path d="M24 34 L38 14 H70 L91 36 V68 L70 91 H34 L14 72" %s/>' % stroke + poly([(0, 14), (46, 44), (4, 62)]),
}


def badge(fill):
    return (poly(octagon(4, 8, 100, 100, 14), 'fill="#221535" fill-opacity="0.45"') + poly(octagon(0, 0, 96, 90, 14), 'fill="#FFFFFF"')
            + poly(octagon(4, 6, 92, 84, 11), 'fill="%s"' % fill))


ICONS["NewBadge"] = badge("#C93B68")
ICONS["PopularBadge"] = badge("#3A74C4")
ICONS["PowerButtonFrame"] = ring(0, 0, 100, 100, 29, 5, 'fill="#000000" fill-opacity="0.18"')

inventory = json.loads((ROOT / "reskin/inventory.json").read_text(encoding="utf-8"))
boxes = {a["path"]: a for a in inventory["assets"]}
for name, body in ICONS.items():
    path = "Assets/Resources/ReferenceUI/%s.png" % name
    w, h = boxes[path]["size"]
    x0, y0, x1, y1 = boxes[path]["visible_box"]
    svg = ROOT / "reskin/svg" / (name + ".svg")
    svg.write_text('<svg xmlns="http://www.w3.org/2000/svg" width="%d" height="%d" viewBox="0 0 %d %d">'
                   '<g transform="translate(%d %d) scale(%.4f %.4f)">%s</g></svg>\n'
                   % (w, h, w, h, x0, y0, (x1 - x0) / 100, (y1 - y0) / 100, body), encoding="utf-8")
    subprocess.run([sys.executable, str(RENDER), str(svg), str(ROOT / path), str(w), str(h)], check=True)
    print(name, w, h)
