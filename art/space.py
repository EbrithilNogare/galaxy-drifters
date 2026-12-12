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

def _fbm(c, off, scale):
    """Two layers of noise on a direction: the big shapes and the small ones."""
    v = c.normalized()
    return noise.noise(v * scale + off) + .35 * noise.noise(v * scale * 3.3 + off * 1.7)

def terran(b):
    """Earth: sea, coasts, land that climbs from beach to snow, ragged ice caps, and a half see-through cloud shell above it."""
    off, off2, off3 = Vector((3.1, 1.7, .9)), Vector((7.3, 2.2, 5.1)), Vector((1.4, 9.2, 3.3))
    def ground(c, n, i):
        v = c.normalized()
        h = _fbm(v, off, 1.25)
        if abs(v.y) > .9 + .06 * noise.noise(v * 4 + off2): return 'ice'
        if h < -.24: return 'ocean_deep'
        if h < -.12: return 'ocean'
        if h < -.02: return 'ocean_shallow'
        if h < .05: return 'land_dry'
        if h > .62: return 'ice'
        if h > .34: return 'land_dark'
        if abs(v.y) < .3 and noise.noise(v * 2.4 + off2) > .12: return 'land_dry'
        return 'land'
    b.ico(4, 3.4, ground, seed=3)
    def sky(c, n, i):
        v = c.normalized()
        warp = Vector((v.x, v.y + .25 * math.sin(v.x * 4 + v.z * 3), v.z))     # swirls
        band = noise.noise(Vector((warp.x * 1.1, warp.y * 3.4, warp.z * 1.1)) + off3) + .3 * noise.noise(v * 6 + off2)
        return 'cloud' if band > .3 else None
    b.ico(4, 3.58, sky, seed=3)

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
