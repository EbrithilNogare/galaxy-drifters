# Aerith: gas-giant floaters who never touched ground, so every ship is a balloon (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials aerith_1.._3 and aerith_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from shipkit import hexagon
from catalog import draw

def envelope(b, x, y, z, L, w, h, bands=True):
    """An eight-sided ellipsoid along Y, banded."""
    prof = [(0, .02), (.12, .62), (.3, .94), (.5, 1.0), (.7, .94), (.88, .62), (1, .02)]
    mats = ['aerith_2', 'aerith_3', 'aerith_2', 'aerith_3', 'aerith_2', 'aerith_3'] if bands else 'aerith_3'
    with b.at((x, y, z), scale=(w / L, 1, h / L)):
        b.lathe((0, -L / 2, 0), (0, L / 2, 0), [(t, r * L / 2) for t, r in prof], 8, mats)

def lamp(b, x, y, z, r=.1):
    b.ico(1, r, lambda c, n, i: 'aerith_glow', seed=1, center=(x, y, z))

def scout(b):
    envelope(b, 0, 0, .8, 3.4, 1.8, 1.4)
    b.prism([(0, -1.7), (-.04, -1.7), (-.04, -.7), (0, -.7)], .8, 1.8, 'aerith_1')
    b.box(0, -1.4, .79, 1.0, .9, .04, 'aerith_1')
    b.prism([(-.6, -1.75), (.6, -1.75), (0, -.9)], .78, .82, 'aerith_1')
    b.box(0, 1.9, -.2, .5, .7, .45, 'aerith_1', top='aerith_2')
    b.cyl((0, 1.55, .35), (0, 1.8, .22), .05, .05, 4, 'aerith_1')
    lamp(b, 0, 2.25, -.1)
    b.anchor('laser', (0, 2.0, -.2)); b.anchor('engine', (0, -1.7, .8))

def worker(b):
    for i, x in enumerate((-1.5, 0, 1.5)):
        envelope(b, x, 0, 1.0 + (.2 if i == 1 else 0), 6.0, 1.6, 1.6)
    for y in (2, 0, -2): b.box(0, y, .9, 4.6, .16, .12, 'aerith_1')
    b.box(0, -2.2, -.4, 2.2, 3.6, .3, 'aerith_1', top='aerith_2')
    for sx in (-1, 1):
        for y in (-3.8, -.7): lamp(b, sx * 1.0, y, .0, .12)
    b.anchor('laser', (0, 3.2, 1.0)); b.anchor('engine', (0, -3.8, -.3))

def warship(b):
    with b.at((0, 0, 1.4), scale=(1, 1, .45)):
        b.ico(2, 4.0, lambda c, n, i: 'aerith_2' if (c.x * 3 + c.y * 5) % 1.4 > .7 else 'aerith_3', seed=2)
    for k in range(6):
        a = k * math.pi / 3
        x, y = 4.6 * math.cos(a), 4.6 * math.sin(a)
        b.ico(1, 1.4, lambda c, n, i: 'aerith_3', seed=k, center=(x, y, 1.1))
        b.cyl((x * .72, y * .72, 1.1), (x, y, 1.1), .1, .1, 4, 'aerith_1')
    ring = [(5.6 * math.cos(k * math.pi / 12), 5.6 * math.sin(k * math.pi / 12)) for k in range(24)]
    inner = [(3.4 * math.cos(k * math.pi / 12), 3.4 * math.sin(k * math.pi / 12)) for k in range(24)]
    b.ring(ring, inner, -.4, -.1, 'aerith_1', top='aerith_2')
    guns = []
    for k in range(8):
        a = math.radians(90 + k * 45)
        x, y = 5.9 * math.cos(a), 5.9 * math.sin(a)
        b.box(x, y, -.55, .7, .7, .5, 'aerith_1', top='aerith_2')
        lamp(b, x, y, .05, .12)
        if abs(math.degrees(a) - 90) % 360 in (0, 45, 315): guns.append((x, y))
    for x, y in ((0, 5.9), (4.17, 4.17), (-4.17, 4.17)): b.anchor('laser', (x, y, -.3))
    b.anchor('engine', (0, -5.9, -.3))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('aerith_' + role, 'alien', f, role)
