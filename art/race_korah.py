# Korah: reef builders who grew a city, so every ship is branching coral (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials korah_1.._3 and korah_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math, random
from catalog import draw

def branch(b, rnd, x, y, z, ang, L, r, depth, kids=2, spread=32, shrink=.7, rise=.04, tips=None):
    """A coral branch from (x, y) along ang (0 = +Y, degrees), forking into `kids` children. tips collects the end points."""
    a = math.radians(ang)
    x1, y1, z1 = x + L * math.sin(a), y + L * math.cos(a), z + L * rise
    m = 'korah_1' if depth > 2 else 'korah_2' if depth > 1 else 'korah_3'
    b.lathe((x, y, z), (x1, y1, z1), [(0, r), (1, r * .75)], 5, m)
    if depth <= 1:
        if tips is not None: tips.append((x1, y1, z1))
        return
    n = kids if kids == 2 or depth > 2 else 2
    for k in range(n):
        off = (k - (n - 1) / 2) * 2 * spread / max(1, n - 1) * (1 if n > 1 else 0) + rnd.uniform(-7, 7)
        branch(b, rnd, x1, y1, z1, ang + off, L * shrink * rnd.uniform(.92, 1.08), r * .75, depth - 1, kids, spread, shrink, rise, tips)

def beads(b, tips, r=.12):
    for x, y, z in tips: b.prism([(x - r, y), (x, y + r), (x + r, y), (x, y - r)], z - .03, z + r * 1.6, 'korah_glow')

def scout(b):
    tips = []
    branch(b, random.Random(3), 0, -1.8, .1, 0, 1.6, .2, 4, tips=tips)
    beads(b, tips)
    t = max(tips, key=lambda p: p[1] - abs(p[0]))
    b.anchor('laser', t); b.anchor('engine', (0, -1.8, .1))

def dome(b, x, y, r, h, seed, z=0):
    import bmesh
    rnd = random.Random(seed)
    b.ico(2, 1.0, lambda c, n, i: 'korah_3' if rnd.random() < .45 else 'korah_2', jitter=.06, scale=(r, r, h), seed=seed, center=(x, y, z))

def worker(b):
    dome(b, 0, 0, 1.7, .9, 4)
    allt = []
    for i, (ang, px, py) in enumerate(((0, 0, 1.4), (120, 1.4, -.7), (-120, -1.4, -.7))):
        tips = []
        branch(b, random.Random(10 + i), px, py, .3, ang, 1.15, .17, 4, tips=tips)
        beads(b, tips if i == 0 else tips[::3])
        if i == 0: allt = tips
    b.anchor('laser', max(allt, key=lambda p: p[1] - abs(p[0]))); b.anchor('engine', (0, -2.0, .3))

def warship(b):
    dome(b, 0, -4.0, 1.6, .7, 8)
    allt = []
    for i, sx in enumerate((-1, 1)):
        tips = []
        branch(b, random.Random(20 + i), sx * .6, -3.6, .3, sx * 18, 2.9, .4, 6, kids=2, spread=26, shrink=.7, rise=.03, tips=tips)
        beads(b, tips)
        allt += tips
    for t in sorted(allt, key=lambda p: -p[1])[:6]: b.anchor('laser', t)
    b.anchor('engine', (0, -4.2, .2))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('korah_' + role, 'alien', f, role)
