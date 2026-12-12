# Vireo: patient plant minds, so every ship is leaves on a stem (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials vireo_1.._3 and vireo_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def leaf_pts(L, w):
    """A pointed lens, base at (0, 0), tip at (0, L), widest at 40 % of the length. Counter-clockwise from the tip."""
    ts = [1.0, .85, .7, .55, .4, .25, .12, 0.0]
    wid = [0, .45, .8, .97, 1.0, .85, .5, 0]
    left = [(-w / 2 * k, t * L) for t, k in zip(ts, wid)]
    right = [(w / 2 * k, t * L) for t, k in zip(ts, wid)]
    return left[:-1] + [(0, 0)] + right[::-1][1:]

def leaf(b, x, y, z, L, w, heading, tilt=0.0):
    """A leaf from its base at (x, y), pointing `heading` degrees clockwise from forward; midrib and veins on top."""
    with b.at((x, y, z), rz=-math.radians(heading), rx=math.radians(tilt)):
        b.prism(leaf_pts(L, w), 0, .06, 'vireo_2', top='vireo_3')
        b.box(0, L * .5, .06, .1, L * .95, .06, 'vireo_2')
        for k in range(1, 5):
            t = k * .17; wd = w * .4 * (1 - abs(t - .4) * .8)
            for sx in (-1, 1):
                b.prism([(0, t * L), (sx * wd, t * L + wd * .8), (sx * wd, t * L + wd * .8 + .05), (0, t * L + .05)], .06, .09, 'vireo_2')

def pod(b, x, y, z, r, glow=True):
    b.ico(1, r, lambda c, n, i: 'vireo_1', scale=(.8, 1.2, .8), seed=1, center=(x, y, z))
    if glow: b.lathe((x, y + .05, z), (x, y - .05, z), [(0, r * .85), (1, r * .85)], 6, 'vireo_glow')

def stem(b, y0, y1, r0, r1, z=.15):
    b.lathe((0, y0, z), (0, y1, z), [(0, r0), (1, r1)], 6, 'vireo_1')

def scout(b):
    stem(b, -1.4, -.4, .1, .1, z=.08)
    leaf(b, 0, -.5, .0, 3.2, 2.2, 0)
    pod(b, 0, -1.7, .12, .35)
    b.anchor('laser', (0, 2.7, .1)); b.anchor('engine', (0, -1.9, .1))

def worker(b):
    stem(b, -3.3, 3.3, .18, .1)
    for y, L in ((1.8, 2.2), (.2, 2.0), (-1.4, 1.8)):
        for sx in (-1, 1): leaf(b, sx * .1, y, .1, L, 1.0, sx * 55)
    for sx in (-1, 1): pod(b, sx * .8, -3.1, .3, .75)
    b.anchor('laser', (0, 3.3, .15)); b.anchor('engine', (0, -3.4, .1))

def warship(b):
    stem(b, -5.5, 5.5, .3, .12)
    thorns = []
    for k in range(7):
        y = -4 + k * 8 / 6
        L = 4.0 - k * .4; w = 1.3 - k * .1
        for sx in (-1, 1):
            leaf(b, sx * .12, y, .1 + k * .01, L, w, sx * 50)
            if k >= 3:
                tx, ty = sx * .5, y + .3
                b.lathe((tx, ty, .15), (sx * .9, ty + 1.0, .25), [(0, .2), (1, .04)], 5, 'vireo_1', cap1='vireo_glow')
                thorns.append((sx * .9, ty + 1.0, .25))
    pod(b, 0, 5.7, .25, .7)
    for t in thorns[-4:]: b.anchor('laser', t)
    b.anchor('engine', (0, -5.5, .1))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('vireo_' + role, 'alien', f, role)
