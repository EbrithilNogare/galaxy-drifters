# Umbra: cave dwellers who see with sound, so every ship is horns and listening ears (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials umbra_1.._3 and umbra_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from kit import poly_area
from catalog import draw

def horn(b, x, y0, y1, r1, z=.2, rings=2):
    """A flaring trumpet along Y from y0 (small end) to y1 (the mouth); glowing rings round it."""
    L = y1 - y0
    b.lathe((x, y0, z), (x, y1, z), [(0, r1 * .2), (.45, r1 * .28), (.75, r1 * .55), (1, r1)], 8, ['umbra_2', 'umbra_2', 'umbra_3'], cap1='umbra_1')
    for k in range(rings):
        t = .55 + k * .2 if rings == 2 else .5 + k * .17
        rr = r1 * (.28 + (.55 - .28) * min(1, (t - .45) / .3)) if t < .75 else r1 * (.55 + (1 - .55) * (t - .75) / .25)
        b.lathe((x, y0 + L * t + .05, z), (x, y0 + L * t - .05, z), [(0, rr * 1.12), (1, rr * 1.12)], 8, 'umbra_glow')

def ear(b, x, y, R, spread, heading, ribs, z=.2, th=.08, step=0):
    """A flat fan with apex (x, y): radius R, `spread` degrees wide, pointing `heading` degrees from forward (clockwise), with ribs."""
    a0 = math.radians(heading - spread / 2); a1 = math.radians(heading + spread / 2)
    n = ribs
    arc = [(x + R * math.sin(a0 + (a1 - a0) * k / (n - 1)), y + R * math.cos(a0 + (a1 - a0) * k / (n - 1))) for k in range(n)]
    pts = [(x, y)] + arc
    if poly_area(pts) < 0: pts = pts[::-1]
    b.prism(pts, z - th, z, 'umbra_2', top='umbra_2')
    for k, (px, py) in enumerate(arc): b.cyl((x, y, z + .02 + step * k), (px, py, z + .02), .05, .035, 4, 'umbra_3')     # step: each rib's root this much higher, as they meet in one point
    for p, q in zip(arc, arc[1:]): b.cyl((p[0], p[1], z + .02), (q[0], q[1], z + .02), .05, .05, 4, 'umbra_3')

def body(b, y0, y1, r, z=.2):
    b.lathe((0, y0, z), (0, y1, z), [(0, r * .4), (.3, r), (.7, r), (1, r * .5)], 6, 'umbra_1')

def scout(b):
    body(b, -1.2, 1.4, .3)
    horn(b, 0, 1.0, 2.1, .55)
    for sx in (-1, 1): ear(b, sx * .2, 0, 1.6, 100, sx * 130, 5)
    b.anchor('laser', (0, 2.1, .2)); b.anchor('engine', (0, -1.2, .1))

def worker(b):
    body(b, -2.6, 2.6, .5)
    horn(b, 0, 2.2, 3.4, .7)
    for y in (1.2, -.4):
        for sx in (-1, 1): ear(b, sx * .4, y, 2.6, 100, sx * 100, 6)
    b.ico(2, 1.0, lambda c, n, i: 'umbra_1' if abs(c.z) < .5 else 'umbra_2', scale=(.8, 1.2, .8), seed=2, center=(0, -2.6, .2))
    b.lathe((0, -2.6, .2), (0, -2.55, .2), [(0, .85), (1, .85)], 8, 'umbra_3')
    b.anchor('laser', (0, 3.4, .2)); b.anchor('engine', (0, -3.8, .2))

def warship(b):
    body(b, -4, 3.5, .7)
    horn(b, 0, 2.5, 6.0, 1.2, rings=3)
    for sx in (-1, 1):
        horn(b, sx * 1.4, 2.0, 4.4, .7, z=.2)
        ear(b, sx * .6, .5, 4.8, 110, sx * 125, 8)
    for x, y in ((0, 6.0), (-1.4, 4.4), (1.4, 4.4)): b.anchor('laser', (x, y, .2))
    b.anchor('engine', (0, -4.0, .2))

# ---------------------------------------------------------------- the working fleet: miner, fighter, transporter, boss, and the station
def sac(b, x, y, z, L, w, h, band=True):
    """An echo sac: a faceted ellipsoid with a glowing band."""
    b.ico(2, 1.0, lambda c, n, i: 'umbra_1' if abs(c.z) > .35 else 'umbra_2', scale=(w / 2, L / 2, h / 2), seed=2, center=(x, y, z))
    if band: b.lathe((x, y + .05, z), (x, y - .05, z), [(0, w / 2 * 1.04), (1, w / 2 * 1.04)], 8, 'umbra_glow')

def chamber(b, x, y, z, r):
    """A listening chamber for passengers and crew: a faceted sphere with a glowing band."""
    b.ico(1, r, lambda c, n, i: 'umbra_3', seed=3, center=(x, y, z))
    b.lathe((x, y + .04, z), (x, y - .04, z), [(0, r * 1.03), (1, r * 1.03)], 6, 'umbra_glow')

def sonic(b, x, y0, y1, r, z=.2, rings=3):
    """A sonic horn: the trumpet with a weapon anchor at its mouth."""
    horn(b, x, y0, y1, r, z=z, rings=rings)
    b.anchor('laser', (x, y1, z))

def miner(b):
    body(b, -3.4, 3.4, .5)
    sonic(b, 0, 3.0, 5.0, .95)
    for sx in (-1, 1):
        ear(b, sx * .4, 1.4, 2.4, 100, sx * 110, 6)
        sonic(b, sx * 1.0, 2.4, 3.6, .5, rings=1)
    sac(b, 0, -1.6, .3, 3.2, 2.2, 1.4)
    chamber(b, 0, .4, .5, .65)
    b.anchor('engine', (0, -3.4, .2))

def fighter(b):
    body(b, -3, 3, .35)
    for sx in (-1, 1):
        sonic(b, sx * .7, 2.2, 4.2, .7, rings=2)
        ear(b, sx * .3, .4, 2.2, 100, sx * 140, 5)
    sac(b, 0, -1.8, .25, 1.6, 1.0, .8)
    chamber(b, 0, .2, .4, .4)
    b.anchor('engine', (0, -3.0, .2))

def transporter(b):
    body(b, -7, 6.5, .55)
    sonic(b, 0, 6.2, 7.8, .9)
    for y in (3.2, 1.0):
        for sx in (-1, 1): ear(b, sx * .5, y, 3.2, 100, sx * 100, 7)
    for k, y in enumerate((-1.0, -3.8, -6.6)): sac(b, (-1.0 if k % 2 else 1.0) * .9, y, .3, 3.0, 2.0, 1.4)
    chamber(b, 0, 4.8, .5, .8); chamber(b, 0, 2.0, .5, .8)
    b.anchor('engine', (0, -7.0, .2))

def boss(b):
    body(b, -10, 10, .9)
    sonic(b, 0, 9.0, 13.0, 1.6, rings=4)
    for sx in (-1, 1):
        sonic(b, sx * 2.0, 8.0, 11.5, .9, rings=2)
        for y in (5, 1.5, -2): ear(b, sx * .8, y, 6.0, 110, sx * 100, 8)
    for y in (-2, -5.5, -9):
        for sx in (-1, 1): sac(b, sx * 1.8, y, .4, 4.0, 2.6, 1.8)
    for y in (6, 3, 0, -3): chamber(b, 0, y, .9, 1.0)
    b.anchor('engine', (0, -10.5, .2))

def station(b):
    """The Listening Hall, drawn at 75 cells and scaled to 150: twelve giant ears round a flat dock disc."""
    with b.at(scale=(2, 2, 1.5)):
        for k in range(12):
            a = k * math.pi / 6
            with b.at((22 * math.sin(a), 22 * math.cos(a), -.8), rz=-a):
                ear(b, 0, 0, 16, 70, 0, 8, z=0, th=.4, step=.006)
        b.prism([(14 * math.cos(k * math.pi / 12), 14 * math.sin(k * math.pi / 12)) for k in range(24)], -1.3, -1.0, 'umbra_1', top='umbra_1')
        for k in range(24):
            a = k * math.pi / 12
            b.box(14.7 * math.cos(a), 14.7 * math.sin(a), -1.0, .9, .3, .05, 'umbra_glow')
        b.anchor('dock', (0, 0, -.8))
        for k in range(8):
            a = k * math.pi / 4 + math.pi / 8
            x, y = 19 * math.sin(a), 19 * math.cos(a)
            with b.at((x, y, -1.0), rz=-a):
                b.box(0, 0, 0, 6, 3.4, .08, 'umbra_2')
                for dx in (-2.7, 2.7): b.box(dx, 0, .08, .5, .15, .05, 'umbra_glow')
            b.anchor('berth', (x, y, -.9))
        for a in (45, 135, 225, 315):
            for i in range(4):
                for j in range(3):
                    cx = 30 * math.sin(math.radians(a)) + (i - 1.5) * 2.6 * math.cos(math.radians(a)) - (j - 1) * 2.0 * math.sin(math.radians(a))
                    cy = 30 * math.cos(math.radians(a)) - (i - 1.5) * 2.6 * math.sin(math.radians(a)) - (j - 1) * 2.0 * math.cos(math.radians(a))
                    sac(b, cx, cy, -.2, 2.2, 1.4, 1.0, band=False)
        for k in range(6):
            a = k * math.pi / 3 + math.pi / 6
            with b.at((17.5 * math.sin(a), 17.5 * math.cos(a), -.3), rz=-a + math.pi):
                horn(b, 0, 0, 3.5, 1.2, z=0, rings=2)
        for k in range(6):
            a = k * math.pi / 3
            chamber(b, 32 * math.sin(a), 32 * math.cos(a), 1.5, 2.4)
            with b.at((36 * math.sin(a + math.pi / 6), 36 * math.cos(a + math.pi / 6), -.2), rz=-(a + math.pi / 6)):
                sonic(b, 0, 0, 4.0, 1.1, z=0, rings=2)

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('umbra_' + role, 'alien', f, role)
for role, f in (('miner', miner), ('fighter', fighter), ('transporter', transporter), ('boss', boss)):
    draw('umbra_' + role, 'race', f, role)
draw('astation_umbra', 'rstation', station)
