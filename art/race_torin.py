# Torin: magnetic life riding field lines, so every ship is hoops and coils round a rod (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials torin_1.._3 and torin_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def hoop(b, R, r, tilt=0.0, n=18, m='torin_2', center=(0, 0, 0.0), axis='y'):
    """A ring of n straight tube segments, tilted `tilt` degrees about the long (Y) axis."""
    t = math.radians(tilt)
    cx, cy, cz = center
    pts = []
    for k in range(n):
        a = k * 2 * math.pi / n
        x, y = R * math.cos(a), R * math.sin(a)
        pts.append((cx + x * math.cos(t), cy + y, cz + x * math.sin(t)))
    for p, q in zip(pts, pts[1:] + pts[:1]): b.cyl(p, q, r, r, 5, m)
    return pts

def rod(b, y0, y1, r, z=0):
    b.cyl((0, y0, z), (0, y1, z), r, r, 5, 'torin_2')
    for y, d in ((y0, -1), (y1, 1)): b.lathe((0, y, z), (0, y + d * .35, z), [(0, r * 1.5), (1, .03)], 5, 'torin_3', cap1='torin_glow')

def core(b, r, z=0, y=0):
    b.ico(2, r, lambda c, n, i: 'torin_3' if abs(c.z) < r * .5 else 'torin_1', seed=2, center=(0, y, z))
    b.lathe((0, y + .06, z), (0, y - .06, z), [(0, r * 1.03), (1, r * 1.03)], 8, 'torin_glow')

def scout(b):
    hoop(b, 1.7, .12, 0, 18, center=(0, 0, .1))
    rod(b, -1.9, 1.9, .1, .1)
    core(b, .4, .1)
    for sx in (-1, 1): b.cyl((sx * 1.7, 0, .1), (sx * .4, 0, .1), .06, .06, 4, 'torin_1')
    b.anchor('laser', (0, 1.9, .1)); b.anchor('engine', (0, -1.9, .1))

def worker(b):
    hoop(b, 3.0, .18, 0, 22, center=(0, 0, 1.0))
    hoop(b, 3.0, .18, 62, 22, center=(0, 0, 1.0))
    rod(b, -3.3, 3.3, .14, 1.0)
    b.ico(2, 1.3, lambda c, n, i: 'torin_3' if abs(c.y) < .35 else 'torin_1', seed=3, center=(0, 0, 1.0))
    for sx in (-1, 1): b.cyl((sx * 3.0, 0, 1.0), (sx * 1.2, 0, 1.0), .08, .08, 4, 'torin_3')
    for y in (-1, 1): b.cyl((0, y * 3.0, 1.0), (0, y * 1.2, 1.0), .08, .08, 4, 'torin_3')
    b.anchor('laser', (0, 3.3, 1.0)); b.anchor('engine', (0, -3.3, 1.0))

def warship(b):
    for R, tl in ((3.0, 0), (4.5, 28), (5.9, -28)):
        hoop(b, R, .22, tl, 26, center=(0, 0, 2.0))
    rod(b, -6, 6, .2, 2.0)
    for y in (5, 3.2, 1.4, -1.4, -3.2, -5):
        hoop(b, .7, .12, 90, 10, m='torin_3', center=(0, y, 2.0))
        b.lathe((0, y + .05, 2.0), (0, y - .05, 2.0), [(0, .45), (1, .45)], 6, 'torin_glow')
    core(b, 1.0, 2.0)
    for sx in (-1, 1): b.cyl((sx * 3.0, 0, 2.0), (sx * 1.0, 0, 2.0), .1, .1, 4, 'torin_1')
    b.anchor('laser', (-.7, 5.0, 2.0)); b.anchor('laser', (.7, 5.0, 2.0)); b.anchor('engine', (0, -6.0, 2.0))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('torin_' + role, 'alien', f, role)
