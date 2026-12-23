# Composes the pictures of check.py into one sheet for the user (needs Pillow; plain python3, not Blender).
# python3 sheet.py <check dir> <out.png> outside|inside|catalog "<title>"     (catalog: the cells listed by review.py)
import sys, os, json
from PIL import Image, ImageDraw, ImageFont

src, out, kind, title = sys.argv[1:5]
W, H, pad = 480, 360, 28
try: font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', 15)
except OSError: font = ImageFont.load_default()
def plan_cell(sid):
    """The ship's plan from plan.js (the pixel art's outline, grid and engine row), drawn flat as the first picture of the outside sheet."""
    import subprocess
    here = os.path.dirname(os.path.abspath(__file__))
    P = json.loads(subprocess.run(['node', os.path.join(here, 'plan.js'), sid], capture_output=True, text=True, check=True).stdout)
    im = Image.new('RGB', (720, 540), (14, 15, 18)); g = ImageDraw.Draw(im)
    ys = [y for q in P['parts'] if 'pts' in q for _, y in q['pts']]
    k = 440 / (max(ys) - min(ys) + .5); cx, cy = 360, 270 + (max(ys) + min(ys)) / 2 * k
    T = lambda x, y: (cx + x * k, cy - y * k)
    def box(a, b, **kw): g.rectangle([min(a[0], b[0]), min(a[1], b[1]), max(a[0], b[0]), max(a[1], b[1])], **kw)
    for q in P['parts']:
        if 'pts' in q:
            col = (70, 76, 90) if q['kind'] == 'body' else (52, 56, 66)
            if q['kind'] == 'body': g.polygon([T(x, y) for x, y in q['pts'] + [(-x, y) for x, y in q['pts'][::-1]]], fill=col, outline=(150, 160, 180))
            else:
                for sx in (1, -1): g.polygon([T(sx * x, y) for x, y in q['pts']], fill=col, outline=(150, 160, 180))
        else:
            for sx in (1, -1): box(T(sx * q['x0'], q['y1']), T(sx * q['x1'], q['y0']), fill=(90, 96, 110))
    w, h = P['grid']['w'] / 2, P['grid']['h'] / 2
    box(T(-w, h), T(w, -h), fill=(40, 60, 90), outline=(110, 190, 230))
    for i in range(P['grid']['w']):
        for j in range(P['grid']['h']): box(T(-w + i + .06, h - j - .06), T(-w + i + .94, h - j - .94), outline=(90, 150, 190))
    e = P['engineRow']; n = P['perFloor']
    for i in range(n): box(T(-n / 2 + i + .06, e['y1'] - .06), T(-n / 2 + i + .94, e['y0'] + .06), fill=(30, 90, 90), outline=(90, 220, 210))
    return im

CELLS = {
    'outside': [("Game camera: the player's ship (detail layer)", 'top'), ('Game camera: other ships (no detail layer)', 'top_plain'),
                ('3/4, Steel paint', 'q_steel'), ('3/4, Ocean paint (colours 1 and 2)', 'q_ocean'), ('Stern: no thrusters, no guns', 'rear_empty')],
    'inside': [(label % (f + 1), key % (f + 1)) for f in range(4) for label, key in
               (('Deck %d from above', 'deck%d'), ('Deck %d: front', 'deck%d_front'), ('Deck %d: a pod', 'deck%d_pod'), ('Deck %d: beside the grid', 'deck%d_side'))] + [('The lab, with a person of true size', 'lab')],
    'catalog': [],
}[kind]
meta = json.load(open(os.path.join(src, 'meta.json'))) if os.path.exists(os.path.join(src, 'meta.json')) else {}
CELLS = CELLS or [tuple(c) for c in meta.get('cells', [])]
if kind == 'outside':
    sid = os.path.basename(os.path.normpath(src))
    try: plan_cell(sid).save(os.path.join(src, 'plan.png')); CELLS = [('Plan (outline, grid, engine slots)', 'plan')] + CELLS
    except Exception as ex: print('no plan cell:', ex)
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
        d.text(((ax + bx) / 2 - 20, ay + 6), '%d m' % meta.get('bar_m', 100), fill=c, font=font)
sheet.save(out); print('SHEET', out, sheet.size)
