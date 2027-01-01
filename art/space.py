# Space: suns, planets, the black hole (docs/design/11-models.md -> Space). Faceted balls with flat colour patches.
# Suns and planets lie in the background layer (not to scale); the black hole lies in the play plane, 30 cells across.
import math, random
import bmesh
from mathutils import Matrix, Vector, noise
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
    b.radial = (0, 0, 0)
    b.ico(3, 5, patches(['sun_dark', 'sun', 'sun', 'sun_hot'], 2.2, 1), jitter=.04, seed=2)

def burnt(b):
    """A star that went out (art/specs/sun_burnt.md): plates over a glowing layer, torn open toward +z, a last ember inside."""
    with b.flat():
        rnd = random.Random(23); R, UNDER = 4.75, 4.42
        mouth = Vector((.26, -.34, .90)).normalized(); wide = math.radians(38)
        seeds = []
        while len(seeds) < 44:                                                                              # plates of uneven size: the seeds keep a little apart, no more
            v = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized()
            if all(v.angle(s) > .27 for s in seeds): seeds.append(v)
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1)
        for v in bm.verts: v.co = (v.co + Vector([rnd.uniform(-.03, .03) for _ in range(3)])).normalized()
        owner = {f: max(range(len(seeds)), key=lambda k: f.calc_center_median().normalized().dot(seeds[k])) for f in bm.faces}
        rim = [e for e in bm.edges if len({owner[f] for f in e.link_faces}) > 1]; beside = {}
        for e in rim: beside.setdefault(e.verts[0], []).append(e.verts[1]); beside.setdefault(e.verts[1], []).append(e.verts[0])
        for _ in range(3):                                                                                  # the breaks run in long lines, not in the teeth of the triangles
            new = {v: (v.co * .4 + sum((w.co for w in ws), Vector()) / len(ws) * .6).normalized() for v, ws in beside.items()}
            for v, co in new.items(): v.co = co
        seen = lambda c: c.z > -.62                                                                         # the game never looks at it from below
        def ball(r, m, keep=lambda c: True, sub=3):                                                         # the glowing layer, the ember
            g = bmesh.new(); bmesh.ops.create_icosphere(g, subdivisions=sub, radius=r); at = [b.vert(v.co) for v in g.verts]; g.verts.index_update()
            for f in g.faces:
                if keep(f.calc_center_median().normalized()): b.face([at[v.index] for v in f.verts], m if m != 'star_ember' or rnd.random() < .5 else 'star_crust')
            g.free()
        ball(UNDER + .16, 'star_crack', lambda c: c.angle(mouth) > wide * 1.02 and seen(c))
        ball(1.7, 'star_ember', sub=2)                                                                   # a coal: half of it is cold already
        ball(UNDER - .45, 'star_crust', lambda c: c.angle(mouth) > wide * .9, sub=2)                               # the shell's inner wall hides the glowing layer from inside
        for k, mid in enumerate(seeds):
            off = mid.angle(mouth); faces = [f for f in bm.faces if owner[f] == k]
            if not faces or off < wide * .72 or not seen(mid): continue
            lip = max(0.0, 1 - max(0.0, off - wide * .72) / .5)                                             # 1 at the hole, 0 away from it
            up = rnd.uniform(.0, .22) + lip * rnd.uniform(.1, .75); gap = rnd.uniform(.06, .13) + .02 * lip; m = 'star_crust_light' if up > .14 and rnd.random() < .7 else 'star_crust'
            away = (mid - mouth * mid.dot(mouth)); away = away.normalized() if away.length > 1e-3 else Vector((1, 0, 0)); lean = away * lip * rnd.uniform(.3, .8)
            hinge = mid.cross(mouth); turn = Matrix.Rotation(-lip * rnd.uniform(.15, .7), 3, hinge.normalized()) if hinge.length > 1e-3 else Matrix.Identity(3)
            def put(v, r):
                p = v.lerp(mid, gap).normalized() * r; c = mid * R
                return c + turn @ (p - c) + mid * up + lean
            top, low = {}, {}
            for f in faces:
                for v in f.verts:
                    if v not in top: top[v] = b.vert(put(v.co, R + rnd.uniform(-.04, .05))); low[v] = b.vert(put(v.co, UNDER - .1 - .25 * lip))
            for f in faces: b.face([top[v] for v in f.verts], m)
            for f in faces:
                for e in f.loops:
                    other = [g for g in e.edge.link_faces if g is not f]
                    if other and owner[other[0]] == k: continue
                    p, q = e.vert, e.link_loop_next.vert
                    b.face([top[q], top[p], low[p], low[q]], 'star_crust')
                if lip > .2: b.face([low[v] for v in reversed(f.verts)], 'star_crust')                       # a raised plate shows its underside
        bm.free()
        side = mouth.orthogonal().normalized(); across = mouth.cross(side)
        for k in range(10):                                                                                  # what broke off floats over the hole and drifts away on one side
            a = rnd.uniform(-1.5, 1.7); far = rnd.uniform(1.6, 4.4); s = rnd.uniform(.2, .85) * (1.15 - far * .13)
            c = mouth * rnd.uniform(4.7, 6.3) + side * math.cos(a) * far + across * math.sin(a) * far
            with b.at(tuple(c), rz=rnd.uniform(0, 6), rx=rnd.uniform(-.9, .9)):
                b.prism([(-s, -s * .5), (s * .7, -s * .75), (s * 1.1, s * .25), (0, s * .8), (-s * .8, s * .45)], -.22 * s, .22 * s, 'star_crust', top=rnd.choice(('star_crust', 'star_crust_light')))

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
    b.radial = (0, 0, 0)
    off, off2 = Vector((3.7, 1.1, 8.2)), Vector((5.5, 6.1, 2.3))
    spots = _spots(11, 7, 7, 16)
    def face(c, n, i):
        v = c.normalized()
        if v.y > .94: return 'mars_ice'
        k = _craters(v, spots)
        if k: return 'mars_2' if k == 'floor' else 'mars_3'
        if noise.noise(v * 1.1 + off2) > .22: return 'mars_2'                       # dark plains
        h = noise.noise(v * 2.2 + off) + .4 * noise.noise(v * 6 + off)
        return 'mars_2' if h < -.18 else 'mars_3' if h > .22 else 'mars_1'
    b.ico(4, 2.6, face, jitter=.04, seed=4)

def moon(b):
    """The Moon: grey patches, three dark plains, twelve craters with light rims."""
    b.radial = (0, 0, 0)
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

# ---- Earth: the real continents as their own faces over a smooth sea, turned once so Africa and Europe face the game camera
EARTH_FACES = (15, 15)      # latitude, longitude (degrees) in the middle of what the game camera sees of Earth: Africa and Europe, north up
EARTH_BACK = -2            # no face is left out: the whole ball, seen from any side (playtest 5)
LAND_BACK = -2
EARTH_R = 3.4               # the ground; the land lies 0.6% above the sea
EARTH_CLOUDS = 3.45         # the cloud shell, low, so its patches do not stand out of the outline
COAST_TOL = .8              # degrees: how far the drawn coast may leave the 1 degree outline (Douglas-Peucker)
ISLAND_MIN = 3.0            # square degrees: smaller islands are left out
LAND_STEP = 10.0            # degrees between the inner points of the land (they bend it round the ball)

def earth_view():
    """(toward the camera, screen up) in model space for the Earth backdrop of Sol, from the game's camera (art.camera: height and back
    in cells, looking north) and the backdrop's place (data/systems.json: x, y, depth). Unity = (-x, z, -y) of Blender (glTF, glTFast)."""
    import json, os
    from shipkit import gdd, HERE
    cam = gdd('art.camera')
    sol = json.load(open(os.path.join(HERE, '..', 'data', 'systems.json')))[0]
    e = next(d for d in sol['backdrop'] if d.get('model') == 'planet_terran')
    rel = Vector((0 - e['x'], cam['height'] + e['depth'], -cam['back'] - e['y']))         # Unity: from the planet to the camera (the ship at the start)
    to_cam = Vector((-rel.x, -rel.z, rel.y)).normalized()
    look = Vector((0, cam['back'], -cam['height']))                                       # Unity: the camera looks from (0, height, -back) at the ship
    look = Vector((-look.x, -look.z, look.y)).normalized()
    up = Vector((0, 0, 1)); up = (up - up.dot(look) * look).normalized()                  # the camera's up (Unity's LookRotation with world up)
    north = (up - up.dot(to_cam) * to_cam).normalized()
    return to_cam, north

def _geo(lat, lon):
    la, lo = math.radians(lat), math.radians(lon)
    return Vector((math.cos(la) * math.cos(lo), math.cos(la) * math.sin(lo), math.sin(la)))

def earth_frame():
    """(to_world, to_geo): turn a geographic unit vector into model space and back, so EARTH_FACES lies toward the camera, north up the screen."""
    f, u = earth_view()
    c0 = _geo(*EARTH_FACES)
    t0 = (Vector((0, 0, 1)) - c0.z * c0).normalized()
    w0, wf = c0.cross(t0), f.cross(u)
    def to_world(p): return p.dot(c0) * f + p.dot(t0) * u + p.dot(w0) * wf
    def to_geo(v):
        p = v.dot(f) * c0 + v.dot(u) * t0 + v.dot(wf) * w0
        return math.degrees(math.asin(max(-1, min(1, p.z / p.length)))), math.degrees(math.atan2(p.y, p.x))
    return to_world, to_geo

def coast_loops():
    """The coastlines as closed loops of (lon, lat), traced round the 1 degree land grid (marching squares through the cell middles,
    so the steps become 45 degree cuts), simplified to COAST_TOL; islands under ISLAND_MIN dropped."""
    import earth_land
    land = earth_land.mask()
    def s(i, j): return 1 if 0 <= i < 180 and 0 <= j < 360 and land[i][j] else 0
    adj = {}
    def seg(p, q):
        adj.setdefault(p, []).append(q); adj.setdefault(q, []).append(p)
    for i in range(-1, 180):
        for j in range(-1, 360):
            a, b_, c, d = s(i, j), s(i, j + 1), s(i + 1, j + 1), s(i + 1, j)
            T, R, Bm, L = (2 * i, 2 * j + 1), (2 * i + 1, 2 * j + 2), (2 * i + 2, 2 * j + 1), (2 * i + 1, 2 * j)
            k = a * 8 + b_ * 4 + c * 2 + d
            for p, q in {1: [(L, Bm)], 2: [(Bm, R)], 3: [(L, R)], 4: [(T, R)], 5: [(T, L), (Bm, R)], 6: [(T, Bm)], 7: [(T, L)],
                         8: [(T, L)], 9: [(T, Bm)], 10: [(T, R), (L, Bm)], 11: [(T, R)], 12: [(L, R)], 13: [(Bm, R)], 14: [(L, Bm)]}.get(k, []):
                seg(p, q)
    loops, seen = [], set()
    for start in adj:
        if start in seen: continue
        loop, prev, cur = [start], None, start
        seen.add(start)
        while True:
            nxt = [q for q in adj[cur] if q != prev and (q not in seen or (q == start and len(loop) > 2))]
            if not nxt: break
            prev, cur = cur, nxt[0]
            if cur == start: break
            seen.add(cur); loop.append(cur)
        loops.append([(-179.5 + q[1] / 2, max(-90, min(90, 89.5 - q[0] / 2))) for q in loop])
    def dp(pts):
        if len(pts) < 3: return pts
        (x0, y0), (x1, y1) = pts[0], pts[-1]
        L = math.hypot(x1 - x0, y1 - y0) or 1e-9
        k, dmax = 0, -1
        for i in range(1, len(pts) - 1):
            d = abs((x1 - x0) * (y0 - pts[i][1]) - (x0 - pts[i][0]) * (y1 - y0)) / L
            if d > dmax: k, dmax = i, d
        return dp(pts[:k + 1])[:-1] + dp(pts[k:]) if dmax > COAST_TOL else [pts[0], pts[-1]]
    out = []
    for lp in loops:
        if abs(poly_area(lp)) < ISLAND_MIN: continue
        far = max(range(len(lp)), key=lambda i: (lp[i][0] - lp[0][0]) ** 2 + (lp[i][1] - lp[0][1]) ** 2)
        simple = dp(lp[:far + 1])[:-1] + dp(lp[far:] + [lp[0]])[:-1]
        if len(simple) >= 3: out.append(simple)
    return out, land

def poly_area(p):
    return sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p))) / 2

def _inside(loops, x, y):
    c = False
    for poly in loops:
        n = len(poly)
        for i in range(n):
            (x1, y1), (x2, y2) = poly[i], poly[(i + 1) % n]
            if (y1 > y) != (y2 > y) and x < x1 + (y - y1) * (x2 - x1) / (y2 - y1): c = not c
    return c

ZONE_EDGE = 6.0             # degrees between the points of a climate border; each point wanders up to ZONE_WANDER, so no desert is a box
ZONE_WANDER = 3.0

def _wander(x, y, k):
    return ZONE_WANDER * noise.noise(Vector((x * .09, y * .09, 4.1 + k)))

def climate():
    """The climate borders as polygons and lines in (lon, lat): [(material, polygon)] from _ZONES, and the tundra and boreal lines
    [(material, [(lon, lat)])], all wandering a little; they go into the land's triangulation as edges, so a colour never crosses them."""
    zones = []
    for m, (x0, x1, y0, y1) in _ZONES:
        c = [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
        pts = []
        for i in range(4):
            (ax, ay), (bx, by) = c[i], c[(i + 1) % 4]
            n = max(1, int(math.hypot(bx - ax, by - ay) / ZONE_EDGE))
            for k in range(n):
                x, y = ax + (bx - ax) * k / n, ay + (by - ay) * k / n
                pts.append((x + _wander(x, y, 0), y + _wander(x, y, 1)))
        zones.append((m, pts))
    lines = [(m, [(-180 + k * ZONE_EDGE, lat + _wander(k * ZONE_EDGE, lat, 2)) for k in range(int(360 / ZONE_EDGE) + 1)]) for m, lat in (('land_dry', 68), ('land_dark', 52))]
    return zones, lines

def _above(line, lon, lat):
    k = min(len(line) - 2, max(0, int((lon + 180) / ZONE_EDGE)))
    (xa, ya), (xb, yb) = line[k], line[k + 1]
    return lat > ya + (yb - ya) * (lon - xa) / (xb - xa)

def _land_colour(lon, lat, zones, lines, greenland):
    if lat < -60 or greenland: return 'ice'                              # Antarctica, Greenland
    for m, poly in zones:
        if _inside([poly], lon, lat): return m
    for m, line in lines:                                                # tundra (68 N), boreal forest (52 N)
        if _above(line, lon, lat): return m
    return 'land'

def terran(b, balls=4):
    """Earth as it is, seen from one side: a smooth sea ball coloured by depth, the real continents (Natural Earth, art/earth_land.py)
    as their own faces just above it, coloured by climate, ice caps, and a half see-through cloud shell; Africa and Europe face the game camera."""
    b.radial = (0, 0, 0)
    from mathutils.geometry import delaunay_2d_cdt
    at, near = _earth()
    to_world, to_geo = earth_frame()
    f, _ = earth_view()
    off2, off3 = Vector((7.3, 2.2, 5.1)), Vector((0, 0, 0))
    def sea(c, n, i):
        v = c.normalized()
        if v.dot(f) < EARTH_BACK: return None
        lat, lon = to_geo(v)
        if lat > 77 + 3 * noise.noise(v * 4 + off2): return 'ice'               # Arctic sea ice, ragged
        if at(lat, lon): return 'ocean_shallow'                                 # under the land: the shelf shows round the coast
        d = near(lat, lon, 14)
        return 'ocean_shallow' if d <= 4.5 else 'ocean' if d <= 14 else 'ocean_deep'
    b.ico(balls, EARTH_R, sea, seed=3)
    n_sea = len(b.f)
    loops, land = coast_loops()
    zones, lines = climate()
    pts, edges = [], []
    for lp in loops + [p for _, p in zones]:
        k = len(pts); pts += [Vector(p) for p in lp]
        edges += [(k + i, k + (i + 1) % len(lp)) for i in range(len(lp))]
    for _, ln in lines:
        k = len(pts); pts += [Vector(p) for p in ln]
        edges += [(k + i, k + i + 1) for i in range(len(ln) - 1)]
    green = next(lp for lp in loops if _inside([lp], -42, 72))        # at 1 degree it joins Canada's islands, so Greenland is also a box
    lat = -90 + LAND_STEP / 2
    while lat < 90:                                                              # inner points, a degree or more inside the coast
        step = LAND_STEP / max(.2, math.cos(math.radians(lat)))
        lon = -180 + step / 2
        while lon < 180:
            i, j = int(89.999 - lat), int((lon + 180) % 360)
            if all(0 <= i + di < 180 and land[i + di][(j + dj) % 360] for di in (-1, 0, 1) for dj in (-1, 0, 1)): pts.append(Vector((lon, lat)))
            lon += step
        lat += LAND_STEP
    vs, _, faces, *_ = delaunay_2d_cdt(pts, edges, [], 0, 1e-6, False)
    lift = EARTH_R * 1.009
    for tri in faces:
        cx = sum(vs[k].x for k in tri) / len(tri); cy = sum(vs[k].y for k in tri) / len(tri)
        if not _inside(loops, cx, cy): continue
        w = [to_world(_geo(vs[k].y, vs[k].x)) for k in tri]
        if max(p.dot(f) for p in w) < LAND_BACK: continue
        a2 = sum(vs[tri[k]].x * vs[tri[(k + 1) % 3]].y - vs[tri[(k + 1) % 3]].x * vs[tri[k]].y for k in range(3))
        n3 = (w[1] - w[0]).cross(w[2] - w[0]) * (1 if a2 > 0 else -1)
        if n3.dot(w[0] + w[1] + w[2]) <= 0: continue                         # folded over near the pole: it would face into the ball
        if n3.length * lift * lift < 1e-4: continue                          # a sliver nobody can see
        b.face([b.vert(p * lift) for p in w], _land_colour(cx, cy, zones, lines, cy > 59 and -74 < cx < -10 and _inside([green], cx, cy)))
    def sky(c, n, i):
        v = c.normalized()
        if v.dot(f) < EARTH_BACK: return None
        warp = Vector((v.x, v.y + .25 * math.sin(v.x * 4 + v.z * 3), v.z))     # swirls
        band = noise.noise(Vector((warp.x * 1.1, warp.y * 3.4, warp.z * 1.1)) + off3) + .3 * noise.noise(v * 6 + off2)
        return 'cloud' if band > .36 + .3 * max(0, v.dot(f) - .55) / .45 else None       # thinner over the middle of the view, so Africa shows
    n_land = len(b.f)
    b.ico(balls, EARTH_CLOUDS, sky, seed=3)
    b.outward()
    print('EARTH sea %d land %d clouds %d faces' % (n_sea, n_land - n_sea, len(b.f) - n_land))

def terran_near(b):
    """The same Earth for a picture it fills (Trade's hall): a rounder ball, finer coasts, smaller islands, land bent round the ball in smaller steps."""
    global COAST_TOL, ISLAND_MIN, LAND_STEP
    kept = COAST_TOL, ISLAND_MIN, LAND_STEP
    COAST_TOL, ISLAND_MIN, LAND_STEP = .35, 1.0, 5.0
    try: terran(b, 5)
    finally: COAST_TOL, ISLAND_MIN, LAND_STEP = kept

def gas(b, r=4.2, sub=4):
    """Bands across the view (the axis lies along +Y), so the camera from above sees stripes; wavy edges, and one oval storm south of the middle."""
    b.radial = (0, 0, 0)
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
    b.radial = None          # the rings share the mesh: smooth by angle instead
    rnd = random.Random(21)
    with b.at(rx=math.radians(-28), rz=math.radians(18)):
        rings = ((4.8, 5.4, 'ring_2'), (5.6, 6.2, 'ring_1'), (6.3, 6.7, 'ring_3'), (6.8, 7.2, 'ring_2'), (7.35, 7.6, 'ring_1'), (7.65, 7.8, 'ring_3'))
        for j, (r0, r1, m) in enumerate(rings):
            n = 24
            jit = [1 + rnd.uniform(-.012, .012) for _ in range(n)]
            nxt = rings[j + 1][0] - .02 if j + 1 < len(rings) else 99      # a ring's ragged edge never reaches into the next one
            o = [(min(r1 * jit[k], nxt) * math.cos(k * 2 * math.pi / n), min(r1 * jit[k], nxt) * math.sin(k * 2 * math.pi / n)) for k in range(n)]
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

# ---------------------------------------------------------------- the Sunlighters' ring round a black hole (spec art/specs/ringwork_broken.md)
RING_IN, RING_OUT, RING_SIDES = 26.0, 33.0, 12

def _ring_segment(b, part=(0.0, 1.0), lit=True, torn=(False, False), outer=True, stone=True):
    """One of the ring's twelve exact sides, or a stretch of it (part: from, to along the side; torn: a broken end there), its middle at the origin, outside toward +x:
    a dark slab, a broad pale terrace outside and a narrow one inside, the line of light sunk between them, a thin slab floating outside it, and a monolith pointing at the hole."""
    half = math.pi / RING_SIDES
    mid = (RING_IN + RING_OUT) / 2
    def edge(r, t):                       # the point at t (0..1) along the side at radius r, the gap taken off both ends
        w = r * math.tan(half) - .4
        return (r - mid, -w + 2 * w * t)
    def rip(r, end):                      # how far a torn end reaches at radius r: one jagged line through all the layers
        if not torn[end]: return part[end]
        return part[end] + (1 if end else -1) * .075 * (((r * .83) % 2.0) - 1.0)
    def slab(r0, r1, z0, z1, m, top=None, bevel=0.0):
        n = max(1, round((r1 - r0) / 1.15)) if any(torn) else 1
        rs = [r1 + (r0 - r1) * j / n for j in range(n + 1)]
        ends = [edge(r, rip(r, 1)) for r in (rs if torn[1] else (r1, r0))]
        starts = [edge(r, rip(r, 0)) for r in (reversed(rs) if torn[0] else (r0, r1))]
        b.prism(ends + starts, z0, z1, m, top=top, bevel=0.0 if any(torn) else bevel)
    with b.flat():
        slab(RING_IN, RING_OUT, -2.6, -.9, 'sl_stone_dark', bevel=.3)
        slab(RING_IN + 3.2, RING_OUT - .5, -.89, .5, 'sl_stone', top='sl_stone_light', bevel=.35)
        slab(RING_IN + .4, RING_IN + 1.7, -.89, -.1, 'sl_stone', bevel=.2)
        if lit: slab(RING_IN + 2.25, RING_IN + 2.65, -.89, -.6, 'sl_glow')
        if outer: slab(RING_OUT + 1.5, RING_OUT + 2.6, -2.2, -1.2, 'sl_stone_dark', top='sl_stone')
        if stone:
            x = RING_IN - mid
            b.prism([(x + .1, -1.5), (x + .1, 1.5), (x - 4.6, .55), (x - 4.6, -.55)], -2.0, .2, 'sl_stone_dark', top='sl_stone', bevel=.2)

def ring_broken(b):
    """Twelve sides, exact; three are gone from the south-east, the light is out beside the break, and what is left of them drifts away."""
    b.radial = None
    mid = (RING_IN + RING_OUT) / 2
    def side(k, out=0.0, z=0.0, turn=0.0, tilt=0.0, roll=0.0, **how):
        a = k * 2 * math.pi / RING_SIDES
        with b.at(((mid + out) * math.cos(a), (mid + out) * math.sin(a), z), rz=a + turn, rx=tilt, ry=roll):
            _ring_segment(b, **how)
    for k in range(1, 8): side(k)
    side(0, out=1.6, z=-.8, turn=.09, tilt=.09, lit=False, part=(.18, 1.0), torn=(True, False), outer=False)        # beside the break: loose, dark, torn
    side(8, out=.8, z=-.5, turn=-.05, lit=False, part=(0.0, .84), torn=(False, True))
    side(9.4, out=6.5, z=-3.0, turn=-.55, tilt=-.35, lit=False, part=(.1, .62), torn=(True, True), outer=False)     # the pieces of the three that are gone
    side(10.35, out=12.0, z=-2.0, turn=.75, tilt=.3, roll=.25, lit=False, part=(.15, .95), torn=(True, True), outer=False)
    side(11.2, out=8.5, z=-4.0, turn=1.2, roll=-.3, lit=False, part=(.5, .95), torn=(True, True), outer=False, stone=False)
    side(10.0, out=-9.5, z=-3.4, turn=.5, tilt=.45, lit=False, part=(.35, .75), torn=(True, True), outer=False, stone=False)   # one falls toward the hole
    rnd = random.Random(4)
    with b.flat():
        for _ in range(26):                                                         # splinters along the break, all the same stone
            a = math.radians(rnd.uniform(-88, -8)); r = rnd.uniform(21, 46); s = rnd.uniform(.3, 1.2) * rnd.uniform(.5, 1)
            with b.at((r * math.cos(a), r * math.sin(a), rnd.uniform(-8.4, -7.0)), rz=rnd.uniform(0, 3), rx=rnd.uniform(-.5, .5)):
                b.prism([(-s, -s * .5), (s * .8, -s * .6), (s, s * .3), (-s * .3, s * .7)], -.25 * s, .25 * s, 'sl_stone_dark', top=rnd.choice(('sl_stone', 'sl_stone_light')))

draw('sun_star', 'sun', sun)
draw('sun_burnt', 'sun', burnt)
draw('planet_rocky', 'planet', rocky)
draw('planet_terran', 'planet', terran)
draw('globe_terran', 'globe', terran_near)
draw('planet_gas', 'planet', gas)
draw('planet_moon', 'planet', moon)
draw('ringed_gas', 'ringed', ringed)
draw('hole_black', 'hole', hole)
draw('ringwork_broken', 'ringwork', ring_broken)
