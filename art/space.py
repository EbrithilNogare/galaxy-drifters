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

def _craters(v, spots):
    """'floor', 'rim' or None for a direction: spots = (centre direction, angle in radians)."""
    for c, a in spots:
        d = math.acos(max(-1, min(1, v.dot(c))))
        if d < a: return 'floor'
        if d < a * 1.3: return 'rim'
    return None

def _spots(seed, n, lo, hi):
    rnd = random.Random(seed)
    return [(Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized(), math.radians(rnd.uniform(lo, hi))) for _ in range(n)]

def rocky(b):
    """Mars: three reds, dark plains, seven craters, a pale cap at the north pole."""
    off, off2 = Vector((3.7, 1.1, 8.2)), Vector((5.5, 6.1, 2.3))
    spots = _spots(11, 7, 7, 16)
    def face(c, n, i):
        v = c.normalized()
        if v.y > .94: return 'ice'
        k = _craters(v, spots)
        if k: return 'mars_2' if k == 'floor' else 'mars_3'
        if noise.noise(v * 1.1 + off2) > .22: return 'mars_2'                       # dark plains
        h = noise.noise(v * 2.2 + off) + .4 * noise.noise(v * 6 + off)
        return 'mars_2' if h < -.18 else 'mars_3' if h > .22 else 'mars_1'
    b.ico(4, 2.6, face, jitter=.04, seed=4)

def moon(b):
    """The Moon: grey patches, three dark plains, twelve craters with light rims."""
    off, off2 = Vector((9.1, 2.4, 1.7)), Vector((2.2, 7.7, 4.4))
    spots = _spots(7, 12, 6, 14)
    def face(c, n, i):
        v = c.normalized()
        k = _craters(v, spots)
        if k: return 'moon_2' if k == 'floor' else 'moon_3'
        if noise.noise(v * 1.0 + off2) > .24: return 'moon_2'                        # maria
        h = noise.noise(v * 2.5 + off) + .4 * noise.noise(v * 7 + off)
        return 'moon_2' if h < -.25 else 'moon_3' if h > .25 else 'moon_1'
    b.ico(4, 1.2, face, jitter=.05, seed=7)

def _earth():
    """The real Earth on a 1 degree grid (earth_land.py) and a helper that says how far the nearest land is."""
    import earth_land
    land = earth_land.mask()
    def at(lat, lon):
        return land[min(179, max(0, int(89.999 - lat)))][int((lon + 180) % 360)]
    def near(lat, lon, reach):
        """Degrees to the nearest land cell, searched out to reach."""
        best = 99
        for dy in range(-reach, reach + 1):
            for dx in range(-reach, reach + 1):
                d = math.hypot(dy, dx / max(.25, math.cos(math.radians(lat))))
                if d < best and d <= reach and at(lat + dy, lon + dx): best = d
        return best
    return at, near

# climate by box (lon0, lon1, lat0, lat1) -> material, first match wins; the palette is small, so mountains are rock, rain forest and boreal forest dark green, desert and tundra pale
_ZONES = [
    ('land_high', (70, 102, 27, 40)), ('land_high', (-80, -64, -46, 9)), ('land_high', (-125, -104, 36, 60)),    # Tibet and Himalaya, Andes, Rockies
    ('land_dry', (-17, 36, 15, 31)), ('land_dry', (36, 60, 14, 31)), ('land_dry', (78, 118, 36, 47)), ('land_dry', (68, 76, 24, 31)),   # Sahara, Arabia, Gobi, Thar
    ('land_dry', (115, 140, -32, -18)), ('land_dry', (12, 26, -28, -17)), ('land_dry', (-118, -103, 24, 36)), ('land_dry', (40, 51, 0, 12)),   # Australia, Kalahari, Sonora, Somalia
    ('land_dry', (-72, -64, -50, -38)), ('land_dry', (50, 70, 26, 42)),                                           # Patagonia, Iran and Turan
    ('land_dark', (-75, -48, -12, 4)), ('land_dark', (10, 30, -6, 5)), ('land_dark', (95, 155, -10, 8)), ('land_dark', (-92, -77, 7, 17)),   # Amazon, Congo, South-East Asia, Central America
]

def terran(b):
    """Earth as it is: the real continents and seas (Natural Earth land, 1 degree grid) on the same 1,280 faces, coloured by climate; a half see-through cloud shell above it."""
    at, near = _earth()
    off2, off3 = Vector((7.3, 2.2, 5.1)), Vector((0, 0, 0))
    def ground(c, n, i):
        v = c.normalized()
        lat = math.degrees(math.asin(v.y)); lon = (math.degrees(math.atan2(v.x, v.z)) + 20 + 180) % 360 - 180     # Africa and Europe in the middle of the game camera
        if at(lat, lon):
            if lat < -62 or (lat > 60 and -75 < lon < -10): return 'ice'          # Antarctica, Greenland
            for m, (x0, x1, y0, y1) in _ZONES:
                if x0 <= lon <= x1 and y0 <= lat <= y1: return m
            if lat > 68: return 'land_dry'                                       # tundra
            if lat > 52: return 'land_dark'                                      # boreal forest
            return 'land'
        if lat > 77 + 3 * noise.noise(v * 4 + off2): return 'ice'                # Arctic sea ice, ragged
        d = near(lat, lon, 14)
        return 'ocean_shallow' if d <= 4.5 else 'ocean' if d <= 14 else 'ocean_deep'
    b.ico(4, 3.4, ground, seed=3)
    def sky(c, n, i):
        v = c.normalized()
        warp = Vector((v.x, v.y + .25 * math.sin(v.x * 4 + v.z * 3), v.z))     # swirls
        band = noise.noise(Vector((warp.x * 1.1, warp.y * 3.4, warp.z * 1.1)) + off3) + .3 * noise.noise(v * 6 + off2)
        return 'cloud' if band > .3 else None
    b.ico(4, 3.58, sky, seed=3)

def gas(b, r=4.2, sub=4):
    """Bands across the view (the axis lies along +Y), so the camera from above sees stripes; wavy edges, and one oval storm south of the middle."""
    mats = ['sand_2', 'sand_4', 'sand_3', 'sand_1', 'sand_3', 'sand_4', 'sand_2', 'sand_4', 'sand_3', 'sand_1', 'sand_4', 'sand_3', 'sand_1', 'sand_2']
    off = Vector((2.3, 5.1, 7.7))
    storm = Vector((0, -.3, 1)).normalized()
    def face(c, n, i):
        v = c.normalized()
        dx, dy = math.degrees(math.atan2(v.x, v.z)) / 15, (math.degrees(math.asin(v.y)) + 17) / 8      # the storm's oval, 30 by 16 degrees
        q = math.hypot(dx, dy)
        if q < 1: return 'sand_4'
        if q < 1.3: return 'sand_3'
        y = (v.y + .06 * noise.noise(v * 5 + off)) * .5 + .5
        return mats[min(len(mats) - 1, max(0, int(y * len(mats))))]
    b.ico(sub, r, face, seed=5)

def ringed(b):
    gas(b, 3.8, 3)
    rnd = random.Random(21)
    with b.at(rx=math.radians(-28), rz=math.radians(18)):
        for r0, r1, m in ((4.8, 5.4, 'ring_2'), (5.6, 6.2, 'ring_1'), (6.3, 6.7, 'ring_3'), (6.8, 7.2, 'ring_2'), (7.35, 7.6, 'ring_1'), (7.65, 7.8, 'ring_3')):
            n = 24
            jit = [1 + rnd.uniform(-.012, .012) for _ in range(n)]
            o = [(r1 * jit[k] * math.cos(k * 2 * math.pi / n), r1 * jit[k] * math.sin(k * 2 * math.pi / n)) for k in range(n)]
            i = [(r0 * math.cos(k * 2 * math.pi / n), r0 * math.sin(k * 2 * math.pi / n)) for k in range(n)]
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
