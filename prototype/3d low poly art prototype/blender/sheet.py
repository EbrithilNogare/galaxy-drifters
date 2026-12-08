# Composes the pictures of check.py into one sheet for the user (needs Pillow; plain python3, not Blender).
# python3 sheet.py <check dir> <out.png> outside|inside|catalog "<title>"     (catalog: the cells listed by review.py)
import sys, os, json
from PIL import Image, ImageDraw, ImageFont

src, out, kind, title = sys.argv[1:5]
W, H, pad = 480, 360, 28
try: font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 15)
except OSError: font = ImageFont.load_default()
CELLS = {
    'outside': [("Game camera: the player's ship (detail layer)", 'top'), ('Game camera: other ships (no detail layer)', 'top_plain'),
                ('3/4, Steel paint', 'q_steel'), ('3/4, Ocean paint (colours 1 and 2)', 'q_ocean'), ('Stern: no thrusters, no guns', 'rear_empty')],
    'inside': [(label % (f + 1), key % (f + 1)) for f in range(4) for label, key in
               (('Deck %d from above', 'deck%d'), ('Deck %d: front', 'deck%d_front'), ('Deck %d: a pod', 'deck%d_pod'), ('Deck %d: beside the grid', 'deck%d_side'))],
    'catalog': [],
}[kind]
meta = json.load(open(os.path.join(src, 'meta.json'))) if os.path.exists(os.path.join(src, 'meta.json')) else {}
CELLS = CELLS or [tuple(c) for c in meta.get('cells', [])]
cells = [(l, k) for l, k in CELLS if os.path.exists(os.path.join(src, k + '.png'))]
cols = 4
wide = [c for c in cells if c[1] == 'lineup']             # the line-up fills the first row
cells = [c for c in cells if c[1] != 'lineup']
rows = (len(cells) + cols - 1) // cols + len(wide)
sheet = Image.new('RGB', (cols * W, rows * (H + pad) + 40), (14, 15, 18)); d = ImageDraw.Draw(sheet)
d.text((10, 10), title, fill=(220, 220, 220), font=font)
for label, key in wide:
    sheet.paste(Image.open(os.path.join(src, key + '.png')).convert('RGB').resize((cols * W, H), Image.LANCZOS), (0, 40 + pad))
    d.text((8, 46), label, fill=(200, 200, 200), font=font)
for i, (label, key) in enumerate(cells):
    i += cols * len(wide)
    x, y = (i % cols) * W, 40 + (i // cols) * (H + pad)
    sheet.paste(Image.open(os.path.join(src, key + '.png')).convert('RGB').resize((W, H), Image.LANCZOS), (x, y + pad))
    d.text((x + 8, y + 6), label, fill=(200, 200, 200), font=font)
    if key in ('top', 'top_plain') and 'bar' in meta:
        k = W / 720; ax, ay, bx, by = [v * k for v in meta['bar']]; ax += x; bx += x; ay += y + pad; by += y + pad
        c = (255, 200, 120)
        d.line((ax, ay, bx, by), fill=c, width=2); d.line((ax, ay - 5, ax, ay + 5), fill=c, width=2); d.line((bx, by - 5, bx, by + 5), fill=c, width=2)
        d.text(((ax + bx) / 2 - 20, ay + 6), '100 m', fill=c, font=font)
sheet.save(out); print('SHEET', out, sheet.size)
