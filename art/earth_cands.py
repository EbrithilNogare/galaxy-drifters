# Earth Station candidate (2026-12-20): the Hoop, the look the user picked out of three rounds of five ("best, but empty": now fuller), in the Night colours the user chose (hull as dark as the truss, the lit windows carry it).
# Not in catalog.FAMILIES and not exported: next: its spec (art/specs/station_<id>.md), then it moves into stations.py and this file is deleted.
# Pictures: Blender -b --factory-startup -P <a wrapper that adds 'earth_cands' to catalog.FAMILIES and runs render_views.py> -- station_q1
# Shared rules (docs/design/11-models.md -> Human stations): 1 unit = 1 cell, nothing above TOP, the landing deck's middle is the origin (anchor `dock`).
import math, random
from kit import offset_poly
from shipkit import hexagon
from catalog import draw
from stations import dock, TOP

T = TOP
LIT = random.Random(7)                                        # which windows are dark, which roof plates were replaced: the same every build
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

def lattice(b, x0, y0, x1, y1, z, w=1.4, m='metal_dark', d='metal_black'):
    """An open truss: two rails, ties and diagonals, so the dark shows through."""
    L = math.hypot(x1 - x0, y1 - y0); n = max(2, int(L / (w * 1.3)))
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z), rz=math.atan2(y1 - y0, x1 - x0)):
        for s in (-1, 1): b.box(0, s * w / 2, -.26, L, .24, .26, m)
        for k in range(n + 1): b.box((-L / 2 + L * k / n) * .998, 0, -.2, .16, w - .26, .12, d)
        for k in range(n):
            xa = -L / 2 + L * (k + .5) / n; s = 1 if k % 2 else -1
            with b.at((xa, 0, -.17), rz=s * math.atan2(w - .3, L / n)): b.box(0, 0, 0, math.hypot(L / n, w - .3) - .3, .12, .08, d)

def tube(b, p0, p1, r, m='station_hull', band='metal_black', every=5.0, segs=8):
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

def dashes(b, x0, y0, x1, y1, z, n, wid=.3, m='station_window', fill=.55, dark=0.0):
    """A row of flat marks: windows in a roof, lane marks."""
    L = math.hypot(x1 - x0, y1 - y0); s = L / n
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z + .012), rz=math.atan2(y1 - y0, x1 - x0)):
        for k in range(n):
            c = -L / 2 + (k + .5) * s; h = s * fill / 2
            b.decal([(c - h, -wid / 2, 0), (c + h, -wid / 2, 0), (c + h, wid / 2, 0), (c - h, wid / 2, 0)], 'window_glass' if LIT.random() < dark else m, (0, 0, 1))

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

def roundtank(b, x, y, z, r, h, m='station_hull'):
    b.lathe((x, y, z), (x, y, z + h), [(0, r), (.45, r), (.45, r * 1.06), (.6, r * 1.06), (.6, r), (.85, r), (1, r * .72)], 12, [m, 'metal_black', 'metal_black', 'metal_black', m, m], cap1=m)
    b.box(x, y, z + h, r * .3, r * .3, .08, 'metal_black')

def pad(b, x, y, z, r=5.6):
    """A berth for a visiting ship: a small hexagon to land on."""
    b.prism(hexagon(r, x, y), z - .7, z, 'station_dark', top='runway')
    hexmark(b, x, y, z, r * .62)
    for p in hexagon(r - .9, x, y): lamp(b, *p, z, 'lamp_b', .28)
    b.anchor('berth', (x, y, z))

def dish(b, x, y, z, r, h, eye='station_dark'):
    """A dish seen from above: a pale bowl, two rings, the feed on three legs."""
    b.lathe((x, y, z), (x, y, z + h), [(0, r * .18), (.45, r * .3), (1, r)], 18, ['metal_black', 'station_dark'], cap1='station_hull')
    for rr in (.68, .36): ringmark(b, ngon(18, r * rr, 0, x, y), ngon(18, r * rr - .16, 0, x, y), z + h, 'station_dark')
    b.prism(hexagon(r * .13, x, y), z + h, z + h + .25, 'metal_black', top=eye)
    for k in range(3):
        c, s = math.cos(.5 + k * TAU / 3), math.sin(.5 + k * TAU / 3)
        beam(b, x + c * r * .12, y + s * r * .12, x + c * r * .93, y + s * r * .93, z + h + .2, .2, .1, 'metal_black')

# ---------------------------------------------------------------- round 3 helpers (truss stations)
ZW = T - .9                                                     # the top of every truss

def node(b, x, y, r=2.2, m='lamp_y', rot=0.0, s=.45):
    b.prism(hexagon(r, x, y, rot), ZW - .9, ZW + .15, 'station_dark', top='metal_dark', bevel=.15); lamp(b, x, y, ZW + .15, m, s)

def plates(b, q, rows, cols, skip=(), top='metal_black', z=ZW - .12, th=.25):
    """Floor plates laid in a four-sided bay (corners as trap() gives them), some not yet."""
    def L(p, r, u): return (p[0] + (r[0] - p[0]) * u, p[1] + (r[1] - p[1]) * u)
    def P(u, v): return L(L(q[0], q[1], u), L(q[3], q[2], u), v)
    for i in range(rows):
        for j in range(cols):
            if (i, j) in skip: continue
            u0, u1, v0, v1 = i / rows, (i + 1) / rows, j / cols, (j + 1) / cols
            b.prism(offset_poly([P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1)], .14), z - th, z, 'station_dark', top=top)

def cans(b, x, L, m='station_hull'):
    """A can of homes across the frame at x, half as long as L."""
    tube(b, (x, -L, ZW), (x, L, ZW), .85, m, every=4.4); dashes(b, x, -L + .7, x, L - .7, ZW + .85, max(2, int(L * 1.2)), .26)

def slip(b, L, W, stage):
    """A hull being built, nose to +x, between two rails under a yellow gantry. stage 0: keel and ribs; 1: plated."""
    for sy in (-1, 1): beam(b, -L / 2 - 1, sy * (W / 2 + 1.5), L / 2 + 1, sy * (W / 2 + 1.5), ZW + .1, .5, .5, 'metal_black', top='station_dark')
    if stage:
        b.prism([(-L / 2, -W * .34), (L / 2 - W * .9, -W / 2), (L / 2, -W * .13), (L / 2, W * .13), (L / 2 - W * .9, W / 2), (-L / 2, W * .34)], ZW - .7, ZW + .45, 'hull_dark', bevel=.2)
        b.prism([(-L / 2 + .4, -W * .3), (-L * .05, -W * .4), (-L * .05, W * .4), (-L / 2 + .4, W * .3)], ZW + .45, ZW + .55, 'station_dark')
        b.box(L * .22, 0, ZW + .45, 1.6, W * .34, .12, 'window_glass')
    else:
        b.box(0, 0, ZW - .6, L, .7, .8, 'hull_dark')
        for i in range(8):
            u = -L / 2 + .6 + i * (L - 1.6) / 7; w = W * (.72 + .28 * min(1, (L / 2 - u) / (W * .9))) * (1 if u < L / 2 - W * .9 else .55)
            b.box(u, 0, ZW - .5, .35, w, .75, 'hull_dark')
    g = L * (.12 if stage else -.2)
    beam(b, g, -W / 2 - 1.7, g, W / 2 + 1.7, ZW + .85, 1.0, .3, 'furn_yellow', top='hazard')
    for sy in (-1, 1): b.box(g, sy * (W / 2 + 1.5), ZW + .1, .8, .8, .45, 'metal_black')

def fins(b, x0, x1, hw):
    """Radiator: a hot spine along x, dark sheets across it; hw(x) = half a sheet's length there."""
    b.box((x0 + x1) / 2, 0, ZW - .5, x1 - x0, 1.1, .6, 'metal_black', top='station_dark')
    x = x0 + .9
    while x < x1: b.box(x, 0, ZW + .1, 1.5, 2 * hw(x), .1, 'metal_black', top='hull_dark'); x += 2.2

def stock(b, x, y, seed, n=4):
    rnd = random.Random(seed)
    for i in range(n): b.box(x + rnd.uniform(-.3, .3), y + i * 2.3, ZW, 2.0, 1.7, rnd.choice((.3, .5, .7)), rnd.choice(('station_dark', 'station_dark', 'station_dark')), top='station_dark')

def crates(b, pts, seed, z=ZW - .12):
    rnd = random.Random(seed)
    for x, y in pts: b.box(x, y, z, 2.4, 1.9, rnd.choice((.5, .9)), rnd.choice(('mod_cargo', 'station_dark', 'station_dark', 'station_dark')))

def hall(b, x, sx, sy):
    """The Exchange: a pale hall with a thin skylight and an awning on its inner side."""
    b.box(x, 0, ZW - .12, sx, sy, .97, 'station_dark', top='station_dark', bevel=.2)
    b.box(x, 0, ZW + .85, .8, sy * .6, .05, 'metal_black', top='station_window'); b.box(x - sx / 2 - .4, 0, ZW - .12, .8, sy, .5, 'station_dark')

def tower(b, x, y):
    b.prism(hexagon(2.5, x, y), ZW - .12, ZW + .5, 'station_dark', top='station_dark', inset=.2)
    b.prism(hexagon(2.5, x, y), ZW + .5, ZW + .85, 'glass_dark', top='station_dark', inset=.3); lamp(b, x, y, ZW + .85, 'lamp_r', .45)

def cart(b, p0, p1, f):
    """A yellow work cart on a truss, f of the way along it."""
    with b.at((p0[0] + (p1[0] - p0[0]) * f, p0[1] + (p1[1] - p0[1]) * f, 0), rz=math.atan2(p1[1] - p0[1], p1[0] - p0[0])): b.box(0, 0, ZW, 2.8, 2.4, .4, 'furn_yellow', top='hazard')

def deck(b, ph=0.0):
    b.prism(hexagon(13.4, 0, 0, ph), T - 2.8, T - 1.5, 'station_dark'); dock(b, hexagon(12.4, 0, 0, ph), z=T - .4, lamps=2.6)

# ---------------------------------------------------------------- parts for people
ZT = T - 1.3                                                    # the middle of every tunnel

def tunnel(b, x0, y0, x1, y1, cut=1.7, m='hull_dark'):
    """A pressurised tunnel people walk through, a window every cell and a half; cut short at both ends for a joint."""
    L = math.hypot(x1 - x0, y1 - y0); ux, uy = (x1 - x0) / L, (y1 - y0) / L
    a, c = (x0 + ux * cut, y0 + uy * cut), (x1 - ux * cut, y1 - uy * cut)
    tube(b, (*a, ZT), (*c, ZT), 1.15, m, band='metal_black', every=5.2, segs=10)
    dashes(b, a[0] + ux * .6, a[1] + uy * .6, c[0] - ux * .6, c[1] - uy * .6, ZT + 1.15, max(3, int((L - 2 * cut) / 1.6)), .28, dark=.3)

def joint(b, x, y, r=2.0, m='lamp_y'):
    b.prism(ngon(12, r, 0, x, y), ZT - 1.3, ZT + 1.2, 'station_dark', top='station_dark', bevel=.2); lamp(b, x, y, ZT + 1.2, m, .4)

def rooms(b, q, cols, m='station_dark', h=.9):
    """Where people live and work: a pressurised block whose roof shows its plan: a corridor along the middle, a wall between
    rooms, a window per room on both long sides. q: corners as trap() gives them."""
    def L(p, r, u): return (p[0] + (r[0] - p[0]) * u, p[1] + (r[1] - p[1]) * u)
    def P(u, v): return L(L(q[0], q[1], u), L(q[3], q[2], u), v)
    z = ZT + h
    b.prism(q, ZT - 1.1, z, m, top='station_hull', bevel=.15)
    for i in range(2):                                          # a roof plate or two replaced in darker steel
        j = LIT.randrange(cols); u0 = LIT.choice((.2, .58))
        b.decal([(*P(u, v), z + .004) for u, v in ((u0, (j + .1) / cols), (u0 + .2, (j + .1) / cols), (u0 + .2, (j + .9) / cols), (u0, (j + .9) / cols))], 'station_dark', (0, 0, 1))
    stripe(b, *P(.5, .05), *P(.5, .95), z, .55, 'station_dark')
    for j in range(1, cols):
        for u0, u1 in ((.08, .44), (.56, .92)): stripe(b, *P(u0, j / cols), *P(u1, j / cols), z, .13, 'station_dark')
    for u in (.14, .86):
        for j in range(cols): stripe(b, *P(u, (j + .28) / cols), *P(u, (j + .72) / cols), z + .002, .3, 'window_glass' if LIT.random() < .3 else 'station_window')

def port(b, x=46.3):
    """A docking station (in a side frame): a stub off the tunnel and a crossbar with a collar at each end, two clamp arms and a blue lamp
    at each. A ship docks to a collar; it is not a place to park."""
    joint(b, x, 0, 1.7, 'lamp_b')
    tube(b, (x - 1.5, 0, ZT), (x - 5.6, 0, ZT), .9, 'station_dark', band='metal_black', every=9)
    tube(b, (x - 6.5, -4.6, ZT), (x - 6.5, 4.6, ZT), .95, 'station_dark', band='metal_black', every=3.2)
    for sy in (-1, 1):
        b.lathe((x - 6.5, sy * 4.6, ZT), (x - 6.5, sy * 5.5, ZT), [(0, 1.25), (.6, 1.25), (.6, 1.0), (1, 1.0)], 12, ['station_dark', 'metal_black', 'metal_black'], cap1='metal_black')
        for dx in (-1.9, 1.9): b.box(x - 6.5 + dx, sy * 6.4, ZT - .3, .35, 2.2, .35, 'metal_black'); lamp(b, x - 6.5 + dx, sy * 7.3, ZT + .05, 'lamp_b', .3)
        b.anchor('berth', (x - 6.5, sy * 8.6, ZT))

def control(b, x, y):
    """The control room of the whole station: a round room with a band of dark glass all the way round, the biggest roof by the deck."""
    b.prism(ngon(12, 5.6, 0, x, y), ZT - 1.1, ZT + .3, 'station_dark', top='station_dark', inset=.25)
    b.prism(ngon(12, 5.4, 0, x, y), ZT + .3, ZT + .8, 'glass_dark', top='station_hull', inset=.6)
    ringmark(b, ngon(12, 3.2, 0, x, y), ngon(12, 2.9, 0, x, y), ZT + .8, 'station_dark')
    for a in range(0, 360, 90): stripe(b, x + .6 * math.cos(math.radians(a)), y + .6 * math.sin(math.radians(a)), x + 2.9 * math.cos(math.radians(a)), y + 2.9 * math.sin(math.radians(a)), ZT + .8, .14, 'station_dark')
    lamp(b, x, y, ZT + .8, 'lamp_r', .5)

# ================================================================ HOOP (18-gon)
# Job: a harbour needs an edge more than it needs a wall, and people live on that edge. So the station is two rings: the outer one is
#   bare truss, the frame that carries power and is never finished; the inner one is the tunnel everybody walks, and off it hang the
#   rooms they live and work in. Everything a person needs is reached under pressure, without a suit.
# Look: an 18-gon. Outer ring: open truss, a node at every corner, five pairs of solar wings outside it. Inner ring: a pale tunnel
#   with a row of windows and a round joint at every corner. Between the rings, a tie at every corner and a bay per side: nine blocks
#   of rooms (the roof shows the plan: corridor, walls, a window per room), five solar bays, a garden, tanks, a radiator. One bay is
#   cut out of both rings: the gate, green lamp one side, red the other. In the middle the hexagon deck inside a small hexagon of
#   tunnel; between them rooms, the Exchange, a garden and the control room, round, glass all the way round, facing the gate.
#   Three tunnels join the middle to the ring, three light trusses brace it. Four docking stations hang in from the ring: a stub,
#   a crossbar, a collar with clamps at each end. A row of tanks along one tunnel. The harbour between is otherwise empty.
# Colours (Night): walls and truss iron, roofs and tunnels one step lighter, ties and frames black, solar near-black and glossy; the warm windows and the lamps are the brightest things.
# Cheap realism, all free in the game: truss rails and node tops are glossy metal (they mirror the studio sky), solar is a dark mirror, about a third of
#   the windows are unlit dark glass, each roof has a plate or two replaced in darker steel; the baked shade (AO) does the rest.
# Never: a pale wall or roof, orange or any signal colour on a thing the player does not use, a ship or hull, a parking pad besides the deck,
#   a room that no tunnel reaches, a second gate.
def hoop(b):
    LIT.seed(7)
    P = math.radians(-10); GATE = 9; RI = 28.0
    Vo, Vi, Vr = ngon(18, 57, P), ngon(18, 47, P), hexagon(RI, 0, 0, math.radians(40))
    for k in range(18):
        a = P + k * TAU / 18; c, s = math.cos(a), math.sin(a); g = k in (GATE, GATE + 1); m = 'lamp_g' if k == GATE else 'lamp_r'
        if k != GATE:
            lattice(b, *Vo[k], *Vo[(k + 1) % 18], ZW - .01, 1.8); tunnel(b, *Vi[k], *Vi[(k + 1) % 18])
        lattice(b, 48.6 * c, 48.6 * s, 57 * c, 57 * s, ZW, 1.6)
        node(b, 57 * c, 57 * s, 2.0, m if g else 'lamp_r', a, .9 if g else .4); joint(b, 47 * c, 47 * s, 2.0, m if g else 'lamp_y')
        if k in (1, 4, 7, 12, 15):                                                                  # solar wings outside the truss ring
            with b.at((0, 0, 0), rz=a):
                b.box(61, 0, ZW - .4, 6, .9, .4, 'station_dark')
                for y in (-6.4, 6.4): b.box(61.6, y, ZW - .16, 4.4, 10.8, .16, 'metal_black', top='solar_dark'); stripe(b, 59.4, y, 63.8, y, ZW, .13, 'metal_black'); stripe(b, 61.6, y - 5.4, 61.6, y + 5.4, ZW, .13, 'metal_black')
    q = trap(18, 47.95, 54.7, 1.6)
    kinds = {0: 'rooms', 1: 'solar_dark', 2: 'rooms', 3: 'rooms', 4: 'rooms', 5: 'garden', 6: 'rooms', 7: 'solar_dark', 8: 'tanks', 10: 'radiator', 11: 'rooms', 12: 'solar_dark',
             13: 'rooms', 14: 'solar_dark', 15: 'rooms', 16: 'solar_dark', 17: 'rooms'}
    for k, kind in kinds.items():
        with side(b, 18, k, P):
            if kind == 'rooms': rooms(b, q, (4, 5, 3)[k % 3], 'station_dark' if k % 4 else 'station_dark', (.9, .7, .9, .5)[k % 4])
            elif kind == 'garden': b.prism(trap(18, 48.1, 54.4, 2.4), ZT - 1.0, ZT + .8, 'window_glass', top='lab_leaf', inset=1.0)
            elif kind == 'tanks':
                b.box(51.3, 0, ZW - .5, 1.2, 14, .4, 'station_dark')
                for y in (-3.6, 3.6): roundtank(b, 51.3, y, ZW - 1.0, 2.7, 1.8, 'station_hull' if y < 0 else 'station_dark')
            elif kind == 'radiator':
                b.box(51.5, 0, ZW - .5, 1.1, 14, .6, 'metal_black', top='station_dark')
                for y in range(-6, 7, 2): b.box(51.5, y, ZW + .1, 6.0, 1.4, .1, 'metal_black', top='hull_dark')
            elif kind == 'solar_dark': plates(b, trap(18, 48.4, 54.8, 1.5), 1, 3, top='solar_dark', z=ZW, th=.16)
            if k in (1, 7, 13, 16): port(b)
    def fr(a): return b.at((0, 0, 0), rz=math.radians(a))
    def inner(a0=14.6, a1=22.7, g=2.5): return trap(6, a0, a1, g)
    for k in range(6):                                                                             # the middle: a hexagon of tunnel, three tunnels and three trusses out
        a = 40 + 60 * k; c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        tunnel(b, *Vr[k], *Vr[(k + 1) % 6]); joint(b, RI * c, RI * s, 2.2)
        if k % 2:
            tunnel(b, 11.4 * c, 11.4 * s, RI * c, RI * s, 1.5); tunnel(b, RI * c, RI * s, 46.3 * c, 46.3 * s, 1.6); joint(b, 46.3 * c, 46.3 * s, 1.8)
        else:
            lattice(b, 13 * c, 13 * s, 26.2 * c, 26.2 * s, ZW, 1.4); lattice(b, 29.8 * c, 29.8 * s, 45.0 * c, 45.0 * s, ZW, 1.4)
    with fr(70): rooms(b, inner(), 4)
    with fr(130): rooms(b, inner(), 3, 'station_dark', .7)
    with fr(190): control(b, 18.4, 0); b.box(12.8, 0, ZT - .5, 2.2, 1.6, 1.0, 'station_dark'); b.box(23.2, 0, ZT - .5, 1.0, 1.6, 1.0, 'station_dark'); dish(b, 20.4, 7.4, ZT - 1.0, 1.5, 1.0, 'metal_black')
    with fr(250): b.prism(inner(), ZT - 1.1, ZT + .9, 'station_dark', top='station_dark', bevel=.2); b.box(18.6, 0, ZT + .9, .8, 7, .05, 'metal_black', top='station_window'); b.box(14.3, 0, ZT - 1.0, .7, 8, .9, 'station_dark')
    with fr(310): b.prism(inner(15, 22.4, 3.2), ZT - 1.0, ZT + .8, 'window_glass', top='lab_leaf', inset=.9)
    with fr(10): rooms(b, inner(), 4)
    with fr(100):
        b.box(37.4, -3.2, ZW - .5, 13, .8, .4, 'station_dark')
        for i, x in enumerate((32, 37.4, 42.8)): beam(b, x, -1.1, x, -2.6, ZW - .2, .8, .4, 'station_dark'); roundtank(b, x, -4.8, ZW - 1.0, 2.3, 1.8, ('station_hull', 'station_dark')[i % 2])
    cart(b, Vo[15], Vo[16], .5)
    deck(b, math.radians(100))

draw('station_q1', 'station', hoop)
