# Aliens: one shape rule per species, five ships each and a station (docs/design/11-models.md -> Aliens). 1 unit = 1 grid cell.
# A ship is the species' rule plus a set of numbers per role (art.models -> alien.roles: cells long). No insides.
# Materials <species>_1.._3 (hull, dark to light) and <species>_glow (the only light) come from species[] (kit.materials).
# Anchors: laser_ (where bolts leave), engine_ (accent fire), dock (stations).
import math, random
from kit import part_def
from shipkit import hexagon, blade, gdd
from rocks import lump
from catalog import draw

ROLES = next(e for e in gdd('art.models') if e['id'] == 'alien')['roles']

def sunk(fn):
    """A piece that grows into what it sits on (a crystal blade into a core, a thread into a rock): drawn inside b.allow_clip()."""
    def wrap(b, *a, **k):
        with b.allow_clip(): return fn(b, *a, **k)
    return wrap

def diamond(r, cx=0, cy=0, k=1.0):
    """A square turned on a corner, pointing +Y; k stretches it along Y."""
    return [(cx, cy + r * k), (cx - r, cy), (cx, cy - r * k), (cx + r, cy)]

# ================================================================ Krett: triangles and blades of pale crystal
def chevron(w, L, notch=.35):
    return [(0, L / 2), (-w / 2, -L / 2), (0, -L / 2 + L * notch), (w / 2, -L / 2)]

@sunk
def shard(b, x, y, z, angle, length, r=.08):
    """A small crystal splinter from (x, y, z), pointing along angle (0 = backward) and a little up."""
    c, s = math.sin(angle), -math.cos(angle)
    b.lathe((x, y, z), (x + c * length, y + s * length, z + length * .35), [(0, r), (1, 0)], 3, 'krett_3', phase=math.pi / 2)

@sunk
def k_core(b, w, L, z0, z1, y=0.0):
    """An arrowhead hull: stepped crystal facets on top, splinters along its edges, one glowing seam down the spine."""
    with b.at((0, y, 0)):
        b.prism(chevron(w, L), z0, z1, 'krett_1', top='krett_2', inset=min(w, L) * .08)
        for k, m in ((1, 'krett_3'), (2, 'krett_2')):                     # facets: smaller arrowheads stacked forward
            f = 1 - .28 * k
            with b.at((0, L * .1 * k, z1 + (k - 1) * .1)):
                b.prism(chevron(w * f, L * f, .4), 0, .1, 'krett_1', top=m, inset=.04)
        b.box(0, L * .12, z1 + .17, .12, L * .4, .06, 'krett_glow')        # the seam down the spine
        n = max(2, int(L / 1.2))
        for i in range(1, n):                                            # splinters along both leading edges, swept back
            t = i / n
            for sx in (-1, 1):
                shard(b, sx * w / 2 * t * .96, L / 2 - L * t, (z0 + z1) / 2, sx * .9, min(.9, w * .15), .07 + .02 * (w > 6))
        for sx in (-1, 1): shard(b, sx * w / 2 * .9, -L / 2 + .1, z1 * .5, sx * .3, min(1.4, L * .2), .12)

@sunk
def k_blade(b, x, y, angle, length, width, z=0.1, h=.5):
    """A pale crystal blade from (x, y) swept along angle (0 = backward); a glowing seam at its root."""
    c, s = math.cos(angle), math.sin(angle)
    tx, ty = x + s * length, y - c * length
    nx, ny = c * width / 2, s * width / 2
    blade(b, [(tx + nx * .1, ty + ny * .1), (tx - nx * .1, ty - ny * .1), (x - nx, y - ny), (x + nx, y + ny)], z - .1, z, z + h, 'krett_2', 'krett_3')
    sx = 1 if s >= 0 else -1                                             # a splinter grows beside every blade
    l2, w2 = length * .55, width * .45
    x2, y2 = x + c * width * .35 * sx, y + s * width * .35 * sx
    t2x, t2y = x2 + math.sin(angle + .25 * sx) * l2, y2 - math.cos(angle + .25 * sx) * l2
    blade(b, [(t2x, t2y), (t2x, t2y), (x2 - nx * .45, y2 - ny * .45), (x2 + nx * .45, y2 + ny * .45)], z - .05, z, z + h * .7, 'krett_2', 'krett_3')

def krett(role):
    L = ROLES[role]
    def f(b):
        if role == 'scout':
            k_core(b, 2.4, L, -.3, .4)
            for sx in (-1, 1): k_blade(b, sx * .6, .2, sx * .5, 2.2, .5)
            b.anchor('laser', (0, L / 2, .2)); b.anchor('engine', (0, -L / 2 + 1.4, 0))
        elif role == 'worker':
            k_core(b, 5.2, L * .8, -.4, .6, -.5)
            for sx in (-1, 1):
                k_blade(b, sx * .45, 1.0, math.pi - sx * .45, 2.8, .7)       # mandibles reaching forward for ore
                k_blade(b, sx * 1.8, -1.2, sx * .7, 2.4, .6)
                b.anchor('engine', (sx * 1.2, -L / 2 + 1, 0))
            b.anchor('laser', (0, 2.6, .5))
        elif role == 'warship':
            for i, (w, l, y, z) in enumerate(((6, 7, 2.5, .9), (8, 7, -.5, .6), (10, 6, -3, .3))):
                k_core(b, w, l, -.6, z, y)
            for i in range(4):
                for sx in (-1, 1):
                    k_blade(b, sx * (1.5 + i * .9), 2.5 - i * 2, sx * (.45 + i * .12), 2.2 + i * .4, .55, z=.4, h=.6)
                    b.anchor('laser', (sx * (1.2 + i * .9), 3.4 - i * 2, .9))
            for sx in (-1, 0, 1): b.anchor('engine', (sx * 2.5, -L / 2 + .8, 0))
        elif role == 'carrier':
            b.prism([(0, L / 2), (-1.6, L / 2 - 3), (-1.6, -L / 2 + 1), (0, -L / 2), (1.6, -L / 2 + 1), (1.6, L / 2 - 3)], -.5, .5, 'krett_1', top='krett_2', inset=.2)
            b.box(0, 0, .5, .3, L - 4, .06, 'krett_glow')
            scout = part_def('krett_scout_small', allow_clip=True, fn=lambda g: (k_core(g, 1.6, 2.6, -.2, .3), k_blade(g, .4, 0, .5, 1.3, .35), k_blade(g, -.4, 0, -.5, 1.3, .35)))
            for i in range(4):
                for sx in (-1, 1):
                    b.place(scout, (sx * 3.2, L / 2 - 4 - i * 3.2, 0), sx * -.35)
                    b.box(sx * 2.2, L / 2 - 4 - i * 3.2, -.1, 1.4, .3, .2, 'krett_2')
            for sx in (-1, 1): k_blade(b, sx * 1.4, -L / 2 + 2, sx * .6, 3, .8, z=.3, h=.7)
            b.anchor('laser', (0, L / 2 - 1, .5)); b.anchor('engine', (0, -L / 2 + .5, 0))
        elif role == 'boss':
            k_core(b, 13, L * .75, -.8, 1.2, 1)
            for i in range(10):
                a = (i - 4.5) * .3
                k_blade(b, math.sin(a) * 3, -1 - abs(math.cos(a)) * .5, a * 1.15, 5.5 + 2 * math.cos(a), 1.1, z=.8, h=1.2)
            b.prism(hexagon(.6, 0, 1.5), 1.2, 1.3, 'krett_glow')
            for x in (-4, -2, 2, 4): b.anchor('laser', (x, 3 - abs(x) * .8, 1.2))
            for x in (-3, 0, 3): b.anchor('engine', (x, -L / 2 + 2, 0))
    return f

def krett_spire(b):
    """Akkra's spire: three crystals that lean apart round a tall one, in a star of blades on a dark foot; light in the cracks between them says it still calls."""
    def crystal(x, y, lx, ly, r, h, dark=False):
        """A six-sided crystal from (x, y) that leans by (lx, ly): it swells, then runs out to a chisel point; its facets take turns in two shades."""
        lo, hi = ('krett_1', 'krett_2') if dark else ('krett_2', 'krett_3')
        at = lambda t, k: [b.vert((x + lx * t + r * k * math.cos(i * math.pi / 3 + .3), y + ly * t + r * k * math.sin(i * math.pi / 3 + .3), .3 + h * t)) for i in range(6)]
        a, m, t = at(0, .72), at(.3, 1), at(.78, .62)
        tip = b.vert((x + lx, y + ly, .3 + h))
        for i in range(6):
            j, c = (i + 1) % 6, hi if i % 2 else lo
            b.face([a[i], a[j], m[j], m[i]], 'krett_1'); b.face([m[i], m[j], t[j], t[i]], c); b.face([t[i], t[j], tip], hi if i % 2 == 0 else 'krett_3')
        b.face(a[::-1], 'krett_1')
    with b.allow_clip():
        b.prism(hexagon(3.1, phase=.2), -.9, -.1, 'krett_1', top='krett_2', inset=.5)
        b.prism(hexagon(2.35, phase=.2), -.1, .3, 'krett_1', top='krett_glow', inset=.12)         # the light the crystals stand in...
        for i in range(6):                                                                        # ...and the dark plates it breaks through
            p, q = i * math.pi / 3 + .2 + .09, (i + 1) * math.pi / 3 + .2 - .09
            b.prism([(.55 * math.cos((p + q) / 2), .55 * math.sin((p + q) / 2)), (2.12 * math.cos(p), 2.12 * math.sin(p)), (2.12 * math.cos(q), 2.12 * math.sin(q))], .3, .52, 'krett_1', top='krett_2', inset=.05)
        for i in range(6):                                                                        # the star: a long and a short blade in turn
            a = i * math.pi / 3 + .2
            k_blade(b, 1.7 * math.sin(a), -1.7 * math.cos(a), a, 4.3 if i % 2 else 2.9, 1.5 if i % 2 else 1.1, -.2, .6)
        for i in range(3):
            a = i * 2 * math.pi / 3 + .75
            b.box(2.35 * math.cos(a), 2.35 * math.sin(a), -.02, .34, .34, .16, 'krett_glow')
            crystal(1.15 * math.cos(a), 1.15 * math.sin(a), 1.7 * math.cos(a), 1.7 * math.sin(a), .78, 3.3 + .5 * i, i == 1)
        crystal(0, 0, .5, .95, 1.05, 6.6)
        for i in range(3):                                                                        # light in the tall crystal's edges
            a = i * 2 * math.pi / 3 + .3
            b.lathe((.15 + 1.03 * math.cos(a), .29 + 1.03 * math.sin(a), 2.28), (.39 + .66 * math.cos(a), .74 + .66 * math.sin(a), 5.45), [(0, .02), (.3, .085), (1, .03)], 3, 'krett_glow')
        for i in range(5):                                                                        # splinters that float round it, held by the call
            a, r, z = i * 2 * math.pi / 5 + .5, 3.35 + .35 * (i % 2), 2.6 + .5 * (i % 3)
            x, y = r * math.cos(a), r * math.sin(a)
            b.lathe((x - .5 * math.sin(a), y + .5 * math.cos(a), z - .35), (x + .5 * math.sin(a), y - .5 * math.cos(a), z + .45), [(0, 0), (.4, .24), (1, 0)], 4, ['krett_2', 'krett_3'])
        b.anchor('beam', (.5, .95, 6.9))

def krett_station(b):
    with b.at(scale=(2, 2, 1.5)):          # drawn at 75 cells, shown at 150
        _krett_station(b)

def _krett_station(b):
    """A field of crystal spires round a flat landing chevron."""
    b.prism(hexagon(14, phase=math.pi / 6), -3, -1.5, 'krett_1', top='krett_2')
    b.anchor('dock', (0, 0, -1.5))
    for i in range(18):
        a = i * 2 * math.pi / 18
        r0 = 14 if i % 2 else 16
        k_blade(b, r0 * math.sin(a), -r0 * math.cos(a) + 0, a, 18 + 6 * (i % 3 == 0), 3, z=-1.5, h=1.3)
    for i in range(6):
        a = i * math.pi / 3
        with b.at((26 * math.sin(a), -26 * math.cos(a), 0), rz=a):
            k_core(b, 8, 10, -3, -1, 0)

# ================================================================ Wenna: threads and webs spun between rocks
WENNA = ('wenna_2', 'wenna_1', 'wenna_3')

@sunk
def w_rock(b, x, y, r, seed):
    """A nest rock wrapped in two bands of silk, a tuft of web on its top."""
    lump(b, (x, y, 0), r, (1, .9, .7), seed, mats=WENNA)
    rnd = random.Random(seed)
    for k in range(2):
        a = rnd.uniform(0, math.pi)
        with b.at((x, y, 0), rz=a, rx=rnd.uniform(-.5, .5)):
            o = [(r * 1.02 * math.cos(j * math.pi / 4), r * .92 * math.sin(j * math.pi / 4)) for j in range(8)]
            i_ = [(px * .93, py * .93) for px, py in o]
            b.ring(o, i_, -.06 * r, .06 * r, 'wenna_3')
    t = [(x + r * .1, y + r * .3), (x - r * .3, y + r * .85), (x + r * .45, y + r * .8)]
    web(b, t, r * .5, 'wenna_1', fine=False)

@sunk
def thread(b, p0, p1, r=.05):
    """A silk thread; long ones carry beads of dew."""
    b.cyl(p0, p1, r, r, 3, 'wenna_3')
    L = math.dist(p0, p1)
    for k in range(1, int(L / 1.6)):
        t = k / int(L / 1.6)
        p = [p0[i] + (p1[i] - p0[i]) * t for i in range(3)]
        b.prism(hexagon(r * 1.8, p[0], p[1]), p[2] - r * 1.2, p[2] + r * 1.2, 'wenna_3')

@sunk
def web(b, pts, z=0.0, m='wenna_2', fine=True):
    """A flat membrane stretched between points (a fan from the first); fine: spider threads across it."""
    v = [b.vert((x, y, z)) for x, y in pts]
    for i in range(1, len(v) - 1):
        b.face((v[0], v[i], v[i + 1]), m)
    if not fine: return
    (x0, y0) = pts[0]
    for i in range(1, len(pts) - 1):
        (x1, y1), (x2, y2) = pts[i], pts[i + 1]
        b.cyl((x0, y0, z + .02), ((x1 + x2) / 2, (y1 + y2) / 2, z + .02), .025, .025, 3, 'wenna_3')
        for t in (.45, .75):
            b.cyl((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, z + .02), (x0 + (x2 - x0) * t, y0 + (y2 - y0) * t, z + .02), .02, .02, 3, 'wenna_3')

@sunk
def knot(b, x, y, z=0.0, r=.18):
    b.prism(hexagon(r, x, y), z - .1, z + .12, 'wenna_glow')

def wenna(role):
    L = ROLES[role]
    def f(b):
        if role == 'scout':
            w_rock(b, 0, -1.2, .9, 3)
            kite = [(0, 1.9), (-1.3, .3), (0, -.6), (1.3, .3)]
            web(b, kite, .2)
            for p in kite: thread(b, (0, -1.2, .3), (*p, .2))
            knot(b, 0, 1.9, .2)
            b.anchor('laser', (0, 1.9, .2)); b.anchor('engine', (0, -2, 0))
        elif role == 'worker':
            for sx in (-1, 1): w_rock(b, sx * 2.4, -1.8, 1.1, 5 + sx)
            net = [(-2.4, -1.8), (-2.8, 1.5), (-1, 3.4), (1, 3.4), (2.8, 1.5), (2.4, -1.8)]
            web(b, net, -.1, 'wenna_1')
            for (x0, y0), (x1, y1) in zip(net, net[1:]): thread(b, (x0, y0, -.1), (x1, y1, -.1))
            for x in (-1.6, 0, 1.6): thread(b, (x, -1.5, -.1), (x * .6, 3.4, -.1))
            for x in (-1, 1): knot(b, x, 3.4, -.1)
            b.anchor('laser', (0, 3.4, 0)); b.anchor('engine', (0, -3, 0))
        elif role == 'warship':
            rocks = [(0, 4.2, 1.4), (-3.6, -2.8, 1.6), (3.6, -2.8, 1.6)]
            for i, (x, y, r) in enumerate(rocks): w_rock(b, x, y, r, 9 + i)
            for i in range(3):
                (x0, y0, _), (x1, y1, _) = rocks[i], rocks[(i + 1) % 3]
                mx, my = (x0 + x1) / 2 * 1.35, (y0 + y1) / 2 * 1.35
                web(b, [(x0, y0), (mx, my), (x1, y1)], .3)
                thread(b, (x0, y0, .3), (mx, my, .3)); thread(b, (mx, my, .3), (x1, y1, .3))
                thread(b, (x0, y0, .2), (0, 0, .5)); knot(b, mx, my, .3)
            knot(b, 0, 0, .5, .35)
            for x, y, _ in rocks: b.anchor('laser', (x, y, .8))
            b.anchor('engine', (0, -4, 0))
        elif role == 'carrier':
            w_rock(b, 0, 0, 1.6, 21)
            R = 6.8
            pts = [(R * math.sin(k * 2 * math.pi / 5), R * math.cos(k * 2 * math.pi / 5)) for k in range(5)]
            for i, (x, y) in enumerate(pts):
                w_rock(b, x, y, 1.1, 22 + i)
                thread(b, (0, 0, .2), (x, y, .2))
                for t in (.45, .75):      # two rings of the wheel
                    x1, y1 = pts[(i + 1) % 5]
                    thread(b, (x * t, y * t, .2), (x1 * t, y1 * t, .2), .04)
                web(b, [(0, 0), (x * .75, y * .75), (pts[(i + 1) % 5][0] * .75, pts[(i + 1) % 5][1] * .75)], .1, 'wenna_1')
                ex, ey = (x + pts[(i + 1) % 5][0]) * .3, (y + pts[(i + 1) % 5][1]) * .3     # an egg sac: one of its scouts
                b.ico(1, .5, lambda c, n, j: 'wenna_3' if n.z > -.3 else 'wenna_2', jitter=.1, scale=(1, 1.4, .8), center=(ex, ey, .4), seed=i)
                knot(b, ex, ey, .75, .12)
                b.anchor('laser', (x, y, .5))
        elif role == 'boss':
            w_rock(b, 0, 0, 4, 31)
            R = 9.5
            for i in range(8):
                a = i * math.pi / 4
                x, y = R * math.sin(a), R * math.cos(a)
                w_rock(b, x, y, 1.4 + (i % 2) * .6, 32 + i)
                thread(b, (0, 0, .8), (x, y, .3), .07)
                x1, y1 = R * math.sin(a + math.pi / 4), R * math.cos(a + math.pi / 4)
                for t, z, m in ((.55, 1.2, 'wenna_2'), (1, .2, 'wenna_1')):
                    web(b, [(x * t * .6, y * t * .6), (x * t, y * t), (x1 * t, y1 * t)], z, m)
                    thread(b, (x * t, y * t, z), (x1 * t, y1 * t, z), .05)
                knot(b, x * .55, y * .55, 1.2, .3)
                if i % 2 == 0: b.anchor('laser', (x, y, .8))
            b.prism(hexagon(.5), 3.6, 3.9, 'wenna_glow')
            b.anchor('engine', (0, -R, 0))
    return f

def wenna_spinner(b):
    """One of Lissa's four spinners: a rock with six crooked legs like a spider, a bobbin of glowing silk on its back, webs begun between its legs."""
    legs = [(i * math.pi / 3 + math.pi / 6, 5.0 if i % 3 else 5.7) for i in range(6)]
    at = lambda a, r, z: (r * math.sin(a), r * math.cos(a), z)
    with b.allow_clip():
        lump(b, (0, 0, 0), 1.9, (1, 1.15, .6), 51, mats=WENNA)
        for i, (a, r) in enumerate(legs):
            b.cyl(at(a, 1.2, .3), at(a + .12, 3.3, 1.5), .5, .34, 5, 'wenna_2')
            b.cyl(at(a + .12, 3.3, 1.5), at(a - .1, r, -.8), .34, .05, 5, 'wenna_3' if i % 2 else 'wenna_2')
            knot(b, *at(a + .12, 3.3, 1.75), r=.2)
        for i in range(0, 6, 2):                                                  # a web begun in every other gap
            p, q = at(legs[i][0] + .12, 3.0, 0), at(legs[i + 1][0] + .12, 3.0, 0)
            web(b, [(0, 0), p[:2], q[:2]], 1.25, 'wenna_1')
        for k in range(4):                                                        # the bobbin: windings that narrow upward, silk and light in turn
            r = 1.75 - k * .32
            o = [(r * math.cos(j * math.pi / 5), r * math.sin(j * math.pi / 5)) for j in range(10)]
            b.ring(o, [(x * .72, y * .72) for x, y in o], .95 + k * .3, 1.2 + k * .3, 'wenna_glow' if k % 2 else 'wenna_3')
        b.cyl((0, 0, .8), (0, 0, 2.5), .45, .2, 6, 'wenna_2'); knot(b, 0, 0, 2.55, .26)
    b.anchor('laser', (0, 1.9, 1.0))

def wenna_station(b):
    with b.at(scale=(2, 2, 1.5)):          # drawn at 75 cells, shown at 150
        _wenna_station(b)

def _wenna_station(b):
    """A web between big rocks, with a woven landing floor in the middle."""
    R = 30
    pts = [(R * math.sin(k * math.pi / 4), R * math.cos(k * math.pi / 4)) for k in range(8)]
    for i, (x, y) in enumerate(pts):
        w_rock(b, x, y, 5 + 2 * (i % 3 == 0), 40 + i)
        x1, y1 = pts[(i + 1) % 8]
        for t in (.4, .7, 1):
            thread(b, (x * t, y * t, -2), (x1 * t, y1 * t, -2), .15)
        thread(b, (0, 0, -2), (x, y, -2), .2)
        web(b, [(x * .4, y * .4), (x * .7, y * .7), (x1 * .7, y1 * .7), (x1 * .4, y1 * .4)], -2.2, 'wenna_1')
        knot(b, x * .7, y * .7, -2, .6)
    b.prism(hexagon(11), -2.6, -1.8, 'wenna_1', top='wenna_2')
    b.anchor('dock', (0, 0, -1.8))

# ================================================================ Oolm: soft jellies that pulse and split
def bell(b, x, y, r, z=0.0, segs=6):
    """A faceted hexagonal bell, dome up, a skirt, a dim core on top (they hunt what shines)."""
    b.lathe((x, y, z - r * .35), (x, y, z + r * .75), [(0, r * 1.08), (.15, r), (.5, r * .8), (.8, r * .45), (1, 0)], segs,
            ['oolm_1', 'oolm_2', 'oolm_3', 'oolm_3'], phase=math.pi / 6)
    b.prism(hexagon(r * .09, x, y), z + r * .66, z + r * .77, 'oolm_glow')
    for k in range(segs):                       # pale spots round the dome, a frill of flaps under the skirt
        a = k * 2 * math.pi / segs + math.pi / segs + math.pi / 6
        c, s = math.cos(a), math.sin(a)
        rr, zz = r * .83, z - r * .35 + .45 * r * 1.1
        u = (-s * r * .12, c * r * .12)
        b.decal([(x + c * rr + u[0], y + s * rr + u[1], zz - r * .08), (x + c * rr * .9 + u[0] * .6, y + s * rr * .9 + u[1] * .6, zz + r * .12),
                 (x + c * rr * .9 - u[0] * .6, y + s * rr * .9 - u[1] * .6, zz + r * .12), (x + c * rr - u[0], y + s * rr - u[1], zz - r * .08)][::-1], 'oolm_1', (c, s, .6))
        a2 = a - math.pi / segs
        c2, s2 = math.cos(a2), math.sin(a2)
        p0 = (x + c2 * r * 1.08, y + s2 * r * 1.08, z - r * .35)
        b.face([b.vert(p0), b.vert((x + math.cos(a2 + .25) * r * 1.0, y + math.sin(a2 + .25) * r * 1.0, z - r * .35)),
                b.vert((x + c2 * r * 1.22, y + s2 * r * 1.22, z - r * .5))], 'oolm_2')

def strip(b, x, y, length, w=.3, z=-.2, sway=.35, seed=1, n=4):
    """A trailing strip behind (-Y), zig-zagging a little."""
    rnd = random.Random(seed)
    pts = [(x + (sway * (1 if k % 2 else -1) * k / n if k else 0), y - length * k / n) for k in range(n + 1)]
    v = [(b.vert((px - w / 2 * (1 - k / (n + 1)), py, z)), b.vert((px + w / 2 * (1 - k / (n + 1)), py, z))) for k, (px, py) in enumerate(pts)]
    for (a0, a1), (c0, c1) in zip(v, v[1:]): b.face((a0, a1, c1, c0), 'oolm_1')
    for k, (px, py) in enumerate(pts[1:-1]):    # nodules along it
        b.prism(hexagon(w * .32, px, py), z, z + w * .3, 'oolm_2')

def oolm(role):
    L = ROLES[role]
    def f(b):
        if role == 'scout':
            bell(b, 0, .8, 1.3)
            for k in range(4): strip(b, -.75 + k * .5, -.2, 2.6, seed=k)
            b.anchor('laser', (0, 1.6, .3)); b.anchor('engine', (0, -.4, 0))
        elif role == 'worker':
            bell(b, 0, 1.8, 2.0)
            for k in range(6): strip(b, -1.5 + k * .6, .4, 4.8, .25, seed=k, n=5)
            for t in (.4, .7): b.box(0, .4 - 4.8 * t, -.2, 3.2, .12, .05, 'oolm_1')
            b.anchor('laser', (0, 3, .5)); b.anchor('engine', (0, 0, 0))
        elif role == 'warship':
            for i, (x, y, r) in enumerate(((0, 3, 2.6), (-2.4, -.2, 2.2), (2.4, -.2, 2.2))):
                bell(b, x, y, r)
                b.anchor('laser', (x, y + r * .8, .6))
            for k in range(8): strip(b, -2.8 + k * .8, -1.8, 4.5, .35, seed=k)
            b.anchor('engine', (0, -1, 0))
        elif role == 'carrier':
            bell(b, 0, 2.5, 5, segs=8)
            for k in range(6):
                a = math.pi / 2 + (k - 2.5) * .5
                bell(b, 5.4 * math.cos(a) * 1.1, 2.5 - 5.4 * math.sin(a), 1.0, -.8)            # buds: its scouts
            for k in range(8): strip(b, -3.5 + k, -2.2, 6, .45, seed=k, n=5)
            b.anchor('laser', (0, 7, 1)); b.anchor('engine', (0, -2, 0))
        elif role == 'boss':
            bell(b, 0, 2, 4.2, segs=8)
            for k in range(6):
                a = k * math.pi / 3 + math.pi / 6
                bell(b, 5.6 * math.cos(a), 2 + 5.6 * math.sin(a), 2.5)
                b.anchor('laser', (6.5 * math.cos(a), 2 + 6.5 * math.sin(a), .8))
            for k in range(10): strip(b, -4.5 + k, -3, 8, .5, seed=k, n=6)
            b.anchor('engine', (0, -3, 0))
    return f

def oolm_station(b):
    with b.at(scale=(2, 2, 1.5)):          # drawn at 75 cells, shown at 150
        _oolm_station(b)

def _oolm_station(b):
    """A colony of great bells round a calm middle where you land."""
    b.prism(hexagon(10, phase=math.pi / 6), -3, -2.2, 'oolm_1', top='oolm_2')
    b.anchor('dock', (0, 0, -2.2))
    rnd = random.Random(7)
    for ring, (r, n, s) in enumerate(((17, 7, 5), (30, 11, 6.5))):
        for k in range(n):
            a = k * 2 * math.pi / n + ring * .3
            bell(b, r * math.cos(a), r * math.sin(a), s * rnd.uniform(.8, 1.1), -s * .8, segs=8)

# ================================================================ Tesk: squares inside squares, turned on a corner
def steps(b, cx, cy, r, n, h, z0=0.0, k=1.0, windows=True):
    """A stepped diamond pyramid; a grid of small square windows on the lowest step."""
    mats = ['tesk_1', 'tesk_2', 'tesk_3']
    for i in range(n):
        ri = r * (1 - i / (n + .5))
        b.prism(diamond(ri, cx, cy, k), z0 + i * h, z0 + (i + 1) * h, 'tesk_1', top=mats[min(i, 2) if i < n - 1 else 2])
    for i in range(n - 1):                      # every terrace: an inlaid square and a pylon at each corner
        r0, r1 = r * (1 - i / (n + .5)), r * (1 - (i + 1) / (n + .5))
        rm, zt = (r0 + r1) / 2, z0 + (i + 1) * h
        q = diamond(rm, cx, cy, k)
        for (xa, ya), (xb, yb) in zip(q, q[1:] + q[:1]):
            bar(b, xa, ya, xb, yb, zt, w=min(.06, (r0 - r1) * .12), h=.02, m='tesk_3')
        pw = min(.22, (r0 - r1) * .25)
        for px, py in q:
            b.prism(diamond(pw, px, py), zt, zt + pw * 1.4, 'tesk_1', top='tesk_3')
    b.prism(diamond(r * .12, cx, cy, k), z0 + n * h, z0 + n * h + .06, 'tesk_1', top='tesk_3')     # the glyph on top
    if windows and n > 1:
        rr = (r + r * (1 - 1 / (n + .5))) / 2
        for t in (-.5, -.25, 0, .25, .5):
            for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
                x, y = cx + sx * rr * (.5 + t) , cy + sy * rr * (.5 - t) * k
                b.prism(diamond(min(r * .035, .12), x, y), z0 + h, z0 + h + .03, 'tesk_glow')    # proud of the step's bars

def bar(b, x0, y0, x1, y1, z, w=.3, h=.25, m='tesk_1'):
    L = math.hypot(x1 - x0, y1 - y0)
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z), rz=math.atan2(y1 - y0, x1 - x0)):
        b.box(0, 0, 0, L, w, h, m, top='tesk_2')

def tesk(role):
    L = ROLES[role]
    def f(b):
        if role == 'scout':
            steps(b, 0, 0, 1.4, 2, .4, -.4, k=1.4)
            b.anchor('laser', (0, 2, 0)); b.anchor('engine', (0, -2, 0))
        elif role == 'worker':
            steps(b, 0, 0, 2.4, 3, .35, -.5)
            for cx, cy in ((0, 2.9), (-2.9, 0), (2.9, 0), (0, -2.9)):
                steps(b, cx, cy, .75, 2, .3, -.4, windows=False)
            b.anchor('laser', (0, 3.6, .2)); b.anchor('engine', (0, -3.6, 0))
        elif role == 'warship':
            steps(b, 0, 0, 4.4, 4, .35, -.6)
            for cx, cy in ((0, 4.9), (-4.9, 0), (4.9, 0), (0, -4.9)):
                steps(b, cx, cy, 1.2, 3, .3, -.5, windows=False)
                b.anchor('laser', (cx, cy, .4))
            b.anchor('engine', (0, -6, 0))
        elif role == 'carrier':
            d = 4.2
            for i in (-1, 0, 1):
                for j in (-1, 0, 1):
                    cx, cy = (i - j) * d / 1.414, (i + j) * d / 1.414
                    steps(b, cx, cy, 1.9 if i or j else 2.5, 2 if i or j else 3, .35, -.5, windows=not (i or j))
                    if i < 1: bar(b, cx, cy, cx + d / 1.414, cy + d / 1.414, -.46)
                    if j < 1: bar(b, cx, cy, cx - d / 1.414, cy + d / 1.414, -.46)
            b.anchor('laser', (0, 6.5, .2)); b.anchor('engine', (0, -6.5, 0))
        elif role == 'boss':
            steps(b, 0, 0, 7, 5, .4, -.8)
            for k in range(8):
                a = k * math.pi / 4
                cx, cy = 9.6 * math.sin(a), 9.6 * math.cos(a)
                steps(b, cx, cy, 1.5, 2, .35, -.4, windows=False)
                bar(b, cx, cy, 9.6 * math.sin(a + math.pi / 4), 9.6 * math.cos(a + math.pi / 4), -.45, .35)
                if k % 2 == 0: b.anchor('laser', (cx, cy, .3))
            b.prism(diamond(1.2), 1.2, 1.3, 'tesk_glow')
            b.anchor('engine', (0, -11, 0))
    return f

def tesk_station(b):
    with b.at(scale=(2, 2, 1.5)):          # drawn at 75 cells, shown at 150
        _tesk_station(b)

def _tesk_station(b):
    """A stepped market: a great diamond pyramid, flat on top where you land."""
    steps(b, 0, 0, 36, 6, .5, -4.5)
    b.anchor('dock', (0, 0, -1.5))
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        steps(b, 30 * math.cos(a), 30 * math.sin(a), 5, 3, .4, -4.3, windows=False)

# ---------------------------------------------------------------- the ring the Tesk build round a star (spec art/specs/ringwork_half.md)
WORK_R, WORK_W, WORK_N, WORK_C = 26.0, 4.08, 5, 5.5      # from the star to the middle of a side, half a block, blocks between two corners, half a corner's tower

def _square(h, x=0.0, y=0.0): return [(x - h, y - h), (x + h, y - h), (x + h, y + h), (x - h, y + h)]

def _block(b, tower=False, plain=False):
    """One finished block of the ring: squares inside squares, every second one turned on its corner; outside toward +y, the star toward -y. tower: a corner's, wider and taller. plain: without its pylons and with one light, for a ring with many blocks."""
    w = WORK_C if tower else WORK_W - .14
    b.prism(_square(w), -3.0, -1.7, 'tesk_1', top='tesk_2', bevel=.22)
    b.prism(_square(w - .95), -1.7, -1.1, 'tesk_1')
    b.prism(diamond(w - 1.15), -1.1, -.4, 'tesk_1', top='tesk_2')
    h = (w - 1.15) * .5 - .14                # a square that just fits into the turned one under it
    b.prism(_square(h), -.4, .3, 'tesk_1', top='tesk_3')
    b.prism(diamond(h * .8), .3, .8, 'tesk_1', top='tesk_2' if tower else 'tesk_1')
    if tower:
        b.prism(_square(h * .38), .8, 1.9, 'tesk_1', top='tesk_3')
        b.prism(diamond(h * .3), 1.9, 2.1, 'tesk_1', top='tesk_glow')
    q = w - .5
    for x in () if plain else (-q, q): b.prism(diamond(.34, x, q), -1.7, -1.1, 'tesk_1', top='tesk_3')              # a pylon on each outer corner
    for i in (0,) if plain else (-1, 0, 1): b.prism(diamond(.36, i * 2.1, -q), -1.7, -1.55, 'tesk_1', top='tesk_glow')      # the lights toward the star

def _frame(b, w=WORK_W - .14, z=-3.0):
    """A block that is only begun: the outlines of its squares."""
    b.ring(_square(w), _square(w - .5), z, z + .6, 'tesk_2', top='tesk_3')
    r = w - .55
    b.ring(diamond(r)[::-1], diamond(r - .8)[::-1], z, z + .45, 'tesk_1', top='tesk_2')
    for x, y in _square(w - .25): b.prism(diamond(.5, x, y), z + .6, z + 1.8, 'tesk_1', top='tesk_3')

def _pegs(b, w=WORK_W - .14, z=-3.0, alone=False):
    """A block still to come: a lit peg at each corner and a thin line from peg to peg. In a row (not alone) the neighbour's pegs and line close its left side."""
    q = _square(w - .3)
    for x, y in q if alone else q[1:3]: b.prism(diamond(.55, x, y), z, z + .5, 'tesk_1', top='tesk_glow')
    for (xa, ya), (xb, yb) in list(zip(q, q[1:] + q[:1]))[:4 if alone else 3]:
        k = .75 / (2 * (w - .3))              # from peg to peg, not into them
        p, d = ((xa + (xb - xa) * k, ya + (yb - ya) * k), (xb + (xa - xb) * k, yb + (ya - yb) * k))
        n = (.2 * (yb - ya) / (2 * (w - .3)), -.2 * (xb - xa) / (2 * (w - .3)))
        b.prism([(p[0] + n[0], p[1] + n[1]), (d[0] + n[0], d[1] + n[1]), (d[0] - n[0], d[1] - n[1]), (p[0] - n[0], p[1] - n[1])], z + .1, z + .25, 'tesk_2', top='tesk_3')

def work_half(b):
    """Half of the ring: the north-west side and its two corners stand, both ends go on as frames, the rest is marked out."""
    b.radial = None
    step = 2 * WORK_W
    def side(normal, states):              # states: one letter per block, from the corner clockwise of the side to the next: # finished, = frame, . marked
        a = math.radians(normal)
        with b.at((WORK_R * math.cos(a), WORK_R * math.sin(a), 0), rz=a - math.pi / 2):
            for i, how in enumerate(states):
                with b.at(((i - (WORK_N - 1) / 2) * step, 0, 0)): {'#': _block, '=': _frame, '.': _pegs}[how](b)
    def corner(angle, how):
        a = math.radians(angle); r = WORK_R * math.sqrt(2)
        with b.at((r * math.cos(a), r * math.sin(a), 0), rz=a - math.pi / 4): how(b)
    with b.flat():
        side(135, '#####')
        side(45, '##==.')
        side(225, '.==##')
        side(315, '.....')
        corner(90, lambda b: _block(b, True)); corner(180, lambda b: _block(b, True))
        corner(0, lambda b: _pegs(b, WORK_C, alone=True)); corner(270, lambda b: _pegs(b, WORK_C, alone=True))
        for normal, x in ((45, 0), (225, 0)):              # the next block beside its place, and spare plates in a grid
            a = math.radians(normal)
            with b.at((WORK_R * math.cos(a), WORK_R * math.sin(a), 0), rz=a - math.pi / 2):
                with b.at((x, 10.4, 1.4)): _block(b)
                s = 1 if normal == 45 else -1
                for i in range(3):
                    for j in range(2): b.prism(_square(1.3, x + s * (7.0 + i * 3.2), 8.8 + j * 3.2), -2.4, -1.8, 'tesk_1', top='tesk_3' if (i + j) % 2 else 'tesk_2')

INNER_R, INNER_W = 13.4, 1.5               # the inner square: from the star to the middle of a side, half its wall

def work_whole(b):
    """The finished one: the square on its corner, all blocks and towers, and a slimmer straight one inside it whose corner towers touch the middle of each side (spec art/specs/ringwork_whole.md)."""
    b.radial = None
    step, r = 2 * WORK_W, WORK_R * math.sqrt(2)
    with b.flat():
        for k in range(4):
            a = math.radians(45 + 90 * k)
            with b.at((WORK_R * math.cos(a), WORK_R * math.sin(a), 0), rz=a - math.pi / 2):
                for i in range(WORK_N):
                    with b.at(((i - (WORK_N - 1) / 2) * step, 0, 0)): _block(b, plain=True)
            c = math.radians(90 * k)
            with b.at((r * math.cos(c), r * math.sin(c), 0), rz=c - math.pi / 4): _block(b, tower=True, plain=True)
            with b.at((INNER_R * math.cos(c), INNER_R * math.sin(c), 0), rz=c - math.pi / 2):       # a straight side: a stepped wall, a row of squares on it, lights toward the star
                e = INNER_R - 2.6
                b.box(0, 0, -2.7, 2 * e, 2 * INNER_W, 1.0, 'tesk_1', top='tesk_2')
                b.box(0, .15, -1.7, 2 * e - .6, 1.7, .5, 'tesk_1', top='tesk_3')
                for i in range(-2, 3): b.prism(diamond(.72, i * 4.1, .15), -1.2, -.7, 'tesk_1', top='tesk_2')
                for i in range(-2, 3): b.prism(diamond(.3, i * 4.1, -INNER_W + .38), -1.7, -1.55, 'tesk_1', top='tesk_glow')
            with b.at((INNER_R * math.sqrt(2) * math.cos(a), INNER_R * math.sqrt(2) * math.sin(a), 0), rz=a - math.pi / 4):       # its corner: a small tower that touches the great square
                w = 2.45
                b.prism(_square(w), -2.9, -1.4, 'tesk_1', top='tesk_2', bevel=.18)
                b.prism(diamond(w - .3), -1.4, -.8, 'tesk_1', top='tesk_3')
                b.prism(_square(.95), -.8, -.1, 'tesk_1', top='tesk_2')
                b.prism(diamond(.6), -.1, .1, 'tesk_1', top='tesk_glow')

SPECIES = {'krett': (krett, krett_station), 'wenna': (wenna, wenna_station), 'oolm': (oolm, oolm_station), 'tesk': (tesk, tesk_station)}
for sp, (ship, station) in SPECIES.items():
    for role in ROLES:
        draw('%s_%s' % (sp, role), 'alien', ship(role), role)
draw('krett_spire', 'nest', krett_spire)
draw('wenna_spinner', 'nest', wenna_spinner)

def oolm_piece(b):
    """A piece torn off Ullo: a lopsided bell with its wound open to the front, light running out of it, tatters behind."""
    with b.allow_clip():
        bell(b, 0, .2, 1.7, segs=7)
        bell(b, -1.25, -.5, .85, -.25); bell(b, 1.1, -.75, .65, -.3)
        for k in range(5):                                                      # the torn edge: splinters of skin round a glowing wound
            a = math.radians(38 + 26 * k); c, s = math.cos(a), math.sin(a); r = 1.75 + .35 * (k % 2)
            b.lathe((c * 1.3, .2 + s * 1.3, .15), (c * (r + .75), .2 + s * (r + .75), -.1 + .25 * (k % 2)), [(0, .3), (.5, .2), (1, .03)], 4, ['oolm_2', 'oolm_3'])
        b.lathe((0, 1.35, .3), (0, 2.15, .2), [(0, .62), (.55, .4), (1, .08)], 6, 'oolm_glow')
        for k, x in enumerate((-1.1, -.4, .35, 1.0)): strip(b, x, -1.2, 2.0 + .5 * (k % 2), .32, seed=k + 3, n=4)
draw('oolm_piece', 'torn', oolm_piece)
for sp, (ship, station) in SPECIES.items():
    def flat_station(b, station=station, sp=sp):
        if sp != 'oolm': b.panels = 1.0                  # big plates are one shade each; Oolm's are round and stay smooth
        return station(b)
    draw('astation_' + sp, 'astation', flat_station)
draw('ringwork_half', 'ringwork', work_half)
draw('ringwork_whole', 'ringwork', work_whole)
