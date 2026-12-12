# Verm: deep-soil burrowers, so every ship is a worm of segments (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials verm_1.._3 and verm_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from kit import poly_area
from catalog import draw

def segment(b, y, h, r, k, z):
    m = 'verm_2' if k % 2 == 0 else 'verm_3'
    b.lathe((0, y + h / 2, z), (0, y - h / 2, z), [(0, r * .82), (.2, r), (.8, r), (1, r * .82)], 8, m)
    b.lathe((0, y - h / 2 + .03, z), (0, y - h / 2 - .03, z), [(0, r * .85), (1, r * .85)], 8, 'verm_glow')     # the glowing joint

def jaw(b, sx, y, z, L, w):
    """A curved mandible blade from the head, curling inward."""
    pts = [(sx * (w * .15), y), (sx * (w * .5 + .25), y + L * .45), (sx * (w * .25), y + L), (sx * (w * .4), y + L * .45)]
    pts = pts if poly_area(pts) > 0 else pts[::-1]
    b.prism(pts, z - .12, z + .12, 'verm_1', top='verm_3', inset=.03)

def worm(b, n, y0, step, radii, z, plates=False, legs=0):
    ys = []
    for k in range(n):
        y = y0 - k * step
        segment(b, y, step * .95, radii[k], k, z)
        ys.append(y)
        if plates: b.box(0, y, z + radii[k] * .8, radii[k] * 1.1, step * .8, .12, 'verm_3', chamfer=.05)
        if legs and k % 2 == 1 and k < n - 2:
            for sx in (-1, 1): b.lathe((sx * radii[k] * .8, y, z - .1), (sx * (radii[k] + .9), y - .5, z - .1), [(0, .16), (1, .03)], 4, 'verm_1')
    return ys

def scout(b):
    radii = [.75, .7, .62, .5, .38, .25]
    ys = worm(b, 6, 1.4, .55, radii, .4)
    for sx in (-1, 1): jaw(b, sx, 1.7, .4, .9, 1.2)
    b.anchor('laser', (0, 2.2, .3)); b.anchor('engine', (0, -2.0, .3))

def worker(b):
    radii = [.6, .75, 1.0, 1.1, 1.1, 1.1, 1.0, .75, .5]
    ys = worm(b, 9, 3.0, .75, radii, .55)
    for sx in (-1, 1): jaw(b, sx, 3.3, .55, 1.1, 1.3)
    b.anchor('laser', (0, 3.9, .5)); b.anchor('engine', (0, -3.3, .5))

def warship(b):
    radii = [1.1, 1.05, 1.0, 1.0, 1.05, 1.1, 1.0, .95, .85, .75, .65, .55, .5, .45]
    ys = worm(b, 14, 4.2, .85, radii, .8, plates=True, legs=1)
    for sx in (-1, 1):
        jaw(b, sx, 4.7, .8, 2.4, 2.4)
        b.box(sx * .9, 5.8, .75, .06, 1.5, .08, 'verm_glow')
        b.anchor('laser', (sx * 1.0, 6.9, .8))
    b.anchor('engine', (0, -6.9, .8))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('verm_' + role, 'alien', f, role)
