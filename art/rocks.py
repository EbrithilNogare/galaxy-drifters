# Rocks: ore rocks, plain rocks, ore pieces (docs/design/11-models.md -> Rocks and ore). 1 unit = 1 grid cell.
# Built from a seed: faceted lumps (never round), wider than tall. Ore = crystal clusters out of the top and vein faces
# on the slopes, all in material `vein` (the game sets the mineral's colour).
import math, random
from mathutils import Vector
from shipkit import gdd
from catalog import draw

def lump(b, c, r, scale, seed, vein=0.0, sub=2, mats=('rock', 'rock_dark', 'rock_light')):
    """A faceted lump at c, radius r. vein = share of upward slope faces that show ore. mats: body, underside, a few light faces."""
    rnd = random.Random(seed * 7 + 1)
    def m(ctr, n, i):
        if vein and n.z > .1 and rnd.random() < vein: return 'vein'
        return mats[1] if n.z < -.2 else (mats[2] if rnd.random() < .12 else mats[0])
    b.ico(sub, r, m, jitter=.18, scale=scale, seed=seed, center=c)

def crystal(b, base, d, length, r, segs=4):
    """One shard: a pointed prism from base along d."""
    d = Vector(d).normalized()
    b.lathe(base, Vector(base) + d * length, [(0, r * .7), (.15, r), (.7, r * .8), (1, 0)], segs, 'vein')

def cluster(b, c, n, size, seed):
    rnd = random.Random(seed)
    for k in range(n):
        d = Vector((rnd.uniform(-.6, .6), rnd.uniform(-.6, .6), 1))
        crystal(b, Vector(c) + Vector((rnd.uniform(-.08, .08), rnd.uniform(-.08, .08), 0)) * size, d, size * rnd.uniform(.35, .6), size * rnd.uniform(.06, .09))

SHAPES = {   # lumps: (centre x, y, radius share, scale) in a rock of diameter 1
    'round':   [((0, 0), .5, (1, .92, .62))],
    'long':    [((0, 0), .36, (1.35, .75, .62))],
    'split':   [((-.2, .03), .3, (1, .9, .7)), ((.24, -.05), .26, (1, .85, .62))],
    'cluster': [((-.22, .14), .28, (1, .9, .7)), ((.26, .1), .24, (1, .9, .62)), ((0, -.26), .22, (1, .9, .6))],
}

def rock(kind, size, seed):
    def f(b):
        rnd = random.Random(seed)
        lumps = SHAPES[kind]
        for i, ((x, y), r, sc) in enumerate(lumps):
            lump(b, (x * size, y * size, 0), r * size, sc, seed + i, vein=.12 + .04 * size)
        n = {2: 3, 3: 5, 4: 7}[size]        # a richer rock has more crystals, not only a bigger body
        for k in range(n):
            (x, y), r, sc = lumps[k % len(lumps)]
            a = rnd.uniform(0, 2 * math.pi); t = rnd.uniform(0, .45)
            cx, cy = (x + math.cos(a) * r * t * sc[0]) * size, (y + math.sin(a) * r * t * sc[1]) * size
            cluster(b, (cx, cy, r * size * sc[2] * .7), rnd.choice((2, 3, 3)), size * .45, seed * 31 + k)
        b.anchor('pickup', (0, 0, size * .4))
    return f

def stone(size, seed, scale):
    return lambda b: lump(b, (0, 0, 0), size / 2, scale, seed)

def piece(b):
    b.lathe((0, 0, -.12), (0, 0, .16), [(0, 0), (.4, .15), (1, 0)], 4, 'vein')

base = gdd('spaceView.rockSize')
for i, kind in enumerate(SHAPES):
    for rich in (1, 1.5, 2):
        size = int(base * rich)
        draw('rock_%s_%d' % (kind, size), 'rock', rock(kind, size, 11 + 7 * i + size))
for kind, size, sc, seed in (('a', 1.2, (1, .8, .7), 3), ('b', 3, (1.2, .8, .55), 5), ('c', 5.5, (1, .9, .5), 9)):
    draw('stone_' + kind, 'stone', stone(size, seed, sc))
draw('piece_ore', 'piece', piece)
