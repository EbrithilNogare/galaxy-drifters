# Aliens: one shape rule per species, five ships each and a station (docs/design/11-models.md -> Aliens). 1 unit = 1 grid cell.
# A ship is the species' rule plus a set of numbers per role (art.models -> alien.roles: cells long). No insides.
# Materials <species>_1.._3 (hull, dark to light) and <species>_glow (the only light) come from species[] (catalog.materials).
# Anchors: laser_ (where bolts leave), engine_ (accent fire), dock (stations).
import math, random
from kit import part_def
from shipkit import hexagon, blade, gdd
from rocks import lump
from catalog import draw

ROLES = next(e for e in gdd('art.models') if e['id'] == 'alien')['roles']

def diamond(r, cx=0, cy=0, k=1.0):
    """A square turned on a corner, pointing +Y; k stretches it along Y."""
    return [(cx, cy + r * k), (cx - r, cy), (cx, cy - r * k), (cx + r, cy)]

# ================================================================ Krett: triangles and blades of pale crystal
def chevron(w, L, notch=.35):
    return [(0, L / 2), (-w / 2, -L / 2), (0, -L / 2 + L * notch), (w / 2, -L / 2)]

def k_core(b, w, L, z0, z1, y=0.0):
    with b.at((0, y, 0)):
        b.prism(chevron(w, L), z0, z1, 'krett_1', top='krett_2', inset=min(w, L) * .08)
        b.box(0, L * .05, z1 - .02, .14, L * .55, .06, 'krett_glow')        # the seam down the spine

def k_blade(b, x, y, angle, length, width, z=0.1, h=.5):
    """A pale crystal blade from (x, y) swept along angle (0 = backward); a glowing seam at its root."""
    c, s = math.cos(angle), math.sin(angle)
    tx, ty = x + s * length, y - c * length
    nx, ny = c * width / 2, s * width / 2
    blade(b, [(tx + nx * .1, ty + ny * .1), (tx - nx * .1, ty - ny * .1), (x - nx, y - ny), (x + nx, y + ny)], z - .1, z, z + h, 'krett_2', 'krett_3')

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
            scout = part_def('krett_scout_small', lambda g: (k_core(g, 1.6, 2.6, -.2, .3), k_blade(g, .4, 0, .5, 1.3, .35), k_blade(g, -.4, 0, -.5, 1.3, .35)))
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

def krett_station(b):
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

def w_rock(b, x, y, r, seed):
    lump(b, (x, y, 0), r, (1, .9, .7), seed, mats=WENNA)

def thread(b, p0, p1, r=.05):
    b.cyl(p0, p1, r, r, 3, 'wenna_3')

def web(b, pts, z=0.0, m='wenna_2'):
    """A flat membrane stretched between points (a fan from the first)."""
    v = [b.vert((x, y, z)) for x, y in pts]
    for i in range(1, len(v) - 1):
        b.face((v[0], v[i], v[i + 1]), m)

def knot(b, x, y, z=0.0, r=.18):
    b.prism(hexagon(r, x, y), z - .1, z + .1, 'wenna_glow')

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

def wenna_station(b):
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

def strip(b, x, y, length, w=.3, z=-.2, sway=.35, seed=1, n=4):
    """A trailing strip behind (-Y), zig-zagging a little."""
    rnd = random.Random(seed)
    pts = [(x + (sway * (1 if k % 2 else -1) * k / n if k else 0), y - length * k / n) for k in range(n + 1)]
    v = [(b.vert((px - w / 2 * (1 - k / (n + 1)), py, z)), b.vert((px + w / 2 * (1 - k / (n + 1)), py, z))) for k, (px, py) in enumerate(pts)]
    for (a0, a1), (c0, c1) in zip(v, v[1:]): b.face((a0, a1, c1, c0), 'oolm_1')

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
    if windows and n > 1:
        rr = (r + r * (1 - 1 / (n + .5))) / 2
        for t in (-.5, -.25, 0, .25, .5):
            for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
                x, y = cx + sx * rr * (.5 + t) , cy + sy * rr * (.5 - t) * k
                b.prism(diamond(min(r * .035, .12), x, y), z0 + h, z0 + h + .02, 'tesk_glow')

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
                    if i < 1: bar(b, cx, cy, cx + d / 1.414, cy + d / 1.414, -.4)
                    if j < 1: bar(b, cx, cy, cx - d / 1.414, cy + d / 1.414, -.4)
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
    """A stepped market: a great diamond pyramid, flat on top where you land."""
    steps(b, 0, 0, 36, 6, .5, -4.5)
    b.anchor('dock', (0, 0, -1.5))
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        steps(b, 30 * math.cos(a), 30 * math.sin(a), 5, 3, .4, -4.3, windows=False)

SPECIES = {'krett': (krett, krett_station), 'wenna': (wenna, wenna_station), 'oolm': (oolm, oolm_station), 'tesk': (tesk, tesk_station)}
for sp, (ship, station) in SPECIES.items():
    for role in ROLES:
        draw('%s_%s' % (sp, role), 'alien', ship(role), role)
for sp, (ship, station) in SPECIES.items():
    draw('astation_' + sp, 'astation', station)
