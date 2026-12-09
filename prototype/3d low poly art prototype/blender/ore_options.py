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

def v18(r, s, sd):   # cubic habit: intergrown blocks, some of them ore
    rnd = random.Random(sd)
    for k in range(11):
        a = rnd.uniform(0, 6.3); t = math.sqrt(rnd.random()) * .3 * s; e = rnd.uniform(.14, .3) * s * (1.2 - t / s)
        x, y = math.cos(a) * t, math.sin(a) * t * .85; ore = k % 3 == 0
        M = Matrix.Translation((x, y, .12 * s - t * .5)) @ Matrix.Rotation(rnd.uniform(0, 6.3), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-.5, .5), 4, 'X') @ Matrix.Rotation(rnd.uniform(-.5, .5), 4, 'Y')
        sq = [(-e / 2, -e / 2), (e / 2, -e / 2), (e / 2, e / 2), (-e / 2, e / 2)]
        if ore: prism(r, sq, -e / 2, e / 2, lambda i: 'vein' if i % 2 else 'vein_dark', 'vein_hot', 'vein_dark', M=M)
        else: prism(r, sq, -e / 2, e / 2, lambda i: 'rock' if i % 2 else 'rock_dark', 'rock_light' if k % 2 else 'rock', M=M)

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

# ---- round 2: twenty new looks from what ranked well (cracks, columns, cubes, nuggets, seams); see ROUND below
def hexa(x, y, rr, rot=math.pi / 6):
    return [(x + rr * math.cos(rot + k * math.pi / 3), y + rr * math.sin(rot + k * math.pi / 3)) for k in range(6)]

def hexgrid(s, d, rx=.5, ry=.42):
    out = []
    for j in range(-6, 7):
        for i in range(-6, 7):
            x, y = (i + (j % 2) * .5) * d, j * d * .866
            q = (x / (rx * s)) ** 2 + (y / (ry * s)) ** 2
            if q < 1: out.append((x, y, q))
    return out

def crack_mat(segs, rnd, cut=-.25, dark=True):
    """Material by distance to the crack lines (in the plan): hot core, ore, dark ore edge, else rock."""
    def f(c, n, i):
        if n.z < cut: return 'rock_dark'
        q = Vector((c.x, c.y)); best = None
        for a, b, w, hot in segs:
            d = segdist(q, a, b) / w
            if best is None or d < best[0]: best = (d, hot)
        if best[0] < .45: return 'vein_hot' if best[1] else 'vein'
        if dark and best[0] < .9: return 'vein_dark'
        return 'rock_light' if rnd.random() < .1 else 'rock'
    return f

def box_mesh(e, fine=0):
    p = bmesh.new(); bmesh.ops.create_cube(p, size=1)
    for v in p.verts: v.co = Vector((v.co.x * e[0], v.co.y * e[1], v.co.z * e[2]))
    if fine: bmesh.ops.subdivide_edges(p, edges=p.edges[:], cuts=fine, use_grid_fill=True)
    return p

def placed(p, M):
    for v in p.verts: v.co = M @ v.co
    return p

def v26(r, s, sd):   # seamed columns: rock columns, glowing ore in every gap between them
    rnd = random.Random(sd); d = .15 * s; fill = .16 * s
    prism(r, blob(rnd, 12, .44 * s, .84), -.12 * s, fill, 'vein', 'vein_hot', 'vein_dark')
    for x, y, q in hexgrid(s, d):
        h = max(fill + .04 * s, (.1 + .3 * math.sqrt(1 - q)) * s * rnd.uniform(.85, 1.1))
        prism(r, hexa(x, y, d * .45), -.12 * s, h, lambda i: 'rock' if i % 3 else 'rock_dark', 'rock_light' if rnd.random() < .3 else 'rock', inset=.01 * s)

def v27(r, s, sd):   # cracked cubes: stone blocks, one crack network running across all of them
    rnd = random.Random(sd); segs = crack_paths(rnd, s, 3)
    for k in range(7):
        a = rnd.uniform(0, 6.3) + k * .9; t = math.sqrt(rnd.random()) * .28 * s; e = rnd.uniform(.28, .38) * s * (1.15 - t / s)
        M = Matrix.Translation((math.cos(a) * t, math.sin(a) * t * .85, .1 * s - t * .45)) @ Matrix.Rotation(rnd.uniform(0, 6.3), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-.35, .35), 4, 'X')
        p = placed(box_mesh((e, e, e), 3), M); paint(r, p, crack_mat(segs, rnd)); r.add(p)

def v28(r, s, sd):   # cubes in the rock: big ore cubes half buried in a lump
    rnd = random.Random(sd); sc = (1, .9, .62); rad = .46 * s
    lump(r, (0, 0, 0), rad, sc, sd)
    for k in range(4):
        a = rnd.uniform(0, 6.3) + k * 1.6; t = rnd.uniform(.05, .3) * s; e = rnd.uniform(.14, .24) * s
        x, y = math.cos(a) * t, math.sin(a) * t * .9
        M = Matrix.Translation((x, y, topz(rad, sc, x, y) - e * .25)) @ Matrix.Rotation(rnd.uniform(0, 6.3), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-.6, .6), 4, 'X') @ Matrix.Rotation(rnd.uniform(-.6, .6), 4, 'Y')
        sq = [(-e / 2, -e / 2), (e / 2, -e / 2), (e / 2, e / 2), (-e / 2, e / 2)]
        prism(r, sq, -e / 2, e / 2, lambda i: 'vein' if i % 2 else 'vein_dark', 'vein_hot', 'vein_dark', M=M)

def v29(r, s, sd):   # faulted blocks: two straight faults, the blocks slid a little, the fault faces glow
    rnd = random.Random(sd); a = rnd.uniform(0, 3.1); n = Vector((math.cos(a), math.sin(a), 0)); offs = (-.14 * s, .14 * s)
    for k in range(3):
        p = ico(2, s / 2, (1, .92, .66), .14, sd); paint(r, p, rockmat(random.Random(sd)))
        caps = []
        if k > 0: caps += cut_half(p, n * offs[k - 1], -n)
        if k < 2: caps += cut_half(p, n * offs[k], n)
        for f in caps:
            f.material_index = r.mi('vein')
            bmesh.ops.inset_region(p, faces=[f], thickness=.04 * s, depth=0); f.material_index = r.mi('vein_hot')
        r.add(p, Matrix.Translation(n * (k - 1) * .045 * s + Vector((0, 0, (.05, -.03, .03)[k] * s))))

def v30(r, s, sd):   # crackle crust: the top split into many small plates, ore glowing between them
    rnd = random.Random(sd); rad = s / 2; sc = (1, .94, .66)
    q = ico(2, rad * .93, sc, .08, sd + 2); paint(r, q, lambda c, n, i: 'vein_hot' if n.z > .5 else 'vein'); r.add(q)
    seeds = [Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(.1, 1))).normalized() for _ in range(16)] + [Vector((0, 0, -1))]
    p = ico(3, rad, sc, .06, sd); p.normal_update(); groups = {}
    for f in p.faces:
        c = f.calc_center_median().normalized(); g = max(range(len(seeds)), key=lambda k: c.dot(seeds[k]))
        groups.setdefault(g, []).append(f)
    rm = rockmat(rnd)
    for g, fs in groups.items():
        piece = bmesh.new(); vm = {}
        for f in fs:
            vs = []
            for v in f.verts:
                if v not in vm: vm[v] = piece.verts.new(v.co)
                vs.append(vm[v])
            piece.faces.new(vs)
        cen = sum((v.co for v in piece.verts), Vector()) / len(piece.verts)
        for v in piece.verts: v.co = cen + (v.co - cen) * .9
        paint(r, piece, rm); r.add(piece, Matrix.Translation(seeds[g] * .03 * s))

def v31(r, s, sd):   # raised veins: the cracks stand up as glowing ridges on the rock
    rnd = random.Random(sd); rad = s / 2; sc = (1, .95, .66); segs = crack_paths(rnd, s, 4)
    lump(r, (0, 0, 0), rad, sc, sd, jit=.07)
    for a, b, w, hot in segs:
        p = bmesh.new(); d = (b - a); L = d.length
        if L < 1e-4: continue
        nrm = Vector((-d.y, d.x)) / L * w * .45
        pts = []
        for q in (a, b):
            z = topz(rad * 1.02, sc, q.x, q.y)
            if z <= 0: z = -1
            pts.append((q, z))
        if pts[0][1] < 0 or pts[1][1] < 0: continue
        (qa, za), (qb, zb) = pts; hh = w * .7
        vs = [p.verts.new((qa.x + nrm.x, qa.y + nrm.y, za - .02 * s)), p.verts.new((qb.x + nrm.x, qb.y + nrm.y, zb - .02 * s)),
              p.verts.new((qb.x, qb.y, zb + hh)), p.verts.new((qa.x, qa.y, za + hh)),
              p.verts.new((qa.x - nrm.x, qa.y - nrm.y, za - .02 * s)), p.verts.new((qb.x - nrm.x, qb.y - nrm.y, zb - .02 * s))]
        for fv, m in (((0, 1, 2, 3), 'vein'), ((5, 4, 3, 2), 'vein'), ((3, 4, 0), 'vein_dark'), ((1, 5, 2), 'vein_dark')):
            p.faces.new([vs[i] for i in fv]).material_index = r.mi('vein_hot' if hot and m == 'vein' else m)
        r.add(p)

def v32(r, s, sd):   # crack nodes: glowing cracks with ore nuggets bulging where they meet
    v02(r, s, sd)
    rnd = random.Random(sd); segs = crack_paths(rnd, s); sc = (1, .95, .66)
    nodes = [segs[0][0]] + [b for k, (a, b, w, hot) in enumerate(segs) if k % 4 in (1, 2) and rnd.random() < .6]
    for q in nodes[:6]:
        z = topz(s / 2, sc, q.x, q.y)
        if z > .05 * s: octa(r, (q.x, q.y, z - .01 * s), s * rnd.uniform(.06, .09), rnd)

def v33(r, s, sd):   # column rosette: stone hex columns radiating out, their glowing ends face outward
    rnd = random.Random(sd); n = 10; a0 = rnd.uniform(0, 6.3)
    lump(r, (0, 0, 0), .22 * s, (1, 1, .8), sd, sub=2, jit=.12)
    for k in range(n):
        a = a0 + 2 * math.pi * k / n + rnd.uniform(-.15, .15); el = rnd.uniform(.2, .6); L = rnd.uniform(.32, .44) * s
        d = Vector((math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), math.sin(el)))
        u = d.orthogonal().normalized(); w = d.cross(u); p = bmesh.new()
        ring = lambda t: [p.verts.new(d * t + (u * math.cos(k * math.pi / 3) + w * math.sin(k * math.pi / 3)) * .085 * s) for k in range(6)]
        a_, b_ = ring(0), ring(L)
        for i in range(6):
            p.faces.new((a_[i], a_[(i + 1) % 6], b_[(i + 1) % 6], b_[i])).material_index = r.mi('rock' if i % 2 else 'rock_dark')
        p.faces.new(b_).material_index = r.mi('vein_hot'); p.faces.new(a_[::-1]).material_index = r.mi('rock_dark'); r.add(p)

def v34(r, s, sd):   # ziggurat: columns stepped in rings, every other ring capped with ore
    rnd = random.Random(sd); d = .15 * s
    for x, y, q in hexgrid(s, d, .5, .46):
        ringi = min(4, int(math.sqrt(q) * 4.2)); h = (.42 - .08 * ringi) * s
        ore = ringi % 2 == 1
        prism(r, hexa(x, y, d * .5), -.12 * s, h, lambda i: 'rock' if i % 3 else 'rock_dark', 'vein_hot' if ore else ('rock_light' if rnd.random() < .3 else 'rock'), inset=.012 * s)

def v35(r, s, sd):   # crusted prism: a fat ore prism lying down, rock crust plates on it, glowing seams
    rnd = random.Random(sd)
    crystal(r, (-.42 * s, 0, .02 * s), (1, .2, .12), .84 * s, .2 * s, 6, mats=('vein', 'vein_dark', 'vein_hot'), bi=True, twist=.4)
    for k in range(6):
        t = (k % 3 - 1) * .24 * s; side = 1 if k < 3 else -1
        lump(r, (t, side * .07 * s, .1 * s + rnd.uniform(-.02, .02) * s), rnd.uniform(.16, .2) * s, (1, .95, .62), sd + k, sub=1, jit=.2)

def v36(r, s, sd):   # cube shell: blocks set round a glowing core, light between them
    rnd = random.Random(sd); rad = .42 * s
    q = ico(2, rad * .82, (1, .95, .75), .08, sd); paint(r, q, lambda c, n, i: 'vein_hot' if n.z > .5 else 'vein'); r.add(q)
    N = 26; g = math.pi * (3 - math.sqrt(5))
    for k in range(N):
        z = 1 - 2 * (k + .5) / N; rr = math.sqrt(1 - z * z); a = g * k
        n = Vector((math.cos(a) * rr, math.sin(a) * rr, z)); e = rnd.uniform(.15, .19) * s
        R_ = n.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        M = Matrix.Translation(Vector((n.x, n.y, n.z * .75)) * rad) @ R_ @ Matrix.Rotation(rnd.uniform(0, 1.5), 4, 'Z')
        sq = [(-e / 2, -e / 2), (e / 2, -e / 2), (e / 2, e / 2), (-e / 2, e / 2)]
        prism(r, sq, -e * .4, e * .25, lambda i: 'rock' if i % 2 else 'rock_dark', 'rock_light' if rnd.random() < .3 else 'rock', 'rock_dark', M=M)

def v37(r, s, sd):   # nugget columns: stone columns, ore nuggets sitting on some of their tops
    rnd = random.Random(sd); d = .16 * s
    for x, y, q in hexgrid(s, d):
        h = (.08 + .32 * math.sqrt(1 - q)) * s * rnd.uniform(.75, 1.1)
        prism(r, hexa(x, y, d * .5), -.12 * s, h, lambda i: 'rock' if i % 3 else 'rock_dark', 'rock_light' if rnd.random() < .3 else 'rock', inset=.012 * s)
        if rnd.random() < .4: octa(r, (x, y, h), d * rnd.uniform(.28, .4), rnd)

def v38(r, s, sd):   # ore heart columns: stone columns round the edge, tall glowing ore columns in the middle
    rnd = random.Random(sd); d = .15 * s
    for x, y, q in hexgrid(s, d, .5, .44):
        ore = q < .22
        h = ((.46 if ore else .3) - .18 * q) * s * rnd.uniform(.88, 1.08)
        if ore: prism(r, hexa(x, y, d * .48), -.12 * s, h, lambda i: 'vein' if i % 2 else 'vein_dark', 'vein_hot', inset=.02 * s)
        else: prism(r, hexa(x, y, d * .5), -.12 * s, h, lambda i: 'rock' if i % 3 else 'rock_dark', 'rock_light' if rnd.random() < .3 else 'rock', inset=.012 * s)

def v39(r, s, sd):   # cracked slabs: three stacked stone slabs, each split by a glowing crack
    rnd = random.Random(sd); pts = blob(rnd, 9, s / 2)
    z = -.15 * s; ins = 0
    for k, h in enumerate((.13, .11, .1)):
        P = kit.offset_poly(pts, ins * s) if ins else pts
        a = rnd.uniform(0, 3.1); n = (math.cos(a), math.sin(a))
        for side in (-1, 1):
            cut = [Vector(p) for p in P]
            poly = []
            for i in range(len(cut)):
                p0, p1 = cut[i], cut[(i + 1) % len(cut)]
                d0, d1 = p0.dot(Vector(n)) * side, p1.dot(Vector(n)) * side
                if d0 >= 0: poly.append(p0)
                if (d0 >= 0) != (d1 >= 0): poly.append(p0 + (p1 - p0) * (d0 / (d0 - d1)))
            poly = [(p.x + n[0] * .03 * s * side, p.y + n[1] * .03 * s * side) for p in poly]
            if len(poly) > 2: prism(r, poly, z, z + h * s, 'rock' if side > 0 else 'rock_dark', 'rock_light' if k == 2 else 'rock', 'rock_dark', inset=.015 * s)
        L = (.4 - ins) * s; t = (-n[1], n[0])
        wall = [(-t[0] * L - n[0] * .02 * s, -t[1] * L - n[1] * .02 * s), (t[0] * L - n[0] * .02 * s, t[1] * L - n[1] * .02 * s),
                (t[0] * L + n[0] * .02 * s, t[1] * L + n[1] * .02 * s), (-t[0] * L + n[0] * .02 * s, -t[1] * L + n[1] * .02 * s)]
        prism(r, wall, z + .01 * s, z + h * s - .005 * s, 'vein', 'vein_hot', 'vein_dark')
        z += h * s; ins += .07

def octa_mesh(e):
    p = bmesh.new(); v = [p.verts.new(c) for c in ((e[0], 0, 0), (-e[0], 0, 0), (0, e[1], 0), (0, -e[1], 0), (0, 0, e[2]), (0, 0, -e[2]))]
    for a, b, c in ((0, 2, 4), (2, 1, 4), (1, 3, 4), (3, 0, 4), (2, 0, 5), (1, 2, 5), (3, 1, 5), (0, 3, 5)): p.faces.new((v[a], v[b], v[c]))
    return p

def v40(r, s, sd):   # octahedral habit: intergrown eight-sided crystals, every third one ore
    rnd = random.Random(sd)
    for k in range(8):
        a = rnd.uniform(0, 6.3); t = math.sqrt(rnd.random()) * .26 * s; e = rnd.uniform(.22, .32) * s * (1.2 - t / s)
        M = Matrix.Translation((math.cos(a) * t, math.sin(a) * t * .85, .08 * s - t * .4)) @ Matrix.Rotation(rnd.uniform(0, 6.3), 4, 'Z') @ Matrix.Rotation(rnd.uniform(-.4, .4), 4, 'X')
        p = placed(octa_mesh((e, e * .9, e * 1.1)), M); ore = k % 3 == 0
        paint(r, p, (lambda c, n, i: 'vein_hot' if n.z > .4 else ('vein' if i % 2 else 'vein_dark')) if ore else (lambda c, n, i: 'rock_dark' if n.z < -.2 else ('rock_light' if i % 4 == 0 else 'rock')))
        r.add(p)

def v41(r, s, sd):   # crystal bed: stubby flat-topped ore columns growing out of a lump
    rnd = random.Random(sd); rad = .46 * s; sc = (1, .9, .6)
    lump(r, (0, 0, 0), rad, sc, sd)
    cx, cy = rnd.uniform(-.06, .06) * s, rnd.uniform(-.05, .05) * s; d = .1 * s
    for x, y, q in hexgrid(s, d, .2, .17):
        if rnd.random() < .2: continue
        z0 = topz(rad, sc, cx + x, cy + y) - .06 * s; h = (.2 - .12 * q) * s * rnd.uniform(.7, 1.15)
        prism(r, hexa(cx + x, cy + y, d * .46), z0, z0 + h, lambda i: 'vein' if i % 2 else 'vein_dark', 'vein_hot', inset=.012 * s)

def v42(r, s, sd):   # cracked block: a squared-off stone block, glowing cracks across it
    rnd = random.Random(sd); segs = crack_paths(rnd, s, 3)
    p = box_mesh((.78 * s, .66 * s, .42 * s), 6)
    for v in p.verts:
        v.co += Vector((rnd.uniform(-.03, .03), rnd.uniform(-.03, .03), rnd.uniform(-.03, .03))) * s
    paint(r, p, crack_mat(segs, rnd)); r.add(p, Matrix.Rotation(rnd.uniform(-.3, .3), 4, 'Z') @ Matrix.Rotation(.12, 4, 'X'))

def v43(r, s, sd):   # bead veins: ore nuggets lined up along vein lines across the lump
    rnd = random.Random(sd); rad = s / 2; sc = (1, .92, .62); segs = crack_paths(rnd, s, 3)
    lump(r, (0, 0, 0), rad, sc, sd)
    for a, b, w, hot in segs:
        for t in (0, .5):
            q = a + (b - a) * t; z = topz(rad, sc, q.x, q.y)
            if z > .06 * s: octa(r, (q.x, q.y, z - .015 * s), w * (1.0 if hot else .8), rnd)

def v44(r, s, sd):   # split columns: a column cluster with a glowing fault through it, one side raised
    rnd = random.Random(sd); d = .15 * s; a = rnd.uniform(0, 3.1); n = Vector((math.cos(a), math.sin(a)))
    for x, y, q in hexgrid(s, d):
        side = 1 if Vector((x, y)).dot(n) > 0 else -1
        if abs(Vector((x, y)).dot(n)) < d * .3: continue
        h = (.08 + .3 * math.sqrt(1 - q)) * s * rnd.uniform(.85, 1.08) + (.07 * s if side > 0 else 0)
        prism(r, hexa(x + n.x * .03 * s * side, y + n.y * .03 * s * side, d * .5), -.12 * s, h, lambda i: 'rock' if i % 3 else 'rock_dark', 'rock_light' if rnd.random() < .3 else 'rock', inset=.012 * s)
    t = Vector((-n.y, n.x)) * .5 * s; w = n * .035 * s
    prism(r, [tuple(-t - w), tuple(t - w), tuple(t + w), tuple(-t + w)], -.1 * s, .22 * s, 'vein', 'vein_hot', 'vein_dark', M=Matrix.Scale(.86, 4, Vector((t.x, t.y, 0)).normalized()))

def v45(r, s, sd):   # honeycomb inlay: patches of flush hexagonal ore tiles set into the lump
    rnd = random.Random(sd); rad = s / 2; sc = (1, .92, .62); hr = .055 * s
    lump(r, (0, 0, 0), rad, sc, sd, jit=.08)
    for k in range(3):
        a = rnd.uniform(0, 6.3) + k * 2.1; t = rnd.uniform(.08, .26) * s; cx, cy = math.cos(a) * t, math.sin(a) * t * .9
        for x, y, q in hexgrid(s, hr * 1.9, .15, .13):
            if rnd.random() < .2: continue
            z = topz(rad, sc, cx + x, cy + y)
            prism(r, hexa(cx + x, cy + y, hr * .92), z - .06 * s, z + .035 * s, 'vein_dark', 'vein_hot' if q < .3 else 'vein', 'vein_dark')

VARIANTS = {
    2: ('Glowing cracks', 'Blocky lump split by branching glowing cracks, hot in the middle (the pixel art)', v02),
    5: ('Strata', 'Stacked slabs, thin ore layers between them: glowing contour rings from above', v05),
    6: ('Urchin', 'A small core with long crystals all round: a star shape from above', v06),
    7: ('Studded', 'Ore nuggets half buried all over the lump', v07),
    8: ('Basalt columns', 'Hexagonal columns, a quarter of them ore with glowing tops', v08),
    10: ('Cracked shell', 'Rock plates drift off a glowing core, light in the gaps', v10),
    11: ('Spine', 'Long rock with a ridge of ore blades along its back', v11),
    13: ('Giant crystal', 'One huge hexagonal crystal stuck through the rock, two small ones', v13),
    14: ('Ore floe', 'A flat slab of rock, a mosaic of ore patches on its top', v14),
    18: ('Cubic', 'Intergrown blocks, every third one ore', v18),
    21: ('Open druse', 'A rock bowl opened toward you, lined with crystals', v21),
    24: ('Cut gem', 'A big cut gem of ore with rock crust stuck on its sides', v24),
    26: ('Seamed columns', 'Stone columns packed tight, glowing ore in every gap between them', v26),
    27: ('Cracked cubes', 'Stone blocks with one crack network running across all of them', v27),
    28: ('Cubes in rock', 'Big ore cubes half buried in a lump', v28),
    29: ('Faulted blocks', 'Two straight faults, the blocks slid a little, the fault faces glow', v29),
    30: ('Crackle crust', 'The surface split into many small plates, ore glowing between them', v30),
    31: ('Raised veins', 'The cracks stand up from the rock as glowing ridges', v31),
    32: ('Crack nodes', 'Glowing cracks with ore nuggets bulging where they meet', v32),
    33: ('Column rosette', 'Stone hex columns radiating out, their ends glow', v33),
    34: ('Ziggurat', 'Columns stepped in rings, every other ring capped with ore', v34),
    35: ('Crusted prism', 'A fat ore prism lying down, stone plates stuck on it', v35),
    36: ('Cube shell', 'Blocks set round a glowing core, light between them', v36),
    37: ('Nugget columns', 'Stone columns, ore nuggets sitting on some of their tops', v37),
    38: ('Ore heart', 'Stone columns round the edge, tall glowing ore columns in the middle', v38),
    39: ('Cracked slabs', 'Three stacked stone slabs, each split by a glowing crack', v39),
    40: ('Octahedra', 'Intergrown eight-sided crystals, every third one ore', v40),
    41: ('Crystal bed', 'Stubby flat-topped ore columns growing out of a lump', v41),
    42: ('Cracked block', 'A squared-off stone block with glowing cracks across it', v42),
    43: ('Bead veins', 'Ore nuggets lined up along vein lines across the lump', v43),
    44: ('Split columns', 'A column cluster with a glowing fault through it, one side raised', v44),
    45: ('Honeycomb inlay', 'Patches of flush hexagonal ore tiles set into the lump', v45),
}
ROUND = list(VARIANTS)       # round 2: the A-C picks of round 1 (2, 5-8, 10, 11, 13, 14, 18, 21, 24) and 26-45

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
    which = [int(x) for x in args[2].split(',')] if len(args) > 2 else ROUND
    for n in which:
        name, desc, fn = VARIANTS[n]
        t = shoot('v%02d' % n, fn, pick, 100 + n)
        meta['panels'].append({'tag': 'v%02d' % n, 'label': 'V%d' % n, 'name': name, 'desc': desc, 'tris': t, 'minerals': [m['name'] for m in pick]})
        print('VARIANT', n, name, 'TRIS(4-cell)', t)
elif MODE == 'cards':        # one picture per look for the ranking page: the 4-cell rock, iron, from the game camera angle
    m = MIN[0]; d = Vector((0, -CAM['back'], CAM['height'])).normalized()
    for n in ROUND:
        name, desc, fn = VARIANTS[n]
        r = R(); fn(r, 4, 100 + n); o = r.build('card%d' % n)
        for i, mt in enumerate(o.data.materials):
            if mt.name in ('vein', 'vein_hot', 'vein_dark'): o.data.materials[i] = kit.MATS[mt.name + '_' + m['id']]
        o.location = INSET_AT
        ctr = INSET_AT + Vector((0, 0, .3)); cam.location = ctr + d * 24; cam.data.angle_y = math.radians(14)
        cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
        render(os.path.join(OUT, 'v%02d_card.png' % n), 480, 360)
        bpy.data.objects.remove(o)
        meta['panels'].append({'tag': 'v%02d' % n, 'label': 'V%d' % n, 'name': name, 'desc': desc})
elif MODE == 'board':        # every look of the round once, 8 x 4 to the right of the three ships, no grid
    from bpy_extras.object_utils import world_to_camera_view
    for o in [o for o in bpy.data.objects if o.name.startswith('stone')]: bpy.data.objects.remove(o)
    m = next(x for x in MIN if x['id'] == (args[2] if len(args) > 2 else 'iron'))
    spots = []
    for k, n in enumerate(ROUND):
        name, desc, fn = VARIANTS[n]
        x, y = 13 + (k % 8) * 8, 15 - (k // 8) * 9
        r = R(); fn(r, 4, 100 + n); o = r.build('v%d' % n)
        for i, mt in enumerate(o.data.materials):
            if mt.name in ('vein', 'vein_hot', 'vein_dark'): o.data.materials[i] = kit.MATS[mt.name + '_' + m['id']]
        o.location = (x, y, 0); spots.append(('V%d' % n, name, x, y - 3.1))
    spots += [('Nano', '', 3, -5.5), ('Mid Transporter', '', -10, -19.5), ('Max Fighter', '', -27, -4.5)]
    ctr = Vector((20, 0, 0)); cam.location = ctr + Vector((0, -CAM['back'], CAM['height'])) * 1.2
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler(); bpy.context.view_layer.update()
    meta = {'board': [[a, b, world_to_camera_view(sc, cam, Vector((x, y, 0))).x, 1 - world_to_camera_view(sc, cam, Vector((x, y, 0))).y] for a, b, x, y in spots], 'mineral': m['name']}
    render(os.path.join(OUT, 'board.png'), 3840, 2160)
else:
    n = int(args[2]); name, desc, fn = VARIANTS[n]
    for i, m in enumerate(MIN):
        t = shoot('c%02d' % (i + 1), fn, [m], 100 + n)
        meta['panels'].append({'tag': 'c%02d' % (i + 1), 'label': 'C%d' % (i + 1), 'name': m['name'], 'desc': 'tier %d  %s' % (m['tier'], m['color']), 'tris': t, 'minerals': [m['name']]})
    meta['variant'] = [n, name, desc]
json.dump(meta, open(os.path.join(OUT, 'meta.json'), 'w'))
print('DONE')
