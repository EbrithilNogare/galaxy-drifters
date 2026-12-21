# Myriad: a swarm mind, so every ship is dozens of small shards flying as one shape (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials myriad_1.._3 and myriad_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math, random
from catalog import draw

def shard(b, x, y, z, rnd, L=.7, r=.21, m=None, glow=False):
    """A three-sided pyramid pointing forward, tilted a little at random."""
    tilt = math.radians(12)
    dx, dz = rnd.uniform(-tilt, tilt), rnd.uniform(-tilt, tilt)
    p0 = (x - math.sin(dx) * L / 2, y - L / 2, z - math.sin(dz) * L / 2)
    p1 = (x + math.sin(dx) * L / 2, y + L / 2, z + math.sin(dz) * L / 2)
    b.lathe(p0, p1, [(0, r), (1, 0)], 3, m or 'myriad_2', cap0='myriad_1', phase=rnd.uniform(0, 1))
    if glow: b.lathe((p0[0], p0[1] - .02, p0[2]), (p0[0], p0[1] + .02, p0[2]), [(0, r * .7), (1, r * .7)], 3, 'myriad_glow')

def pick(rnd, n, inside, box, gap, tries=4000):
    """n points inside the shape with at least `gap` between them (rejection sampling)."""
    pts = []
    for _ in range(tries):
        if len(pts) >= n: break
        x, y = rnd.uniform(box[0], box[1]), rnd.uniform(box[2], box[3])
        if inside(x, y) and all(math.hypot(x - px, y - py) >= gap for px, py in pts): pts.append((x, y))
    return pts

def mat_of(x, y, W):
    k = (x / W + y * .13) % 1
    return 'myriad_1' if k < .15 else 'myriad_2' if k < .55 else 'myriad_3'

def scout(b):
    rnd = random.Random(2)
    rows = [(1.9, [0]), (1.15, [-.4, .4]), (.4, [-.8, 0, .8]), (-.35, [-.8, 0, .8]), (-1.1, [-.8, 0, .8]), (-1.85, [-.45, .45])]
    lit = {(1.9, 0), (-.35, 0), (-1.85, .45)}
    for y, xs in rows:
        for x in xs:
            shard(b, x + rnd.uniform(-.1, .1), y + rnd.uniform(-.1, .1), rnd.uniform(-.1, .2), rnd, m=mat_of(x, y, 2), glow=(y, x) in lit)
    b.anchor('laser', (0, 1.9, .1)); b.anchor('engine', (0, -1.9, 0))

def worker(b):
    rnd = random.Random(4)
    pts = pick(rnd, 40, lambda x, y: (x / 2.1) ** 2 + (y / 3.5) ** 2 <= 1 and not (abs(x) < .7 and abs(y) < .9), (-2.1, 2.1, -3.5, 3.5), .65)
    for i, (x, y) in enumerate(pts):
        shard(b, x, y, rnd.uniform(-.5, .7), rnd, L=.85, r=.24, m=mat_of(x, y, 4), glow=i % 10 == 0)
    b.box(0, 0, -.3, 1.0, 1.4, .6, 'myriad_1', top='myriad_2', chamfer=.12)
    b.anchor('laser', (0, 3.4, .1)); b.anchor('engine', (0, -3.4, 0))

def warship(b):
    rnd = random.Random(6)
    def inside(x, y):
        arm = abs(abs(x) - (6 - y) * .36) < 1.0 and -5.2 < y < 6.2
        spine = abs(x) < .6 and -5 < y < 5.2
        return arm or spine
    pts = pick(rnd, 100, inside, (-4.2, 4.2, -5.2, 6.2), .62)
    front = sorted(pts, key=lambda p: -p[1])
    guns = [p for p in front if abs(p[0]) > .3][:8] if False else front[:8]
    gset = set(guns)
    for x, y in pts:
        if (x, y) in gset: continue
        shard(b, x, y, rnd.uniform(-.5, .7), rnd, L=.8, r=.24, m=mat_of(x, y, 8))
    for x, y in guns:
        shard(b, x, y, .2, rnd, L=1.5, r=.3, m='myriad_3', glow=True)
        b.anchor('laser', (x, y + .55, .2))
    b.anchor('engine', (0, -5.0, 0))

# ---------------------------------------------------------------- the working fleet: miner, fighter, transporter, boss, and the station
def cubes(b, x0, y0, nx, ny, s, z=.0, glow=True, gap=.1):
    """A packed hold: an nx x ny block of cubes centred at (x0, y0), with a glowing seam down the middle."""
    for i in range(nx):
        for j in range(ny):
            b.box(x0 + (i - (nx - 1) / 2) * (s + gap), y0 + (j - (ny - 1) / 2) * (s + gap), z, s, s, s, 'myriad_1', top='myriad_2', chamfer=.05)
    if glow: b.box(x0, y0, z + s, .06, ny * (s + gap), .04, 'myriad_glow')

def nest(b, x, y, z, r, n, L=1.0):
    """A crew nest: a small faceted pod ringed by n tall shards."""
    b.ico(1, r, lambda c, nn, i: 'myriad_3', seed=2, center=(x, y, z))
    b.lathe((x, y + .05, z), (x, y - .05, z), [(0, r * 1.03), (1, r * 1.03)], 6, 'myriad_glow')
    for k in range(n):
        a = k * 2 * math.pi / n
        b.lathe((x + (r + .3) * math.cos(a), y + (r + .3) * math.sin(a) - L / 2, z), (x + (r + .3) * math.cos(a), y + (r + .3) * math.sin(a) + L / 2, z), [(0, .17), (1, 0)], 3, 'myriad_2')

def rack(b, x, y, z, n, L=1.0, col=False):
    """A volley rack: n loaded shards side by side (in a column if col), pointing forward, glowing tips."""
    for i in range(n):
        tx, ty = (x, y - i * .45) if col else (x + (i - (n - 1) / 2) * .4, y)
        b.lathe((tx, ty, z), (tx, ty + L, z), [(0, .17), (1, 0)], 3, 'myriad_3', cap0='myriad_1')
        b.ico(1, .09, lambda c, nn, ii: 'myriad_glow', seed=1, center=(tx, ty + L, z))
        b.anchor('laser', (tx, ty + L, z))

def flock(b, rnd, pts, W, big=0, z=(-.5, .7)):
    front = sorted(pts, key=lambda p: -p[1])[:big]
    for x, y in pts:
        isb = (x, y) in front
        shard(b, x, y, rnd.uniform(*z), rnd, L=1.1 if isb else .7, r=.28 if isb else .21, m='myriad_3' if isb else mat_of(x, y, W))

def miner(b):
    rnd = random.Random(12)
    pts = pick(rnd, 60, lambda x, y: (x / 2.5) ** 2 + (y / 4.5) ** 2 <= 1 and not (abs(x) < 1.1 and abs(y + 0.2) < 1.5) and math.hypot(x, y - 2.5) > 1.6, (-2.5, 2.5, -4.5, 4.5), .6)
    flock(b, rnd, pts, 5, big=12)
    cubes(b, 0, -.2, 3, 4, .55, z=-.3)
    nest(b, 0, 2.5, .1, .5, 8)
    for sx in (-1, 1):
        for row in range(2): rack(b, sx * 2.2, .5 - row * 1.1, .4, 3)
    b.anchor('engine', (0, -4.3, 0))

def fighter(b):
    rnd = random.Random(13)
    def inside(x, y): return abs(x) < 1.8 * (4 - y) / 8 + .3 and -4 < y < 4 and not (abs(x) < .9 and -1.8 < y < .9)
    pts = pick(rnd, 40, inside, (-2, 2, -4, 4), .55)
    flock(b, rnd, pts, 4, big=6)
    cubes(b, 0, -2.7, 1, 4, .5, z=-.3, glow=False)
    nest(b, 0, .5, .1, .4, 4, .8)
    for sx in (-1, 1): rack(b, sx * 1.5, -2.0, .3, 4, 1.0, col=True)
    b.anchor('engine', (0, -4.0, 0))

def transporter(b):
    rnd = random.Random(14)
    inside = lambda x, y: (abs(abs(x) - 3.0) < .8 and abs(y) < 7) or (abs(x) < 3.6 and abs(y - 6.5) < .8)
    pts = pick(rnd, 70, inside, (-3.9, 3.9, -7.3, 7.4), .62)
    flock(b, rnd, pts, 7, big=0)
    cubes(b, 0, -1.0, 3, 10, .75, z=-.4)
    nest(b, 0, 4.0, .2, .7, 10, 1.3)
    for sx in (-1, 1): rack(b, sx * 3.0, 7.4, .4, 5)
    b.anchor('engine', (0, -7.2, 0))

def boss(b):
    rnd = random.Random(15)
    def inside(x, y):
        arm = abs(abs(x) - (11 - y) * .42) < 1.5 and -10.5 < y < 11
        return arm or (abs(x) < 1.0 and -10 < y < 10)
    pts = pick(rnd, 200, inside, (-8.5, 8.5, -10.5, 11), .7)
    flock(b, rnd, pts, 16, big=0)
    cubes(b, 0, -3.5, 4, 10, .8, z=-.4)
    nest(b, 0, 6.0, .3, 1.0, 12, 1.6)
    for k, (x, y) in enumerate(((2.2, 8), (3.5, 5.5), (4.8, 3), (6.1, .5), (7.0, -2), (7.4, -4.5))):
        for sx in (-1, 1): rack(b, sx * x, y, .5, 4, 1.2)
    b.anchor('engine', (0, -10.0, 0))

def station(b):
    """A shard shell drawn at 75 cells and scaled to 150: a clear floor in the middle, the shell round it, berth pads, a cargo bank, grinder mills, nests."""
    rnd = random.Random(30)
    with b.at(scale=(2, 2, 1.5)):
        for rr in [22 + i * 1.5 for i in range(10)]:
            n = int(2 * math.pi * rr / 1.45)
            for k in range(n):
                a = k * 2 * math.pi / n + rnd.uniform(-.04, .04)
                if abs(math.sin(a)) < .12 and abs(rr - 22) < 8 and math.cos(a) < 0: pass
                with b.at((rr * math.sin(a), rr * math.cos(a), rnd.uniform(-.3, .6)), rz=-a):
                    shard(b, 0, 0, 0, rnd, L=1.6, r=.5, m=mat_of(rr * math.sin(a), rr * math.cos(a), 30))
        b.prism([(12 * math.cos(k * math.pi / 12), 12 * math.sin(k * math.pi / 12)) for k in range(24)], -1.3, -1.0, 'myriad_1', top='myriad_1')
        for k in range(16):
            a = k * math.pi / 8
            b.box(12.6 * math.cos(a), 12.6 * math.sin(a), -1.0, .9, .3, .05, 'myriad_glow')
        b.anchor('dock', (0, 0, -.8))
        for k in range(8):
            a = k * math.pi / 4 + math.pi / 8
            x, y = 18 * math.sin(a), 18 * math.cos(a)
            with b.at((x, y, -1.0), rz=-a):
                b.box(0, 0, 0, 6, 3.6, .08, 'myriad_1')
                for dx in (-2.8, 2.8): b.box(dx, 0, .08, .5, .15, .05, 'myriad_glow')
            b.anchor('berth', (x, y, -.9))
        cubes(b, 0, -25, 8, 6, 1.4, z=-1.0, glow=False, gap=.2)
        for x, y in ((-12, 26), (0, 29), (12, 26)):                                       # grinder mills
            b.lathe((x, y, -.5), (x, y, .5), [(0, 1.5), (1, 1.5)], 8, 'myriad_2')
            for k in range(6):
                a = k * math.pi / 3
                b.lathe((x + 1.2 * math.cos(a), y + 1.2 * math.sin(a), 0), (x + 4.5 * math.cos(a), y + 4.5 * math.sin(a), 0), [(0, .6), (1, 0)], 3, 'myriad_3')
        for a in (math.pi / 2, -math.pi / 2, math.radians(30), math.radians(150)):         # habitat nests
            nest(b, 28 * math.cos(a), 28 * math.sin(a), 1.0, 2.0, 8, 3.0)
        for k in range(8):
            a = k * math.pi / 4 + math.pi / 8
            rack(b, 36.5 * math.sin(a), 36.5 * math.cos(a), 1.0, 5, 2.5)

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('myriad_' + role, 'alien', f, role)
for role, f in (('miner', miner), ('fighter', fighter), ('transporter', transporter), ('boss', boss)):
    draw('myriad_' + role, 'race', f, role)
draw('astation_myriad', 'rstation', station)
