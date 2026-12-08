# Design options: three looks each for the smallest ship (Nano) and the largest (Max Transporter).
# Same slots as the real class (Nano: 1x3 grid, 1 gun slot, 1 engine; Max Transporter: 5x9 grid, 8 gun slots, 6 engines).
# Preview: blender -b --factory-startup -P preview.py -- nano_dart <out> '#4a4f57' '#b0602c'
# Once one is picked, move it into ships.py in place of the old design and delete this file.
import math
from kit import mirror_x, chamfer_rect
import ships
from ships import hull, canopy, container, pod_block

# ================================================================= NANO
# ---- A: Dart. Slim swept arrow, the gun on the nose, one big engine.
def nano_dart(b, sh):
    top = .5
    hull(b, [(0, 3.0), (.22, 2.75), (.45, 1.9), (.62, .9), (.66, -.4), (.66, -2.1), (.5, -2.6), (0, -2.7)], 0, top, round_=.1)
    canopy(b, [(0, 1.7), (.27, 1.5), (.38, .95), (.3, .4), (0, .35)], top - .03, frame='paint_accent')

    def wing():
        b.prism([(.5, .9), (2.05, -1.75), (2.05, -2.25), (1.55, -2.3), (.6, -1.6)], .12, .3, 'paint_main', bevel=.05)
        b.prism([(.5, .9), (2.05, -1.75), (1.93, -1.82), (.5, .6)], .3, .34, 'paint_accent', bevel=.02)
        b.box(1.0, -1.2, .02, .5, .8, .14, 'metal_dark', bevel=.03)            # root strut under the wing
        b.cyl((1.55, -2.3, .22), (1.55, -2.62, .22), .09, .1, 6, 'metal_dark', cap1='metal_black')  # vernier jet
        b.lamp(1.98, -2.05, .3, 'lamp_y', .07)
        b.vents(.5, -1.0, top - .02, .18, .7, 4, axis='x')
        b.box(1.15, -1.0, .3, .5, .55, .04, 'paint_main_dark', chamfer=.08)
        b.rivets([(1.0, -.85), (1.3, -.85), (1.0, -1.15), (1.3, -1.15)], .34)
    b.sym(wing)
    b.socket(0, 2.3, top - .02, .19)
    b.prism(mirror_x([(0, 3.0), (.22, 2.75), (.3, 2.55), (0, 2.55)]), top - .06, top + .02, 'paint_accent', bevel=.02)
    b.plates(-.46, -1.95, .46, -.1, top - .02, 2, 3, 'paint_main', h=.04)
    for x in (-.15, .15):
        b.box(x, -.9, top + .02, .05, 1.9, .03, 'paint_accent')
    b.box(0, -2.55, .08, .9, .6, .46, 'metal_dark', bevel=.06)
    b.hazard(0, -2.35, top - .03, .7, .16, 4)
    b.engine(0, -2.85, .31, .33, .55)
    b.box(0, -.2, -.06, .5, 3.4, .08, 'metal_dark', bevel=.02)

# ---- B: Barrel. A fat banded drum with a flat work deck and a bubble canopy.
def nano_barrel(b, sh):
    with b.at((0, 0, .4), scale=(1, 1, .72)):
        b.tank(0, -2.5, 2.65, 0, .86, 'paint_main', band='paint_accent', segs=8, bands=(.2, .5, .8), ends='metal_dark')
    zt = .4 + .86 * .72 * .92      # top of the drum
    b.box(0, -.3, zt - .04, .95, 3.0, .08, 'metal_mid', bevel=.03, chamfer=.12)
    b.plates(-.4, -1.55, .4, .45, zt + .02, 2, 2, 'paint_main', h=.04)
    b.socket(0, .95, zt + .02, .2)
    b.vents(0, -2.05, zt + .04, .6, .5, 4)
    # bubble canopy at the front
    b.lathe((0, 1.95, zt - .02), (0, 1.95, zt + .38), [(0, .46), (.35, .44), (.75, .3), (1, .1)], 8, ['paint_accent', 'glass', 'glass'], phase=math.pi / 8)

    def fins():
        b.prism([(.8, -1.0), (1.55, -2.35), (1.55, -2.7), (.8, -2.5)], .25, .45, 'paint_accent', bevel=.05)
        b.lamp(1.5, -2.5, .45, 'lamp_y', .07)
        b.box(.9, 1.2, .25, .28, .6, .3, 'metal_dark', bevel=.03)        # side grab handle block
        b.box(.9, 1.2, .55, .08, .55, .08, 'metal')
    b.sym(fins)
    # engine housing ring
    b.box(0, -2.72, .18, 1.0, .35, .5, 'metal_dark', bevel=.05)
    b.engine(0, -2.8, .43, .34, .55)
    b.hazard(0, -2.4, zt - .0, .75, .16, 4)

# ---- C: Frame. A bare truss ship: cockpit pod, two rails, engine block; the module deck sits open between the rails.
def nano_frame(b, sh):
    top = .5
    pod = [(0, 3.15), (.35, 3.05), (.7, 2.5), (.74, 1.8), (0, 1.7)]
    hull(b, pod, .05, top, round_=.1)
    canopy(b, [(0, 2.95), (.3, 2.85), (.5, 2.45), (.44, 2.1), (0, 2.05)], top - .03, frame='paint_accent')
    b.socket(0, 1.4, .3, .2)  # the gun slot sits on the front cross member
    # rails and cross members
    def rails():
        b.box(.68, -.1, .15, .16, 4.4, .3, 'paint_accent', bevel=.04, chamfer=.05)
        b.box(.92, -.9, .1, .3, .55, .22, 'metal_dark', bevel=.03)                     # small side cell
        b.lamp(.92, -.9, .32, 'lamp_y', .07)
        b.cyl((.68, -2.35, .3), (.68, -2.65, .3), .1, .12, 6, 'metal_dark', cap1='metal_black')
        b.box(.45, 1.5, .1, .3, .12, .2, 'metal_dark')
    b.sym(rails)
    for y in (1.55, .55, -.45, -1.45):
        b.box(0, y, .2, 1.3, .12, .12, 'metal_dark', bevel=.02)
    b.box(0, -.1, .05, 1.0, 3.2, .06, 'metal_black')                                       # open deck under the module
    for y in (1.0, 0.0, -1.0):
        b.box(0, y, .11, .9, .9, .06, 'metal_mid', bevel=.02)
    # rear block
    b.box(0, -2.45, .05, 1.5, .7, .5, 'metal_dark', bevel=.06)
    b.box(0, -2.45, .55, 1.2, .5, .08, 'paint_main', bevel=.03)
    b.hazard(0, -2.15, .6, 1.0, .16, 5)
    b.vents(0, -2.62, .63, .8, .35, 3)
    b.engine(0, -2.8, .3, .34, .55)
    # floodlight mast and antenna
    b.cyl((-.62, -1.8, .3), (-.62, -1.8, 1.0), .035, .03, 5, 'metal')
    b.box(-.62, -1.8, 1.0, .12, .1, .07, 'lamp_y')
    b.cyl((.5, 1.95, .5), (.5, 1.95, .95), .025, .02, 5, 'metal')
    b.lathe((.5, 1.95, .95), (.5, 1.95, 1.03), [(0, .05), (.5, .06), (1, 0)], 6, 'lamp_r')
    b.box(0, -.1, -.06, .45, 4.2, .08, 'metal_dark', bevel=.02)

# ================================================================= MAX TRANSPORTER
# ---- A: Bulker. Cargo holds with hatches and a gantry crane, bridge tower at the stern, gun galleries on the flanks.
def maxt_bulker(b, sh):
    deck = .7
    hull(b, [(0, 6.7), (1.3, 6.55), (2.3, 5.8), (2.95, 4.5), (3.0, 3.6), (3.0, -5.3), (2.6, -5.9), (0, -5.9)], 0, deck, mat='metal_mid', round_=.08)
    # bow plate, winch, lamps
    bow = mirror_x([(0, 6.72), (1.3, 6.57), (2.3, 5.82), (2.4, 5.3), (0, 5.3)])
    b.stack(bow, [(deck - .08, deck + .1, 0, 0, 'paint_accent'), (deck + .1, deck + .18, 0, .1, 'paint_accent')])
    b.cyl((0, 6.0, deck + .15), (0, 6.0, deck + .55), .3, .26, 8, 'metal_dark', cap1='metal')
    b.box(0, 5.45, deck + .15, 1.2, .1, .1, 'lamp_y')
    # four holds with hatch covers
    for y in (3.7, 1.75, -.2, -2.15):
        b.box(0, y, deck, 4.7, 1.75, .1, 'paint_accent', bevel=.03)
        b.plates(-2.2, y - .8, 2.2, y + .8, deck + .1, 3, 1, 'paint_main', h=.07, gap=.07)
        b.box(0, y, deck + .17, .1, 1.5, .04, 'metal_dark')
        for sgn in (-1, 1):
            b.box(sgn * 2.05, y, deck + .17, .2, .5, .05, 'metal_light', bevel=.015)
    # gantry crane across the holds
    for sgn in (-1, 1):
        b.box(sgn * 2.75, .78, deck, .4, 1.0, 1.0, 'paint_accent_dark', bevel=.04)
    b.box(0, .78, deck + 1.0, 6.0, .6, .28, 'paint_accent_light', bevel=.04)
    b.hazard(0, .78, deck + 1.28, 5.6, .3, 14)
    b.box(.6, .78, deck + 1.0 + .28, .9, .8, .3, 'metal_dark', bevel=.04)
    b.lamp(.6, .78, deck + 1.9, 'lamp_r', .07)
    # bridge tower at the stern
    br = mirror_x([(0, -2.9), (2.0, -2.9), (2.35, -3.3), (2.35, -4.9), (1.9, -5.2), (0, -5.2)])
    b.stack(br, [(deck - .05, deck + 1.2, 0, 0, 'paint_main'), (deck + 1.2, deck + 1.3, 0, .1, 'paint_main_dark')])
    b.box(0, -2.93, deck + .75, 3.6, .1, .32, 'glass')
    up = mirror_x([(0, -3.4), (1.5, -3.4), (1.7, -3.7), (1.7, -4.6), (0, -4.6)])
    b.stack(up, [(deck + 1.3, deck + 1.75, 0, 0, 'paint_accent'), (deck + 1.75, deck + 1.83, 0, .08, 'paint_accent')])
    b.box(0, -3.43, deck + 1.45, 2.4, .1, .22, 'glass')
    canopy(b, [(0, -3.5), (1.35, -3.5), (1.5, -3.7), (1.5, -3.95), (0, -3.95)], deck + 1.83, h=.1)
    b.cyl((.9, -4.2, deck + 1.83), (.9, -4.2, deck + 2.6), .04, .03, 5, 'metal')
    b.lathe((.9, -4.2, deck + 2.6), (.9, -4.2, deck + 2.72), [(0, .06), (.5, .07), (1, 0)], 6, 'lamp_r')
    for x in (-1.6, -1.1, 1.1, 1.6):
        b.vents(x, -4.5, deck + 1.3, .35, .5, 3, axis='x') if abs(x) > 1.2 else None
    b.vents(0, -4.9, deck + 1.3, 1.0, .5, 4)

    def side():
        # gun gallery along the flank: struts, rail, 4 sockets
        b.box(3.7, .3, .25, 1.0, 8.6, .4, 'paint_main', bevel=.04, chamfer=.3)
        b.box(3.7, .3, .65, .82, 8.3, .1, 'paint_main_dark', bevel=.03, chamfer=.25)
        for y in (3.8, 1.5, -.8, -3.1):
            b.socket(3.7, y, .75, .3)
        for y in (4.5, .3, -3.9):
            b.box(3.2, y, .22, .6, .7, .4, 'metal_dark', bevel=.04)
            b.pipe([(3.0, y + .35, .6), (3.4, y + .35, .6)], .07)
        b.hazard(3.7, 4.3, .76, .5, .5, 3)
        b.box(3.7, 4.65, .2, .9, .25, .6, 'paint_accent', bevel=.04)
        b.box(3.7, -4.0, .2, .9, .25, .6, 'paint_accent', bevel=.04)
        for k in range(5):
            b.box(3.3, -3.0 + k * 1.5, .76, .06, .3, .04, 'lamp_y')
    b.sym(side)
    # six engines in a row
    b.box(0, -5.85, .1, 5.2, .55, .8, 'metal_dark', bevel=.06)
    for x in (.55, 1.45, 2.35):
        b.engine(x, -6.1, .5, .38, .6); b.engine(-x, -6.1, .5, .38, .6)
    b.hazard(0, -5.55, deck + .02, 4.6, .22, 14)
    b.box(0, .4, -.06, 4.0, 12.0, .08, 'metal_dark', bevel=.02)

# ---- B: Tanker. Three long banded tanks, a low cab, armoured gun pods.
def maxt_tanker(b, sh):
    deck = .6
    hull(b, [(0, 6.2), (1.0, 6.1), (1.9, 5.3), (2.55, 4.4), (2.85, 3.3), (2.85, -5.2), (2.5, -5.8), (0, -5.9)], 0, deck, mat='metal_mid', round_=.08)
    # cab at the front
    hull(b, [(0, 6.4), (.9, 6.3), (1.4, 5.7), (1.55, 4.5), (0, 4.4)], 0, 1.15)
    hood = mirror_x([(0, 6.42), (.8, 6.32), (1.2, 5.82), (1.25, 5.2), (0, 5.15)])
    b.stack(hood, [(1.05, 1.22, 0, 0, 'paint_accent'), (1.22, 1.3, 0, .1, 'paint_accent')])
    canopy(b, [(0, 5.1), (.7, 5.05), (1.0, 4.8), (1.0, 4.55), (0, 4.52)], 1.28, h=.1)
    b.box(0, 5.95, 1.1, 1.1, .12, .1, 'lamp_y')
    # three tanks
    for i, x in enumerate((-1.75, 0, 1.75)):
        with b.at((x, 0, 1.35), scale=(1, 1, .85)):
            b.tank(0, -4.65, 4.1, 0, .83, 'paint_main' if i != 1 else 'paint_accent_light', band='paint_accent_dark', segs=10, bands=(.14, .34, .5, .66, .86), ends='metal_dark')
    # manifold: cross pipes with valves between the tanks
    for y in (3.0, 0.4, -2.3):
        b.pipe([(-1.75, y, 2.05), (-.9, y, 2.2), (.9, y, 2.2), (1.75, y, 2.05)], .09)
        b.lamp(0, y, 2.3, 'lamp_r' if y == .4 else 'lamp_y', .07)
    # rear engine house
    hull(b, [(0, -4.75), (2.55, -4.75), (2.55, -5.7), (2.2, -6.05), (0, -6.05)], 0, 1.0)
    b.plates(-2.2, -5.9, 2.2, -4.9, .98, 4, 1, 'paint_main', h=.04)
    b.hazard(0, -4.7, 1.0, 4.4, .2, 14)
    for x in (.6, 1.7):
        b.engine(x, -6.05, .5, .4, .6); b.engine(-x, -6.05, .5, .4, .6)

    def side():
        for (y0, y1, sy) in ((.9, 4.5, (3.7, 1.7)), (-4.9, -1.1, (-1.5, -3.5))):
            pod_block(b, 3.8, y0, y1, 1.4, .95, chamfer=.3)
            b.plates(3.4, y0 + .3, 4.2, y1 - .3, .94, 1, 3, 'paint_main', h=.04)
            for y in sy:
                b.socket(3.8, y, .99, .28)
            b.box(3.2, (y0 + y1) / 2, .2, .5, .6, .45, 'metal_dark', bevel=.04)
            b.pipe([(2.95, (y0 + y1) / 2 + .4, .6), (3.35, (y0 + y1) / 2 + .4, .6)], .08)
        b.hazard(3.8, 4.7, .96, .8, .3, 4)
        b.engine(3.8, -4.9, .5, .36, .5)
        b.lamp(4.45, 4.5, .5, 'lamp_r', .07)
    b.sym(side)
    b.box(0, .4, -.06, 4.0, 12.0, .08, 'metal_dark', bevel=.02)

# ---- C: Catamaran. Two long hulls joined by a cab bridge and an engine bridge; open cargo bay between.
def maxt_cat(b, sh):
    deck = .8
    inner, outer = 2.5, 4.3

    def hulls():
        pts = [(3.4, 6.4), (4.0, 5.6), (outer, 4.2), (outer, -4.8), (outer - .3, -5.7), (inner + .2, -5.8), (inner, -5.0), (inner, 4.5), (inner + .35, 5.8)]
        b.stack(pts, [(0, .25, .08, 0, 'metal_dark'), (.25, deck - .1, 0, 0, 'paint_main'), (deck - .1, deck, 0, .1, 'paint_main')])
        # accent nose cap and gun line
        cap = [(3.4, 6.42), (4.0, 5.62), (inner + .3, 5.6), (inner + .35, 5.82)]
        b.prism(cap, deck - .08, deck + .04, 'paint_accent', bevel=.03)
        for y in (4.5, 2.1, -.5, -3.1):
            b.socket(3.4, y, deck, .3)
        b.plates(2.85, -4.4, 3.95, 3.5, deck - .02, 2, 6, 'paint_main', h=.04, skip=((0, 0), (1, 0), (0, 2), (1, 2), (0, 4), (1, 4)))
        b.box(3.4, -3.0, deck, .9, 1.2, .05, 'metal_dark', bevel=.02)
        b.vents(3.4, -4.4, deck, .8, .6, 4)
        b.hazard(3.4, -5.15, deck, 1.1, .3, 4)
        for x in (2.85, 3.4, 3.95):
            b.engine(x, -5.8, .45, .25, .55)
        for k in range(4):
            b.box(inner + .1, 3.6 - k * 2.6, deck - .02, .08, .3, .05, 'lamp_y')
        # struts to the bay
        for y in (3.4, -.5, -4.2):
            b.box(inner - .25, y, .1, .55, .7, .45, 'metal_dark', bevel=.04)
        b.lamp(outer - .1, 4.0, deck, 'lamp_r', .07)
    b.sym(hulls)
    # open cargo bay: low deck and two columns of containers
    b.box(0, -.2, .1, 5.0, 9.8, .12, 'metal_dark', bevel=.03)
    cols = ['paint_accent', 'paint_main', 'paint_accent_light', 'paint_accent_dark']
    for r, y in enumerate((3.3, 1.1, -1.1, -3.3)):
        for c, x in enumerate((-1.2, 1.2)):
            container(b, x, y, .22, 2.0, 1.95, .62, cols[(r * 2 + c + r) % 4])
    # overhead rails with legs
    for y in (2.2, 0.0, -2.2):
        b.box(0, y, 1.0, 5.0, .14, .14, 'paint_accent_dark', bevel=.02)
    # cab bridge at the front
    hull(b, [(0, 7.0), (1.0, 6.9), (1.9, 6.4), (2.7, 5.6), (2.7, 4.6), (0, 4.6)], .1, 1.25)
    hood = mirror_x([(0, 7.02), (.9, 6.92), (1.6, 6.5), (2.1, 5.8), (2.1, 5.2), (0, 5.15)])
    b.stack(hood, [(1.15, 1.34, 0, 0, 'paint_accent_light'), (1.34, 1.42, 0, .1, 'paint_accent_light')])
    canopy(b, [(0, 6.8), (.8, 6.7), (1.4, 6.3), (1.6, 5.8), (0, 5.75)], 1.4, h=.1)
    b.plates(-2.0, 4.7, 2.0, 5.15, 1.23, 4, 1, 'paint_main', h=.04)
    # engine bridge at the back
    hull(b, [(0, -4.75), (2.7, -4.75), (2.7, -5.75), (2.2, -6.1), (0, -6.1)], .05, 1.0)
    b.hazard(0, -4.7, 1.0, 5.0, .2, 14)
    b.plates(-2.2, -5.9, 2.2, -4.95, .98, 4, 1, 'paint_main', h=.04)
    b.box(0, .4, -.06, 4.0, 12.0, .08, 'metal_dark', bevel=.02)

class Tall:
    """Wraps the builder and stretches every height by K: taller hulls, decks and tanks; widths, lengths and radii stay."""
    def __init__(s, b, k): s.b, s.k = b, k
    def __getattr__(s, n): return getattr(s.b, n)
    def _p(s, p): return (p[0], p[1], p[2] * s.k)
    def box(s, cx, cy, z0, sx, sy, sz, m, *a, **k): return s.b.box(cx, cy, z0 * s.k, sx, sy, sz * s.k, m, *a, **k)
    def prism(s, pts, z0, z1, m, *a, **k): return s.b.prism(pts, z0 * s.k, z1 * s.k, m, *a, **k)
    def stack(s, pts, layers): return s.b.stack(pts, [(z0 * s.k, z1 * s.k) + tuple(l[2:]) for l in layers for z0, z1 in [l[:2]]])
    def plates(s, x0, y0, x1, y1, z, *a, **k): return s.b.plates(x0, y0, x1, y1, z * s.k, *a, **k)
    def hazard(s, cx, cy, z, *a, **k): return s.b.hazard(cx, cy, z * s.k, *a, **k)
    def vents(s, cx, cy, z, *a, **k): return s.b.vents(cx, cy, z * s.k, *a, **k)
    def lamp(s, x, y, z, *a, **k): return s.b.lamp(x, y, z * s.k, *a, **k)
    def rivets(s, pts, z, *a, **k): return s.b.rivets(pts, z * s.k, *a, **k)
    def socket(s, x, y, z, *a, **k): return s.b.socket(x, y, z * s.k, *a, **k)
    def engine(s, x, y, z, *a, **k): return s.b.engine(x, y, z * s.k, *a, **k)
    def lathe(s, p0, p1, *a, **k): return s.b.lathe(s._p(p0), s._p(p1), *a, **k)
    def cyl(s, p0, p1, *a, **k): return s.b.cyl(s._p(p0), s._p(p1), *a, **k)
    def pipe(s, pts, *a, **k): return s.b.pipe([s._p(p) for p in pts], *a, **k)
    def tank(s, x, y0, y1, z, *a, **k): return s.b.tank(x, y0, y1, z * s.k, *a, **k)
    def at(s, loc=(0, 0, 0), *a, scale=1.0, **k):
        sc = (scale[0], scale[1], scale[2] * s.k) if isinstance(scale, tuple) else (scale, scale, scale * s.k)
        return s.b.at(s._p(loc), *a, scale=sc, **k)

K = 1.5   # how much taller than the flat first pass
VARIANTS = {'nano_dart': nano_dart, 'nano_barrel': nano_barrel, 'nano_frame': nano_frame,
            'maxt_bulker': maxt_bulker, 'maxt_tanker': maxt_tanker, 'maxt_cat': maxt_cat}
for _id, _fn in VARIANTS.items():
    ships.DESIGNS[_id] = (lambda f: lambda b, sh: f(Tall(b, K), sh))(_fn)
    ships.SHIPS[_id] = ships.SHIPS[_id.split('_')[0]]
