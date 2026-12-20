# Earth Station candidates, round 3 (2026-12-20): looks on a polygon plan, each from its own answer to "what is this station for?".
# The user's marks for round 2: Scaffold 75 (kept here as station_p4), Atoll 45, Crown 40, Sunflower 35, Hive 15. So round 3 is all open truss.
# Not in catalog.FAMILIES and not exported: the chosen one gets a spec (art/specs/station_<id>.md) and moves into stations.py, the rest is deleted.
# Pictures: Blender -b --factory-startup -P <a wrapper that adds 'earth_cands' to catalog.FAMILIES and runs render_views.py> -- station_q1
# Shared rules (docs/design/11-models.md -> Human stations): 1 unit = 1 cell, nothing above TOP, the landing deck's middle is the origin (anchor `dock`).
import math, random
from kit import offset_poly
from shipkit import hexagon
from catalog import draw
from stations import dock, TOP

T = TOP
TAU = 2 * math.pi

# ---------------------------------------------------------------- small helpers
def ngon(n, r, ph=0.0, cx=0, cy=0): return [(cx + r * math.cos(ph + TAU * k / n), cy + r * math.sin(ph + TAU * k / n)) for k in range(n)]

def side(b, n, k, ph=0.0):
    """A frame whose +x runs from the middle of the polygon through the middle of side k."""
    return b.at((0, 0, 0), rz=ph + TAU * (k + .5) / n)

def trap(n, a0, a1, g=0.0):
    """In a side frame: the piece of the sector between two distances from the middle, g short of the sector's edges."""
    t = math.tan(math.pi / n)
    return [(a0, -a0 * t + g), (a1, -a1 * t + g), (a1, a1 * t - g), (a0, a0 * t - g)]

def beam(b, x0, y0, x1, y1, z, w, h, m, top=None):
    """A bar from one point to another, its top at z."""
    L = math.hypot(x1 - x0, y1 - y0)
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z - h), rz=math.atan2(y1 - y0, x1 - x0)): b.box(0, 0, 0, L, w, h, m, top=top)

def lattice(b, x0, y0, x1, y1, z, w=1.4, m='station_grey', d='station_dark'):
    """An open truss: two rails, ties and diagonals, so the dark shows through."""
    L = math.hypot(x1 - x0, y1 - y0); n = max(2, int(L / (w * 1.3)))
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z), rz=math.atan2(y1 - y0, x1 - x0)):
        for s in (-1, 1): b.box(0, s * w / 2, -.26, L, .24, .26, m)
        for k in range(n + 1): b.box((-L / 2 + L * k / n) * .998, 0, -.2, .16, w - .26, .12, d)
        for k in range(n):
            xa = -L / 2 + L * (k + .5) / n; s = 1 if k % 2 else -1
            with b.at((xa, 0, -.17), rz=s * math.atan2(w - .3, L / n)): b.box(0, 0, 0, math.hypot(L / n, w - .3) - .3, .12, .08, d)

def tube(b, p0, p1, r, m='hull_light', band='trim_orange', every=5.0, segs=8):
    """A pressurised tube with a band every few cells."""
    L = math.dist(p0, p1); n = int(L / every); prof, mats = [(0, r)], []
    for k in range(1, n + 1):
        t = k / (n + 1); e = .22 / L
        prof += [(t - e, r), (t - e, r * 1.09), (t + e, r * 1.09), (t + e, r)]; mats += [m, band, band, band]
    prof.append((1, r)); mats.append(m)
    b.lathe(p0, p1, prof, segs, mats)

def stripe(b, x0, y0, x1, y1, z, w, m):
    """A flat painted line."""
    L = math.hypot(x1 - x0, y1 - y0)
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z + .01), rz=math.atan2(y1 - y0, x1 - x0)):
        b.decal([(-L / 2, -w / 2, 0), (L / 2, -w / 2, 0), (L / 2, w / 2, 0), (-L / 2, w / 2, 0)], m, (0, 0, 1))

def dashes(b, x0, y0, x1, y1, z, n, wid=.3, m='window', fill=.55):
    """A row of flat marks: windows in a roof, lane marks."""
    L = math.hypot(x1 - x0, y1 - y0); s = L / n
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z + .012), rz=math.atan2(y1 - y0, x1 - x0)):
        for k in range(n):
            c = -L / 2 + (k + .5) * s; h = s * fill / 2
            b.decal([(c - h, -wid / 2, 0), (c + h, -wid / 2, 0), (c + h, wid / 2, 0), (c - h, wid / 2, 0)], m, (0, 0, 1))

def ringmark(b, o, i, z, m):
    """A painted band between two outlines with the same number of points."""
    n = len(o)
    for k in range(n): b.decal([(*o[k], z + .012), (*o[(k + 1) % n], z + .012), (*i[(k + 1) % n], z + .012), (*i[k], z + .012)], m, (0, 0, 1))

def hexmark(b, x, y, z, r, m='hazard', w=.3): ringmark(b, hexagon(r, x, y, math.pi / 6), hexagon(r - w, x, y, math.pi / 6), z, m)

def lamp(b, x, y, z, m='lamp_y', s=.3): b.box(x, y, z, s, s, .08, m)

def heap(b, x, y, z, sx, sy, h, seed):
    """A heap of ore in a bin."""
    rnd = random.Random(seed)
    with b.allow_clip():
        b.ico(1, 1, lambda c, n, i: None if n.z < -.1 else ('rock_light' if rnd.random() < .18 else ('rock_dark' if rnd.random() < .3 else 'rock')), jitter=.22, scale=(sx, sy, h), seed=seed, center=(x, y, z))

def roundtank(b, x, y, z, r, h, m='hull_light'):
    b.lathe((x, y, z), (x, y, z + h), [(0, r), (.45, r), (.45, r * 1.06), (.6, r * 1.06), (.6, r), (.85, r), (1, r * .72)], 12, [m, 'metal_dark', 'metal_dark', 'metal_dark', m, m], cap1=m)
    b.box(x, y, z + h, r * .3, r * .3, .08, 'metal_dark')

def pad(b, x, y, z, r=5.6):
    """A berth for a visiting ship: a small hexagon to land on."""
    b.prism(hexagon(r, x, y), z - .7, z, 'station_grey', top='runway')
    hexmark(b, x, y, z, r * .62)
    for p in hexagon(r - .9, x, y): lamp(b, *p, z, 'lamp_b', .28)
    b.anchor('berth', (x, y, z))

def dish(b, x, y, z, r, h, eye='trim_orange'):
    """A dish seen from above: a pale bowl, two rings, the feed on three legs."""
    b.lathe((x, y, z), (x, y, z + h), [(0, r * .18), (.45, r * .3), (1, r)], 18, ['metal_dark', 'metal_mid'], cap1='hull_light')
    for rr in (.68, .36): ringmark(b, ngon(18, r * rr, 0, x, y), ngon(18, r * rr - .16, 0, x, y), z + h, 'metal_mid')
    b.prism(hexagon(r * .13, x, y), z + h, z + h + .25, 'metal_dark', top=eye)
    for k in range(3):
        c, s = math.cos(.5 + k * TAU / 3), math.sin(.5 + k * TAU / 3)
        beam(b, x + c * r * .12, y + s * r * .12, x + c * r * .93, y + s * r * .93, z + h + .2, .2, .1, 'metal_dark')

# ================================================================ 4. SCAFFOLD (hexagon web)
# Job: Earth's first shipyard is not finished and never will be: it is a frame that things get bolted to, and the player's fleet is
#   built on it. So the station is mostly not there yet, and what is there shows where the work is.
# Look: a web: six trusses out from the hexagon deck, three hexagon rings of truss across them, a node at every crossing, the dark
#   showing through. Some bays are filled: floor plates laid (and some still missing) with the Exchange hall on them, cans of homes
#   and tanks close to the deck, two slips with a hull each (one nearly plated, one only ribs) under a yellow gantry, three berths,
#   one solar bay, one radiator bay. The outer bays are mostly empty, a red lamp at their corners.
# Never: a bay filled edge to edge by one solid, more filled bays than empty ones in the outer ring.
def scaffold(b):
    ZW = T - .9; t6 = math.tan(math.pi / 6); G = 2.0
    b.prism(hexagon(13.4), T - 2.8, T - 1.5, 'station_grey')
    dock(b, hexagon(12.4), z=T - .4, lamps=2.6)
    RR = (25.0, 41.0, 57.0)
    for k in range(6):
        c, s = math.cos(k * math.pi / 3), math.sin(k * math.pi / 3)
        lattice(b, 13 * c, 13 * s, 56.5 * c, 56.5 * s, ZW, 2.2)
        for i, r in enumerate(RR):
            V = hexagon(r); lattice(b, *V[k], *V[(k + 1) % 6], ZW - .01, 1.8)
            b.prism(hexagon(2.3, r * c, r * s, k * math.pi / 3), ZW - .9, ZW + .15, 'station_grey', top='metal_mid', bevel=.15)
            lamp(b, r * c, r * s, ZW + .15, 'lamp_r' if i == 2 else 'lamp_y', .45)

    def y(r, f): return f * (r * t6 - G)
    def floor(a0, a1, rows, cols, skip=(), top='station_dark', z=ZW - .12, th=.25):
        for i in range(rows):
            r0 = a0 + (a1 - a0) * i / rows; r1 = a0 + (a1 - a0) * (i + 1) / rows - .28
            for j in range(cols):
                if (i, j) in skip: continue
                f0, f1 = -1 + 2 * j / cols, -1 + 2 * (j + 1) / cols
                b.prism([(r0, y(r0, f0) + .14), (r1, y(r1, f0) + .14), (r1, y(r1, f1) - .14), (r0, y(r0, f1) - .14)], z - th, z, 'station_grey', top=top)
    def cans(xs, m='hull_light'):
        for x in xs:
            L = x * t6 - G - .6
            tube(b, (x, -L, ZW), (x, L, ZW), .85, m, every=4.4); dashes(b, x, -L + .7, x, L - .7, ZW + .85, int(L * 1.2), .26)
    def hull(x, L, W, stage):
        with b.at((x, 0, 0), rz=math.pi / 2):
            for sy in (-1, 1): beam(b, -L / 2 - 1, sy * (W / 2 + 1.5), L / 2 + 1, sy * (W / 2 + 1.5), ZW + .1, .5, .5, 'metal_dark', top='metal_mid')
            shape = [(-L / 2, -W * .34), (L / 2 - W * .9, -W / 2), (L / 2, -W * .13), (L / 2, W * .13), (L / 2 - W * .9, W / 2), (-L / 2, W * .34)]
            if stage:
                b.prism(shape, ZW - .7, ZW + .45, 'mod_laser', bevel=.2)
                b.prism([(-L / 2 + .4, -W * .3), (-L * .05, -W * .4), (-L * .05, W * .4), (-L / 2 + .4, W * .3)], ZW + .45, ZW + .55, 'station_white')
                b.box(L * .22, 0, ZW + .45, 1.6, W * .34, .12, 'window_glass')
            else:
                b.box(0, 0, ZW - .6, L, .7, .8, 'mod_laser')
                for i in range(8):
                    u = -L / 2 + .6 + i * (L - 1.6) / 7; w = W * (.72 + .28 * min(1, (L / 2 - u) / (W * .9))) * (1 if u < L / 2 - W * .9 else .55)
                    b.box(u, 0, ZW - .5, .35, w, .75, 'mod_laser')
            g = L * (.12 if stage else -.2)
            beam(b, g, -W / 2 - 1.7, g, W / 2 + 1.7, ZW + .85, 1.0, .3, 'furn_yellow', top='hazard')
            for sy in (-1, 1): b.box(g, sy * (W / 2 + 1.5), ZW + .1, .8, .8, .45, 'metal_dark')
    def berth(x):
        beam(b, x + 5, 0, x + 6.9, 0, ZW - .25, 1.8, .4, 'station_grey')
        pad(b, x, 0, ZW - .1, 6.0)
    def radiator(a0, a1):
        b.box((a0 + a1) / 2, 0, ZW - .5, a1 - a0, 1.1, .6, 'metal_dark', top='trim_orange')
        x = a0 + .9
        while x < a1: b.box(x, 0, ZW + .1, 1.5, 2 * (x * t6 - G - .6), .1, 'metal_dark', top='hull_dark'); x += 2.2
    def stock(x, yy, seed):
        rnd = random.Random(seed)
        for i in range(4): b.box(x + rnd.uniform(-.3, .3), yy + i * 2.3, ZW, 2.0, 1.7, rnd.choice((.3, .5, .7)), rnd.choice(('metal_mid', 'station_white', 'hull_mid')), top='metal_mid')

    with side(b, 6, 0):
        cans((15.4, 18.6))
        floor(23.6, 33.8, 3, 4); b.prism(trap(6, 25.2, 31.6, 6.4), ZW - .12, ZW + .85, 'station_white', top='station_grey', bevel=.2)
        b.prism(trap(6, 28.0, 28.9, 9.4), ZW + .85, ZW + .9, 'metal_dark', top='window'); b.prism(trap(6, 24.4, 25.2, 6.4), ZW - .12, ZW + .4, 'trim_orange')
        floor(38, 47.6, 2, 3, top='solar', z=ZW, th=.16)
    with side(b, 6, 1):
        floor(13.8, 20.2, 2, 2); b.prism(hexagon(2.5, 16.6, 0), ZW - .12, ZW + .5, 'station_grey', top='station_white', inset=.2)
        b.prism(hexagon(2.5, 16.6, 0), ZW + .5, ZW + .85, 'glass_dark', top='station_white', inset=.3); lamp(b, 16.6, 0, ZW + .85, 'lamp_r', .45)
        hull(28.8, 19, 6.2, 1)
        stock(49.4, -4, 3)
    with side(b, 6, 2):
        roundtank(b, 16.4, -3.3, ZW - 1.1, 2.5, 1.9); roundtank(b, 16.4, 3.3, ZW - 1.1, 2.5, 1.9, 'hull_mid'); b.box(16.4, 0, ZW - .6, 1.2, 13, .4, 'station_grey')
        hull(43, 24, 7.4, 0)
    with side(b, 6, 3):
        cans((15.4, 18.6), 'hull_mid')
        floor(23.6, 33.8, 3, 4, skip={(0, 3), (1, 0), (2, 0), (2, 1), (2, 3)})
        for i, (x, yy) in enumerate(((25, -3), (25, -.6), (25, 1.8), (28.4, -5), (28.4, -2.4), (28.6, 3))): b.box(x, yy, ZW - .12, 2.4, 1.9, (.5, .9)[i % 2], ('mod_cargo', 'metal_mid', 'trim_orange')[i % 3])
        berth(43)
    with side(b, 6, 4):
        floor(13.8, 20.2, 2, 2); b.box(17, 0, ZW - .12, 5, 9, .9, 'hull_mid', top='station_grey', bevel=.15); b.vents(17, 0, ZW + .78, 3, 6, 5)
        berth(28.8)
        floor(36.7, 41.6, 1, 4, skip={(0, 0), (0, 3)}); stock(49.4, 6, 7)
    with side(b, 6, 5):
        floor(13.8, 20.2, 2, 2, skip={(1, 1)})
        b.prism(trap(6, 14.4, 19.4, 3.4), ZW - .12, ZW + .7, 'window_glass', top='lab_leaf', inset=1.0)
        radiator(23.4, 34)
        berth(43)
    for k, f in ((1, .3), (4, -.25)):                                                              # carts on the middle ring
        V = hexagon(41.0); (x0, y0), (x1, y1) = V[k], V[(k + 1) % 6]
        with b.at((x0 + (x1 - x0) * (.5 + f), y0 + (y1 - y0) * (.5 + f), 0), rz=math.atan2(y1 - y0, x1 - x0)): b.box(0, 0, ZW, 2.8, 2.4, .4, 'furn_yellow', top='hazard')

draw('station_p4', 'station', scaffold)

# ---------------------------------------------------------------- round 3 helpers (truss stations)
ZW = T - .9                                                     # the top of every truss

def node(b, x, y, r=2.2, m='lamp_y', rot=0.0, s=.45):
    b.prism(hexagon(r, x, y, rot), ZW - .9, ZW + .15, 'station_grey', top='metal_mid', bevel=.15); lamp(b, x, y, ZW + .15, m, s)

def plates(b, q, rows, cols, skip=(), top='station_dark', z=ZW - .12, th=.25):
    """Floor plates laid in a four-sided bay (corners as trap() gives them), some not yet."""
    def L(p, r, u): return (p[0] + (r[0] - p[0]) * u, p[1] + (r[1] - p[1]) * u)
    def P(u, v): return L(L(q[0], q[1], u), L(q[3], q[2], u), v)
    for i in range(rows):
        for j in range(cols):
            if (i, j) in skip: continue
            u0, u1, v0, v1 = i / rows, (i + 1) / rows, j / cols, (j + 1) / cols
            b.prism(offset_poly([P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1)], .14), z - th, z, 'station_grey', top=top)

def cans(b, x, L, m='hull_light'):
    """A can of homes across the frame at x, half as long as L."""
    tube(b, (x, -L, ZW), (x, L, ZW), .85, m, every=4.4); dashes(b, x, -L + .7, x, L - .7, ZW + .85, max(2, int(L * 1.2)), .26)

def slip(b, L, W, stage):
    """A hull being built, nose to +x, between two rails under a yellow gantry. stage 0: keel and ribs; 1: plated in primer."""
    for sy in (-1, 1): beam(b, -L / 2 - 1, sy * (W / 2 + 1.5), L / 2 + 1, sy * (W / 2 + 1.5), ZW + .1, .5, .5, 'metal_dark', top='metal_mid')
    if stage:
        b.prism([(-L / 2, -W * .34), (L / 2 - W * .9, -W / 2), (L / 2, -W * .13), (L / 2, W * .13), (L / 2 - W * .9, W / 2), (-L / 2, W * .34)], ZW - .7, ZW + .45, 'mod_laser', bevel=.2)
        b.prism([(-L / 2 + .4, -W * .3), (-L * .05, -W * .4), (-L * .05, W * .4), (-L / 2 + .4, W * .3)], ZW + .45, ZW + .55, 'station_white')
        b.box(L * .22, 0, ZW + .45, 1.6, W * .34, .12, 'window_glass')
    else:
        b.box(0, 0, ZW - .6, L, .7, .8, 'mod_laser')
        for i in range(8):
            u = -L / 2 + .6 + i * (L - 1.6) / 7; w = W * (.72 + .28 * min(1, (L / 2 - u) / (W * .9))) * (1 if u < L / 2 - W * .9 else .55)
            b.box(u, 0, ZW - .5, .35, w, .75, 'mod_laser')
    g = L * (.12 if stage else -.2)
    beam(b, g, -W / 2 - 1.7, g, W / 2 + 1.7, ZW + .85, 1.0, .3, 'furn_yellow', top='hazard')
    for sy in (-1, 1): b.box(g, sy * (W / 2 + 1.5), ZW + .1, .8, .8, .45, 'metal_dark')

def fins(b, x0, x1, hw):
    """Radiator: a hot spine along x, dark sheets across it; hw(x) = half a sheet's length there."""
    b.box((x0 + x1) / 2, 0, ZW - .5, x1 - x0, 1.1, .6, 'metal_dark', top='trim_orange')
    x = x0 + .9
    while x < x1: b.box(x, 0, ZW + .1, 1.5, 2 * hw(x), .1, 'metal_dark', top='hull_dark'); x += 2.2

def stock(b, x, y, seed, n=4):
    rnd = random.Random(seed)
    for i in range(n): b.box(x + rnd.uniform(-.3, .3), y + i * 2.3, ZW, 2.0, 1.7, rnd.choice((.3, .5, .7)), rnd.choice(('metal_mid', 'station_white', 'hull_mid')), top='metal_mid')

def crates(b, pts, seed, z=ZW - .12):
    rnd = random.Random(seed)
    for x, y in pts: b.box(x, y, z, 2.4, 1.9, rnd.choice((.5, .9)), rnd.choice(('mod_cargo', 'metal_mid', 'trim_orange', 'hull_mid')))

def hall(b, x, sx, sy):
    """The Exchange: a pale hall with a thin skylight and an orange awning on its inner side."""
    b.box(x, 0, ZW - .12, sx, sy, .97, 'station_white', top='station_grey', bevel=.2)
    b.box(x, 0, ZW + .85, .8, sy * .6, .05, 'metal_dark', top='window'); b.box(x - sx / 2 - .4, 0, ZW - .12, .8, sy, .5, 'trim_orange')

def tower(b, x, y):
    b.prism(hexagon(2.5, x, y), ZW - .12, ZW + .5, 'station_grey', top='station_white', inset=.2)
    b.prism(hexagon(2.5, x, y), ZW + .5, ZW + .85, 'glass_dark', top='station_white', inset=.3); lamp(b, x, y, ZW + .85, 'lamp_r', .45)

def cart(b, p0, p1, f):
    """A yellow work cart on a truss, f of the way along it."""
    with b.at((p0[0] + (p1[0] - p0[0]) * f, p0[1] + (p1[1] - p0[1]) * f, 0), rz=math.atan2(p1[1] - p0[1], p1[0] - p0[0])): b.box(0, 0, ZW, 2.8, 2.4, .4, 'furn_yellow', top='hazard')

def deck(b, ph=0.0):
    b.prism(hexagon(13.4, 0, 0, ph), T - 2.8, T - 1.5, 'station_grey'); dock(b, hexagon(12.4, 0, 0, ph), z=T - .4, lamps=2.6)

# ================================================================ 5. HOOP (18-gon)
# Job: a harbour needs an edge more than it needs a wall: everything inside the hoop is Earth's water, and what Earth owns in orbit
#   hangs on the hoop. So the station is a boom round a calm middle, and most of the boom is still bare.
# Look: an 18-gon made of two truss rings ten cells apart, a tie and a node at every corner. Eleven of its bays hold something: homes,
#   the Exchange, the tower, a garden, tanks, a radiator, solar, crates; two berths hang inward. The rest is empty truss. One bay is
#   cut out: the gate, green lamp one side, red the other. The hexagon deck sits in the middle on three trusses; a slip with a hull
#   in primer is moored to one of them. Between deck and hoop: nothing.
# Never: a bay filled edge to edge, anything outside the outer ring, a second gate.
def hoop(b):
    P = math.radians(-10); t = math.tan(math.pi / 18); GATE = 9
    Vo, Vi = ngon(18, 57, P), ngon(18, 47, P)
    for k in range(18):
        a = P + k * TAU / 18; c, s = math.cos(a), math.sin(a)
        if k != GATE:
            lattice(b, *Vo[k], *Vo[(k + 1) % 18], ZW - .01, 1.8); lattice(b, *Vi[k], *Vi[(k + 1) % 18], ZW - .01, 1.6)
        lattice(b, 47 * c, 47 * s, 57 * c, 57 * s, ZW, 1.6)
        g = k in (GATE, GATE + 1); m = 'lamp_g' if k == GATE else 'lamp_r'
        node(b, 57 * c, 57 * s, 2.0, m if g else 'lamp_r', a, .9 if g else .4); node(b, 47 * c, 47 * s, 1.8, m if g else 'lamp_y', a, .9 if g else .4)
    q = trap(18, 47.8, 54.8, 1.5)
    kinds = {0: 'homes', 2: 'pad', 3: 'hall', 4: 'stock', 5: 'tower', 6: 'garden', 8: 'tanks', 10: 'radiator', 11: 'crates', 13: 'pad', 14: 'solar', 17: 'homes'}
    for k, kind in kinds.items():
        with side(b, 18, k, P):
            if kind == 'homes': cans(b, 49.7, 6.3, 'hull_mid' if k else 'hull_light'); cans(b, 52.9, 6.9)
            elif kind == 'hall': plates(b, q, 2, 4); hall(b, 51.6, 4.6, 10)
            elif kind == 'tower': plates(b, q, 2, 4, skip={(1, 0)}); tower(b, 51.3, 3.6); crates(b, ((49.6, -3.4), (49.6, -1), (52.6, -4.6)), 5)
            elif kind == 'garden': b.prism(trap(18, 48.4, 54.2, 2.6), ZW - .5, ZW + .7, 'window_glass', top='lab_leaf', inset=1.0)
            elif kind == 'tanks':
                b.box(51.3, 0, ZW - .5, 1.2, 14, .4, 'station_grey')
                for y in (-3.6, 3.6): roundtank(b, 51.3, y, ZW - 1.0, 2.7, 1.8, 'hull_light' if y < 0 else 'hull_mid')
            elif kind == 'radiator':
                b.box(51.3, 0, ZW - .5, 1.1, 14, .6, 'metal_dark', top='trim_orange')
                for y in range(-6, 7, 2): b.box(51.3, y, ZW + .1, 6.4, 1.4, .1, 'metal_dark', top='hull_dark')
            elif kind == 'solar': plates(b, q, 1, 3, top='solar', z=ZW, th=.16)
            elif kind == 'crates': plates(b, q, 2, 4, skip={(0, 0), (1, 3), (1, 2)}); crates(b, ((49.6, -1.4), (49.6, 1), (49.6, 3.4), (52.8, -3.6), (52.8, -1.2)), 11)
            elif kind == 'stock': stock(b, 55.9, -4, 4)
            elif kind == 'pad': beam(b, 45.0, 0, 47.2, 0, ZW - .25, 1.8, .4, 'station_grey'); pad(b, 40, 0, ZW - .1)
    for a in (100, 220, 340):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); lattice(b, 13 * c, 13 * s, 46.4 * c, 46.4 * s, ZW, 2.2)
    with b.at((0, 0, 0), rz=math.radians(220)):
        for x in (23, 37): beam(b, x, 1.0, x, 3.0, ZW - .2, .8, .4, 'station_grey')
        with b.at((30, 7.6, 0)): slip(b, 20, 6.2, 1)
    deck(b, math.radians(100))

draw('station_q1', 'station', hoop)

# ================================================================ 6. LODESTAR (hexagram)
# Job: this is the light every pilot of Earth steers home by. A station that is a beacon must be told from any rock or ship at a
#   glance and from far off, so its job is its outline: a six-pointed star with a big lamp on each point.
# Look: two truss triangles laid across each other; where they cross, a node, and six trusses run in from the crossings to the
#   hexagon deck. Each point of the star is one thing: the sender dish with its amber eye (north), a solar point, a slip with a hull
#   in ribs, a berth with a tank, a second berth, homes with a garden at the tip. Round the deck: the Exchange, the tower, a works,
#   old homes, crates, a radiator, on floor plates that stop short of the trusses.
# Never: a ring round the star, a truss joining two points, a point left without its lamp.
def lodestar(b):
    R = 58.0; RC = R / math.sqrt(3); k3 = math.tan(math.pi / 6)
    for i in (0, 1):
        V = ngon(3, R, math.radians(90 + 60 * i))
        for k in range(3): lattice(b, *V[k], *V[(k + 1) % 3], ZW - .01 * i, 2.0); node(b, *V[k], 2.8, 'lamp_y', 0, 1.1)
    for k in range(6):
        c, s = math.cos(k * math.pi / 3), math.sin(k * math.pi / 3)
        lattice(b, 13 * c, 13 * s, RC * c, RC * s, ZW + .01, 2.0); node(b, RC * c, RC * s, 2.3, 'lamp_r', k * math.pi / 3)
    def hw(x, g=2.4): return (R - x) * k3 - g
    def inner(a0, a1): return trap(6, a0, a1, 2.2)
    def fr(a): return b.at((0, 0, 0), rz=math.radians(a))
    with fr(90):
        lattice(b, 30, 0, 48, 0, ZW - .3, 1.6); dish(b, 40.5, 0, ZW - 2.0, 7.2, 1.9, 'light_orange')
        plates(b, inner(16, 21.4), 1, 2); tower(b, 18.6, 0)
    with fr(30):
        for x0, x1 in ((30.6, 36.8), (37.6, 43.8), (44.6, 50.8)):
            b.prism([(x0, -hw(x0)), (x1, -hw(x1)), (x1, hw(x1)), (x0, hw(x0))], ZW - .16, ZW, 'metal_dark', top='solar'); stripe(b, x0, 0, x1, 0, ZW, .13, 'metal_dark')
        plates(b, inner(16, 27.2), 3, 3); hall(b, 22.6, 4.8, 11)
    with fr(150):
        with b.at((35.2, 0, 0), rz=math.pi / 2): slip(b, 17, 6, 0)
        stock(b, 43.5, -3.4, 2, 3)
        plates(b, inner(16, 22), 2, 2); b.box(19, 0, ZW - .12, 4.4, 8, .9, 'hull_mid', top='station_grey', bevel=.15); b.vents(19, 0, ZW + .78, 2.6, 5, 5)
    with fr(210):
        pad(b, 37, 0, ZW - .1); beam(b, 30, 0, 32, 0, ZW - .25, 1.8, .4, 'station_grey'); roundtank(b, 46.6, 0, ZW - 1.0, 2.4, 1.8); beam(b, 42, 0, 44.4, 0, ZW - .25, .8, .4, 'station_grey')
        cans(b, 17, 6.6, 'hull_mid'); cans(b, 20.2, 8.4, 'hull_mid')
    with fr(270):
        pad(b, 37, 0, ZW - .1); beam(b, 30, 0, 32, 0, ZW - .25, 1.8, .4, 'station_grey')
        plates(b, inner(17, 27.2), 3, 4, skip={(0, 0), (2, 0), (2, 1), (1, 3)}); crates(b, ((19, -1.5), (19, 1), (22.4, 2.4), (22.4, -.2), (25.8, 4)), 3)
    with fr(330):
        for x in (32.6, 35.9, 39.2): cans(b, x, hw(x, 3.2))
        b.prism([(42.4, -hw(42.4, 3)), (48.4, -hw(48.4, 3)), (48.4, hw(48.4, 3)), (42.4, hw(42.4, 3))], ZW - .5, ZW + .7, 'window_glass', top='lab_leaf', inset=.8)
        fins(b, 16, 27.4, lambda x: x * k3 - 2.9)
    V = ngon(3, R, math.radians(90)); cart(b, V[1], V[2], .37)
    deck(b)

draw('station_q2', 'station', lodestar)

# ================================================================ 7. NAUTILUS (12-gon spiral)
# Job: Earth adds one bay to its station whenever it can pay for one, and has done since the first. So the station is its own
#   history: you read its age round it like the chambers of a shell, and you see where the next bay will go.
# Look: twelve trusses out from the hexagon deck, each a little longer than the one before, joined at their ends: a spiral, not a
#   ring, with one long step where the newest bay meets the oldest. The oldest, smallest bays hold old homes, the Exchange, a garden,
#   tanks; the middle ones a works, a berth, a radiator, solar; the newest and largest are the yard: two slips, two berths, stock,
#   and past the last node two bare rails with a red lamp where the next bay is going up.
# Never: a closed outer ring, two bays of one size, anything in the newest bay but stock.
def nautilus(b):
    Rk = [30 + 2.6 * k for k in range(13)]; t = math.tan(math.pi / 12)
    def pt(k, r): return (r * math.cos(k * TAU / 12), r * math.sin(k * TAU / 12))
    def mid(k): return (21 + Rk[k]) / 2
    for k in range(12):
        lattice(b, *pt(k, 13), *pt(k, Rk[12] if k == 0 else Rk[k]), ZW, 2.0)
        lattice(b, *pt(k, 21), *pt(k + 1, 21), ZW - .01, 1.6)
        lattice(b, *pt(k, Rk[k]), *pt(k + 1, Rk[k + 1]), ZW - .01, 1.8)
        if k >= 8: lattice(b, *pt(k, mid(k)), *pt(k + 1, mid(k + 1)), ZW - .02, 1.6); node(b, *pt(k, mid(k)), 1.7, 'lamp_y', k * TAU / 12, .35)
        node(b, *pt(k, 21), 1.8, 'lamp_y', k * TAU / 12, .35); node(b, *pt(k, Rk[k]), 2.2, 'lamp_r', k * TAU / 12)
    node(b, *pt(0, Rk[12]), 2.5, 'lamp_g', 0, .9); node(b, *pt(0, mid(12)), 1.7, 'lamp_y', 0, .35)
    def hw(x, g=2.0): return x * t - g
    def bay(a0, a1, g=2.0): return trap(12, a0, a1, g)
    def sec(k): return b.at((0, 0, 0), rz=(k + .5) * TAU / 12)
    with sec(0): cans(b, 24.3, 4.1, 'hull_mid'); cans(b, 27.4, 4.9, 'hull_mid')
    with sec(1): plates(b, bay(22.6, 31), 2, 3); hall(b, 26.8, 4.6, 8.2)
    with sec(2): b.prism(bay(23, 28.4, 2.8), ZW - .5, ZW + .7, 'window_glass', top='lab_leaf', inset=.8); cans(b, 31.2, 5.9)
    with sec(3): roundtank(b, 26.2, 0, ZW - 1.0, 3.0, 1.8); roundtank(b, 33, 0, ZW - 1.0, 3.4, 1.8, 'hull_mid'); b.box(29.5, 0, ZW - .5, 14, 1.0, .4, 'station_grey')
    with sec(4):
        plates(b, bay(22.6, 37.4), 4, 3, skip={(3, 0), (3, 2), (2, 2)}); b.box(25.4, 0, ZW - .12, 4, 7, .9, 'hull_mid', top='station_grey', bevel=.15); b.vents(25.4, 0, ZW + .78, 2.4, 4.4, 5)
        crates(b, ((30, -3.2), (30, -.8), (30, 1.6), (33.4, -1.6), (33.4, .8)), 4); tower(b, 35.4, 0)
    with sec(5): beam(b, 22, 0, 28, 0, ZW - .25, 1.8, .4, 'station_grey'); pad(b, 33, 0, ZW - .1)
    with sec(6): fins(b, 23, 43, lambda x: hw(x, 2.6))
    with sec(7): plates(b, bay(24, 45.4), 3, 2, top='solar', z=ZW, th=.16)
    with sec(8):
        beam(b, 22, 0, 25, 0, ZW - .25, 1.8, .4, 'station_grey'); pad(b, 29.6, 0, ZW - .1, 5.0)
        with b.at((43, 0, 0), rz=math.pi / 2): slip(b, 15, 5.6, 1)
    with sec(9): plates(b, bay(22.6, 34.6), 3, 3, skip={(0, 2), (1, 0), (2, 0), (2, 1)}); stock(b, 30, -3, 9, 3); beam(b, 50.2, 0, 52.4, 0, ZW - .25, 1.8, .4, 'station_grey'); pad(b, 45, 0, ZW - .1)
    with sec(10):
        with b.at((46.8, 0, 0), rz=math.pi / 2): slip(b, 17, 6, 0)
    with sec(11): stock(b, 57.4, -6, 6, 5); stock(b, 40.4, 2, 8, 3)
    cart(b, pt(11, Rk[11]), pt(12, Rk[12]), .4)
    x0, y0 = pt(0, Rk[12]); x1, y1 = pt(.55, Rk[12] + 1.4)
    for d in (-.8, .8): beam(b, x0 + d, y0, x1 + d, y1, ZW - .05, .26, .26, 'station_grey')
    lamp(b, x1, y1, ZW, 'lamp_r', .7)
    deck(b)

draw('station_q3', 'station', nautilus)

# ================================================================ 8. SIEVE (hexagons in hexagons)
# Job: every rock the player digs is sold here, so the station is a sorter: nets at its corners catch and hold the rock, belts carry
#   it inward, two crushers and the crucibles by the deck turn it into bars. The player sees at once how much ore Earth is sitting on.
# Look: three truss hexagons, each turned inside the last so its corners sit on the middle of the other's sides, and a small one
#   round the deck. The six outer corners are triangles: four are nets, a grid of thin bars full of grey rock (one nearly empty),
#   one is solar, one is bare. The six middle triangles: two crushers, tanks, homes, the Exchange, a berth. Covered belts run from
#   the nets to the crushers and on to two crucibles with a slit of fire. Inside: a yard of bars, two berths, a radiator.
# Never: rock outside a net, a fourth turned hexagon, a glow bigger than the two crucibles.
def sieve(b):
    c30 = math.cos(math.pi / 6); R0 = 58.0; R1 = R0 * c30; R2 = R1 * c30; R3 = 22.0; q3 = math.sqrt(3); k3 = 1 / q3
    for k in range(6):
        for i, (r, ph, w, nr, m) in enumerate(((R0, 0, 2.0, 2.5, 'lamp_r'), (R1, math.pi / 6, 1.8, 2.1, 'lamp_y'), (R2, 0, 1.8, 2.1, 'lamp_y'), (R3, 0, 1.6, 1.8, 'lamp_y'))):
            V = hexagon(r, 0, 0, ph); lattice(b, *V[k], *V[(k + 1) % 6], ZW - .01 * i, w); node(b, *V[k], nr, m, ph + k * math.pi / 3, .4)
        c, s = math.cos(k * math.pi / 3), math.sin(k * math.pi / 3); lattice(b, 13 * c, 13 * s, R2 * c, R2 * s, ZW + .01, 2.0)
    def fr(a): return b.at((0, 0, 0), rz=math.radians(a))
    def net(rocks):
        for x in (46.4, 48.9, 51.4, 53.9): h = (R0 - x) * q3 - 2.4; beam(b, x, -h, x, h, ZW - .3, .16, .12, 'metal_mid')
        for y in range(-18, 19, 3): beam(b, 45.1, y, R0 - (abs(y) + 2.6) / q3, y, ZW - .32, .16, .12, 'metal_mid')
        for i, (x, y, sx, sy, h) in enumerate(rocks): heap(b, x, y, ZW - .42, sx, sy, h, 20 + i * 7 + len(rocks))
    full = ((47.4, -9, 2.2, 3.4, .8), (47.6, -1.5, 2.4, 4.0, .9), (47.3, 7.5, 2.1, 3.8, .8), (51, -3.6, 2.2, 3.0, .7), (51.2, 3.4, 2.3, 3.2, .8), (47.2, 14.6, 1.7, 2.4, .6), (47.2, -15.4, 1.7, 2.2, .6), (54.2, .2, 1.5, 1.8, .5))
    with fr(0): net(full)
    with fr(60): net(full[:5])
    with fr(180): net(full[1:2])
    with fr(240): net(full[:7])
    with fr(120):
        for x0, x1 in ((45.4, 48.9), (49.7, 53.4)):
            h0, h1 = (R0 - x0) * q3 - 2.8, (R0 - x1) * q3 - 2.8
            b.prism([(x0, -h0), (x1, -h1), (x1, h1), (x0, h0)], ZW - .16, ZW, 'metal_dark', top='solar')
            for f in (-.5, 0, .5): stripe(b, x0, f * h0, x1, f * h1, ZW, .13, 'metal_dark')
    with fr(300): stock(b, 46.4, -5, 12, 5)
    def belt(p0, p1):
        with b.allow_clip(): tube(b, (*p0, ZW + .05), (*p1, ZW + .05), .75, 'hull_mid', every=4.0)
    def at(a, r): return (r * math.cos(math.radians(a)), r * math.sin(math.radians(a)))
    for a, nets in ((30, (0, 60)), (210, (180, 240))):                                             # the two lines: nets -> crusher -> crucible
        with fr(a):
            b.box(41.6, 0, ZW - .6, 3.8, 11, 1.4, 'hull_mid', top='station_grey', bevel=.15); b.vents(41.6, 0, ZW + .8, 2.2, 7, 6)
            for y in (-5.9, 5.9): b.box(41.6, y, ZW - .6, 4.2, .8, 1.1, 'metal_dark', top='hazard')
            with b.allow_clip():
                b.lathe((22.6, 0, ZW - .7), (22.6, 0, ZW + .5), [(0, 2.5), (.3, 2.5), (.3, 2.7), (.5, 2.7), (.5, 2.5), (.85, 2.5), (1, 2.0)], 12, ['metal_dark', 'trim_orange', 'trim_orange', 'trim_orange', 'metal_dark', 'metal_mid'], cap1='metal_black')
            b.prism(hexagon(1.4, 22.6, 0), ZW + .5, ZW + .55, 'light_orange'); b.prism([(21.0, -1.9), (22.4, -1.9), (22.4, 1.9), (21.0, 1.9)], ZW + .55, ZW + .62, 'metal_dark', top='metal_mid')
        belt(at(a, 39.6), at(a, 25.2))
        for n in nets: belt(at(n, 45.6), at(a + (n - a) * .14, 42.6))
    with fr(90):
        for y, r in ((-5.2, 2.5), (5.2, 2.5)): roundtank(b, 41.4, y, ZW - 1.0, r, 1.8)
        roundtank(b, 45.6, 0, ZW - 1.0, 1.9, 1.8, 'hull_mid')
        plates(b, trap(6, 21, 35.6, 2.2), 3, 3, skip={(2, 0)})                                        # the yard of bars
        for i, x in enumerate((23.2, 27.6, 32.4)):
            for j in range(-2 - i, 3 + i):
                if (i, j) != (2, -4): b.box(x, j * 2.1, ZW - .12, 3.0, 1.4, .3 + .15 * ((i + j) % 2), ('metal_mid', 'metal_light')[(i + j) % 3 == 0])
    with fr(150): cans(b, 40.4, 13.4); cans(b, 43.6, 8.6, 'hull_mid'); beam(b, 34, 0, 36.6, 0, ZW - .25, 1.8, .4, 'station_grey'); pad(b, 28.4, 0, ZW - .1)
    with fr(270): beam(b, 47.8, 0, 49.4, 0, ZW - .25, 1.4, .4, 'station_grey'); pad(b, 43.4, 0, ZW - .1, 4.6); beam(b, 34, 0, 36.6, 0, ZW - .25, 1.8, .4, 'station_grey'); pad(b, 28.4, 0, ZW - .1); tower(b, 22.6, 0)
    with fr(330):
        plates(b, [(38.9, -(R1 - 38.9) * q3 + 3), (44.4, -(R1 - 44.4) * q3 + 3), (44.4, (R1 - 44.4) * q3 - 3), (38.9, (R1 - 38.9) * q3 - 3)], 1, 4); hall(b, 41.6, 4.2, 12)
        fins(b, 21, 35.8, lambda x: x * k3 - 2.9)
    deck(b)

draw('station_q4', 'station', sieve)

# ================================================================ 9. SPOKES (12-gon wheel)
# Job: this is the first place people lived off Earth for good, and people need weight. So the station is a wheel: the homes are
#   the rim, the dock is the still middle, and what joins them is as light as a bicycle's spokes.
# Look: a 12-gon rim of twelve fat pressurised tubes with a round joint at each corner: most are homes with a row of windows, one is
#   a garden under glass, one the Exchange, one is older and darker, and one is missing: a bare truss with a yellow cart where it is
#   being replaced. 24 thin cables run from the rim to a ring round the hexagon deck, crossed like wire spokes. Three trusses are the
#   lifts, a berth beside each. Outside the rim, on short booms: three pairs of solar wings and two radiators.
# Never: a floor between rim and hub, a straight (uncrossed) cable, anything on the cables.
def spokes(b):
    R = 54.0; P = math.radians(15); V = ngon(12, R, P); ZC = T - 1.55
    kinds = {2: 'garden', 5: 'hall', 8: 'missing', 10: 'old', 11: 'old'}
    for k in range(12):
        (x0, y0), (x1, y1) = V[k], V[(k + 1) % 12]; L = math.hypot(x1 - x0, y1 - y0); kind = kinds.get(k, 'home'); h = L / 2 - 2.3
        with b.at(((x0 + x1) / 2, (y0 + y1) / 2, 0), rz=math.atan2(y1 - y0, x1 - x0)):
            if kind in ('home', 'old'):
                tube(b, (-h, 0, ZC), (h, 0, ZC), 1.35, 'hull_mid' if kind == 'old' else 'hull_light', every=4.6, segs=10); dashes(b, -h + .8, 0, h - .8, 0, ZC + 1.35, 10, .3)
            elif kind == 'garden':
                b.prism([(-h, -2.7), (h, -2.7), (h, 2.7), (-h, 2.7)], ZC - 1.2, ZC + 1.2, 'window_glass', top='lab_leaf', inset=.8)
                for x in range(-9, 10, 3): stripe(b, x, -1.8, x, 1.8, ZC + 1.2, .2, 'metal_dark')
            elif kind == 'hall':
                b.box(0, 0, ZC - 1.2, 2 * h, 3.6, 2.5, 'station_white', top='station_grey', bevel=.2); b.box(0, 0, ZC + 1.3, h, .7, .05, 'metal_dark', top='window')
                b.box(0, 2.3, ZC - .6, 2 * h - 4, 1.0, .5, 'trim_orange')
            else:
                lattice(b, -h, 0, h, 0, ZC + .7, 2.0); b.box(3, 0, ZC + .7, 2.8, 2.4, .4, 'furn_yellow', top='hazard'); stock(b, -6, -4.2, 8, 3)
            if k == 6:
                for x in (-4, 4): roundtank(b, x, 4.6, ZC - 1.0, 2.4, 1.9)
                b.box(0, 3.0, ZC - .6, 12, .8, .4, 'station_grey')
        b.prism(ngon(12, 2.4, 0, x0, y0), ZC - 1.5, ZC + 1.45, 'station_grey', top='metal_mid', bevel=.2); lamp(b, x0, y0, ZC + 1.45, 'lamp_y', .5)
    b.ring(ngon(12, 15.5, P), ngon(12, 14.8, P), ZW - .6, ZW, 'station_grey', top='station_grey')
    for k in range(12):
        a = P + k * TAU / 12
        for j, sg in enumerate((-1, 1)):
            ah = a + sg * math.radians(50)
            beam(b, 15.1 * math.cos(ah), 15.1 * math.sin(ah), 51.8 * math.cos(a), 51.8 * math.sin(a), ZW - .3 - .14 * j, .2, .12, 'metal_mid')
        if k % 2 == 0: beam(b, 12 * math.cos(a - P), 12 * math.sin(a - P), 14.8 * math.cos(a - P), 14.8 * math.sin(a - P), ZW - .1, 1.6, .5, 'station_grey')
    for k in (1, 5, 9):                                                                            # the lifts and their berths
        a = P + k * TAU / 12
        with b.at((0, 0, 0), rz=a): lattice(b, 15.6, 0, 51.7, 0, ZW, 2.0); beam(b, 33, 1.0, 33, 2.6, ZW - .2, 1.4, .4, 'station_grey'); pad(b, 33, 7.2, ZW - .1, 5.4)
    for k, kind in ((0, 's'), (3, 'r'), (4, 's'), (7, 's'), (10, 'r')):                              # outside the rim
        with b.at((0, 0, 0), rz=P + k * TAU / 12):
            b.box(58.6, 0, ZW - .4, 5, .9, .4, 'station_grey')
            if kind == 's':
                for y in (-6.2, 6.2): b.box(59.2, y, ZW - .16, 4.2, 10.4, .16, 'metal_dark', top='solar'); stripe(b, 57.2, y, 61.2, y, ZW, .13, 'metal_dark')
            else:
                for y in range(-7, 8, 2):
                    if y: b.box(59.2, y, ZW - .1, 4.0, 1.3, .1, 'metal_dark', top='hull_dark')
                b.box(59.2, 0, ZW - .5, 1.0, 15.4, .6, 'metal_dark', top='trim_orange')
    with b.at((0, 0, 0), rz=math.radians(90)): tower(b, 17.4, 0)
    deck(b)

draw('station_q5', 'station', spokes)
