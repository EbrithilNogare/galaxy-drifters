# Stations: the station parts, the four human looks, the Sunlighter base (docs/design/11-models.md -> Human stations).
# 1 unit = 1 grid cell. A station lies under the play plane (its top at TOP), so ships fly over it. Its dock is a landing deck
# of at least 20 cells with the anchor `dock`. Everything that repeats is a library part placed as copies.
import math, random
from kit import part_def, chamfer_rect
from shipkit import hexagon
from catalog import draw

TOP = -1.5     # the top of every station, under the keels of the ships flying over it

def arc(r0, r1, a0, a1, n=3):
    """An annular sector as a polygon (counter-clockwise)."""
    o = [(r1 * math.cos(a0 + (a1 - a0) * k / n), r1 * math.sin(a0 + (a1 - a0) * k / n)) for k in range(n + 1)]
    i = [(r0 * math.cos(a1 - (a1 - a0) * k / n), r0 * math.sin(a1 - (a1 - a0) * k / n)) for k in range(n + 1)]
    return o + i

# ---------------------------------------------------------------- parts (drawn at the origin, top at z = 0, length along x)
def _hab(b):
    """A habitat block 8 x 3, 2 tall: a sloped roof with skylight dashes (lit windows tell its size)."""
    b.prism(chamfer_rect(0, 0, 8, 3, .4), -2, -.4, 'station_grey', top='station_white')
    b.prism(chamfer_rect(0, 0, 7.4, 2.4, .3), -.4, 0, 'station_white', inset=.4)
    for sy in (-1, 1):
        for k in range(10):
            x = -3.2 + k * .72
            b.decal([(x, sy * .95, -.18), (x + .4, sy * .95, -.18), (x + .4, sy * 1.1, -.3), (x, sy * 1.1, -.3)][::sy], 'window', (0, sy * .5, 1))
    b.box(3.6, 0, -.4, .4, 2.6, .25, 'trim_orange')

def _truss(b):
    """One truss unit along x (stretched to length): four rails and diagonals."""
    for y in (-.4, .4):
        for z in (-.15, -.85): b.box(0, y, z - .07, 1, .14, .14, 'station_grey')
        b.prism([(-.5, y - .05), (.5, y - .05), (.5, y + .05), (-.5, y + .05)], -.85, -.15, 'station_dark')
    b.box(0, 0, -.22, 1, .8, .07, 'station_dark')

def _solar(b):
    """A solar wing 6 x 3 on a frame."""
    b.box(0, 0, -.3, 6.2, .3, .3, 'station_grey')
    for i in range(4):
        for j in (-1, 1):
            b.box(-2.25 + i * 1.5, j * .85, -.15, 1.4, 1.3, .1, 'solar', top='solar')
    b.box(0, 0, -.2, 6.2, 3.2, .05, 'station_dark')

def _radiator(b):
    for k in range(6): b.box(-1.25 + k * .5, 0, -1.2, .14, 2, 1.2, 'metal_light' if k % 2 else 'metal_mid')
    b.box(0, 0, -1.3, 3, 2.2, .2, 'station_dark')

def _tank(b):
    b.lathe((0, -1.6, -.9), (0, 1.6, -.9), [(0, .45), (.08, .8), (.92, .8), (1, .45)], 6, ['station_grey', 'station_white', 'station_grey'], phase=math.pi / 6)
    for y in (-.9, .9): b.lathe((0, y - .1, -.9), (0, y + .1, -.9), [(0, .85), (1, .85)], 6, 'trim_orange', phase=math.pi / 6)

def _containers(b):
    cols = ['furn_yellow', 'mod_cargo', 'station_grey', 'trim_orange', 'mod_defense', 'station_white']
    for i in range(3):
        for j in range(2):
            h = 1 if (i + j) % 3 else .55
            b.box(-1.3 + i * 1.3, -.55 + j * 1.1, -h, 1.2, 1, h, cols[(i * 2 + j) % 6], top='metal_light' if (i + j) % 2 else None)

def _crane(b):
    """A dock crane, folded flat over the deck so ships pass over it: a turntable, a lattice jib, a hook block."""
    b.prism(hexagon(.8), -.9, -.5, 'station_dark', top='furn_yellow')
    b.box(2.5, 0, -.45, 5, .5, .35, 'furn_yellow', top='hazard')
    for k in range(5): b.box(.6 + k, 0, -.12, .08, .5, .04, 'metal_dark')
    b.box(-1.2, 0, -.6, 1.2, .9, .5, 'station_grey')
    b.box(4.8, 0, -.9, .5, .5, .3, 'metal_dark')

def _tower(b):
    """The control tower: a hexagonal stub with a band of windows, a dish on its roof."""
    b.prism(hexagon(1.6), -2.5, -.5, 'station_grey', top='station_white', inset=.1)
    b.prism(hexagon(1.7), -.5, 0, 'glass_dark', top='station_white')
    for k in range(6):
        a = k * math.pi / 3 + math.pi / 6
        b.box(1.55 * math.cos(a), 1.55 * math.sin(a), -.42, .5, .5, .3, 'window_cool')
    b.lathe((0, 0, 0), (0, 0, .25), [(0, .3), (1, .9)], 6, 'metal_light', cap1='metal_mid')
    b.box(0, 0, .25, .1, .1, .1, 'lamp_r')

def _ring_seg(r0, r1, span):
    def d(b):
        b.prism(arc(r0, r1, 0, span), -2.2, -.5, 'station_grey', top='station_white')
        b.prism(arc(r0 + .6, r1 - .6, .02, span - .02), -.5, 0, 'station_white', top='station_white', inset=.25)
        for k in range(8):       # a row of lit windows along the outer edge
            a = .04 + (span - .08) * k / 7
            c, s = math.cos(a), math.sin(a)
            b.decal([((r1 - .35) * c - .2 * s, (r1 - .35) * s + .2 * c, -.49), ((r1 - .35) * c + .2 * s, (r1 - .35) * s - .2 * c, -.49),
                     ((r1 - .15) * c + .2 * s, (r1 - .15) * s - .2 * c, -.49), ((r1 - .15) * c - .2 * s, (r1 - .15) * s + .2 * c, -.49)], 'window', (0, 0, 1))
        b.prism(arc(r1 - .05, r1 + .1, 0, span), -1.6, -1.2, 'trim_orange')
    return part_def('st_ring_%g_%g_%g' % (r0, r1, round(span, 3)), d)

P = {k: part_def('st_' + k, f) for k, f in (('hab', _hab), ('truss', _truss), ('solar', _solar), ('radiator', _radiator), ('tank', _tank),
                                              ('containers', _containers), ('crane', _crane), ('tower', _tower))}

def put(b, part, x, y, rz=0.0, scale=(1, 1, 1), z=TOP):
    b.place(P[part], (x, y, z), rz, scale)

def truss(b, x0, y0, x1, y1, z=TOP):
    L = math.hypot(x1 - x0, y1 - y0)
    b.place(P['truss'], ((x0 + x1) / 2, (y0 + y1) / 2, z), math.atan2(y1 - y0, x1 - x0), (L, 1, 1))

def ring(b, cx, cy, r0, r1, n, z=TOP, gap=.02):
    span = 2 * math.pi / n - gap
    seg = _ring_seg(r0, r1, span)
    for k in range(n):
        b.place(seg, (cx, cy, z), k * 2 * math.pi / n + gap / 2)

def dock(b, pts, z=TOP, lamps=3.0):
    """The landing deck: a dark runway with a yellow edge, lamps along it and a hexagon to land on; anchor `dock` in the middle."""
    cx = sum(p[0] for p in pts) / len(pts); cy = sum(p[1] for p in pts) / len(pts)
    b.prism(pts, z - 1.2, z, 'station_dark', top='runway')
    n = len(pts)
    for i in range(n):
        (x0, y0), (x1, y1) = pts[i], pts[(i + 1) % n]
        L = math.hypot(x1 - x0, y1 - y0); a = math.atan2(y1 - y0, x1 - x0)
        nx, ny = -(y1 - y0) / L, (x1 - x0) / L
        mx, my = (x0 + x1) / 2 - nx * .5, (y0 + y1) / 2 - ny * .5
        with b.at((mx, my, z), rz=a):
            b.decal([(-L / 2 + .6, -.12, .01), (L / 2 - .6, -.12, .01), (L / 2 - .6, .12, .01), (-L / 2 + .6, .12, .01)], 'hazard', (0, 0, 1))
        for k in range(1, int(L / lamps)):
            t = k / int(L / lamps)
            b.box(x0 + (x1 - x0) * t - nx * 1.0, y0 + (y1 - y0) * t - ny * 1.0, z, .25, .25, .06, 'lamp_y')
    r = min(max(p[0] for p in pts) - min(p[0] for p in pts), max(p[1] for p in pts) - min(p[1] for p in pts)) * .28
    o, i = hexagon(r, cx, cy, math.pi / 6), hexagon(r - .3, cx, cy, math.pi / 6)
    for k in range(6):
        b.decal([(*o[k], z + .01), (*o[(k + 1) % 6], z + .01), (*i[(k + 1) % 6], z + .01), (*i[k], z + .01)], 'hazard', (0, 0, 1))
    b.anchor('dock', (cx, cy, z))

# ---------------------------------------------------------------- the four human looks (150 cells across: more than a screen)
def along(poly, every, inset=0.0):
    """Points every `every` cells along a closed outline, moved `inset` inward, with the edge's angle: [(x, y, angle)]."""
    out, n = [], len(poly)
    cx = sum(p[0] for p in poly) / n; cy = sum(p[1] for p in poly) / n
    for i in range(n):
        (x0, y0), (x1, y1) = poly[i], poly[(i + 1) % n]
        L = math.hypot(x1 - x0, y1 - y0); k = max(1, int(L / every))
        for j in range(k):
            t = (j + .5) / k
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            d = math.hypot(cx - x, cy - y) or 1
            out.append((x + (cx - x) / d * inset, y + (cy - y) * inset / d, math.atan2(y1 - y0, x1 - x0)))
    return out

def yard(b, x, y, a, z, rnd):
    """One spot of harbour clutter: containers, a tank or a radiator."""
    put(b, rnd.choice(('containers', 'containers', 'tank', 'radiator')), x, y, a, z=z)

def wheel(b):
    """A ring of habitats on six truss spokes round a hub; the hub is the dock."""
    rnd = random.Random(1)
    dock(b, hexagon(22, phase=math.pi / 6))
    b.prism(hexagon(25, phase=math.pi / 6), TOP - 2.6, TOP - 1.2, 'station_grey', top='station_white')
    for x, y, a in along(hexagon(25, phase=math.pi / 6), 6, 1.6):
        put(b, 'crane' if rnd.random() < .3 else 'containers', x, y, a + math.pi / 2, z=TOP - 1.2)
    ring(b, 0, 0, 52, 62, 24)
    for k in range(24):
        a = (k + .5) * math.pi / 12
        yard(b, 57 * math.cos(a), 57 * math.sin(a), a + math.pi / 2, TOP, rnd)
    for k in range(6):
        a = k * math.pi / 3
        c, s_ = math.cos(a), math.sin(a)
        truss(b, 22 * c, 22 * s_, 52.2 * c, 52.2 * s_, TOP - .3)
        for t in (30, 42): put(b, 'radiator', t * c + 2.2 * -s_, t * s_ + 2.2 * c, a, z=TOP - .4)
        put(b, 'hab', 36 * c - 2.4 * -s_, 36 * s_ - 2.4 * c, a, z=TOP - .4)
    for sx in (-1, 1):
        truss(b, sx * 62, 0, sx * 75, 0, TOP - .3)
        for k in range(2):
            for sy in (-1, 1): put(b, 'solar', sx * (65.5 + k * 6.5), sy * 2.2, 0, z=TOP - .4)
    put(b, 'tower', 0, 25.5, z=TOP + .2)

# ---- Earth Station: made after its pixel picture (design/station-sprites.js -> disc): a round white stepped disc, 16 landing bays notched
# into the rim, an orange trim ring, big hab blocks and dishes on the middle step, a dark band, silos, and a ribbed glass dome with an orange hub.
def circ(r, n=48, phase=0.0):
    return [(r * math.cos(phase + 2 * math.pi * k / n), r * math.sin(phase + 2 * math.pi * k / n)) for k in range(n)]

def _silo(b):
    """A round tank standing on the roof: a drum with a band and a cap (bottom at z = 0, 1 cell wide)."""
    b.lathe((0, 0, 0), (0, 0, .9), [(0, 1), (.12, 1), (.18, .8), (.82, .8), (.88, 1), (1, 1)][:1] + [(1, 1)], 10, 'station_grey', cap1='station_white')
    b.lathe((0, 0, .45), (0, 0, .6), [(0, 1.06), (1, 1.06)], 10, 'trim_orange')
    b.box(0, 0, .9, .3, .3, .08, 'lamp_y')

def _dish(b):
    """A comm dish on a drum."""
    b.lathe((0, 0, 0), (0, 0, .5), [(0, 1), (1, 1)], 8, 'station_dark', cap1='station_dark')
    b.lathe((0, 0, .5), (0, 0, 1.0), [(0, .15), (.5, .6), (1, .95)][::1], 8, 'metal_light', cap1='metal_mid')
    b.lathe((0, 0, .5), (0, 0, .9), [(0, .08), (1, .08)], 6, 'metal_dark')

def _house(b):
    """A hab block 1 x 1, .8 tall: chamfered white box, a dark vent grille on the roof, a lit window strip on one side."""
    b.prism(chamfer_rect(0, 0, 1, 1, .08), 0, .8, 'station_grey', top='station_white', inset=.05)
    b.box(0, 0, .8, .62, .32, .03, 'station_dark')
    for k in range(4): b.box(0, -.12 + k * .08, .83, .56, .03, .02, 'metal_dark')

def _plate(b):
    """A small roof unit 1 x 1, .4 tall, one dark slot."""
    b.prism(chamfer_rect(0, 0, 1, 1, .1), 0, .4, 'station_grey', top='station_white', inset=.04)
    b.box(0, 0, .4, .5, .3, .02, 'station_dark')

for _k, _f in (('silo', _silo), ('dish', _dish), ('house', _house), ('plate', _plate)): P[_k] = part_def('st_' + _k, _f)

def _facets(b, r0, z0, r1, z1, n, mats, off=0.0):
    """A ring of flat glass facets from radius r0 (height z0) up to r1 (height z1)."""
    for k in range(n):
        a0, a1 = off + 2 * math.pi * k / n, off + 2 * math.pi * (k + 1) / n
        q = [(r0 * math.cos(a0), r0 * math.sin(a0), z0), (r0 * math.cos(a1), r0 * math.sin(a1), z0),
             (r1 * math.cos(a1), r1 * math.sin(a1), z1), (r1 * math.cos(a0), r1 * math.sin(a0), z1)]
        b.face([b.vert(p) for p in q], mats[k % len(mats)])

def _ribs(b, r0, z0, r1, z1, n, off=0.0, w=.14):
    """White frame bars lying along the facet edges of a dome tier."""
    for k in range(n):
        a = off + 2 * math.pi * k / n
        c, s_ = math.cos(a), math.sin(a)
        pts = [((r0 * c - s_ * w), (r0 * s_ + c * w), z0 + .03), ((r0 * c + s_ * w), (r0 * s_ - c * w), z0 + .03),
               ((r1 * c + s_ * w), (r1 * s_ - c * w), z1 + .03), ((r1 * c - s_ * w), (r1 * s_ + c * w), z1 + .03)]
        b.decal(pts, 'station_white', (0, 0, 1))

def _bay(b, a, R, w, d, z):
    """One landing bay in the rim: dark floor, a dashed yellow centre line, edge lamps, a cyan stop bar at the inner end."""
    c, s_ = math.cos(a), math.sin(a)
    with b.at((c * (R - d / 2), s_ * (R - d / 2), z), rz=a):          # local x = outward, y = across
        L = d - 3
        for k in range(4):
            x0 = -L / 2 + 1 + k * L / 4
            b.decal([(x0, -.12, .02), (x0 + L / 4 * .55, -.12, .02), (x0 + L / 4 * .55, .12, .02), (x0, .12, .02)], 'lamp_y', (0, 0, 1))
        b.decal([(-d / 2 + .5, -w / 2 + 1.5, .02), (-d / 2 + 1.0, -w / 2 + 1.5, .02), (-d / 2 + 1.0, w / 2 - 1.5, .02), (-d / 2 + .5, w / 2 - 1.5, .02)], 'light_blue', (0, 0, 1))
        for sy in (-1, 1):
            for k in range(5): b.box(-d / 2 + 2 + k * (d - 3) / 4.5, sy * (w / 2 - .7), z, .22, .22, .05, 'lamp_y')

def disc(b):
    """Earth Station, 150 cells across: a round stepped disc, top about at TOP. The dock is the middle of the roof, under the dome."""
    rnd = random.Random(2)
    R, W, D, N = 74.5, 13.0, 16.0, 16                                # rim radius, bay width and depth, number of bays
    zf, zp, zm, zb, zi = TOP - 4.4, TOP - 2.9, TOP - 1.6, TOP - 1.0, TOP - .5      # bay floor, pier tops, middle step, dark band, inner disc
    b.prism(circ(R, 64), TOP - 6.2, zf, 'station_dark', top='runway', inset=.5)                       # the base slab: it is the bay floors
    hw = W / 2 + .5                                                                                  # walls: a little wider than the floor line
    def pt(v, s_, a): return (v * math.cos(a) - s_ * math.sin(a), v * math.sin(a) + s_ * math.cos(a))
    for k in range(N):                                                                               # the piers between the bays
        a0, a1 = 2 * math.pi * k / N, 2 * math.pi * (k + 1) / N
        d0, d1 = math.asin(hw / R), math.asin(hw / R)
        arc_ = [(R * math.cos(t), R * math.sin(t)) for t in [a0 + d0 + (a1 - a0 - d0 - d1) * j / 3 for j in range(4)]]
        poly = arc_ + [pt(R - D, -hw, a1), pt(R - D, hw, a0)]
        b.prism(poly, zf, zp, 'station_grey', top='station_white', inset=.3)
        am = (a0 + a1) / 2; c, s_ = math.cos(am), math.sin(am)
        for q in (-1, 0, 1):                                                                         # window dashes along the outer edge
            x, y = pt(R - 3.0, q * 1.5, am)
            b.decal([pt(R - 3.0 + e, q * 1.5 + f, am) + (zp + .04,) for e, f in ((-.5, -.3), (.5, -.3), (.5, .3), (-.5, .3))], 'window_cool', (0, 0, 1))
        x, y = pt(R - 5.5, 0, am); b.place(P['silo'], (x, y, zp), 0, (1.25, 1.25, 1))
        x, y = pt(R - 9.5, 0, am); b.place(P['plate'], (x, y, zp), am, (3.2, 2.2, 1))
    for k in range(N): _bay(b, 2 * math.pi * k / N, R, W, D, zf)
    b.prism(circ(54, 48), zf, zm, 'station_grey', top='station_white', inset=.4)                     # the middle step
    b.ring(circ(51.7, 64), circ(50.7, 64), zm, zm + .14, 'trim_orange')                              # orange trim ring
    for k in range(N):                                                                               # dotted lights beside the trim ring
        am = 2 * math.pi * (k + .5) / N
        for q in range(-3, 4):
            b.decal([(((53.0 + e) * math.cos(am + q * .027)) - f * math.sin(am + q * .027), ((53.0 + e) * math.sin(am + q * .027)) + f * math.cos(am + q * .027), zm + .04) for e, f in ((-.2, -.3), (.2, -.3), (.2, .3), (-.2, .3))], 'window_cool', (0, 0, 1))
    for k in range(8):                                                                               # big hab blocks with a small one at each side
        a = 2 * math.pi * k / 8
        x, y = pt(41, 0, a); b.place(P['house'], (x, y, zm), a, (9.5, 6.5, 1))
        for q in (-1, 1):
            x, y = pt(42.6, q * 8.6, a); b.place(P['house'], (x, y, zm), a, (4, 3.6, 1))
        x, y = pt(45.5, 0, a + math.pi / 8); b.place(P['dish'], (x, y, zm), 0, (2.6, 2.6, 1.3))
    for k in range(16):
        x, y = pt(46.5, 0, 2 * math.pi * (k + .5) / 16 * 1.0); b.place(P['plate'], (x, y, zm), 2 * math.pi * (k + .5) / 16, (1.6, 1.6, 1)) if k % 2 else None
    b.prism(circ(37.3, 48), zm, zb, 'station_dark', top='station_dark', inset=.3)                    # the dark band
    for k in range(24):
        a = 2 * math.pi * (k + .5) / 24
        b.decal([pt(36.3 + e, f, a) + (zb + .04,) for e, f in ((-.35, -.5), (.35, -.5), (.35, .5), (-.35, .5))], 'lamp_y', (0, 0, 1))
    b.prism(circ(35, 48), zb, zi, 'station_grey', top='station_white', inset=.4)                     # the inner disc
    for k in range(12):
        x, y = pt(30.2, 0, 2 * math.pi * (k + .5) / 12); b.place(P['silo'], (x, y, zi), 0, (1.8, 1.8, 1.2))
    # the glass dome: two faceted tiers, white frame bars, a white hub with an orange eye
    b.prism(circ(25.2, 48), zi, zi + .25, 'station_white', top='station_white', inset=.2)
    zd = zi + .25
    _facets(b, 24.4, zd, 15, zd + .75, 24, ['glass'])
    b.ring(circ(15.3, 24), circ(14.6, 24), zd + .7, zd + .95, 'station_white')
    _facets(b, 14.6, zd + .95, 6.7, zd + 1.35, 24, ['glass_dark'])
    _ribs(b, 24.4, zd, 15, zd + .75, 24); _ribs(b, 14.6, zd + .95, 6.7, zd + 1.35, 24)
    b.lathe((0, 0, zd + 1.3), (0, 0, zd + 1.6), [(0, 6.9), (1, 6.4)], 24, 'station_white', cap1='station_white')
    b.lathe((0, 0, zd + 1.6), (0, 0, zd + 1.7), [(0, 2.9), (1, 2.9)], 12, 'trim_orange', cap1='trim_orange')
    b.anchor('dock', (0, 0, zd + 1.7))

def rings(b):
    """Twin Ring: two rings side by side, joined by a long dock in the middle."""
    rnd = random.Random(3)
    dock(b, chamfer_rect(0, 0, 22, 40, 3))
    for sx in (-1, 1):
        ring(b, sx * 42, 0, 24, 32, 16)
        b.prism(hexagon(9, sx * 42, 0), TOP - 2, TOP - .3, 'station_grey', top='station_white', inset=.3)
        put(b, 'tower', sx * 42, 0, z=TOP)
        for k in range(16):
            a = (k + .5) * math.pi / 8
            yard(b, sx * 42 + 28 * math.cos(a), 28 * math.sin(a), a + math.pi / 2, TOP, rnd)
        for k in range(4):
            a = k * math.pi / 2 + math.pi / 4
            truss(b, sx * 42 + 9 * math.cos(a), 9 * math.sin(a), sx * 42 + 24.2 * math.cos(a), 24.2 * math.sin(a), TOP - .4)
            put(b, 'radiator', sx * 42 + 16 * math.cos(a) - 2 * math.sin(a), 16 * math.sin(a) + 2 * math.cos(a), a, z=TOP - .5)
        truss(b, sx * 11, 0, sx * 18.2, 0, TOP - .3)
        for y in (-14, -5, 5, 14): put(b, 'crane', sx * 11.6, y, math.pi if sx > 0 else 0)
    for sy in (-1, 1):
        truss(b, 0, sy * 20, 0, sy * 74, TOP - .3)
        for k in range(8):
            for sx in (-1, 1): put(b, 'solar', sx * 3.3, sy * (25 + k * 6.6), 0, z=TOP - .4)
        for x in (-6, 0, 6): put(b, 'tank', x, sy * 22, 0, z=TOP - .3)

def piers(b):
    """Open Docks: a long spine with piers to both sides, cranes over the berths; the dock is the spine's middle."""
    rnd = random.Random(4)
    dock(b, chamfer_rect(0, 0, 40, 40, 4))
    for sy in (-1, 1):
        b.prism(chamfer_rect(0, sy * 47, 12, 56, 1.5), TOP - 2.2, TOP - .4, 'station_grey', top='station_white', inset=.3)
        for k in range(6): put(b, 'tank', 0, sy * (24 + k * 8.5), math.pi / 2, z=TOP - .4)
        put(b, 'hab', 0, sy * 73, 0, z=TOP - .4)
        for y in (26, 42, 58, 72):
            for sx in (-1, 1):
                b.prism(chamfer_rect(sx * 39, sy * y, 66, 4, .8), TOP - 1.8, TOP - .5, 'station_grey', top='station_white')
                b.box(sx * 72, sy * y, TOP - .5, .3, .3, .06, 'lamp_r')
                for k in range(6): yard(b, sx * (12 + k * 10), sy * y, 0, TOP - .5, rnd)
                if y < 72:
                    for k in range(2): put(b, 'crane', sx * (28 + k * 22), sy * (y + 8), math.pi / 2 if sy > 0 else -math.pi / 2, z=TOP - .2)
    for sx in (-1, 1):
        for y in (-12, -4, 4, 12): put(b, 'solar', sx * 26, y, math.pi / 2, z=TOP - .6)
        put(b, 'radiator', sx * 23, 0, math.pi / 2, z=TOP - .4)
    put(b, 'tower', 0, 21.5, z=TOP + .2)

# ---------------------------------------------------------------- the Sunlighter base
def sunlighter(b):
    """The only perfect geometry: nested hexagonal rings of slabs with exact gaps, monoliths, one cold line of light. 200 cells."""
    with b.at(scale=(2, 2, 1)):
        _sunlighter(b)

def _sunlighter(b):
    for r0, r1, z0, z1, gap in ((43, 49, -3.2, -2.2, 1.6), (29, 33, -2.2, -1.2, 1.2), (15, 18, -1.4, -.4, .8)):
        for k in range(6):
            a0, a1 = k * math.pi / 3, (k + 1) * math.pi / 3
            o0, o1 = (r1 * math.cos(a0), r1 * math.sin(a0)), (r1 * math.cos(a1), r1 * math.sin(a1))
            i0, i1 = (r0 * math.cos(a0), r0 * math.sin(a0)), (r0 * math.cos(a1), r0 * math.sin(a1))
            ux, uy = (o1[0] - o0[0]) / r1, (o1[1] - o0[1]) / r1        # trim the gap off both ends along the side
            g = gap / 2
            pts = [(o0[0] + ux * g, o0[1] + uy * g), (o1[0] - ux * g, o1[1] - uy * g), (i1[0] - ux * g, i1[1] - uy * g), (i0[0] + ux * g, i0[1] + uy * g)]
            b.prism(pts, z0, z1, 'sl_stone_dark', top='sl_stone' if k % 3 else 'sl_stone_light')
    for k in range(6):          # monoliths between the inner rings, standing on edge
        a = k * math.pi / 3 + math.pi / 6
        c, s = math.cos(a), math.sin(a)
        with b.at((23.5 * c, 23.5 * s, -2.4), rz=a):
            b.prism([(-4.5, -1), (4.5, -1), (4.5, 1), (-4.5, 1)], 0, 2.4, 'sl_stone_dark', top='sl_stone_light')
    b.prism(hexagon(9, phase=math.pi / 6), -2, -.6, 'sl_stone_dark', top='sl_stone')
    b.prism(hexagon(5, phase=math.pi / 6), -.6, 0, 'sl_stone', top='sl_stone_light', inset=.6)
    b.prism(hexagon(2, phase=math.pi / 6), -.62, .02, 'hole')
    b.box(0, 0, -.2, .3, 100, .12, 'sl_glow')          # the line of light through all of it
    b.anchor('dock', (0, 0, 0))

draw('station_wheel', 'station', wheel)
draw('station_disc', 'station', disc)
draw('station_rings', 'station', rings)
draw('station_piers', 'station', piers)
draw('base_sunlighter', 'base', sunlighter)
