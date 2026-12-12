# Umbra: cave dwellers who see with sound, so every ship is horns and listening ears (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials umbra_1.._3 and umbra_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from kit import poly_area
from catalog import draw

def horn(b, x, y0, y1, r1, z=.2, rings=2):
    """A flaring trumpet along Y from y0 (small end) to y1 (the mouth); glowing rings round it."""
    L = y1 - y0
    b.lathe((x, y0, z), (x, y1, z), [(0, r1 * .2), (.45, r1 * .28), (.75, r1 * .55), (1, r1)], 8, ['umbra_2', 'umbra_2', 'umbra_3'], cap1='umbra_1')
    for k in range(rings):
        t = .55 + k * .2 if rings == 2 else .5 + k * .17
        rr = r1 * (.28 + (.55 - .28) * min(1, (t - .45) / .3)) if t < .75 else r1 * (.55 + (1 - .55) * (t - .75) / .25)
        b.lathe((x, y0 + L * t + .05, z), (x, y0 + L * t - .05, z), [(0, rr * 1.12), (1, rr * 1.12)], 8, 'umbra_glow')

def ear(b, x, y, R, spread, heading, ribs, z=.2, th=.08):
    """A flat fan with apex (x, y): radius R, `spread` degrees wide, pointing `heading` degrees from forward (clockwise), with ribs."""
    a0 = math.radians(heading - spread / 2); a1 = math.radians(heading + spread / 2)
    n = ribs
    arc = [(x + R * math.sin(a0 + (a1 - a0) * k / (n - 1)), y + R * math.cos(a0 + (a1 - a0) * k / (n - 1))) for k in range(n)]
    pts = [(x, y)] + arc
    if poly_area(pts) < 0: pts = pts[::-1]
    b.prism(pts, z - th, z, 'umbra_2', top='umbra_2')
    for px, py in arc: b.cyl((x, y, z + .02), (px, py, z + .02), .05, .035, 4, 'umbra_3')
    for p, q in zip(arc, arc[1:]): b.cyl((p[0], p[1], z + .02), (q[0], q[1], z + .02), .05, .05, 4, 'umbra_3')

def body(b, y0, y1, r, z=.2):
    b.lathe((0, y0, z), (0, y1, z), [(0, r * .4), (.3, r), (.7, r), (1, r * .5)], 6, 'umbra_1')

def scout(b):
    body(b, -1.2, 1.4, .3)
    horn(b, 0, 1.0, 2.1, .55)
    for sx in (-1, 1): ear(b, sx * .2, 0, 1.6, 100, sx * 130, 5)
    b.anchor('laser', (0, 2.1, .2)); b.anchor('engine', (0, -1.2, .1))

def worker(b):
    body(b, -2.6, 2.6, .5)
    horn(b, 0, 2.2, 3.4, .7)
    for y in (1.2, -.4):
        for sx in (-1, 1): ear(b, sx * .4, y, 2.6, 100, sx * 100, 6)
    b.ico(2, 1.0, lambda c, n, i: 'umbra_1' if abs(c.z) < .5 else 'umbra_2', scale=(.8, 1.2, .8), seed=2, center=(0, -2.6, .2))
    b.lathe((0, -2.6, .2), (0, -2.55, .2), [(0, .85), (1, .85)], 8, 'umbra_3')
    b.anchor('laser', (0, 3.4, .2)); b.anchor('engine', (0, -3.8, .2))

def warship(b):
    body(b, -4, 3.5, .7)
    horn(b, 0, 2.5, 6.0, 1.2, rings=3)
    for sx in (-1, 1):
        horn(b, sx * 1.4, 2.0, 4.4, .7, z=.2)
        ear(b, sx * .6, .5, 4.8, 110, sx * 125, 8)
    for x, y in ((0, 6.0), (-1.4, 4.4), (1.4, 4.4)): b.anchor('laser', (x, y, .2))
    b.anchor('engine', (0, -4.0, .2))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('umbra_' + role, 'alien', f, role)
