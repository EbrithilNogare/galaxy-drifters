# Sci-fi style test: the Max Transporter as a real-size ship, cargo inside, three looks. Low triangle count.
# The top-down plan comes from the pixel art (design/ship-sprites.js, 'maxt'): cab nose, long body, two pods per side, 8 guns, 6 engines.
# Pixel -> unit: the pods' outer edges are 106 px apart and must be 10 units (200 m), so 1 px = 0.0943 units = 1.9 m.
# SCALE: 1 unit = 20 m (one grid cell). The ship is 10 units = 200 m wide (the short edge). A person is 0.09 units, so everything inside
# is tiny (a window is 1.5 m); only the guns and thrusters are big, and the guns are small next to the ship.
# Style: sharp faceted hulls lofted from cross sections, big flat plates with thin seams, no round caps, no bevels,
# dark cold greys, paint accent only as thin stripes, lit window bands for scale.
# The 5x9 inner grid (x +-2.5, y +-4.5) plus three floors (z 0.25 .. 1.75) must fit inside the hull: build() checks it and prints FIT.
# Slots like the real class: 8 gun slots, 6 engines.
# Preview: blender -b --factory-startup -P preview.py -- max_dagger <out> '#4a4f57' '#b0602c'
import math, json
import bpy
import kit
from kit import B, mirror_x

M_PER_UNIT = 20.0
GRID_W, GRID_H = 5.0, 9.0          # inner grid in cells
FLOOR_Z0, FLOOR_Z1 = .25, 1.75     # three floors above the keel
WALL = .15                         # least wall thickness around the grid

def _mats():
    if 'window' not in kit.MATS:
        kit.mat('window', '#ffc47a', emit=.9)
        kit.mat('window_cool', '#9fd6ff', emit=.8)

# ---------------------------------------------------------------- lofted hulls
def ring8(wb, w1, w2, wt, z0, za, zb, z1):
    """Cross section, eight corners: bottom, lower slope to the flank wall (x = w1 below, w2 above, heights za..zb), upper slope, top."""
    return [(-wb, z0), (wb, z0), (w1, za), (w2, zb), (wt, z1), (-wt, z1), (-w2, zb), (-w1, za)]

HULL_MATS = ['metal_dark', 'metal_mid', 'metal_mid', 'paint_main_dark', 'paint_main', 'paint_main_dark', 'metal_mid', 'metal_mid']

def loft(b, secs, mats, cap='metal_dark'):
    """secs: [(y, ring)], every ring has the same number of (x, z) points. Faces take mats[segment]."""
    idx = [[b.vert((x, y, z)) for x, z in ring] for y, ring in secs]
    n = len(secs[0][1])
    for k in range(len(idx) - 1):
        a, c = idx[k], idx[k + 1]
        for j in range(n):
            i2 = (j + 1) % n
            b.face((a[j], a[i2], c[i2], c[j]), mats[j])
    b.face(idx[0][::-1], cap)
    b.face(idx[-1], cap)

class Hull:
    """A lofted hull that answers 'how high / wide is it at y', so plates and lights can follow it and the grid fit can be checked."""
    def __init__(s, b, secs, mats=HULL_MATS, ti=4):
        s.b, s.secs, s.ti = b, secs, ti
        loft(b, secs, mats)
    def right(s, y):
        """The right side of the cross section at y (bottom corner up to the top corner), blended between the two nearest sections."""
        for (y0, r0), (y1, r1) in zip(s.secs, s.secs[1:]):
            if y1 <= y <= y0:
                t = (y0 - y) / (y0 - y1)
                return [(r0[i][0] * (1 - t) + r1[i][0] * t, r0[i][1] * (1 - t) + r1[i][1] * t) for i in range(1, s.ti + 1)]
        return None
    def top(s, y):
        p = s.right(y)
        return p[-1] if p else (0, 0)
    def z(s, y): return s.top(y)[1]
    def w(s, y): return s.top(y)[0]
    def halfw(s, y, z):
        p = s.right(y)
        if not p or z > p[-1][1] + 1e-6: return 0
        for (x0, z0), (x1, z1) in zip(p, p[1:]):
            if z0 <= z <= z1 and z1 > z0: return x0 + (x1 - x0) * (z - z0) / (z1 - z0)
        return p[0][0]
    def strip(s, cx, y0, y1, hw, h, m, lift=-.02):
        """A raised plate on the top that follows the slope. cx may be a number or a function of y."""
        ys = sorted({y0, y1} | {y for y, _ in s.secs if y1 < y < y0}, reverse=True)
        f = cx if callable(cx) else (lambda y: cx)
        rings = [(y, [(f(y) - hw, s.z(y) + lift), (f(y) + hw, s.z(y) + lift), (f(y) + hw, s.z(y) + lift + h), (f(y) - hw, s.z(y) + lift + h)]) for y in ys]
        loft(s.b, rings, [m] * 4, cap=m)
    def seam(s, y, inset=.25):
        s.b.box(0, y, s.z(y) - .01, 2 * (s.w(y) - inset), .035, .03, 'metal_black')
    def top_lights(s, y0, y1, n, inset=.3):
        """A lit window band along each top edge: n dashes."""
        for sgn in (-1, 1):
            for i in range(n):
                ya = y0 + (y1 - y0) * i / n; yb = ya + (y1 - y0) / n * .68; ym = (ya + yb) / 2
                s.b.box(sgn * (s.w(ym) - inset), ym, s.z(ym), .06, abs(yb - ya), .03, 'window' if i % 4 else 'window_cool')

def fit_report(H, name):
    """Does the grid box (x +-2.5, y +-4.5, floors z .25 .. 1.75) fit inside the hull with a wall around it?"""
    worst, ceil = 99, 99
    plan = []
    for k in range(-9, 10):
        y = k * .5
        row = [H.halfw(y, z) for z in (FLOOR_Z0, 1.0, FLOOR_Z1)]
        worst = min(worst, min(row) - GRID_W / 2)
        ceil = min(ceil, H.z(y) - FLOOR_Z1)
        plan.append((y, row))
    print('FIT', name, 'side margin %.2f' % worst, 'ceiling margin %.2f' % ceil, 'OK' if worst >= WALL and ceil >= WALL else 'TOO SMALL')
    return worst, ceil

# ---------------------------------------------------------------- parts
def hexagon(r):
    return [(r * math.cos(k * math.pi / 3), r * math.sin(k * math.pi / 3)) for k in range(6)]

def socket(b, x, y, z):
    b.prism(hexagon(.36), z - .03, z + .06, 'metal_dark', top='metal_black')
    b.anchor('socket', (x, y, z + .06))

def turret(g, x, y, z):
    """A twin laser cannon (its own model in the game). Small next to the ship, big next to a person: base 12 m, barrels 25 m. Barrels point to +Y."""
    with g.at((x, y, z)):
        g.prism(hexagon(.3), 0, .24, 'paint_main_dark', top='paint_main', inset=.06)
        for sx in (-.1, .1):
            g.lathe((sx, .05, .17), (sx, 1.25, .17), [(0, .065), (1, .045)], 6, 'metal_mid', cap1='laser_glow')

def thruster(b, x, y, z, r, L=1.2):
    """A hexagonal nozzle opening backwards (-Y) from y."""
    b.lathe((x, y, z), (x, y - L, z), [(0, r * 1.1), (.45, r * 1.1), (1, r * 1.2)], 6, ['metal_dark', 'metal_mid'], cap1='engine_glow', phase=math.pi / 6)
    b.anchor('engine', (x, y - L - .04, z))

def bar_thruster(b, x, y, z, w, h, L=1.0):
    """A boxy nozzle with a glowing slit."""
    b.box(x, y - L / 2, z - h / 2, w + .2, L, h + .2, 'metal_dark')
    b.box(x, y - L - .02, z - h * .32, w * .86, .06, h * .64, 'engine_glow')
    b.anchor('engine', (x, y - L - .06, z))

def hazard(b, cx, cy, z, sx, sy, n=3):
    b.box(cx, cy, z, sx, sy, .03, 'metal_black')
    w = sx / n
    for i in range(n):
        x = cx - sx / 2 + w * (i + .25)
        b.prism([(x, cy - sy * .45), (x + w * .45, cy - sy * .45), (x + w * .45 + sy * .25, cy + sy * .45), (x + sy * .25, cy + sy * .45)], z + .03, z + .045, 'hazard')

def band_x(b, y, x0, x1, z, n=3, sz=.06, cool=False):
    """A lit window band along X on a wall facing +/-Y, in n dashes."""
    for i in range(n):
        xa = x0 + (x1 - x0) * i / n; xb = xa + (x1 - x0) / n * .8
        b.box((xa + xb) / 2, y, z, xb - xa, .04, sz, 'window_cool' if cool else 'window')

def band_y(b, x, y0, y1, z, n=3, sz=.06):
    """A lit window band along Y on a wall facing +/-X, in n dashes."""
    for i in range(n):
        ya = y0 + (y1 - y0) * i / n; yb = ya + (y1 - y0) / n * .8
        b.box(x, (ya + yb) / 2, z, .04, abs(yb - ya), sz, 'window')

def mast(b, x, y, z, h):
    b.box(x, y, z, .05, .05, h, 'metal')
    b.box(x, y, z + h, .07, .07, .05, 'lamp_r')

# ---------------------------------------------------------------- the plan from the pixel art
UNIT = 10.0 / 106       # units per pixel
CY = 86                 # pixel row that sits at y = 0 (the middle of the grid)
def X(dx): return dx * UNIT                 # pixels from the centre line
def Y(py): return (CY - py) * UNIT          # pixel row (down) -> y (nose up)
def R(pts): return [(X(dx), Y(py)) for dx, py in pts]

# half width of the body from the nose (px): cab flares, then the shoulders step out, then the stern tapers
BODY_PX = [(3, 14), (9, 24), (20, 30), (28, 30), (28.4, 34), (38, 34), (134, 32), (142, 28)]
FRONT_POD = [(34, 5.5), (36, 7.5), (68, 7.5), (70, 5.5)]       # centre 44.5 px from the middle, y rows, half widths
REAR_POD = [(82, 4.5), (88, 8.5), (130, 8.5), (138, 4.5)]
POD_CX = 44.5
GUN_ROWS = [46, 60, 102, 118]                                   # the 4 gun rows per side (px)
GUN_DX = 45

def body_secs(ring):
    return [(Y(py), ring(X(hw), py)) for py, hw in BODY_PX]

def hexring(wb, wm, wt, z0, zm, z1):
    return [(-wb, z0), (wb, z0), (wm, zm), (wt, z1), (-wt, z1), (-wm, zm)]
HEX_MATS = ['metal_dark', 'metal_mid', 'paint_main_dark', 'paint_main', 'paint_main_dark', 'metal_mid']

class Pod:
    """A pod hanging off the body: a lofted hexagonal tube along the pixel-art outline. z(y) = height of its top."""
    def __init__(s, b, secs, z0, zt):
        s.cx = X(POD_CX)
        s.rows = [(Y(py), X(hw), (zt(py) if callable(zt) else zt)) for py, hw in secs]
        rings = []
        for y, hw, z1 in s.rows:
            zm = z0 + (z1 - z0) * .45
            rings.append((y, [(s.cx + x, z) for x, z in hexring(.75 * hw, hw, .7 * hw, z0, zm, z1)]))
        loft(b, rings, HEX_MATS)
    def z(s, y):
        for (y0, _, z0), (y1, _, z1) in zip(s.rows, s.rows[1:]):
            if y1 <= y <= y0: return z0 + (z1 - z0) * (y0 - y) / (y0 - y1)
        return s.rows[0][2]

def guns_on(front, rear):
    out = []
    for py in GUN_ROWS:
        for s in (-1, 1):
            y = Y(py)
            out.append((s * X(GUN_DX), y, (front if py < 80 else rear).z(y)))
    return out

def body_engines(b, z, r=.5, L=.7):
    for dx in (7, 22):
        for s in (-1, 1):
            thruster(b, s * X(dx), Y(142), z, r, L)

def pod_engines(b, z, r=.45, L=.7):
    for s in (-1, 1):
        thruster(b, s * X(42), Y(138), z, r, L)

def hatch_rows(b, ztop, mat='paint_main'):
    """Four rows of flush loading hatches where the pixel art stacks its cargo (the cargo is inside). Dark spine between them."""
    b.box(0, Y(77), ztop - .02, X(8), (122 - 32) * UNIT, .05, 'metal_dark')
    for k in range(6):
        b.box(0, Y(40 + k * 16), ztop + .02, X(1.8), 3.5 * UNIT, .03, 'window')
    for y0 in (34, 56, 78, 100):
        yc = Y(y0 + 9.5)
        b.box(0, yc, ztop - .02, X(62), 19 * UNIT, .04, 'metal_black')
        for dx in (10.5, 24.5):
            for s in (-1, 1):
                b.box(s * X(dx), yc, ztop, X(10 if dx < 20 else 12), 17 * UNIT, .05, mat)

# ================================================================= A: Hauler. The pixel plan, stepped: raised bridge, flush hatches, low hanging pods.
def hauler(b):
    def ring(w, py):
        zt = 1.5 if py < 10 else 2.0
        return ring8(w - .35, w, w, w - .45, 0, .6, zt - .4, zt)
    H = Hull(b, body_secs(ring))
    # raised bridge on the cab, window band on its front
    b.prism(mirror_x(R([(0, 6), (11, 6), (18, 11), (18, 20), (14, 24), (0, 24)])), 1.5, 2.8, 'paint_main_dark', top='paint_main', inset=.15)
    b.prism(mirror_x(R([(0, 9), (10, 9), (15, 13), (15, 17), (0, 17)])), 2.78, 2.84, 'window_cool')
    band_x(b, Y(6) - .05, -X(9), X(9), 2.0, 4, sz=.08)
    for s in (-1, 1):
        b.box(s * X(26), Y(26), 1.9, .05, .5, .06, 'lamp_y')
    hatch_rows(b, 2.0)
    for sgn in (-1, 1):
        H.strip(lambda y, s=sgn: s * (H.w(y) - .1), Y(34), Y(124), .05, .04, 'paint_accent')
    # rear service panel and flank bay door in the gap between the pods
    b.prism(mirror_x(R([(0, 122), (22, 122), (28, 128), (28, 138), (22, 142), (0, 142)])), 1.98, 2.06, 'paint_main_dark')
    for s in (-1, 1):
        b.box(s * (X(34) - .02), Y(76), .65, .06, 10 * UNIT, .5, 'metal_black')
        b.box(s * (X(34) - .02), Y(76), 1.15, .07, 10 * UNIT, .04, 'hazard')
        band_y(b, s * (X(34) - .02), Y(36), Y(70), 1.0, 3)
        band_y(b, s * (X(34) - .02), Y(84), Y(126), 1.0, 4)
    # pods and struts
    fp, rp = [None], [None]
    def pods():
        fp[0] = Pod(b, FRONT_POD, .35, 1.3)
        rp[0] = Pod(b, REAR_POD, .35, 1.2)
        for py in (52, 104, 124):
            b.box(X(36.2), Y(py), .7, X(4), 5 * UNIT, .4, 'metal_dark')
        b.box(X(POD_CX), Y(110), 1.19, X(1.6), 52 * UNIT, .04, 'paint_accent')
    b.sym(pods)
    body_engines(b, 1.0); pod_engines(b, .75)
    return H, guns_on(fp[0], rp[0])

# ================================================================= B: Wedge. Low prow, the top climbs to a tall stern; pods climb with it.
def wedge(b):
    def ring(w, py):
        # low prow, then the top climbs from 1.95 (over the grid) to 2.9 at the stern
        zt = 1.3 if py < 20 else 1.3 + (py - 20) / 18 * .65 if py < 38 else 1.95 + (py - 38) / 104 * .95
        return ring8(w - .3, w, w, w - .5, 0, .6, max(.8, zt - .45), zt)
    H = Hull(b, body_secs(ring))
    # pointed bridge wedge rising out of the slope
    b.prism(mirror_x(R([(0, 7), (9, 14), (16, 24), (16, 34), (0, 34)])), 1.5, 2.35, 'paint_main_dark', top='paint_main', inset=.3)
    b.box(0, Y(14), 1.95, X(14), .05, .22, 'window_cool')
    for s in (-1, 1):
        H.strip(lambda y, s=s: s * (H.w(y) - .15), Y(40), Y(130), .05, .04, 'paint_accent')
    H.strip(0, Y(40), Y(128), X(4), .12, 'paint_main_dark')
    for k in range(5):
        H.strip(0, Y(47 + k * 18), Y(50 + k * 18), X(1.8), .15, 'window')
    for y0 in (46, 72, 98):
        for s in (-1, 1):
            H.strip(s * X(16), Y(y0), Y(y0 + 18), X(9), .07, 'metal_dark', lift=0)
    H.top_lights(Y(36), Y(126), 8, inset=.25)
    # tall stern shroud with two vents
    b.prism(mirror_x(R([(0, 118), (24, 118), (30, 126), (30, 140), (22, 142), (0, 142)])), 2.4, 3.1, 'paint_main_dark', top='paint_main', inset=.2)
    for s in (-1, 1):
        b.box(s * X(14), Y(130), 3.08, X(14), 14 * UNIT, .04, 'metal_black')
        b.box(s * (X(34) - .02), Y(104), 1.2, .06, 24 * UNIT, .4, 'metal_black')
    fp, rp = [None], [None]
    def pods():
        fp[0] = Pod(b, FRONT_POD, .3, lambda py: .9 + (py - 34) / 36 * .6)
        rp[0] = Pod(b, REAR_POD, .3, lambda py: 1.3 + (py - 82) / 56 * .9)
        for py in (52, 104, 124):
            b.box(X(36.2), Y(py), .6, X(4), 5 * UNIT, .5, 'metal_dark')
        b.box(X(POD_CX), Y(110), 2.0, X(1.6), 52 * UNIT, .04, 'paint_accent')
    b.sym(pods)
    body_engines(b, 1.1, r=.55); pod_engines(b, .85)
    return H, guns_on(fp[0], rp[0])

# ================================================================= C: Spine. Low hull with a tall dorsal keel and ribs, forward prow, pods on pylons.
def spine(b):
    def ring(w, py):
        zt = 1.5 if py < 10 else 2.0
        return ring8(w - .45, w, w - .15, w - .55, 0, .5, zt - .3, zt)
    H = Hull(b, body_secs(ring))
    # tall prow: a forward-leaning bridge, notched in the middle
    b.prism(mirror_x(R([(0, 14), (12, 6), (22, 12), (22, 30), (0, 30)])), 1.4, 3.2, 'paint_main_dark', top='paint_main', inset=.35)
    b.box(0, Y(10), 2.35, X(16), .05, .3, 'window_cool')
    for s in (-1, 1):
        b.box(s * X(21), Y(24), 2.4, .05, .8, .08, 'window')
    # dorsal keel with ribs
    b.prism(mirror_x(R([(0, 34), (5, 34), (6, 40), (6, 116), (4, 124), (0, 124)])), 1.85, 2.9, 'paint_main_dark', top='paint_main', inset=.1)
    for k in range(7):
        b.box(0, Y(44 + k * 12), 2.89, X(1.8), 3 * UNIT, .04, 'window')
    for y0 in (34, 56, 78, 100):
        for s in (-1, 1):
            b.prism([(s * X(6), Y(y0 + 9)), (s * X(31), Y(y0 + 9)), (s * X(31), Y(y0 + 12)), (s * X(6), Y(y0 + 12))], 1.8, 2.3, 'paint_accent_dark', inset=.04)
            b.box(s * X(19), Y(y0 + 4), 1.88, X(24), 8 * UNIT, .04, 'metal_black')
    for s in (-1, 1):
        H.strip(lambda y, s=s: s * (H.w(y) - .1), Y(34), Y(124), .05, .04, 'paint_accent')
        b.box(s * (X(34) - .02), Y(76), .55, .06, 10 * UNIT, .5, 'metal_black')
    b.prism(mirror_x(R([(0, 126), (26, 126), (30, 130), (30, 140), (22, 142), (0, 142)])), 1.88, 2.3, 'paint_main_dark', top='paint_main', inset=.15)
    fp, rp = [None], [None]
    def pods():
        fp[0] = Pod(b, FRONT_POD, 1.0, 1.9)
        rp[0] = Pod(b, REAR_POD, 1.0, 1.9)
        for py in (40, 64, 90, 112, 132):                     # pylons joining the pods to the hull
            b.box(X(35.6), Y(py), .9, X(5.5), 5 * UNIT, .8, 'metal_dark')
        b.box(X(POD_CX), Y(110), 1.88, X(2), 54 * UNIT, .04, 'paint_accent')
    b.sym(pods)
    body_engines(b, 1.0); pod_engines(b, 1.3)
    return H, guns_on(fp[0], rp[0])

DESIGNS = {'max_hauler': hauler, 'max_wedge': wedge, 'max_spine': spine}

def tris(ob): return sum(len(p.vertices) - 2 for p in ob.data.polygons)

def build(name):
    """Returns [ship, guns]: the guns are their own model on the 8 slots, like in the game."""
    _mats()
    b, g = B(), B()
    H, sockets = DESIGNS[name](b)
    for x, y, z in sockets:
        with b.at((x, y, z)):
            socket(b, 0, 0, 0)
        turret(g, x, y, z + .06)
    ship = b.build(name)
    guns = g.build(name + '_guns')
    fit_report(H, name)
    plan = [(y, [round(H.halfw(y, z), 2) for z in (FLOOR_Z0, 1.0, FLOOR_Z1)]) for y in [k * .25 for k in range(-34, 45)]]
    print('PLAN', name, json.dumps(plan))
    print('HULL_TRIS', tris(ship), 'GUNS_TRIS', tris(guns), 'TOTAL', tris(ship) + tris(guns), 'SLOTS', len(sockets),
          'ENGINES', sum(1 for e in bpy.data.objects if e.name.startswith('engine_') and e.name.endswith(name)))
    return [ship, guns]
