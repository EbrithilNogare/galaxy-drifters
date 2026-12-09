# Put the renders together: galaxy background + cell grid + render + bloom + close-up + label, panels in one sheet.
# python3 ore_sheet.py <render dir> <out.png> "<title>" [cols]     (a board render: one picture instead of panels)
import sys, json, os, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

D, OUT, TITLE = sys.argv[1], sys.argv[2], sys.argv[3]
COLS = int(sys.argv[4]) if len(sys.argv) > 4 else 5
meta = json.load(open(os.path.join(D, 'meta.json')))
W, H = 960, 540
F = '/usr/share/fonts/truetype/dejavu/DejaVuSansMono%s.ttf'
font = lambda n, b=True: ImageFont.truetype(F % ('-Bold' if b else ''), n)

GALAXIES = [  # name, nebula colours (dim), star tint
    ('Milky Way', [(38, 44, 74), (58, 46, 84)], (210, 220, 255)),
    ('Ember Reach', [(74, 34, 22), (60, 40, 30)], (255, 220, 190)),
    ('Shroud', [(18, 48, 46), (34, 44, 30)], (200, 240, 220)),
    ('The Halo', [(70, 58, 30), (52, 36, 70)], (255, 240, 200)),
]

def noise(seed, w, h, octaves=5):
    rng = np.random.default_rng(seed); out = np.zeros((h, w)); amp = 1; tot = 0
    for o in range(octaves):
        n = 3 * 2 ** o
        small = rng.random((n * h // w + 2, n + 2))
        img = Image.fromarray((small * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
        out += np.asarray(img, float) / 255 * amp; tot += amp; amp *= .55
    return out / tot

def galaxy(i, seed):
    name, neb, star = GALAXIES[i]
    base = np.array([7, 8, 11], float)
    img = np.ones((H, W, 3)) * base
    yy, xx = np.mgrid[0:H, 0:W] / W
    for k, c in enumerate(neb):
        n = noise(seed * 10 + k, W, H)
        if i == 0: shape = np.exp(-((yy - .35 * xx - .12 - .1 * k) / .16) ** 2)          # a spiral arm across the sky
        elif i == 1: shape = np.exp(-((xx - .7) ** 2 + (yy - .15) ** 2) / .18)            # warm glow from the bar
        elif i == 2: shape = np.ones_like(xx) * .9                                          # fog everywhere
        else:
            rr = np.sqrt((xx - .95) ** 2 + ((yy - .9) * 1.3) ** 2); shape = np.exp(-((rr - .62 - .05 * k) / .07) ** 2)   # the ring
        m = np.clip((n - .42) * 2.6, 0, 1) ** 1.5 * shape
        img += m[..., None] * (np.array(c, float) - base) * .9
    rng = np.random.default_rng(seed)
    for _ in range(900):
        x, y = rng.integers(0, W), rng.integers(0, H); b = rng.random() ** 3
        img[y, x] = np.maximum(img[y, x], np.array(star) * (.15 + .75 * b))
    for _ in range(25):
        x, y = rng.integers(1, W - 1), rng.integers(1, H - 1); b = .5 + .5 * rng.random()
        img[y - 1:y + 2, x] = np.maximum(img[y - 1:y + 2, x], np.array(star) * b * .5); img[y, x - 1:x + 2] = np.maximum(img[y, x - 1:x + 2], np.array(star) * b * .5)
        img[y, x] = np.array(star) * b
    return Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).convert('RGBA'), name

def grid(img):
    d = ImageDraw.Draw(img, 'RGBA')
    for k, x0, y0, x1, y1 in meta['grid']:
        a = 24 if k % 10 == 0 else 7
        d.line([(x0 * W, y0 * H), (x1 * W, y1 * H)], fill=(120, 150, 170, a), width=1)

def bloom(rgba):
    a = np.asarray(rgba, float)
    lum = a[..., :3].max(-1) * (a[..., 3] / 255)
    sat = a[..., :3].max(-1) - a[..., :3].min(-1)
    m = np.clip((lum - 170) / 85, 0, 1) * np.clip(sat / 60 + .3, 0, 1)
    glow = (a[..., :3] * m[..., None]).astype(np.uint8)
    g = Image.fromarray(glow)
    return [g.filter(ImageFilter.GaussianBlur(r)) for r in (3, 9)]

def panel(p, i):
    bg, gname = galaxy(i % 4, 7 + i)
    grid(bg)
    main = Image.open(os.path.join(D, p['tag'] + '_main.png')).convert('RGBA')
    bg.alpha_composite(main)
    out = np.asarray(bg, float)[..., :3]
    for g, k in zip(bloom(main), (.45, .35)): out = out + np.asarray(g, float) * k
    img = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).convert('RGBA')
    # close-up, bottom right, over space black
    cl = Image.open(os.path.join(D, p['tag'] + '_close.png')).convert('RGBA')
    box = Image.new('RGBA', cl.size, (7, 8, 11, 235)); box.alpha_composite(cl)
    o = np.asarray(box, float)[..., :3]
    for g, k in zip(bloom(cl), (.35, .25)): o = o + np.asarray(g, float) * k
    box = Image.fromarray(np.clip(o, 0, 255).astype(np.uint8))
    full = Image.new('RGBA', (W, H + box.height + 2), (40, 44, 50, 255)); full.paste(img, (0, 0)); full.paste(box, (0, H + 2)); img = full
    d = ImageDraw.Draw(img)
    d.text((10, H + 8), 'above: game camera at true size, grid 1 cell = 7.3 m   below: close-up, 4 / 3 / 2 cells', font=font(13, False), fill=(150, 160, 170))
    # label
    d.rectangle([0, 0, W, 64], fill=(7, 8, 11))
    d.text((12, 4), p['label'], font=font(40), fill=(255, 214, 90))
    lx = 30 + d.textlength(p['label'], font=font(40))
    d.text((lx, 8), p['name'], font=font(22), fill=(235, 238, 242))
    d.text((lx, 36), p['desc'], font=font(14, False), fill=(170, 178, 188))
    d.text((W - 10, 12), gname, font=font(14, False), fill=(130, 140, 150), anchor='ra')
    d.text((W - 10, 32), '%d tris (4-cell rock)' % p['tris'], font=font(13, False), fill=(110, 120, 130), anchor='ra')
    return img

if TITLE == 'cards':          # python3 ore_sheet.py <dir> <out dir> cards: one webp per look for design/ore-rank/rocks/
    for p in meta['panels']:
        c = Image.open(os.path.join(D, p['tag'] + '_card.png')).convert('RGBA')
        b = Image.new('RGBA', c.size, (7, 8, 11, 255)); b.alpha_composite(c); o = np.asarray(b, float)[..., :3]
        for g, k in zip(bloom(c), (.35, .25)): o = o + np.asarray(g, float) * k
        Image.fromarray(np.clip(o, 0, 255).astype(np.uint8)).save(os.path.join(OUT, p['tag'] + '.webp'), quality=86, method=6)
    sys.exit()
if 'board' in meta:           # one scene: ships, then the 25 looks with their labels
    main = Image.open(os.path.join(D, 'board.png')).convert('RGBA'); W, H = main.size
    bg, gname = galaxy(0, 11)
    bg.alpha_composite(main)
    out = np.asarray(bg, float)[..., :3]
    for g, k in zip(bloom(main), (.45, .35)): out = out + np.asarray(g, float) * k
    img = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
    for a, b, x, y, *col in meta['board']:
        if col and col[0]:      # a column header in the ore's own colour
            d.text((x * W, y * H), a, font=font(28), fill=col[0], anchor='ma')
            d.text((x * W, y * H + 34), b, font=font(22, False), fill=(150, 160, 172), anchor='ma')
        elif b:
            d.text((x * W, y * H), a, font=font(44), fill=(255, 214, 90), anchor='ma')
            d.text((x * W, y * H + 50), b, font=font(24, False), fill=(190, 198, 208), anchor='ma')
        else:
            d.text((x * W, y * H), a, font=font(28, False), fill=(150, 160, 172), anchor='ma')
    d.text((40, 30), TITLE, font=font(48), fill=(235, 238, 242))
    d.text((40, 92), 'game camera angle, true size: every rock 4 cells (29 m), %s; background: %s (stand-in)' % (meta['mineral'], gname), font=font(26, False), fill=(150, 160, 172))
    img.save(OUT, optimize=True); print('SHEET', OUT, img.size); sys.exit()
ps = meta['panels']; PH = H + 282
rows = math.ceil(len(ps) / COLS); G = 8; top = 70
sheet = Image.new('RGB', (COLS * W + (COLS + 1) * G, top + rows * (PH + G) + G), (20, 22, 26))
d = ImageDraw.Draw(sheet)
d.text((G + 4, 14), TITLE, font=font(34), fill=(235, 238, 242))
for i, p in enumerate(ps):
    sheet.paste(panel(p, i), (G + (i % COLS) * (W + G), top + (i // COLS) * (PH + G)))
sheet.save(OUT, optimize=True)
print('SHEET', OUT, sheet.size)
