"""Writes the home screen icons the app loads, from the same drawing code as the approved sheets."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from home_variants import icon, line
from next10 import Canvas

OUT = HERE.parent.parent / "Assets/Resources/ReferenceUI"
for kind in ("home", "cats", "star", "gear", "search", "grid", "list", "play", "down"):
    c = Canvas(64, 64)
    if kind == "play":
        c.poly([(21, 14), (21, 50), (52, 32)], "#FFFFFF")
    elif kind == "down":
        line(c, "M23 28l9 9l9 -9", "#FFFFFF", 5)
    else:
        icon(c, kind, 32, 32, "#FFFFFF")
    c.save("Home_" + kind, 2).save(OUT / ("Home_%s.png" % kind))
