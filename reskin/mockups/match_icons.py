"""Icons the drawings have that the app was missing: same paths as settings_rich.py and basics_b.py."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from home_variants import line
from next10 import Canvas

RES = HERE.parent.parent / "Assets/Resources"
LINE = 'fill="none" stroke="#FFFFFF" stroke-width="%s" stroke-linecap="round" stroke-linejoin="round"'
FILL = 'fill="#FFFFFF"'
ICONS = {
    "calendar": (("M6 11h36v31H6zM6 20h36M15 5v10M33 5v10", LINE % 4), ("M13 26h6v6h-6zM29 26h6v6h-6z", FILL)),
    "shield": (("M24 4l17 6v13q-2 15-17 21Q9 38 7 23V10z", LINE % 4), ("M24 12v24q9-5 10-13v-8z", FILL)),
    "doc": (("M10 5h28v38H10zM17 16h14M17 24h14M17 32h9", LINE % 4),),
    "reset": (("M12 14a17 17 0 1 1-4 15M12 4v12h12", LINE % 5),),
    "game": (("M12 13h24q10 0 10 16t-8 11q-5-1-7-7H17q-2 6-7 7t-8-11q0-16 10-16z", FILL),
             ("M9 23h10M14 18v10", 'fill="none" stroke="#7A2FE0" stroke-width="4" stroke-linecap="round"'),
             ("M31 20a3 3 0 1 0 6 0a3 3 0 1 0 -6 0M36 26a3 3 0 1 0 6 0a3 3 0 1 0 -6 0", 'fill="#7A2FE0"')),
}

for name, paths in ICONS.items():
    c = Canvas(48, 48)
    for d, style in paths:
        c.body.append('<path d="%s" %s/>' % (d, style))
    c.save("set_" + name, 2).save(RES / "Reskin/Settings" / (name + ".png"))

c = Canvas(68, 86)
for x, y in ((12, 38), (36, 74)):
    c.circle(x, y, 10, "#FFD25A")
    line(c, "M%d %dv-34l18 8" % (x + 9, y), "#FFD25A", 6)
c.save("VolumeNotes", 2).save(RES / "ReferenceUI/VolumeNotes.png")
