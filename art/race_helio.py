# Helio: sun-worshippers from a dim, cold world, so every ship is mirror petals round a bright focus (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials helio_1.._3 and helio_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def petal(b, ang, r0, L, w, tilt, z):
    """A mirror petal from its pivot at radius r0 outward, tilted up at the outer end."""
    with b.at((r0 * math.sin(ang), r0 * math.cos(ang), z), rz=-ang, rx=math.radians(tilt)):
        pts = [(-w * .25, 0), (-w / 2, L * .45), (-w * .3, L), (w * .3, L), (w / 2, L * .45), (w * .25, 0)]
        b.prism(pts, 0, .06, 'helio_2', top='helio_3')
        inner = [(-w * .16, L * .08), (-w * .36, L * .45), (-w * .2, L * .92), (w * .2, L * .92), (w * .36, L * .45), (w * .16, L * .08)]
        b.prism(inner, .06, .08, 'helio_3')

def focus(b, x, y, z0, z1, r):
    b.cyl((x, y, z0), (x, y, z1), .06, .06, 5, 'helio_1')
    b.ico(1, r, lambda c, n, i: 'helio_glow', seed=1, center=(x, y, z1))

def flower(b, n, r0, L, w, tilt, z=0.0, rot=0.0):
    for k in range(n): petal(b, rot + k * 2 * math.pi / n, r0, L, w, tilt, z)

def scout(b):
    flower(b, 6, .35, 1.6, .9, 28, z=.3)
    b.lathe((0, 0, .15), (0, 0, .3), [(0, .45), (1, .35)], 6, 'helio_1')
    focus(b, 0, 0, .3, 1.0, .2)
    b.anchor('laser', (0, 0, 1.0)); b.anchor('engine', (0, -1.2, .2))

def worker(b):
    b.lathe((0, 0, .1), (0, 0, 1.1), [(0, .9), (1, .9)], 8, ['helio_1'], cap1='helio_2')
    b.lathe((0, 0, .5), (0, 0, .62), [(0, .96), (1, .96)], 8, 'helio_2')
    flower(b, 8, .7, 2.9, 1.4, 24, z=.55)
    focus(b, 0, 0, 1.1, 1.8, .3)
    b.anchor('laser', (0, 0, 1.8)); b.anchor('engine', (0, -3.0, .5))

def warship(b):
    flower(b, 12, 2.5, 3.6, 1.7, 14, z=.5, rot=math.pi / 12)
    flower(b, 6, .8, 2.8, 1.3, 22, z=.65)
    b.lathe((0, 0, .15), (0, 0, .7), [(0, 1.1), (1, .8)], 8, 'helio_1')
    b.cyl((0, 0, .7), (0, 0, 1.4), .12, .12, 5, 'helio_1')
    b.ico(1, .5, lambda c, n, i: 'helio_glow', seed=1, center=(0, 0, 1.4))
    b.cyl((0, 0, 1.4), (0, 3.4, 1.4), .3, .3, 6, 'helio_1', cap1='helio_glow')
    b.anchor('laser', (0, 3.4, 1.4)); b.anchor('engine', (0, -5.0, .3))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('helio_' + role, 'alien', f, role)
