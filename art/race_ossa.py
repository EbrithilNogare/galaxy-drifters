# Ossa: life with its skeleton outside, so every ship is bone (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials ossa_1.._3 and ossa_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from shipkit import hexagon
from catalog import draw

def vertebra(b, y, r, z=.3, spike=True):
    b.lathe((0, y + .1, z), (0, y - .1, z), [(0, r * .85), (.5, r), (1, r * .85)], 6, 'ossa_2')
    if spike: b.prism([(-.04, y + .08), (.04, y + .08), (0, y - .1)], z + r * .8, z + r * 1.5, 'ossa_3', inset=.0)
    b.box(0, y, z - .1, r * 2.1, .06, .2, 'ossa_1')

def bone(b, p0, p1, r0, r1, m='ossa_3'):
    b.cyl(p0, p1, r0, r1, 5, m)

def rib(b, y, side, R, H, segs=5, z=.3, r=.07):
    """A curved rib: from the spine out and round under, five bone segments."""
    pts = [(side * R * math.sin(a), y - (a / 2.4) * .35, z + H * (math.cos(a) * .5 + .1)) for a in [k * 2.2 / segs for k in range(segs + 1)]]
    for p, q in zip(pts, pts[1:]): bone(b, p, q, r, r)

def skull(b, y, L, W, H, jaw=False, teeth=5):
    """A wedge skull from y (back) forward L: a hooked snout, a crest, two eyes, a toothed jaw."""
    pts = [(0, y + L), (-W * .35, y + L * .72), (-W / 2, y + L * .25), (-W * .4, y), (W * .4, y), (W / 2, y + L * .25), (W * .35, y + L * .72)]
    b.prism(pts, 0, H, 'ossa_3', top='ossa_3', inset=.12)
    b.box(0, y + L * .45, H, .16, L * .75, .18, 'ossa_2')
    for sx in (-1, 1):
        b.prism(hexagon(.17, sx * W * .3, y + L * .3), H - .02, H + .04, 'ossa_glow')
    j0 = -(.15 + (.4 if jaw else 0))
    b.prism([(0, y + L * .95), (-W * .3, y + L * .6), (-W * .38, y + L * .1), (W * .38, y + L * .1), (W * .3, y + L * .6)], j0 - .12, j0, 'ossa_2', top='ossa_2')
    for sx in (-1, 1):
        for k in range(teeth):
            t = k / max(1, teeth - 1)
            tx, ty = sx * (W * .3 + (W * .08 - W * .3 + W * .3) * 0 - t * W * .26), y + L * (.2 + .7 * t)
            tx = sx * (W * .38 - t * W * .1)
            b.prism([(tx - .06, ty - .05), (tx + .06, ty - .05), (tx, ty + .18)], j0 - .12, j0 + .22, 'ossa_3', inset=.04)

def scout(b):
    skull(b, 0.4, 1.7, 1.5, .55)
    for i, r in enumerate((.4, .35, .3, .22)): vertebra(b, -.2 - i * .45, r, .25)
    b.prism(hexagon(.1, 0, -2.0), .2, .3, 'ossa_glow')
    b.anchor('laser', (0, 2.0, .2)); b.anchor('engine', (0, -2.0, .2))

def worker(b):
    for i in range(9):
        t = i / 8
        vertebra(b, 3.0 - i * .78, .2 + .15 * math.sin(math.pi * t))
    for y in (.9, 0, -.9):
        for sx in (-1, 1): rib(b, y, sx, 1.4, 1.0)
    for k in range(4):
        b.box(0, -.4 + k * .0, .12 + k * .0, .7, .7, .0, 'ossa_2') if False else None
    for k, (x, y) in enumerate(((-.3, .35), (.3, -.35), (-.3, -.9), (.3, .9))):
        b.box(x, y, .1, .7, .7, .55, 'ossa_2', top='ossa_3', chamfer=.06)
    b.box(0, 0, .65, .1, 1.8, .05, 'ossa_glow')
    skull(b, 2.6, 1.0, 1.0, .4, teeth=3)
    b.anchor('laser', (0, 3.6, .2)); b.anchor('engine', (0, -3.3, .2))

def warship(b):
    skull(b, 3.4, 3.2, 2.4, .9, jaw=True, teeth=6)
    for i in range(12):
        t = i / 11
        vertebra(b, 1.8 - i * .62, .5 - .25 * t, .4)
    for i in range(5):
        y = .8 - i * .8
        for sx in (-1, 1): rib(b, y, sx, 2.3 - i * .18, 1.5, segs=7, z=.4, r=.1)
    b.prism([(math.cos(k * math.pi / 4) * .7, -1.2 + math.sin(k * math.pi / 4) * .7) for k in range(8)], .2, 1.0, 'ossa_glow')
    for i in range(3): vertebra(b, -5.2 - i * .3, .25 - i * .06, .35)
    b.prism([(0, -7.0), (-.3, -6.0), (.3, -6.0)], .3, .45, 'ossa_3')
    for sx in (-1, 1): b.anchor('laser', (sx * .8, 5.8, -.4))
    b.anchor('engine', (0, -5.4, .3))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('ossa_' + role, 'alien', f, role)
