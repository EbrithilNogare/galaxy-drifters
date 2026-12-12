# Quill: sky-dwellers who flew before they spoke, so every ship is a wing of feathers (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials quill_1.._3 (hull, dark to light) and quill_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def vane(L, w, n, sweep=1.5):
    """Outline of one feather pointing +Y: leaf shaped, the edge notched into n barbs a side swept back. Counter-clockwise from the tip."""
    s = lambda t: math.sin(math.pi * min(1, t) ** .8) * (1 - .25 * t)
    left, right = [], []
    for i in range(n * 2 + 1):
        t = 1 - i / (n * 2)                          # tip to root
        notch = .8 if i % 2 else 1.0
        x = w / 2 * s(t) * notch
        y = t * L - sweep * x
        left.append((-x, y)); right.append((x, y))
    pts = left[:-1] + [(0, 0)] + right[::-1][1:]
    return pts

def feather(b, L, w, n, z=0.0, rz=0.0, loc=(0, 0), lift=0.0):
    """One feather from its root at loc, turned rz (0 = forward). lift: how far the tip rises."""
    with b.at((loc[0], loc[1], z), rz=rz):
        pts = vane(L, w, n)
        b.prism(pts, 0, .06, 'quill_2', top='quill_3')
        b.lathe((0, 0, .1), (0, L, .1 + lift), [(0, .07), (.6, .1), (1, .02)], 4, 'quill_3')

def scout(b):
    feather(b, 4.0, 1.7, 9, rz=0, loc=(0, -2.0))
    b.box(0, -1.9, 0, .5, .6, .3, 'quill_1', top='quill_3')
    b.prism([(-.12, 1.9), (0, 2.1), (.12, 1.9), (0, 1.75)], .05, .2, 'quill_glow')
    b.anchor('laser', (0, 2.0, .1)); b.anchor('engine', (0, -2.0, 0))

def worker(b):
    for sx in (-1, 1):
        for k in range(7):
            a = math.radians(10 + k * 10) * sx
            feather(b, 2.5 + k * .12, .7, 3, z=.05 * k, rz=-a, loc=(sx * .9, -.4), lift=.5)
    b.lathe((0, 1.4, .5), (0, -1.4, .5), [(0, .1), (.2, .85), (.5, .9), (.8, .8), (1, .1)], 8, ['quill_1', 'quill_2', 'quill_2', 'quill_1'])
    b.lathe((0, .08, .5), (0, -.08, .5), [(0, .95), (1, .95)], 8, 'quill_glow')
    for sx in (-1, 1):
        feather(b, 2.6, .6, 4, rz=math.radians(180) + sx * .15, loc=(sx * .2, -1.2), z=.02)
        b.prism([(sx * .5 - .08, -3.9), (sx * .5, -4.1), (sx * .5 + .08, -3.9)], .05, .15, 'quill_glow')
    b.lathe((0, 3.0, .5), (0, -1.5, .5), [(0, .02), (.2, .06), (1, .08)], 4, 'quill_3')
    b.anchor('laser', (0, 3.0, .3)); b.anchor('engine', (0, -1.6, .3))

def warship(b):
    b.prism([(0, 2.4), (-.8, -1.2), (0, -.5), (.8, -1.2)], 0, .5, 'quill_1', top='quill_3', inset=.12)
    b.box(0, 0, .5, .3, 2.6, .12, 'quill_3')
    b.prism([(0, 2.6), (-.12, 2.2), (0, 2.0), (.12, 2.2)], .1, .35, 'quill_3')
    for i, a in enumerate((-70, -35, 0, 35, 70)):
        L = 8.0 - abs(a) * .02
        feather(b, L, 1.7, 8, z=.05 * i, rz=-math.radians(a) * .95, loc=(math.sin(math.radians(a)) * .5, .6), lift=.15)
        ang = math.radians(a) * .95
        tx, ty = .5 * math.sin(math.radians(a)) + L * math.sin(ang), .6 + L * math.cos(ang)
        b.prism([(tx - .12, ty), (tx, ty + .15), (tx + .12, ty), (tx, ty - .15)], .1, .3, 'quill_glow')
        b.anchor('laser', (tx, ty, .2))
    for sx in (-1, 1):
        feather(b, 6.0, .8, 5, rz=math.radians(180) + sx * math.radians(12), loc=(sx * .3, -.8), z=.03)
    b.anchor('engine', (0, -2.2, 0))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('quill_' + role, 'alien', f, role)
