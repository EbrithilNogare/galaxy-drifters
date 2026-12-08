# The ship model recipe in code (docs/design/06-art-style.md -> Ship model recipe). A ship file (fleet.py) only adds heights and shape.
# Units: 1 Blender unit = 1 grid cell. Metres come from art.scale in design/gdd-data.js.
import json, math, os, subprocess
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import kit
from kit import B

HERE = os.path.dirname(os.path.abspath(__file__))
GDD = os.path.normpath(os.path.join(HERE, '..', '..', '..', 'design', 'gdd-data.js')).replace(os.sep, '/')

def gdd(path):
    js = "globalThis.window=globalThis;require('%s');console.log(JSON.stringify(GDD.%s))" % (GDD, path)
    return json.loads(subprocess.run(['node', '-e', js], capture_output=True, text=True, check=True).stdout)

def mirror(right):
    """Right half (x >= 0, from the nose to the stern) -> the closed outline."""
    return right + [(-x, y) for x, y in right[::-1] if abs(x) > 1e-6]

def flip(poly): return [(-x, y) for x, y in poly[::-1]]

def span(poly, y):
    """(left, right) x of a polygon at y."""
    xs = []
    for i in range(len(poly)):
        (x1, y1), (x2, y2) = poly[i], poly[(i + 1) % len(poly)]
        if (y1 > y) != (y2 > y):
            xs.append(x1 + (y - y1) * (x2 - x1) / (y2 - y1))
    return (min(xs), max(xs)) if xs else None

def lerp_table(table, y):
    """table: [(y, (values...))] from the nose to the stern -> the values at y, blended."""
    if y >= table[0][0]: return table[0][1]
    for (y0, a), (y1, b) in zip(table, table[1:]):
        if y1 <= y <= y0:
            t = (y0 - y) / (y0 - y1)
            return tuple(p * (1 - t) + q * t for p, q in zip(a, b))
    return table[-1][1]

# ---------------------------------------------------------------- the ship: plan + scale
class Ship:
    """The plan of one class from the pixel art (plan.js) and its real size."""
    def __init__(s, sid):
        s.id = sid
        p = json.loads(subprocess.run(['node', os.path.join(HERE, 'plan.js'), sid], capture_output=True, text=True, check=True).stdout)
        s.p = p
        sc = gdd('art.scale')
        s.body = [mirror(q['pts']) for q in p['parts'] if q['kind'] == 'body']
        s.pods = [q['pts'] for q in p['parts'] if q['kind'] == 'pod']          # right side; draw them with b.sym
        s.fins = [q['pts'] for q in p['parts'] if q['kind'] == 'fin']
        s.bars = [q for q in p['parts'] if q['kind'] == 'bar']
        widest = max([x for q in p['parts'] if 'pts' in q for x, _ in q['pts']] + [q['x1'] for q in s.bars])
        s.m = sc['shipWidth'][sid] / (2 * widest)               # metres per cell
        s.u = lambda metres: metres / s.m                        # metres -> units
        s.floors, s.F = p['floors'], s.u(sc['floor'])            # floor height, deck to deck
        s.wall, s.door, s.window, s.person = s.u(sc['wall']), s.u(sc['door']), s.u(sc['window']), s.u(sc['person'])
        s.gw, s.gh = p['grid']['w'], p['grid']['h']
        s.top = s.floors * s.F                                   # the grid box: x +-gw/2, y +-gh/2, z 0 .. top
        s.end = p['end']                                         # the stern line
        s.per = p['perFloor']
        s.engine_x = [(-s.per / 2 + k + .5) for k in range(s.per)]   # one engine slot tile = one thruster, per floor
        print('SCALE', sid, '1 cell = %.2f m' % s.m, 'floor %.3f u' % s.F, 'person %.3f u' % s.person)

    def floor_mid(s, f): return (f + .5) * s.F
    def engine_slots(s):
        """(x, z) of every thruster: behind its engine slot tile, in the middle of its floor."""
        return [(x, s.floor_mid(f)) for f in range(s.floors) for x in s.engine_x]

# ---------------------------------------------------------------- hulls lofted over the plan
class Loft:
    """A hull lofted through cross sections at stations along y. Its outline from above is the plan polygon:
    section(y, x0, x1) gets the plan's span at y and returns a closed ring of (x, z), bottom first, going round to the right."""
    def __init__(s, b, poly, ys, section, mats, cap=None):
        s.b, s.secs = b, []
        for y in ys:
            x0, x1 = span(poly, y)
            s.secs.append((y, section(y, x0, x1)))
        idx = [[b.vert((x, y, z)) for x, z in ring] for y, ring in s.secs]
        n = len(s.secs[0][1])
        for k in range(len(idx) - 1):
            a, c = idx[k], idx[k + 1]
            for j in range(n):
                b.face((a[j], a[(j + 1) % n], c[(j + 1) % n], c[j]), mats[j])
        b.face(idx[0][::-1], cap or mats[0]); b.face(idx[-1], cap or mats[0])

    def ring(s, y):
        for (y0, r0), (y1, r1) in zip(s.secs, s.secs[1:]):
            if y1 <= y <= y0:
                t = (y0 - y) / (y0 - y1) if y0 != y1 else 0
                return [(a[0] * (1 - t) + c[0] * t, a[1] * (1 - t) + c[1] * t) for a, c in zip(r0, r1)]
        return None
    def roof(s, y):
        r = s.ring(y)
        return max(z for _, z in r) if r else 0
    def wall_x(s, y, z, side=1):
        """x of the hull surface at height z (outermost crossing on that side)."""
        r = s.ring(y)
        if not r: return None
        best = None
        for (x0, z0), (x1, z1) in zip(r, r[1:] + r[:1]):
            if min(z0, z1) <= z <= max(z0, z1) and z0 != z1:
                x = x0 + (x1 - x0) * (z - z0) / (z1 - z0)
                if best is None or x * side > best * side: best = x
        return best

# ---------------------------------------------------------------- slots: the hull only carries mounts and anchors
def hexagon(r, cx=0, cy=0, phase=0.0):
    return [(cx + r * math.cos(phase + k * math.pi / 3), cy + r * math.sin(phase + k * math.pi / 3)) for k in range(6)]

def laser_slot(b, x, y, z, r=.3):
    """An empty laser slot: a dark hexagon on the roof (one face). The gun (its own model) sits on the anchor."""
    b.decal([(px, py, z + .012) for px, py in hexagon(r, x, y)], 'metal_black', (0, 0, 1))
    b.anchor('laser', (x, y, z + .012))

def engine_mount(b, x, z, y, r):
    """An empty engine slot on the stern face: a dark hexagonal socket in a frame. No thruster bought = nothing more."""
    for rr, dy, m in ((r * 1.2, 0, 'metal_dark'), (r, .006, 'metal_black')):
        b.decal([(x + px, y - dy, z + pz) for px, pz in hexagon(rr, phase=math.pi / 6)], m, (0, -1, 0))
    b.anchor('engine', (x, y - .01, z))

def gun(g, x, y, z, r=.3):
    """Twin laser cannon, its own model: about 4 m across, barrels 9 m. Points to +Y."""
    with g.at((x, y, z)):
        g.prism(hexagon(r), 0, .16, 'metal_dark', top='metal_mid')
        for sx in (-.09, .09):
            g.lathe((sx, 0, .08), (sx, 1.15, .08), [(0, .05), (1, .04)], 3, 'metal_mid', cap1='laser_glow', phase=math.pi / 2)

def thruster(t, x, y, z, r, L):
    """A thruster, its own model: a hexagonal nozzle opening backwards (-Y)."""
    t.lathe((x, y, z), (x, y - L, z), [(0, r), (.35, r * 1.04), (1, r * 1.16)], 6, ['metal_dark', 'metal_mid'], cap1='engine_glow', phase=math.pi / 6)

def blade(b, pts, zb, z_tip, z_root, m, top):
    """A fin from a plan polygon [tip, tip, root, root]: a sharp ridge from the tip (low) to the root (high). 8 triangles."""
    p = [b.vert((x, y, zb)) for x, y in pts]
    (a, c), (d, e) = (pts[0], pts[1]), (pts[2], pts[3])
    rt = b.vert(((a[0] + c[0]) / 2, (a[1] + c[1]) / 2, z_tip))
    rr = b.vert(((d[0] + e[0]) / 2, (d[1] + e[1]) / 2, z_root))
    b.face((p[3], p[2], p[1], p[0]), m)
    b.face((p[0], p[1], rt), top); b.face((p[2], p[3], rr), m)
    b.face((p[1], p[2], rr, rt), top); b.face((p[3], p[0], rt, rr), m)

# ---------------------------------------------------------------- human scale
def decal_rect(b, c, size, normal, m):
    """A flat rectangle centred at c on a wall facing normal (one of +-x, +-y, +-z). size = (along the wall, height) or (x, y) on a roof."""
    x, y, z = c; a, h = size[0] / 2, size[1] / 2
    if normal[0]: pts = [(x, y - a, z - h), (x, y + a, z - h), (x, y + a, z + h), (x, y - a, z + h)]
    elif normal[1]: pts = [(x - a, y, z - h), (x + a, y, z - h), (x + a, y, z + h), (x - a, y, z + h)]
    else: pts = [(x - a, y - h, z), (x + a, y - h, z), (x + a, y + h, z), (x - a, y + h, z)]
    b.decal(pts, m, normal)

def window_band(b, p0, p1, z, h, n, normal, m='window', fill=.6):
    """Lit windows in n dashes from p0 to p1 (x, y) on a wall facing normal; z = the bottom edge, h = height. 2 triangles each."""
    for i in range(n):
        t = (i + .5) / n
        cx, cy = p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t
        L = math.hypot(p1[0] - p0[0], p1[1] - p0[1]) / n * fill
        decal_rect(b, (cx, cy, z + h / 2), (L, h), normal, m)

def person(b, S, x, y, z):
    """A 1.8 m person, only for check renders."""
    h = S.person
    b.box(x, y, z, h * .2, h * .12, h * .48, 'metal_dark')                # legs
    b.box(x, y, z + h * .48, h * .28, h * .16, h * .36, 'hazard')         # body in a work suit
    b.box(x, y, z + h * .86, h * .13, h * .13, h * .14, 'metal_light')    # head

# ---------------------------------------------------------------- checks
def tris(ob): return sum(len(p.vertices) - 2 for p in ob.data.polygons)

def check_fit(S, ob):
    """Does the grid box (every floor) fit inside the hull with a wall all round? Samples its surface against the hull mesh."""
    dg = bpy.context.evaluated_depsgraph_get()
    bvh = BVHTree.FromObject(ob, dg)
    hx, hy = S.gw / 2, S.gh / 2
    pts = []
    for i in range(9):
        for j in range(15):
            for z in (0, S.top / 2, S.top):
                x, y = -hx + 2 * hx * i / 8, -hy + 2 * hy * j / 14
                if z in (0, S.top) or i in (0, 8) or j in (0, 14):
                    pts.append(Vector((x, y, z)))
    worst, outside, at = 99, 0, None
    for p in pts:
        n = bvh.find_nearest(p)
        if (n[0] - p).length < worst: worst, at = (n[0] - p).length, (p, n[0])
        if not all(bvh.ray_cast(p, d)[0] is not None for d in (Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, 0, 1)), Vector((0, 0, -1)))):
            outside += 1
    ok = outside == 0 and worst >= S.wall
    print('FIT', S.id, 'grid %dx%d x %d floors' % (S.gw, S.gh, S.floors), 'closest wall %.1f m' % (worst * S.m), 'outside', outside, 'OK' if ok else 'TOO SMALL at grid %s, hull %s' % (tuple(round(v, 2) for v in at[0]), tuple(round(v, 2) for v in at[1])))
    return ok

PAINT = {'paint_base': 'base', 'paint_base_dark': 'base', 'paint_1': '1', 'paint_1_dark': '1', 'paint_2': '2', 'paint_2_dark': '2'}

def check_paint(ob):
    """Share of the top view each paint channel covers (fixed = metal, glass, lights)."""
    me = ob.data
    acc = {}
    for p in me.polygons:
        if p.normal.z <= .2: continue
        ch = PAINT.get(me.materials[p.material_index].name, 'fixed')
        acc[ch] = acc.get(ch, 0) + p.area * p.normal.z
    tot = sum(acc.values())
    print('PAINT', ' '.join('%s %d%%' % (k, round(100 * acc.get(k, 0) / tot)) for k in ('base', '1', '2', 'fixed')))

def check_plan(S, ob):
    """The model seen from above must keep the plan: same width and length."""
    xs = [v.co.x for v in ob.data.vertices]; ys = [v.co.y for v in ob.data.vertices]; zs = [v.co.z for v in ob.data.vertices]
    plan = [pt for q in S.p['parts'] if 'pts' in q for pt in q['pts']]
    pw = 2 * max(max(x for x, _ in plan), max(q['x1'] for q in S.bars))
    print('PLAN', S.id, 'model %.1f x %.1f x %.1f m' % ((max(xs) - min(xs)) * S.m, (max(ys) - min(ys)) * S.m, (max(zs) - min(zs)) * S.m),
          '| plan width %.1f m' % (pw * S.m), 'OK' if abs((max(xs) - min(xs)) - pw) < .05 else 'DIFFERENT')
