# Earth Station candidates, round 2 (2026-12-20): five looks on a polygon plan (hexagon, 12-gon, 18-gon), each from its own answer to
# "what is this station for?". The user liked the hexagon shape of round 1, not what it was made of.
# Not in catalog.FAMILIES and not exported: the chosen one gets a spec (art/specs/station_<id>.md) and moves into stations.py, the rest is deleted.
# Pictures: Blender -b --factory-startup -P <a wrapper that adds 'earth_cands' to catalog.FAMILIES and runs render_views.py> -- station_p1
# Shared rules (docs/design/11-models.md -> Human stations): 1 unit = 1 cell, nothing above TOP, the landing deck's middle is the origin (anchor `dock`).
import math, random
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

# ================================================================ 1. HIVE (hexagons)
# Job: Earth has only just reached orbit and has no money for a grand design. The station is one standard hexagonal cell that a tug can
#   carry up, bolted on wherever the next need is. So it shows growth: what a cell holds is its trade, and the newest cells are still frames.
# Look: 19 cells in a honeycomb, a gap and a dark coupling between neighbours. The middle cell is the landing deck. Round it the first
#   six: the Exchange hall, homes, a yard, tanks, a berth. The outer twelve: solar cells, a garden under glass, ore bins, a dish, radiators,
#   another berth, and two cells that are only a frame with a stack of floor plates waiting. Every cell has the same pale rim.
# Never: two cells merged into one, a cell out of the honeycomb, a tower.
def hive(b):
    R, ZF = 12.0, T - 1.7
    D = R * math.sqrt(3) + 1.2
    def pos(q, r): return (D * math.cos(math.pi / 6) * q, D * (r + q / 2))
    def hw(y): return R - 1.2 - abs(y) * .577                                                      # half the room across a cell at y

    def slab(top='station_dark', rim='station_white'):
        b.prism(hexagon(R), ZF - 1.1, ZF, 'station_grey', top=top, inset=.5)
        b.ring(hexagon(R - .6), hexagon(R - 1.1), ZF, ZF + .2, 'station_grey', top=rim)
    def frame():
        b.ring(hexagon(R - .5), hexagon(R - 1.3), ZF - .7, ZF + .05, 'station_grey', top='metal_mid')
        for k in range(3):
            c, s = math.cos(k * math.pi / 3) * (R - 1.2), math.sin(k * math.pi / 3) * (R - 1.2)
            lattice(b, -c, -s, c, s, ZF - .05, 1.3)

    def c_homes(old):
        slab(rim='metal_mid' if old else 'station_white')
        for y in (-6.0, -2.0, 2.0, 6.0):
            L = hw(y) - 1.0
            tube(b, (-L, y, ZF + .82), (L, y, ZF + .82), .8, 'hull_mid' if old else 'hull_light', every=4.2)
            dashes(b, -L + .8, y, L - .8, y, ZF + 1.62, int(L * 1.1), .26)
        b.box(0, 0, ZF, 1.2, 13.5, .5, 'metal_dark', top='metal_mid')
    def c_market():
        slab()
        b.prism(hexagon(6.6), ZF, ZF + 1.3, 'station_white', top='station_grey', bevel=.2)
        b.ring(hexagon(3.4), hexagon(2.6), ZF + 1.3, ZF + 1.5, 'metal_dark', top='window'); b.prism(hexagon(2.6), ZF + 1.3, ZF + 1.4, 'metal_dark')
        b.ring(hexagon(6.9), hexagon(6.6), ZF, ZF + .5, 'trim_orange')
        for k in range(6):
            with b.at((0, 0, 0), rz=(k + .5) * math.pi / 3):
                for j, y in enumerate((-2.55, -.85, .85, 2.55)): b.box(7.7, y, ZF, 1.7, 1.5, .7, 'metal_dark', top=('trim_orange', 'station_white')[(j + k) % 2])
    def c_tanks(m):
        slab(rim='metal_mid')
        for k in range(3):
            a = math.pi / 2 + k * TAU / 3
            roundtank(b, 5.1 * math.cos(a), 5.1 * math.sin(a), ZF, 3.5, 1.5, m)
        b.prism(hexagon(1.0), ZF, ZF + .9, 'metal_dark', top='trim_orange')
    def c_ore():
        slab(rim='trim_orange')
        b.ring(hexagon(8.6), hexagon(7.8), ZF, ZF + .9, 'metal_dark', top='metal_mid')
        b.prism(hexagon(7.8), ZF, ZF + .1, 'metal_black')
        heap(b, -1.0, .8, ZF + .1, 4.6, 3.8, .8, 5); heap(b, 3.8, -2.6, ZF + .1, 2.2, 2.0, .55, 9)
        for x, y in ((-7.0, -4.2), (7.0, 3.6)): b.box(x, y, ZF + .9, .8, .8, .4, 'metal_dark')
        beam(b, -7.4, -4.44, 7.4, 3.84, ZF + 1.6, .9, .3, 'furn_yellow', top='hazard')
        b.box(1.5, .1, ZF + 1.05, 1.5, 1.5, .25, 'metal_dark', top='furn_yellow')
    def c_solar():
        b.ring(hexagon(R - .5), hexagon(R - 1.2), ZF - .6, ZF + .05, 'station_grey', top='metal_mid')
        for k in range(6):
            c, s = math.cos(k * math.pi / 3), math.sin(k * math.pi / 3)
            beam(b, c * 1.2, s * 1.2, c * (R - 1.2), s * (R - 1.2), ZF, .5, .5, 'station_grey')
            with b.at((0, 0, 0), rz=(k + .5) * math.pi / 3):
                for a0, a1 in ((1.5, 5.0), (5.5, 9.0)): b.prism(trap(6, a0, a1, .5), ZF + .08, ZF + .26, 'metal_dark', top='solar')
        b.prism(hexagon(1.4), ZF - .6, ZF + .4, 'metal_dark', top='metal_mid')
    def c_garden():
        slab()
        b.ring(hexagon(9.4), hexagon(9.0), ZF, ZF + .3, 'metal_mid')
        b.prism(hexagon(9.0), ZF, ZF + 1.3, 'window_glass', top='lab_leaf', inset=3.0)
        for y in (-2.6, 0, 2.6): stripe(b, -4.6 + abs(y) * .5, y, 4.6 - abs(y) * .5, y, ZF + 1.3, .22, 'metal_dark')
    def c_berth():
        slab(top='runway')
        hexmark(b, 0, 0, ZF, 5.4)
        for p in hexagon(8.4): lamp(b, *p, ZF, 'lamp_b', .3)
        b.box(0, -8.2, ZF, 3.4, 1.4, .8, 'station_white', top='trim_orange')
        b.anchor('berth', (0, 0, ZF))
    def c_frame():
        frame()
        b.box(0, 0, ZF - .05, 3.2, 3.2, .45, 'metal_mid', top='station_white')
        for k in (0, 2, 4): lamp(b, math.cos(k * math.pi / 3) * (R - .9), math.sin(k * math.pi / 3) * (R - .9), ZF + .05, 'lamp_r', .4)
    def c_yard():
        slab()
        b.box(-1.5, 3.0, ZF, 10, 5.4, 1.4, 'station_white', top='station_grey', bevel=.2)
        b.vents(-1.5, 3.0, ZF + 1.4, 6, 3, 5)
        for i, (x, y) in enumerate(((-4.4, -2.6), (-1.6, -2.6), (1.2, -2.6), (-3, -5.2), (-.2, -5.2), (2.6, -5.2))):
            b.box(x, y, ZF, 2.4, 1.9, (.8, 1.3)[i % 2], ('mod_cargo', 'metal_mid', 'trim_orange', 'hull_mid')[i % 4])
        for y in (-5.0, 5.2): b.box(7.0, y, ZF, .7, .7, 1.25, 'metal_dark')
        beam(b, 7.0, -5.3, 7.0, 5.5, ZF + 1.55, .8, .3, 'furn_yellow', top='hazard')
    def c_radiator():
        b.ring(hexagon(R - .5), hexagon(R - 1.2), ZF - .6, ZF + .05, 'station_grey', top='metal_mid')
        b.box(0, 0, ZF - .5, 1.3, 19.4, .9, 'metal_dark', top='metal_mid')
        for y in range(-8, 9, 2): b.box(0, y, ZF + .05, 2 * hw(y) - .6, 1.35, .1, 'metal_dark', top='hull_dark')
    def c_dish():
        slab(rim='metal_mid')
        dish(b, 0, 0, ZF, 8.2, 1.35)

    cells = {(0, 0): None,
             (1, 0): (c_market, 0), (0, 1): (lambda: c_homes(True), 0), (-1, 1): (lambda: c_homes(True), 2), (-1, 0): (c_yard, 3),
             (0, -1): (lambda: c_tanks('hull_light'), 0), (1, -1): (c_berth, 0),
             (2, 0): (c_solar, 0), (2, -1): (c_solar, 0), (2, -2): (c_berth, 1), (1, -2): (c_ore, 0), (0, -2): (c_frame, 0),
             (-1, -1): (lambda: c_tanks('hull_mid'), 1), (-2, 0): (c_frame, 0), (-2, 1): (c_radiator, 2), (-2, 2): (c_solar, 0),
             (-1, 2): (c_dish, 0), (0, 2): (lambda: c_homes(False), 1), (1, 1): (c_garden, 0)}
    for (q, r), f in cells.items():
        x, y = pos(q, r)
        if f:
            with b.at((x, y, 0), rz=f[1] * math.pi / 3): f[0]()
        for dq, dr in ((1, 0), (0, 1), (-1, 1)):                                                     # the coupling to each neighbour
            if (q + dq, r + dr) in cells:
                x1, y1 = pos(q + dq, r + dr)
                with b.allow_clip():
                    with b.at(((x + x1) / 2, (y + y1) / 2, 0), rz=math.atan2(y1 - y, x1 - x)): b.box(0, 0, ZF - .9, 2.8, 3.4, .7, 'metal_dark', top='metal_mid')
    b.prism(hexagon(R), ZF - 1.1, ZF, 'station_grey', inset=.5)
    dock(b, hexagon(R - .4), z=T - .4, lamps=2.6)

draw('station_p1', 'station', hive)

# ================================================================ 2. CROWN (18-gon, 12-gon, hexagon)
# Job: this is the capital's front door: everything Earth sends up passes through it and it is the last thing a pilot sees of home.
#   So it is built to be looked at, as a stepped hill: the higher a terrace, the more it is for people; the lower, the more for cargo.
# Look: three terraces, each a step down and out. Top: the hexagon landing deck. Middle: a 12-gon town, a ring of lots between a
#   promenade and a rim walk: the Exchange hall, homes in three rows, two gardens under glass, a works, the tower. Bottom: an 18-gon
#   working ring: three berths, tanks, cargo, ore bins, solar fields and radiators. Three wide ramps run from the deck straight down
#   to the rim, 120 degrees apart. Every terrace has a pale edge line and a seam at each corner, so the three polygons read at once.
# Never: anything taller than the terrace above it, a lot that crosses a ramp, a round part bigger than a tank.
def crown(b):
    Z0, Z1, Z2 = T - .4, T - 2.0, T - 3.7
    P12 = math.radians(15)
    b.prism(ngon(18, 56), Z2 - 2.4, Z2, 'station_grey', top='station_dark', inset=1.4)
    b.prism(ngon(12, 35, P12), Z2, Z1, 'station_dark', top='station_grey', inset=1.0)
    b.prism(hexagon(15.6), Z1, Z0 - .5, 'station_grey', top='station_white', inset=1.1)
    dock(b, hexagon(13), z=Z0, lamps=2.6)
    ringmark(b, ngon(18, 54.5), ngon(18, 54.05), Z2, 'metal_light')
    ringmark(b, ngon(12, 33.9, P12), ngon(12, 33.45, P12), Z1, 'metal_light')
    for k in range(18):
        c, s = math.cos(k * TAU / 18), math.sin(k * TAU / 18)
        stripe(b, 36.2 * c, 36.2 * s, 54 * c, 54 * s, Z2, .14, 'station_grey'); lamp(b, 53.2 * c, 53.2 * s, Z2, 'lamp_y', .34)
    for k in range(12):
        c, s = math.cos(P12 + k * TAU / 12), math.sin(P12 + k * TAU / 12)
        stripe(b, 16.6 * c, 16.6 * s, 33.4 * c, 33.4 * s, Z1, .16, 'station_dark'); lamp(b, 32.6 * c, 32.6 * s, Z1, 'window', .3)

    def homes(n, a0, a1, z, seed):
        rnd = random.Random(seed); t = math.tan(math.pi / n); d = (a1 - a0 - 2.0) / 3
        for i in range(3):
            r0 = a0 + i * (d + 1.0); h = rnd.choice((.9, 1.2, 1.5))
            b.prism(trap(n, r0, r0 + d, 1.1), z, z + h, 'station_white', top='hull_light', bevel=.12)
            rm = r0 + d / 2; w = rm * t - 1.9
            dashes(b, rm, -w, rm, w, z + h, max(3, int(w * 1.3)), .3)
    def hall(n, a0, a1, z):
        b.prism(trap(n, a0, a1, 1.0), z, z + 1.5, 'station_white', top='station_grey', bevel=.2)
        b.prism(trap(n, a0 + 5.6, a1 - 5.6, 4.4), z + 1.5, z + 1.7, 'metal_dark', top='window')
        b.prism(trap(n, a0 - .9, a0, 1.0), z, z + .6, 'trim_orange')
        b.prism(trap(n, a1, a1 + .5, 1.0), z, z + .6, 'trim_orange')
    def garden(n, a0, a1, z):
        b.prism(trap(n, a0, a1, 1.0), z, z + 1.1, 'window_glass', top='lab_leaf', inset=1.5)
        t = math.tan(math.pi / n)
        for i in range(1, 4):
            r = a0 + (a1 - a0) * i / 4; w = r * t - 2.7
            stripe(b, r, -w, r, w, z + 1.1, .2, 'metal_dark')
    def works(n, a0, a1, z, seed):
        t = math.tan(math.pi / n)
        b.prism(trap(n, a0, a0 + 6.2, 1.0), z, z + 1.4, 'hull_mid', top='station_grey', bevel=.15)
        b.vents(a0 + 3.1, 0, z + 1.4, 3.4, 2 * (a0 * t) - 4.5, 5)
        boxes(n, a0 + 7.4, a1, z, seed)
    def boxes(n, a0, a1, z, seed):
        rnd = random.Random(seed); t = math.tan(math.pi / n); x = a0 + 1.2
        while x + 1.2 <= a1:
            w = x * t - 2.0; m = int(2 * w / 2.1)
            for j in range(m):
                if rnd.random() < .22: continue
                b.box(x, -w + (j + .5) * 2 * w / m, z, 2.4, 2 * w / m - .25, rnd.choice((.6, .6, 1.1)), rnd.choice(('mod_cargo', 'metal_mid', 'trim_orange', 'hull_mid', 'metal_mid')))
            x += 2.9
    def tower(n, a0, a1, z):
        b.prism(hexagon(3.0, a0 + 3.4, 0), z, z + 1.2, 'station_grey', top='station_white', inset=.2)
        b.prism(hexagon(3.0, a0 + 3.4, 0), z + 1.2, z + 1.6, 'glass_dark', top='station_white', inset=.3)
        lamp(b, a0 + 3.4, 0, z + 1.6, 'lamp_r', .5)
        b.prism(trap(n, a0 + 7.6, a1, 1.0), z, z + 1.0, 'station_white', top='station_grey', bevel=.12)
        dish(b, a0 + 10.4, 0, z + 1.0, 1.9, .6)
    def berth(n, a0, a1, z):
        c = (a0 + a1) / 2
        b.prism(trap(n, a0, a1, 1.2), z, z + .3, 'station_grey', top='runway')
        hexmark(b, c, 0, z + .3, 4.0)
        for dx in (-5.2, 5.2):
            for dy in (-4.6, 4.6): lamp(b, c + dx, dy, z + .3, 'lamp_b', .3)
        b.anchor('berth', (c, 0, z + .3))
    def tanks(n, a0, a1, z):
        roundtank(b, a0 + 3.2, 0, z, 2.9, 1.5); roundtank(b, a0 + 10, -3.6, z, 2.9, 1.5, 'hull_mid'); roundtank(b, a0 + 10, 3.6, z, 2.9, 1.5)
        b.pipe([(a0 + 6.1, 0, z + .3), (a0 + 10, 0, z + .3)], .3, 'trim_orange')
    def radiator(n, a0, a1, z):
        t = math.tan(math.pi / n)
        b.box((a0 + a1) / 2, 0, z, a1 - a0, 1.1, .5, 'metal_dark', top='trim_orange')
        x = a0 + 1.0
        while x < a1: b.box(x, 0, z + .5, 1.5, 2 * (x * t - 1.4), .1, 'metal_dark', top='hull_dark'); x += 2.2
    def solar(n, a0, a1, z):
        c = (a0 + a1) / 2; t = math.tan(math.pi / n)
        for r0, r1 in ((a0, c - .3), (c + .3, a1)):
            b.prism(trap(n, r0, r1, 1.3), z + .15, z + .32, 'metal_dark', top='solar')
            for f in (-.34, .34): stripe(b, r0, f * (r0 * t - 1.3), r1, f * (r1 * t - 1.3), z + .32, .12, 'metal_dark')
    def ore(n, a0, a1, z):
        c = (a0 + a1) / 2
        b.ring(trap(n, a0, a1, 1.2), trap(n, a0 + .7, a1 - .7, 2.0), z, z + .9, 'metal_dark', top='trim_orange')
        b.prism(trap(n, a0 + .7, a1 - .7, 2.0), z, z + .1, 'metal_black')
        heap(b, c - 1.5, .8, z + .1, 4.0, 3.6, .8, 3); heap(b, c + 3.4, -2, z + .1, 2.0, 2.4, .55, 8)

    M = (12, 17.6, 30.4, Z1)
    mid = {0: lambda: hall(*M), 1: lambda: homes(*M, 1), 3: lambda: garden(*M), 4: lambda: homes(*M, 4), 5: lambda: tower(*M), 7: lambda: homes(*M, 7),
           8: lambda: works(*M, 8), 9: lambda: garden(*M), 11: lambda: homes(*M, 11)}
    for k, f in mid.items():
        with side(b, 12, k, P12): f()
    A0, A1 = 38.2, 51.6
    low = {0: tanks, 1: berth, 2: lambda *a: boxes(*a, 2), 3: solar, 5: radiator, 6: ore, 7: berth, 8: solar, 9: tanks, 11: lambda *a: boxes(*a, 11),
           12: radiator, 13: berth, 14: lambda *a: boxes(*a, 14), 15: solar, 17: solar}
    for k, f in low.items():
        with side(b, 18, k): f(18, A0, A1, Z2)
    for a in (90, 210, 330):                                                                       # the three ramps, deck to rim
        with b.at((0, 0, 0), rz=math.radians(a)):
            with b.at((14.2, 0, (Z0 + Z1) / 2), ry=math.atan2(Z0 - Z1, 5.8)): b.box(0, 0, -.12, 6.1, 6, .24, 'metal_mid', top='station_white')
            with b.at((35.3, 0, (Z1 + Z2) / 2), ry=math.atan2(Z1 - Z2, 6.0)): b.box(0, 0, -.12, 6.3, 7, .24, 'metal_mid', top='station_white')
            for y in (-2.7, 2.7):
                stripe(b, 17.2, y, 32.2, y, Z1, .3, 'station_white'); stripe(b, 38.4, y * 1.25, 53.2, y * 1.25, Z2, .3, 'station_white')
            dashes(b, 17.6, 0, 32, 0, Z1, 6, .5, 'window', .3); dashes(b, 38.8, 0, 52.8, 0, Z2, 6, .5, 'window', .3)
            lamp(b, 53.4, 0, Z2, 'lamp_g', .6)

draw('station_p2', 'station', crown)

# ================================================================ 3. SUNFLOWER (12-gon)
# Job: Earth is hungry for power, and the station pays for itself by catching sunlight and sending it down. So the station is nearly
#   all collector, and the people are a small ring in its middle: a power plant with a harbour, not a harbour with panels.
# Look: a 12-gon disc of dark blue solar fields, three rows deep, hung between twelve thin trusses and a rim truss. A few fields are
#   dead (grey), two are patched with plain plate, two are missing and the frame is bare. The hub is the hexagon deck inside a pale
#   ring of homes. One sector has no panels: a pier with two berths and tanks. In another the outer rows give way to the sender,
#   a big pale dish with an amber eye that points at Earth. A yellow repair cart sits on one truss.
# Never: a solid floor under the panels, panels outside the rim, a second dish.
def sunflower(b):
    ZP = T - .7; P = math.radians(-15); t = math.tan(math.pi / 12)
    dock(b, hexagon(12.6), z=T - .4, lamps=2.6)
    b.prism(ngon(12, 15.0, P), T - 3.2, T - 1.7, 'station_dark')
    b.ring(ngon(12, 20, P), ngon(12, 14.8, P), T - 2.9, T - .9, 'station_white', top='station_grey')
    for k in range(12):
        with side(b, 12, k, P):
            dashes(b, 17.0, -3.5, 17.0, 3.5, T - .9, 6, .4)
            if k % 3 == 1: b.box(17, 0, T - .9, 4.2, 1.0, .12, 'trim_orange')
    V = ngon(12, 57, P)
    for k in range(12):
        a = P + k * TAU / 12; c, s = math.cos(a), math.sin(a)
        lattice(b, 20 * c, 20 * s, 56 * c, 56 * s, ZP - .05, 1.5)
        lattice(b, *V[k], *V[(k + 1) % 12], ZP - .05, 1.5)
        b.prism(hexagon(1.5, *V[k], a), ZP - .7, ZP + .1, 'station_grey', top='metal_mid')
        lamp(b, *V[k], ZP + .1, 'lamp_r' if k % 2 else 'lamp_y', .4)
    rows = ((22.5, 32.0), (33.2, 42.7), (43.9, 53.4))
    dead, patched, missing = {(4, 2), (6, 0), (11, 1), (2, 2)}, {(3, 1), (7, 2)}, {(5, 2), (0, 0), (9, 0), (9, 1), (9, 2), (1, 1), (1, 2)}
    for k in range(12):
        with side(b, 12, k, P):
            for i, (a0, a1) in enumerate(rows):
                if (k, i) in missing: continue
                top = 'hull_dark' if (k, i) in dead else 'metal_mid' if (k, i) in patched else 'solar'
                b.prism(trap(12, a0, a1, 1.25), ZP - .22, ZP, 'metal_dark', top=top)
                for f in ((0,), (-.34, .34), (-.5, 0, .5))[i]: stripe(b, a0, f * (a0 * t - 1.25), a1, f * (a1 * t - 1.25), ZP, .13, 'metal_dark')
                am = (a0 + a1) / 2; stripe(b, am, -(am * t - 1.25), am, am * t - 1.25, ZP, .13, 'metal_dark')
    with side(b, 12, 9, P):                                                                        # the pier
        b.box(36.5, 0, ZP - 1.3, 31, 4.2, 1.0, 'station_grey', top='station_dark')
        pad(b, 29, 0, ZP - .15); pad(b, 46, 0, ZP - .15)
        for y in (-3.4, 3.4): roundtank(b, 37.5, y, ZP - 1.2, 2.0, 1.4)
        lamp(b, 52.4, 0, ZP - .3, 'lamp_g', .6)
    with side(b, 12, 1, P):                                                                        # the sender
        lattice(b, 32.4, 0, 54.2, 0, ZP - .3, 2.0)
        dish(b, 43.2, 0, ZP - 2.3, 9.6, 2.2, 'light_orange')
    a = P + 4 * TAU / 12
    with b.at((0, 0, 0), rz=a): b.box(38, 0, ZP - .05, 2.6, 2.1, .4, 'furn_yellow', top='hazard')

draw('station_p3', 'station', sunflower)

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

# ================================================================ 5. ATOLL (18-gon ring)
# Job: the rocks the player digs are all round this station, and a place full of people needs a wall against them. So the station is
#   a breakwater: plate turned to the outside, life turned to the inside, and the landing deck in the calm middle.
# Look: an 18-gon ring. Its outer half is thick armour in big plates with dark seams, some replaced in a lighter steel, some still
#   in primer, and one small rock stuck in it where the wall did its job. Its inner half is the town, looking in: homes, the Exchange
#   with an awning over the lagoon, gardens, works, tanks. Two gates break the ring (west, the wide one, and north-east), a green
#   and a red lamp on their posts. The hexagon deck floats in the middle on three covered bridges; four small berths hang off the
#   inner edge. The lagoon between is empty and dark.
# Never: anything on the outside of the armour, windows in it, a third gate, a filled lagoon.
def atoll(b):
    P = math.radians(-10); t = math.tan(math.pi / 18); Z = T - 1.5; ZA = T - .25
    kinds = {0: 'homes', 1: 'berth', 2: 'works', 4: 'homes', 5: 'hall', 6: 'garden', 7: 'berth', 8: 'tanks', 10: 'homes', 11: 'homes', 12: 'garden',
             13: 'berth', 14: 'works', 15: 'berth', 16: 'homes', 17: 'homes'}
    swapped = {(0, 1): 'hull_mid', (2, 0): 'mod_laser', (6, 0): 'hull_mid', (6, 1): 'hull_mid', (6, 2): 'mod_laser', (11, 2): 'hull_mid', (13, 1): 'mod_laser', (16, 0): 'hull_mid', (14, 1): 'hull_mid'}
    rnd = random.Random(5)
    def yy(r, f): return f * (r * t - .8)
    for k, kind in kinds.items():
        with side(b, 18, k, P):
            b.prism(trap(18, 49.4, 56, .28), T - 3.6, ZA, 'metal_dark', top='station_grey', inset=.5)   # the armour
            for j in range(3):
                f0, f1 = -1 + 2 * j / 3, -1 + 2 * (j + 1) / 3
                if (k, j) in swapped:
                    b.decal([(50.05, yy(50.05, f0) + .1, ZA + .01), (55.35, yy(55.35, f0) + .1, ZA + .01), (55.35, yy(55.35, f1) - .1, ZA + .01), (50.05, yy(50.05, f1) - .1, ZA + .01)], swapped[(k, j)], (0, 0, 1))
                if j: stripe(b, 49.95, yy(49.95, f0), 55.45, yy(55.45, f0), ZA + .004, .16, 'metal_black')
            stripe(b, 53.0, -(53.0 * t - .8), 53.0, 53.0 * t - .8, ZA + .004, .16, 'metal_black')
            lamp(b, 55.0, 55.0 * t - 1.0, ZA, 'lamp_r', .3)
            b.prism(trap(18, 41, 49.1, .3), T - 3.3, Z, 'station_grey', top='station_dark')        # the town's floor
            if kind == 'homes':
                for (r0, r1), h in (((41.7, 44.7), rnd.choice((.8, 1.1))), ((45.5, 48.5), rnd.choice((1.0, 1.3)))):
                    b.prism(trap(18, r0, r1, 1.0), Z, Z + h, 'station_white', top='hull_light', bevel=.12)
                    w = (r0 + 1.5) * t - 1.8; dashes(b, r0 + .9, -w, r0 + .9, w, Z + h, 6, .3)
            elif kind == 'hall':
                b.prism(trap(18, 42.2, 48.5, 1.0), Z, Z + 1.3, 'station_white', top='station_grey', bevel=.2)
                b.prism(trap(18, 44.9, 45.8, 3.4), Z + 1.3, Z + 1.42, 'metal_dark', top='window')
                b.prism(trap(18, 39.4, 42.2, 1.6), Z - .1, Z + .2, 'trim_orange')
                for f in (-.5, 0, .5): stripe(b, 39.5, f * 5.2, 42.1, f * 5.6, Z + .2, .5, 'station_white')
            elif kind == 'garden':
                b.prism(trap(18, 41.8, 48.4, 1.0), Z, Z + 1.1, 'window_glass', top='lab_leaf', inset=1.3)
                for r in (43.9, 45.1, 46.3): stripe(b, r, -(r * t - 2.5), r, r * t - 2.5, Z + 1.1, .2, 'metal_dark')
            elif kind == 'works':
                b.prism(trap(18, 45.0, 48.5, 1.0), Z, Z + 1.3, 'hull_mid', top='station_grey', bevel=.15); b.vents(46.8, 0, Z + 1.3, 2, 7, 5)
                for i in range(5): b.box(42.9, -5 + i * 2.5, Z, 2.3, 2.0, rnd.choice((.6, 1.0)), rnd.choice(('mod_cargo', 'metal_mid', 'trim_orange', 'hull_mid')))
            elif kind == 'tanks':
                for yv in (-3.4, 3.4): roundtank(b, 45, yv, Z, 2.8, 1.3)
            elif kind == 'berth':
                b.prism(trap(18, 45.4, 48.5, 1.0), Z, Z + .9, 'station_white', top='station_grey', bevel=.12)
                b.box(43.2, 0, Z, 2.4, 6, .5, 'metal_dark', top='trim_orange')
                b.box(39.4, 0, Z - .9, 4.0, 2.6, .6, 'station_grey', top='station_dark')
                pad(b, 33.4, 0, Z - .3)
    for k, wide in ((9, True), (3, False)):                                                         # the gates' posts and lamps
        for sgn, m in ((-1, 'lamp_g'), (1, 'lamp_r')):
            a = P + TAU * (k + .5 + sgn * .5) / 18; c, s = math.cos(a), math.sin(a)
            for r in ((51.2, 46.2, 56.0) if wide else (53.4,)):
                b.prism(hexagon(1.5 if wide else 1.2, r * c, r * s, a), T - 3.6, T - .1, 'station_white', top='metal_dark', inset=.2)
                lamp(b, r * c, r * s, T - .1, m, .9 if wide else .7)
    PH = math.radians(100)
    b.prism(hexagon(13.8, 0, 0, PH), T - 2.9, T - 1.5, 'station_grey')
    dock(b, hexagon(13, 0, 0, PH), z=T - .4, lamps=2.6)
    for a in (100, 220, 340):                                                                      # the bridges
        with b.at((0, 0, 0), rz=math.radians(a)):
            tube(b, (12.6, 0, T - 1.75), (41.3, 0, T - 1.75), .9, 'hull_mid', every=4.8)
            for sy in (-1.5, 1.5): b.box(27, sy, T - 2.6, 28.6, .3, .5, 'station_grey')
            for x in range(15, 41, 5): b.box(x, 0, T - 2.5, .3, 3.2, .3, 'station_dark')
            dashes(b, 14, 0, 40, 0, T - .85, 12, .26)
    with b.at((0, 0, 0), rz=math.radians(40)):                                                     # the tower, on its own pod off the deck
        b.box(13.4, 0, T - 2.4, 5, 1.6, .6, 'station_grey')
        b.prism(hexagon(2.8, 17.2, 0), T - 2.8, T - .9, 'station_grey', top='station_white', inset=.2)
        b.prism(hexagon(2.8, 17.2, 0), T - .9, T - .45, 'glass_dark', top='station_white', inset=.3)
        lamp(b, 17.2, 0, T - .45, 'lamp_r', .5)
    with side(b, 18, 14, P):                                                                       # the rock the wall caught
        with b.allow_clip():
            b.ico(1, 1, lambda c, n, i: ('rock_dark', 'rock', 'rock')[i % 3], jitter=.25, scale=(3.6, 3.0, .8), seed=4, center=(55.0, -2.6, T - 1.3))
        for dx, dy, w in ((-4.2, .3, 1.6), (-3.3, -2.6, 1.2), (-3.6, 2.8, 1.0)):
            x0, y0 = 55.3 + dx, -2.6 + dy
            b.decal([(x0 - w / 2, y0 - .3, ZA + .02), (x0 + w / 2, y0 - .2, ZA + .02), (x0 + w / 2, y0 + .3, ZA + .02), (x0 - w / 2, y0 + .2, ZA + .02)], 'metal_black', (0, 0, 1))

draw('station_p5', 'station', atoll)
