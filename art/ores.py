# Ore rocks drawn for their ore (the user's stars of #358): ore_<look>_<cells>, 2 / 3 / 4 cells across, a richer rock has more of everything.
# boulder = Iron, nodule = Cobalt, tree = Copper, rose = Rose Quartz, star = Titanium, comb = Aurelite, ice = Cryonite, knives = Pyrax, eye = Voidglass, burst = Nexium (data/resources.json `look`). 1 unit = 1 grid cell.
# Slots vein / vein_hot / vein_dark glow in the ore's colour (the game's tint) and go dark at a pickup; basalt and ore_* are shader materials of the game (Editor/MaterialSetup.cs).
import math, random
import bmesh
from mathutils import Vector as V, Matrix
from catalog import draw
from rocks import add_bm, dome
pi = math.pi

def lump(b, rad, seed, m, sc=(1, .95, .62), jit=.17, c=(0, 0, 0), sub=2, cut=-.35):
    old = b.T; b.T = old @ Matrix.Translation(c)
    add_bm(b, dome(rad, sc, jit, seed, sub=sub, fine=0, cut=cut), m if callable(m) else (lambda ce, n, i: m)); b.T = old

def frame(d, p): return Matrix.Translation(p) @ V(d).normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4()

def limb(b, p, q, w0, w1, m, cap):
    """A four-sided branch from p to q."""
    r = [[b.vert(frame(q - p, c) @ V((w * math.cos(pi / 2 * k), w * math.sin(pi / 2 * k), 0))) for k in range(4)] for c, w in ((p, w0), (q, w1))]
    for k in range(4): j = (k + 1) % 4; b.face((r[0][k], r[0][j], r[1][j], r[1][k]), m)
    b.face(r[1], cap)

def boulder(b, r, size):
    """A melted lump and smaller ones it has caught, one skin of crust and glow over all of them."""
    lump(b, 1.35, 81, 'ore_lava', (1.08, .86, .68), .1, sub=3)
    for a, q, s in ((-.45, .95, .98), (2.15, 1.12, .66), (3.75, 1.2, .42))[:size - 1]: lump(b, s, int(s * 100), 'ore_lava', (1, .92, .72), .13, (q * math.cos(a), q * math.sin(a), 0), cut=-.45)

def tree(b, r, size):
    lump(b, .58, 12, 'basalt', (1, .95, .6), cut=-.3)
    fat = {2: 1.45, 3: 1.1, 4: 1}[size]                                   # the small rock's tips must still be seen in flight
    def grow(p, d, ln, w, dep):
        q = p + d * ln; t = fat if dep == 2 else 1; limb(b, p, q, w * t, w * .7 * t, 'ore_copper' if dep < 2 else 'vein', 'vein_hot' if dep == 2 else 'ore_copper')
        if dep == 2: return
        for s in ((-1, 0, 1) if dep == 0 else (-.8, .8)):
            grow(q - d * w * .3, (d + V((r.uniform(-.2, .2), r.uniform(-.2, .2), .15)) + V((-d.y, d.x, 0)) * s * 1.15).normalized(), ln * .85, w * .72, dep + 1)
    n = {2: 5, 3: 7, 4: 8}[size]
    for k in range(n):
        a = 2 * pi * k / (n - 1) + r.uniform(-.15, .15); q = .34 if k else 0
        grow(V((math.cos(a) * q, math.sin(a) * q, .22)), V((math.cos(a) * (1 if k else .1), math.sin(a) * (1 if k else .1), .45 if k % 2 else .8)).normalized(), r.uniform(.36, .42), .115, 0)

def comb(b, r, size):
    d = .56; R = {2: .95, 3: 1.4, 4: 1.5}[size]; ri = d * .577; A = [pi / 6 + k * pi / 3 for k in range(6)]; h = {}
    for j in range(-6, 7):
        for i in range(-6, 7):
            x, y = (i + (j % 2) * .5) * d, j * d * .866; q = (x / R) ** 2 + (y / R / .93) ** 2
            if q < 1: h[round(x, 3), round(y, 3)] = .12 + R * .5 * math.sqrt(1 - q) * r.uniform(.8, 1.1)
    for (x, y), z in h.items():
        full = r.random(); P = lambda s, t: [b.vert((x + ri * s * math.cos(a), y + ri * s * math.sin(a), t)) for a in A]
        a1, a2, a3 = P(1, z), P(.76, z + .02), P(.7, z - (.1 if full > .3 else .36))
        for k in range(6):
            j = (k + 1) % 6; near = h.get((round(x + d * math.cos(A[k] + pi / 6), 3), round(y + d * math.sin(A[k] + pi / 6), 3)), -.35)
            if near < z:                                                  # a wall is drawn only down to the next cell's rim
                lo = [b.vert((x + ri * math.cos(A[q]), y + ri * math.sin(A[q]), near)) for q in (k, j)]; b.face((lo[0], lo[1], a1[j], a1[k]), 'basalt')
            b.face((a1[k], a1[j], a2[j], a2[k]), 'ore_comb'); b.face((a2[k], a2[j], a3[j], a3[k]), 'vein_dark')
        b.face(a3, 'vein_hot' if full > .75 else 'vein' if full > .3 else 'basalt')

def ice(b, r, size):
    big = [(-.2, .15, .15, 1.15, (1, .8, .95), 61), (.8, -.35, 0, .75, (.9, 1, .8), 63), (-.75, -.75, 0, .6, (1, .8, .8), 65), (.4, .95, 0, .55, (1.1, .7, .8), 68), (-1.15, .75, 0, .6, (.8, 1, .9), 71), (.35, -1.25, 0, .6, (1, .75, .9), 74)]
    for x, y, z, s, sc, sd in big[:{2: 3, 3: 4, 4: 6}[size]]: lump(b, s, sd, lambda c, n, i: 'vein' if n.z < .15 and i % 7 == 0 else 'ore_ice', sc, .2, (x, y, z), sub=1, cut=-.5)
    for x, y, s in ((-1.05, .3, .38), (.35, -.9, .4), (1.1, .5, .32), (1.0, -1.1, .36))[:size]: lump(b, s, int(s * 200), 'basalt', jit=.2, c=(x, y, .05), sub=1, cut=-.6)

def knives(b, r, size):
    lump(b, 1.0, 101, 'basalt', cut=-.3); n = {2: 6, 3: 8, 4: 11}[size]
    for k in range(n):
        a = 2 * pi * k / n + r.uniform(-.15, .15); ln = r.uniform(1.2, 1.7); c = V((math.cos(a), math.sin(a), 0)); s = V((-c.y, c.x, 0)); P = []; f = 8 / max(8, n)
        for t, w in ((0, .3), (.4, .34), (.75, .22), (1, .02)):
            m = c * (.25 + t * ln * .85) + V((0, 0, .2 + 1.15 * t * (1.25 - t * .75) * (.6 + .5 * (k % 2)))); w *= f
            P.append([b.vert(m - s * w), b.vert(m + V((0, 0, .09 * (1 - t) + .01))), b.vert(m + s * w), b.vert(m - V((0, 0, .16 * (1 - t) + .01)))])
        for i in range(3):
            for q in range(4): j = (q + 1) % 4; b.face((P[i][q], P[i][j], P[i + 1][j], P[i + 1][q]), 'vein' if q == 1 and i > 0 and k % 2 else 'ore_glass')
        b.face(P[3], 'vein')
    lump(b, .56, 104, 'vein_hot', (1, .9, .8), c=(0, 0, .42), sub=1)

def eye(b, r, size):
    """A smooth ball of black glass in a stone cup, held by claws; a richer one shows more light round the ball."""
    b.smooth = 16; n = {2: 4, 3: 5, 4: 6}[size]; w = {2: 1.12, 3: 1, 4: .92}[size]     # the ball smooth, the stone still in facets
    b.ico(3, .86, lambda c, n, i: 'ore_void', seed=1, center=(0, 0, .45)); lump(b, 1.2, 111, 'basalt', (1, 1, .45), cut=-.3)
    b.lathe((0, 0, .2), (0, 0, .34), [(0, .93), (.5, 1.0 + .05 * (size - 2)), (1, .93)], 14, 'vein')
    for k in range(n):
        a = 2 * pi * k / n + .3 + r.uniform(-.12, .12); c = V((math.cos(a), math.sin(a), 0)); P = [c, c * 1.42 + V((0, 0, .45)), c * 1.12 + V((0, 0, 1.08)), c * .58 + V((0, 0, 1.4))]
        for i, (r0, r1) in enumerate(((.36, .29), (.29, .19), (.19, .03))): limb(b, P[i], P[i + 1], r0 * w, r1 * w, 'basalt', 'vein_hot' if i == 2 and size == 4 else 'basalt')
        if size > 2: limb(b, c * .95 + V((0, 0, .2)), c * 1.0 + V((0, 0, .62)), .16 * w, .02, 'vein', 'vein')

def burst(b, r, size):
    b.ico(2, .84, lambda c, n, i: 'ore_core', jitter=.06, seed=3, center=(0, 0, .15)); n = {2: 8, 3: 11, 4: 15}[size]; f = math.sqrt(11 / n)
    for k in range(n):                                                    # shells of a broken stone, evenly round the upper side
        z = 1 - 1.25 * (k + .5) / n; a = k * 2.39996 + .4; q = math.sqrt(1 - z * z); d = V((q * math.cos(a), q * math.sin(a), z)); s = r.uniform(.33, .44) * f
        old = b.T; b.T = old @ frame(d, (d.x * 1.26, d.y * 1.2, .15 + d.z * .95)) @ Matrix.Rotation(r.uniform(0, 6), 4, 'Z')
        b.ico(1, s, lambda c, nn, i: 'vein' if nn.z < -.75 else 'basalt', jitter=.2, scale=(1.05, 1.05, .6), seed=k + 5, center=(0, 0, 0)); b.T = old

def nodule(b, r, size):
    """A round plain stone cracked in two, its cut faces lined with ore, a comb of ore crystals standing in the gap."""
    g = {2: .15, 3: .17, 4: .19}[size]; old = b.T; b.T = old @ Matrix.Rotation(.35, 4, 'Z')
    for s, sd in ((-1, 91), (1, 94)):
        p = dome(1.3, (.95, 1.08, .8), .11, sd, sub=2, fine=0, cut=-.4); n = V((s, .12 * s, -.3 if s < 0 else -.16)).normalized(); o = V((s * .06, 0, 0))
        bmesh.ops.bisect_plane(p, geom=p.verts[:] + p.edges[:] + p.faces[:], dist=1e-5, plane_co=o, plane_no=n, clear_inner=True)
        bmesh.ops.holes_fill(p, edges=[e for e in p.edges if e.is_boundary], sides=0)
        here = b.T; b.T = here @ Matrix.Translation((s * g, 0, 0)); add_bm(b, p, lambda c, m, i: 'vein_dark' if m.dot(n) < -.98 else 'basalt'); b.T = here
    b.box(0, 0, -.42, .7, 2.0, .3, 'vein_dark')                              # the bed the comb stands on: no sky through the crack
    for k in range({2: 6, 3: 8, 4: 10}[size]):                              # the comb: along the crack, tall in the middle
        n = {2: 6, 3: 8, 4: 10}[size]; t = (k + .5) / n * 2 - 1; h = .95 * math.sqrt(1 - .72 * t * t) * r.uniform(.86, 1.12)
        spike(b, V((r.uniform(-.08, .08), t * 1.12, -.3)), V((r.uniform(-.3, .3), t * .35, 1)), .3 + h, r.uniform(.17, .24) * math.sqrt(8 / n), 'vein_hot' if k % 3 == 1 else 'vein', 5)
    if size > 2:                                                            # a richer stone has burst open elsewhere too
        for a, q in ((.5, 1.42), (3.6, 1.4), (2.6, 1.42))[:size - 2 + (size > 3)]:
            for k in range(3): spike(b, V((math.cos(a + k * .16) * q, math.sin(a + k * .16) * q * .95, -.05)), V((math.cos(a) * .9, math.sin(a) * .9, .8 + .3 * k)), .5, .12, 'vein', 4)
    b.T = old

def spike(b, p, d, ln, w, m, n=5, neck=.68, tip=None):
    """A crystal: n sides from p along d, straight to `neck` of its length, then to a point."""
    F = frame(d, p); R = [[b.vert(F @ V((q * math.cos(2 * pi * k / n), q * math.sin(2 * pi * k / n), z))) for k in range(n)] for q, z in ((w * .8, 0), (w, ln * neck))]; top = b.vert(F @ V((0, 0, ln)))
    for k in range(n): j = (k + 1) % n; b.face((R[0][k], R[0][j], R[1][j], R[1][k]), m); b.face((R[1][k], R[1][j], top), tip or m)

def rose(b, r, size):
    """A desert rose of crystal: curved leaves, ring in ring, the outer ones lying open, the inner ones closed round a glowing heart."""
    rings = {2: ((5, 1.0, .08, .95), (5, .74, .5, .8), (3, .5, .95, .62)), 3: ((6, 1.05, .04, .95), (6, .84, .38, .82), (5, .62, .75, .66), (3, .42, 1.1, .5)), 4: ((7, 1.1, 0, .92), (7, .94, .28, .82), (6, .76, .58, .7), (5, .56, .88, .56), (3, .4, 1.15, .42))}[size]
    for q, (n, ln, lift, w) in enumerate(rings):
        for k in range(n):
            a = 2 * pi * (k + .5 * (q % 2)) / n + r.uniform(-.1, .1); c = V((math.cos(a), math.sin(a), 0)); s = V((-c.y, c.x, 0)); L = ln * r.uniform(.92, 1.1); P = []; p = c * (.12 + .05 * (len(rings) - q)) + V((0, 0, .06 * q + r.uniform(-.03, .03))); up = lift + r.uniform(-.13, .13)
            for t, wide in ((0, .4), (.45, .92), (.8, 1), (1, .5)):           # a leaf: it opens outward, its rim curls up
                d = c * math.cos(up) + V((0, 0, math.sin(up))); e = p + d * L * t; o = V((0, 0, 1)) * math.cos(up) - c * math.sin(up); h = w * wide * .5; thick = .05 * (1.2 - t)
                P.append([b.vert(e - s * h + o * h * .35), b.vert(e + o * thick), b.vert(e + s * h + o * h * .35), b.vert(e - o * thick)]); up += .16
            for i in range(3):
                for m in range(4): j = (m + 1) % 4; b.face((P[i][m], P[i][j], P[i + 1][j], P[i + 1][m]), 'vein' if i == 2 and m < 2 and (k + q) % 4 == 0 else 'ore_quartz')
            b.face(P[3], 'vein_hot')
    b.ico(1, .34, lambda c, n, i: 'ore_quartz', jitter=.1, seed=6, center=(0, 0, .02))   # what the leaves grow from: no sky through the heart
    b.ico(1, {2: .15, 3: .14, 4: .12}[size], lambda c, n, i: 'vein_hot', seed=5, center=(0, 0, .3 + .06 * size))

def star(b, r, size):
    """Rutile: six bundles of bright metal blades grown out of one heart, no stone; a richer one has a second star turned between the first, and needles up."""
    b.lathe((0, 0, -.2), (0, 0, .3), [(0, .16), (.35, .27), (.8, .24), (1, .15)], 6, 'ore_rutile', cap1='vein_hot')
    def bundle(a, ln, w, rise, n):
        c = V((math.cos(a), math.sin(a), 0)); s = V((-c.y, c.x, 0))
        for k in range(n):
            t = (k + .5) / n * 2 - 1 if n > 1 else 0; L = ln * (1 - .42 * abs(t)) * r.uniform(.93, 1.05)
            spike(b, c * .16 + s * (t * w * .7) + V((0, 0, .05 - .05 * abs(t))), c + s * (t * .17) + V((0, 0, rise + r.uniform(-.03, .03))), L, w * .5, 'ore_rutile' if k % 2 == 0 or n < 3 else 'vein', 4, .8, 'vein_hot')
    for k in range(6): bundle(pi / 3 * k + r.uniform(-.05, .05), 1.35, .22, .1 if k % 2 else -.02, 5 if size > 2 else 3)
    if size > 2:
        for k in range(6): bundle(pi / 3 * (k + .5) + r.uniform(-.06, .06), .72 if size == 3 else .9, .15, .5, 1 if size == 3 else 3)
    for k in range(size): a = 2.4 * k; spike(b, V((math.cos(a) * .08, math.sin(a) * .08, .2)), V((math.cos(a) * .35, math.sin(a) * .35, 1)), .4 + .07 * size, .075, 'ore_rutile', 4, .8, 'vein_hot')

def fitted(shape, size, seed):
    """The shape drawn, then scaled and moved so it is `size` cells across round the origin, `pickup` over its middle."""
    def f(b):
        b.smooth = 0; b.gap = .004; first = len(b.v); shape(b, random.Random(seed), size); pts = b.v[first:]
        lo, hi = [[g(v[i] for v in pts) for i in (0, 1)] for g in (min, max)]; k = size / max(hi[0] - lo[0], hi[1] - lo[1]); cx, cy = (lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2
        b.v[first:] = [((v[0] - cx) * k, (v[1] - cy) * k, v[2] * k) for v in pts]
        b.anchor('pickup', (0, 0, max(v[2] for v in b.v[first:])))
    return f

for look, seed in (('boulder', 81), ('eye', 111), ('tree', 31), ('comb', 73), ('ice', 80), ('knives', 101), ('burst', 122), ('nodule', 41), ('rose', 52), ('star', 63)):
    for size in (2, 3, 4): draw('ore_%s_%d' % (look, size), 'ore', fitted(globals()[look], size, seed + size), allow_clip=True)
