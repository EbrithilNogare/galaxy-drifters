# Bruum: a hive of insects, so every ship is wax cells (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials bruum_1.._3 and bruum_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from shipkit import hexagon
from catalog import draw

def cell(b, x, y, r, h, lid=False, glow=True, wall=.18):
    """One wax cell: a floor, a wall ring open at the top, honey glowing inside (or a wax lid over it)."""
    b.prism(hexagon(r, x, y), 0, .12, 'bruum_1', top='bruum_2')
    b.ring(hexagon(r, x, y), hexagon(r - wall, x, y), .12, h, 'bruum_2', top='bruum_3')
    if lid:
        b.prism(hexagon(r - wall, x, y), h - .02, h + .1, 'bruum_2', top='bruum_3')
        b.box(x, y, h + .1, .12, (r - wall) * 1.5, .08, 'bruum_3')
    elif glow:
        b.prism(hexagon(r - wall - .4, x, y), .12, .16, 'bruum_glow')

def grid(r, ring):
    """Cell centres of a hexagonal comb with `ring` rings round the middle (flat-topped cells, neighbours across the edges)."""
    D = r * math.sqrt(3)
    out = []
    for q in range(-ring, ring + 1):
        for s in range(-ring, ring + 1):
            if abs(q + s) > ring: continue
            # axis directions at 90 and 30 degrees
            x = D * (s * math.cos(math.radians(30)) + q * math.cos(math.radians(90)) * 0) 
            out.append((q, s))
    pts = []
    for q, s in out:
        a1, a2 = math.radians(90), math.radians(30)
        pts.append((D * (q * math.cos(a1) + s * math.cos(a2)), D * (q * math.sin(a1) + s * math.sin(a2)), max(abs(q), abs(s), abs(q + s))))
    return pts

def scout(b):
    r = 1.15
    for k, a in enumerate((90, 210, 330)):
        x, y = 1.15 * math.cos(math.radians(a)), 1.15 * math.sin(math.radians(a))
        cell(b, x, y, r, .75 if k == 0 else .6)
    b.anchor('laser', (0, 1.2, .5)); b.anchor('engine', (0, -1.5, .1))

def worker(b):
    r = 1.2
    for x, y, ring in grid(r, 1):
        if ring == 0:
            cell(b, x, y, r, 1.4)
            b.prism(hexagon(.35, x, y), 1.4, 1.65, 'bruum_3', top='bruum_3', inset=.08)
        else:
            front = y > .5
            cell(b, x, y, r, .6, lid=not front and y < 1.0, glow=front or y >= 1.0)
    b.anchor('laser', (0, 2.1, .6)); b.anchor('engine', (0, -3.2, .1))

def warship(b):
    r = 1.25
    tips = []
    for x, y, ring in grid(r, 2):
        if ring == 0:
            cell(b, x, y, r, 1.6, lid=True)
            b.ring([(x + (r - .5) * math.cos(k * math.pi / 3), y + (r - .5) * math.sin(k * math.pi / 3)) for k in range(6)], [(x + (r - .7) * math.cos(k * math.pi / 3), y + (r - .7) * math.sin(k * math.pi / 3)) for k in range(6)], 1.7, 1.8, 'bruum_glow')
        elif ring == 1:
            cell(b, x, y, r, .9)
        else:
            front = y > 1.0
            if front and abs(x) < 2.3:
                cell(b, x, y, r, .7, glow=False)
                b.lathe((x, y, .12), (x, y, 1.6), [(0, .35), (.8, .2), (1, .1)], 6, 'bruum_3', cap1='bruum_glow')
                tips.append((x, y))
            else:
                cell(b, x, y, r, .7 if front else .5)
    for x, y in tips: b.anchor('laser', (x, y, 1.6))
    b.anchor('engine', (0, -5.2, .2))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('bruum_' + role, 'alien', f, role)
