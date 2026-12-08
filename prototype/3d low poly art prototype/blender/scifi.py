# Sci-fi style test: the Max Transporter as a real-size ship, cargo inside, three looks. Low triangle count.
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
from kit import B, mirror_x, half_width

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

class Tiers:
    """Stepped hull made of prisms: answers the same questions as Hull."""
    def __init__(s, tiers): s.tiers = [(mirror_x(p), z0, z1) for p, z0, z1 in tiers]
    def halfw(s, y, z):
        return max([half_width(p, y) for p, z0, z1 in s.tiers if z0 <= z <= z1] or [0])
    def z(s, y): return max([z1 for p, z0, z1 in s.tiers if half_width(p, y) >= GRID_W / 2])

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

# ================================================================= A: Dagger. Long wedge, stepped tower aft, six hex thrusters.
SECS_A = [
    (10.2, ring8(.25, .4, .4, .2, .35, .5, .6, .8)),
    (8.5, ring8(1.0, 1.9, 1.9, 1.0, .15, .5, .9, 1.5)),
    (5.5, ring8(2.9, 3.8, 3.8, 2.4, 0, .6, 1.2, 2.0)),
    (1.0, ring8(3.6, 5.0, 5.0, 3.5, 0, .7, 1.4, 2.2)),
    (-5.5, ring8(3.7, 5.0, 5.0, 3.5, 0, .7, 1.4, 2.4)),
    (-7.8, ring8(3.5, 4.7, 4.7, 3.3, 0, .7, 1.4, 2.4)),
]

def dagger(b):
    H = Hull(b, SECS_A)
    for y in (6.0, 2.0, -.8):
        H.seam(y)
    H.strip(0, 9.0, 3.8, .45, .1, 'paint_main_dark')
    for sgn in (-1, 1):
        H.strip(lambda y, s=sgn: s * (H.w(y) - .12), 8.0, -7.3, .05, .04, 'paint_accent')
    H.top_lights(7.5, -2.0, 6, inset=.4)
    # the loading hatch (the cargo is inside)
    z = H.z(1.4)
    b.box(0, 1.5, z - .02, 2.5, 2.8, .1, 'metal_dark')
    hazard(b, 0, 1.5, z + .08, 2.2, 2.4)
    # stepped tower aft
    b.prism(mirror_x([(0, -2.5), (1.8, -2.5), (2.1, -3.0), (2.1, -6.6), (1.6, -7.2), (0, -7.2)]), 2.0, 3.1, 'paint_main_dark', top='paint_main', inset=.22)
    b.prism(mirror_x([(0, -3.2), (1.2, -3.2), (1.4, -3.6), (1.4, -6.0), (1.0, -6.4), (0, -6.4)]), 3.1, 3.9, 'paint_main_dark', top='paint_main', inset=.15)
    b.box(0, -3.9, 3.9, 4.8, 1.0, .4, 'paint_main_dark')
    b.box(0, -3.42, 4.05, 4.4, .06, .17, 'window_cool')
    band_x(b, -2.62, -1.6, 1.6, 2.6, 4)
    band_x(b, -2.62, -1.6, 1.6, 2.85, 4)
    for sgn in (-1, 1):
        band_y(b, sgn * 2.13, -3.3, -6.3, 2.7, 3)
        mast(b, sgn * .9, -5.6, 3.9, .9)
    # flank walls: a window band and two bay doors
    for sgn in (-1, 1):
        x = sgn * 4.965
        band_y(b, x, .7, -5.3, 1.05, 5)
        for y in (-.6, -3.2):
            b.box(x, y, .72, .06, 1.5, .48, 'metal_black')
    # stern wall and six hex thrusters
    b.prism(mirror_x([(0, -7.7), (4.7, -7.7), (4.7, -8.0), (0, -8.0)]), .15, 2.35, 'metal_dark')
    for x in (.8, 2.2, 3.6):
        for s in (-1, 1):
            thruster(b, s * x, -8.0, 1.25, .62)
    b.box(0, -7.85, 2.2, 8.6, .08, .06, 'paint_accent')
    out = []
    for x, y in ((1.15, 6.3), (2.1, 3.2), (2.7, -.6), (2.8, -5.2)):
        for s in (-1, 1):
            out.append((s * x, y, H.z(y)))
    return H, out

# ================================================================= B: Shard. Wide delta body to the grid, long nose spike, swept blade wings, boxy thruster bar.
SECS_B = [
    (11.0, ring8(.1, .2, .2, .1, .5, .6, .7, .9)),
    (7.5, ring8(1.3, 1.9, 1.9, 1.1, .2, .7, 1.2, 1.7)),
    (4.5, ring8(3.1, 3.4, 3.4, 2.6, 0, .7, 1.3, 2.1)),
    (-4.5, ring8(3.3, 3.6, 3.6, 2.8, 0, .8, 1.4, 2.5)),
    (-7.0, ring8(2.5, 2.9, 2.9, 2.3, 0, .8, 1.4, 2.4)),
]

def shard(b):
    H = Hull(b, SECS_B)
    for y in (6.0, 2.0, -2.0):
        H.seam(y, inset=.2)
    H.strip(0, 10.0, 5.0, .12, .06, 'paint_accent')
    def wings():
        b.prism([(3.0, 4.0), (5.0, -4.4), (5.0, -7.4), (2.4, -7.0)], .2, 1.3, 'paint_main_dark', top='paint_main', inset=.35)
        b.prism([(3.3, 3.2), (4.95, -3.9), (4.85, -3.9), (3.2, 3.2)], 1.3, 1.34, 'paint_accent')            # rust leading-edge stripe
        b.box(4.1, -5.6, 1.28, 1.2, 1.2, .04, 'metal_dark')
        b.prism([(2.2, -4.2), (2.8, -7.0), (2.4, -7.2), (2.0, -5.0)], 2.2, 3.4, 'paint_main_dark', top='paint_main', inset=.12)   # tail fin
        b.box(2.42, -6.0, 3.0, .04, 1.4, .06, 'window')
    b.sym(wings)
    # low bridge wedge with a window band
    b.prism(mirror_x([(0, 3.6), (1.2, 2.6), (1.5, -.5), (0, -.5)]), 2.0, 2.8, 'paint_main_dark', top='paint_main', inset=.3)
    band_x(b, 3.0, -.9, .9, 2.4, 4, cool=True)
    for sgn in (-1, 1):
        b.box(sgn * 1.0, 1.2, 2.8, .12, 3.0, .03, 'paint_accent')
    H.top_lights(9.0, -6.5, 10, inset=.3)
    H.strip(0, -1.0, -6.2, .08, .06, 'metal_black', lift=0)
    # thruster bar: three boxy nozzles each side
    b.prism(mirror_x([(0, -6.9), (2.6, -6.9), (2.6, -7.1), (0, -7.1)]), .3, 2.1, 'metal_dark')
    for x in (.8, 2.0):
        for s in (-1, 1):
            bar_thruster(b, s * x, -7.0, 1.2, .95, 1.1)
    for s in (-1, 1):
        bar_thruster(b, s * 3.7, -7.4, .9, .95, 1.0)
    out = []
    for x, y, z in ((1.0, 4.6, None), (1.6, .2, None), (4.0, -2.3, 1.3), (4.3, -5.2, 1.3)):
        for s in (-1, 1):
            out.append((s * x, y, H.z(y) if z is None else z))
    return H, out

# ================================================================= C: Citadel. Three stepped tiers (one per floor), broadside gun shelves, cargo door in the bow.
TIERS = [
    ([(0, 9.0), (3.0, 9.0), (5.0, 7.0), (5.0, -6.5), (4.2, -8.0), (0, -8.0)], 0, 1.3),
    ([(0, 7.6), (2.2, 7.6), (3.1, 6.6), (3.1, -5.5), (2.6, -7.0), (0, -7.0)], 1.5, 2.45),
    ([(0, 5.5), (1.5, 5.5), (2.0, 4.6), (2.0, -4.0), (1.6, -5.5), (0, -5.5)], 2.6, 3.35),
]

def citadel(b):
    t = Tiers(TIERS)
    b.prism(mirror_x(TIERS[0][0]), 0, 1.6, 'metal_mid', top='paint_main_dark', bevel=.3, bev='paint_main_dark')
    b.prism(mirror_x(TIERS[1][0]), 1.5, 2.7, 'metal_mid', top='paint_main', bevel=.25, bev='paint_main_dark')
    b.prism(mirror_x(TIERS[2][0]), 2.6, 3.6, 'metal_mid', top='paint_main', bevel=.25, bev='paint_main_dark')
    for y in (4.6, 2.6, .6, -1.0):
        b.box(0, y, 3.58, 3.4, .035, .03, 'metal_black')
    # tower aft on the top tier
    b.prism(mirror_x([(0, -1.0), (1.3, -1.0), (1.5, -1.5), (1.5, -4.4), (1.1, -4.9), (0, -4.9)]), 3.5, 4.5, 'paint_main_dark', top='paint_main', bevel=.15, bev='paint_main_dark')
    b.box(0, -2.2, 4.5, 3.6, 1.0, .4, 'paint_main_dark')
    b.box(0, -1.68, 4.62, 3.4, .06, .16, 'window_cool')
    band_x(b, -1.0, -1.1, 1.1, 3.85, 4)
    for sgn in (-1, 1):
        band_y(b, sgn * 1.5, -1.7, -4.2, 3.85, 3)
        mast(b, sgn * .7, -4.2, 4.5, .9)
        # window bands on every tier wall, bay doors on the lowest
        band_y(b, sgn * 4.965, 6.2, -5.6, .95, 6)
        band_y(b, sgn * 3.08, 5.8, -4.8, 1.95, 5)
        band_y(b, sgn * 1.98, 4.2, -3.6, 3.0, 4)
        for y in (3.5, .1, -3.3):
            b.box(sgn * 4.965, y, .15, .06, 1.6, .55, 'metal_black')
        b.box(sgn * 2.0, 0, 3.58, .04, 9.4, .03, 'paint_accent')
        b.box(sgn * 3.1, 0, 2.65, .04, 12.0, .03, 'paint_accent')
    # big cargo door in the bow
    b.box(0, 8.2, 1.58, 4.4, 1.1, .06, 'metal_dark')
    hazard(b, 0, 8.2, 1.64, 4.0, .8)
    b.box(0, 8.2, 1.7, 2.8, .45, .03, 'metal_black')
    # stern wall and thrusters: a big central pair and four smaller ones
    b.prism(mirror_x([(0, -7.9), (4.2, -7.9), (4.2, -8.2), (0, -8.2)]), .05, 1.55, 'metal_dark')
    for x, r in ((1.0, .72), (2.45, .46), (3.55, .46)):
        for s_ in (-1, 1):
            thruster(b, s_ * x, -8.2, .8, r)
    out = []
    for y in (5.2, 1.8, -1.6, -5.0):
        for s_ in (-1, 1):
            out.append((s_ * 3.85, y, 1.6))
    return t, out

DESIGNS = {'max_dagger': dagger, 'max_shard': shard, 'max_citadel': citadel}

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
