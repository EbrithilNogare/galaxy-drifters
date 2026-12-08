# Sci-fi style test: the Max Transporter as a real-size ship, cargo inside, three looks.
# SCALE: 1 unit = 20 m. The ship is 10 units = 200 m wide (the short edge). Humans are 0.09 units, so everything inside is tiny:
# a window is 1.5 m (0.075), a door 6 m (0.3). Only the guns and the thrusters are huge.
# Style: sharp faceted hulls lofted from cross sections, big flat plates with thin seams, no round caps, no bevels,
# dark cold greys, paint accent only as thin stripes, tiny lit windows for scale.
# Slots like the real class: 5x9 grid inside, 8 gun slots, 6 engines.
# Preview: blender -b --factory-startup -P preview.py -- max_dagger <out> '#4a4f57' '#b0602c'
import math
import kit
from kit import B, mirror_x

M_PER_UNIT = 20.0

def _mats():
    if 'window' not in kit.MATS:
        kit.mat('window', '#ffc47a', emit=.9)
        kit.mat('window_cool', '#9fd6ff', emit=.8)

# ---------------------------------------------------------------- lofted hulls
def hexring(wb, wm, wt, z0, zm, z1):
    """Cross section, six corners: bottom, flank, top. Points run bottom-left, bottom-right, up the right side, over the top, down the left."""
    return [(-wb, z0), (wb, z0), (wm, zm), (wt, z1), (-wt, z1), (-wm, zm)]

def ring8(wb, w1, w2, wt, z0, za, zb, z1):
    """Like hexring, plus a straight flank wall (x = w1 below, w2 above) between heights za and zb for windows and bay doors."""
    return [(-wb, z0), (wb, z0), (w1, za), (w2, zb), (wt, z1), (-wt, z1), (-w2, zb), (-w1, za)]

HULL_MATS8 = ['metal_dark', 'metal_mid', 'metal_mid', 'paint_main_dark', 'paint_main', 'paint_main_dark', 'metal_mid', 'metal_mid']
HULL_MATS = ['metal_dark', 'metal_mid', 'paint_main_dark', 'paint_main', 'paint_main_dark', 'metal_mid']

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
    """A lofted hull that also answers 'how high / how wide is the top at y', so plates and windows can follow the slope."""
    def __init__(s, b, secs, mats=HULL_MATS8, ti=4):
        s.b, s.secs, s.ti = b, secs, ti
        loft(b, secs, mats)
    def top(s, y):
        for (y0, r0), (y1, r1) in zip(s.secs, s.secs[1:]):
            if y1 <= y <= y0:
                t = (y0 - y) / (y0 - y1)
                return r0[s.ti][0] * (1 - t) + r1[s.ti][0] * t, r0[s.ti][1] * (1 - t) + r1[s.ti][1] * t
        r = s.secs[0][1] if y > s.secs[0][0] else s.secs[-1][1]
        return r[s.ti]
    def z(s, y): return s.top(y)[1]
    def w(s, y): return s.top(y)[0]
    def strip(s, cx, y0, y1, hw, h, m, lift=-.02):
        """A raised plate on the top that follows the slope. cx may be a number or a function of y."""
        ys = sorted({y0, y1} | {y for y, _ in s.secs if y1 < y < y0}, reverse=True)
        f = cx if callable(cx) else (lambda y: cx)
        rings = [(y, [(f(y) - hw, s.z(y) + lift), (f(y) + hw, s.z(y) + lift), (f(y) + hw, s.z(y) + lift + h), (f(y) - hw, s.z(y) + lift + h)]) for y in ys]
        loft(s.b, rings, [m] * 4, cap=m)
    def seam(s, y, m='metal_black', inset=.25):
        w = s.w(y) - inset
        s.b.box(0, y, s.z(y) - .01, 2 * w, .035, .03, m)
    def edge_windows(s, y0, y1, n, inset=.3, mat='window'):
        for sgn in (-1, 1):
            for i in range(n):
                y = y0 + (y1 - y0) * (i + .5) / n
                s.b.box(sgn * (s.w(y) - inset), y, s.z(y), .06, .1, .03, mat if (i * 7 + (sgn > 0)) % 5 else 'window_cool')

# ---------------------------------------------------------------- parts
def octagon(r):
    return [(r * math.cos(math.pi / 8 + k * math.pi / 4), r * math.sin(math.pi / 8 + k * math.pi / 4)) for k in range(8)]

def socket(b, x, y, z):
    b.prism(octagon(.7), z - .03, z + .05, 'metal_dark')
    b.prism(octagon(.52), z + .05, z + .07, 'metal_black')
    b.anchor('socket', (x, y, z + .06))
    return

def at_socket(b, x, y, z):
    with b.at((x, y, z)):
        socket(b, 0, 0, 0)

def turret(g, x, y, z):
    """A massive twin laser cannon (a separate model in the game, drawn here so the size reads). Barrels point to +Y."""
    with g.at((x, y, z)):
        g.prism(octagon(.6), 0, .14, 'metal_dark')
        g.prism(octagon(.46), .14, .22, 'metal_mid')
        g.prism([(-.42, -.5), (.42, -.5), (.5, .15), (.34, .55), (-.34, .55), (-.5, .15)], .22, .66, 'paint_main_dark', top='paint_main', inset=.08)
        g.box(0, -.1, .66, .5, .6, .08, 'metal_mid')
        for sx in (-.2, .2):
            g.lathe((sx, .35, .46), (sx, 3.0, .46), [(0, .13), (.08, .13), (.08, .17), (.15, .17), (.15, .1), (.95, .085), (1, .11)], 6, 'metal_mid', cap1='laser_glow')

def thruster(b, x, y, z, r, L=1.3):
    """A hexagonal nozzle opening backwards (-Y) from y."""
    b.lathe((x, y, z), (x, y - L, z), [(0, r * 1.1), (.3, r * 1.1), (.34, r * .95), (1, r * 1.15)], 6, ['metal_dark', 'metal_mid', 'metal'], cap1='engine_glow', phase=math.pi / 6)
    b.lathe((x, y - L + .02, z), (x, y - L - .03, z), [(0, r * 1.3), (1, r * 1.3)], 6, 'metal_dark', phase=math.pi / 6)
    b.anchor('engine', (x, y - L - .04, z))

def bar_thruster(b, x, y, z, w, h, L=1.0):
    """A boxy nozzle with a glowing slit."""
    b.box(x, y - L / 2, z - h / 2, w + .2, L, h + .2, 'metal_dark')
    b.box(x, y - L, z - h / 2 + .1, w + .24, .08, h + .0, 'metal_mid')
    b.box(x, y - L - .02, z - h * .32, w * .86, .06, h * .64, 'engine_glow')
    b.box(x, y - L / 2, z + h / 2 + .1, w * .6, L * .8, .06, 'metal_mid')
    b.anchor('engine', (x, y - L - .06, z))

def hazard_box(b, cx, cy, z, sx, sy, n=6):
    b.box(cx, cy, z, sx, sy, .03, 'metal_black')
    w = sx / n
    for i in range(n):
        x = cx - sx / 2 + w * (i + .25)
        b.prism([(x, cy - sy * .45), (x + w * .45, cy - sy * .45), (x + w * .45 + sy * .25, cy + sy * .45), (x + sy * .25, cy + sy * .45)], z + .03, z + .045, 'hazard')

def row_x(b, y, x0, x1, n, z, sy=.04, mat='window', sz=.07):
    """Windows in a row along X on a wall that faces +/-Y."""
    for i in range(n):
        b.box(x0 + (x1 - x0) * (i + .5) / n, y, z, .08, sy, sz, mat if i % 6 else 'window_cool')

def row_y(b, x, y0, y1, n, z, sx=.04, mat='window', sz=.07):
    """Windows in a row along Y on a wall that faces +/-X."""
    for i in range(n):
        b.box(x, y0 + (y1 - y0) * (i + .5) / n, z, sx, .1, sz, mat if i % 6 else 'window_cool')

def mast(b, x, y, z, h):
    b.box(x, y, z, .05, .05, h, 'metal')
    b.box(x, y, z + h, .07, .07, .06, 'lamp_r')

# ================================================================= A: Dagger. Long wedge, stepped tower aft, six hex thrusters.
SECS_A = [
    (10.2, ring8(.25, .4, .4, .2, .35, .5, .6, .8)),
    (8.5, ring8(1.0, 1.9, 1.9, 1.0, .15, .5, .9, 1.5)),
    (5.5, ring8(2.4, 3.8, 3.8, 2.4, 0, .6, 1.2, 2.0)),
    (1.0, ring8(3.6, 5.0, 5.0, 3.5, 0, .7, 1.4, 2.2)),
    (-5.5, ring8(3.7, 5.0, 5.0, 3.5, 0, .7, 1.4, 2.4)),
    (-7.8, ring8(3.5, 4.7, 4.7, 3.3, 0, .7, 1.4, 2.4)),
]

def dagger(b):
    H = Hull(b, SECS_A)
    for y in (6.9, 4.7, 2.0, -.8):
        H.seam(y)
    H.strip(0, 9.0, 3.8, .45, .1, 'paint_main_dark')
    for sgn in (-1, 1):
        H.strip(lambda y, s=sgn: s * (H.w(y) - .12), 8.0, -7.3, .05, .04, 'paint_accent')     # thin trim line along both edges
    H.edge_windows(7.8, -2.0, 24, inset=.4)
    # cargo hatch (the cargo is inside; this is the loading hatch)
    z = H.z(1.4)
    b.box(0, 1.5, z - .02, 2.5, 2.8, .1, 'metal_dark')
    hazard_box(b, 0, 1.5, z + .08, 2.2, 2.4, 7)
    b.box(0, 1.5, z + .13, 1.5, 1.6, .03, 'metal_black')
    # stepped tower aft, windows on every face
    b.prism(mirror_x([(0, -2.5), (1.8, -2.5), (2.1, -3.0), (2.1, -6.6), (1.6, -7.2), (0, -7.2)]), 2.0, 3.1, 'paint_main_dark', top='paint_main', inset=.22)
    b.prism(mirror_x([(0, -3.2), (1.2, -3.2), (1.4, -3.6), (1.4, -6.0), (1.0, -6.4), (0, -6.4)]), 3.1, 3.9, 'paint_main_dark', top='paint_main', inset=.15)
    b.box(0, -3.9, 3.9, 4.8, 1.0, .35, 'paint_main_dark')
    b.box(0, -3.9, 4.25, 4.2, .8, .05, 'paint_main')
    b.box(0, -3.42, 4.02, 4.4, .06, .17, 'glass')
    row_x(b, -3.37, -2.1, 2.1, 30, 4.05, sz=.05, mat='window_cool')
    row_x(b, -2.62, -1.6, 1.6, 22, 2.5)
    row_x(b, -2.62, -1.6, 1.6, 22, 2.8)
    row_x(b, -3.28, -.9, .9, 12, 3.4)
    for sgn in (-1, 1):
        row_y(b, sgn * 2.13, -3.3, -6.3, 20, 2.55)
        row_y(b, sgn * 2.13, -3.3, -6.3, 20, 2.85)
        row_y(b, sgn * 1.43, -3.8, -5.8, 14, 3.5)
        mast(b, sgn * .9, -5.6, 3.9, .9)
    b.box(0, -6.0, 3.9, 1.6, .16, .55, 'metal_mid')
    b.box(0, -5.0, 3.12, 2.0, .6, .02, 'paint_accent')
    # flank walls: two window rows, bay doors with lamps
    for sgn in (-1, 1):
        x = sgn * 4.965
        row_y(b, x, .7, -5.3, 20, .93, sx=.04)
        row_y(b, x, .7, -5.3, 20, 1.13, sx=.04)
        for y in (-.6, -3.2):
            b.box(x, y, .72, .06, 1.5, .48, 'metal_black')
            b.box(x, y, 1.2, .07, 1.5, .04, 'hazard')
            b.box(x, y + .85, 1.2, .06, .08, .06, 'lamp_y')
            b.box(x, y - .85, 1.2, .06, .08, .06, 'lamp_y')
        for y in (1.0, -1.9, -4.6):
            b.box(sgn * 4.93, y, .7, .14, .2, .7, 'metal_mid')
    for sgn in (-1, 1):
        b.vents(sgn * 3.1, -5.0, H.z(-5.0) - .02, .5, 1.0, 5, axis='x')
    # stern wall and six hex thrusters
    b.prism(mirror_x([(0, -7.7), (4.7, -7.7), (4.7, -8.0), (0, -8.0)]), .15, 2.35, 'metal_dark')
    for x in (.8, 2.2, 3.6):
        for s in (-1, 1):
            thruster(b, s * x, -8.0, 1.25, .62)
    b.box(0, -7.85, 2.2, 8.6, .08, .06, 'paint_accent')
    # gun slots
    out = []
    for x, y in ((1.15, 6.3), (2.1, 3.2), (2.7, -.6), (2.8, -5.2)):
        for s in (-1, 1):
            out.append((s * x, y, H.z(y)))
    return out

# ================================================================= B: Shard. Kite fuselage, swept blade wings carrying the guns, boxy thruster bar.
SECS_B = [
    (11.0, ring8(.1, .2, .2, .1, .5, .6, .7, .9)),
    (7.0, ring8(.9, 1.6, 1.6, .8, .1, .6, 1.1, 1.8)),
    (2.0, ring8(2.4, 3.0, 3.0, 2.0, 0, .7, 1.3, 2.5)),
    (-3.5, ring8(2.6, 3.2, 3.2, 2.3, 0, .8, 1.4, 2.6)),
    (-7.0, ring8(2.2, 2.8, 2.8, 2.2, 0, .8, 1.4, 2.4)),
]

def shard(b):
    H = Hull(b, SECS_B)
    for y in (6.0, 3.0, -.5, -4.0):
        H.seam(y, inset=.2)
    H.strip(0, 10.0, 5.0, .12, .06, 'paint_accent')
    # wings
    def wings():
        b.prism([(2.6, 3.0), (5.0, -4.4), (5.0, -7.4), (2.4, -7.0)], .2, 1.3, 'paint_main_dark', top='paint_main', inset=.35)
        b.prism([(3.0, 2.0), (4.95, -3.9), (4.85, -3.9), (2.9, 2.0)], 1.3, 1.34, 'paint_accent')          # rust leading-edge stripe
        b.box(4.1, -5.6, 1.28, 1.2, 1.2, .04, 'metal_dark')
        b.vents(4.1, -5.6, 1.31, 1.0, 1.0, 5, axis='x') if False else None
        for k in range(5):
            b.box(4.1, -5.2 - k * .18, 1.32, .9, .06, .03, 'metal_mid')
        # tail fin
        b.prism([(1.9, -4.2), (2.4, -7.0), (2.0, -7.2), (1.7, -5.0)], 2.2, 3.4, 'paint_main_dark', top='paint_main', inset=.12)
        b.box(2.06, -5.7, 2.9, .04, 1.0, .06, 'paint_accent')
        row_y(b, 2.42, -5.0, -6.8, 8, 2.6, sx=.03)
    b.sym(wings)
    for sgn in (-1, 1):
        row_y(b, sgn * 3.18, 1.0, -6.0, 30, 1.0, sx=.04) if False else None
    # low bridge wedge with a window band
    b.prism(mirror_x([(0, 3.6), (1.2, 2.6), (1.5, -.5), (0, -.5)]), 2.0, 2.8, 'paint_main_dark', top='paint_main', inset=.3)
    b.box(0, 3.05, 2.35, 1.9, .06, .2, 'glass')
    row_x(b, 3.0, -.9, .9, 14, 2.42, sz=.05, mat='window_cool')
    for sgn in (-1, 1):
        b.prism([(sgn * 1.0, 2.8), (sgn * 1.28, 2.55), (sgn * 1.42, -.2), (sgn * 1.0, -.2)], 2.8, 2.84, 'paint_accent')
        row_y(b, sgn * 1.45, 2.2, -.2, 14, 2.3)
    H.edge_windows(9.0, -6.5, 36, inset=.3)
    for y0, y1 in ((-1.0, -2.2), (-3.0, -4.0), (-4.9, -6.2)):
        H.strip(0, y0, y1, 1.3, .04, 'paint_main_dark', lift=0)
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
    return out

# ================================================================= C: Citadel. Three stepped tiers (one per floor), broadside gun shelves, cargo door in the bow.
def citadel(b):
    b.prism(mirror_x([(0, 9.0), (3.0, 9.0), (5.0, 7.0), (5.0, -6.5), (4.2, -8.0), (0, -8.0)]), 0, 1.6, 'metal_mid', top='paint_main_dark', bevel=.3, bev='paint_main_dark')
    b.prism(mirror_x([(0, 7.6), (2.2, 7.6), (3.1, 6.6), (3.1, -5.5), (2.6, -7.0), (0, -7.0)]), 1.5, 2.7, 'metal_mid', top='paint_main', bevel=.25, bev='paint_main_dark')
    b.prism(mirror_x([(0, 5.5), (1.5, 5.5), (2.0, 4.6), (2.0, -4.0), (1.6, -5.5), (0, -5.5)]), 2.6, 3.6, 'metal_mid', top='paint_main', bevel=.25, bev='paint_main_dark')
    # plating on the flat tops
    b.plates(-1.3, -.4, 1.3, 5.2, 3.6, 3, 6, 'paint_main', gap=.07, h=.03)
    b.plates(-2.1, 5.7, 2.1, 7.1, 2.7, 4, 2, 'paint_main', gap=.07, h=.03)
    # tower aft on the top tier
    b.prism(mirror_x([(0, -1.0), (1.3, -1.0), (1.5, -1.5), (1.5, -4.4), (1.1, -4.9), (0, -4.9)]), 3.5, 4.5, 'paint_main_dark', top='paint_main', bevel=.15, bev='paint_main_dark')
    b.box(0, -2.2, 4.5, 3.6, 1.0, .35, 'paint_main_dark')
    b.box(0, -2.2, 4.85, 3.2, .8, .05, 'paint_main')
    b.box(0, -1.68, 4.62, 3.4, .06, .16, 'glass')
    row_x(b, -1.63, -1.6, 1.6, 26, 4.66, sz=.05, mat='window_cool')
    row_x(b, -1.0, -1.1, 1.1, 18, 3.8)
    row_x(b, -1.0, -1.1, 1.1, 18, 4.1)
    for sgn in (-1, 1):
        row_y(b, sgn * 1.5, -1.7, -4.2, 16, 3.8)
        mast(b, sgn * .7, -4.2, 4.5, .9)
    b.box(0, -3.8, 4.5, 1.4, .16, .55, 'metal_mid')
    b.box(0, -3.0, 3.52, 1.6, .5, .02, 'paint_accent')
    for sgn in (-1, 1):
        # window rows on every tier wall, bay doors on the lowest, buttresses on the second
        row_y(b, sgn * 4.965, 6.2, -5.6, 36, .95, sx=.04)
        row_y(b, sgn * 3.08, 5.8, -4.8, 28, 1.95, sx=.04)
        row_y(b, sgn * 1.98, 4.2, -3.6, 22, 3.0, sx=.04)
        for y in (3.5, .1, -3.3):
            b.box(sgn * 4.965, y, .15, .06, 1.6, .55, 'metal_black')
            b.box(sgn * 4.965, y, .7, .07, 1.6, .04, 'hazard')
            b.box(sgn * 4.965, y + .9, .72, .06, .08, .06, 'lamp_y')
        for y in (6.9, 3.5, .1, -3.3):
            b.box(sgn * 3.2, y, 1.55, .3, .45, 1.0, 'metal_mid')
        b.box(sgn * 2.0, 0, 3.58, .04, 9.4, .03, 'paint_accent')
        b.box(sgn * 3.1, 0, 2.65, .04, 12.0, .03, 'paint_accent')
    # big cargo door in the bow
    b.box(0, 8.2, 1.58, 4.4, 1.1, .06, 'metal_dark')
    hazard_box(b, 0, 8.2, 1.64, 4.0, .8, 12)
    b.box(0, 8.2, 1.7, 2.8, .45, .03, 'metal_black')
    for x in (-2.0, 2.0):
        b.box(x, 8.8, 1.62, .1, .1, .06, 'lamp_y')
    # stern wall and thrusters: a huge central pair and four smaller ones
    b.prism(mirror_x([(0, -7.9), (4.2, -7.9), (4.2, -8.2), (0, -8.2)]), .05, 1.55, 'metal_dark')
    for x, r in ((1.0, .72), (2.45, .46), (3.55, .46)):
        for s_ in (-1, 1):
            thruster(b, s_ * x, -8.2, .8, r, L=1.2)
    out = []
    for y in (5.2, 1.8, -1.6, -5.0):
        for s_ in (-1, 1):
            out.append((s_ * 3.85, y, 1.6))
    return out

DESIGNS = {'max_dagger': dagger, 'max_shard': shard, 'max_citadel': citadel}

def build(name):
    """Returns [ship, guns]: the guns are their own model on the 8 slots, like in the game."""
    _mats()
    b, g = B(), B()
    sockets = DESIGNS[name](b)
    for x, y, z in sockets:
        at_socket(b, x, y, z)
        turret(g, x, y, z + .02)
    ship = b.build(name)
    guns = g.build(name + '_guns')
    print('HULL_TRIS', sum(len(p.vertices) - 2 for p in ship.data.polygons), 'GUN_TRIS_EACH', sum(len(p.vertices) - 2 for p in guns.data.polygons) // max(1, len(sockets)),
          'SLOTS', len(sockets), 'ENGINES', sum(1 for e in __import__('bpy').data.objects if e.name.startswith('engine_') and e.name.endswith(name)))
    return [ship, guns]
