import glob, os, sys, re
from PIL import Image, ImageDraw, ImageFont
src = sys.argv[1]; dst = sys.argv[2]
os.makedirs(dst, exist_ok=True)
files = sorted(glob.glob(os.path.join(src, '*.png')))
by = {}
for f in files:
    tag = os.path.basename(f).split('-')[0]
    by.setdefault(tag, []).append(f)
order = ['settings', 'menu', 'setup-118_RINGSORT', 'game-118_RINGSORT', 'game-116_BLOCKBLAST', 'game-99_WATERSORT', 'game-109_SPIDERETTE',
         'game-59_SUDOKU', 'setup-44_CONNECT4', 'game-44_CONNECT4', 'game-74_WORDLE', 'game-60_SLIDINGPUZZLE']
try: font = ImageFont.truetype('arial.ttf', 14)
except Exception: font = ImageFont.load_default()
for tag, fs in by.items():
    named = {os.path.basename(f)[len(tag) + 1:-4]: f for f in fs}
    items = [(k, named[k]) for k in order if k in named]
    ims = [Image.open(f).convert('RGB') for _, f in items]
    th = 520; scaled = [im.resize((max(1, round(im.width * th / im.height)), th), Image.LANCZOS) for im in ims]
    cols = 6; rows = (len(scaled) + cols - 1) // cols
    cw = max(s.width for s in scaled)
    sheet = Image.new('RGB', (cols * (cw + 8) + 8, rows * (th + 26) + 34), (40, 40, 44))
    d = ImageDraw.Draw(sheet); d.text((8, 8), 'LIVE web demo (0.5.8 web preview, current code) at CSS viewport ' + tag + ' @1x - template aspect lock removed', fill=(255, 255, 255), font=font)
    for i, (s, (k, _)) in enumerate(zip(scaled, items)):
        x = 8 + (i % cols) * (cw + 8); y = 34 + (i // cols) * (th + 26)
        sheet.paste(s, (x, y)); d.text((x, y + th + 4), k, fill=(220, 220, 220), font=font)
    sheet.save(os.path.join(dst, 'sheet-' + tag + '.png'))
    print('sheet', tag, len(items))
