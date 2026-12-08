"""The 30 Guess the Person portraits (newart.face) into design-assets and Assets/Resources/Reskin/People.
Run from this folder:  python ship_people.py <scratch folder>"""
import shutil
import sys
from pathlib import Path

import newart
import next10 as n
import ship

n.TMP = Path(sys.argv[1])
n.TMP.mkdir(parents=True, exist_ok=True)
out = ship.folder("People")
design = ship.ROOT / "reskin/design-assets/sprites/people"
for i, person in enumerate(newart.PEOPLE):
    name = "%02d-%s" % (i, person[0])
    c = n.Canvas(400, 400)
    newart.face(c, i, 0, 0, 400)
    c.save(name, 1).save(design / (name + ".png"))
    target = out / ("%02d.png" % i)
    shutil.copy(design / (name + ".png"), target)
    ship.meta(target)
print("ok")
