"""Rebuilds the review sheets from the final proposal pictures (design-assets) and the BEFORE renders.
BEFORE posters come from the original project. Run after build_pdf.py with the same scratch folder."""
import sys
from pathlib import Path

from PIL import Image

import first9 as f9
import next10 as n
import next30 as k30
import next40 as k
import next60 as g6

A, BEFORE = f9.HERE.parent / "design-assets", Path(sys.argv[1]) / "before"
GAMES = [(g[0], g[1]) for g in list(f9.GAMES) + n.GAMES + k30.GAMES + k.GAMES + g6.GAMES]
NOTE = "Design drawings, not screenshots. BEFORE = original app."

for start in range(0, 60, 10):
    block = "%d-%d" % (start + 1, start + 10)
    posters, shots, new = [], [], []
    for i, (gid, name) in enumerate(GAMES[start:start + 10]):
        name = "Fruit Merge" if gid == "95_WATERMELON" else name
        after = Image.open(A / "posters" / (gid + ".png")).convert("RGBA")
        new.append(after)
        posters.append((name, f9.original_poster(gid), after))
        num = start + i + 1
        shots.append((name, Image.open(BEFORE / ("screen-%02d.png" % num)).convert("RGBA"), Image.open(A / "screens" / ("%02d-%s.png" % (num, gid))).convert("RGBA")))
    n.sheet(new, ["%d. %s" % (start + 1 + i, p[0]) for i, p in enumerate(posters)], 312, 400, "next-%s-posters.png" % block)
    k30.pairs(posters, 260, 333, "before-after-posters-%s.png" % block, NOTE, start + 1)
    k30.pairs(shots, 330, 739, "before-after-screens-%s.png" % block, NOTE, start + 1)
    print(block, flush=True)
