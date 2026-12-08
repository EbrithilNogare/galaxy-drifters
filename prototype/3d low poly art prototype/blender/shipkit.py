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
    """Twin laser cannon, its own model: a 4.4 m housing 1.6 m tall, barrels 8.7 m. Turns round its anchor; points to +Y."""
    r, t, bz, L = GUN['r'], GUN['top'], GUN['barrel_z'], GUN['reach']
    with g.at((x, y, z)):
        g.prism(hexagon(r), 0, t, 'metal_dark', top='metal_mid', inset=.06)
        for sx in (-.09, .09):
            g.lathe((sx, r * .3, bz), (sx, L, bz), [(0, .055), (1, .04)], 3, 'metal_mid', cap1='laser_glow', phase=math.pi / 2)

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

def check_swing(S, slots, hulls):
    """Every gun must turn 360 degrees: its barrels sweep a circle that may touch no hull, detail or other gun."""
    dg = bpy.context.evaluated_depsgraph_get()
    trees = [BVHTree.FromObject(o, dg) for o in hulls]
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
def slope_dashes(b, L, i, j, y0, y1, n, t0, t1, m, fill=.6, out=.006):
    """Lit or dark dashes on the face of a Loft between ring points i and j (in that order going round), from y0 to y1."""
    for k in range(n):
        ya = y0 + (y1 - y0) * (k + (1 - fill) / 2) / n; yb = y0 + (y1 - y0) * (k + (1 + fill) / 2) / n
        pts = []
        for y, ts in ((ya, (t0, t1)), (yb, (t1, t0))):
            r = L.ring(y); p, q = r[i], r[j]
            nx, nz = q[1] - p[1], -(q[0] - p[0]); l = math.hypot(nx, nz) or 1
            for t in ts:
                pts.append((p[0] + (q[0] - p[0]) * t + nx / l * out, y, p[1] + (q[1] - p[1]) * t + nz / l * out))
        b.decal(pts, m, (nx / l, 0, nz / l))

# ---------------------------------------------------------------- industrial detail for the player's ship (its own model)
def greeble(b, S, x0, y0, x1, y1, z, hmax, seed, avoid=(), density=.75, paint=.15):
    """Fill a flat rectangle of a roof with machinery: vents, hatches, pipes, tanks, radiators, boxes, masts.
    Nothing is taller than hmax; nothing touches the circles in avoid [(x, y, r)]. Sizes are real: a hatch is 2-3 m."""
    import random
    rnd = random.Random(seed)
    u = S.u
    c = u(3.2)                                                    # one tile of machinery is about 3 m
    nx, ny = max(1, int((x1 - x0) / c)), max(1, int((y1 - y0) / c))
    cw, ch = (x1 - x0) / nx, (y1 - y0) / ny
    used = set()
    for i in range(nx):
        for j in range(ny):
            if (i, j) in used or rnd.random() > density: continue
            cx, cy = x0 + (i + .5) * cw, y0 + (j + .5) * ch
            if any(math.hypot(cx - ax, cy - ay) < ar + c * .8 for ax, ay, ar in avoid): continue
            kind = rnd.choice('vvhhppttrrbbmk')
            col = 'paint_1' if rnd.random() < paint else 'metal_mid'
            w, d = cw * .8, ch * .8
            h = min(hmax, u(rnd.choice((.6, 1.0, 1.5))))
            if kind == 'v':     # vent: a low box with dark slats
                b.box(cx, cy, z, w, d, h, 'metal_dark', top=col)
                for k in range(3):
                    decal_rect(b, (cx, cy - d * .3 + d * .3 * k, z + h + .004), (w * .75, d * .12), (0, 0, 1), 'metal_black')
            elif kind == 'h':   # hatch: frame, lid, warning edge
                decal_rect(b, (cx, cy, z + .004), (w * .9, d * .9), (0, 0, 1), 'hazard')
                b.box(cx, cy, z, w * .75, d * .75, min(h, u(.3)), 'metal_mid', top='metal_dark')
            elif kind == 'p':   # pipe run: two or three pipes along the ship, on low supports
                for k in range(rnd.choice((2, 3))):
                    px = cx - w * .3 + w * .3 * k
                    b.box(px, cy, z + u(.3), u(.5), ch, u(.5), 'metal')
                b.box(cx, cy, z, w * .9, u(.4), u(.3), 'metal_dark')
            elif kind == 't':   # tank lying along the ship
                r = min(w, h * 2) * .45
                b.lathe((cx, cy - d / 2, z + r), (cx, cy + d / 2, z + r), [(0, r * .7), (.12, r), (.88, r), (1, r * .7)], 6, ['metal_mid', 'metal_light', 'metal_mid'])
            elif kind == 'r':   # radiator: a row of thin fins
                for k in range(5):
                    b.box(cx - w * .4 + w * .2 * k, cy, z, u(.25), d, h, 'metal_light' if k % 2 else 'metal_mid')
            elif kind == 'b':   # boxes of equipment
                b.box(cx, cy, z, w, d * .6, h * .6, col, top='metal_light')
                b.box(cx + w * .15, cy - d * .1, z + h * .6, w * .4, d * .3, h * .4, 'metal_dark')
            elif kind == 'm':   # mast with a lamp
                b.box(cx, cy, z, u(1.2), u(1.2), u(.4), 'metal_dark')
                b.box(cx, cy, z, u(.3), u(.3), min(hmax, u(4)), 'metal')
                b.box(cx, cy, z + min(hmax, u(4)), u(.5), u(.5), u(.3), rnd.choice(('lamp_r', 'lamp_y', 'lamp_g')))
            elif kind == 'k':   # cable conduit: a long low box
                b.box(cx, cy, z, u(.8), ch * 1.0, u(.5), 'metal_dark', top='metal_mid')

# ---------------------------------------------------------------- furniture inside, at human size (metres)
class Props:
    """Rooms at human size. Every size is in metres; x, y in units; rot in degrees (0 = facing +Y)."""
    def __init__(s, b, S, z):
        s.b, s.S, s.z, s.u = b, S, z, S.u
    def _at(s, x, y, rot, z=0):
        return s.b.at((x, y, s.z + z), rz=math.radians(rot))
    def box(s, x, y, w, d, h, m, z=0, top=None):          # metres, local to the current transform
        s.b.box(s.u(x), s.u(y), s.u(z), s.u(w), s.u(d), s.u(h), m, top=top)
    def locker(s, x, y, rot=0):
        with s._at(x, y, rot):
            s.box(0, 0, .6, .5, 2.0, 'metal_mid', top='metal_light')
            s.b.decal([(s.u(-.02), s.u(.255), s.u(.1)), (s.u(.02), s.u(.255), s.u(.1)), (s.u(.02), s.u(.255), s.u(1.9)), (s.u(-.02), s.u(.255), s.u(1.9))], 'metal_dark', (0, 1, 0))
    def console(s, x, y, rot=0):
        with s._at(x, y, rot):
            s.box(0, 0, 1.4, .7, .8, 'metal_dark', top='metal_mid')
            s.box(0, -.25, 1.3, .12, .6, 'metal_dark', z=.8)
            s.box(0, -.18, 1.1, .02, .45, 'screen', z=.88)
            s.box(-.4, .15, .3, .2, .02, 'lamp_y', z=.8); s.box(.35, .15, .3, .2, .02, 'lamp_b', z=.8)
    def seat(s, x, y, rot=0, m='paint_2_dark'):
        with s._at(x, y, rot):
            s.box(0, 0, .5, .5, .45, m); s.box(0, -.22, .5, .08, .6, m, z=.45)
    def table(s, x, y, rot=0, seats=4):
        with s._at(x, y, rot):
            s.box(0, 0, .2, .2, .72, 'metal_dark'); s.box(0, 0, 1.6, .9, .05, 'metal_light', z=.72)
        for k in range(seats):
            a = rot + (0, 180, 0, 180)[k]; dx = (-.45, -.45, .45, .45)[k]
            with s._at(x, y, rot):
                with s.b.at((s.u(dx), s.u(.75 if k % 2 == 0 else -.75), 0), rz=math.radians(180 if k % 2 == 0 else 0)):
                    s.box(0, 0, .45, .45, .45, 'paint_1_dark'); s.box(0, -.2, .45, .06, .5, 'paint_1_dark', z=.45)
    def bunk(s, x, y, rot=0):
        """A double bunk, 2.1 x 1 m."""
        with s._at(x, y, rot):
            for zz in (.3, 1.4):
                s.box(0, 0, 1.0, 2.1, .25, 'metal_mid', z=zz, top='paint_1')
            s.box(0, -1.03, 1.0, .06, 1.9, 'metal_dark'); s.box(0, 1.03, 1.0, .06, 1.9, 'metal_dark')
    def bank(s, x0, y0, x1, y1, d, h, kind, side=1):
        """A row of equipment against a wall, from (x0, y0) to (x1, y1) (along x or y), d deep (m) on the given side, h tall:
        one box with flat faces on its front, one unit every ~0.8 m. kind: lockers | cells | screens | racks | galley | charges."""
        u = s.u
        along_y = abs(y1 - y0) > abs(x1 - x0)
        L = abs(y1 - y0) if along_y else abs(x1 - x0)
        n = max(1, int(L * s.S.m / .8))
        if along_y:
            cx, cy = x0 + side * u(d) / 2, (y0 + y1) / 2
            s.b.box(cx, cy, s.z, u(d), L, u(h), 'metal_mid' if kind != 'charges' else 'metal_dark', top='metal_light')
            fx, nrm = x0 + side * (u(d) + .003), (side, 0, 0)
        else:
            cx, cy = (x0 + x1) / 2, y0 + side * u(d) / 2
            s.b.box(cx, cy, s.z, L, u(d), u(h), 'metal_mid' if kind != 'charges' else 'metal_dark', top='metal_light')
            fy, nrm = y0 + side * (u(d) + .003), (0, side, 0)
        lo = min(y0, y1) if along_y else min(x0, x1)
        for k in range(n):
            t = lo + (k + .5) * L / n
            def face(dz, w, hh, m, off=0):
                c = (fx, t + off, s.z + u(dz)) if along_y else (t + off, fy, s.z + u(dz))
                decal_rect(s.b, c, (u(w), u(hh)), nrm, m)
            if kind == 'lockers':
                face(h / 2, .04, h * .9, 'metal_dark', L / n / 2 - .002); face(h * .6, .08, .08, 'lamp_g' if k % 3 else 'lamp_y')
            elif kind == 'cells':
                for r in range(3): face(.4 + r * .5, .5, .18, 'core_glow')
            elif kind == 'screens':
                face(1.3, .6, .4, 'screen'); face(.9, .4, .05, 'lamp_y' if k % 2 else 'lamp_b')
            elif kind == 'racks':
                for r in range(3): face(.3 + r * .6, .6, .4, ('mod_cargo', 'mod_defense', 'metal_dark')[(k + r) % 3])
            elif kind == 'galley':
                face(.95, .6, .05, 'metal_light'); face(1.6, .5, .5, 'metal_dark'); face(.4, .3, .3, 'lamp_r' if k == 0 else 'metal_dark')
            elif kind == 'charges':
                for r in range(4): face(.3 + r * .45, .55, .25, 'mod_laser')
    def wall_y(s, x, y0, y1, h=3.0, gaps=(), t=.3):
        """A partition wall along y at x, with door gaps [(y, width m)]."""
        u = s.u; cuts = sorted([(gy - u(w) / 2, gy + u(w) / 2) for gy, w in gaps]); a = min(y0, y1); end = max(y0, y1)
        for g0, g1 in cuts + [(end, end)]:
            if g0 - a > .01: s.b.box(x, (a + g0) / 2, s.z, u(t), g0 - a, u(h), 'paint_base_dark', top='paint_base')
            a = g1
    def wall_x(s, y, x0, x1, h=3.0, gaps=(), t=.3):
        """A partition wall along x at y, with door gaps [(x, width m)]."""
        u = s.u; cuts = sorted([(gx - u(w) / 2, gx + u(w) / 2) for gx, w in gaps]); a = min(x0, x1); end = max(x0, x1)
        for g0, g1 in cuts + [(end, end)]:
            if g0 - a > .01: s.b.box((a + g0) / 2, y, s.z, g0 - a, u(t), u(h), 'paint_base_dark', top='paint_base')
            a = g1
    def crates(s, x, y, rot=0, n=3, m='mod_cargo'):
        with s._at(x, y, rot):
            for k in range(n):
                s.box(0, (k - (n - 1) / 2) * 1.3, 1.2, 1.2, 1.1, m, top='metal_light')
                if k % 2 == 0: s.box(0, (k - (n - 1) / 2) * 1.3, 1.0, 1.0, .9, m, z=1.1)
    def tank(s, x, y, r=1.0, h=2.8, m='metal_mid', glow=None):
        u = s.u
        s.b.lathe((x, y, s.z), (x, y, s.z + u(h)), [(0, u(r)), (.1, u(r)), (.12, u(r * .92)), (.88, u(r * .92)), (.9, u(r)), (1, u(r * .8))], 6,
                  ['metal_dark', 'metal_dark', m, 'metal_dark', 'metal_dark'], cap1=glow or 'metal_light')
    def pump(s, x, y, rot=0):
        with s._at(x, y, rot):
            s.box(0, 0, 1.4, .9, .3, 'metal_dark')
            s.b.lathe((0, s.u(-.4), s.u(.75)), (0, s.u(.4), s.u(.75)), [(0, s.u(.4)), (1, s.u(.4))], 6, 'mod_engine', cap0='metal_light', cap1='metal_light')
            s.box(.5, 0, .2, .2, 2.4, 'metal')
    def cells(s, x, y, rot=0):
        with s._at(x, y, rot):
            s.box(0, 0, 1.2, .5, 1.9, 'metal_dark', top='metal_mid')
            for k in range(4):
                s.box(0, .26, .9, .02, .2, 'core_glow', z=.3 + k * .4)
    def fan(s, x, y, size=1.6):
        with s._at(x, y, 0):
            s.box(0, 0, size, size, .15, 'metal_dark')
            s.box(0, 0, size * .8, .12, .03, 'metal', z=.15); s.box(0, 0, .12, size * .8, .03, 'metal', z=.15)
    def plant(s, x, y):
        with s._at(x, y, 0):
            s.box(0, 0, .5, .5, .45, 'metal_light'); s.box(0, 0, .7, .7, .6, 'land', z=.45)
    def hoist(s, x, y, h=4.4):
        """The ammunition lift under a gun: a column from the magazine up to the barbette."""
        u = s.u
        s.b.lathe((x, y, s.z), (x, y, s.z + u(h)), [(0, u(1.0)), (.15, u(1.0)), (.18, u(.8)), (1, u(.8))], 6, ['hazard', 'metal_dark', 'metal_mid'])
    def pipes(s, x0, y0, x1, y1, n=2, h0=.6, r=.25, m='metal'):
        """Pipes along a wall from (x0, y0) to (x1, y1), at heights h0, h0 + 0.7 ..."""
        u = s.u
        for k in range(n):
            zz = s.z + u(h0 + .7 * k)
            s.b.lathe((x0, y0, zz), (x1, y1, zz), [(0, u(r)), (1, u(r))], 4, m if k % 2 == 0 else 'mod_engine', phase=math.pi / 4)
    def stairs(s, x, y, rot=0, w=1.4, steps=10):
        """Stairs up to the next floor (5 m), turning half way."""
        with s._at(x, y, rot):
            for k in range(steps):
                s.box(0, -1.8 + k * .4, w, .4, .25 + k * .25, 'metal_mid', top='metal_light')
            s.box(w / 2 + .03, 0, .06, steps * .4, .06, 'hazard', z=1.0 + steps * .12)
    def rail(s, x0, y0, x1, y1, h=1.0):
        u = s.u; L = math.hypot(x1 - x0, y1 - y0); n = max(2, int(L / u(2.5)))
        for k in range(n + 1):
            t = k / n
            s.b.box(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, s.z, u(.08), u(.08), u(h), 'metal')
        rot = math.degrees(math.atan2(-(x1 - x0), y1 - y0))
        with s._at((x0 + x1) / 2, (y0 + y1) / 2, rot):
            s.box(0, 0, .08, L * s.S.m, .06, 'hazard', z=h)
    def light(s, x0, y0, x1, y1, m='lamp_b', w=.15):
        """A light strip set into the deck."""
        u = s.u
        if abs(x1 - x0) > abs(y1 - y0): decal_rect(s.b, ((x0 + x1) / 2, (y0 + y1) / 2, s.z + .003), (abs(x1 - x0), u(w)), (0, 0, 1), m)
        else: decal_rect(s.b, ((x0 + x1) / 2, (y0 + y1) / 2, s.z + .003), (u(w), abs(y1 - y0)), (0, 0, 1), m)
    def door(s, x, y, rot=0, w=1.6):
        """A doorway in a wall: a hazard frame and a lit sign."""
        with s._at(x, y, rot):
            s.box(-w / 2 - .15, 0, .3, .5, 2.6, 'hazard'); s.box(w / 2 + .15, 0, .3, .5, 2.6, 'hazard')
            s.box(0, 0, w + .6, .5, .2, 'metal_dark', z=2.4); s.box(0, .26, .4, .02, .12, 'lamp_g', z=2.45)

# ---------------------------------------------------------------- the lab: the same room on every ship (its own model)
def lab_room(b, S):
    """A plain stand-in for the lab of the pixel art, centred at 0 on deck 0: gas tanks, crafter, research desk with a hologram, cell store.
    16 m across (x) and 9 m along (y). The ship gives it a room; the real lab model replaces this one later."""
    W, D = S.lab
    P = Props(b, S, 0)
    u = S.u
    b.box(0, 0, -.004, W, D, .006, 'tile', top='tile_edge')
    gases = gdd('lab.collectors')
    for k, g in enumerate(gases):                                                   # four collectors' tanks along the back wall, left
        kit.mat('gas_' + g['gas'], g['color'], emit=.4)
        x = -W / 2 + u(1.6) + k * u(2.3)
        P.tank(x, -D / 2 + u(1.4), r=.95, h=3.2, m='gas_' + g['gas'], glow='metal_light')
        P.pipes(x, -D / 2 + u(2.4), 0, u(-.5), n=1, h0=2.2, r=.12)
    with b.at((0, u(-.5), 0)):                                                      # crafter: a table with a robot arm
        P.box(0, 0, 3.0, 1.6, .9, 'metal_dark', top='metal_light')
        P.box(.8, 0, .5, .5, .9, 'metal_mid', z=.9); P.box(.5, 0, .25, .25, .9, 'metal', z=1.8); P.box(.1, 0, .9, .2, .2, 'metal', z=2.6)
        P.box(-.4, 0, .3, .3, .2, 'core_glow', z=2.5)
    with b.at((u(5.2), u(-1.6), 0)):                                                 # research desk with a hologram
        P.box(0, 0, 2.4, 1.0, .85, 'metal_dark', top='screen')
        P.box(0, 0, .7, .7, .05, 'light_blue', z=.9)
        b.lathe((0, 0, u(1.0)), (0, 0, u(2.2)), [(0, u(.45)), (1, u(.05))], 6, 'shield_glow')
        P.seat(0, u(1.1), 180)
    for k in range(6):                                                              # cell store along the front wall
        P.cells(-W / 2 + u(1.2) + k * u(1.4), D / 2 - u(.4), 180)
    P.box(4.2, 3.9, 3.0, .8, 1.8, 'metal_mid', top='metal_light')                     # queue rack with parts
    for k in range(3):
        P.box(3.4 + k * .8, 3.9, .6, .5, .4, 'mod_boost', z=.5 + k * .45)
    b.anchor('lab', (0, 0, 0))
