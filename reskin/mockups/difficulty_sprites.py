"""Writes the five mascot images the app loads, from the same drawing code as the approved sheet."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from difficulty import face
from next10 import Canvas

for tier, name in enumerate(("Easy", "Medium", "Hard", "ExtraHard", "UltraHard")):
    c = Canvas(480, 480)
    face(c, tier, 240, 240)
    c.save("Difficulty" + name, 1).save(HERE.parent.parent / "Assets/Resources/ReferenceUI" / ("Difficulty%s.png" % name))
