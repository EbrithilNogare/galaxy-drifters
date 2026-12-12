# Dunar: desert wanderers shaped by the wind, so every ship is a crescent dune (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials dunar_1.._3 and dunar_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from kit import offset_poly
from shipkit import hexagon
from catalog import draw

def crescent(w, L, cx=0, cy=0):
    """A barchan outline: a rounded windward nose, horns drawn back, a concave lee. Counter-clockwise from the nose."""
    left = [(0, .5), (-.28, .38), (-.45, .1), (-.5, -.2), (-.47, -.5), (-.3, -.3), (-.15, -.05)]
    right = [(-x, y) for x, y in left[1:]][::-1]
    pts = left + [(0, 0)] + [(-x, y) for x, y in left[1:]][::-1]
    pts = [(cx + x * w, cy + y * L) for x, y in pts]
    return pts

def dune(b, w, L, h, layers=3, cx=0, cy=0, z=0.0, lee=True):
    pts = crescent(w, L, cx, cy)
    mats = ['dunar_1', 'dunar_2', 'dunar_3', 'dunar_2', 'dunar_3']
    lay = []
    for k in range(layers):
        z0, z1 = z + h * k / layers, z + h * (k + 1) / layers
        lay.append((z0, z1, 0 if k == 0 else .3 * w / 4 * 0.5, .3 * w / 4 * 0.5 + .05, mats[k]))
    b.stack(pts, lay)
    if lee:                                                       # the crest: a glowing line along the lee edge of the top layer
        top = offset_poly(pts, .3 * w / 4 * 0.5 * layers)
        for i in range(4, 11):
            (x0, y0), (x1, y1) = top[i], top[i + 1]
            b.cyl((x0, y0, z + h + .02), (x1, y1, z + h + .02), .05, .05, 4, 'dunar_glow')

def scout(b):
    dune(b, 4.0, 4.0, .7, 3, cy=-.2)
    b.anchor('laser', (0, 1.8, .3)); b.anchor('engine', (0, -.5, .2))

def worker(b):
    dune(b, 6.5, 7.0, 1.0, 4, cy=-.3)
    dune(b, 3.0, 3.0, .7, 3, cy=-1.5, z=.5)
    b.box(0, -.6, 1.0, 2.2, 1.2, .1, 'dunar_2', top='dunar_3')
    b.box(0, -.6, 1.1, 2.0, .06, .04, 'dunar_glow')
    b.anchor('laser', (0, 3.2, .4)); b.anchor('engine', (0, -1.0, .3))

def spire(b, x, y, z, h, r=.5):
    b.lathe((x, y, z), (x, y, z + h), [(0, r), (1, r * .2)], 6, ['dunar_3'], cap1='dunar_glow')
    b.anchor('laser', (x, y, z + h))

def warship(b):
    dune(b, 11.0, 12.0, 1.4, 5, cy=-.4)
    dune(b, 8.0, 7.0, 1.0, 3, cy=-2.4, z=.8)
    dune(b, 5.0, 4.5, .8, 3, cy=-3.2, z=1.3)
    for sx in (-1, 1): spire(b, sx * 5.2, -6.1, 0, 3.2, .75)
    b.anchor('engine', (0, -2.0, .5))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('dunar_' + role, 'alien', f, role)
