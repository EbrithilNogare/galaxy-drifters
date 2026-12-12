# Pyrrh: volcanic crust dwellers who live in the cracks, so every ship is cooled slabs over lava (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials pyrrh_1.._3 and pyrrh_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math, random
from kit import offset_poly, poly_area
from shipkit import hexagon
from catalog import draw

def clip(poly, a, b, c):
    """Keep the part of poly with a*x + b*y <= c (Sutherland-Hodgman)."""
    out = []
    for i in range(len(poly)):
        p, q = poly[i], poly[(i + 1) % len(poly)]
        fp, fq = a * p[0] + b * p[1] - c, a * q[0] + b * q[1] - c
        if fp <= 0: out.append(p)
        if fp * fq < 0:
            t = fp / (fp - fq)
            out.append((p[0] + t * (q[0] - p[0]), p[1] + t * (q[1] - p[1])))
    return out

def voronoi(seeds, rx, ry, n=20):
    """Cells of the seeds inside the ellipse rx x ry."""
    boundary = [(rx * math.cos(k * 2 * math.pi / n), ry * math.sin(k * 2 * math.pi / n)) for k in range(n)]
    cells = []
    for i, (sx, sy) in enumerate(seeds):
        cell = boundary
        for j, (tx, ty) in enumerate(seeds):
            if i == j: continue
            a, b2 = tx - sx, ty - sy
            cell = clip(cell, a, b2, (tx * tx + ty * ty - sx * sx - sy * sy) / 2)
            if len(cell) < 3: break
        if len(cell) >= 3: cells.append(((sx, sy), cell))
    return cells

def field(b, rx, ry, n, seed, hmin, hmax, gap=.07, big=None, spires=0):
    rnd = random.Random(seed)
    nx, ny = max(3, round(math.sqrt(n * rx / ry))), max(3, round(math.sqrt(n * ry / rx)))
    seeds = [(0, 0)] if big else []                                    # one seed per square of a jittered grid, those inside the ellipse
    for i in range(nx):
        for j in range(ny):
            x = -rx + (i + .5) * 2 * rx / nx + rnd.uniform(-.3, .3) * 2 * rx / nx
            y = -ry + (j + .5) * 2 * ry / ny + rnd.uniform(-.3, .3) * 2 * ry / ny
            if (x / rx) ** 2 + (y / ry) ** 2 < .8 and (not big or math.hypot(x / rx, y / ry) > .35): seeds.append((x, y))
    outer = [(rx * math.cos(k * 2 * math.pi / 20), ry * math.sin(k * 2 * math.pi / 20)) for k in range(20)]
    b.prism(outer, -.1, 0, 'pyrrh_glow')
    tops = []
    for (sx, sy), cell in voronoi(seeds, rx, ry):
        if poly_area(cell) < 0: cell = cell[::-1]
        if poly_area(cell) < .25: continue
        h = rnd.uniform(hmin, hmax) * (1.3 if big and (sx, sy) == (0, 0) else 1.0)
        m = 'pyrrh_3' if h > (hmin + hmax) * .62 else 'pyrrh_2' if h > (hmin + hmax) * .4 else 'pyrrh_1'
        a0 = poly_area(cell)
        cell = offset_poly(cell, gap)
        if poly_area(cell) < .45 * a0: continue                      # a sliver: left out, the lava shows
        b.prism(cell, 0, h, 'pyrrh_1', top=m)
        tops.append((sx, sy, h))
    return tops

def scout(b):
    tops = field(b, 2.0, 1.5, 6, 3, .3, .7)
    b.anchor('laser', (0, 1.8, .7)); b.anchor('engine', (0, -1.7, 0))

def worker(b):
    tops = field(b, 3.5, 2.6, 13, 5, .4, .9, big=True)
    for x, y in ((-.5, .4), (.4, 0), (-.2, -.7)): b.box(x, y, 1.1, .6, .6, .5, 'pyrrh_1', top='pyrrh_2')
    b.anchor('laser', (0, 3.2, .7)); b.anchor('engine', (0, -3.2, 0))

def warship(b):
    tops = field(b, 6.0, 4.5, 26, 11, .5, 1.3)
    front = sorted(tops, key=lambda t: -(t[1] - abs(t[0]) * .3))[:4]
    for x, y, h in front:
        b.lathe((x, y, h), (x, y, h + 2.2), [(0, .5), (.9, .2), (1, .12)], 6, 'pyrrh_3', cap1='pyrrh_glow')
        b.anchor('laser', (x, y, h + 2.2))
    b.anchor('engine', (0, -5.6, 0))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('pyrrh_' + role, 'alien', f, role)
