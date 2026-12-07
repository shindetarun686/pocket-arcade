"""Draws colour variants of the style board: variants-day.png and variants-night.png."""
import sys
from pathlib import Path
from PIL import Image, ImageDraw
HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parent))
sys.dont_write_bytecode = True
import style_board as sb

def pal(page, surface, ink, muted, primary, danger, reward, info, on, shade, shade2):
    return dict(page=page, surface=surface, ink=ink, muted=muted, primary=primary, danger=danger,
                reward=reward, info=info, on=on, shade=shade, shade2=shade2)

VARIANTS = {
 "A SIGNAL": (sb.DAY, sb.NIGHT),
 "B GRAPE": (pal("#F1ECFA","#FFFFFF","#221535","#5C4C75","#6B2FB3","#B02A55","#FFC23D","#1F5FA8","#FFFFFF","#221535","#5C4C75"),
             pal("#150E22","#251A3A","#F3EEFC","#BCAED6","#BE9BFF","#FF93B4","#FFCE5C","#8FC4FF","#150E22","#07040C","#07040C")),
 "C FOREST": (pal("#EEF1E4","#FFFDF6","#1C2616","#4F5C45","#2F6B2A","#A8401C","#EDAA1F","#1D5C73","#FFFFFF","#1C2616","#4F5C45"),
              pal("#10180E","#1F2B1B","#EFF5E8","#B0C0A4","#8FD67F","#FF9E72","#F5C04A","#86CBE3","#10180E","#050803","#050803")),
 "D SUNSET": (pal("#FDF0E8","#FFFFFF","#33180F","#74503F","#B8430C","#A81B3C","#FFC93C","#4A3FA6","#FFFFFF","#33180F","#74503F"),
              pal("#1F0F0A","#341C13","#FDF0E9","#D3B3A4","#FF9B62","#FF8FA3","#FFD45E","#B3AAFF","#1F0F0A","#0C0402","#0C0402")),
}
real = sb.DAY.copy()
for i, mode in enumerate(("day", "night")):
    im = Image.new("RGB", (800 * len(VARIANTS), 1500))
    for n, (name, pals) in enumerate(VARIANTS.items()):
        col = Image.new("RGB", (800, 1500))
        d = ImageDraw.Draw(col)
        sb.column(d, 0, pals[i], mode.upper())
        d.rectangle([0, 0, 800, 90], fill=pals[i]["page"])
        d.text((40, 30), "%s / %s" % (name, mode.upper()), font=sb.font(40), fill=pals[i]["ink"])
        im.paste(col, (800 * n, 0))
    im.save(HERE / ("variants-%s.png" % mode))
for name, pals in VARIANTS.items():
    low = min(sb.ratio(*sb.pair(p, f, b)) for p in pals for f, b in sb.PAIRS)
    print(name, "lowest contrast %.2f" % low)
