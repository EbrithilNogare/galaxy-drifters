# Rocks: ore rocks, plain stones, ore pieces (docs/design/11-models.md -> Rocks and ore). 1 unit = 1 grid cell.
# Ore rocks: one look per tier (decisions.md 2026-12-16), ore_<look>_<cells> in 2 / 3 / 4 cells: tier 1 cubic, 2 nodes, 3 crust,
# 4 basalt, 5 cracks (data/resources.json `look`). Ore faces use `vein`, `vein_hot` and `vein_dark`; the game sets the mineral colours.
# The camera is about 24 degrees off straight down, so the lumps are domes cut flat a little under their middle: the budget goes on top.
import math, random
import bmesh
from mathutils import Vector, Matrix
from catalog import draw

def lump(b, c, r, scale, seed, mats=('rock', 'rock_dark', 'rock_light')):
    """A faceted plain stone at c, radius r. mats: body, underside, a few light faces (aliens.py paints Wenna rocks with it)."""
    rnd = random.Random(seed * 7 + 1)
    b.smooth = 0                      # nature is faceted (11-models.md): a lump keeps its flat faces, smooth by angle would make it a blob
    b.ico(2, r, lambda ctr, n, i: mats[1] if n.z < -.2 else (mats[2] if rnd.random() < .12 else mats[0]), jitter=.18, scale=scale, seed=seed, center=c)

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
        b.panels = 1.0                                        # a block's big top is one shade, never a smoky fade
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

# ---- shared: a bmesh lump into the builder, crack lines in the plan
def add_bm(b, p, matf):
    """Every face of bmesh p into builder b; matf(centre, normal, i) -> material, None drops the face. Frees p."""
    p.normal_update(); p.verts.index_update(); base = len(b.v)
    for v in p.verts: b.vert(v.co)
    for i, f in enumerate(p.faces):
        m = matf(f.calc_center_median(), f.normal, i)
        if m: b.face([base + v.index for v in f.verts], m)
    p.free()

def split4(p):
    """Every triangle into four by its edge midpoints (flat facets stay flat). Frees p, returns the new bmesh."""
    q = bmesh.new(); vs = [q.verts.new(v.co) for v in p.verts]; mid = {}
    p.verts.index_update()
    def m(a, b):
        k = (min(a.index, b.index), max(a.index, b.index))
        if k not in mid: mid[k] = q.verts.new((a.co + b.co) / 2)
        return mid[k]
    for f in p.faces:
        a, b, c = f.verts; ab, bc, ca = m(a, b), m(b, c), m(c, a); A, B, C = vs[a.index], vs[b.index], vs[c.index]
        for t in ((A, ab, ca), (ab, B, bc), (ca, bc, C), (ab, bc, ca)): q.faces.new(t)
    p.free(); return q

def dome(rad, sc, jit, seed, sub=2, fine=2, cut=-.05):
    """A jittered icosphere lump (Blender's subdivisions: 1 = the 20-face icosahedron), its faces split in four `fine` times (flat facets stay flat), cut flat at cut x its height and closed."""
    rnd = random.Random(seed); p = bmesh.new()
    bmesh.ops.create_icosphere(p, subdivisions=sub, radius=rad)
    for v in p.verts:
        k = 1 + rnd.uniform(-jit, jit); v.co = Vector((v.co.x * k * sc[0], v.co.y * k * sc[1], v.co.z * k * sc[2]))
    for _ in range(fine): p = split4(p)
    bmesh.ops.bisect_plane(p, geom=p.verts[:] + p.edges[:] + p.faces[:], dist=1e-5, plane_co=(0, 0, cut * rad * sc[2]), plane_no=(0, 0, 1), clear_inner=True)
    bmesh.ops.holes_fill(p, edges=[e for e in p.edges if e.is_boundary], sides=0)
    return p

def crack_paths(rnd, s, n=4):
    """Branching crack lines in the plan, out from near the middle: [(a, b, width, hot)] (hot = the first piece of each arm)."""
    segs = []; c0 = Vector((rnd.uniform(-.1, .1) * s, rnd.uniform(-.1, .1) * s))
    def branch(p, ang, L, w, depth):
        for k in range(4):
            ang += rnd.uniform(-.45, .45)
            q = p + Vector((math.cos(ang), math.sin(ang))) * L / 4
            segs.append((p.copy(), q.copy(), w * (1 - .18 * k), depth == 0 and k == 0))
            if depth == 0 and k in (1, 2) and rnd.random() < .7:
                branch(q, ang + rnd.choice((-1, 1)) * rnd.uniform(.6, 1.1), L * .45, w * .7, 1)
            p = q
    a0 = rnd.uniform(0, 6.3)
    for k in range(n): branch(c0, a0 + 2 * math.pi * k / n + rnd.uniform(-.35, .35), .62 * s, .06 * s, 0)
    return segs

def segdist(p, a, b):
    ab = b - a; t = max(0, min(1, (p - a).dot(ab) / max(ab.length_squared, 1e-9))); return (p - (a + ab * t)).length

def crack_mat(segs, seed, core=.45, edge=.9, hot=True):
    """Material by distance to the nearest crack (in crack widths): ore core (hot on the first pieces), dark ore edge, else rock."""
    def f(c, n, i):
        if n.z < -.25: return 'rock_dark'
        q = Vector((c.x, c.y)); d, h = min((segdist(q, a, b2) / w, ht) for a, b2, w, ht in segs)
        if d < core: return 'vein_hot' if h and hot else 'vein'
        if d < edge: return 'vein_dark'
        return 'rock_light' if hash((round(n.x, 2), round(n.y, 2), seed)) % 9 == 0 else 'rock'   # by facet: a split facet stays one face
    return f

SC = (1, .95, .66)      # a lump: as wide as it is long, two thirds as tall
def topz(rad, x, y):
    return rad * SC[2] * math.sqrt(max(0, 1 - (x / (rad * SC[0])) ** 2 - (y / (rad * SC[1])) ** 2))

def nugget(b, c, size, rnd):
    """An eight-sided ore crystal (an octahedron), a little tall and uneven, its top faces hot."""
    M = Matrix.Translation(c) @ Matrix.Rotation(rnd.uniform(0, 6.3), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-.5, .5), 4, 'X')
    pts = [(1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0), (0, 0, 1.4), (0, 0, -1)]
    v = [b.vert(M @ Vector([x * size * rnd.uniform(.8, 1.2) for x in p])) for p in pts]
    for i in range(4):
        j = (i + 1) % 4
        b.face((v[i], v[j], v[4]), 'vein_hot' if i % 2 else 'vein'); b.face((v[j], v[i], v[5]), 'vein')

# ---- Glowing cracks (tier 5) and Crack nodes (tier 2): a lump split by branching glowing cracks. Tier 5: five wide arms burning hot
# near the middle; tier 2: four thin cracks, never hot, with ore crystals bulging where they meet.
def cracks(size, seed, nodes=False):
    def f(b):
        b.smooth = 0
        rnd = random.Random(seed); segs = crack_paths(rnd, size, 4 if nodes else 5); rad = size / 2
        add_bm(b, dome(rad, SC, .2, seed), crack_mat(segs, seed, *((.35, .7, False) if nodes else (.55, 1.05, True))))
        top = rad * SC[2]
        if nodes:
            pts = [segs[0][0]] + [b2 for k, (a, b2, w, h) in enumerate(segs) if k % 4 in (1, 2)]   # the middle and every bend: up to six crystals
            for q in pts[:6]:
                z = topz(rad, q.x, q.y)
                if z > .05 * size: nugget(b, (q.x, q.y, z - .01 * size), size * rnd.uniform(.12, .14), rnd); top = max(top, z + size * .18)
        b.anchor('pickup', (0, 0, top))
    return f

# ---- Crackle crust (tier 3): the rock skin split into plates that sit a little off a glowing ore core, light in every gap.
def crust(size, seed, plates=16):
    def f(b):
        b.smooth = 0
        rnd = random.Random(seed); rad = size / 2
        add_bm(b, dome(rad * .97, SC, 0, seed, fine=0, cut=-.26), lambda c, n, i: 'rock_dark' if n.z < -.9 else ('vein_hot' if n.z > .5 else 'vein'))
        seeds = [Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(.1, 1))).normalized() for _ in range(plates)] + [Vector((0, 0, -1))]
        p = bmesh.new(); bmesh.ops.create_icosphere(p, subdivisions=3, radius=rad)
        jr = random.Random(seed + 2)
        for v in p.verts:
            k = 1 + jr.uniform(-.06, .06); v.co = Vector((v.co.x * k * SC[0], v.co.y * k * SC[1], v.co.z * k * SC[2]))
        groups = {}
        for fa in p.faces:
            if fa.calc_center_median().z < -.25 * rad * SC[2]: continue          # under the rock: never seen from the game camera
            c = fa.calc_center_median().normalized(); groups.setdefault(max(range(len(seeds)), key=lambda k: c.dot(seeds[k])), []).append(fa)
        rm = random.Random(seed + 3); start = len(b.f)
        for g, fs in groups.items():
            vs = {v for fa in fs for v in fa.verts}; cen = sum((v.co for v in vs), Vector()) / len(vs)
            off = seeds[g] * .03 * size; idx = {}
            for v in vs: idx[v] = b.vert(cen + (v.co - cen) * .9 + off)
            for fa in fs:
                n = fa.normal
                m = 'rock_dark' if n.z < -.2 else ('rock_light' if rm.random() < .12 else 'rock')
                b.face([idx[v] for v in fa.verts], m)
        b.outward(start)               # the plates are open shells: every face looks away from the middle
        p.free()
        b.anchor('pickup', (0, 0, rad * SC[2] * 1.06))
    return f

# ---- Basalt columns (tier 4): packed hexagonal columns, tallest in the middle, a quarter of them ore with glowing tops.
def basalt(size, seed):
    def f(b):
        b.smooth = 0
        rnd = random.Random(seed); d = .145 * size; cols = []
        for j in range(-4, 5):
            for i in range(-4, 5):
                x, y = (i + (j % 2) * .5) * d, j * d * .866
                q = (x / (.5 * size)) ** 2 + (y / (.42 * size)) ** 2
                if q < 1: cols.append((x, y, q))
        ore = set(rnd.sample(range(len(cols)), max(3, len(cols) // 4)))
        top = 0
        for n, (x, y, q) in enumerate(cols):
            h = (.08 + .32 * math.sqrt(1 - q)) * size * rnd.uniform(.75, 1.1)
            if n in ore: column(b, x, y, d * .5, -.12 * size, h + .06 * size, .015 * size, lambda i: 'vein' if i % 2 else 'vein_dark', 'vein_hot')
            else: column(b, x, y, d * .52, -.12 * size, h, .012 * size, lambda i: 'rock' if i % 3 else 'rock_dark', 'rock_light' if rnd.random() < .3 else 'rock')
            top = max(top, h + .06 * size)
        b.anchor('pickup', (0, 0, top))
    return f

def column(b, x, y, r, z0, z1, inset, side, top):
    """One hexagonal column, its top a little smaller (sloped sides); side(i) paints side i."""
    ang = [math.pi / 6 + k * math.pi / 3 for k in range(6)]
    lo = [b.vert((x + r * math.cos(a), y + r * math.sin(a), z0)) for a in ang]
    hi = [b.vert((x + (r - inset) * math.cos(a), y + (r - inset) * math.sin(a), z1)) for a in ang]
    b.face(lo[::-1], 'rock_dark'); b.face(hi, top)
    for i in range(6):
        j = (i + 1) % 6; b.face((lo[i], lo[j], hi[j], hi[i]), side(i))

for size, seed in ((2, 52), (3, 61), (4, 77)):
    draw('ore_nodes_%d' % size, 'rock', cracks(size, seed, nodes=True), allow_clip=True)    # nuggets sunk into the lump
    draw('ore_crust_%d' % size, 'rock', crust(size, seed))
    draw('ore_basalt_%d' % size, 'rock', basalt(size, seed + 3), allow_clip=True)           # columns packed into each other
    draw('ore_cracks_%d' % size, 'rock', cracks(size, seed + 5))

def stone(size, seed, scale):
    return lambda b: lump(b, (0, 0, 0), size / 2, scale, seed)

def piece(b):
    b.lathe((0, 0, -.12), (0, 0, .16), [(0, 0), (.4, .15), (1, 0)], 4, 'vein')

for kind, size, sc, seed in (('a', 1.2, (1, .8, .7), 3), ('b', 3, (1.2, .8, .55), 5), ('c', 5.5, (1, .9, .5), 9)):
    draw('stone_' + kind, 'stone', stone(size, seed, sc))
draw('piece_ore', 'piece', piece)
