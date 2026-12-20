# Earth Station candidate (2026-12-20): the Hoop, the look the user picked out of three rounds of five ("best, but empty": now fuller).
# Not in catalog.FAMILIES and not exported: next: its spec (art/specs/station_<id>.md), then it moves into stations.py and this file is deleted.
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

def tube(b, p0, p1, r, m='hull_light', band='metal_dark', every=5.0, segs=8):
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

def dish(b, x, y, z, r, h, eye='metal_mid'):
    """A dish seen from above: a pale bowl, two rings, the feed on three legs."""
    b.lathe((x, y, z), (x, y, z + h), [(0, r * .18), (.45, r * .3), (1, r)], 18, ['metal_dark', 'metal_mid'], cap1='hull_light')
    for rr in (.68, .36): ringmark(b, ngon(18, r * rr, 0, x, y), ngon(18, r * rr - .16, 0, x, y), z + h, 'metal_mid')
    b.prism(hexagon(r * .13, x, y), z + h, z + h + .25, 'metal_dark', top=eye)
    for k in range(3):
        c, s = math.cos(.5 + k * TAU / 3), math.sin(.5 + k * TAU / 3)
        beam(b, x + c * r * .12, y + s * r * .12, x + c * r * .93, y + s * r * .93, z + h + .2, .2, .1, 'metal_dark')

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
    """A hull being built, nose to +x, between two rails under a yellow gantry. stage 0: keel and ribs; 1: plated."""
    for sy in (-1, 1): beam(b, -L / 2 - 1, sy * (W / 2 + 1.5), L / 2 + 1, sy * (W / 2 + 1.5), ZW + .1, .5, .5, 'metal_dark', top='metal_mid')
    if stage:
        b.prism([(-L / 2, -W * .34), (L / 2 - W * .9, -W / 2), (L / 2, -W * .13), (L / 2, W * .13), (L / 2 - W * .9, W / 2), (-L / 2, W * .34)], ZW - .7, ZW + .45, 'hull_dark', bevel=.2)
        b.prism([(-L / 2 + .4, -W * .3), (-L * .05, -W * .4), (-L * .05, W * .4), (-L / 2 + .4, W * .3)], ZW + .45, ZW + .55, 'station_white')
        b.box(L * .22, 0, ZW + .45, 1.6, W * .34, .12, 'window_glass')
    else:
        b.box(0, 0, ZW - .6, L, .7, .8, 'hull_dark')
        for i in range(8):
            u = -L / 2 + .6 + i * (L - 1.6) / 7; w = W * (.72 + .28 * min(1, (L / 2 - u) / (W * .9))) * (1 if u < L / 2 - W * .9 else .55)
            b.box(u, 0, ZW - .5, .35, w, .75, 'hull_dark')
    g = L * (.12 if stage else -.2)
    beam(b, g, -W / 2 - 1.7, g, W / 2 + 1.7, ZW + .85, 1.0, .3, 'furn_yellow', top='hazard')
    for sy in (-1, 1): b.box(g, sy * (W / 2 + 1.5), ZW + .1, .8, .8, .45, 'metal_dark')

def fins(b, x0, x1, hw):
    """Radiator: a hot spine along x, dark sheets across it; hw(x) = half a sheet's length there."""
    b.box((x0 + x1) / 2, 0, ZW - .5, x1 - x0, 1.1, .6, 'metal_dark', top='metal_mid')
    x = x0 + .9
    while x < x1: b.box(x, 0, ZW + .1, 1.5, 2 * hw(x), .1, 'metal_dark', top='hull_dark'); x += 2.2

def stock(b, x, y, seed, n=4):
    rnd = random.Random(seed)
    for i in range(n): b.box(x + rnd.uniform(-.3, .3), y + i * 2.3, ZW, 2.0, 1.7, rnd.choice((.3, .5, .7)), rnd.choice(('metal_mid', 'station_white', 'hull_mid')), top='metal_mid')

def crates(b, pts, seed, z=ZW - .12):
    rnd = random.Random(seed)
    for x, y in pts: b.box(x, y, z, 2.4, 1.9, rnd.choice((.5, .9)), rnd.choice(('mod_cargo', 'metal_mid', 'metal_mid', 'hull_mid')))

def hall(b, x, sx, sy):
    """The Exchange: a pale hall with a thin skylight and an orange awning on its inner side."""
    b.box(x, 0, ZW - .12, sx, sy, .97, 'station_white', top='station_grey', bevel=.2)
    b.box(x, 0, ZW + .85, .8, sy * .6, .05, 'metal_dark', top='window'); b.box(x - sx / 2 - .4, 0, ZW - .12, .8, sy, .5, 'metal_mid')

def tower(b, x, y):
    b.prism(hexagon(2.5, x, y), ZW - .12, ZW + .5, 'station_grey', top='station_white', inset=.2)
    b.prism(hexagon(2.5, x, y), ZW + .5, ZW + .85, 'glass_dark', top='station_white', inset=.3); lamp(b, x, y, ZW + .85, 'lamp_r', .45)

def cart(b, p0, p1, f):
    """A yellow work cart on a truss, f of the way along it."""
    with b.at((p0[0] + (p1[0] - p0[0]) * f, p0[1] + (p1[1] - p0[1]) * f, 0), rz=math.atan2(p1[1] - p0[1], p1[0] - p0[0])): b.box(0, 0, ZW, 2.8, 2.4, .4, 'furn_yellow', top='hazard')

def deck(b, ph=0.0):
    b.prism(hexagon(13.4, 0, 0, ph), T - 2.8, T - 1.5, 'station_grey'); dock(b, hexagon(12.4, 0, 0, ph), z=T - .4, lamps=2.6)

# ================================================================ HOOP (18-gon)
# Job: a harbour needs an edge more than it needs a wall: everything inside the hoop is Earth's water, and what Earth owns in orbit
#   hangs on the hoop. So the station is a boom round a harbour, busiest near the deck and thinner toward the edge.
# Look: an 18-gon made of two truss rings ten cells apart, a tie and a node at every corner; all but two of its bays hold something:
#   homes, the Exchange, the tower, gardens, tanks, a radiator, solar, crates. One bay is cut out: the gate, green lamp one side,
#   red the other. The hexagon deck sits in the middle inside a small hexagon of truss; between them old homes, a works, a garden,
#   crates and a radiator. Six trusses run from the deck out to the hoop, three heavy, three light. In the harbour between: two slips
#   (a hull plated in bare steel, a hull in ribs) and a row of tanks moored to the heavy trusses, four berths hanging in from the hoop.
#   The sector in front of the gate stays empty.
# Never: orange or any other signal colour on a thing the player does not use (yellow is for landing marks and work carts), a bay filled edge to edge, anything outside the outer ring, a second gate, anything in the gate's sector.
def hoop(b):
    P = math.radians(-10); GATE = 9; k3 = math.tan(math.pi / 6); PH = math.radians(100); RI = 28.0
    Vo, Vi, Vr = ngon(18, 57, P), ngon(18, 47, P), hexagon(RI, 0, 0, math.radians(40))
    for k in range(18):
        a = P + k * TAU / 18; c, s = math.cos(a), math.sin(a)
        if k != GATE:
            lattice(b, *Vo[k], *Vo[(k + 1) % 18], ZW - .01, 1.8); lattice(b, *Vi[k], *Vi[(k + 1) % 18], ZW - .01, 1.6)
        lattice(b, 47 * c, 47 * s, 57 * c, 57 * s, ZW, 1.6)
        g = k in (GATE, GATE + 1); m = 'lamp_g' if k == GATE else 'lamp_r'
        node(b, 57 * c, 57 * s, 2.0, m if g else 'lamp_r', a, .9 if g else .4); node(b, 47 * c, 47 * s, 1.8, m if g else 'lamp_y', a, .9 if g else .4)
    q = trap(18, 47.8, 54.8, 1.5)
    kinds = {0: 'homes', 1: 'pad', 2: 'crates', 3: 'hall', 4: 'stock', 5: 'tower', 6: 'garden', 7: 'pad', 8: 'tanks', 10: 'radiator', 11: 'crates', 12: 'homes',
             13: 'pad', 14: 'solar', 15: 'solar', 16: 'pad', 17: 'homes'}
    for k, kind in kinds.items():
        with side(b, 18, k, P):
            if kind == 'homes': cans(b, 49.7, 6.3, 'hull_mid' if k == 12 else 'hull_light'); cans(b, 52.9, 6.9, 'hull_light' if k else 'hull_mid')
            elif kind == 'hall': plates(b, q, 2, 4); hall(b, 51.6, 4.6, 10)
            elif kind == 'tower': plates(b, q, 2, 4, skip={(1, 0)}); tower(b, 51.3, 3.6); crates(b, ((49.6, -3.4), (49.6, -1), (52.6, -4.6)), 5)
            elif kind == 'garden': b.prism(trap(18, 48.4, 54.2, 2.6), ZW - .5, ZW + .7, 'window_glass', top='lab_leaf', inset=1.0)
            elif kind == 'tanks':
                b.box(51.3, 0, ZW - .5, 1.2, 14, .4, 'station_grey')
                for y in (-3.6, 3.6): roundtank(b, 51.3, y, ZW - 1.0, 2.7, 1.8, 'hull_light' if y < 0 else 'hull_mid')
            elif kind == 'radiator':
                b.box(51.3, 0, ZW - .5, 1.1, 14, .6, 'metal_dark', top='metal_mid')
                for y in range(-6, 7, 2): b.box(51.3, y, ZW + .1, 6.4, 1.4, .1, 'metal_dark', top='hull_dark')
            elif kind == 'solar': plates(b, q, 1, 3, top='solar', z=ZW, th=.16)
            elif kind == 'crates': plates(b, q, 2, 4, skip={(0, 0), (1, 3), (1, 2)} if k == 11 else {(1, 0)}); crates(b, ((49.6, -1.4), (49.6, 1), (49.6, 3.4), (52.8, -3.6), (52.8, -1.2)), k)
            elif kind == 'stock': stock(b, 55.9, -4, 4)
            elif kind == 'pad':
                plates(b, q, 1, 4, skip={(0, 0), (0, 3)}); b.box(51.3, 0, ZW - .12, 3, 3.4, .8, 'station_white', top='station_grey', bevel=.12); b.box(49.5, 0, ZW - .12, .5, 3.4, .4, 'metal_mid')
                beam(b, 45.0, 0, 47.2, 0, ZW - .25, 1.8, .4, 'station_grey'); pad(b, 40, 0, ZW - .1)
    for k in range(6):                                                                             # the inner hexagon and the six trusses out
        a = math.radians(40 + 60 * k); c, s = math.cos(a), math.sin(a); heavy = k % 2 == 1
        lattice(b, *Vr[k], *Vr[(k + 1) % 6], ZW - .01, 1.6); node(b, RI * c, RI * s, 2.0, 'lamp_y', a, .4)
        lattice(b, 13 * c, 13 * s, 46.4 * c, 46.4 * s, ZW + .01, 2.2 if heavy else 1.4)
    def fr(a): return b.at((0, 0, 0), rz=math.radians(a))
    def inner(a0, a1, g=2.2): return trap(6, a0, a1, g)
    with fr(70): cans(b, 16.6, 6.6, 'hull_mid'); cans(b, 20.0, 8.6, 'hull_mid')
    with fr(130): plates(b, inner(14.6, 22.6), 2, 3); b.box(18.4, 0, ZW - .12, 4.6, 9, .9, 'hull_mid', top='station_grey', bevel=.15); b.vents(18.4, 0, ZW + .78, 2.6, 6, 5)
    with fr(250): plates(b, inner(14.6, 22.6), 2, 3, skip={(1, 0), (0, 2)}); crates(b, ((16.4, -1.4), (16.4, 1.0), (20.4, .2), (20.4, 2.6), (20.4, 5)), 25); stock(b, 16.6, -5.2, 2, 2)
    with fr(310): b.prism(inner(15, 22, 3.2), ZW - .5, ZW + .7, 'window_glass', top='lab_leaf', inset=.9)
    with fr(10): fins(b, 14.6, 22.8, lambda x: x * k3 - 2.9)
    with fr(220):                                                                                  # moored to the heavy trusses
        for x in (30.5, 42.5): beam(b, x, 1.0, x, 3.0, ZW - .2, .8, .4, 'station_grey')
        with b.at((36.5, 7.6, 0)): slip(b, 15, 6.2, 1)
        stock(b, 33, -5.4, 6, 3)
    with fr(340):
        for x in (30.5, 42.5): beam(b, x, 1.0, x, 3.0, ZW - .2, .8, .4, 'station_grey')
        with b.at((36.5, 7.6, 0)): slip(b, 15, 6.2, 0)
    with fr(100):
        b.box(37.4, -3.0, ZW - .5, 13, .8, .4, 'station_grey')
        for i, x in enumerate((32, 37.4, 42.8)): beam(b, x, -1.0, x, -2.4, ZW - .2, .8, .4, 'station_grey'); roundtank(b, x, -4.6, ZW - 1.0, 2.3, 1.8, ('hull_light', 'hull_mid')[i % 2])
    cart(b, Vr[2], Vr[3], .35); cart(b, Vo[15], Vo[16], .5)
    deck(b, PH)

draw('station_q1', 'station', hoop)
