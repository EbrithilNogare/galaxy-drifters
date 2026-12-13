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
        b.prism([(-.495, y - .05), (.495, y - .05), (.495, y + .05), (-.495, y + .05)], -.85, -.15, 'station_dark')   # a hair shorter than the rails:
    b.box(0, 0, -.22, .99, .8, .07, 'station_dark')                                                                     # no shared end faces

def _solar(b):
    """A solar wing 6 x 3 on a frame."""
    b.box(0, 0, -.3, 6.24, .3, .3, 'station_grey')                       # a little longer than the panel frame: no shared end faces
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
    for k in range(5): b.box(.6 + k, 0, -.12, .08, .54, .04, 'metal_dark')         # a little wider than the jib: no shared sides
    b.box(-1.2, 0, -.6, 1.2, .9, .5, 'station_grey')
    b.box(4.8, 0, -.9, .5, .5, .3, 'metal_dark')

def _tower(b):
    """The control tower: a hexagonal stub with a band of windows, a dish on its roof."""
    b.prism(hexagon(1.6), -2.5, -.5, 'station_grey', top='station_white', inset=.1)
    b.prism(hexagon(1.7), -.5, 0, 'glass_dark', top='station_white')
    with b.allow_clip():                                                 # lit window blocks set through the glass band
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
        b.prism(arc(r1 - .05, r1 + .1, .02 / r1, span - .02 / r1), -1.6, -1.2, 'trim_orange')     # stops short of the segment's ends: no shared end faces
    return part_def('st_ring_%g_%g_%g' % (r0, r1, round(span, 3)), d)

JOINTS = {'truss', 'corridor', 'minipod', 'tower'}   # set into what they join on purpose (a truss into a hub, a corridor into its pods): allow_clip
P = {k: part_def('st_' + k, f, allow_clip=k in JOINTS) for k, f in (('hab', _hab), ('truss', _truss), ('solar', _solar), ('radiator', _radiator), ('tank', _tank),
                                              ('containers', _containers), ('crane', _crane), ('tower', _tower))}

LIFT = .004      # a placed part stands 3 cm proud of the deck or ring it sits in, so two tops never share a plane (they would flicker)

def put(b, part, x, y, rz=0.0, scale=(1, 1, 1), z=TOP):
    b.place(P[part], (x, y, z + LIFT), rz, scale)

def truss(b, x0, y0, x1, y1, z=TOP):
    L = math.hypot(x1 - x0, y1 - y0)
    b.place(P['truss'], ((x0 + x1) / 2, (y0 + y1) / 2, z), math.atan2(y1 - y0, x1 - x0), (L, 1, 1))

def ring(b, cx, cy, r0, r1, n, z=TOP, gap=.02):
    span = 2 * math.pi / n - gap
    seg = _ring_seg(r0, r1, span)
    for k in range(n):
        b.place(seg, (cx, cy, z + LIFT / 2), k * 2 * math.pi / n + gap / 2)        # over the decks, under the parts placed on it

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

# ---- Earth Station (spec art/specs/station_disc.md): a working wheel after the user's prototype. A hexagonal landing hub in an empty
# middle, four pressurised spokes, a ring of twelve pods joined by modules (homes, parking berths, cargo yard, fuel tanks), two solar
# wings, two radiator booms. Built at real size, 105 cells across. Pods, modules and panels are parts (drawn with their top at z = 0).
HUB, PAD, POD_R, RING, MOD_L, MOD_W = 12.0, 9.5, 2.8, 35.0, 12.0, 8.0      # hub and pad radius, pod radius, pod circle, module length and width
CHORD = RING * math.cos(math.radians(15))                                  # the ring corridor between two pods, from the centre
MOD_C = CHORD + 1.1 + MOD_W / 2                                            # a module's middle: outside the corridor
WING, BOOM = 52.5, 50.0                                                    # the solar wings' tips (x), the radiator booms' ends (r)
SPOKES = (60, 120, 240, 300)                                               # degrees: spokes meet the hub's corners and four of the pods

def _pod(b):
    """A ring pod: a white drum, a dark glass band, a bright dome (it holds air); the beacon is placed on top."""
    r, h = POD_R, 2.8
    b.lathe((0, 0, -h), (0, 0, -.8), [(0, r), (.55, r), (.56, r * 1.02), (.78, r * 1.02), (.79, r), (1, r)], 12,
            ['station_white', 'station_white', 'glass_dark', 'glass_dark', 'station_white'])
    b.lathe((0, 0, -.8), (0, 0, 0), [(0, r * .98), (.45, r * .86), (.8, r * .6), (1, r * .3)], 12, 'hull_light', cap1='station_white')

def _minipod(b):
    """The small pod halfway along a spoke: a lift stop."""
    b.lathe((0, 0, -2.0), (0, 0, -.25), [(0, 1.6), (.7, 1.6), (1, 1.45)], 12, 'station_white')
    b.lathe((0, 0, -.25), (0, 0, 0), [(0, 1.3), (1, .8)], 12, 'hull_light', cap1='station_grey')

def _deck(b, top, m):
    b.prism(chamfer_rect(0, 0, MOD_L, MOD_W, .6), -2.6, top, 'station_grey', top=m, inset=.15)

def _tube(b, y, r, mats):
    """A pressurised tube along x at y, radius r, its top at z = 0: rounded ends, bands near them."""
    L = MOD_L - .6
    prof = [(0, r * .55), (.02, r * .85), (.05, r), (.12, r), (.12, r * 1.06), (.16, r * 1.06), (.16, r), (.84, r), (.84, r * 1.06), (.88, r * 1.06), (.88, r), (.95, r), (.98, r * .85), (1, r * .55)]
    b.lathe((-L / 2, y, -r * 1.06), (L / 2, y, -r * 1.06), prof, 12, mats)      # the bands' top at z = 0

def _homes(b):
    """Homes: two pressurised tubes with warm windows, a link block with vents between them."""
    _deck(b, -2.2, 'station_dark')
    m = ['hull_light'] * 3 + ['trim_orange'] * 3 + ['hull_light'] + ['trim_orange'] * 3 + ['hull_light'] * 3
    for y in (-1.9, 1.9):
        _tube(b, y, 1.6, m)
        e = 1 if y > 0 else -1
        for k in range(8):                                   # a row of windows on the tube's outer shoulder
            x = -3.9 + k * 1.1
            a0, a1 = math.radians(40), math.radians(55)
            p = lambda xx, a: (xx, y + e * 1.62 * math.sin(a), -1.7 + 1.62 * math.cos(a))
            b.decal([p(x - .3, a0), p(x + .3, a0), p(x + .3, a1), p(x - .3, a1)][::e], 'window', (0, e * .7, .7))
    b.box(0, 0, -2.2, 3.0, 2.6, 1.85, 'station_white', top='station_grey', bevel=.12)
    b.vents(0, 0, -.35, 2.2, 1.6, 4)

def _berths(b):
    """Parking berths: a dark deck with two landing spots, a hangar wall with doors on the inner side, fuel arms, edge lamps."""
    _deck(b, -.9, 'runway')
    for x in (-3.0, 3.0):
        o, i = hexagon(2.4, x, .6, math.pi / 6), hexagon(2.1, x, .6, math.pi / 6)
        for k in range(6):
            b.decal([(*o[k], -.88), (*o[(k + 1) % 6], -.88), (*i[(k + 1) % 6], -.88), (*i[k], -.88)], 'hazard', (0, 0, 1))
        for dx in (-2.4, 2.4):
            for dy in (-1.9, 3.1): b.box(x + dx * .95, dy, -.9, .22, .22, .06, 'light_blue')
        b.box(x + 1.6, -2.7, -.9, .35, 1.6, .25, 'furn_yellow')                        # the fuel arm
        b.box(x + 1.6, -1.95, -.9, .6, .3, .35, 'furn_yellow', top='hazard')
    b.box(0, -3.4, -.9, MOD_L - 1.0, 1.0, .75, 'station_white', top='station_grey', bevel=.08)      # the hangar wall
    for x in (-4.0, 0.0, 4.0): b.decal([(x - 1.2, -2.89, -.85), (x + 1.2, -2.89, -.85), (x + 1.2, -2.89, -.25), (x - 1.2, -2.89, -.25)], 'metal_black', (0, 1, 0))
    for k in range(6): b.box(-5 + k * 2, 3.6, -.9, .25, .25, .06, 'lamp_y')

def _yard(b):
    """Cargo yard: container stacks and a folded crane on a dark deck."""
    _deck(b, -1.2, 'station_dark')
    for k, x in enumerate((-4.0, 0.0, 4.0)):                 # drawn in (a part cannot hold copies of other parts)
        with b.at((x, 1.4, -.2), rz=math.pi * (k % 2)): _containers(b)
    with b.at((-3.5, -2.4, -.3)): _crane(b)
    b.box(3.6, -2.4, -1.2, 3.2, 1.6, .5, 'station_grey', top='station_white')
    b.rivets([(-5.5 + k * 1.1, -3.5) for k in range(11)], -1.2, 'lamp_y', .14)

def _tanks(b):
    """Fuel tanks: three round tanks on cradles, a pipe run and a pump."""
    _deck(b, -1.9, 'station_dark')
    r = 1.9
    prof = [(0, 0), (.05, r * .43), (.15, r * .71), (.3, r * .92), (.45, r), (.47, r * 1.04), (.53, r * 1.04), (.55, r), (.7, r * .92), (.85, r * .71), (.95, r * .43), (1, 0)]
    for x in (-4.0, 0.0, 4.0):
        b.lathe((x, .5, -2 * r), (x, .5, 0), prof, 12, ['mod_power'] * 4 + ['trim_orange'] * 3 + ['mod_power'] * 4)
        b.box(x, .5, -1.9, 2.6, .5, .5, 'station_grey')
    b.pipe([(-5.4, -2.6, -1.5), (5.4, -2.6, -1.5)], .22, 'metal', joint='metal_dark')
    b.pipe([(-5.3, -3.0, -1.5), (5.3, -3.0, -1.5)], .16, 'metal_light', joint='metal_dark')
    for x in (-4.0, 0.0, 4.0): b.cyl((x, -2.6, -1.5), (x, -1.0, -1.2), .14, .14, 6, 'metal')
    b.box(5.2, 2.9, -1.9, 1.4, 1.4, 1.0, 'station_white', top='furn_yellow', bevel=.1)

def _dish(b):
    """A comm dish on a drum (bottom at z = 0)."""
    b.lathe((0, 0, 0), (0, 0, .5), [(0, 1), (1, 1)], 8, 'station_dark', cap1='station_dark')
    b.lathe((0, 0, .5), (0, 0, 1.0), [(0, .15), (.5, .6), (1, .95)], 8, 'metal_light', cap1='metal_mid')
    b.lathe((0, 0, .5), (0, 0, .9), [(0, .08), (1, .08)], 6, 'metal_dark')

def _panel(b):
    """A solar panel 4 x 9 on a frame: dark glossy cells in a grid."""
    b.box(0, 0, -.35, 4.0, 9.0, .18, 'station_dark')
    for i in range(2):
        for j in range(4):
            b.box(-1.0 + i * 2.0, -3.375 + j * 2.25, -.17, 1.86, 2.1, .08, 'solar', top='solar')

def _corridor(b):
    """The ring corridor between two pods, along x: a pressurised tube with a band in the middle and a walkway light under it."""
    L = 2 * RING * math.sin(math.radians(15)) - 2 * POD_R + .4
    r = .9
    b.lathe((-L / 2, 0, -r * 1.07), (L / 2, 0, -r * 1.07), [(0, r), (.47, r), (.47, r * 1.07), (.53, r * 1.07), (.53, r), (1, r)], 12,
            ['hull_light', 'trim_orange', 'trim_orange', 'trim_orange', 'hull_light'])
    b.box(0, 0, -2.4, L - .04, 1.2, .6, 'station_grey', top='station_dark')

for _k, _f in (('dish', _dish), ('corridor', _corridor), ('pod', _pod), ('minipod', _minipod), ('homes', _homes), ('berths', _berths), ('yard', _yard), ('fuel', _tanks), ('panel', _panel)):
    P[_k] = part_def('st_' + _k, _f, allow_clip=_k in JOINTS)

def _spoke(b, a):
    """A spoke from the hub's corner to its ring pod at angle a: a pressurised tube with bands, a truss beside it, a pipe pair."""
    r0, r1 = HUB, RING - POD_R + .2
    c, s_ = math.cos(a), math.sin(a)
    def p(r, side, z): return (r * c - side * s_, r * s_ + side * c, z)
    n = int((r1 - r0) / 5)
    prof, mats = [(0, .9)], []
    for k in range(1, n + 1):
        t = k * 5 / (r1 - r0)
        prof += [(t - .015, .9), (t - .015, .97), (t + .015, .97), (t + .015, .9)]
        mats += ['hull_light', 'trim_orange', 'trim_orange', 'trim_orange']
    prof.append((1, .9)); mats.append('hull_light')
    with b.allow_clip():                                                 # the tube and pipes run into the hub and the pod: joints
        b.lathe(p(r0, 0, TOP - .97), p(r1, 0, TOP - .97), prof, 12, mats)
        for side in (1.35, 1.75): b.cyl(p(r0, side, TOP - .7), p(r1, side, TOP - .7), .14, .14, 6, 'metal')
    L = r1 - r0
    b.place(P['truss'], p((r0 + r1) / 2, -1.7, TOP - .2), a, (L, 1, 1))
    x, y, _ = p(23, 0, 0); b.place(P['minipod'], (x, y, TOP), 0)

def _boom(b, a, r0, r1, z=TOP - .3):
    c, s_ = math.cos(a), math.sin(a)
    b.place(P['truss'], ((r0 + r1) / 2 * c, (r0 + r1) / 2 * s_, z), a, (r1 - r0, 1, 1))

def disc(b):
    """Earth Station (art/specs/station_disc.md): hub, spokes, the ring of pods and modules, solar wings, radiator booms."""
    # the hub and its landing pad; `dock` in the middle
    b.prism(hexagon(HUB), TOP - 2.6, TOP - .6, 'station_grey', top='station_white', inset=.4)
    dock(b, hexagon(PAD), z=TOP - .4, lamps=2.2)
    for a in SPOKES:                                                                  # airlocks where the spokes start
        c, s_ = math.cos(math.radians(a)), math.sin(math.radians(a))
        with b.at((c * (HUB - .6), s_ * (HUB - .6), TOP - .6), rz=math.radians(a)), b.allow_clip():   # set over the spoke's root
            b.box(0, 0, -1.0, 2.6, 2.6, .95, 'station_white', top='station_grey', bevel=.12)
            b.box(1.1, 0, -.4, .3, 1.4, .3, 'lamp_y')
    put(b, 'tower', HUB + .5, 0, z=TOP - .35)
    b.place(P['dish'], (-HUB - .4, 0, TOP - 1.4), 0, (1.8, 1.8, 1.4))
    for a in SPOKES: _spoke(b, math.radians(a))
    # the ring: twelve pods and the twelve modules between them
    kinds = ('homes', 'berths', 'yard', 'fuel')
    for k in range(12):
        a = math.radians(30 * k)
        b.place(P['pod'], (RING * math.cos(a), RING * math.sin(a), TOP), 0)
        b.box(RING * math.cos(a), RING * math.sin(a), TOP - .1, .3, .3, .11, 'lamp_r' if k % 2 == 0 else 'lamp_b')     # the beacon, over the pod's top
        m = a + math.radians(15); d = MOD_C
        b.place(P['corridor'], (CHORD * math.cos(m), CHORD * math.sin(m), TOP), m - math.pi / 2)
        b.place(P[kinds[k % 4]], (d * math.cos(m), d * math.sin(m), TOP), m - math.pi / 2)
        if kinds[k % 4] == 'berths':                                                  # the berths' anchors, where traffic parks
            for x in (-3.0, 3.0):
                lx, ly = x, .6
                c, s_ = math.cos(m - math.pi / 2), math.sin(m - math.pi / 2)
                b.anchor('berth', (d * math.cos(m) + lx * c - ly * s_, d * math.sin(m) + lx * s_ + ly * c, TOP - .88))
    # solar wings on the 0 and 180 deg pods, radiator booms on the 90 and 270 deg pods
    for sx in (-1, 1):
        _boom(b, 0 if sx > 0 else math.pi, RING + POD_R - .2, WING - .3)
        for xc in (46.0, 50.2):
            for sy in (-1, 1): b.place(P['panel'], (sx * xc, sy * 5.6, TOP - .1), 0)
        b.box(sx * (WING - .25), 0, TOP - .7, .5, .5, .5, 'lamp_g' if sx > 0 else 'lamp_r')
    for sy in (-1, 1):
        _boom(b, math.pi / 2 if sy > 0 else -math.pi / 2, RING + POD_R - .2, BOOM)
        for r in (45.0, 48.0):
            for sx in (-1, 1): b.place(P['radiator'], (sx * 2.4, sy * r, TOP - .1), math.pi / 2, (1.3, 1.6, 1))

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
    with b.allow_clip(): b.box(0, 0, -.2, .3, 100, .12, 'sl_glow')          # the line of light through all of it (it cuts every slab on purpose)
    b.anchor('dock', (0, 0, 0))

draw('station_wheel', 'station', wheel)
draw('station_disc', 'station', disc)
draw('station_rings', 'station', rings)
draw('station_piers', 'station', piers)
draw('base_sunlighter', 'base', sunlighter)
