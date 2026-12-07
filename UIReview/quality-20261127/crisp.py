import sys, json
import numpy as np
from PIL import Image, ImageDraw, ImageFont
orig_path, ours_path, out_png = sys.argv[1], sys.argv[2], sys.argv[3]
boxes = json.loads(sys.argv[4])  # list of [label, [x0,y0,x1,y1] in original, [x0,y0,x1,y1] in ours]
def acutance(im):
    g = np.asarray(im.convert('L'), dtype=np.float32)
    gx = np.abs(np.diff(g, axis=1))[:-1, :]; gy = np.abs(np.diff(g, axis=0))[:, :-1]
    mag = np.hypot(gx, gy).ravel()
    rng = np.percentile(g, 97) - np.percentile(g, 3)
    top = np.sort(mag)[-max(10, mag.size // 50):]
    return float(top.mean() / max(1, rng))
O = Image.open(orig_path).convert('RGB'); U = Image.open(ours_path).convert('RGB')
z = 3; rows = []; results = []
for label, bo, bu in boxes:
    a = O.crop(tuple(bo)); b = U.crop(tuple(bu))
    results.append({'region': label, 'original_acutance': round(acutance(a), 3), 'ours_acutance': round(acutance(b), 3)})
    rows.append((label, a.resize((a.width * z, a.height * z), Image.NEAREST), b.resize((b.width * z, b.height * z), Image.NEAREST)))
W = max(r[1].width + r[2].width for r in rows) + 30; H = sum(max(r[1].height, r[2].height) + 24 for r in rows) + 30
sheet = Image.new('RGB', (W, H), (40, 40, 44)); d = ImageDraw.Draw(sheet)
try: font = ImageFont.truetype('arial.ttf', 14)
except Exception: font = ImageFont.load_default()
d.text((8, 6), 'LEFT: ORIGINAL recording frame (720x1612 H.264)   RIGHT: OUR live web build at 720x1612 px (DPR 2)   3x nearest zoom', fill='white', font=font)
y = 30
for (label, a, b), r in zip(rows, results):
    d.text((8, y), label + '  acutance original %.3f / ours %.3f' % (r['original_acutance'], r['ours_acutance']), fill=(220, 220, 220), font=font)
    sheet.paste(a, (8, y + 18)); sheet.paste(b, (18 + a.width, y + 18)); y += max(a.height, b.height) + 24
sheet.save(out_png); print(json.dumps(results, indent=1))
