# The layout check (docs/design/06-art-style.md -> The way out): can the crew walk their ship?
# blender -b --factory-startup -P art/check_layout.py -- <ship|all> [--map <dir>]
# Every deck is cut at body height (.35 to 1.9 m over the plate) from its real geometry, so whatever stands there blocks. A person half a metre wide
# starts on the deck's longest walkway and must reach both sides of every door, the inner door of the airlock, the foot of every stair, every bed and
# every walkway; the decks above are entered only by the stairs and ladders it can reach. The module grid is not walked on. Prints one line per place that cannot be reached and ends with CHECK_LAYOUT OK or FAIL.
# --map writes <ship>_<deck>.txt: # blocked, . reached, x a missed place.
import sys, os, math
import bpy, numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, fleet, shipkit
from shipkit import Props

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
MAP = None
if '--map' in args:
    i = args.index('--map'); MAP = args[i + 1]; del args[i:i + 2]
ships = [s for s in fleet.DESIGNS if 'fable' not in s] if not args or args[0] == 'all' else args

STEP, BODY, NEAR = .1, .25, .45         # metres: a cell of the map, half a person, how close to a place counts as there
LOW, HIGH = .35, 1.9                    # the slice a body moves through
places, climbs, depth = [], [], [0, 0]              # what the deck builder put down; inside a library part / inside an airlock

def note(s, kind, pts):
    if not depth[0]: places.append((kind, [s.b.T @ Vector((x, y, 0)) for x, y in pts]))

def local(s, x, y, rot, *pts):
    a = math.radians(rot); c, n = math.cos(a), math.sin(a)
    return [(x + s.u(px) * c - s.u(py) * n, y + s.u(px) * n + s.u(py) * c) for px, py in pts]

def wrap(name, before):
    fn = getattr(Props, name)
    def f(s, *a, **k):
        before(s, *a, **k); return fn(s, *a, **k)
    setattr(Props, name, f)

def door(s, x, y, rot=0, w=1.6):
    if depth[1]: return
    for side, py in (('front', -.7), ('back', .7)): note(s, 'door %s' % side, local(s, x, y, rot, (0, py)))
def stairs(s, x, y, rot=0, w=1.4, steps=10):
    note(s, 'stair foot', local(s, x, y, rot, (0, -2.5)))
    if not depth[0]: climbs.append((len(places) - 1, [s.b.T @ Vector((px, py, 0)) for px, py in local(s, x, y, rot, (0, 2.6))]))
def ladder(s, x, y, rot=0, up=True):
    note(s, 'ladder', local(s, x, y, rot, (0, -.7)))
    if up and not depth[0]: climbs.append((len(places) - 1, places[-1][1]))
def bunk(s, x, y, rot=0): note(s, 'bed', local(s, x, y, rot, (-.95, 0), (.95, 0), (0, -1.5), (0, 1.5)))      # any side will do
def walk(s, x0, y0, x1, y1, every=1.6): note(s, 'walkway %.1f' % (math.hypot(x1 - x0, y1 - y0) * s.S.m), [((x0 + x1) / 2, (y0 + y1) / 2)])
def bank(s, x0, y0, x1, y1, d, h, kind, side=1):
    if kind != 'capsules': return
    along = abs(y1 - y0) > abs(x1 - x0); f = side * s.u(d + .45)
    for t in (.2, .8):
        x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        note(s, 'bed', [(x + f, y) if along else (x, y + f)])
def airlock(s, xi, xo, y0, y1, *a, **k): note(s, 'airlock', [(xi - math.copysign(s.u(.7), xo - xi), (y0 + y1) / 2)])
for n, f in (('door', door), ('stairs', stairs), ('bunk', bunk), ('walk', walk), ('bank', bank), ('airlock_room', airlock), ('ladder', ladder)): wrap(n, f)

def counted(i, fn):
    def f(*a, **k):
        depth[i] += 1
        try: return fn(*a, **k)
        finally: depth[i] -= 1
    return f
_part = shipkit.part_def
shipkit.part_def = lambda key, draw, *a, **k: _part(key, counted(0, draw), *a, **k)
_air = Props.airlock_room
def _airlock(s, *a, **k):                # its own doors are shut: only the way to the inner one counts
    airlock(s, *a, **k)
    return counted(1, _air.__closure__ and _raw_air or _air)(s, *a, **k)
_raw_air = next(c.cell_contents for c in _air.__closure__ if getattr(c.cell_contents, '__name__', '') == 'airlock_room')
Props.airlock_room = _airlock

def blocked_map(roots, S, f):
    """The slice of the deck as a grid of blocked cells (metres / STEP), and its origin."""
    z0, z1, m = f * S.F + S.u(LOW), f * S.F + S.u(HIGH), S.m
    segs = []
    bpy.context.view_layer.update()
    for r in roots:
        for o in [r] + list(r.children_recursive):
            if o.type != 'MESH': continue
            V = [o.matrix_world @ v.co for v in o.data.vertices]
            for p in o.data.polygons:
                poly = [V[i] for i in p.vertices]
                for lim, sgn in ((z0, 1), (z1, -1)):
                    out = []
                    for k in range(len(poly)):
                        a, b = poly[k - 1], poly[k]; da, db = (a.z - lim) * sgn, (b.z - lim) * sgn
                        if (da > 0) != (db > 0): out.append(a.lerp(b, da / (da - db)))
                        if db > 0: out.append(b)
                    poly = out
                    if not poly: break
                for k in range(len(poly)): segs.append((poly[k - 1].x * m, poly[k - 1].y * m, poly[k].x * m, poly[k].y * m))
    s = np.array(segs); lo = np.minimum(s[:, :2], s[:, 2:]).min(0) - 1; hi = np.maximum(s[:, :2], s[:, 2:]).max(0) + 1
    g = np.zeros(np.ceil((hi - lo) / STEP).astype(int) + 1, bool)
    n = np.maximum(1, np.ceil(np.hypot(s[:, 2] - s[:, 0], s[:, 3] - s[:, 1]) / (STEP / 2))).astype(int)
    for c in np.unique(n):
        q = s[n == c]; t = np.linspace(0, 1, c + 1)[None, :]
        x = q[:, :1] + (q[:, 2:3] - q[:, :1]) * t; y = q[:, 1:2] + (q[:, 3:4] - q[:, 1:2]) * t
        g[((x - lo[0]) / STEP).round().astype(int).ravel(), ((y - lo[1]) / STEP).round().astype(int).ravel()] = True
    a = ((np.array([-S.gw / 2, -S.gh / 2]) * m - lo) / STEP).astype(int); b = ((np.array([S.gw / 2, S.gh / 2]) * m - lo) / STEP).astype(int)
    g[a[0]:b[0] + 1, a[1]:b[1] + 1] = True
    return g, lo

def grow(g, r):
    out = g.copy(); k = int(math.ceil(r / STEP))
    for i in range(-k, k + 1):
        for j in range(-k, k + 1):
            if (i or j) and math.hypot(i, j) * STEP <= r + 1e-6: out |= np.roll(np.roll(g, i, 0), j, 1)
    return out

def reach(free, at):
    seen = np.zeros_like(free); seen[at] = free[at]; todo = [at] if free[at] else []
    while todo:
        new = []
        for i, j in todo:
            for c in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
                if 0 <= c[0] < free.shape[0] and 0 <= c[1] < free.shape[1] and free[c] and not seen[c]: seen[c] = True; new.append(c)
        todo = new
    return seen

kit.scene()
bad = total = 0
for sid in ships:
    S = shipkit.Ship(sid); arrive = []
    for f in range(S.floors):
        places.clear(); climbs.clear(); out = sys.stdout; sys.stdout = open(os.devnull, 'w')
        try: roots = fleet.build('%s_floor_%d' % (sid, f))
        finally: sys.stdout.close(); sys.stdout = out
        g, lo = blocked_map(roots, S, f)
        free = ~grow(g, BODY)
        cell = lambda p: tuple(((np.array([p.x, p.y]) * S.m - lo) / STEP).round().astype(int))
        k = int(NEAR / STEP)
        def there(seen, p):
            i, j = cell(p); return seen[max(0, i - k):i + k + 1, max(0, j - k):j + k + 1].any()
        if f == 0: arrive = [max((q for q in places if q[0].startswith('walkway') and abs(q[1][0].x) < .05), key=lambda q: float(q[0].split()[1]))[1][0]]
        seen = np.zeros_like(free)
        for p in arrive:
            i, j = cell(p); near = [(a, b) for a in range(i - k, i + k + 1) for b in range(j - k, j + k + 1) if free[a, b]]
            if near:
                c = min(near, key=lambda c: math.dist(c, (i, j)))
                if not seen[c]: seen |= reach(free, c)
        missed = [q for q in places if not any(there(seen, p) for p in q[1])]
        arrive = [p for n, pts in climbs if places[n] not in missed for p in pts]
        total += len(places); bad += len(missed)
        for kind, pts in missed: print('LAYOUT %-5s deck %d  %-14s at (%.2f, %.2f) cannot be reached' % (sid, f + 1, kind, pts[0].x, pts[0].y))
        if MAP:
            c = np.where(g, '#', np.where(seen, '.', ' ')); 
            for _, pts in missed: c[cell(pts[0])] = 'x'
            os.makedirs(MAP, exist_ok=True)
            open(os.path.join(MAP, '%s_%d.txt' % (sid, f + 1)), 'w').write('\n'.join(''.join(r) for r in c.T[::-1]))
        for r in roots:
            for o in [r] + list(r.children_recursive): bpy.data.objects.remove(o)
print('CHECK_LAYOUT %s: %d places on the decks of %d ships, %d out of reach' % ('FAIL' if bad else 'OK', total, len(ships), bad))
