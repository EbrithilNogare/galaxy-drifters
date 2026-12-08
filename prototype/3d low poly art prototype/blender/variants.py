# Design options: three looks for the smallest ship (Nano). Same slots as the class: 1x3 grid, 1 gun slot, 1 engine.
# The largest ship is in scifi.py.
# Preview: blender -b --factory-startup -P preview.py -- nano_dart <out> '#4a4f57' '#b0602c'
# Once one is picked, move it into ships.py in place of the old design and delete this file.
import math
from kit import mirror_x, chamfer_rect
import ships
from ships import hull, canopy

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
VARIANTS = {'nano_dart': nano_dart, 'nano_barrel': nano_barrel, 'nano_frame': nano_frame}
for _id, _fn in VARIANTS.items():
    ships.DESIGNS[_id] = (lambda f: lambda b, sh: f(Tall(b, K), sh))(_fn)
    ships.SHIPS[_id] = ships.SHIPS[_id.split('_')[0]]
