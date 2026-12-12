# Myrr: one fungal network with many bodies, so every ship is a mushroom (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials myrr_1.._3 and myrr_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def cap(b, x, y, z, r, h, bumps=0, rim=True):
    """A domed cap: the dome, a glowing rim ring under its edge, a lighter patch and bumps on top."""
    b.lathe((x, y, z), (x, y, z + h), [(0, r), (.12, r * .97), (.4, r * .82), (.75, r * .5), (1, r * .14)], 8, ['myrr_2', 'myrr_2', 'myrr_2', 'myrr_3'])
    if rim: b.lathe((x, y, z - .02), (x, y, z + .05), [(0, r * 1.0), (1, r * 1.0)], 8, 'myrr_glow')
    for k in range(bumps):
        a = k * 2 * math.pi / bumps
        b.lathe((x + r * .38 * math.cos(a), y + r * .38 * math.sin(a), z + h * .55), (x + r * .38 * math.cos(a), y + r * .38 * math.sin(a), z + h * .8), [(0, r * .16), (1, r * .05)], 5, 'myrr_3')

def stalk(b, y0, y1, r0, r1, z=.2, rings=2):
    b.lathe((0, y0, z), (0, y1, z), [(0, r0), (1, r1)], 6, 'myrr_1')
    for k in range(rings):
        t = (k + 1) / (rings + 1); y = y0 + (y1 - y0) * t
        b.lathe((0, y + .06, z), (0, y - .06, z), [(0, r0 * (1 - t * .5) * 1.25), (1, r0 * (1 - t * .5) * 1.25)], 6, 'myrr_2')

def scout(b):
    cap(b, 0, .4, .1, 1.2, .8, bumps=3)
    stalk(b, -.6, -2.0, .35, .2)
    b.anchor('laser', (0, 1.6, .4)); b.anchor('engine', (0, -2.0, .2))

def worker(b):
    stalk(b, 3.0, -3.0, .5, .35, z=.4, rings=3)
    for i, (y, r) in enumerate(((1.6, 2.2), (0, 2.0), (-1.5, 1.7))):
        z = .15 + i * .3
        pts = [(0, y - r * .35)] + [(r * math.sin(math.radians(a)), y + r * .6 * math.cos(math.radians(a))) for a in range(-90, 91, 30)]
        b.prism(pts, z, z + .25, 'myrr_2', top='myrr_3', inset=.1)                  # a half-disc shelf, flat side to the trunk
        for k in range(2):                                                          # spore sacs hanging on the outer edge
            a = math.radians(-60 + k * 120)
            sx, sy = r * math.sin(a) * .95, y + r * .6 * math.cos(a)
            b.lathe((sx, sy, z), (sx, sy, z - .35), [(0, .3), (.6, .3), (1, .08)], 5, 'myrr_glow')
    b.anchor('laser', (0, 3.0, .3)); b.anchor('engine', (0, -3.0, .2))

def warship(b):
    cap(b, 0, 0, .3, 3.6, 1.6, bumps=0)
    for ring, (rr, n) in enumerate(((2.3, 8), (1.4, 5))):
        for k in range(n):
            a = k * 2 * math.pi / n + ring * .3
            x, y = rr * math.cos(a), rr * math.sin(a)
            b.lathe((x, y, 1.0 + ring * .3), (x, y, 1.45 + ring * .3), [(0, .45), (1, .1)], 5, 'myrr_3')
    b.lathe((0, 0, 1.6), (0, 0, 2.1), [(0, .5), (1, .12)], 6, 'myrr_3')
    for k in range(12):
        a = k * math.pi / 6 + .26
        x, y = 5.0 * math.cos(a), 5.0 * math.sin(a)
        b.lathe((x, y, .05), (x, y, .35), [(0, .15), (1, .3)], 5, 'myrr_1')
        cap(b, x, y, .3, .8, .5)
    for sx in (-1, 1, 0):
        b.lathe((sx * 1.0, 2.8, .9), (sx * 1.3, 5.2, .9), [(0, .22), (1, .14)], 5, 'myrr_1', cap1='myrr_glow')
        b.anchor('laser', (sx * 1.3, 5.2, .9))
    b.anchor('engine', (0, -4.0, .3))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('myrr_' + role, 'alien', f, role)
