# The ship model recipe in code (docs/design/06-art-style.md -> Ship model recipe). A ship file (fleet.py) only adds heights and shape.
# Units: 1 Blender unit = 1 grid cell. Metres come from art.scale in design/gdd-data.js.
from contextlib import nullcontext
import json, math, os, subprocess
from types import SimpleNamespace
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import kit
from kit import B, part_def

HERE = os.path.dirname(os.path.abspath(__file__))
gdd = kit.gdd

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
BODY = {}        # a ship whose plan has several body parts (a nose and a hull) names ONE outline here (right half, nose to stern); fleet2.py fills it

class Ship:
    """The plan of one class from the pixel art (plan.js) and its real size."""
    def __init__(s, sid):
        s.id = sid
        p = json.loads(subprocess.run(['node', os.path.join(HERE, 'plan.js'), sid], capture_output=True, text=True, check=True).stdout)
        s.p = p
        sc = gdd('art.scale')
        s.body = [mirror(q['pts']) for q in p['parts'] if q['kind'] == 'body']
        if sid in BODY: s.body = [mirror(BODY[sid])]
        s.pods = [q['pts'] for q in p['parts'] if q['kind'] == 'pod']          # right side; draw them with b.sym
        s.fins = [q['pts'] for q in p['parts'] if q['kind'] == 'fin']
        s.bars = [q for q in p['parts'] if q['kind'] == 'bar']
        s.m = sc['cell']                                         # metres per cell, the same in every ship
        s.u = lambda metres: metres / s.m                        # metres -> units
        s.floors, s.F = p['floors'], s.u(sc['floor'])            # floor height, deck to deck
        s.wall, s.door, s.window, s.person = s.u(sc['wall']), s.u(sc['door']), s.u(sc['window']), s.u(sc['person'])
        s.gw, s.gh = p['grid']['w'], p['grid']['h']
        s.top = s.floors * s.F                                   # the grid box: x +-gw/2, y +-gh/2, z 0 .. top
        s.end = p['end']                                         # the stern line
        s.per = p['perFloor']
        s.lab = (s.u(sc['lab'][0]), s.u(sc['lab'][1]))           # the lab room: across, along
        s.engine_x = [(-s.per / 2 + k + .5) for k in range(s.per)]   # one engine slot tile = one thruster, per floor
        print('SCALE', sid, '1 cell = %.2f m' % s.m, 'floor %.3f u' % s.F, 'person %.3f u' % s.person)

    def lab_place(s, gap=.3, wall=.4):
        """Where the lab goes on deck 1, in front of the grid: scale, y of its centre, wall thickness t and the edges of the cross walkway (y0, y1). The lab is the same room on every ship (art.scale.lab,
        16 x 9 m); in a ship too narrow for it, it is scaled down evenly (shape and furniture proportions kept) to the largest scale at
        which its footprint (room + walls of `wall` m) lies inside the hull (the plan less the outer wall), clear of the grid and a
        cross walkway of `gap` cells. scale = min(1, fit). The hull is widest and the lab deepest in the body: the lab sits as far back as it may."""
        inner = kit.offset_poly(s.body[0], s.wall)
        t, w0 = s.u(wall), s.gh / 2 + .12
        y0 = w0 + gap
        sc = 1.0
        while sc > .2:
            w, d = s.lab[0] * sc + 2 * t, s.lab[1] * sc + 2 * t
            a, b = span(inner, y0), span(inner, y0 + d)
            if a and b and min(-a[0], a[1], -b[0], b[1]) >= w / 2:
                return SimpleNamespace(scale=sc, y=y0 + d / 2, t=t, walk=(w0, y0))
            sc = round(sc - .005, 3)
        raise ValueError('no lab fits in ' + s.id)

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
def hull_door(b, S, lo, hi, y, w=2.0):
    """The airlock's outer door on the hull's shoulder: lo(y), hi(y) -> (x, z) of the shoulder panel's lower and upper edge; a hazard frame, a dark door, a lamp."""
    def strip(wm, k0, k1, off, m):
        hw = S.u(wm) / 2; p = []
        for yy, ks in ((y - hw, (k0, k1)), (y + hw, (k1, k0))):
            (x0, z0), (x1, z1) = lo(yy), hi(yy)
            p += [(x0 + (x1 - x0) * k, yy, z0 + (z1 - z0) * k) for k in ks]
        (x0, z0), (x1, z1) = lo(y), hi(y); L = math.hypot(x1 - x0, z1 - z0); sg = 1 if x0 > 0 else -1
        n = (abs(z1 - z0) / L * sg, 0, abs(x1 - x0) / L)
        b.decal([(x + n[0] * off, yy, z + n[2] * off) for x, yy, z in p], m, n)
    strip(w, .06, .94, .004, 'hazard'); strip(w - .6, .16, .84, .010, 'metal_black'); strip(.5, .40, .60, .016, 'lamp_r')

def hexagon(r, cx=0, cy=0, phase=0.0):
    return [(cx + r * math.cos(phase + k * math.pi / 3), cy + r * math.sin(phase + k * math.pi / 3)) for k in range(6)]

def barbette(b, x, y, z, h, r=.34):
    """A laser slot: a raised hexagonal mount, so the gun turns 360 degrees above everything near it. Empty, it shows a dark top."""
    b.prism(hexagon(r, x, y), z - .02, z + h, 'paint_base_dark', top='metal_dark', inset=.04)
    b.decal([(px, py, z + h + .008) for px, py in hexagon(r * .62, x, y)], 'metal_black', (0, 0, 1))
    b.anchor('laser', (x, y, z + h))

GUN = {'r': .3, 'top': .22, 'barrel_z': .14, 'reach': 1.2}   # the gun model: housing radius and height, barrel height and tip, in units

def engine_mount(b, x, z, y, r):
    """An empty engine slot on the stern face: a dark hexagonal socket in a frame. No thruster bought = nothing more."""
    for rr, dy, m in ((r * 1.2, 0, 'metal_dark'), (r, .006, 'metal_black')):
        b.decal([(x + px, y - dy, z + pz) for px, pz in hexagon(rr, phase=math.pi / 6)], m, (0, -1, 0))
    b.anchor('engine', (x, y - .01, z))

def gun(g, x, y, z):
    """Place the gun part on a slot (the game does the same on every laser_ anchor)."""
    g.place(part_def('gun', _gun), (x, y, z))

def _gun(g, x=0, y=0, z=0):
    """Twin laser cannon: a 4.4 m housing 1.6 m tall, barrels 8.7 m. Turns round its anchor; points to +Y."""
    r, t, bz, L = GUN['r'], GUN['top'], GUN['barrel_z'], GUN['reach']
    with g.at((x, y, z)):
        g.prism(hexagon(r), 0, t, 'metal_dark', top='metal_mid', inset=.06)
        for sx in (-.09, .09):
            g.lathe((sx, r * .3, bz), (sx, L, bz), [(0, .055), (1, .04)], 3, 'metal_mid', cap1='laser_glow', phase=math.pi / 2)

THRUSTER = {'r': .35, 'L': .32}   # the outer nozzle: how wide, how far behind the hull it sticks out

def thruster(t, x, y, z):
    """Place the outer nozzle part on an engine slot (the game does the same on every engine_ anchor)."""
    t.place(part_def('thruster', _thruster), (x, y, z))

def _thruster(t):
    """Thruster M1, the rocket: a short copper bell behind a dark collar. Opens backwards (-Y) from its anchor."""
    r, L = THRUSTER['r'], THRUSTER['L']
    t.lathe((0, 0, 0), (0, -L * .35, 0), [(0, r * .9), (1, r * .9)], 8, 'metal_dark', phase=math.pi / 8)
    t.lathe((0, -L * .35, 0), (0, -L, 0), [(0, r * .62), (1, r)], 8, 'lab_copper', cap1='engine_glow', phase=math.pi / 8)

def _slot(t, x, w):
    """A flat outlet: a dark box with a lit slot at its mouth."""
    L = THRUSTER['L']
    t.box(x, -L * .45, -.13, w, L * .9, .26, 'metal_dark', top='metal_mid', inset=.02)
    t.decal([(x + sx * (w / 2 - .05), -L * .9 - .004, sz * .065) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))], 'engine_glow', (0, -1, 0))

def _thruster_m2(t):
    """M2, one turbine: one wide flat outlet."""
    _slot(t, 0, .5)

def _thruster_m3(t):
    """M3, twin turbines: two flat outlets side by side."""
    for x in (-.2, .2): _slot(t, x, .34)

def _thruster_m4(t):
    """M4, the ring drive: a short eight-sided ring whose face glows."""
    r, L = THRUSTER['r'] * 1.08, THRUSTER['L'] * .6
    ring = lambda k, y: [(k * math.cos(math.pi / 8 + i * math.pi / 4), y, k * math.sin(math.pi / 8 + i * math.pi / 4)) for i in range(8)]
    o0, o1, i1 = ring(r, 0), ring(r, -L), ring(r * .58, -L)
    for i in range(8):
        j = (i + 1) % 8
        t.decal([o0[i], o0[j], o1[j], o1[i]], 'metal_dark', (o0[i][0] + o0[j][0], 0, o0[i][2] + o0[j][2]))
        t.decal([o1[i], o1[j], i1[j], i1[i]], 'engine_glow', (0, -1, 0))
    t.decal(i1, 'metal_black', (0, -1, 0))

NOZZLES = (('thruster', _thruster), ('thruster_m2', _thruster_m2), ('thruster_m3', _thruster_m3), ('thruster_m4', _thruster_m4))

def blade(b, pts, zb, z_tip, z_root, m, top):
    """A fin from a plan polygon [tip, tip, root, root]: a sharp ridge from the tip (low) to the root (high). 8 triangles."""
    if kit.poly_area(pts) < 0: pts = [pts[1], pts[0], pts[3], pts[2]]    # counter-clockwise, so the faces are wound outward
    p = [b.vert((x, y, zb)) for x, y in pts]
    (a, c), (d, e) = (pts[0], pts[1]), (pts[2], pts[3])
    rt = b.vert(((a[0] + c[0]) / 2, (a[1] + c[1]) / 2, z_tip))
    rr = b.vert(((d[0] + e[0]) / 2, (d[1] + e[1]) / 2, z_root))
    if math.dist(a, c) < 1e-6:                                            # a sharp tip: one point, no zero-area faces
        b.face((p[3], p[2], p[0]), m); b.face((p[2], p[3], rr), m)
        b.face((p[0], p[2], rr, rt), top); b.face((p[3], p[0], rt, rr), m)
        return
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
    pw = 2 * max([x for x, _ in plan] + [q['x1'] for q in S.bars])
    print('PLAN', S.id, 'model %.1f x %.1f x %.1f m' % ((max(xs) - min(xs)) * S.m, (max(ys) - min(ys)) * S.m, (max(zs) - min(zs)) * S.m),
          '| plan width %.1f m' % (pw * S.m), 'OK' if abs((max(xs) - min(xs)) - pw) < .05 else 'DIFFERENT')

def check_lab(S, ob):
    """The lab on a deck: its room (16 x 9 m, scaled evenly when the ship is narrow) must lie inside the hull less the outer wall
    and in front of the grid. Reports the scale; fails on any overlap."""
    labs = [c for c in ob.children if c.type == 'MESH' and c.get('part') == 'lab']
    if not labs: return True
    inner = kit.offset_poly(S.body[0], S.wall)
    ok = True
    for c in labs:
        sc, (cx, cy) = c.matrix_basis.to_scale().x, c.matrix_basis.translation.xy
        w, d = S.lab[0] * sc / 2, S.lab[1] * sc / 2
        for y in (cy - d, cy + d):
            sp = span(inner, y)
            if not sp or sp[0] > cx - w + 1e-4 or sp[1] < cx + w - 1e-4: ok = False       # outside the hull
        if cy - d < S.gh / 2 and cx - w < S.gw / 2 and cx + w > -S.gw / 2: ok = False        # on the grid
        print('LAB', S.id, 'scale %.3f' % sc, 'room %.1f x %.1f m' % (2 * w * S.m, 2 * d * S.m), 'full %.0f x %.0f m' % (S.lab[0] * S.m, S.lab[1] * S.m),
              'OK' if ok else 'DOES NOT FIT (hull or grid)')
    return ok

def world_bvh(obs):
    """One BVH tree over models and all their placed parts, in world space."""
    verts, polys = [], []
    for o in obs:
        for c in [o] + [c for c in o.children if c.type == 'MESH']:
            M, k = c.matrix_world, len(verts)
            verts += [M @ v.co for v in c.data.vertices]
            polys += [[k + i for i in p.vertices] for p in c.data.polygons]
    return BVHTree.FromPolygons(verts, polys)

def check_swing(S, slots, hulls):
    """Every gun must turn 360 degrees: its barrels sweep a circle that may touch no hull, detail or other gun."""
    trees = [world_bvh(hulls)]
    bad = 0
    for i, (x, y, z) in enumerate(slots):
        zb = z + GUN['barrel_z']
        hit = False
        for k in range(36):
            a = 2 * math.pi * k / 36
            for t in (.45, .7, .95, 1.0):
                r = GUN['reach'] * t
                p = Vector((x + r * math.sin(a), y + r * math.cos(a), zb))
                if any(tr.find_nearest(p, .055)[0] is not None for tr in trees): hit = True
                for j, (x2, y2, z2) in enumerate(slots):
                    if j != i and math.hypot(p.x - x2, p.y - y2) < GUN['r'] + .06 and z2 - .1 < zb < z2 + GUN['top'] + .06: hit = True
        bad += hit
    print('SWING', S.id, '%d guns turn 360 degrees freely' % (len(slots) - bad), 'OK' if not bad else '%d BLOCKED' % bad)
    return not bad

# ---------------------------------------------------------------- decals on sloped faces
GLASS = 'window_glass'     # the crew's windows: dark, glossy, never lit, never blue (user, 2026-12-13)

def bridge(b, L, i, j, y0, y1, n, t0, t1):
    """The bridge or cockpit windows: a row of tall dark panes with thin frames between them, on a Loft face."""
    slope_dashes(b, L, i, j, y0, y1, n, t0, t1, GLASS, fill=.85, out=.01)

def portholes(b, L, i, j, y0, y1, n, t0, t1):
    """Crew portholes along a deck: short dark panes, about a 1.2 m window each."""
    slope_dashes(b, L, i, j, y0, y1, n, t0, t1, GLASS, fill=.4, out=.01)

def fold_rise(L, i, j, ya, yb, t0, t1):
    """How far the real skin stands over a pane laid on it from ya to yb: a hull panel is twisted, and drawn as two triangles folded along
    either diagonal, so its ridge can stand higher than the smooth surface between its corners."""
    on = lambda r, t: (r[i][0] + (r[j][0] - r[i][0]) * t, r[i][1] + (r[j][1] - r[i][1]) * t)
    r0, r1, top = L.ring(ya), L.ring(yb), 0.0
    for a in range(9):
        k = a / 8; y = ya + (yb - ya) * k
        p, q = L.ring(y)[i], L.ring(y)[j]
        nx, nz = q[1] - p[1], -(q[0] - p[0]); l = math.hypot(nx, nz) or 1
        for (y_up, up), (y_lo, lo) in zip(L.secs, L.secs[1:]):
            if y_up == y_lo or not y_lo <= y <= y_up: continue
            s = (y_up - y) / (y_up - y_lo)
            for c in range(9):
                t = t0 + (t1 - t0) * c / 8
                one = ((up[i], 1 - t), (up[j], t - s), (lo[j], s)) if t >= s else ((up[i], 1 - s), (lo[i], s - t), (lo[j], t))
                two = ((up[i], 1 - s - t), (up[j], t), (lo[i], s)) if s + t <= 1 else ((lo[j], s + t - 1), (up[j], 1 - s), (lo[i], 1 - t))
                (x0, z0), (x1, z1) = on(r0, t), on(r1, t)
                for tri in (one, two):
                    x, z = (sum(v[e] * w for v, w in tri) for e in (0, 1))
                    top = max(top, ((x - x0 - (x1 - x0) * k) * nx + (z - z0 - (z1 - z0) * k) * nz) / l)
    return top

def slope_dashes(b, L, i, j, y0, y1, n, t0, t1, m, fill=.6, out=.006):
    """Lit or dark dashes on the face of a Loft between ring points i and j (in that order going round), from y0 to y1."""
    for k in range(n):
        ya = y0 + (y1 - y0) * (k + (1 - fill) / 2) / n; yb = y0 + (y1 - y0) * (k + (1 + fill) / 2) / n
        pts, lift = [], out + fold_rise(L, i, j, ya, yb, t0, t1)
        for y, ts in ((ya, (t0, t1)), (yb, (t1, t0))):
            r = L.ring(y); p, q = r[i], r[j]
            nx, nz = q[1] - p[1], -(q[0] - p[0]); l = math.hypot(nx, nz) or 1
            for t in ts:
                pts.append((p[0] + (q[0] - p[0]) * t + nx / l * lift, y, p[1] + (q[1] - p[1]) * t + nz / l * lift))
        b.decal(pts, m, (nx / l, 0, nz / l))

# ---------------------------------------------------------------- industrial detail for the player's ship (its own model)
def _gpart(name, draw):
    """A machinery piece of the detail layer, 1 x 1 x 1 unit, bottom at z = 0: placed stretched to its tile."""
    return part_def('g_' + name, draw)

def _g_vent(col):
    def d(b):
        b.box(0, 0, 0, 1, 1, 1, 'metal_dark', top=col)
        for k in range(3): decal_rect(b, (0, -.3 + .3 * k, 1.04), (.75, .12), (0, 0, 1), 'metal_black')
    return _gpart('vent_' + col, d)
def _g_hatch(b):
    decal_rect(b, (0, 0, .25), (.9, .9), (0, 0, 1), 'hazard'); b.box(0, 0, 0, .75, .75, 1, 'metal_mid', top='metal_dark')
def _g_pipes(n):
    def d(b):
        for k in range(n): b.box(-.3 + .6 * k / max(1, n - 1), 0, .45, .16, 1, .5, 'metal')
        b.box(0, 0, 0, .9, .12, .45, 'metal_dark')
    return _gpart('pipes%d' % n, d)
def _g_tank(b):
    b.lathe((0, -.5, .5), (0, .5, .5), [(0, .35), (.12, .5), (.88, .5), (1, .35)], 6, ['metal_mid', 'metal_light', 'metal_mid'])
def _g_radiator(b):
    for k in range(5): b.box(-.4 + .2 * k, 0, 0, .08, 1, 1, 'metal_light' if k % 2 else 'metal_mid')
def _g_box(col):
    def d(b):
        b.box(0, 0, 0, 1, .6, .6, col, top='metal_light'); b.box(.15, -.1, .6, .4, .3, .4, 'metal_dark')
    return _gpart('box_' + col, d)
def _g_mast(lamp):
    def d(b):
        b.box(0, 0, 0, .3, .3, .1, 'metal_dark'); b.box(0, 0, 0, .08, .08, 1, 'metal'); b.box(0, 0, 1, .14, .14, .08, lamp)
    return _gpart('mast_' + lamp, d)
def _g_conduit(b):
    b.box(0, 0, 0, .25, 1, 1, 'metal_dark', top='metal_mid')

def greeble(b, S, x0, y0, x1, y1, z, hmax, seed, avoid=(), density=.75, paint=.15):
    """Fill a flat rectangle of a roof with machinery, each piece a library part stretched to its tile:
    vents, hatches, pipe runs, tanks, radiators, boxes, masts, conduits. Nothing is taller than hmax; nothing touches the circles
    in avoid [(x, y, r)]. Sizes are real: a tile is about 3 m."""
    import random
    rnd = random.Random(seed)
    u = S.u
    c = u(3.2)
    nx, ny = max(1, int((x1 - x0) / c)), max(1, int((y1 - y0) / c))
    cw, ch = (x1 - x0) / nx, (y1 - y0) / ny
    for i in range(nx):
        for j in range(ny):
            if rnd.random() > density: continue
            cx, cy = x0 + (i + .5) * cw, y0 + (j + .5) * ch
            if any(math.hypot(cx - ax, cy - ay) < ar + max(cw, ch) * .5 for ax, ay, ar in avoid): continue
            kind = rnd.choice('vvhhppttrrbbmk')
            col = 'paint_1' if rnd.random() < paint else 'metal_mid'
            w, d = cw * .8, ch * .8
            h = min(hmax, u(rnd.choice((.6, 1.0, 1.5))))
            if kind == 'v': b.place(_g_vent(col), (cx, cy, z), 0, (w, d, h))
            elif kind == 'h': b.place(_gpart('hatch', _g_hatch), (cx, cy, z), 0, (w, d, min(h, u(.36))))
            elif kind == 'p': b.place(_g_pipes(rnd.choice((2, 3))), (cx, cy, z), 0, (w, ch, h))
            elif kind == 't':
                r = min(w, h * 2) * .9
                b.place(_gpart('tank', _g_tank), (cx, cy, z), 0, (r, d, r))
            elif kind == 'r': b.place(_gpart('radiator', _g_radiator), (cx, cy, z), 0, (w, d, h))
            elif kind == 'b': b.place(_g_box(col), (cx, cy, z), 0, (w, d, h))
            elif kind == 'm': b.place(_g_mast(rnd.choice(('lamp_r', 'lamp_y', 'lamp_g'))), (cx, cy, z), 0, (u(4), u(4), min(hmax, u(4))))
            elif kind == 'k': b.place(_gpart('conduit', _g_conduit), (cx, cy, z), 0, (u(3.2), ch, u(.5)))

# ---------------------------------------------------------------- furniture inside, at human size (metres)
def _key(name, a, k):
    f = lambda v: str(round(v, 3) if isinstance(v, float) else v)
    return name + ''.join(':' + f(v) for v in a) + ''.join(':%s=%s' % (kk, f(v)) for kk, v in sorted(k.items()))

def open_below(draw):
    """A library part without its undersides: rooms are only seen from above."""
    def f(b):
        mesh = b.mesh
        b.mesh = lambda name: strip_undersides(mesh(name))
        draw(b)
    return f

def part(fn):
    """A Props piece placed as a copy of one library part: fn(s, x, y, rot, *params) draws it; the key is its name and params."""
    def wrap(s, x, y, rot=0, *a, **k):
        if s.direct: return fn(s, x, y, rot, *a, **k)
        key = part_def(_key(fn.__name__, a, k), open_below(lambda b: fn(Props(b, s.S, 0, direct=True), 0, 0, 0, *a, **k)))
        s.b.place(key, (x, y, s.z), math.radians(rot))
    return wrap

def part_norot(fn):
    """The same for pieces without a facing: fn(s, x, y, *params); rot may still be given as a keyword."""
    def wrap(s, x, y, *a, rot=0, **k):
        if s.direct: return fn(s, x, y, *a, **k)
        key = part_def(_key(fn.__name__, a, k), open_below(lambda b: fn(Props(b, s.S, 0, direct=True), 0, 0, *a, **k)))
        s.b.place(key, (x, y, s.z), math.radians(rot))
    return wrap

class Props:
    """Rooms at human size, in the inside style (the user's references): light grey chamfered furniture on dark frames,
    yellow corner accents, thin cyan light strips, cyan screens. Fixed colours only, never the paint.
    Sizes in metres; x, y in units; rot in degrees. A piece faces +Y: its user stands at -Y, its screens look back at them."""
    L, M, DK, Y, GLOW = 'furn_light', 'furn_mid', 'furn_dark', 'furn_yellow', 'trim_glow'
    def __init__(s, b, S, z, direct=False):
        b.gap = .002                                             # rooms are seen from near: details lie closer than on a hull
        s.b, s.S, s.z, s.u, s.direct = b, S, z, S.u, direct      # direct: draw into b (inside a library part) instead of placing copies
    def _at(s, x, y, rot, z=0):
        return s.b.at((x, y, s.z + z), rz=math.radians(rot))
    def box(s, x, y, w, d, h, m, z=0, top=None, chamfer=0):            # metres, local to the current transform
        s.b.box(s.u(x), s.u(y), s.u(z), s.u(w), s.u(d), s.u(h), m, top=top, chamfer=s.u(chamfer))
    def face(s, x, y, z, w, h, m, n=(0, -1, 0)):
        """A flat decal on a face (metres, local): n = (0, +-1, 0) for front/back faces, (+-1, 0, 0) for sides, (0, 0, 1) for tops."""
        decal_rect(s.b, (s.u(x), s.u(y), s.u(z)), (s.u(w), s.u(h)), n, m)

    # ---- furniture
    @part
    def locker(s, x, y, rot=0):
        with s._at(x, y, rot):
            s.box(0, 0, .7, .55, .12, s.DK); s.box(0, 0, .7, .55, 2.0, s.L, z=.12, chamfer=.06)
            s.face(0, -.28, 1.12, .03, 1.8, s.M); s.face(.25, -.28, 2.0, .2, .14, s.Y); s.face(-.25, -.28, 2.0, .2, .14, s.Y)
            s.face(.12, -.28, 1.2, .04, .3, s.GLOW)
    @part
    def desk(s, x, y, rot=0, w=1.6, d=.8, glow=True):
        with s._at(x, y, rot):
            s.box(0, 0, w, d, .08, s.L, z=.68, chamfer=.08)
            for e in (-1, 1): s.box(e * (w / 2 - .1), 0, .12, d - .1, .68, s.DK)
            if glow: s.face(0, -d / 2 - .015, .72, w - .3, .03, s.GLOW)       # 15 mm proud of the front: no flicker
            s.face(-w / 2 + .12, -d / 2 - .015, .72, .2, .06, s.Y)
    @part
    def console(s, x, y, rot=0, screens=2):
        s.desk(x, y, rot, 1.6, .8)
        with s._at(x, y, rot):
            for k in range(screens):
                dx = (k - (screens - 1) / 2) * .62
                s.box(dx, .28, .58, .05, .42, s.DK, z=.85)
                s.face(dx, .24, 1.06, .5, .34, 'screen'); s.face(dx - .1, .225, 1.12, .22, .025, s.GLOW); s.face(dx + .08, .225, .99, .14, .1, s.GLOW)   # 15 mm apart: no flicker
    @part
    def seat(s, x, y, rot=0, m=None):
        """A tall-backed chair on a pedestal with a glowing ring. m = the cushion colour (yellow for the command seat)."""
        with s._at(x, y, rot):
            s.b.decal([(px, py, s.u(.004)) for px, py in hexagon(s.u(.36))], s.GLOW, (0, 0, 1))
            s.b.prism(hexagon(s.u(.3)), 0, s.u(.08), s.DK)
            s.box(0, 0, .55, .5, .1, m or s.L, z=.42)
            s.box(0, -.25, .5, .08, .8, s.M, z=.5)
            s.face(-.2, -.205, .9, .03, .6, s.GLOW, (0, 1, 0)); s.face(.2, -.205, .9, .03, .6, s.GLOW, (0, 1, 0))
    @part_norot
    def stool(s, x, y):
        with s._at(x, y, 0):
            s.box(0, 0, .42, .42, .49, s.DK, top=s.L)
    @part
    def table(s, x, y, rot=0, seats=4):
        with s._at(x, y, rot):
            s.box(0, 0, .3, .3, .72, s.DK)
            s.box(0, 0, 1.0, 1.8, .06, s.L, z=.72, chamfer=.25)
            s.face(0, 0, .785, .04, 1.3, s.GLOW, (0, 0, 1))
        for k in range(seats):
            dx, dy = (-.7, .7)[k % 2] * s.u(1), (-.45, .45)[k // 2] * s.u(1)
            a = math.radians(rot)
            s.stool(x + dx * math.cos(a) - dy * math.sin(a), y + dx * math.sin(a) + dy * math.cos(a))
    @part
    def bunk(s, x, y, rot=0):
        """A double bunk, 2.1 x 1 m: grey frame, yellow blankets, a light strip under the upper bed."""
        with s._at(x, y, rot):
            for e in (-1, 1): s.box(0, e * 1.06, 1.0, .08, 2.0, s.DK)
            for zz in (.25, 1.35):
                s.box(0, 0, 1.0, 2.1, .2, s.L if zz > 1 else s.Y, z=zz)                      # the lower bed is seen only at its edge
            s.box(0, -.15, .92, 1.6, .12, s.Y, z=1.55); s.box(0, .8, .7, .3, .1, s.L, z=1.55)
            s.face(-.5, 0, 1.3, .02, 1.9, s.GLOW, (-1, 0, 0))
    @part
    def crate(s, x, y, rot=0, c='furn_yellow', top=None):
        """A chamfered crate 1.2 m, with a dark band; top = a second, smaller crate on it."""
        with s._at(x, y, rot):
            s.box(0, 0, 1.2, 1.2, 1.0, c, chamfer=.12, top=c); s.face(0, -.601, .5, 1.21, .12, s.DK)
            if top: s.box(0, 0, 1.0, 1.0, .8, top, z=1.0, chamfer=.1)
    def crates(s, x, y, rot=0, n=3, m=None):
        """A row of n crates along the piece's y, colours from the reference (yellow, olive, light, mid) unless m is given."""
        cols = (s.Y, 'mod_cargo', s.L, s.M)
        a = math.radians(rot)
        for k in range(n):
            c = m or cols[(k + int(abs(x) * 7 + abs(y) * 3)) % 4]
            yy = s.u((k - (n - 1) / 2) * 1.3)
            s.crate(x - yy * math.sin(a), y + yy * math.cos(a), rot, c, (m or cols[(k + 1) % 4]) if k % 2 == 0 else None)
    @part_norot
    def tank(s, x, y, r=1.0, h=2.8, m=None, glow=None):
        u = s.u
        s.b.lathe((x, y, s.z), (x, y, s.z + u(h)), [(0, u(r)), (.1, u(r)), (.1, u(r * .9)), (.94, u(r * .9)), (1, u(r * .8))], 6,
                  [s.Y, s.DK, m or s.L, s.DK], cap1=glow or s.M)
    @part
    def pump(s, x, y, rot=0):
        with s._at(x, y, rot):
            s.box(0, 0, 1.4, 1.0, .3, s.DK)
            s.b.lathe((0, s.u(-.45), s.u(.78)), (0, s.u(.45), s.u(.78)), [(0, s.u(.45)), (.2, s.u(.45)), (.25, s.u(.4)), (1, s.u(.4))], 6, [s.Y, s.Y, s.L], cap0=s.DK, cap1=s.DK)
            s.box(.55, 0, .2, .2, 2.4, s.M); s.face(.55, -.102, 1.6, .12, .4, s.GLOW)
    @part
    def cells(s, x, y, rot=0):
        with s._at(x, y, rot):
            s.box(0, 0, 1.2, .5, 1.9, s.DK, top=s.L)
            for k in range(4): s.face(0, -.252, .3 + k * .4, .9, .2, 'core_glow')
    @part_norot
    def fan(s, x, y, size=1.6):
        with s._at(x, y, 0):
            s.box(0, 0, size, size, .12, s.DK)
            for k in range(4): s.face(0, -size * .3 + k * size * .2, .125, size * .8, .06, s.M, (0, 0, 1))
    @part_norot
    def plant(s, x, y):
        """A plant in a white hexagonal pot."""
        u = s.u
        s.b.lathe((x, y, s.z), (x, y, s.z + u(.55)), [(0, u(.28)), (.2, u(.36)), (1, u(.4))], 6, [s.DK, s.L], cap1='rock_dark')
        s.b.lathe((x, y, s.z + u(.5)), (x, y, s.z + u(1.3)), [(0, u(.15)), (.4, u(.55)), (1, u(.05))], 5, 'land', phase=.4)
    @part_norot
    def hoist(s, x, y, h=4.4):
        """The ammunition lift under a gun: a column from the magazine up to the gun mount."""
        u = s.u
        s.b.lathe((x, y, s.z), (x, y, s.z + u(h)), [(0, u(1.0)), (.12, u(1.0)), (.15, u(.8)), (1, u(.8))], 6, ['hazard', s.DK, s.M])
        for zz in (1.2, 2.6): s.b.lathe((x, y, s.z + u(zz)), (x, y, s.z + u(zz + .12)), [(0, u(.83)), (1, u(.83))], 6, s.GLOW)
    def pipes(s, x0, y0, x1, y1, n=2, h0=.6, r=.25, m=None):
        """Pipes along a wall from (x0, y0) to (x1, y1), at heights h0, h0 + 0.7 ..."""
        u = s.u
        for k in range(n):
            zz = s.z + u(h0 + .7 * k)
            s.b.lathe((x0, y0, zz), (x1, y1, zz), [(0, u(r)), (1, u(r))], 4, m or (s.L, s.Y, s.M)[k % 3], phase=math.pi / 4)
    @part
    def stairs(s, x, y, rot=0, w=1.4, steps=10):
        """Stairs up to the next floor (5 m)."""
        with s._at(x, y, rot):
            for k in range(steps):
                s.box(0, -1.8 + k * .4, w, .4, .25 + k * .25, s.M, top=s.L)
                s.face(0, -1.8 + k * .4 - .19, .25 + k * .25 + .002, w, .06, s.Y, (0, 0, 1))
            for e in (-1, 1): s.box(e * (w / 2 + .04), 0, .06, steps * .4, .06, s.Y, z=1.0 + steps * .12)
    @part
    def ladder(s, x, y, rot=0, up=True):
        """A ladder between two decks, climbed from -Y with its back to +Y: up = it starts here on a hazard pad; else its hatch in this deck, with a rail."""
        with s._at(x, y, rot):
            if up:
                s.face(0, -.45, .07, 1.2, .9, 'hazard', (0, 0, 1)); s.face(0, -.45, .09, .8, .5, 'metal_black', (0, 0, 1))
                for e in (-1, 1): s.box(e * .32, 0, .1, .1, 4.86, s.Y)
                for k in range(7): s.box(0, 0, .56, .06, .06, s.L, z=.4 + k * .66)
            else:
                s.face(0, 0, .07, 1.2, 1.0, 'hazard', (0, 0, 1)); s.face(0, 0, .09, .9, .7, 'metal_black', (0, 0, 1))
                for e in (-1, 1): s.box(e * .62, 0, .06, 1.0, 1.0, s.Y)
                s.box(0, .5, 1.3, .06, 1.0, s.Y)
    def rail(s, x0, y0, x1, y1, h=1.0):
        u = s.u; L = math.hypot(x1 - x0, y1 - y0); n = max(2, int(L / u(2.5)))
        for k in range(n + 1):
            t = k / n
            s.b.box(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, s.z, u(.08), u(.08), u(h), s.DK)
        rot = math.degrees(math.atan2(-(x1 - x0), y1 - y0))
        with s._at((x0 + x1) / 2, (y0 + y1) / 2, rot):
            s.box(0, 0, .08, L * s.S.m, .06, s.Y, z=h)
    def light(s, x0, y0, x1, y1, m='lamp_b', w=.15):
        """A light strip set into the deck."""
        u = s.u
        if abs(x1 - x0) > abs(y1 - y0): decal_rect(s.b, ((x0 + x1) / 2, (y0 + y1) / 2, s.z + .003), (abs(x1 - x0), u(w)), (0, 0, 1), m)
        else: decal_rect(s.b, ((x0 + x1) / 2, (y0 + y1) / 2, s.z + .003), (u(w), abs(y1 - y0)), (0, 0, 1), m)
    @part
    def door(s, x, y, rot=0, w=1.6):
        """A doorway: a dark frame with yellow corners and a light strip over it."""
        with s._at(x, y, rot):
            for e in (-1, 1):
                s.box(e * (w / 2 + .15), 0, .34, .5, 2.62, s.DK, top=s.Y); s.face(e * (w / 2 + .15), -.266, 2.45, .34, .3, s.Y)
            s.box(0, 0, w + .6, .5, .25, s.DK, z=2.35); s.face(0, -.252, 2.47, w, .06, s.GLOW)

    # ---- pieces of the big ships' rooms (art/rooms.py)
    @part
    def shower(s, x, y, rot=0):
        """A shower, 1 x 1 m: a tray, a tiled back, glass at one side."""
        with s._at(x, y, rot):
            s.box(0, 0, 1.0, 1.0, .1, s.L); s.box(0, .46, 1.0, .08, 2.1, s.M, z=.1); s.box(.46, -.04, .06, .9, 1.9, 'glass', z=.1)
            s.box(0, .3, .3, .3, .06, s.DK, z=2.0); s.face(0, .41, 1.2, .08, .7, s.GLOW)
    @part
    def toilet(s, x, y, rot=0):
        with s._at(x, y, rot):
            s.box(0, .28, .5, .2, 1.0, s.L); s.box(0, -.08, .42, .56, .42, s.L, chamfer=.12); s.face(0, -.1, .425, .24, .34, s.DK, (0, 0, 1))
    @part
    def sink(s, x, y, rot=0, w=1.2):
        """A washstand with a lit mirror."""
        with s._at(x, y, rot):
            s.box(0, 0, w, .55, .85, s.L, top=s.M); s.face(0, -.02, .855, w * .5, .3, 'metal_black', (0, 0, 1))
            s.box(0, .24, w, .06, .8, s.DK, z=1.1); s.face(0, .2, 1.5, w * .85, .6, 'glass'); s.face(0, .185, 1.84, w * .85, .05, s.GLOW)
    @part
    def shelf(s, x, y, rot=0, v=0, w=2.6):
        """A pallet rack of a store, w x 1.1 m, 2.6 m high: yellow posts, two decks, crates on both; v: 0..2, another load."""
        cols = (('furn_yellow', s.L, 'mod_cargo'), ('mod_cargo', s.M, s.L), (s.L, 'mod_cargo', s.M))[v % 3]
        with s._at(x, y, rot):
            for e in (-1, 1): s.box(e * (w / 2 - .05), 0, .1, 1.1, 2.6, s.Y)
            for k, zz in enumerate((.12, 1.4)):
                if k: s.box(0, 0, w - .2, 1.1, .1, s.DK, z=zz)
                for j in range(2):
                    if (j + k + v) % 4 == 3: s.box((j - .5) * w * .45, 0, .8, .8, .5, cols[2], z=zz + .1)
                    else: s.box((j - .5) * w * .45, 0, w * .4, .96, .85 + .12 * ((j + v) % 2), cols[(j + k) % 3], z=zz + .1)
    @part
    def case(s, x, y, rot=0, c='furn_yellow', top=None):
        """A plain crate of a full hold, 1.2 m, with a dark band; top = a smaller one on it (`crate` is the chamfered one for a room with few)."""
        with s._at(x, y, rot):
            s.box(0, 0, 1.2, 1.2, 1.0, c); s.face(0, -.615, .5, 1.2, .12, s.DK); s.face(0, 0, 1.012, .7, .7, s.DK, (0, 0, 1)) if not top else s.box(.05, 0, .95, 1.0, .8, top, z=1.0)
    @part
    def planter(s, x, y, rot=0, w=2.4):
        """A hydroponic trough with greens under a lamp bar."""
        u = s.u
        with s._at(x, y, rot):
            s.box(0, 0, w, .9, .55, s.L, top='rock_dark'); s.face(0, -.455, .28, w * .9, .05, s.GLOW)
            for k in range(2):
                px = (k - .5) * w * .46
                s.b.lathe((u(px), 0, u(.5)), (u(px), 0, u(1.15 + .15 * (k % 2))), [(0, u(.1)), (.35, u(.5)), (1, u(.1))], 5, 'lab_leaf' if k % 2 else 'land', phase=.4 * k)
            for e in (-1, 1): s.box(e * (w / 2 - .06), .4, .08, .08, 1.7, s.DK, z=.55)
            s.box(0, .3, w, .28, .1, s.DK, z=2.2); s.face(0, .155, 2.25, w * .9, .06, 'lamp_y')
    @part
    def medbed(s, x, y, rot=0):
        """A sick bay bed under a scanner arch, a screen at its head."""
        with s._at(x, y, rot):
            s.box(0, 0, .5, 1.5, .5, s.DK); s.box(0, 0, .9, 2.1, .16, s.L, z=.5, chamfer=.1); s.box(0, .75, .6, .35, .1, s.M, z=.66)
            for e in (-1, 1): s.box(e * .62, -.2, .12, .5, 1.5, s.L)
            s.box(0, -.2, 1.36, .5, .16, s.L, z=1.5); s.face(0, -.2, 1.665, 1.1, .1, s.GLOW, (0, 0, 1))
            s.box(0, 1.12, .8, .06, .5, s.DK, z=1.1); s.face(0, 1.07, 1.35, .7, .4, 'screen')
    @part
    def helm(s, x, y, rot=0, w=4.0):
        """The pilots' desk across the bridge's front: a middle part and two wings turned to the seats, a row of screens."""
        with s._at(x, y, rot):
            s.box(0, 0, w * .5, .9, .8, s.DK, top=s.L); s.face(0, -.47, .7, w * .46, .04, s.GLOW)
            for k in (-1, 0, 1):
                s.box(k * w * .16, .3, w * .15, .06, .45, s.DK, z=.85); s.face(k * w * .16, .255, 1.08, w * .14, .36, 'screen')
        for e in (-1, 1):
            a = math.radians(rot); px, py = e * w * .37, -.3
            with s._at(x + s.u(px * math.cos(a) - py * math.sin(a)), y + s.u(px * math.sin(a) + py * math.cos(a)), rot - e * 28):
                s.box(0, 0, w * .28, .9, .76, s.DK, top=s.L); s.box(0, .3, w * .24, .06, .45, s.DK, z=.82); s.face(0, .255, 1.05, w * .22, .36, 'screen'); s.face(0, -.47, .66, w * .24, .04, s.Y)
    @part_norot
    def reactor(s, x, y, r=1.7, h=3.6):
        """The ship's reactor: a hexagonal core with lit bands in a cage of six posts on a hazard plinth."""
        u = s.u
        s.b.prism(hexagon(u(r * 1.45), x, y), s.z, s.z + u(.2), 'hazard', top=s.DK)
        s.b.lathe((x, y, s.z + u(.2)), (x, y, s.z + u(h)), [(0, u(r)), (.14, u(r)), (.18, u(r * .72)), (.42, u(r * .72)), (.42, u(r * .8)), (.56, u(r * .8)), (.56, u(r * .72)), (.8, u(r * .72)), (.84, u(r)), (1, u(r * .8))], 6,
                  [s.M, s.DK, 'core_glow', s.DK, s.L, s.DK, 'core_glow', s.DK, s.M], cap1=s.DK)
        for k in range(6):
            a = math.pi / 3 * k + math.pi / 6
            s.b.box(x + u(r * 1.22) * math.cos(a), y + u(r * 1.22) * math.sin(a), s.z + u(.2), u(.22), u(.22), u(h - .5), s.Y)
    @part
    def loader(s, x, y, rot=0):
        """A small electric loader: a cab, a mast, a fork with a crate."""
        with s._at(x, y, rot):
            s.box(0, -.5, 1.2, 1.5, .55, s.Y, z=.15, chamfer=.12); s.box(0, -.95, 1.0, .5, .45, s.DK, z=.7)
            for e in (-1, 1): s.box(e * .42, .38, .1, .12, 2.0, s.DK, z=.1); s.box(e * .3, .95, .14, 1.0, .07, s.M, z=.1)
            s.box(0, .98, .95, .9, .7, 'mod_cargo', z=.18); s.box(0, -.35, 1.1, .9, .06, s.M, z=1.85)
            for e in (-1, 1): s.box(e * .5, -.75, .06, .06, 1.2, s.DK, z=.68)
    @part
    def bench(s, x, y, rot=0, w=2.0):
        with s._at(x, y, rot):
            s.box(0, 0, w, .4, .08, s.L, z=.4)
            for e in (-1, 1): s.box(e * (w / 2 - .2), 0, .1, .34, .4, s.DK)
    @part
    def pingpong(s, x, y, rot=0):
        with s._at(x, y, rot):
            s.box(0, 0, 1.2, 1.6, .7, s.DK); s.box(0, 0, 1.5, 2.7, .06, 'mod_engine', z=.7); s.face(0, 0, .765, .04, 2.7, s.L, (0, 0, 1)); s.box(0, 0, 1.7, .04, .16, s.L, z=.76)
    @part
    def press(s, x, y, rot=0):
        """A machine tool of the workshop: a bed, a gantry with a head, a control box."""
        with s._at(x, y, rot):
            s.box(0, 0, 2.2, 1.2, .8, s.L, top=s.DK, chamfer=.1); s.face(0, 0, .805, 1.4, .8, 'metal_black', (0, 0, 1))
            for e in (-1, 1): s.box(e * .95, .1, .22, .5, 1.3, s.M, z=.8)
            s.box(0, .1, 2.1, .5, .35, s.Y, z=2.1); s.box(.2, .1, .4, .4, .6, s.DK, z=1.5)
            s.box(1.35, -.3, .35, .35, 1.3, s.DK); s.face(1.35, -.48, 1.1, .28, .24, 'screen')

    # ---- rows of equipment against a wall
    UNIT = {'lockers': (.6, 2.0), 'cells': (.6, 2.0), 'screens': (.8, 1.2), 'racks': (.7, 1.8), 'galley': (.7, 1.0), 'charges': (.7, 2.2),
            'capsules': (2.2, 2.4), 'suits': (1.0, 2.2), 'servers': (.6, 2.0), 'tools': (.7, 1.8), 'pipes': (1.0, 3.2)}   # standard depth, height (m)
    def bank(s, x0, y0, x1, y1, d, h, kind, side=1):
        """A row of equipment against a wall, from (x0, y0) to (x1, y1) (along x or y), d deep (m) on the given side, h tall:
        copies of one standard unit of its kind (about 0.9 m wide, screens and cells more), stretched to fill the row, with an end panel at each end.
        kind: lockers | cells | screens | racks | galley | charges | capsules | suits | servers | tools | pipes."""
        u = s.u
        d0, h0 = s.UNIT[kind]
        along_y = abs(y1 - y0) > abs(x1 - x0)
        L = abs(y1 - y0) if along_y else abs(x1 - x0)
        n = max(1, round(L * s.S.m / {'capsules': 1.1, 'screens': 1.6, 'cells': 1.2, 'pipes': 1.6}.get(kind, .9)))
        lo = min(y0, y1) if along_y else min(x0, x1)
        uw = L / n * s.S.m
        for k in range(n):
            t = lo + (k + .5) * L / n
            f = (t - lo) / L if L else 0                                             # a slanted wall: each unit stands at the wall beside it
            if along_y:
                xw = (x0 if y0 < y1 else x1) + ((x1 if y0 < y1 else x0) - (x0 if y0 < y1 else x1)) * f
                loc, rot = (xw + side * u(d), t, s.z), 90 * side
            else:
                yw = (y0 if x0 < x1 else y1) + ((y1 if x0 < x1 else y0) - (y0 if x0 < x1 else y1)) * f
                loc, rot = (t, yw + side * u(d), s.z), (180 if side > 0 else 0)
            if along_y and side > 0 or not along_y and side < 0: kk = k
            else: kk = n - 1 - k                                                     # so the ends are the row's ends after turning
            todo = [('unit:%s:%d' % (kind, k % 2), lambda b, kind=kind, v=k % 2: Props(b, s.S, 0, direct=True).unit(kind, v), (uw, d / d0, h / h0))]
            if kk == 0: todo.append(('unit_end:' + kind, lambda b, kind=kind: Props(b, s.S, 0, direct=True).unit_end(kind), (uw, d / d0, h / h0)))
            if kk == n - 1: todo.append(('unit_end:' + kind, lambda b, kind=kind: Props(b, s.S, 0, direct=True).unit_end(kind), (-uw, d / d0, h / h0)))
            for key, draw, sc in todo:
                if s.direct:
                    with s.b.at(loc, rz=math.radians(rot), scale=sc): draw(s.b)
                else:
                    s.b.place(part_def(key, draw), loc, math.radians(rot), sc)
    def unit_end(s, kind):
        """The side panel at the left end of a row (x = -0.5 m), facing -x."""
        d, h = s.UNIT[kind]; dark = kind in ('charges', 'servers', 'cells', 'pipes')
        s.b.decal([(s.u(-.5), 0, 0), (s.u(-.5), s.u(d), 0), (s.u(-.5), s.u(d), s.u(h)), (s.u(-.5), 0, s.u(h))], s.DK if dark else s.M, (-1, 0, 0))
    def unit(s, kind, v):
        """One unit of a row, 1 m wide (x), its standard depth (back at +y) and height; its front at y = 0 faces -y.
        Only the front and the top are drawn: the back is against a wall, the sides against the next unit. v: 0 or 1, a small variation."""
        d, h = s.UNIT[kind]
        dark = kind in ('charges', 'servers', 'cells', 'pipes')
        s.face(0, 0, h / 2, 1.0, h, s.DK if dark else s.L)
        s.b.decal([(s.u(-.5), 0, s.u(h)), (s.u(.5), 0, s.u(h)), (s.u(.5), s.u(d), s.u(h)), (s.u(-.5), s.u(d), s.u(h))], s.M if dark else s.L, (0, 0, 1))
        lay = [0]
        def f(x, z, w, hh, m):                                                           # each detail 16 mm in front of the last: overlapping
            lay[0] += 1; s.face(x, -.009 - .016 * lay[0], z, w, hh, m)                   # decals never share a plane
        f(0, h - .1, 1.0, .12, s.Y)                                                      # yellow band on top
        if not dark: f(0, .06, 1.0, .05, s.GLOW)                                         # light strip at the foot (not on the dark machines)
        if kind == 'lockers':
            f(.5, h / 2, .03, h * .8, s.M); f(0, h * .55, .04, .3, s.GLOW if v else 'lamp_g')
        elif kind == 'cells':
            for r in range(3): f(0, .4 + r * .5, .7, .18, 'core_glow')
        elif kind == 'screens':
            f(0, 1.3, .75, .45, 'screen'); f(-.1, 1.38, .4, .03, s.GLOW); f(0, .9, .5, .05, s.Y if v else s.GLOW)
        elif kind == 'racks':
            for r in range(3): f(0, .3 + r * .6, .75, .4, (s.Y, 'mod_cargo', s.M)[(v + r) % 3])
        elif kind == 'galley':
            f(0, .95, .8, .05, s.M); f(0, 1.6, .65, .5, s.DK); f(0, .45, .4, .3, s.M)
        elif kind == 'charges':
            for r in range(2): f(0, .55 + r * .9, .7, .55, 'mod_laser')
        elif kind == 'capsules':
            for zz in (.25, 1.3):
                f(0, zz + .42, .8, .78, s.DK); f(0, zz + .14, .7, .1, s.Y); f(0, zz + .76, .5, .05, 'window')
        elif kind == 'suits':
            f(0, 1.0, .5, 1.1, s.L); f(0, 1.15, .3, .25, s.Y); f(0, 1.75, .3, .3, s.M); f(0, 1.75, .2, .12, 'glass')
        elif kind == 'servers':
            f(0, 1.0, .8, 1.7, 'metal_black')
            for r in range(3): f(-.25 + r * .25, .5 + (r + v) % 3 * .5, .08, .05, (s.GLOW, 'lamp_g', 'lamp_y')[(v + r) % 3])
        elif kind == 'tools':
            f(0, 1.5, .8, .8, s.DK); f(0, 1.5, .1, .5, s.Y if v else s.L); f(0, .85, .85, .05, s.Y)
        elif kind == 'pipes':         # a wall of pipes and valves (technical rooms)
            for r in range(3): f(0, .5 + r * .6, 1.0, .12, (s.M, s.Y, s.DK)[(r + v) % 3])
            f(0, 1.2, .2, .3, s.GLOW if v else 'lamp_g')
    def wall_y(s, x, y0, y1, h=1.6, gaps=(), t=.3):
        """A partition wall along y at x, with door gaps [(y, width m)]."""
        u = s.u; cuts = sorted([(gy - u(w) / 2, gy + u(w) / 2) for gy, w in gaps]); a = min(y0, y1); end = max(y0, y1)
        for g0, g1 in cuts + [(end, end)]:
            if g0 - a > .01: s.b.box(x, (a + g0) / 2, s.z, u(t), g0 - a, u(h), s.DK, top=s.L)
            a = g1
    def wall_x(s, y, x0, x1, h=1.6, gaps=(), t=.3):
        """A partition wall along x at y, with door gaps [(x, width m)]."""
        u = s.u; cuts = sorted([(gx - u(w) / 2, gx + u(w) / 2) for gx, w in gaps]); a = min(x0, x1); end = max(x0, x1)
        for g0, g1 in cuts + [(end, end)]:
            if g0 - a > .01: s.b.box((a + g0) / 2, y, s.z, g0 - a, u(t), u(h), s.DK, top=s.L)
            a = g1

    # ---- light, walkways and the bigger pieces
    def lamps(s, x0, y0, x1, y1, kind, every=7.0):
        """Ceiling lights over a room, about every `every` metres: anchors light_<kind> 3.5 m above the deck (data/lights.json)."""
        nx = max(1, round(abs(x1 - x0) * s.S.m / every)); ny = max(1, round(abs(y1 - y0) * s.S.m / every))
        for i in range(nx):
            for j in range(ny):
                s.b.anchor('light_' + kind, (x0 + (x1 - x0) * (i + .5) / nx, y0 + (y1 - y0) * (j + .5) / ny, s.z + s.u(3.5)))
    def walk(s, x0, y0, x1, y1, every=2.2):
        """A grated walkway with yellow edges, set into the deck."""
        u, z = s.u, s.z
        cx, cy, w, d = (x0 + x1) / 2, (y0 + y1) / 2, abs(x1 - x0), abs(y1 - y0)
        decal_rect(s.b, (cx, cy, z + .002), (w, d), (0, 0, 1), s.M)
        along_y = d > w
        L = d if along_y else w; n = max(1, int(L * s.S.m / every))
        for k in range(n):
            t = -L / 2 + (k + .5) * L / n
            decal_rect(s.b, (cx, cy + t, z + .004) if along_y else (cx + t, cy, z + .004), (w * .86, u(.12)) if along_y else (u(.12), d * .86), (0, 0, 1), s.DK)
        for e in (-1, 1):
            if along_y: decal_rect(s.b, (cx + e * (w / 2 - u(.08)), cy, z + .005), (u(.12), d), (0, 0, 1), s.Y)
            else: decal_rect(s.b, (cx, cy + e * (d / 2 - u(.08)), z + .005), (w, u(.12)), (0, 0, 1), s.Y)
    @part_norot
    def holo_table(s, x, y, r=1.6):
        """The command table: a hexagon with a yellow rim and screens, the ship's hologram over it."""
        u = s.u
        s.b.prism(hexagon(u(r), x, y), s.z, s.z + u(.8), s.DK)
        s.b.prism(hexagon(u(r * 1.06), x, y), s.z + u(.8), s.z + u(.92), s.Y, top='screen', inset=u(.08))
        s.b.lathe((x, y, s.z + u(.95)), (x, y, s.z + u(2.3)), [(0, u(r * .65)), (1, u(.1))], 6, 'shield_glow')
        s.b.box(x, y, s.z + u(1.3), u(.9), u(1.6), u(.25), 'light_blue')
    @part_norot
    def machine(s, x, y, w, d, h, m=None, glow=None):
        """A big block of machinery: chamfered body, a top panel, pipes, yellow corners, light strips."""
        with s._at(x, y, 0):
            s.box(0, 0, w, d, h, m or s.L, top=s.DK, chamfer=.3)
            s.box(0, 0, w * .7, d * .6, .25, s.M, z=h, top=glow or s.L)
            for dx in (-w * .3, w * .3): s.box(dx, d / 2 + .1, .35, .35, h * .8, s.DK)
            s.face(0, -d / 2 - .003, h * .7, w * .6, .08, s.GLOW); s.face(-w / 2 + .35, -d / 2 - .003, h - .2, .4, .25, s.Y); s.face(w / 2 - .35, -d / 2 - .003, h - .2, .4, .25, s.Y)
    def airlock_room(s, xi, xo, y0, y1, h=2.72, w=1.4):
        """The airlock (user, 2026-12: ships are left at the hull's edge, never through the roof): a sealed chamber between the wall beside the corridor (x xi) and
        the hull (x xo, the inner face of its wall), from y0 to y1, an inner door to the corridor and an outer door in the hull, a hazard floor, one red lamp."""
        u = s.u; ym = (y0 + y1) / 2; e = 1 if xo > xi else -1; x0, x1 = xi + e * u(.15), xo
        s.wall_y(xi, y0, y1, h=h, gaps=[(ym, w)]); s.door(xi, ym, 90, w=w)
        for y in (y0, y1): s.wall_x(y, x0, x1, h=h)
        xm, wd, d = (x0 + x1) / 2, abs(x1 - x0), abs(y1 - y0) - u(.34)
        decal_rect(s.b, (xm, ym, s.z + .008), (wd - u(.04), d), (0, 0, 1), 'hazard')
        decal_rect(s.b, (xm, ym, s.z + .010), (wd - u(.34), d - u(.3)), (0, 0, 1), 'metal_black')
        s.b.box(xi, ym, s.z, u(.1), u(w - .1), u(2.2), s.M, top=s.L)                       # both doors are shut: an airlock is sealed
        with s._at(x1 - e * u(.12), ym, 90):
            for k in (-1, 1): s.box(k * (w / 2 + .12), 0, .24, .24, 2.5, s.Y)
            s.box(0, 0, w, .16, 2.3, s.M, top=s.L); s.box(0, 0, w + .5, .24, .2, s.Y, z=2.5)
        s.b.anchor('light_red', (xm, ym, s.z + u(3.0)))
    @part
    def drone(s, x, y, rot=0):
        """A repair drone on its pad."""
        with s._at(x, y, rot):
            s.box(0, 0, 2.4, 2.4, .05, 'hazard'); s.box(0, 0, 2.0, 2.0, .06, s.DK, z=.01)
            s.box(0, 0, .9, .9, .45, s.L, z=.3, chamfer=.15); s.box(0, 0, .5, .5, .1, s.Y, z=.75)
            for dx, dy in ((-.6, -.6), (.6, -.6), (-.6, .6), (.6, .6)):
                s.box(dx, dy, .5, .5, .08, s.M, z=.55)
            s.face(0, -.452, .5, .3, .08, s.GLOW)

# ---------------------------------------------------------------- the lab: the same room on every ship (its own model: art/lab.py)
# One source: the machines below. The ship's `lab` part (lab_room) draws them all into one mesh; the standalone model (art/lab.py)
# draws each into its own named object. Everything faces -y (toward the camera: the game camera looks from the south), 16 x 9 m,
# x across, y along, the room's centre at 0, the floor at z 0. Metres in the tables, units inside (S.u).
LAB_GAS_FRONT = 3.3                  # y of the back row: collectors, research desk, specimen tank
LAB_FRONT_WALL = 1.2                 # metres: the lab's south wall (the camera side) is a half wall, so a tilted camera sees into the lab
LAB_NAMES = ['collector_hydrogen', 'collector_helium', 'collector_neon', 'collector_xenon', 'crafter', 'desk', 'store', 'rack', 'specimen']

def lab_ctx():
    """The room's numbers without a ship (the standalone model): u, m, lab like Ship."""
    sc = gdd('art.scale')
    m = sc['cell']
    return SimpleNamespace(m=m, u=lambda metres: metres / m, lab=(sc['lab'][0] / m, sc['lab'][1] / m))

def _hexbox(b, S, x, y, z0, z1, r, m, top=None):
    b.prism(hexagon(S.u(r), S.u(x), S.u(y)), S.u(z0), S.u(z1), m, top=top)

def lab_collector(b, S, gas):
    """A gas collector, 2 m square: plinth, glass tank glowing in the gas colour, an intake cone and the manifold beam that joins its neighbours."""
    P, u = Props(b, S, 0, direct=True), S.u
    P.box(0, 0, 2.0, 2.0, .3, 'furn_dark', top='furn_mid')
    P.face(0, -1.002, .15, 1.3, .08, 'furn_yellow')
    b.lathe((0, 0, u(.3)), (0, 0, u(3.2)), [(0, u(.85)), (.06, u(.85)), (.08, u(.74)), (.92, u(.74)), (.94, u(.85)), (1, u(.85))],
            6, ['furn_dark', 'furn_dark', 'gas_' + gas, 'furn_mid', 'furn_mid'], cap1='furn_mid')
    b.cyl((0, 0, u(3.2)), (0, 0, u(3.75)), u(.5), u(.2), 6, 'furn_dark', cap1='furn_mid')
    P.box(0, 0, 2.3, .26, .24, 'furn_dark', z=3.75, top='furn_mid')
    for e in (-1, 1): P.box(e * .93, 0, .1, .2, 2.7, 'furn_mid', z=.3)          # two struts hold the tank

def lab_crafter(b, S):
    """The crafter: a long bench with a robot arm at its left end reaching over the work cell, finished parts on the right, a gantry behind."""
    P, u = Props(b, S, 0, direct=True), S.u
    P.box(0, 0, 4.4, 1.8, .85, 'furn_dark', top='furn_mid')
    P.box(0, -.05, 4.1, 1.5, .1, 'furn_light', z=.85)
    P.face(-.3, -.05, .952, 1.3, .9, 'metal_black', (0, 0, 1))                      # the work cell
    P.face(1.0, -.902, .45, 1.1, .4, 'screen'); P.face(.3, -.902, .45, .3, .12, 'lamp_g'); P.face(-.2, -.902, .45, .3, .12, 'lamp_y')
    P.face(-1.0, -.902, .1, 2.4, .08, 'furn_yellow')
    P.box(-.9, 1.0, .6, .5, .7, 'furn_mid', top='furn_dark')                          # gas intake at the back, joined by the floor duct
    P.face(-.9, .748, .3, .4, .3, 'hazard', (0, -1, 0))
    with b.at((u(-1.6), u(.15), u(.95))):                                           # the robot arm
        b.prism(hexagon(u(.55)), 0, u(.3), 'furn_dark', top='furn_yellow')
        P.box(0, 0, .45, .45, .9, 'furn_mid', z=.3)
        b.cyl((u(-.3), 0, u(1.2)), (u(.3), 0, u(1.2)), u(.28), u(.28), 6, 'furn_dark', cap0='furn_mid', cap1='furn_mid')
        with b.at((0, 0, u(1.2)), ry=math.radians(35)):
            P.box(0, 0, .3, .3, 1.5, 'furn_light')
            with b.at((0, 0, u(1.5)), ry=math.radians(130)):
                b.cyl((u(-.2), 0, 0), (u(.2), 0, 0), u(.22), u(.22), 6, 'furn_dark', cap0='furn_mid', cap1='furn_mid')
                P.box(0, 0, .24, .24, 1.7, 'furn_light')
                P.box(0, 0, .4, .3, .22, 'furn_yellow', z=1.7)
                P.box(0, 0, .12, .12, .14, 'core_glow', z=1.92)
    P.box(1.15, -.15, .5, .36, .24, 'mod_boost', z=.95); P.face(1.15, -.15, 1.192, .22, .2, 'mod_boost_glow', (0, 0, 1))
    P.box(1.75, -.15, .5, .36, .24, 'mod_power', z=.95)
    for e in (-1, 1): P.box(e * 2.0, .7, .24, .24, 2.7, 'furn_dark')                  # the gantry behind the bench
    P.box(0, .7, 4.4, .36, .26, 'furn_dark', z=2.7, top='furn_mid')
    P.face(0, .51, 2.8, 3.8, .06, 'trim_glow')                                       # the work light under the gantry beam

def lab_desk(b, S):
    """The research desk: a long desk, two screens, a seat; the hologram of what is studied stands on it."""
    P, u = Props(b, S, 0, direct=True), S.u
    P.box(0, 0, 3.2, 1.1, .08, 'furn_light', z=.7)
    for e in (-1, 1): P.box(e * 1.5, 0, .12, 1.0, .7, 'furn_dark')
    P.box(0, .45, 2.9, .08, .5, 'furn_dark', z=.2)
    for e in (-1, 1):
        P.box(e * 1.1, .4, .9, .06, .6, 'furn_dark', z=.9)
        P.face(e * 1.1, .368, 1.2, .8, .46, 'screen'); P.face(e * 1.1 - .12, .367, 1.38, .4, .05, 'trim_glow')
    _hexbox(b, S, 0, .1, .78, .93, .42, 'furn_dark', 'trim_glow')
    b.lathe((0, u(.1), u(.93)), (0, u(.1), u(2.1)), [(0, u(.4)), (1, u(.06))], 6, 'shield_glow')
    b.ico(0, u(.32), lambda c, n, i: 'shield_glow', jitter=.12, seed=3, center=(0, u(.1), u(2.45)))
    P.face(-.2, -.3, .785, 1.0, .2, 'trim_yellow', (0, 0, 1))
    _hexbox(b, S, 0, -1.3, 0, .1, .3, 'furn_dark'); P.box(0, -1.3, .1, .1, .32, 'furn_dark', z=.1)    # the seat: its back to the camera
    P.box(0, -1.3, .5, .5, .1, 'furn_mid', z=.42); P.box(0, -1.57, .5, .08, .7, 'furn_mid', z=.5)

def lab_specimen(b, S):
    """The specimen tank: a tall glass tank on a plinth with a small console, something alive floating in it."""
    P, u = Props(b, S, 0, direct=True), S.u
    P.box(0, 0, 1.9, 1.9, .4, 'furn_dark', top='furn_mid')
    b.ring(hexagon(u(.85)), hexagon(u(.74)), u(.4), u(2.3), 'glass', top='furn_mid')            # an open glass tube: from above you look in
    b.decal([(px, py, u(.402)) for px, py in hexagon(u(.74))], 'glass_dark', (0, 0, 1))
    b.ico(0, u(.4), lambda c, n, i: 'lamp_g', jitter=.25, seed=5, scale=(1, 1, .8), center=(0, 0, u(1.75)))
    for k in range(3):
        a = k * 2.1 + .4
        b.cyl((u(.2 * math.cos(a)), u(.2 * math.sin(a)), u(1.55)), (u(.45 * math.cos(a)), u(.45 * math.sin(a)), u(.9)), u(.1), u(.03), 4, 'lamp_g')
    P.box(0, -1.2, .9, .5, 1.0, 'furn_dark', top='furn_mid')
    P.face(0, -1.452, .75, .7, .3, 'screen'); P.face(0, -1.452, .3, .6, .08, 'furn_yellow')

def lab_store(b, S):
    """The cell store: a long cabinet of six bays, a door on each, fuel cells glowing behind slits."""
    P = Props(b, S, 0, direct=True)
    P.box(0, 0, 4.8, .8, 1.7, 'furn_dark', top='furn_light')
    P.box(0, 0, 4.9, .9, .1, 'furn_mid', z=1.7)
    for k in range(6):
        x = (k - 2.5) * .78
        P.box(x, -.44, .7, .08, 1.4, 'furn_mid', z=.12, top='furn_light')
        for r in range(2): P.face(x, -.485, .4 + r * .5, .5, .16, 'core_glow')
        P.face(x, -.485, 1.35, .5, .06, 'furn_yellow')

def lab_rack(b, S):
    """The queue rack: open steel shelving, module parts waiting on it in crates."""
    P = Props(b, S, 0, direct=True)
    P.box(0, .3, 4.8, .1, 1.7, 'furn_dark')
    for x in (-2.4, 0, 2.4): P.box(x, 0, .12, .74, 1.74, 'furn_mid')        # posts a little proud of the shelves and the back
    for z in (.35, 1.0, 1.65): P.box(0, 0, 4.8, .7, .06, 'furn_light', z=z)
    cols = ['furn_yellow', 'mod_cargo', 'mod_boost', 'mod_laser', 'furn_yellow', 'mod_power']
    for k, c in enumerate(cols):
        P.box(-2.0 + (k % 3) * .75 + (k // 3) * 2.5, -.05, .55, .45, .4, c, z=.41 if k % 2 else 1.06)
    P.face(0, -.352, .1, 4.4, .06, 'furn_yellow')

LAB_AT = {'collector_hydrogen': (-6.6, LAB_GAS_FRONT), 'collector_helium': (-4.3, LAB_GAS_FRONT), 'collector_neon': (-2.0, LAB_GAS_FRONT),
          'collector_xenon': (.3, LAB_GAS_FRONT), 'crafter': (.4, -.2), 'desk': (4.3, 3.2), 'specimen': (7.0, 3.1), 'store': (-5.0, -3.4), 'rack': (5.0, -3.4)}

def lab_machine(name, b, S):
    """Draw the machine `name` around its own origin (the footprint centre on the floor)."""
    if name.startswith('collector_'): lab_collector(b, S, name[len('collector_'):])
    else: globals()['lab_' + name](b, S)

def lab_floor(b, S):
    """The lab floor: dark tiles, lane marks, the gas lines on it from each collector to the crafter."""
    W, D = S.lab
    u = S.u
    b.box(0, 0, -.004, W, D, .006, 'tile', top='tile')
    for k in range(1, 8):
        decal_rect(b, (-W / 2 + k * W / 8, 0, .004), (u(.06), D), (0, 0, 1), 'tile_edge')
    for k in (-1, 0, 1):
        decal_rect(b, (0, k * D / 4, .004), (W, u(.06)), (0, 0, 1), 'tile_edge')
    for name in LAB_NAMES[:4]:                                                  # gas lines: collector front -> header -> crafter intake
        x, y = LAB_AT[name]
        decal_rect(b, (u(x), u(1.9), .006), (u(.14), u(1.0)), (0, 0, 1), 'gas_' + name[len('collector_'):])
    decal_rect(b, (u(-3.15), u(1.4), .008), (u(6.9), u(.14)), (0, 0, 1), 'furn_mid')              # the header: all four lines join here, one feed goes on to the crafter
    decal_rect(b, (u(-3.15), u(1.4), .010), (u(6.9), u(.05)), (0, 0, 1), 'trim_glow')       # floor lines in layers .002 apart: no flicker
    decal_rect(b, (u(-.5), u(1.15), .008), (u(.2), u(.6)), (0, 0, 1), 'furn_mid')
    for e in (-1, 1):                                                                         # the crafter's work zone and the lines to the store and the rack
        decal_rect(b, (u(.4), u(-.2 + e * 1.6), .012), (u(5.4), u(.1)), (0, 0, 1), 'furn_yellow')
    decal_rect(b, (u(.4), u(-1.45), .008), (u(.2), u(.5)), (0, 0, 1), 'furn_mid')            # the crafter's bus to the store and the rack
    decal_rect(b, (0, u(-1.9), .006), (u(10.2), u(.14)), (0, 0, 1), 'furn_mid')
    decal_rect(b, (0, u(-1.9), .007), (u(10.2), u(.05)), (0, 0, 1), 'trim_glow')
    for sx in (-1, 1): decal_rect(b, (u(sx * 5.0), u(-2.45), .006), (u(.14), u(1.1)), (0, 0, 1), 'furn_mid')

def strip_undersides(me):
    """Delete the faces that look straight down (the camera is always above): a machine's bottom, the underside of a shelf."""
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z < -.95], context='FACES')
    bm.to_mesh(me); bm.free(); me.update()
    return me

def place_lab(b, S, lab_y, z, sc):
    """The lab on a ship's floor: the shared `lab` part, the anchor `lab` (its scale is the lab's) and two `light_lab`. The Lab screen shows its own room (art/lab.py)."""
    b.place(part_def('lab', lambda bb: lab_room(bb, S)), (0, lab_y, z), 0, (sc, sc, sc))
    b.anchor('lab', (0, lab_y, z), scale=sc)
    for x in (-S.lab[0] * sc / 4, S.lab[0] * sc / 4):
        b.anchor('light_lab', (x, lab_y, z + S.u(3.5)))

def lab_room(b, S):
    """The lab as one mesh (the ship's `lab` part): the floor and every machine at its place; the standalone model is art/lab.py."""
    mesh = b.mesh
    b.mesh = lambda name: strip_undersides(mesh(name))                       # kit's lib_mesh builds the part through b.mesh
    lab_floor(b, S)
    for name in LAB_NAMES:
        x, y = LAB_AT[name]
        with b.at((S.u(x), S.u(y), 0)): lab_machine(name, b, S)

# ---------------------------------------------------------------- the deck every ship shares (the floor block of a ship file starts here)
def grid_well(b, S, z):
    """The grid in its well: dark rim, one flat plate per cell, lit edges."""
    u, hx, hy = S.u, S.gw / 2, S.gh / 2
    b.box(0, 0, z, 2 * hx + .24, 2 * hy + .24, .015, 'furn_dark', top='tile_edge')
    for i in range(S.gw):
        for j in range(S.gh):
            decal_rect(b, (-hx + i + .5, -hy + j + .5, z + .018), (.94, .94), (0, 0, 1), 'tile')
    for e in (-1, 1):
        decal_rect(b, (e * (hx + .09), 0, z + .018), (u(.2), 2 * hy + .1), (0, 0, 1), 'lamp_b')
        decal_rect(b, (0, e * (hy + .09), z + .018), (2 * hx + .1, u(.2)), (0, 0, 1), 'lamp_b')

def engine_tile(b, S, z):
    """The engine slot tiles behind the grid, one per thruster, each with its lit chevron."""
    ey0, ey1 = S.p['engineRow']['y0'], S.p['engineRow']['y1']
    b.box(0, (ey0 + ey1) / 2, z, S.per + .24, 1.24, .015, 'furn_dark', top='tile_edge')
    for x in S.engine_x:
        decal_rect(b, (x, (ey0 + ey1) / 2, z + .018), (.94, .94), (0, 0, 1), 'tile_engine')
        b.prism([(x - .25, ey0 + .55), (x, ey0 + .3), (x + .25, ey0 + .55), (x + .25, ey0 + .7), (x, ey0 + .45), (x - .25, ey0 + .7)], z + .02, z + .03, 'lamp_b')
    return ey0, ey1

def wall_runs(poly, inner, gaps):
    """The wall between two outlines (same corners) without its gaps, as closed polygons. gaps: [(side, y, half width)]: side 1 / -1 the wall
    furthest right / left at that height, 'in' the one nearest to the ship's middle."""
    n, cut = len(poly), {}
    for side, y, h in gaps:
        best = None
        for i in range(n):
            a, c = poly[i], poly[(i + 1) % n]
            if min(a[1], c[1]) > y - h + 1e-6 or max(a[1], c[1]) < y + h - 1e-6: continue      # the whole opening lies in one straight wall
            x = a[0] + (c[0] - a[0]) * (y - a[1]) / (c[1] - a[1])
            key = abs(x) if side == 'in' else -x * side
            if best is None or key < best[0]: best = (key, i)
        if best is None: raise ValueError('no straight wall for a door at y %.2f' % y)
        cut.setdefault(best[1], []).append((y - h, y + h))
    if not cut: return None
    at = lambda p, q, y: (p[0] + (q[0] - p[0]) * (y - p[1]) / (q[1] - p[1]), y)
    runs, run = [], []
    first = min(cut); order = [(first + k) % n for k in range(n + 1)]                          # start in a wall with an opening
    for k, i in enumerate(order):
        j = (i + 1) % n; o0, o1, i0, i1 = poly[i], poly[j], inner[i], inner[j]
        ys = sorted(cut.get(i, []), reverse=o1[1] < o0[1])
        if k == n: ys = ys[:1]                                                               # back in the first wall: up to its first opening
        if k > 0: run.append((o0, i0))
        for m, (lo, hi) in enumerate(ys):
            if o1[1] < o0[1]: lo, hi = hi, lo
            if not (k == 0 and m == 0) :
                run.append((at(o0, o1, lo), at(i0, i1, lo))); runs.append(run); run = []
            if k < n: run = [(at(o0, o1, hi), at(i0, i1, hi))]
    if k == n and run and not cut.get(order[-1]): runs.append(run)
    return [[p for p, _ in q] + [p for _, p in reversed(q)] for q in runs if len(q) > 1]

def deck_core(b, S, f, body=None, pods=None, lab_front=None, doors=None, door_w=2.5):
    """What every deck starts with: the shell (floor plate and full-height wall with a light cap) of the body and the pods, `low_wall`,
    the grid well, the engine slot tiles and the lab's place. A ship's floor function adds only its rooms, props and walkways.
    body: the body polygon (default S.body[0]; a ship whose upper deck is narrower passes it). pods: the right-side pod polygons
    (default S.pods; mirrored here). doors: the y of every way between the body and its pods (default: the struts on the lowest deck),
    an opening door_w metres wide in both walls, on both sides. lab_front: y of the lab's front wall for a ship that keeps the full-size lab at a fixed spot
    (the Max Fighter; then L.walk is None); None: S.lab_place(), the lab scaled to fit in front of the grid (always sized
    to S.body[0], not to body=). The lab is rectangular with its door centred at x 0. Returns a namespace:
      z u P cut  deck height, metres->units, the Props on this deck, wall height
      shell low_wall  the two wall builders      body wall(y)  inner body outline, its right wall's x at y
      hx hy ey0 ey1 struts  half grid, engine row y, y of every strut (plan order)
      L sc lab_y t W D  the lab's place (L.walk: edges of the cross walkway), its scale, centre y, wall thickness, its size here
      lab_walls(gap, door)  the lab's front/side/back walls with the door, the 'lab' anchor, the lab part and its lights."""
    z, u, cut = f * S.F, S.u, S.F
    K = SimpleNamespace(z=z, u=u, cut=cut, P=Props(b, S, z))
    ways = ([(q['y0'] + q['y1']) / 2 for q in S.bars] if f == 0 else []) if doors is None else doors
    def shell(poly, deck='deck_plate', gaps=(), sill=True):
        inner = kit.offset_poly(poly, S.wall)
        b.prism(inner, z - .04, z, deck)
        if not sill: b.prism(poly, z - .05, z - .042, deck)                                 # the floor reaches under the shared wall
        runs = wall_runs(poly, inner, gaps)
        if runs is None: b.ring(poly, inner, z - .04, z + cut, 'furn_dark', top='furn_light')
        else:
            for run in runs:
                with nullcontext() if sill else b.allow_clip():                              # a pod at the hull: its wall ends inside the hull's
                    b.prism(run, z - .04, z + cut, 'furn_dark', top='furn_light')
            for side, y, h in gaps if sill else ():                                          # the sill under each opening, a hair under the deck and the corridors
                for e in ((1, -1) if side == 'in' else (side,)):
                    a, c = (span(p, y) for p in (poly, inner))
                    k = (0 if abs(a[0]) < abs(a[1]) else 1) if side == 'in' else (1 if side > 0 else 0)
                    b.box((a[k] + c[k]) / 2, y, z - .044, abs(a[k] - c[k]) + .02, 2 * h, .04, 'deck_plate')
                    if side == 'in': break
        return inner
    def low_wall(x0, y0, x1, y1, t=.4, h=None):
        b.box((x0 + x1) / 2, (y0 + y1) / 2, z, max(abs(x1 - x0), u(t)), max(abs(y1 - y0), u(t)), cut if h is None else u(h), 'furn_dark', top='furn_light')
    K.shell, K.low_wall = shell, low_wall
    dw = u(door_w / 2)
    K.body = shell(S.body[0] if body is None else body, gaps=[(e, y, dw) for y in ways for e in (-1, 1)])
    for poly in (S.pods if pods is None else pods):
        mine = [('in', y, dw) for y in ways if min(p[1] for p in poly) < y - dw and max(p[1] for p in poly) > y + dw]
        if doors and mine:                                                                   # a pod right at the hull has no wall of its own there: its whole inner side is open
            k = min(range(len(poly)), key=lambda i: abs(poly[i][0] + poly[(i + 1) % len(poly)][0]) - abs(poly[i][1] - poly[(i + 1) % len(poly)][1]))
            a, c = poly[k][1], poly[(k + 1) % len(poly)][1]
            mine = [('in', (a + c) / 2, abs(a - c) / 2 - .002)]
        shell(poly, gaps=mine, sill=not doors); shell(flip(poly), gaps=mine, sill=not doors)
    K.wall = lambda y: span(K.body, y)[1]
    K.hx, K.hy = S.gw / 2, S.gh / 2
    if lab_front is None:
        K.L = S.lab_place()
    else:
        K.L = SimpleNamespace(scale=1.0, y=lab_front - S.lab[1] / 2, t=u(.4), walk=None)
    K.sc, K.lab_y, K.t = K.L.scale, K.L.y, K.L.t
    K.W, K.D = S.lab[0] * K.sc, S.lab[1] * K.sc
    grid_well(b, S, z)
    K.ey0, K.ey1 = engine_tile(b, S, z)
    K.struts = [((q['y0'] + q['y1']) / 2) for q in S.bars]
    def lab_walls(gap=1.2, door=2.4):
        W, D, t, lab_y, sc = K.W, K.D, K.t, K.lab_y, K.sc
        for x0, x1 in ((-W / 2 - t, -u(gap)), (u(gap), W / 2 + t)):                       # front wall, open at the door
            low_wall(x0, lab_y - D / 2 - t / 2, x1, lab_y - D / 2 - t / 2, h=LAB_FRONT_WALL)
        for e in (-1, 1):
            low_wall(e * (W / 2 + t / 2), lab_y - D / 2, e * (W / 2 + t / 2), lab_y + D / 2)
        low_wall(-W / 2 - t, lab_y + D / 2 + t / 2, W / 2 + t, lab_y + D / 2 + t / 2)
        K.P.door(0, lab_y - D / 2 - t / 2, 0, w=door)
        place_lab(b, S, lab_y, z, sc)
    K.lab_walls = lab_walls
    return K
