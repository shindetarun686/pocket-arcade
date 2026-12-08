"""Writes the pencil badge the profile uses (Home_pencil)."""
import sys
from pathlib import Path

sys.dont_write_bytecode = True
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE))

from next10 import Canvas
from player_profile import pencil

c = Canvas(96, 96)
pencil(c, 48, 48, 48)
c.save("Home_pencil", 1).save(HERE.parent.parent / "Assets/Resources/ReferenceUI/Home_pencil.png")
