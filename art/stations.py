# Stations: the station parts, the four human looks, the Sunlighter base (docs/design/11-models.md -> Human stations).
# 1 unit = 1 grid cell. A station lies under the play plane (its top at TOP), so ships fly over it. Its dock is a landing deck
# of at least 20 cells with the anchor `dock`. Everything that repeats is a library part placed as copies.
import math, random
import catalog, kit
from mathutils import Vector
from kit import chamfer_rect, offset_poly
from shipkit import hexagon

def _panels(f, area=1.0):
    """Every big face of a station that faces up is a flat panel (one shade, never a smoky fade); tanks and domes stay round."""
    def fn(b): b.panels = area; return f(b)
    return fn

def draw(mid, group, f, **kw): catalog.draw(mid, group, _panels(f), **kw)
def part_def(name, f, **kw): return kit.part_def(name, _panels(f, .02), **kw)   # smaller: a truss is one short part placed stretched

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
    b.prism(hexagon(1.7), -.52, 0, 'glass_dark', top='station_white')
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

LIFT = .016      # a placed part stands 9 cm proud of the deck or ring it sits in, so two tops never share a plane (they would flicker)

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
            b.decal([(-L / 2 + .6, -.12, .02), (L / 2 - .6, -.12, .02), (L / 2 - .6, .12, .02), (-L / 2 + .6, .12, .02)], 'hazard', (0, 0, 1))
        for k in range(1, int(L / lamps)):
            t = k / int(L / lamps)
            b.box(x0 + (x1 - x0) * t - nx * 1.0, y0 + (y1 - y0) * t - ny * 1.0, z, .25, .25, .06, 'lamp_y')
    r = min(max(p[0] for p in pts) - min(p[0] for p in pts), max(p[1] for p in pts) - min(p[1] for p in pts)) * .28
    o, i = hexagon(r, cx, cy, math.pi / 6), hexagon(r - .3, cx, cy, math.pi / 6)
    for k in range(6):
        b.decal([(*o[k], z + .02), (*o[(k + 1) % 6], z + .02), (*i[(k + 1) % 6], z + .02), (*i[k], z + .02)], 'hazard', (0, 0, 1))
    b.anchor('dock', (cx, cy, z))

# ---------------------------------------------------------------- the four human looks (150 cells across: more than a screen)
def yard(b, x, y, a, z, rnd):
    """One spot of harbour clutter: containers, a tank or a radiator."""
    put(b, rnd.choice(('containers', 'containers', 'tank', 'radiator')), x, y, a, z=z)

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
            for dy in (-1.9, 3.1): b.box(x + dx * .95, dy, -.91, .22, .22, .07, 'light_blue')
        b.box(x + 1.6, -2.7, -.9, .35, 1.6, .25, 'furn_yellow')                        # the fuel arm
        b.box(x + 1.6, -1.95, -.9, .6, .3, .35, 'furn_yellow', top='hazard')
    b.box(0, -3.4, -.9, MOD_L - 1.0, 1.0, .75, 'station_white', top='station_grey', bevel=.08)      # the hangar wall
    for x in (-4.0, 0.0, 4.0): b.decal([(x - 1.2, -2.89, -.85), (x + 1.2, -2.89, -.85), (x + 1.2, -2.89, -.25), (x - 1.2, -2.89, -.25)], 'metal_black', (0, 1, 0))
    for k in range(6): b.box(-5 + k * 2, 3.6, -.91, .25, .25, .07, 'lamp_y')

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

# ================================================================ Earth Station: the Hoop (spec art/specs/station_hoop.md)
# An 18-gon: a bare truss ring outside, a windowed tunnel ring inside, rooms off the tunnel, the hexagon deck in the middle. Its own small parts follow.
T = TOP
TAU = 2 * math.pi
ZW = T - .9                                                     # the top of every truss
ZT = T - 1.3                                                    # the middle of every tunnel
LIT = random.Random(7)                                          # which windows are dark, which roof plates were replaced: the same every build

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
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z + .018), rz=math.atan2(y1 - y0, x1 - x0)):
        b.decal([(-L / 2, -w / 2, 0), (L / 2, -w / 2, 0), (L / 2, w / 2, 0), (-L / 2, w / 2, 0)], m, (0, 0, 1))

def dashes(b, x0, y0, x1, y1, z, n, wid=.3, m='station_window', fill=.55, dark=0.0):
    """A row of flat marks: windows in a roof, lane marks."""
    L = math.hypot(x1 - x0, y1 - y0); s = L / n
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z + .02), rz=math.atan2(y1 - y0, x1 - x0)):
        for k in range(n):
            c = -L / 2 + (k + .5) * s; h = s * fill / 2
            b.decal([(c - h, -wid / 2, 0), (c + h, -wid / 2, 0), (c + h, wid / 2, 0), (c - h, wid / 2, 0)], 'window_glass' if LIT.random() < dark else m, (0, 0, 1))

def ringmark(b, o, i, z, m):
    """A painted band between two outlines with the same number of points."""
    n = len(o)
    for k in range(n): b.decal([(*o[k], z + .012), (*o[(k + 1) % n], z + .012), (*i[(k + 1) % n], z + .012), (*i[k], z + .012)], m, (0, 0, 1))

def lamp(b, x, y, z, m='lamp_y', s=.3): b.box(x, y, z, s, s, .08, m)

def roundtank(b, x, y, z, r, h, m='station_hull'):
    b.lathe((x, y, z), (x, y, z + h), [(0, r), (.45, r), (.45, r * 1.06), (.6, r * 1.06), (.6, r), (.85, r), (1, r * .72)], 12, [m, 'metal_black', 'metal_black', 'metal_black', m, m], cap1=m)
    b.box(x, y, z + h, r * .3, r * .3, .08, 'metal_black')

def dish(b, x, y, z, r, h, eye='station_dark'):
    """A dish seen from above: a pale bowl, two rings, the feed on three legs."""
    b.lathe((x, y, z), (x, y, z + h), [(0, r * .18), (.45, r * .3), (1, r)], 18, ['metal_black', 'station_dark'], cap1='station_hull')
    for rr in (.68, .36): ringmark(b, ngon(18, r * rr, 0, x, y), ngon(18, r * rr - .16, 0, x, y), z + h, 'station_dark')
    b.prism(hexagon(r * .13, x, y), z + h, z + h + .25, 'metal_black', top=eye)
    for k in range(3):
        c, s = math.cos(.5 + k * TAU / 3), math.sin(.5 + k * TAU / 3)
        beam(b, x + c * r * .12, y + s * r * .12, x + c * r * .93, y + s * r * .93, z + h + .2, .2, .1, 'metal_black')

def node(b, x, y, r=2.2, m='lamp_y', rot=0.0, s=.45):
    with b.allow_clip(): b.prism(hexagon(r, x, y, rot), ZW - .9, ZW + .15, 'station_dark', top='metal_dark', bevel=.15)      # a node swallows the ends of its trusses
    lamp(b, x, y, ZW + .15, m, s)

def plates(b, q, rows, cols, skip=(), top='metal_black', z=ZW - .12, th=.25):
    """Floor plates laid in a four-sided bay (corners as trap() gives them), some not yet."""
    def L(p, r, u): return (p[0] + (r[0] - p[0]) * u, p[1] + (r[1] - p[1]) * u)
    def P(u, v): return L(L(q[0], q[1], u), L(q[3], q[2], u), v)
    for i in range(rows):
        for j in range(cols):
            if (i, j) in skip: continue
            u0, u1, v0, v1 = i / rows, (i + 1) / rows, j / cols, (j + 1) / cols
            b.prism(offset_poly([P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1)], .14), z - th, z, 'station_dark', top=top)

def suns(b, r0, r1, low, high, rows, most=6.0, dark=False, z=ZW, th=.16, gap=.3):
    """Solar panels in a bay that widens outward (in a side frame): rows of true rectangles, as real ones are, each row as wide as the bay is at its narrow end and cut into panels at
    most `most` long. low, high: the bay's two edges at a distance from the middle. dark: old ones, swapped for plain dark plates."""
    d = (r1 - r0 - gap * (rows - 1)) / rows
    for i in range(rows):
        x0 = r0 + i * (d + gap); x1 = x0 + d; y0, y1 = max(low(x0), low(x1)), min(high(x0), high(x1))
        if y1 - y0 < 1.2: continue
        n = max(1, math.ceil((y1 - y0) / most)); w = (y1 - y0 - gap * (n - 1)) / n
        for j in range(n): b.box((x0 + x1) / 2, y0 + w / 2 + j * (w + gap), z - th, d, w, th, 'metal_black', top='metal_black' if dark else 'solar_dark')

def cart(b, p0, p1, f):
    """A yellow work cart on a truss, f of the way along it."""
    with b.at((p0[0] + (p1[0] - p0[0]) * f, p0[1] + (p1[1] - p0[1]) * f, 0), rz=math.atan2(p1[1] - p0[1], p1[0] - p0[0])): b.box(0, 0, ZW, 2.8, 2.4, .4, 'furn_yellow', top='hazard')

HOLE, DEEP = 11.3, 9.0                                          # the opening of the landing deck: its corner radius, how deep the shaft under it is
def deck(b, ph=0.0):
    """The landing deck of Earth Station: only its edge. The game closes the opening with a field of hexagon tiles (Features/Sol/View, anchor `hatch`), and ships rise out of the lit shaft
    below it (the user's picks of 2027-01-01: loose tiles, the ripple)."""
    z = T - .4; hole = hexagon(HOLE, 0, 0, ph)
    b.ring(hexagon(13.4, 0, 0, ph), hole, T - 2.8, T - 1.5, 'station_dark')
    b.ring(hexagon(12.4, 0, 0, ph), hole, z - 1.1, z, 'station_dark', top='runway')
    o, i = hexagon(12.15, 0, 0, ph), hexagon(11.8, 0, 0, ph)
    for k in range(6): b.decal([(*o[k], z + .02), (*o[(k + 1) % 6], z + .02), (*i[(k + 1) % 6], z + .02), (*i[k], z + .02)], 'hazard', (0, 0, 1))
    for k in range(6):                                          # lamps on the edge, two to a side
        for t in (.3, .7):
            p, q = o[k], o[(k + 1) % 6]; lamp(b, (p[0] + (q[0] - p[0]) * t) * 1.012, (p[1] + (q[1] - p[1]) * t) * 1.012, z + .01, 'lamp_y', .25)
    for n in range(3):                                          # the shaft: three rings of wall under the edge
        top = T - 2.8 - n * 2.66
        b.ring(hexagon(HOLE + 1, 0, 0, ph), hexagon(HOLE + .03, 0, 0, ph), top - 2.66, top, 'metal_dark' if n % 2 else 'metal_black')
    for n in range(4):                                          # and four bars of light on each of its sides
        for k in range(6):
            a = ph + math.radians(30 + 60 * k); r = HOLE * math.cos(math.pi / 6) - .05
            with b.allow_clip(), b.at((math.cos(a) * r, math.sin(a) * r, T - 2.4 - n * 2.1), rz=a): b.box(0, 0, 0, .2, 6.5, .22, 'light_blue')
    b.prism(hexagon(HOLE + 1, 0, 0, ph), z - DEEP - 1.4, z - DEEP - .9, 'metal_black', top='deck_plate')
    b.anchor('dock', (0, 0, z)); b.anchor('hatch', (HOLE * math.cos(ph), HOLE * math.sin(ph), z))      # a corner of the opening: how large it is and how it is turned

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
        b.decal([(*P(u, v), z + .016) for u, v in ((u0, (j + .1) / cols), (u0 + .2, (j + .1) / cols), (u0 + .2, (j + .9) / cols), (u0, (j + .9) / cols))], 'station_dark', (0, 0, 1))
    stripe(b, *P(.5, .05), *P(.5, .95), z, .55, 'station_dark')
    for j in range(1, cols):
        for u0, u1 in ((.08, .44), (.56, .92)): stripe(b, *P(u0, j / cols), *P(u1, j / cols), z, .13, 'station_dark')
    for u in (.14, .86):
        for j in range(cols): stripe(b, *P(u, (j + .28) / cols), *P(u, (j + .72) / cols), z + .002, .3, 'window_glass' if LIT.random() < .3 else 'station_window')

def port(b, x=46.3):
    """A docking station (in a side frame): a stub off the tunnel and a crossbar with a collar at each end, two clamp arms and a blue lamp
    at each. A ship docks to a collar; it is not a place to park."""
    joint(b, x, 0, 1.7, 'lamp_b')
    with b.allow_clip(): tube(b, (x - 1.5, 0, ZT), (x - 5.6, 0, ZT), .9, 'station_dark', band='metal_black', every=9)      # the stub runs into the crossbar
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

# The two sports halls of Earth Station (card #504): a white skin held up by air over a rounded rectangle, half sizes a (x) and c (y).
AIR = ZT - .55; AIRH = T - AIR - .04                                # the floor under a hall, and how high its skin may stand

def airskin(b, a, c, us, vs, mat):
    """The skin over the grid lines us, vs (-1 to 1; straight in the middle, bent to the plan at the rim); mat(u, v) names a face. Every face stays under one cell, so the skin shades round (_panels). Gives back the
    point of the skin at (u, v), a little over it."""
    def at(u, v, up=0.0):
        r = max(abs(u), abs(v)); d = (abs(u) ** 5 + abs(v) ** 5) ** .2; k = 1 + (r / d - 1) * r ** 6 if d > 1e-9 else 1
        return (a * u * k, c * v * k, AIR + AIRH * max(0.0, 1 - r ** 2.6) ** .5 + up)
    ids = [[b.vert(at(u, v)) for v in vs] for u in us]; n = len(b.f)
    for i in range(len(us) - 1):
        for j in range(len(vs) - 1): b.face([ids[i][j], ids[i + 1][j], ids[i + 1][j + 1], ids[i][j + 1]], mat((us[i] + us[i + 1]) / 2, (vs[j] + vs[j + 1]) / 2))
    b.outward(n, b.T @ Vector((0, 0, AIR - 3)))
    return at

def strap(b, at, line, w, m, axis):
    """A band w wide laid over the skin along the points `line` of its grid; axis 0: it runs along x, 1: along y."""
    h = w / 2; off = (0, h) if axis == 0 else (h, 0)
    for p, q in zip(line, line[1:]):
        (x0, y0, z0), (x1, y1, z1) = at(*p, .04), at(*q, .04)
        b.decal([(x0 - off[0], y0 - off[1], z0), (x1 - off[0], y1 - off[1], z1), (x1 + off[0], y1 + off[1], z1), (x0 + off[0], y0 + off[1], z0)], m, (0, 0, 1))

def lantern(b, a, c):
    """White all over, a little brighter along its back where the light inside shows through, six dark ribs."""
    us = [-1, -.93, -.8, -.6, -.4, -.2, 0, .2, .4, .6, .8, .93, 1]; vs = [-1, -.96, -.9, -.82, -.62, -.41, -.2, 0, .2, .41, .62, .82, .9, .96, 1]
    at = airskin(b, a, c, us, vs, lambda u, v: 'air_lit' if abs(u) < .6 and abs(v) < .82 else 'air_skin')
    for k in range(6): strap(b, at, [(u, -1 + (2 * k + 1) / 6) for u in us[1:-1]], .24, 'metal_black', 0)

def tennis(b, a, c):
    """White sides and a clear back: a blue and a green tennis court under it."""
    def flat(x0, y0, x1, y1, z, m): b.decal([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], m, (0, 0, 1))
    for s, m in ((-1, 'court_blue'), (1, 'court_green')):
        y = s * c * .455; W, L, z = a * .43, c * .33, AIR + .04; t = .055
        flat(-a * .64, y - c * .425, a * .64, y + c * .425, z, m); z += .03
        for x in (-W, -W * .74, W * .74, W): flat(x - t, y - L, x + t, y + L, z, 'court_line')
        for e, w in ((L, W), (L * .52, W * .74)):
            for q in (-1, 1): flat(-w, y + q * e - t, w, y + q * e + t, z + .02, 'court_line')
        flat(-t, y - L * .52, t, y + L * .52, z + .02, 'court_line'); flat(-W * 1.12, y - .09, W * 1.12, y + .09, z + .05, 'metal_black')
    us = [-1, -.95, -.86, -.7, -.47, -.23, 0, .23, .47, .7, .86, .95, 1]; vs = [-1, -.97, -.9, -.75, -.6, -.45, -.3, -.15, 0, .15, .3, .45, .6, .75, .9, .97, 1]
    at = airskin(b, a, c, us, vs, lambda u, v: 'lab_glass' if abs(u) < .7 and abs(v) < .9 else 'air_skin')
    for x in (-.7, .7): strap(b, at, [(x, v) for v in vs if abs(v) <= .9], .13, 'hull_mid', 1)
    for y in (-.9, -.45, 0, .45, .9): strap(b, at, [(u, y) for u in us if abs(u) <= .7], .11, 'hull_mid', 0)

def link(b, x0, x1, y=0.0, w=1.7):
    """A short passage people walk through (in a side frame): it runs into what it joins at both ends, so nothing they live in floats."""
    with b.allow_clip(): b.box((x0 + x1) / 2, y, ZT - .75, x1 - x0, w, 1.35, 'station_dark', top='hull_dark')

def pipe(b, x0, x1, y, w=.5):
    """A line for fuel, air or heat (in a side frame): no people in it."""
    with b.allow_clip(): b.box((x0 + x1) / 2, y, ZW - .75, x1 - x0, w, .4, 'metal_black', top='station_hull')

WIRE = .12                                                      # a cable or a thin strut: two triangles, about a pixel wide at the widest zoom
def wire(b, x0, y0, x1, y1, z=ZW - .2):
    """Two black triangles that hold the solar panels together and bring their power in (under the panels, in the gaps between them they show)."""
    L = math.hypot(x1 - x0, y1 - y0); nx, ny = -(y1 - y0) / L * WIRE / 2, (x1 - x0) / L * WIRE / 2
    b.decal([(x0 - nx, y0 - ny, z), (x1 - nx, y1 - ny, z), (x1 + nx, y1 + ny, z), (x0 + nx, y0 + ny, z)], 'metal_black', (0, 0, 1))

def airhall(b, q, x, a, c, way, skin):
    """A sports hall in a side frame: a dark floor on the outline q, the hall (`skin`) in its middle at x, an air lock on the side (`way`) of the tunnel it is reached from."""
    with b.allow_clip():
        b.prism(q, ZT - 1.1, AIR, 'station_dark', top='station_hull', bevel=.12)
        e = q[0][0] if way < 0 else q[1][0]; b.box(e + way * .4, 0, ZT - .8, 1.4, 1.6, 1.0, 'station_dark')
        with b.at((x, 0, 0)):
            skin(b, a, c); d = way * (a + .1); b.box(d, 0, AIR - .3, 1.0, 1.5, 1.0, 'station_dark', top='hull_dark'); lamp(b, d, 0, AIR + .7, 'lamp_y', .3)

def hoop(b):
    LIT.seed(7); SOLAR = (1, 7, 12, 14, 16)                         # the sides whose bay holds solar panels
    P = math.radians(-10); GATE = 9; RI = 28.0
    Vo, Vi, Vr = ngon(18, 57, P), ngon(18, 47, P), hexagon(RI, 0, 0, math.radians(40))
    for k in range(18):
        a = P + k * TAU / 18; c, s = math.cos(a), math.sin(a); g = k in (GATE, GATE + 1); m = 'lamp_g' if k == GATE else 'lamp_r'
        if k != GATE: tunnel(b, *Vi[k], *Vi[(k + 1) % 18])
        joint(b, 47 * c, 47 * s, 2.0, m if g else 'lamp_y')
        if k in SOLAR: lattice(b, *Vo[k], *Vo[(k + 1) % 18], ZW - .01, 1.8)                          # the truss rim: only where it carries solar panels
        if k in SOLAR or (k - 1) % 18 in SOLAR:
            lattice(b, 48.6 * c, 48.6 * s, 57 * c, 57 * s, ZW, 1.6); node(b, 57 * c, 57 * s, 2.0, 'lamp_r', a, .4)
        if k in (1, 7, 12, 15, 17):                                                                  # solar wings outside the truss ring
            with b.at((0, 0, 0), rz=a):
                b.box(61, 0, ZW - .4, 6, .9, .4, 'station_dark')
                for x in (60.4, 62.8): wire(b, x, -11.6, x, 11.6)
                for y in (-10.4, -2.4, 2.4, 10.4): wire(b, 59.5, y, 63.7, y)
                for y in (-6.4, 6.4): suns(b, 59.4, 63.8, lambda x: y - 5.4, lambda x: y + 5.4, 2, 5.4, gap=.2)
    q = trap(18, 47.95, 54.7, 1.6)
    kinds = {0: 'rooms', 1: 'solar_dark', 2: 'rooms', 3: 'rooms', 4: 'rooms', 5: 'sport', 6: 'rooms', 7: 'solar_dark', 8: 'tanks', 10: 'radiator', 11: 'rooms', 12: 'solar_dark',
             13: 'rooms', 14: 'solar_dark', 15: 'rooms', 16: 'solar_dark', 17: 'rooms'}
    for k, kind in kinds.items():
        with side(b, 18, k, P):
            if kind == 'rooms':
                rooms(b, q, (4, 5, 3)[k % 3], 'station_dark' if k % 4 else 'station_dark', (.9, .7, .9, .5)[k % 4])
                for y in (-3.6, 3.6): link(b, 46.9, 48.4, y)
            elif kind == 'sport': airhall(b, trap(18, 48.1, 54.5, 1.9), 51.35, 2.95, 6.0, -1, lantern)
            elif kind == 'tanks':
                with b.allow_clip(): b.box(51.3, 0, ZW - .5, 1.2, 14, .4, 'station_dark')                                   # the cradle beam runs through the tanks
                for y in (-3.6, 3.6): pipe(b, 47.0, 49.2, y)
                for y in (-3.6, 3.6): roundtank(b, 51.3, y, ZW - 1.0, 2.7, 1.8, 'station_hull' if y < 0 else 'station_dark')
            elif kind == 'radiator':
                b.box(51.5, 0, ZW - .5, 1.1, 14, .6, 'metal_black', top='station_dark')
                for y in (-4.0, 4.0): pipe(b, 47.0, 51.2, y)
                for y in range(-6, 7, 2): b.box(51.5, y, ZW + .1, 6.0, 1.4, .1, 'metal_black', top='hull_dark')
            elif kind == 'solar_dark':
                t = math.tan(math.pi / 18)
                for y in (-5.2, -1.7, 1.7, 5.2): wire(b, 47.1, y, 55.4, y)                               # from the tunnel under the panels to the truss rim
                for x in (49.8, 52.9): wire(b, x, -7.0, x, 7.0)
                suns(b, 48.4, 54.3, lambda x: -x * t + 1.4, lambda x: x * t - 1.4, 2, 5.4)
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
    for a in (10, 70, 130, 250, 310):                                                              # from the deck into each room, and on to the tunnel hexagon
        with fr(a): link(b, 11.2, 15.2, 0, 1.9); link(b, 22.3, 23.6, 0)
    with fr(70): rooms(b, inner(), 4)
    with fr(130): rooms(b, inner(), 3, 'station_dark', .7)
    with fr(190): control(b, 18.4, 0); b.box(12.8, 0, ZT - .5, 2.2, 1.6, 1.0, 'station_dark'); b.box(23.2, 0, ZT - .5, 1.0, 1.6, 1.0, 'station_dark'); dish(b, 20.4, 7.4, ZT - 1.0, 1.5, 1.0, 'metal_black')
    with fr(250): b.prism(inner(), ZT - 1.1, ZT + .9, 'station_dark', top='station_dark', bevel=.2); b.box(18.6, 0, ZT + .9, .8, 7, .05, 'metal_black', top='station_window'); b.box(14.3, 0, ZT - 1.0, .7, 8, .9, 'station_dark')
    with fr(310): airhall(b, inner(14.9, 22.6, 2.7), 19.0, 3.35, 5.75, 1, tennis)
    with fr(10): rooms(b, inner(), 4)
    with fr(100):
        with b.allow_clip(): b.box(37.4, -3.2, ZW - .5, 13, .8, .4, 'station_dark')                                         # the cradle beam runs under and into the tanks
        for i, x in enumerate((32, 37.4, 42.8)): beam(b, x, -1.1, x, -2.4, ZW - .2, .8, .4, 'station_dark'); roundtank(b, x, -4.8, ZW - 1.0, 2.3, 1.8, ('station_hull', 'station_dark')[i % 2])
    cart(b, Vo[14], Vo[15], .5)
    deck(b, math.radians(100))

# ================================================================ Rime Station: the Sunflower (spec art/specs/station_sunflower.md)
# A tunnel ring of 24 sides filled with one disc of solar cells round a small deck; homes, halls and radiators hang outside the ring.
def cells(b, n, r0, r1, dark=False, lo=.35, hi=.35, slot=0.0, gate=0):
    """A sector of the solar disc (in a side frame): three rows of panels on a dark sheet; an old one was swapped for plain dark plates. lo, hi: the gap at
    its two edges; slot: half the width of a gap along its middle, for a tunnel; gate: this many degrees
    past the way in, whose side it follows, 12.5 wide."""
    t = math.tan(math.pi / n); g = math.radians(abs(gate))
    way = lambda x: max(-x * t + .35, 6.25 / math.cos(g) - x * math.tan(g))
    low = way if gate > 0 else lambda x: -x * t + lo
    high = (lambda x: -way(x)) if gate < 0 else lambda x: x * t - hi
    for y0, y1 in ((low, lambda x: -slot), (lambda x: slot, high)) if slot else ((low, high),):
        b.prism([(r0, y0(r0)), (r1, y0(r1)), (r1, y1(r1)), (r0, y1(r0))], ZW - .3, ZW - .2, 'metal_black')          # the sheet that carries them
        suns(b, r0 + .15, r1 - .15, lambda x: y0(x) + .1, lambda x: y1(x) - .1, 3, 5.6, dark, ZW - .04)

def garden(b, q): b.prism(q, ZT - 1.0, ZT + .8, 'window_glass', top='lab_leaf', inset=.9)

def cellhall(b, n):
    """A charging hall (in a side frame): a dark hall with a skylight, and a rack of fuel cells outside, the full ones glow."""
    b.prism(trap(n, 59.4, 64.2, 1.0), ZT - 1.1, ZT + .6, 'station_dark', top='station_dark', bevel=.2)
    dashes(b, 61.8, -5, 61.8, 5, ZT + .6, 5, .7, 'station_window', .7, .2)
    b.box(66.9, 0, ZW - .8, 4.4, 12.6, .25, 'metal_black')
    for k in range(5):
        y = -5 + 2.5 * k; full = LIT.random() < .6
        b.box(66.9, y, ZW - .55, 3.4, 1.7, .75, 'station_dark', top='core_glow' if full else 'metal_dark')
        for x in (65.9, 67.9): b.box(x, y, ZW + .2, .3, 1.8, .06, 'metal_black')

def sunflower(b):
    LIT.seed(4); n, R = 24, 58.0; P = math.radians(-7.5); GATE = 11
    V = ngon(n, R, P)
    for k in range(n):
        if k != GATE: tunnel(b, *V[k], *V[(k + 1) % n])
        joint(b, *V[k], 1.9, {GATE: 'lamp_g', GATE + 1: 'lamp_r'}.get(k, 'lamp_y'))
    # the disc: three rings of cells, open toward the gate, on three hoops tied to the tunnel ring
    old = {(1, 5), (1, 17), (2, 2), (2, 9), (2, 20), (0, 9)}
    for i, (r0, r1, m) in enumerate(((17.4, 25.5, 12), (26.5, 36.5, 24), (37.5, 47.5, 24))):
        for k in range(m):
            a = 360 / m * (k + .5) - (7.5 if m == 24 else 0)
            off = (a - 165 + 180) % 360 - 180; gate = off if abs(off) < 540 / m else 0
            if abs(off) < 1: continue                                                                   # the way in
            cut = [a / 15 % 24 - q for q in (0, 6, 18)]                                                 # 0: a tunnel over the middle; 1, -1, 23: along an edge
            with b.at((0, 0, 0), rz=math.radians(a)):
                if m == 24: cells(b, m, r0, r1, (i, k) in old, slot=1.35 if 0 in cut else 0, gate=gate)
                else: cells(b, m, r0, r1, (i, k) in old, lo=1.4 if 1 in cut else .35, hi=1.4 if -1 in cut or 23 in cut else .35, gate=gate)
    for r in (16.6, 26, 37, 48.2):
        W = ngon(n, r, P)
        for k in range(n):
            if k == GATE or r < 27 and k in (GATE - 1, GATE + 1): continue
            p, q = W[k], W[(k + 1) % n]
            if r == 37 and k in (GATE - 1, GATE + 1):                                                    # its end stays out of the way in
                f = .16; p, q = (p, (q[0] + (p[0] - q[0]) * f, q[1] + (p[1] - q[1]) * f)) if k < GATE else ((p[0] + (q[0] - p[0]) * f, p[1] + (q[1] - p[1]) * f), q)
            if k in (0, 6, 18):                                                                          # open where a tunnel crosses
                h = .5 - 1.3 / math.dist(p, q)
                for u, v in ((p, q), (q, p)): beam(b, *u, u[0] + (v[0] - u[0]) * h, u[1] + (v[1] - u[1]) * h, ZW - .1, .5, .4, 'metal_dark')
            else: beam(b, *p, *q, ZW - .1, .5, .4, 'metal_dark')
    for k in range(n):
        if k in (0, 6, 18): continue
        a = P + k * TAU / n
        if k % 2 or k == 12: lattice(b, 48.5 * math.cos(a), 48.5 * math.sin(a), 56.3 * math.cos(a), 56.3 * math.sin(a), ZW, 1.1)
    # three tunnels over the disc to the deck; the control room sits on the one from the east
    for a in (0, 90, 270):
        c, s_ = math.cos(math.radians(a)), math.sin(math.radians(a))
        tunnel(b, 8.2 * c, 8.2 * s_, (R - .5) * c, (R - .5) * s_, 1.5); joint(b, (R - .4) * c, (R - .4) * s_, 1.7)
    # the cleaners' gantry: a bridge across the cells on two hoops, its cart on it
    ga = math.radians(-37.5); c, s_ = math.cos(ga), math.sin(ga)
    lattice(b, 26 * c, 26 * s_, 48.2 * c, 48.2 * s_, ZW + .35, 1.5); cart(b, (26 * c, 26 * s_), (48.2 * c, 48.2 * s_), .62)
    b.prism(hexagon(10.6), T - 2.8, T - 1.5, 'station_dark'); dock(b, hexagon(9.6), z=T - .4, lamps=2.6)
    for k in range(n):
        with side(b, n, k, P):
            if k not in (GATE, 10, 12, 13, 16):                                                          # the passage from the tunnel into the room (a radiator: its pipe)
                w = 1.0 if k in (4, 7, 17, 22) else 2.0
                with b.allow_clip(): b.box(59.3, 0, ZT - .8, 1.8, w, .8, 'station_dark')
            if k in (0, 1, 2, 5, 6, 18, 19, 21, 23): rooms(b, trap(n, 59.6, 66.4, 1.2), (4, 5, 4)[k % 3], h=(.9, .6)[k % 2])
            elif k in (3, 20): garden(b, trap(n, 59.8, 66.2, 1.6))
            elif k in (8, 9, 14, 15): cellhall(b, n)
            elif k in (4, 7, 17, 22):                                                                    # radiators: charging makes heat
                b.box(61, 0, ZW - .5, 3.6, 1.0, .4, 'station_dark'); b.box(66, 0, ZW - .5, 8, 13, .3, 'station_dark')
                for y in range(-6, 7, 2): b.box(66, y, ZW - .2, 8, 1.3, .1, 'metal_black', top='hull_dark')
            elif k == 13:                                                                                # the control room looks at the gate
                control(b, 65, 0); b.box(59.6, 0, ZT - .5, 1.6, 1.6, 1.0, 'station_dark')
                dish(b, 62, 6.2, ZT - 1.0, 1.6, 1.0, 'metal_black'); b.box(60, 5.6, ZT - .6, 2.4, .5, .4, 'station_dark')
            if k in (3, 20, 5):                                                                          # water and air, inside the ring beside the gardens
                with b.allow_clip(): b.box(53.6, 0, ZW - .5, 1.0, 9, .4, 'station_dark')
                b.box(55.6, 0, ZW - .5, 3.0, .7, .4, 'station_dark')
                for y in (-2.6, 2.6): roundtank(b, 53.6, y, ZW - 1.0, 2.1, 1.7, 'station_hull' if y < 0 else 'station_dark')
            if k in (10, 12, 16):
                with b.at((2 * R + .3, 0, 0), rz=math.pi): port(b, R + .5)

# ================================================================ Adit Station: the Miners' Town (spec art/specs/station_town.md)
# The tunnel ring is a street of 28 sides with homes on both sides of it and a roof of solar panels all round; the landing deck and the ore yard are its square.
def ore(b, x, y, m, seed, low='mod_laser'):
    """An open bin with a heap of ore: a dark tub, the heap in three broken steps."""
    rnd = random.Random(seed)
    b.prism(ngon(8, 3.1, math.pi / 8, x, y), ZW - .9, ZW - .25, 'station_dark', top='metal_black')
    for r, z0, z1 in ((2.6, .25, .02), (1.75, .02, -.24), (.95, -.24, -.45)):
        q = [(x + (r * rnd.uniform(.8, 1.06)) * math.cos(t), y + (r * rnd.uniform(.8, 1.06)) * math.sin(t)) for t in (TAU * (k + rnd.uniform(-.2, .2)) / 9 for k in range(9))]
        b.prism(q, ZW - z0, ZW - z1, low, top=m if r < 2 else low, bevel=.12)

def town(b):
    LIT.seed(8); n, R = 28, 50.0; P = math.radians(-180 / 28); GATE = 20; PORTS = (3, 10, 17, 24)
    t = math.tan(math.pi / n); V = ngon(n, R, P)
    for k in range(n):
        if k != GATE: tunnel(b, *V[k], *V[(k + 1) % n])
        joint(b, *V[k], 1.7, {GATE: 'lamp_g', GATE + 1: 'lamp_r'}.get(k, 'lamp_y'))
        if k % 2 and k != GATE + 1:                                                                  # a truss between two homes carries the solar roof
            a = P + k * TAU / n; c, s = math.cos(a), math.sin(a); lattice(b, 51.8 * c, 51.8 * s, 60.4 * c, 60.4 * s, ZW - .05, .9)
    old = {(4, 1), (9, 0), (13, 1), (23, 1), (26, 0)}
    for k in range(n):
        if k == GATE: continue
        with side(b, n, k, P):
            def way(x0, x1, w=2.0):                                                                  # the door from the street
                with b.allow_clip(): b.box((x0 + x1) / 2, 0, ZT - .8, x1 - x0, w, .8, 'station_dark')
            # outside the street
            if k in PORTS:                                                                           # behind a docking station: radiators
                way(50.4, 53.0, 1.0); b.box(56, 0, ZW - .5, 7.0, .9, .4, 'station_dark')
                for y in range(-4, 5, 2): b.box(56.4, y, ZW - .1, 5.4, 1.3, .1, 'metal_black', top='hull_dark')
            else:
                way(50.4, 52.0)
                if k in (0, 6, 14, 25):                                                              # gardens under glass, a path along the middle
                    b.prism(trap(n, 51.6, 58.6, 1.0), ZT - 1.0, ZT + .8, 'window_glass', top='lab_leaf', inset=.9); stripe(b, 55.1, -3.2, 55.1, 3.2, ZT + .8, .4, 'station_dark')
                else: rooms(b, trap(n, 51.6, 58.6, .7), 3, h=(.9, .6, .75)[k % 3])
            # inside the street: the sides next to a docking station stay empty, ships dock there
            q = trap(n, 41.6, 48.0, .7)
            if k in (5, 6, 8, 15, 27): way(47.8, 49.2); rooms(b, q, 3, h=(.6, .9)[k % 2])
            elif k == 7:                                                                             # the crusher hall: the ore comes in on a belt
                way(47.8, 49.2); b.prism(q, ZT - 1.1, ZT + 1.0, 'station_dark', top='station_hull', bevel=.2)
                b.box(44.8, 0, ZT + 1.0, 4.6, 1.5, .1, 'metal_black', top='station_dark'); b.box(44.8, 0, ZT + 1.1, 3.8, .5, .04, 'metal_black', top='station_window')
                for y in (-2.7, 2.7): b.prism(ngon(8, .9, 0, 45.6, y), ZT + 1.0, ZT + 1.18, 'metal_black', top='metal_dark')
            elif k == 14:                                                                            # the town hall: one long skylight
                way(47.8, 49.2); b.prism(q, ZT - 1.1, ZT + 1.0, 'station_dark', top='station_hull', bevel=.2)
                b.box(44.8, 0, ZT + 1.0, 1.3, 6.4, .08, 'metal_black', top='station_window'); stripe(b, 42.7, -2.8, 42.7, 2.8, ZT + 1.0, .3, 'station_dark'); stripe(b, 46.9, -3, 46.9, 3, ZT + 1.0, .3, 'station_dark')
            elif k == 0:                                                                             # the ball court under glass
                way(47.8, 49.2); b.prism(trap(n, 40.4, 48.0, .6), ZT - 1.0, ZT + .7, 'window_glass', top='metal_dark', inset=.7); z = ZT + .7
                for x in (42.0, 46.4): stripe(b, x, -2.9, x, 2.9, z, .16, 'station_hull')
                for y in (-2.9, 2.9): stripe(b, 42.0, y, 46.4, y, z, .16, 'station_hull')
                stripe(b, 42.0, 0, 46.4, 0, z, .16, 'station_hull'); ringmark(b, ngon(10, 1.0, 0, 44.2, 0), ngon(10, .84, 0, 44.2, 0), z, 'station_hull')
            elif k in (13, 21):                                                                   # water and air
                way(46.6, 49.2, .9)
                with b.allow_clip(): b.box(45.0, 0, ZW - .5, 1.0, 9, .4, 'station_dark')
                for y in (-2.6, 2.6): roundtank(b, 45.0, y, ZW - 1.0, 2.1, 1.7, 'station_hull' if y < 0 else 'station_dark')
            elif k == 22:                                                                            # the control room looks at the gate
                control(b, 41.6, 0); b.box(47.9, 0, ZT - .5, 2.0, 1.6, 1.0, 'station_dark')
            if k in PORTS: port(b, R - .6)
            # the solar roof
            for j, (x0, x1) in enumerate(((61.2, 67.1), (67.4, 73.5))): 
                b.prism(trap(n, x0, x1, .35), ZW - .26, ZW - .16, 'metal_black'); suns(b, x0 + .1, x1 - .1, lambda x: -x * t + .45, lambda x: x * t - .45, 2, 7.0, (k, j) in old)
            beam(b, 60.4, -60 * t, 60.4, 60 * t, ZW - .05, .7, .4, 'metal_dark')
    # the square: the landing deck, three tunnels to the street
    for v in (2, 12, 26):
        a = 360 / n * (v - .5)
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); tunnel(b, 7.6 * c, 7.6 * s, (R - .5) * c, (R - .5) * s, 1.5)
        with b.allow_clip(): b.box(8.9 * c, 8.9 * s, ZT - 1.0, 1.8, 1.8, .9, 'station_dark')
    b.prism(hexagon(10.6), T - 2.8, T - 1.5, 'station_dark'); dock(b, hexagon(9.6), z=T - .4, lamps=2.6)
    # the ore yard, what the town lives from: four bins of iron and cobalt under a gantry, containers, the belt to the crusher
    with b.at((0, 0, 0), rz=math.pi / 2):
        b.box(25.6, 0, ZW - 1.15, 14, 27, .25, 'station_dark', top='runway')
        for i, (x, y, m) in enumerate(((22.4, -8.8, 'trim_orange'), (22.4, -1.6, 'trim_orange'), (28.8, -8.8, 'mod_defense'), (28.8, -1.6, 'trim_orange'))): ore(b, x, y, m, 11 + i, 'tile_engine' if m == 'mod_defense' else 'mod_laser')
        for i in range(3):                                                                           # containers, ready to be shipped
            for j in range(4):
                if (i, j) in ((0, 3), (2, 0)): continue
                b.box(21.4 + j * 2.9, 5.6 + i * 2.5, ZW - .9, 2.6, 1.7, (.9, .55, .75)[(i + 2 * j) % 3], ('hull_dark', 'mod_laser', 'metal_dark', 'tile_engine')[(2 * i + j) % 4])
        for x in (18.9, 32.3): beam(b, x, -13.2, x, 13.2, ZW + .1, .6, .5, 'metal_black'); stripe(b, x, -13, x, 13, ZW + .1, .16, 'furn_yellow')
        lattice(b, 18.9, -5.2, 32.3, -5.2, ZW + .55, 1.3); cart(b, (18.9, -5.2), (32.3, -5.2), .72)
        lattice(b, 9.0, 0, 18.7, 0, ZW - .3, 1.5)
        b.box(37.0, 0, ZW - .55, 9.0, 1.7, .4, 'metal_black', top='metal_dark')                      # the belt, a few lumps on their way
        for sy in (-1, 1): b.box(37.0, sy * 1.0, ZW - .5, 9.0, .22, .5, 'station_dark')
        for x, m in ((34.2, 'trim_orange'), (36.1, 'mod_defense'), (38.3, 'trim_orange'), (40.2, 'trim_orange')): b.prism(ngon(6, .5, x, x, (x % 1) - .5), ZW - .15, ZW + .1, m, bevel=.12)
        for x, y in ((19.6, -13), (19.6, 13), (31.6, -13), (31.6, 13)): lamp(b, x, y, ZW - .9, 'lamp_y', .4)

# ================================================================ Riddle Station: the Mast (spec art/specs/station_mast.md)
# A long truss with twelve solar wings through a tunnel ring of 18 sides: the relay with its great dish, and the rescue post with its hospital.
def wing(b, x, y0, y1):
    """A solar wing beside the truss: cells in frames on a spar, tied to it by a short arm."""
    sy = 1 if y1 > 0 else -1; m = (y1 - y0) / 5
    b.box(x, (y0 + y1) / 2, ZW - .45, .6, abs(y1 - y0), .25, 'metal_dark'); b.box(x, sy * (abs(y0) + 1.0) / 2, ZW - .45, .5, abs(y0) - 1.0, .22, 'metal_black')
    for i in (-1, 1):
        for j in range(5): b.box(x + i * 2.35, y0 + (j + .5) * m, ZW - .16, 4.45, abs(m) - .25, .16, 'metal_black', top='metal_black' if LIT.random() < .06 else 'solar_dark')

def mast(b):
    LIT.seed(6); n, R = 18, 41.0; GATE = 13; V = ngon(n, R); r = R * math.cos(math.pi / n)
    for k in range(n):
        if k != GATE: tunnel(b, *V[k], *V[(k + 1) % n])
        joint(b, *V[k], 1.9, {GATE: 'lamp_g', GATE + 1: 'lamp_r'}.get(k, 'lamp_y'))
    # the mast: a truss from tip to tip, in the middle it carries the deck
    for s in (-1, 1):
        lattice(b, s * 9.6, 0, s * 39.2, 0, ZW, 2.4); lattice(b, s * 42.8, 0, s * 74, 0, ZW, 2.4)
        for x in (49.7, 60.7, 71.7):
            for t in (-1, 1): wing(b, s * x, t * 3.2, t * 33)
            node(b, s * x, 0, 1.8, 'lamp_r')
        for x in (18, 26):                                                                           # the batteries hang on the truss, radiators beside them
            b.box(s * x, 0, ZW + .02, 4.6, 1.7, .5, 'station_dark', top='metal_dark'); b.box(s * x, 0, ZW + .52, 3.0, .3, .04, 'metal_black', top='core_glow')
        for y in (-3.4, 3.4):
            for x in (15.4, 17, 18.6, 25.4, 27, 28.6): b.box(s * x, y, ZW - .2, 1.2, 4.0, .12, 'metal_black', top='hull_dark')
    # three tunnels to the deck; the control room sits on the one toward the dish
    with b.at((0, 0, 0), rz=math.pi / 2):
        joint(b, r, 0, 1.9, 'lamp_y'); tunnel(b, 27.8, 0, r, 0, 1.6); tunnel(b, 7.8, 0, 18.7, 0, 1.5); control(b, 23.4, 0)
        with b.allow_clip():                                                                         # its doors: the tunnels end in them
            for x in (17.8, 29.2): b.box(x, 0, ZT - .5, 2.2, 1.6, .9, 'station_dark')
    for v in (11, 16):
        a = TAU * v / n; c, s = math.cos(a), math.sin(a); tunnel(b, 7.6 * c, 7.6 * s, (R - .4) * c, (R - .4) * s, 1.6)
    for a in (90, 220, 320):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        with b.allow_clip(), b.at((8.9 * c, 8.9 * s, 0), rz=math.radians(a)): b.box(0, 0, ZT - 1.0, 1.9, 1.8, .9, 'station_dark')
    b.prism(hexagon(10.6), T - 2.8, T - 1.5, 'station_dark'); dock(b, hexagon(9.6), z=T - .4, lamps=2.6)
    q = trap(n, 31.6, 38.9, 1.8)
    for k in range(n):
        with side(b, n, k):
            if k in (0, 1, 2, 3, 5, 6, 7, 8, 9, 10, 12, 14, 16, 17):                                 # the door from the ring into the room
                with b.allow_clip(): b.box(r - 1.2, 0, ZT - .8, 1.6, .9 if k in (12, 14) else 2.0, .8, 'station_dark')
            if k in (1, 2, 3, 5, 6, 7, 10, 16): rooms(b, q, 3, h=(.9, .6, .75)[k % 3])
            elif k in (0, 8): b.prism(q, ZT - 1.0, ZT + .8, 'window_glass', top='lab_leaf', inset=.9); stripe(b, 35.2, -2.6, 35.2, 2.6, ZT + .8, .4, 'station_dark')
            elif k == 9:                                                                             # the hospital: a lit cross on a dark roof
                b.prism(q, ZT - 1.1, ZT + 1.0, 'station_dark', top='station_dark', bevel=.2)
                for w, h in ((4.4, 1.3), (1.3, 4.4)): b.decal([(35.3 - w / 2, -h / 2, ZT + 1.02 + w * .001), (35.3 + w / 2, -h / 2, ZT + 1.02 + w * .001), (35.3 + w / 2, h / 2, ZT + 1.02 + w * .001), (35.3 - w / 2, h / 2, ZT + 1.02 + w * .001)], 'station_window', (0, 0, 1))
            elif k == 17:                                                                            # the rescue hall: yellow stripes on its doors toward the deck
                b.prism(q, ZT - 1.1, ZT + 1.0, 'station_dark', top='station_hull', bevel=.2); z = ZT + 1.0
                for y in (-1.7, 1.7): stripe(b, 36.0, y - 1.1, 36.0, y + 1.1, z, 3.0, 'station_dark')
                for y in (-2.4, -1.2, 0, 1.2, 2.4): stripe(b, 32.5, y - .35, 33.4, y + .35, z, .4, 'hazard')
            elif k in (12, 14):                                                                      # water and air
                with b.allow_clip(): b.box(35.4, 0, ZW - .5, 1.0, 8.4, .4, 'station_dark')
                b.box(37.4, 0, ZW - .5, 3.4, .7, .4, 'station_dark')
                for y in (-2.5, 2.5): roundtank(b, 35.4, y, ZW - 1.0, 2.0, 1.7, 'station_hull' if y < 0 else 'station_dark')
            if k in (11, 12, 14, 15):                                                                # docking stations outside, a little apart
                with b.at((2 * r + .6, {11: -1.2, 12: 1.2, 14: -1.2, 15: 1.2}[k], 0), rz=math.pi): port(b, r + .5)
    # the relay: a great dish and two small ones on the side away from the gate
    with b.at((0, 0, 0), rz=math.pi / 2):
        with b.allow_clip(): b.box(r + 3.6, 0, ZT - 1.0, 5.6, 2.4, .9, 'station_dark')
    dish(b, 0, 59.4, ZT - 1.2, 13.0, 2.0); b.prism(ngon(12, 3.4, 0, 0, 59.4), ZT - 1.6, ZT - 1.2, 'station_dark')
    beam(b, 0, r + 5.5, 0, 57, ZT - 1.25, 1.6, .5, 'station_dark')
    for sx in (-1, 1):
        x, y = V[4 if sx > 0 else 5][0] * 2.6, 51.0
        with b.allow_clip(): beam(b, *V[4 if sx > 0 else 5], x, y, ZT - .95, .9, .5, 'station_dark')
        dish(b, x, y, ZT - 1.0, 5.0, 1.4)
def _mast(b):
    with b.at(rz=-math.pi / 2): mast(b)                         # turned half round in the game: so the gate faces east, where ships arrive

# ================================================================ Stile Station: the Gatehouse (spec art/specs/station_gate.md)
# Two long walls with a lane between them, every ship that crosses the border flies through: the border guard lives in the west wall, the families in the east wall.
def quad(w, h): return [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]

def solar(b, x, y, w, h, nx, ny):
    """A field of solar cells on a spar, some swapped for plain dark ones."""
    dx, dy = w / nx, h / ny
    for i in range(nx):
        for j in range(ny): b.box(x - w / 2 + (i + .5) * dx, y - h / 2 + (j + .5) * dy, ZW - .16, dx - .25, dy - .25, .16, 'metal_black', top='metal_black' if LIT.random() < .06 else 'solar_dark')
    b.box(x, y, ZW - .45, w, .6, .25, 'metal_dark')

def gatehouse(b):
    LIT.seed(3); ys = [-60 + 15 * i for i in range(9)]; X = 24
    WEST = ('rooms', 'guard', 'impound', 'rooms', 'cells', 'rooms', 'tanks', 'rooms')               # south to north, as drawn
    EAST = ('rooms', 'garden', 'rooms', 'school', 'rooms', 'market', 'garden', 'rooms')
    OUT = {-1: ('solar', 'solar', '', 'solar', 'fins', 'solar', 'dish', 'solar'), 1: ('solar', 'fins', 'solar', 'solar', 'solar', 'solar', 'fins', 'solar')}
    for s, plan in ((-1, WEST), (1, EAST)):
        go = 'lamp_g' if s > 0 else 'lamp_r'
        for i in range(8): tunnel(b, s * X, ys[i], s * X, ys[i + 1])
        for i in range(1, 8): joint(b, s * X, ys[i], 1.7, 'lamp_y')
        for i, kind in enumerate(plan):
            y = ys[i] + 7.5
            if kind not in ('impound', 'tanks'):
                with b.allow_clip(): b.box(s * (X + 1.9), y, ZT - .8, 2.4, 2.0, .8, 'station_dark')           # the door from the corridor
            with b.at((s * 30.7, y, 0), rz=math.pi if s < 0 and kind in ('impound', 'tanks') else 0):
                if kind == 'rooms': rooms(b, quad(7.4, 12.6), 4, h=(.9, .6, .75)[i % 3])
                elif kind == 'garden': b.prism(quad(7.4, 12.4), ZT - 1.0, ZT + .8, 'window_glass', top='lab_leaf', inset=.8); stripe(b, 0, -4.2, 0, 4.2, ZT + .8, .4, 'station_dark')
                elif kind == 'guard':                                                                # the guard hall: yellow stripes at its doors to the lane
                    b.prism(quad(7.4, 13), ZT - 1.1, ZT + 1.0, 'station_dark', top='station_dark', bevel=.2); b.box(.9, 0, ZT + 1.0, .9, 9, .08, 'metal_black', top='station_window')
                    for k in range(7): stripe(b, 2.0, -4.5 + 1.5 * k - .4, 3.0, -4.5 + 1.5 * k + .4, ZT + 1.0, .45, 'hazard')
                elif kind == 'cells':                                                                # where smugglers wait: small windows, a yard under a grating
                    b.prism(quad(7.4, 12.6), ZT - 1.1, ZT + .6, 'station_dark', top='station_dark', bevel=.2)
                    for k in range(6): stripe(b, -2.4, -5.0 + 2 * k - .3, -2.4, -5.0 + 2 * k + .3, ZT + .6, .3, 'station_window')
                    b.box(1.0, 0, ZT + .6, 3.6, 8, .05, 'metal_black', top='runway')
                    for k in range(5): b.box(1.0, -3.2 + 1.6 * k, ZT + .65, 3.6, .18, .08, 'metal_dark')
                elif kind == 'school': b.prism(quad(7.4, 13), ZT - 1.1, ZT + 1.0, 'station_dark', top='station_hull', bevel=.2); [b.box(0, y0, ZT + 1.0, 4.6, 1.1, .08, 'metal_black', top='station_window') for y0 in (-4, 0, 4)]
                elif kind == 'market':                                                               # the market hall: a long skylight, awnings in two colours
                    b.prism(quad(7.4, 13), ZT - 1.1, ZT + 1.0, 'station_dark', top='station_hull', bevel=.2); b.box(0, 0, ZT + 1.0, 1.0, 10.4, .08, 'metal_black', top='station_window')
                    for sx in (-1, 1):
                        for k in range(6): b.box(sx * 2.0, -4.75 + 1.9 * k, ZT + 1.0, 1.7, 1.3, .1, ('trim_orange', 'station_dark', 'mod_defense')[(k + (sx > 0)) % 3])
                elif kind == 'impound':                                                              # what the guard took: a yard of containers under a yellow cart
                    b.box(4.2, 0, ZW - 1.15, 18, 13.4, .25, 'station_dark', top='runway')
                    for k in range(5):
                        for j in range(4):
                            if (k * 3 + j * 5) % 7 in (0, 3): continue
                            b.box(-2.4 + k * 3.2, -4.6 + j * 3.0, ZW - .9, 2.7, 1.8, (.9, .55, .75)[(k + 2 * j) % 3], ('hull_dark', 'mod_laser', 'metal_dark', 'tile_engine')[(2 * k + j) % 4])
                    for y0 in (-6.5, 6.5): beam(b, -4.6, y0, 13, y0, ZW + .1, .5, .5, 'metal_black')
                    lattice(b, 6.6, -6.5, 6.6, 6.5, ZW + .55, 1.3); cart(b, (6.6, -6.5), (6.6, 6.5), .3)
                    with b.allow_clip(): b.box(-5.6, 0, ZW - .9, 2.4, 2.0, .7, 'station_dark')
                else:                                                                                # water and air
                    b.box(-3.0, 0, ZW - .5, 6.4, .8, .4, 'station_dark')
                    with b.allow_clip(): b.box(.4, 0, ZW - .5, 1.0, 9, .4, 'station_dark')
                    for y0 in (-2.9, 2.9): roundtank(b, .4, y0, ZW - 1.0, 2.4, 1.7, 'station_hull' if y0 < 0 else 'station_dark')
            out = OUT[s][i]
            if out == 'solar': beam(b, s * 35.3, ys[i] + .4, s * 35.3, ys[i + 1] - .4, ZW - .05, .6, .4, 'metal_dark'); solar(b, s * 42.4, y, 12.8, 14.2, 2, 3)
            elif out == 'fins':
                b.box(s * 39.4, y, ZW - .5, 9.4, .9, .3, 'station_dark')
                for k in range(6): b.box(s * 41.2, y - 5 + 2 * k, ZW - .2, 8.6, 1.35, .12, 'metal_black', top='hull_dark')
            elif out == 'dish': beam(b, s * 34.0, y, s * 38, y, ZW - .5, .9, .4, 'station_dark'); dish(b, s * 43, y, ZT - 1.0, 5.4, 1.4)
        for e in (-1, 1):                                                                            # docking stations at the ends of the walls
            with b.at((s * X, e * 60, 0), rz=-e * math.pi / 2): port(b, 0)
        for i in (1, 3, 5, 7):                                                                       # the lights of the lane: green on the right, red on the left
            lattice(b, s * 22.2, ys[i], s * 18.0, ys[i], ZW, 1.2); node(b, s * 17.0, ys[i], 1.5, go, s=.7)
        for y0, y1 in ((-58, -34.2), (-25.8, -2.2), (2.2, 27.8), (32.2, 58)):                          # a rail of small lights along the wall
            beam(b, s * 21.6, y0, s * 21.6, y1, ZW - .5, .35, .3, 'metal_black')
            for k in range(int((y1 - y0) / 3.4) + 1):
                y = y0 + .6 + 3.4 * k
                if y < y1 and min(abs(y - ys[i]) for i in (1, 3, 5, 7)) > 1.0: lamp(b, s * 21.6, y, ZW - .5, go, .45)
        with b.allow_clip(): b.box(s * 9.6, 0, ZT - 1.0, 1.9, 1.8, .9, 'station_dark')
        tunnel(b, s * 8.2, 0, s * 23.9, 0, 1.6)
    b.prism(hexagon(10.6), T - 2.8, T - 1.5, 'station_dark'); dock(b, hexagon(9.6), z=T - .4, lamps=2.6)
    for s in (-1, 1): lattice(b, s * 6.0, 30, s * 22.3, 30, ZW, 2.2)                                 # the bridge with the control room looks down the lane
    control(b, 0, 30)
    for y in (-32.4, -27.6): lattice(b, -22.3, y, 22.3, y, ZW, 1.5); beam(b, -15, y + (1.2 if y > -30 else -1.2), 15, y + (1.2 if y > -30 else -1.2), ZW + .05, .35, .4, 'furn_yellow')
    for k in range(9): b.box(-14 + 3.5 * k, -30, ZW - .3, 1.3, 3.2, .25, 'metal_black', top='metal_dark'); lamp(b, -14 + 3.5 * k, -30, ZW - .05, 'lamp_b', .6)       # the scanner: every hold is looked into here

# ================================================================ Harrow Station: the Snail (spec art/specs/station_snail.md)
# One corridor that has wound outward for a hundred years: dark old homes round the deck, new ones with solar cells outside, bare ribs at the end, where the next stretch is being built.
def _coil(deg):
    """How far from the middle the corridor is after so many degrees."""
    t = deg / 360; return 17.0 + 17.6 * t + 2.2 * t * t

def snail(b):
    LIT.seed(29); pts, a = [], 0.0
    while a < 830:
        r = _coil(a); pts.append((r * math.cos(math.radians(a)), r * math.sin(math.radians(a)))); a += math.degrees(12.6 / r)
    NEW = 4; N = len(pts) - 1 - NEW                                                                  # the last sides are not finished
    KIND = {0: 'hall', 3: 'garden', 6: 'tanks', 8: 'school', 11: 'garden', 13: 'bins', 14: 'bins', 17: 'market', 20: 'garden', 22: 'port', 25: 'works', 28: 'port', 30: 'garden', 32: 'control', 34: 'port'}
    for i in range(N):
        (x0, y0), (x1, y1) = pts[i], pts[i + 1]; L = math.dist(pts[i], pts[i + 1]); old = i < 10
        tunnel(b, x0, y0, x1, y1, 1.6, 'station_dark' if old else 'hull_dark'); kind = KIND.get(i, 'rooms')
        with b.at(((x0 + x1) / 2, (y0 + y1) / 2, 0), rz=math.atan2(y1 - y0, x1 - x0) - math.pi / 2):    # +x points outward
            if kind != 'port':
                with b.allow_clip(): b.box(1.9, 0, ZT - .8, 2.3, .9 if kind == 'tanks' else 2.0, .8, 'station_dark')
            with b.at((6.3, 0, 0)):
                w, h = 7.0, L - .5
                if kind == 'rooms': _oldrooms(b, w, h, i) if old else rooms(b, quad(w, h), 3, h=(.9, .6, .75)[i % 3])
                elif kind == 'garden': b.prism(quad(w, h), ZT - 1.0, ZT + .8, 'window_glass', top='lab_leaf', inset=.8); stripe(b, 0, -h / 2 + 1.6, 0, h / 2 - 1.6, ZT + .8, .4, 'station_dark')
                elif kind == 'tanks':
                    b.box(-2.0, 0, ZW - .5, 4.0, .8, .4, 'station_dark')
                    with b.allow_clip(): b.box(.2, 0, ZW - .5, 1.0, 8.6, .4, 'station_dark')
                    for y in (-2.7, 2.7): roundtank(b, .2, y, ZW - 1.0, 2.2, 1.7, 'station_hull' if y < 0 else 'station_dark')
                elif kind == 'bins':                                                                 # the four crews bring iron and rose quartz
                    b.box(.2, 0, ZW - 1.15, 7.4, h, .25, 'station_dark', top='runway'); stripe(b, 3.6, -h / 2 + .4, 3.6, h / 2 - .4, ZW - .9, .22, 'hazard')
                    for y, (m, low) in ((-3.1, ('trim_orange', 'mod_laser')), (3.1, ('mod_boost', 'hull_dark'))): ore(b, 0, y if i % 2 else -y, m, 40 + i + int(y), low)
                elif kind == 'control': control(b, 2.0, 0)
                elif kind != 'port':
                    b.prism(quad(w, h), ZT - 1.1, ZT + 1.0, 'station_dark', top='station_dark' if kind == 'hall' else 'station_hull', bevel=.2); z = ZT + 1.0
                    if kind == 'hall': ringmark(b, ngon(12, 2.9), ngon(12, 2.6), z, 'station_window'); b.box(0, 0, z, .9, .9, .08, 'metal_black', top='station_window')     # the founders' hall
                    elif kind == 'school': [b.box(0, y, z, 4.4, 1.0, .08, 'metal_black', top='station_window') for y in (-3.6, 0, 3.6)]
                    elif kind == 'market':
                        b.box(0, 0, z, .9, h - 2.6, .08, 'metal_black', top='station_window')
                        for sx in (-1, 1):
                            for k in range(5): b.box(sx * 1.9, -3.8 + 1.9 * k, z, 1.6, 1.3, .1, ('trim_orange', 'station_dark', 'mod_defense')[(k + (sx > 0)) % 3])
                    elif kind == 'works':                                                            # the workshop: yellow marks at its doors
                        b.box(-.8, 0, z, 1.1, h - 3, .08, 'metal_black', top='station_window')
                        for k in range(6): stripe(b, 1.9, -4 + 1.6 * k - .4, 2.8, -4 + 1.6 * k + .4, z, .42, 'hazard')
            if kind == 'port': tunnel(b, .4, 0, 12.6, 0, .8); port_out(b, 12.0)
            elif i > 19 and kind != 'control' and 'port' not in (KIND.get(i - 1), KIND.get(i + 1)):   # the new homes have their own solar cells
                beam(b, 10.7, -L / 2 + .3, 10.7, L / 2 - .3, ZW - .05, .5, .4, 'metal_dark'); solar(b, 16.0, 0, 9.6, L + .8, 2, 2)
    for i in range(N + 1): joint(b, *pts[i], 1.6, 'lamp_y')
    for i in range(N, N + NEW):                                                                      # the stretch that is being built: ribs, a few plates, a yellow cart
        (x0, y0), (x1, y1) = pts[i], pts[i + 1]; L = math.dist(pts[i], pts[i + 1]); k = i - N
        with b.at(((x0 + x1) / 2, (y0 + y1) / 2, 0), rz=math.atan2(y1 - y0, x1 - x0) - math.pi / 2):
            lattice(b, 0, -L / 2 + 2.0, 0, L / 2 - 1.5, ZW + .02, 1.7)
            with b.allow_clip():                                                                     # the ribs of the corridor to come
                for y in range(-1, 2): b.box(0, y * 3.2, ZW - .5, 2.4, .35, .5, 'metal_dark')
            if k < 3:
                q = quad(7, L - .6)
                for j in range(4): u, v = q[j], q[(j + 1) % 4]; beam(b, 6.3 + u[0], u[1], 6.3 + v[0], v[1], ZW, .45, .45, 'metal_dark')
                b.box(6.3, 0, ZW - .2, 6.4, .35, .3, 'metal_dark')
                for sx, sy in ((-1, -1), (-1, 1), (1, -1), (1, 1))[:(4, 2, 0)[k]]: b.box(6.3 + sx * 1.6, sy * L * .23, ZW - .3, 2.8, L * .38, .22, 'station_dark', top='station_hull' if (sx + sy + k) % 3 else 'metal_dark')
        node(b, *pts[i + 1], 1.4, 'lamp_r')
    (x0, y0), (x1, y1) = pts[N + 1], pts[N + 2]; cart(b, (x0, y0), (x1, y1), .5)
    tunnel(b, 7.8, 0, pts[0][0], 0, 1.5)
    with b.allow_clip(): b.box(9.4, 0, ZT - 1.0, 1.9, 1.8, .9, 'station_dark')
    b.prism(hexagon(10.6), T - 2.8, T - 1.5, 'station_dark'); dock(b, hexagon(9.6), z=T - .4, lamps=2.6)
    for g in (36, 96, 156, 216, 276, 336):                                                           # trusses hold the turns together
        for t in (0, 360):
            r0, r1 = _coil(g + t) + 10.5, _coil(g + t + 360) - 1.9
            if g + t + 360 < 760: c, s = math.cos(math.radians(g)), math.sin(math.radians(g)); lattice(b, r0 * c, r0 * s, r1 * c, r1 * s, ZW, 1.2)

def _oldrooms(b, w, h, i):
    """A home of the first years: dark steel, patched, small windows."""
    z = ZT + (.6, .75, .5)[i % 3]
    b.prism(quad(w, h), ZT - 1.1, z, 'station_dark', top='station_dark', bevel=.15)
    for k in range(3): u, v = LIT.uniform(-2.2, 2.2), LIT.uniform(-h / 2 + 2, h / 2 - 2); b.box(u, v, z, 1.9, 1.5, .05, 'metal_dark', top=('station_hull', 'hull_dark', 'mod_laser')[k])
    for sx in (-1, 1):
        for k in range(4): y = (k - 1.5) * (h - 2.4) / 4; stripe(b, sx * 2.9, y - .3, sx * 2.9, y + .3, z, .28, 'window_glass' if LIT.random() < .35 else 'station_window')

def port_out(b, x):
    """A docking station that points outward (in a side frame)."""
    with b.at((x, 0, 0), rz=math.pi): port(b, 0)

draw('station_disc', 'station', disc)
draw('station_rings', 'station', rings)
draw('station_piers', 'station', piers)
draw('base_sunlighter', 'base', sunlighter)
draw('station_hoop', 'station', hoop)
def _west(b):
    with b.at(rz=math.pi): sunflower(b)                         # the game shows a model turned half round: so the gate faces west, where ships arrive
draw('station_sunflower', 'station', _west)
draw('station_town', 'station', town)                          # its gate is in the south: turned half round in the game it faces north, where the player comes from
draw('station_mast', 'station', _mast)
def _gate(b):
    with b.at(rz=math.pi): gatehouse(b)                         # the game shows a model turned half round: so the scanner is at the south end, where ships arrive
draw('station_gate', 'station', _gate)
def _snail(b):
    with b.at(rz=math.radians(116)): snail(b)                   # the game turns it half round again: so its open end is in the north-east, where the player comes from
draw('station_snail', 'station', _snail)
