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

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('myriad_' + role, 'alien', f, role)
