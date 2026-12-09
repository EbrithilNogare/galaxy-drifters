# Ore rock options for the user to pick from (board task ore-look): 25 looks, each in a game scene (game camera, Nano,
# Mid Transporter, Max Fighter) and as a close-up; then one look in every asteroid mineral. Delete this file and
# ore_sheet.py once the pick is built into rocks.py.
# blender -b --factory-startup -P ore_options.py -- <out dir> all [1,2,..]   -> v01..v25 (iron, cryonite, aurelite)
# blender -b --factory-startup -P ore_options.py -- <out dir> colors <n>     -> look n in every asteroid mineral (c01..c10)
# blender -b --factory-startup -P ore_options.py -- <out dir> board [mineral] -> all 25 looks in one scene beside the ships
# blender -b --factory-startup -P ore_options.py -- <out dir> cards           -> one picture per look; then
#     python3 ore_sheet.py <out dir> ../../../design/ore-rank/rocks cards
# python3 ore_sheet.py <out dir> <sheet.png> "<title>"                       -> design/renders/variants/ore-*.webp
import sys, os, math, random, json
import bpy, bmesh
from mathutils import Vector, Matrix
BL = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, BL)
import kit, ships, fleet, shipkit

args = sys.argv[sys.argv.index('--') + 1:]
OUT, MODE = args[0], args[1]
os.makedirs(OUT, exist_ok=True)

# ------------------------------------------------------------------ mesh builder
class R:
    def __init__(s):
        s.bm = bmesh.new(); s.mats = []
    def mi(s, n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    def add(s, p, M=Matrix.Identity(4)):
        vmap = {}
        for v in p.verts: vmap[v] = s.bm.verts.new(M @ v.co)
        for f in p.faces:
            try:
                nf = s.bm.faces.new([vmap[v] for v in f.verts]); nf.material_index = f.material_index
            except ValueError: pass
        p.free()
    def build(s, name):
        me = bpy.data.meshes.new(name); s.bm.normal_update(); s.bm.to_mesh(me); s.bm.free()
        for n in s.mats: me.materials.append(kit.MATS[n] if n in kit.MATS else bpy.data.materials[n])
        ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
        return ob

def paint(r, p, f):
    p.normal_update(); p.faces.ensure_lookup_table()
    for i, fa in enumerate(p.faces):
        m = f(fa.calc_center_median(), fa.normal, i)
        if m: fa.material_index = r.mi(m)

def ico(sub, rad, sc=(1, 1, 1), jit=0.0, seed=1, fine=0):
    rnd = random.Random(seed); p = bmesh.new()
    bmesh.ops.create_icosphere(p, subdivisions=sub, radius=rad)
    for v in p.verts:
        k = 1 + rnd.uniform(-jit, jit)
        v.co = Vector((v.co.x * k * sc[0], v.co.y * k * sc[1], v.co.z * k * sc[2]))
    if fine: bmesh.ops.subdivide_edges(p, edges=p.edges[:], cuts=fine, use_grid_fill=True)
    return p

def rockmat(rnd, vein=0.0, light=.12):
    def f(c, n, i):
        if vein and n.z > .1 and rnd.random() < vein: return 'vein'
        return 'rock_dark' if n.z < -.2 else ('rock_light' if rnd.random() < light else 'rock')
    return f

def lump(r, c, rad, sc, seed, sub=2, jit=.16, vein=0.0, fine=0, matf=None):
    p = ico(sub, rad, sc, jit, seed, fine)
    paint(r, p, matf or rockmat(random.Random(seed * 7 + 1), vein))
    r.add(p, Matrix.Translation(c))

def topz(rad, sc, x, y, c=(0, 0, 0)):
    q = 1 - ((x - c[0]) / (rad * sc[0])) ** 2 - ((y - c[1]) / (rad * sc[1])) ** 2
    return c[2] + rad * sc[2] * math.sqrt(max(0, q))

def frame(d):
    d = Vector(d).normalized(); u = d.orthogonal().normalized(); return d, u, d.cross(u)

def crystal(r, base, d, L, rad, segs=5, mats=('vein', 'vein', 'vein_hot'), bury=.2, twist=0.0, bi=False):
    """A prism with a pointed tip (bi: pointed both ends) from base along d."""
    d, u, w = frame(d); base = Vector(base); p = bmesh.new()
    def ring(t, rr):
        return [p.verts.new(base + d * (t * L) + (u * math.cos(twist + 2 * math.pi * i / segs) + w * math.sin(twist + 2 * math.pi * i / segs)) * rr) for i in range(segs)]
    if bi:
        a = p.verts.new(base - d * (L * .3)); r0 = ring(0, rad); r1 = ring(.6, rad * .9); b = p.verts.new(base + d * L)
    else:
        a = None; r0 = ring(-bury, rad * .75); r1 = ring(.68, rad); b = p.verts.new(base + d * L)
    for i in range(segs):
        j = (i + 1) % segs
        p.faces.new((r0[i], r0[j], r1[j], r1[i])).material_index = r.mi(mats[0] if i % 2 else mats[1])
        p.faces.new((r1[i], r1[j], b)).material_index = r.mi(mats[2])
        if a: p.faces.new((r0[j], r0[i], a)).material_index = r.mi(mats[1])
    if not a: p.faces.new(r0[::-1]).material_index = r.mi(mats[0])
    r.add(p)

def prism(r, pts, z0, z1, side, top, bottom='rock_dark', inset=0.0, M=Matrix.Identity(4)):
    p = bmesh.new()
    t = kit.offset_poly(pts, inset) if inset else pts
    a = [p.verts.new((x, y, z0)) for x, y in pts]; b = [p.verts.new((x, y, z1)) for x, y in t]
    n = len(pts)
    p.faces.new(a[::-1]).material_index = r.mi(bottom); p.faces.new(b).material_index = r.mi(top)
    for i in range(n):
        j = (i + 1) % n
        p.faces.new((a[i], a[j], b[j], b[i])).material_index = r.mi(side if isinstance(side, str) else side(i))
    r.add(p, M)

def blob(rnd, n, rad, sy=.85):
    out = []
    for k in range(n):
        a = 2 * math.pi * k / n + rnd.uniform(-.2, .2); q = rad * rnd.uniform(.8, 1.05)
        out.append((math.cos(a) * q, math.sin(a) * q * sy))
    return out

def octa(r, c, size, rnd, mat='vein', hot='vein_hot'):
    p = ico(0, size, (1, 1, 1.3), .25, rnd.randint(0, 999))
    M = Matrix.Translation(c) @ Matrix.Rotation(rnd.uniform(0, 6.3), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-.5, .5), 4, 'X')
    paint(r, p, lambda c_, n, i: hot if n.z > .5 else mat)
    r.add(p, M)

def cut_half(p, co, no):
    bmesh.ops.bisect_plane(p, geom=p.verts[:] + p.edges[:] + p.faces[:], dist=1e-5, plane_co=co, plane_no=no, clear_outer=True)
    edges = [e for e in p.edges if e.is_boundary]
    f = bmesh.ops.holes_fill(p, edges=edges, sides=0)['faces']
    return f

# ------------------------------------------------------------------ the 25 designs. s = cells across, sd = seed
def v01(r, s, sd):   # crystal crown: the rule today
    rnd = random.Random(sd); sc = (1, .92, .62); rad = s / 2
    lump(r, (0, 0, 0), rad, sc, sd, vein=.12 + .04 * s)
    for k in range({2: 3, 3: 5, 4: 7}[s]):
        a = rnd.uniform(0, 6.3); t = rnd.uniform(0, .45) * rad
        x, y = math.cos(a) * t, math.sin(a) * t * .9; z = topz(rad, sc, x, y) * .85
        for j in range(rnd.choice((2, 3, 3))):
            crystal(r, (x + rnd.uniform(-.04, .04) * s, y + rnd.uniform(-.04, .04) * s, z), (rnd.uniform(-.6, .6), rnd.uniform(-.6, .6), 1),
                    s * .45 * rnd.uniform(.35, .6), s * .45 * rnd.uniform(.06, .09), 4)

def crack_paths(rnd, s, n=4):
    """Branching crack lines in the plan: [(a, b, w, hot)]."""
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

def v02(r, s, sd):   # glowing cracks, like the pixel art
    rnd = random.Random(sd); segs = crack_paths(rnd, s)
    p = ico(2, s / 2, (1, .95, .66), .2, sd, fine=2)
    def f(c, n, i):
        if n.z < -.25: return 'rock_dark'
        q = Vector((c.x, c.y)); best = None
        for a, b, w, hot in segs:
            d = segdist(q, a, b) / w
            if best is None or d < best[0]: best = (d, hot)
        if best[0] < .45: return 'vein_hot' if best[1] else 'vein'
        if best[0] < .9: return 'vein_dark'
        return 'rock_light' if rnd.random() < .1 else 'rock'
    paint(r, p, f); r.add(p)

def v03(r, s, sd):   # split geode: two halves fallen open
    rnd = random.Random(sd)
    for k in (-1, 1):
        p = ico(2, s * .42, (1, .9, .8), .13, sd + k)
        paint(r, p, rockmat(random.Random(sd + k)))
        cap = cut_half(p, (0, 0, 0), (-k, 0, 0))
        for f in cap: f.material_index = r.mi('rock_light')
        ring = bmesh.ops.inset_region(p, faces=cap, thickness=.05 * s, depth=0)['faces']
        ring2 = bmesh.ops.inset_region(p, faces=cap, thickness=.05 * s, depth=0)['faces']
        for f in ring2: f.material_index = r.mi('vein_dark')
        walls = bmesh.ops.inset_region(p, faces=cap, thickness=.02 * s, depth=-.1 * s)['faces']
        for f in walls: f.material_index = r.mi('vein')
        for f in cap: f.material_index = r.mi('vein_hot')
        M = Matrix.Translation((k * .3 * s, 0, -.05 * s)) @ Matrix.Rotation(k * math.radians(58), 4, 'Y')
        r.add(p, M)

def v04(r, s, sd):   # glowing core behind a broken top
    rnd = random.Random(sd); rad = s / 2
    p = ico(2, rad, (1, .95, .72), .15, sd)
    rm = rockmat(rnd)
    kill = [f for f in p.faces if f.normal.z > .55 and f.calc_center_median().z > rad * .45 and abs(f.calc_center_median().x + .1 * s) < .3 * s]
    bmesh.ops.delete(p, geom=kill, context='FACES')
    edge = {v for e in p.edges if e.is_boundary for v in e.verts}
    paint(r, p, lambda c, n, i: 'rock_light' if any(v in edge for v in p.faces[i].verts) else rm(c, n, i))
    r.add(p)
    q = ico(1, .36 * s, (1, .95, .85), .2, sd + 3)
    paint(r, q, lambda c, n, i: 'vein_hot' if n.z > .55 else ('vein' if n.z > -.2 else 'vein_dark'))
    r.add(q, Matrix.Translation((-.1 * s, 0, .02 * s)))

def v05(r, s, sd):   # strata: rock and ore in layers, a contour map from above
    rnd = random.Random(sd); pts = blob(rnd, 9, s / 2)
    M = Matrix.Rotation(math.radians(9), 4, 'X') @ Matrix.Rotation(math.radians(-6), 4, 'Y')
    z = -.16 * s; ins = 0
    for h, kind, grow in ((.12, 'rock', .07), (.04, 'ore', .02), (.09, 'rock', .07), (.035, 'ore', .02), (.08, 'rock', .1)):
        sh = Matrix.Translation((rnd.uniform(-.03, .03) * s, rnd.uniform(-.03, .03) * s, 0))
        P = kit.offset_poly(pts, ins * s) if ins else pts
        if kind == 'ore': prism(r, P, z, z + h * s, 'vein', 'vein_hot', 'vein_dark', M=M @ sh)
        else: prism(r, P, z, z + h * s, 'rock', 'rock_light' if z > 0 else 'rock', 'rock_dark', inset=.03 * s, M=M @ sh)
        z += h * s; ins += grow

def v06(r, s, sd):   # urchin: long crystals all round a small core
    rnd = random.Random(sd)
    lump(r, (0, 0, 0), .2 * s, (1, 1, .8), sd, sub=1, jit=.2)
    n = 9; a0 = rnd.uniform(0, 6.3)
    for k in range(n):
        a = a0 + 2 * math.pi * k / n + rnd.uniform(-.25, .25); el = rnd.uniform(.1, .7)
        d = (math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el))
        crystal(r, Vector(d) * .1 * s, d, s * rnd.uniform(.3, .42), .055 * s, 4)

def v07(r, s, sd):   # studded: ore nuggets half buried all over
    rnd = random.Random(sd); sc = (1, .9, .62); rad = s / 2
    lump(r, (0, 0, 0), rad, sc, sd)
    for k in range(8 + 4 * s):
        a = rnd.uniform(0, 6.3); t = math.sqrt(rnd.random()) * .82 * rad
        x, y = math.cos(a) * t, math.sin(a) * t * .9
        octa(r, (x, y, topz(rad, sc, x, y) - .01 * s), s * rnd.uniform(.045, .085), rnd)

def v08(r, s, sd):   # basalt columns, some of them ore
    rnd = random.Random(sd); d = .16 * s; rows = []
    for j in range(-4, 5):
        for i in range(-4, 5):
            x, y = (i + (j % 2) * .5) * d, j * d * .866
            q = (x / (.5 * s)) ** 2 + (y / (.42 * s)) ** 2
            if q < 1: rows.append((x, y, q))
    ore = set(rnd.sample(range(len(rows)), max(3, len(rows) // 4)))
    hexa = lambda x, y, rr: [(x + rr * math.cos(math.pi / 6 + k * math.pi / 3), y + rr * math.sin(math.pi / 6 + k * math.pi / 3)) for k in range(6)]
    for n, (x, y, q) in enumerate(rows):
        h = (.08 + .32 * math.sqrt(1 - q)) * s * rnd.uniform(.75, 1.1)
        if n in ore: prism(r, hexa(x, y, d * .5), -.12 * s, h + .06 * s, lambda i: 'vein' if i % 2 else 'vein_dark', 'vein_hot', inset=.015 * s)
        else: prism(r, hexa(x, y, d * .52), -.12 * s, h, lambda i: 'rock' if i % 3 else 'rock_dark', 'rock_light' if rnd.random() < .3 else 'rock', inset=.012 * s)

def v09(r, s, sd):   # a floating ore crystal with rock chunks held round it
    rnd = random.Random(sd)
    crystal(r, (0, 0, .05 * s), (.35, .2, 1), .32 * s, .12 * s, 5, bi=True)
    for k in range(7):
        a = 2 * math.pi * k / 7 + rnd.uniform(-.3, .3); q = rnd.uniform(.32, .45) * s
        lump(r, (math.cos(a) * q, math.sin(a) * q * .85, rnd.uniform(-.06, .04) * s), rnd.uniform(.06, .12) * s, (1, .9, .75), sd + k, sub=1, jit=.25)
    for k in range(4):
        a = rnd.uniform(0, 6.3); octa(r, (math.cos(a) * .22 * s, math.sin(a) * .2 * s, .0), .025 * s, rnd)

def v10(r, s, sd):   # cracked shell: rock plates drift off a glowing core
    rnd = random.Random(sd); rad = s / 2; sc = (1, .95, .7)
    q = ico(1, rad * .86, sc, .1, sd + 2)
    paint(r, q, lambda c, n, i: 'vein_hot' if n.z > .6 else ('vein' if n.z > -.3 else 'vein_dark')); r.add(q)
    seeds = [Vector((math.cos(a), math.sin(a), .25)).normalized() for a in [rnd.uniform(0, 6.3) + 2 * math.pi * k / 5 for k in range(5)]] + [Vector((0, 0, 1)), Vector((0, 0, -1))]
    p = ico(2, rad, sc, .08, sd); p.normal_update()
    groups = {}
    for f in p.faces:
        c = f.calc_center_median(); g = max(range(len(seeds)), key=lambda k: c.normalized().dot(seeds[k]))
        groups.setdefault(g, []).append(f)
    rm = rockmat(rnd)
    for g, fs in groups.items():
        piece = bmesh.new(); vm = {}
        for f in fs:
            vs = []
            for v in f.verts:
                if v not in vm: vm[v] = piece.verts.new(v.co)
                vs.append(vm[v])
            nf = piece.faces.new(vs)
        paint(r, piece, rm)
        r.add(piece, Matrix.Translation(seeds[g] * Vector((.08 * s, .08 * s, .05 * s))))

def v11(r, s, sd):   # spine: a ridge of ore blades along the back
    rnd = random.Random(sd); rad = .4 * s; sc = (1.25, .72, .62)
    lump(r, (0, 0, 0), rad, sc, sd, vein=.06)
    n = 6
    for k in range(n):
        t = (k + .5) / n * 2 - 1; x = t * .38 * s; y = .02 * s * math.sin(k * 1.7)
        h = (.3 - .14 * abs(t)) * s * rnd.uniform(.85, 1.1); z0 = topz(rad, sc, x, y) - .05 * s
        L = .1 * s; th = .035 * s; lean = rnd.uniform(-.04, .04) * s
        pts = [(x - L, y), (x + L * .6, y), (x + L * .2 + lean, y)]
        p = bmesh.new()
        a = [p.verts.new((x - L, y - th, z0)), p.verts.new((x + L * .6, y - th, z0)), p.verts.new((x + lean, y, z0 + h)),
             p.verts.new((x - L, y + th, z0)), p.verts.new((x + L * .6, y + th, z0))]
        for fv, m in (((0, 1, 2), 'vein'), ((4, 3, 2), 'vein'), ((1, 4, 2), 'vein_hot'), ((3, 0, 2), 'vein_hot'), ((0, 3, 4, 1), 'vein_dark')):
            p.faces.new([a[i] for i in fv]).material_index = r.mi(m)
        r.add(p)

def cut_cap(r, p, z, band, s):
    cap = cut_half(p, (0, 0, z), (0, 0, 1))
    for f in cap: f.material_index = r.mi('rock_light')
    bmesh.ops.inset_region(p, faces=cap, thickness=.03 * s, depth=0)
    geom = cap + list({e for f in cap for e in f.edges}) + list({v for f in cap for v in f.verts})
    d = Vector((math.cos(band[0]), math.sin(band[0]), 0))
    for off in (band[1] - band[2], band[1] + band[2]):
        res = bmesh.ops.bisect_plane(p, geom=geom, dist=1e-5, plane_co=d * off, plane_no=d)
        geom = [g for g in res['geom'] if isinstance(g, (bmesh.types.BMFace, bmesh.types.BMEdge, bmesh.types.BMVert))]
    for f in p.faces:
        c = f.calc_center_median()
        if abs(c.z - z) < 1e-3 and abs(f.normal.z) > .99 and abs(c.dot(d) - band[1]) < band[2]: f.material_index = r.mi('vein_hot')

def v12(r, s, sd):   # quarry steps: machine-cut flats show the ore seam
    rnd = random.Random(sd); band = (rnd.uniform(0, 3), 0, .07 * s)
    p = ico(2, s / 2, (1, .92, .66), .12, sd); paint(r, p, rockmat(rnd, .04)); cut_cap(r, p, .1 * s, band, s); r.add(p)
    q = ico(2, .26 * s, (1, .9, 1), .12, sd + 1); paint(r, q, rockmat(rnd)); cut_cap(r, q, .08 * s, (band[0], .0, .07 * s), s)
    r.add(q, Matrix.Translation((-.13 * s * math.sin(band[0]), .13 * s * math.cos(band[0]), .1 * s)))

def v13(r, s, sd):   # one giant crystal stuck through the rock
    rnd = random.Random(sd); rad = .42 * s; sc = (1, .9, .6)
    lump(r, (-.08 * s, 0, 0), rad, sc, sd)
    crystal(r, (-.05 * s, -.02 * s, .05 * s), (1, .25, .75), .62 * s, .13 * s, 6, bury=.25, twist=.3)
    crystal(r, (-.15 * s, .05 * s, .05 * s), (.4, 1, .7), .3 * s, .06 * s, 5)
    crystal(r, (-.1 * s, -.05 * s, .06 * s), (-.3, -1, .9), .22 * s, .05 * s, 5)

def v14(r, s, sd):   # flat floe with an ore mosaic on top
    rnd = random.Random(sd); pts = blob(rnd, 10, s / 2, .8)
    p = bmesh.new(); z0, z1 = -.12 * s, .07 * s
    a = [p.verts.new((x, y, z0)) for x, y in pts]
    t = kit.offset_poly(pts, .05 * s); b = [p.verts.new((x, y, z1)) for x, y in t]
    n = len(pts); p.faces.new(a[::-1]).material_index = r.mi('rock_dark')
    top = p.faces.new(b); top.material_index = r.mi('rock')
    for i in range(n):
        j = (i + 1) % n; p.faces.new((a[i], a[j], b[j], b[i])).material_index = r.mi('rock' if i % 2 else 'rock_dark')
    tf = bmesh.ops.triangulate(p, faces=[top])['faces']
    bmesh.ops.subdivide_edges(p, edges=list({e for f in tf for e in f.edges}), cuts=2, use_grid_fill=True)
    for v in p.verts:
        if v.co.z > z1 - 1e-4: v.co.z += rnd.uniform(-.015, .03) * s
    blobs = [Vector((rnd.uniform(-.3, .3) * s, rnd.uniform(-.25, .25) * s)) for _ in range(3)]
    p.normal_update(); p.faces.ensure_lookup_table()
    for f in p.faces:
        c = f.calc_center_median()
        if c.z > z1 - .03 * s and f.normal.z > .5:
            d = min((Vector((c.x, c.y)) - q).length for q in blobs) / s
            f.material_index = r.mi('vein_hot' if d < .06 else 'vein' if d < .12 else 'vein_dark' if d < .15 else ('rock_light' if rnd.random() < .25 else 'rock'))
    r.add(p)

def v15(r, s, sd):   # a band of ore wrapped round the rock
    rnd = random.Random(sd); n0 = Vector((rnd.uniform(-.5, .5), rnd.uniform(-.5, .5), 1)).normalized()
    p = ico(2, s / 2, (1, .92, .66), .18, sd, fine=1)
    def f(c, n, i):
        d = abs(c.dot(n0) - .05 * s) / s
        if d < .025: return 'vein_hot'
        if d < .065: return 'vein'
        if d < .085: return 'vein_dark'
        return 'rock_dark' if n.z < -.2 else ('rock_light' if rnd.random() < .1 else 'rock')
    paint(r, p, f); r.add(p)

def v16(r, s, sd):   # ring rock with ore grown in the hole
    rnd = random.Random(sd); M, m = 7, 5; R0, r0 = .33 * s, .16 * s
    p = bmesh.new(); vs = []
    for i in range(M):
        a = 2 * math.pi * i / M; row = []
        for j in range(m):
            b = 2 * math.pi * j / m; k = 1 + rnd.uniform(-.18, .18)
            rr = R0 + r0 * k * math.cos(b)
            row.append(p.verts.new((rr * math.cos(a), rr * math.sin(a) * .9, r0 * k * math.sin(b) * .75)))
        vs.append(row)
    for i in range(M):
        for j in range(m):
            p.faces.new((vs[i][j], vs[(i + 1) % M][j], vs[(i + 1) % M][(j + 1) % m], vs[i][(j + 1) % m]))
    bmesh.ops.triangulate(p, faces=p.faces[:])
    paint(r, p, rockmat(rnd)); r.add(p)
    for k in range(5):
        crystal(r, (rnd.uniform(-.05, .05) * s, rnd.uniform(-.05, .05) * s, -.08 * s), (rnd.uniform(-.5, .5), rnd.uniform(-.5, .5), 1), rnd.uniform(.18, .28) * s, .05 * s, 4)

def v17(r, s, sd):   # skewered: two long crystals right through
    rnd = random.Random(sd)
    lump(r, (0, 0, 0), .38 * s, (1, .9, .68), sd)
    crystal(r, (-.05 * s, 0, .1 * s), (1, .3, .3), .62 * s, .075 * s, 5, bi=True)
    crystal(r, (.05 * s, -.08 * s, .1 * s), (-.35, 1, .35), .55 * s, .065 * s, 5, bi=True)

def v18(r, s, sd):   # cubic habit: intergrown blocks, some of them ore
    rnd = random.Random(sd)
    for k in range(11):
        a = rnd.uniform(0, 6.3); t = math.sqrt(rnd.random()) * .3 * s; e = rnd.uniform(.14, .3) * s * (1.2 - t / s)
        x, y = math.cos(a) * t, math.sin(a) * t * .85; ore = k % 3 == 0
        M = Matrix.Translation((x, y, .12 * s - t * .5)) @ Matrix.Rotation(rnd.uniform(0, 6.3), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-.5, .5), 4, 'X') @ Matrix.Rotation(rnd.uniform(-.5, .5), 4, 'Y')
        sq = [(-e / 2, -e / 2), (e / 2, -e / 2), (e / 2, e / 2), (-e / 2, e / 2)]
        if ore: prism(r, sq, -e / 2, e / 2, lambda i: 'vein' if i % 2 else 'vein_dark', 'vein_hot', 'vein_dark', M=M)
        else: prism(r, sq, -e / 2, e / 2, lambda i: 'rock' if i % 2 else 'rock_dark', 'rock_light' if k % 2 else 'rock', M=M)

def v19(r, s, sd):   # a dust ring of ore specks round a plain rock
    rnd = random.Random(sd)
    lump(r, (0, 0, 0), .36 * s, (1, .92, .65), sd, vein=.06)
    M = Matrix.Rotation(math.radians(14), 4, 'X') @ Matrix.Rotation(math.radians(-8), 4, 'Y')
    for k in range(10 + 6 * s):
        a = rnd.uniform(0, 6.3); q = rnd.uniform(.44, .58) * s
        octa(r, M @ Vector((math.cos(a) * q, math.sin(a) * q * .9, rnd.uniform(-.02, .02) * s)), s * rnd.uniform(.018, .035), rnd, 'vein_hot', 'vein_hot')

def v20(r, s, sd):   # glowing pools in craters on top
    rnd = random.Random(sd); rad = s / 2; sc = (1, .92, .62)
    p = ico(2, rad, sc, .15, sd, fine=2)
    pools = []
    for k in range(3):
        a = rnd.uniform(0, 6.3) + k * 2.1; t = rnd.uniform(.1, .28) * s
        pools.append((Vector((math.cos(a) * t, math.sin(a) * t * .9)), rnd.uniform(.09, .14) * s))
    lvl = {}
    for v in p.verts:
        for c, pr in pools:
            if v.co.z > 0 and (Vector((v.co.x, v.co.y)) - c).length < pr:
                v.co.z = min(v.co.z, topz(rad, sc, c.x, c.y) - .07 * s)
    def f(c, n, i):
        for q, pr in pools:
            d = (Vector((c.x, c.y)) - q).length / pr
            if d < 1 and n.z > .9: return 'vein_hot' if d < .45 else 'vein'
            if d < 1.15 and c.z > 0: return 'rock_light'
        return 'rock_dark' if n.z < -.2 else ('rock_light' if rnd.random() < .08 else 'rock')
    paint(r, p, f); r.add(p)

def v21(r, s, sd):   # open druse: a bowl of rock lined with crystals
    rnd = random.Random(sd); od = Vector((0, -.4, 1)).normalized(); rad = s / 2
    for k, (rr, lining) in enumerate(((rad, False), (rad * .86, True))):
        p = ico(2, rr, (1, .95, .8), .1, sd)
        kill = [f for f in p.faces if f.calc_center_median().normalized().dot(od) > .45]
        bmesh.ops.delete(p, geom=kill, context='FACES')
        if lining:
            bmesh.ops.reverse_faces(p, faces=p.faces[:]); paint(r, p, lambda c, n, i: 'vein_dark')
        else:
            edge = {v for e in p.edges if e.is_boundary for v in e.verts}; rm = rockmat(rnd)
            paint(r, p, lambda c, n, i: 'rock_light' if any(v in edge for v in p.faces[i].verts) else rm(c, n, i))
        r.add(p, Matrix.Translation((0, 0, -.12 * s)) @ Matrix.Scale(1, 4))
    for k in range(10 + 3 * s):
        while True:
            d = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
            if .3 < d.length < 1 and d.normalized().dot(od) < .2: break
        d.normalize(); base = Vector((d.x, d.y * .95, d.z * .8)) * rad * .84 + Vector((0, 0, -.12 * s))
        crystal(r, base, (od * .9 - d).normalized(), rnd.uniform(.12, .2) * s, .035 * s, 4)

def v22(r, s, sd):   # shattered: chunks drifting apart, ore on the broken faces
    rnd = random.Random(sd); n = 5; a0 = rnd.uniform(0, 6.3)
    for k in range(n):
        a = a0 + 2 * math.pi * k / n + rnd.uniform(-.2, .2); out = Vector((math.cos(a), math.sin(a), 0))
        c = out * .27 * s
        p = ico(1, rnd.uniform(.16, .21) * s, (1, .9, .7), .25, sd + k)
        def f(cc, nn, i, out=out):
            t = nn.dot(-out)
            if t > .75: return 'vein_hot'
            if t > .45: return 'vein'
            return 'rock_dark' if nn.z < -.2 else 'rock'
        paint(r, p, f); r.add(p, Matrix.Translation(c))
    octa(r, (0, 0, .03 * s), .07 * s, rnd)

def v23(r, s, sd):   # comet fan: crystals burst from one end only
    rnd = random.Random(sd); a = rnd.uniform(0, 6.3); d = Vector((math.cos(a), math.sin(a), 0))
    M = Matrix.Rotation(a, 4, 'Z')
    p = ico(2, .36 * s, (1.25, .8, .62), .15, sd); paint(r, p, rockmat(rnd, .05)); r.add(p, M @ Matrix.Translation((.12 * s, 0, 0)))
    for k in range(7):
        sp = (k - 3) / 3
        crystal(r, M @ Vector((-.2 * s, sp * .08 * s, .05 * s)), M.to_3x3() @ Vector((-1, sp * .9, .45 + rnd.uniform(-.15, .15))),
                rnd.uniform(.25, .42) * s * (1 - .3 * abs(sp)), .05 * s, 4)

def v24(r, s, sd):   # a cut gem of ore in a rock crust
    rnd = random.Random(sd)
    p = bmesh.new(); segs = 8; rows = [(-.2 * s, 0), (0, .38 * s), (.1 * s, .3 * s), (.16 * s, .2 * s)]
    rings = []
    for z, rr in rows:
        rings.append([p.verts.new((0, 0, z))] if rr == 0 else [p.verts.new((rr * math.cos(2 * math.pi * i / segs + .2), rr * math.sin(2 * math.pi * i / segs + .2) * .8, z)) for i in range(segs)])
    for k in range(len(rings) - 1):
        A, Bv = rings[k], rings[k + 1]
        for i in range(segs):
            j = (i + 1) % segs
            f = p.faces.new((A[0], Bv[j], Bv[i])) if len(A) == 1 else p.faces.new((A[i], A[j], Bv[j], Bv[i]))
            f.material_index = r.mi('vein_dark' if k == 0 else ('vein' if (i + k) % 2 else 'vein_dark'))
    p.faces.new(rings[-1]).material_index = r.mi('vein_hot'); r.add(p)
    for k in range(4):
        a = rnd.uniform(0, 6.3) + k * 1.6
        lump(r, (math.cos(a) * .3 * s, math.sin(a) * .25 * s, -.02 * s), rnd.uniform(.14, .2) * s, (1, .9, .75), sd + k, sub=1, jit=.25)

def v25(r, s, sd):   # drill holes: old core samples, glowing at the bottom
    rnd = random.Random(sd); rad = s / 2; sc = (1, .92, .62)
    lump(r, (0, 0, 0), rad, sc, sd, vein=.05)
    for k in range(2 + s // 2):
        a = rnd.uniform(0, 6.3) + k * 2.4; t = rnd.uniform(0, .25) * s
        x, y = math.cos(a) * t, math.sin(a) * t * .9; z = topz(rad, sc, x, y); hr = rnd.uniform(.05, .075) * s
        hexa = lambda rr: [(x + rr * math.cos(i * math.pi / 3), y + rr * math.sin(i * math.pi / 3)) for i in range(6)]
        prism(r, hexa(hr * 1.6), z - .08 * s, z + .015 * s, 'metal_dark', 'hazard', 'metal_dark')
        prism(r, hexa(hr), z - .02 * s, z + .02 * s, 'vein', 'vein_hot', 'vein')

VARIANTS = [
    ('Crystal crown', 'Lump, crystal clusters on top, ore faces on the slopes (the rule today)', v01),
    ('Glowing cracks', 'Blocky lump split by branching glowing cracks, hot in the middle (the pixel art)', v02),
    ('Split geode', 'Two halves fallen open, the cut faces show a ring and a glowing hollow', v03),
    ('Broken top', 'The top of the shell is broken off, a glowing ore core sits inside', v04),
    ('Strata', 'Stacked slabs, thin ore layers between them: glowing contour rings from above', v05),
    ('Urchin', 'A small core with long crystals all round: a star shape from above', v06),
    ('Studded', 'Ore nuggets half buried all over the lump', v07),
    ('Basalt columns', 'Hexagonal columns, a quarter of them ore with glowing tops', v08),
    ('Held crystal', 'A floating ore crystal with rock chunks orbiting it', v09),
    ('Cracked shell', 'Rock plates drift off a glowing core, light in the gaps', v10),
    ('Spine', 'Long rock with a ridge of ore blades along its back', v11),
    ('Quarry steps', 'Machine-cut flat steps, a glowing ore seam across the cuts', v12),
    ('Giant crystal', 'One huge hexagonal crystal stuck through the rock, two small ones', v13),
    ('Ore floe', 'A flat slab of rock, a mosaic of ore patches on its top', v14),
    ('Ore belt', 'A tilted band of ore wrapped round the lump', v15),
    ('Ring rock', 'A rock ring, ore crystals grow in the hole', v16),
    ('Skewered', 'Two long double-pointed crystals right through the rock', v17),
    ('Cubic', 'Intergrown blocks, every third one ore', v18),
    ('Dust ring', 'Plain rock with a ring of tiny glowing ore specks round it', v19),
    ('Glow pools', 'Craters on top filled flat with glowing ore', v20),
    ('Open druse', 'A rock bowl opened toward you, lined with crystals', v21),
    ('Shattered', 'Chunks drifting apart, the broken inner faces glow', v22),
    ('Comet fan', 'Crystals burst out of one end only, like a tail', v23),
    ('Cut gem', 'A big cut gem of ore with rock crust stuck on its sides', v24),
    ('Drill holes', 'Old drill collars in the rock, ore glowing at the bottom', v25),
]

# ------------------------------------------------------------------ scene
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
kit.materials()
MIN = [m for m in shipkit.gdd('resources') if m['src'] == 'asteroid']
def mix(c, t, k): a = [int(c[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(t[i:i + 2], 16) for i in (1, 3, 5)]; return '#' + ''.join('%02x' % round(x * (1 - k) + y * k) for x, y in zip(a, b))
def ore_mats(m):
    c = m['color']
    kit.mat('vein_' + m['id'], c, emit=.8); kit.mat('vein_hot_' + m['id'], mix(c, '#ffffff', .3), emit=1.0); kit.mat('vein_dark_' + m['id'], mix(c, '#000000', .5), emit=.3)
for m in MIN: ore_mats(m)
for k in ('vein', 'vein_hot', 'vein_dark'): kit.mat(k, '#ffffff', emit=1)

sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 20; sc.cycles.use_denoising = True
sc.cycles.max_bounces = 2; sc.cycles.diffuse_bounces = 1; sc.cycles.glossy_bounces = 1
sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w'); sc.world = w
try: w.use_nodes = True
except Exception: pass
w.node_tree.nodes['Background'].inputs[0].default_value = (*kit.lin('#07080b'), 1)
def sun(name, energy, rot, color):
    l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'SUN')); sc.collection.objects.link(l)
    l.data.energy = energy; l.data.color = color; l.rotation_euler = [math.radians(a) for a in rot]
sun('key', 3.2, (35, -25, 35), (1, .96, .9)); sun('fill', .9, (70, 30, 200), (.7, .8, 1)); sun('amb', .5, (0, 0, 0), (1, 1, 1))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(40); cam.data.clip_end = 5000
CAM = shipkit.gdd('art.camera')
def game_cam():
    cam.location = (0, -CAM['back'], CAM['height'])
    cam.rotation_euler = (Vector((0, 0, 0)) - cam.location).to_track_quat('-Z', 'Y').to_euler()

def place(obs, x, y, rz):
    for o in obs:
        if o.parent is None: o.matrix_world = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(rz), 4, 'Z') @ o.matrix_world
nano = ships.build('nano'); place([nano], 3, -2, -65)
mid = ships.build('midt'); place([mid], -10, -13, 25)
mf = [o for o in fleet.build('maxf') if o.name != 'maxf_detail']
for o in bpy.data.objects:
    if o.name == 'maxf_detail':
        for x in [o] + list(o.children_recursive): x.hide_render = True
place(mf, -27, 5, 10)
SHIPS = [o for o in bpy.data.objects]
for i, (sz, xy, sd) in enumerate(((1.4, (30, 12), 3), (3.2, (-2, 16), 5), (1.0, (12, -15), 8), (2.2, (40, -10), 4))):
    r = R(); lump(r, (0, 0, 0), sz / 2, (1, .85, .6), sd, sub=1, jit=.22, matf=lambda c, n, i: 'rock_plain_dark' if n.z < -.1 else 'rock_plain'); o = r.build('stone%d' % i); o.location = (*xy, 0)

ROCKS = [(4, (13, 4)), (3, (21, -5)), (2, (9, 11))]
INSET_AT = Vector((500, 0, 0))
def build_rocks(fn, minerals, seed):
    made = []
    for k, (size, (x, y)) in enumerate(ROCKS):
        r = R(); fn(r, size, seed + 13 * k); o = r.build('rock%d' % k)
        mid_ = minerals[k % len(minerals)]['id']
        for i, mt in enumerate(o.data.materials):
            if mt.name in ('vein', 'vein_hot', 'vein_dark'): o.data.materials[i] = kit.MATS[mt.name + '_' + mid_]
        o.location = (x, y, 0)
        o2 = o.copy(); o2.data = o.data; sc.collection.objects.link(o2)
        o2.location = INSET_AT + Vector(({4: 0, 3: 5, 2: 9.2}[size], {4: 0, 3: .3, 2: .2}[size], 0))
        o.rotation_euler.z = o2.rotation_euler.z = math.radians(15 * k)
        made += [o, o2]
    return made

def render(path, w_, h_):
    sc.render.resolution_x, sc.render.resolution_y = w_, h_
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)

def grid_lines():
    from bpy_extras.object_utils import world_to_camera_view
    game_cam(); bpy.context.view_layer.update(); out = []
    for k in range(-80, 81):
        for a, b in (((k, -45, 0), (k, 70, 0)), ((-90, k, 0), (90, k, 0))):
            pa, pb = world_to_camera_view(sc, cam, Vector(a)), world_to_camera_view(sc, cam, Vector(b))
            out.append([k, pa.x, 1 - pa.y, pb.x, 1 - pb.y])
    return out

def shoot(tag, fn, minerals, seed):
    made = build_rocks(fn, minerals, seed)
    tris = sum(len(p.vertices) - 2 for p in made[0].data.polygons)
    game_cam(); render(os.path.join(OUT, tag + '_main.png'), 960, 540)
    # close-up: the same rocks seen from the game camera direction, nearer
    d = Vector((0, -CAM['back'], CAM['height'])).normalized()
    ctr = INSET_AT + Vector((4.6, 0, .3)); cam.location = ctr + d * 18; cam.data.angle_y = math.radians(14)
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
    render(os.path.join(OUT, tag + '_close.png'), 960, 280); cam.data.angle_y = math.radians(40)
    for o in made: bpy.data.objects.remove(o)
    return tris

meta = {'grid': grid_lines() if MODE not in ('board', 'cards') else [], 'panels': []}
if MODE == 'all':
    pick = [MIN[0], MIN[6], MIN[5]]      # iron, cryonite, aurelite
    which = [int(x) for x in args[2].split(',')] if len(args) > 2 else range(1, 26)
    for n in which:
        name, desc, fn = VARIANTS[n - 1]
        t = shoot('v%02d' % n, fn, pick, 100 + n)
        meta['panels'].append({'tag': 'v%02d' % n, 'label': 'V%d' % n, 'name': name, 'desc': desc, 'tris': t, 'minerals': [m['name'] for m in pick]})
        print('VARIANT', n, name, 'TRIS(4-cell)', t)
elif MODE == 'cards':        # one picture per look for the ranking page: the 4-cell rock, iron, from the game camera angle
    m = MIN[0]; d = Vector((0, -CAM['back'], CAM['height'])).normalized()
    for n, (name, desc, fn) in enumerate(VARIANTS):
        r = R(); fn(r, 4, 101 + n); o = r.build('card%d' % n)
        for i, mt in enumerate(o.data.materials):
            if mt.name in ('vein', 'vein_hot', 'vein_dark'): o.data.materials[i] = kit.MATS[mt.name + '_' + m['id']]
        o.location = INSET_AT
        ctr = INSET_AT + Vector((0, 0, .3)); cam.location = ctr + d * 24; cam.data.angle_y = math.radians(14)
        cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
        render(os.path.join(OUT, 'v%02d_card.png' % (n + 1)), 480, 360)
        bpy.data.objects.remove(o)
        meta['panels'].append({'tag': 'v%02d' % (n + 1), 'label': 'V%d' % (n + 1), 'name': name, 'desc': desc})
elif MODE == 'board':        # every look once, 5 x 5 to the right of the three ships, no grid
    from bpy_extras.object_utils import world_to_camera_view
    for o in [o for o in bpy.data.objects if o.name.startswith('stone')]: bpy.data.objects.remove(o)
    m = next(x for x in MIN if x['id'] == (args[2] if len(args) > 2 else 'iron'))
    spots = []
    for n, (name, desc, fn) in enumerate(VARIANTS):
        x, y = 15 + (n % 5) * 9, 18 - (n // 5) * 9
        r = R(); fn(r, 4, 101 + n); o = r.build('v%d' % (n + 1))
        for i, mt in enumerate(o.data.materials):
            if mt.name in ('vein', 'vein_hot', 'vein_dark'): o.data.materials[i] = kit.MATS[mt.name + '_' + m['id']]
        o.location = (x, y, 0); spots.append(('V%d' % (n + 1), name, x, y - 3.1))
    spots += [('Nano', '', 3, -5.5), ('Mid Transporter', '', -10, -19.5), ('Max Fighter', '', -27, -4.5)]
    ctr = Vector((11, 1, 0)); cam.location = ctr + Vector((0, -CAM['back'], CAM['height'])) * 1.1
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler(); bpy.context.view_layer.update()
    meta = {'board': [[a, b, world_to_camera_view(sc, cam, Vector((x, y, 0))).x, 1 - world_to_camera_view(sc, cam, Vector((x, y, 0))).y] for a, b, x, y in spots], 'mineral': m['name']}
    render(os.path.join(OUT, 'board.png'), 3840, 2160)
else:
    n = int(args[2]); name, desc, fn = VARIANTS[n - 1]
    for i, m in enumerate(MIN):
        t = shoot('c%02d' % (i + 1), fn, [m], 100 + n)
        meta['panels'].append({'tag': 'c%02d' % (i + 1), 'label': 'C%d' % (i + 1), 'name': m['name'], 'desc': 'tier %d  %s' % (m['tier'], m['color']), 'tris': t, 'minerals': [m['name']]})
    meta['variant'] = [n, name, desc]
json.dump(meta, open(os.path.join(OUT, 'meta.json'), 'w'))
print('DONE')
