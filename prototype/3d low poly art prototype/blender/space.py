# Space: suns, planets, the black hole (docs/design/11-models.md -> Space). Faceted balls with flat colour patches.
# Suns and planets lie in the background layer (not to scale); the black hole lies in the play plane, 30 cells across.
import math, random
from mathutils import Vector, noise
from catalog import draw

def patches(mats, scale=1.2, seed=0, cut=None):
    """Material per face from smooth noise on the face's direction: mats from low to high."""
    off = Vector((seed * 3.1, seed * 1.7, seed * .9))
    def m(c, n, i):
        if cut:
            r = cut(c, n)
            if r: return r
        v = noise.noise(c.normalized() * scale + off)
        k = min(len(mats) - 1, max(0, int((v + .5) * len(mats))))
        return mats[k]
    return m

def sun(b):
    b.ico(3, 5, patches(['sun_dark', 'sun', 'sun', 'sun_hot'], 2.2, 1), jitter=.04, seed=2)

def rocky(b):
    b.ico(3, 2.6, patches(['mars_2', 'mars_1', 'mars_3'], 1.8, 4), jitter=.07, seed=4)

def moon(b):
    b.ico(2, 1.2, patches(['moon_2', 'moon_1', 'moon_3'], 2.5, 7), jitter=.09, seed=7)

def terran(b):
    ice = lambda c, n: 'ice' if abs(c.normalized().y) > .86 else None
    b.ico(3, 3.4, patches(['ocean_deep', 'ocean', 'ocean', 'ocean_shallow', 'land', 'land_dark', 'land_dry'], 1.6, 3, ice), seed=3)
    rnd = random.Random(5)
    b.ico(3, 3.62, lambda c, n, i: 'cloud' if abs(c.normalized().y + .15) < .22 and rnd.random() < .55 else None, seed=3)

def gas(b, r=4.2):
    """Bands across the view (the axis lies along +Y), so the camera from above sees stripes."""
    n = 12
    prof = [(.5 - .5 * math.cos(math.pi * t / n), r * math.sin(math.pi * t / n)) for t in range(n + 1)]
    mats = ['sand_3', 'sand_2', 'sand_1', 'sand_4', 'sand_1', 'sand_2', 'sand_2', 'sand_4', 'sand_1', 'sand_4', 'sand_2', 'sand_3']
    b.lathe((0, -r, 0), (0, r, 0), prof, 14, mats)

def ringed(b):
    gas(b, 3.8)
    with b.at(rx=math.radians(-28), rz=math.radians(18)):
        for r0, r1, m in ((5.0, 6.0, 'ring_2'), (6.1, 7.2, 'ring_1'), (7.3, 7.8, 'ring_3')):
            o = [(r1 * math.cos(k * math.pi / 12), r1 * math.sin(k * math.pi / 12)) for k in range(24)]
            i = [(r0 * math.cos(k * math.pi / 12), r0 * math.sin(k * math.pi / 12)) for k in range(24)]
            b.ring(o, i, -.04, .04, m)

def hole(b):
    """A black ball, a thin bright ring tight round it, and a flat disc hot inside, tilted a little toward the camera."""
    rnd = random.Random(9)
    b.ico(2, 2.4, lambda c, n, i: 'hole', seed=1)
    with b.at(rx=math.radians(-18)):
        prev = None
        for r0, r1, m, z in ((2.7, 3.0, 'hole_ring', .05), (3.5, 5.2, 'hole_disc_1', .1), (5.5, 7.6, 'hole_disc_1', .1), (7.9, 10.0, 'hole_disc_2', .08),
                             (10.4, 12.5, 'hole_disc_2', .07), (12.9, 15, 'hole_disc_3', .06)):
            n = 24
            jit = [1 + rnd.uniform(-.04, .04) for _ in range(n)]
            o = [(r1 * jit[k] * math.cos(k * 2 * math.pi / n), r1 * jit[k] * math.sin(k * 2 * math.pi / n)) for k in range(n)]
            i = [(r0 * math.cos(k * 2 * math.pi / n), r0 * math.sin(k * 2 * math.pi / n)) for k in range(n)]
            b.ring(o, i, -z, z, m)

draw('sun_star', 'sun', sun)
draw('planet_rocky', 'planet', rocky)
draw('planet_terran', 'planet', terran)
draw('planet_gas', 'planet', gas)
draw('planet_moon', 'planet', moon)
draw('ringed_gas', 'ringed', ringed)
draw('hole_black', 'hole', hole)
