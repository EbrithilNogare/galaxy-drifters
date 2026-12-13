# Rocks: ore rocks, plain rocks, ore pieces (docs/design/11-models.md -> Rocks and ore). 1 unit = 1 grid cell.
# The old rock_* (round, long, split, cluster): faceted lumps (never round), wider than tall, ore = crystal clusters out of the top and
# vein faces on the slopes, all in material `vein`. The cubic look (below) uses `vein`, `vein_hot` and `vein_dark`; the game sets the mineral colours.
# Ore looks (the user's picks, decisions.md): Iron = Cubic (ore_cubic_*, below). The other ores follow the old rock_* until their look is built.
import math, random
from mathutils import Vector, Matrix
from shipkit import gdd
from catalog import draw

def lump(b, c, r, scale, seed, vein=0.0, sub=2, mats=('rock', 'rock_dark', 'rock_light')):
    """A faceted lump at c, radius r. vein = share of upward slope faces that show ore. mats: body, underside, a few light faces."""
    rnd = random.Random(seed * 7 + 1)
    b.smooth = 0                      # nature is faceted (11-models.md): a lump keeps its flat faces, smooth by angle would make it a blob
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

# ---- Cubic: intergrown tumbled blocks, every third one ore (Iron). Ore blocks: `vein` sides (every other one `vein_dark`),
# `vein_hot` top; stone blocks: `rock` / `rock_dark` sides, a few `rock_light` tops. The game sets the three vein colours.
def cube(b, M, e, ore, k):
    h = e / 2; old = b.T; b.T = old @ M
    v = [b.vert((x, y, z)) for z in (-h, h) for x, y in ((-h, -h), (h, -h), (h, h), (-h, h))]
    lo, hi = v[:4], v[4:]
    if ore: side, top, bottom = (lambda i: 'vein' if i % 2 else 'vein_dark'), 'vein_hot', 'vein_dark'
    else: side, top, bottom = (lambda i: 'rock' if i % 2 else 'rock_dark'), ('rock_light' if k % 2 else 'rock'), 'rock_dark'
    b.face(lo[::-1], bottom); b.face(hi, top)
    for i in range(4):
        j = (i + 1) % 4; b.face((lo[i], lo[j], hi[j], hi[i]), side(i))
    b.T = old

def cubic(size, seed):
    """size cells across (the widest the blocks reach is scaled to it), a richer rock has more blocks."""
    def f(b):
        rnd = random.Random(seed)
        n = {2: 8, 3: 11, 4: 14}[size]
        blocks = []
        for k in range(n):
            a = rnd.uniform(0, 2 * math.pi); t = math.sqrt(rnd.random()) * .3; e = rnd.uniform(.14, .3) * (1.2 - t)
            M = (Matrix.Translation((math.cos(a) * t, math.sin(a) * t * .85, .12 - t * .5)) @ Matrix.Rotation(rnd.uniform(0, 6.3), 4, 'Z')
                 @ Matrix.Rotation(rnd.uniform(-.5, .5), 4, 'X') @ Matrix.Rotation(rnd.uniform(-.5, .5), 4, 'Y'))
            blocks.append((e, M, [M @ Vector((x * e / 2, y * e / 2, z * e / 2)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]))
        pts = [p for _, _, c in blocks for p in c]
        cx = (max(p.x for p in pts) + min(p.x for p in pts)) / 2; cy = (max(p.y for p in pts) + min(p.y for p in pts)) / 2
        blocks = [(e, Matrix.Translation((-cx, -cy, 0)) @ M, c) for e, M, c in blocks]     # centred on the origin: `pickup` is over the middle
        pts = [p - Vector((cx, cy, 0)) for p in pts]
        k = size / max(max(p[i] for p in pts) - min(p[i] for p in pts) for i in (0, 1))
        top = [max(p.z for p in c) for _, _, c in blocks]
        order = sorted(range(n), key=lambda i: -top[i])
        ore = {order[j] for j in range(0, n, 3)}          # every third one, the highest first: the ore shows from above
        for i, (e, M, _) in enumerate(blocks):
            cube(b, Matrix.Scale(k, 4) @ M, e, i in ore, i)
        b.anchor('pickup', (0, 0, max(top) * k))
    return f

for size, seed in ((2, 21), (3, 34), (4, 48)):
    draw('ore_cubic_%d' % size, 'rock', cubic(size, seed), allow_clip=True)          # intergrown blocks

def stone(size, seed, scale):
    return lambda b: lump(b, (0, 0, 0), size / 2, scale, seed)

def piece(b):
    b.lathe((0, 0, -.12), (0, 0, .16), [(0, 0), (.4, .15), (1, 0)], 4, 'vein')

base = gdd('spaceView.rockSize')
for i, kind in enumerate(SHAPES):
    for rich in (1, 1.5, 2):
        size = int(base * rich)
        draw('rock_%s_%d' % (kind, size), 'rock', rock(kind, size, 11 + 7 * i + size), allow_clip=True)   # lumps and veins grown together
for kind, size, sc, seed in (('a', 1.2, (1, .8, .7), 3), ('b', 3, (1.2, .8, .55), 5), ('c', 5.5, (1, .9, .5), 9)):
    draw('stone_' + kind, 'stone', stone(size, seed, sc))
draw('piece_ore', 'piece', piece)
