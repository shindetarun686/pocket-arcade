"""Step 1 of the proposal PDF: drawings of the inside screens of games 1-20 (separate process, because
before_after_screens changes the drawing primitives). Arguments: folder for BEFORE, folder for AFTER."""
import sys
from pathlib import Path

import before_after_screens as b
import next10 as n

if __name__ == "__main__":
    before, after = Path(sys.argv[1]), Path(sys.argv[2])
    games = b.FIRST + [b.second(i) for i in range(10)]
    for i, (label, draw) in enumerate(games):
        b.GAME = label.split(". ", 1)[1]
        for old in (True, False):
            b.mode(old)
            if not old:
                b.after_code()
            n.TMP = before if old else after
            draw().save("screen-%02d" % (i + 1), .5)
        print(label, flush=True)
