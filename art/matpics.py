# The shared material pictures (docs/design/06-art-style.md -> The material pictures): five tileable greyscale pictures of tone and wear, painted by code, that every
# model shares. blender -b --factory-startup -P art/matpics.py   writes them as one JPEG into the game: one above the other, the first family of data/light.json at the bottom.
# The tone .5 leaves a colour as it is. The game lays them on (GDPaint.hlsl, PaintLook.cs) and the check pictures do the same (art/kit.py).
import sys, os, math
import bpy
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
SIZE, WORK = 512, 1024          # pixels of a picture, and of the canvas it is painted on
QUALITY = 82

# ---------------------------------------------------------------- the painter: everything wraps round the canvas, so a picture has no seam
class Canvas:
    def __init__(s, seed, tone=.5):
        s.r = np.random.default_rng(seed); s.a = np.full((WORK, WORK), tone, np.float32)
        y, x = np.mgrid[0:WORK, 0:WORK]; s.x, s.y = (x + .5) / WORK, (y + .5) / WORK          # 0..1, y up

    def dab(s, cx, cy, length, width, angle, tone, alpha=.85, ragged=.25, dry=.35):
        """One brush stroke: angle 0 runs up the picture; its ends are ragged and the paint runs dry toward the far end."""
        r = s.r; rad = int(math.hypot(length, width) * .62 * WORK) + 3
        ix, iy = int(cx * WORK), int(cy * WORK); at = np.arange(-rad, rad + 1)
        X, Y = np.meshgrid(at, at); c, n = math.cos(angle), math.sin(angle)
        u, v = (X * c + Y * n) / WORK / width, (-X * n + Y * c) / WORK / length               # across, along: -.5 .. .5
        hairs = max(4, int(width * WORK / 5)); h = r.random((3, hairs + 2)); f = np.clip((u + .5) * hairs, 0, hairs); i = f.astype(int); f = f - i
        hair = lambda k: h[k][i] * (1 - f) + h[k][i + 1] * f
        px = 1.5 / WORK
        side = np.clip((.5 - np.abs(u) - .06 * hair(0)) * width / px, 0, 1)
        start = np.clip((v + .5 - ragged * .4 * hair(1)) * length / px, 0, 1); end = np.clip((.5 - ragged * hair(2) - v) * length / (px * 2), 0, 1)
        m = side * start * end * alpha * (1 - dry * np.clip(v + .5, 0, 1) * hair(0))
        yy, xx = np.ix_((iy + at) % WORK, (ix + at) % WORK)
        s.a[yy, xx] += (tone - s.a[yy, xx]) * m

    def over(s, guide, n, length, width, angle, jitter, spread=.02, **kw):
        """Paint a guide picture with n dabs, each in the guide's tone under its middle. angle: a number or a picture of angles."""
        for _ in range(n):
            x, y = s.r.random(2); j, i = int(y * WORK), int(x * WORK); a = angle[j, i] if hasattr(angle, 'shape') else angle
            s.dab(x, y, length * s.r.uniform(.6, 1.3), width * s.r.uniform(.6, 1.3), a + s.r.normal(0, jitter), guide[j, i] + s.r.normal(0, spread), **kw)

    def line(s, pts, width, tone, alpha=1.0, taper=True):
        """A thin drawn line through points (0..1, they may leave the picture)."""
        for (x0, y0), (x1, y1), k in zip(pts, pts[1:], range(len(pts))):
            n = max(2, int(math.hypot(x1 - x0, y1 - y0) * WORK / 2))
            for t in np.linspace(0, 1, n, endpoint=False):
                p = (k + t) / (len(pts) - 1); w = width * (math.sin(math.pi * min(1, max(.02, p))) if taper else 1)
                s.dot(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, w / 2, tone, alpha)

    def dot(s, x, y, rad, tone, alpha=1.0, soft=1.2):
        R = int(rad * WORK + soft) + 2; ix, iy = int(math.floor(x * WORK)), int(math.floor(y * WORK)); at = np.arange(-R, R + 1); X, Y = np.meshgrid(at + ix + .5 - x * WORK, at + iy + .5 - y * WORK)
        m = np.clip((rad * WORK - np.hypot(X, Y)) / soft + .5, 0, 1) * alpha; yy, xx = np.ix_((iy + at) % WORK, (ix + at) % WORK)
        s.a[yy, xx] += (tone - s.a[yy, xx]) * m

    def cloud(s, n, seed):
        """Soft tiling noise, n lumps across, 0..1."""
        g = np.random.default_rng(seed).random((n, n)); x, y = s.x * n, s.y * n; i, j = x.astype(int), y.astype(int); f, h = x - i, y - j
        f, h = f * f * (3 - 2 * f), h * h * (3 - 2 * h); p = lambda a, b: g[(j + b) % n, (i + a) % n]
        return (p(0, 0) * (1 - f) + p(1, 0) * f) * (1 - h) + (p(0, 1) * (1 - f) + p(1, 1) * f) * h

    def out(s, contrast):
        """Half size, the middle tone exactly .5 and the spread as asked: the picture never makes a model lighter or darker as a whole."""
        a = s.a.reshape(SIZE, WORK // SIZE, SIZE, WORK // SIZE).mean((1, 3)); a = (a - a.mean()) / a.std() * contrast
        a = np.tanh(a / .34) * .34                                                             # no white or black specks
        return np.clip(a - a.mean() + .5, 0, 1)

def paint_paint():
    """Hull paint: broad overlapping coats laid along the hull, rubbed thin in a few places, a few drips of dirt and small dark chips."""
    c = Canvas(11); guide = .5 + (c.cloud(3, 1) - .5) * .10 + (c.cloud(6, 2) - .5) * .10
    for x, y, w, h, t in ((.12, .20, .26, .17, .07), (.58, .62, .20, .28, -.05), (.70, .10, .16, .12, .05)): guide[((c.x - x) % 1 < w) & ((c.y - y) % 1 < h)] += t      # plates painted again in a coat of their own
    c.over(guide, 420, .28, .11, 0, .06, .024); c.over(guide, 90, .16, .06, math.pi / 2, .08, .02, alpha=.5); c.over(guide, 420, .12, .045, 0, .10, .02, alpha=.75)
    for _ in range(7): c.dab(*c.r.random(2), c.r.uniform(.12, .26), c.r.uniform(.03, .06), c.r.normal(0, .08), .66, alpha=.55, ragged=.6, dry=.9)       # rubbed thin
    for _ in range(7): c.dab(*c.r.random(2), c.r.uniform(.12, .30), c.r.uniform(.006, .014), c.r.normal(0, .03), .34, alpha=.5, ragged=.6, dry=.7)      # dirt drawn out by the wind
    for _ in range(5):
        x, y = c.r.random(2)
        for _ in range(c.r.integers(2, 5)): c.dab(x + c.r.normal(0, .02), y + c.r.normal(0, .025), c.r.uniform(.010, .026), c.r.uniform(.006, .012), c.r.uniform(-.6, .6), .36, alpha=.8, ragged=.5, dry=.1)
    return c.out(.085)

def paint_metal():
    """Bare metal: long rolled streaks along the part, wide bands where it was hot, a few stains and scratches."""
    c = Canvas(23); guide = .5 + (c.cloud(4, 3) - .5) * .25
    c.over(guide, 420, .5, .07, 0, .02, .022, ragged=.4); c.over(np.maximum(guide, .5), 70, .4, .014, 0, .015, .05, alpha=.5, ragged=.6)
    for y, w, t in ((.24, .09, .43), (.66, .07, .57)):                       # heat bands across
        for _ in range(26): c.dab(c.r.random(), y + c.r.normal(0, w * .2), .16, w, math.pi / 2 + c.r.normal(0, .04), t, alpha=.35, ragged=.6)
    for _ in range(10): c.dab(*c.r.random(2), c.r.uniform(.05, .11), c.r.uniform(.03, .06), c.r.uniform(0, 3), .38, alpha=.35, ragged=.6)
    for _ in range(7):
        x, y = c.r.random(2); a = c.r.normal(0, .5); l = c.r.uniform(.06, .16); c.line([(x, y), (x + math.sin(a) * l, y + math.cos(a) * l)], .004, .74, .7)
    return c.out(.08)

def cells(c, n, seed):
    """Tiling Voronoi cells: which cell, the way from its middle (x, y), and the distance to its border."""
    r = np.random.default_rng(seed); k = int(math.sqrt(n)); P = np.array([((i + r.uniform(.1, .9)) / k, (j + r.uniform(.1, .9)) / k) for j in range(k) for i in range(k)])
    d1 = np.full((WORK, WORK), 9.0); d2 = d1.copy(); who = np.zeros((WORK, WORK), int); dx, dy = d1 * 0, d1 * 0
    for i, (px, py) in enumerate(P):
        X = (c.x - px + .5) % 1 - .5; Y = (c.y - py + .5) % 1 - .5; d = np.hypot(X, Y); near = d < d1
        d2 = np.where(near, d1, np.minimum(d2, d)); who[near] = i; dx[near], dy[near] = X[near], Y[near]; d1 = np.where(near, d, d1)
    return len(P), who, dx, dy, (d2 - d1) / 2, P

def paint_rock():
    """Rock: chiselled planes, each one tone that runs lighter to one side, laid down with a wide flat brush; a few cracks."""
    c = Canvas(37); r = np.random.default_rng(5)
    n, who, dx, dy, edge, P = cells(c, 16, 12); tone, way = np.clip(r.normal(0, .07, n), -.10, .10), r.uniform(0, math.tau, n)
    guide = .5 + tone[who] + (dx * np.cos(way[who]) + dy * np.sin(way[who])) * .8
    m, w2, _, _, _, _ = cells(c, 64, 9); guide = guide + r.normal(0, .035, m)[w2]
    c.over(guide, 700, .13, .06, way[who], .25, .015, ragged=.15, dry=.15); c.over(guide, 900, .07, .03, way[who], .3, .02, ragged=.2, dry=.2)
    lip = np.clip(1 - edge / .008, 0, 1); side = np.sign(dx + dy); keep = np.clip((c.cloud(6, 4) - .45) * 6, 0, 1)      # broken lit edges between planes
    c.a += (lip * keep * np.where(side < 0, .14, -.12)).astype(np.float32)
    for _ in range(4):
        x, y = r.random(2); a = r.uniform(0, math.tau); pts = [(x, y)]
        for _ in range(6): a += r.normal(0, .35); l = r.uniform(.03, .07); x += math.cos(a) * l; y += math.sin(a) * l; pts.append((x, y))
        c.line([(x + .004, y - .004) for x, y in pts], .007, .66, .6); c.line(pts, .008, .22, .85)
    return c.out(.105)

def paint_deck():
    """Deck: big plates with thin joints, each plate its own tone, two with a tread, soft tracks where carts roll."""
    c = Canvas(41); r = np.random.default_rng(6); guide = np.full((WORK, WORK), .5); rows = [0, .25, .5, .75, 1.0]; plates = []
    for k in range(4):
        cuts = sorted(r.choice([.0, .125, .25, .375], 1)) ; x0 = cuts[0]; parts = [(.5, .5), (.375, .625), (.625, .375), (.5, .5)][k]
        for w in parts: plates.append((x0, rows[k], w, .25)); x0 += w
    inside = []
    for x, y, w, h in plates:
        X, Y = (c.x - x) % 1, (c.y - y) % 1; m = (X < w) & (Y < h); inside.append(m); guide[m] = .5 + np.clip(r.normal(0, .05), -.06, .06)
    guide += (c.cloud(4, 6) - .5) * .12
    c.over(guide, 900, .13, .05, math.pi / 2, .08, .02, ragged=.2); c.over(guide, 500, .09, .03, 0, .1, .02, alpha=.5)
    for y, t in ((.36, .60), (.44, .60), (.86, .42)):
        for _ in range(22): c.dab(c.r.random(), y + c.r.normal(0, .004), .18, .022, math.pi / 2 + c.r.normal(0, .02), t, alpha=.4, ragged=.6)
    for i in (2, 5):                                                                          # a tread: short slanted bars
        x, y, w, h = plates[i]; nx, ny = int(w / .042), int(h / .042)
        for a in range(nx):
            for b in range(ny):
                px, py = x + (a + .5) * w / nx, y + (b + .5) * h / ny; s = .011 if (a + b) % 2 else -.011
                c.line([(px - .011, py - s), (px + .011, py + s)], .006, .62, .8, taper=False)
    for x, y, w, h in plates:                                                                 # joints: dark, with a lit lip toward the light
        for (a, b), (d, e) in (((x, y), (x + w, y)), ((x, y), (x, y + h))):
            c.line([(a + .004, b + .004), (d + .004, e + .004)], .005, .66, .7, taper=False); c.line([(a, b), (d, e)], .008, .20, .95, taper=False)
        for px in (x + .022, x + w - .022):
            for py in (y + .022, y + h - .022): c.dot(px, py, .006, .28); c.dot(px - .001, py + .001, .0035, .62)
    return c.out(.105)

def paint_solar():
    """Solar: a field of 6 x 6 cells with cut corners between fine pale lines, each cell its own tone, a soft slant of sky over all."""
    c = Canvas(53); r = np.random.default_rng(7); N = 6; X, Y = c.x * N, c.y * N; i, j = X.astype(int), Y.astype(int); fx, fy = X - i - .5, Y - j - .5
    guide = .47 + r.normal(0, .028, (N, N))[j, i] + (fy - fx) * .08 + (np.sin((c.x + c.y) * math.tau * 2) * .05)
    c.over(guide, 2600, .05, .025, -math.pi / 4, .08, .008, ragged=.15, dry=.15)
    grid = np.maximum(np.abs(fx), np.abs(fy)); cut = np.abs(fx) + np.abs(fy)
    m = np.clip((np.maximum(grid - .472, (cut - .87) * .7)) * WORK / N / 1.5, 0, 1); c.a += ((.78 - c.a) * m * .95).astype(np.float32)
    bus = np.clip((.010 - np.abs(np.abs(fx) - .17)) * WORK / N / 1.5 + .5, 0, 1); c.a += ((.68 - c.a) * bus * .55).astype(np.float32)
    return c.out(.10)

def check(name, a):
    steps = [np.abs(a - np.roll(a, -1, axis=k)).mean(axis=1 - k) for k in (0, 1)]; seam = max(v[-1] / v[:-1].max() for v in steps)       # rows, columns; the last one goes over the edge
    print('PICTURE %-6s mean %.3f spread %.3f range %.2f-%.2f  step over the edge / steepest step inside %.2f %s' % (name, a.mean(), a.std(), a.min(), a.max(), seam, 'SEAMLESS' if seam <= 1 else 'SEAM'))
    if seam > 1: raise SystemExit('matpics: ' + name + ' has a seam')

def main():
    import kit
    names = [p['id'] for p in kit.light('paint')['pictures']]; all = []
    for n in names: a = globals()['paint_' + n](); check(n, a); all.append(a)
    a = np.concatenate(all); h, w = a.shape; px = np.ones((h, w, 4), np.float32); px[..., :3] = a[..., None]
    im = bpy.data.images.new('matpics', w, h, alpha=False); im.pixels.foreach_set(px.ravel())
    s = bpy.context.scene.render.image_settings; s.file_format = 'JPEG'; s.color_mode = 'BW'; s.quality = QUALITY
    im.filepath_raw = kit.PICTURES; im.file_format = 'JPEG'; im.save(filepath=kit.PICTURES, quality=QUALITY)
    print('WROTE', kit.PICTURES, os.path.getsize(kit.PICTURES) // 1024, 'KB')

if __name__ == '__main__': main()
