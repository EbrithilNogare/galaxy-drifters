# Torin: magnetic life riding field lines, so every ship is hoops and coils round a rod (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials torin_1.._3 and torin_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def hoop(b, R, r, tilt=0.0, n=18, m='torin_2', center=(0, 0, 0.0), axis='y'):
    """A ring of n straight tube segments, tilted `tilt` degrees about the long (Y) axis."""
    t = math.radians(tilt)
    cx, cy, cz = center
    pts = []
    for k in range(n):
        a = k * 2 * math.pi / n
        x, y = R * math.cos(a), R * math.sin(a)
        pts.append((cx + x * math.cos(t), cy + y, cz + x * math.sin(t)))
    for p, q in zip(pts, pts[1:] + pts[:1]): b.cyl(p, q, r, r, 5, m)
    return pts

def rod(b, y0, y1, r, z=0):
    b.cyl((0, y0, z), (0, y1, z), r, r, 5, 'torin_2')
    for y, d in ((y0, -1), (y1, 1)): b.lathe((0, y, z), (0, y + d * .35, z), [(0, r * 1.5), (1, .03)], 5, 'torin_3', cap1='torin_glow')

def core(b, r, z=0, y=0):
    b.ico(2, r, lambda c, n, i: 'torin_3' if abs(c.z) < r * .5 else 'torin_1', seed=2, center=(0, y, z))
    b.lathe((0, y + .06, z), (0, y - .06, z), [(0, r * 1.03), (1, r * 1.03)], 8, 'torin_glow')

def scout(b):
    hoop(b, 1.7, .12, 0, 18, center=(0, 0, .1))
    rod(b, -1.9, 1.9, .1, .1)
    core(b, .4, .1)
    for sx in (-1, 1): b.cyl((sx * 1.7, 0, .1), (sx * .4, 0, .1), .06, .06, 4, 'torin_1')
    b.anchor('laser', (0, 1.9, .1)); b.anchor('engine', (0, -1.9, .1))

def worker(b):
    hoop(b, 3.0, .18, 0, 22, center=(0, 0, 1.0))
    hoop(b, 3.0, .18, 62, 22, center=(0, 0, 1.0))
    rod(b, -3.3, 3.3, .14, 1.0)
    b.ico(2, 1.3, lambda c, n, i: 'torin_3' if abs(c.y) < .35 else 'torin_1', seed=3, center=(0, 0, 1.0))
    for sx in (-1, 1): b.cyl((sx * 3.0, 0, 1.0), (sx * 1.2, 0, 1.0), .08, .08, 4, 'torin_3')
    for y in (-1, 1): b.cyl((0, y * 3.0, 1.0), (0, y * 1.2, 1.0), .08, .08, 4, 'torin_3')
    b.anchor('laser', (0, 3.3, 1.0)); b.anchor('engine', (0, -3.3, 1.0))

def warship(b):
    for R, tl in ((3.0, 0), (4.5, 28), (5.9, -28)):
        hoop(b, R, .22, tl, 26, center=(0, 0, 2.0))
    rod(b, -6, 6, .2, 2.0)
    for y in (5, 3.2, 1.4, -1.4, -3.2, -5):
        hoop(b, .7, .12, 90, 10, m='torin_3', center=(0, y, 2.0))
        b.lathe((0, y + .05, 2.0), (0, y - .05, 2.0), [(0, .45), (1, .45)], 6, 'torin_glow')
    core(b, 1.0, 2.0)
    for sx in (-1, 1): b.cyl((sx * 3.0, 0, 2.0), (sx * 1.0, 0, 2.0), .1, .1, 4, 'torin_1')
    b.anchor('laser', (-.7, 5.0, 2.0)); b.anchor('laser', (.7, 5.0, 2.0)); b.anchor('engine', (0, -6.0, 2.0))

# ---------------------------------------------------------------- the working fleet: miner, fighter, transporter, boss, and the station
def ball(b, x, y, z, r, hoop_r, tilt=0.0, band=True, m3=False):
    """A sphere held inside its hoop (a field bottle), with a glowing band round its middle."""
    b.ico(2 if r > 1.2 else 1, r, lambda c, n, i: 'torin_3' if (m3 or abs(c.y) < r * .3) else 'torin_1', seed=3, center=(x, y, z))
    if band: b.lathe((x, y + .05, z), (x, y - .05, z), [(0, r * 1.03), (1, r * 1.03)], 8, 'torin_glow')
    hoop(b, hoop_r, .1 if hoop_r < 2 else .15, tilt, 16, center=(x, y, z))

def coilgun(b, x, y, z, L, n):
    """A coil gun: a barrel through n magnet rings, a glowing muzzle."""
    b.cyl((x, y, z), (x, y + L, z), .1, .1, 5, 'torin_1')
    for k in range(n):
        yy = y + L * (k + .6) / (n + .4)
        for p, q in zip(range(6), range(1, 7)):
            a0, a1 = p * math.pi / 3, q * math.pi / 3
            b.cyl((x + .3 * math.cos(a0), yy, z + .3 * math.sin(a0)), (x + .3 * math.cos(a1), yy, z + .3 * math.sin(a1)), .06, .06, 3, 'torin_3')
    b.lathe((x, y + L, z), (x, y + L + .25, z), [(0, .12), (1, .05)], 5, 'torin_1', cap1='torin_glow')
    b.anchor('laser', (x, y + L + .25, z))

def magnet(b, y, R, z):
    hoop(b, R, .2, 90, 20, center=(0, y, z))
    b.lathe((0, y + .06, z), (0, y - .06, z), [(0, R * .96), (1, R * .96)], 12, 'torin_glow') if False else None
    for k in range(20):
        a = k * 2 * math.pi / 20
        if k % 2 == 0: b.box(R * math.cos(a), y, z + R * math.sin(a), .05, .45, .05, 'torin_glow')

def miner(b):
    z = 2.0
    rod(b, -4.4, 4.4, .14, z)
    magnet(b, 3.6, 1.7, z)
    for y in (1.6, -.2, -2.0): ball(b, 0, y, z, .8, 1.2, 0)
    b.ico(1, .5, lambda c, n, i: 'torin_3', seed=4, center=(0, 3.0, z - .9)); b.lathe((0, 3.05, z - .9), (0, 2.95, z - .9), [(0, .53), (1, .53)], 6, 'torin_glow')
    for sx in (-1, 1): coilgun(b, sx * 1.3, 2.0, z, 2.4, 4)
    b.anchor('engine', (0, -4.4, z))

def fighter(b):
    z = 1.8
    rod(b, -3.6, 3.8, .12, z)
    for y, t in ((1.4, 0), (0, 40), (-1.4, -40)): hoop(b, 1.2, .12, t, 16, center=(0, y, z))
    core(b, .4, z, 0)
    ball(b, 0, -2.4, z, .6, .9)
    b.ico(1, .4, lambda c, n, i: 'torin_3', seed=4, center=(0, 2.4, z - .5))
    for sx in (-1, 1): coilgun(b, sx * 1.5, .5, z, 3.6, 6)
    b.anchor('engine', (0, -3.6, z))

def transporter(b):
    z = 2.5
    rod(b, -7.5, 7.5, .16, z)
    for y in (2, -2.2, -6.4): ball(b, 0, y, z, 1.5, 2.4, 0 if y > -3 else 20)
    for k in range(3):
        a = k * 2 * math.pi / 3 + math.pi / 6
        x, zz = .0 + 1.0 * math.sin(a), z + 1.0 * math.cos(a)
        ball(b, x, 5.6, zz, .6, .9, 90)
    for sx in (-1, 1): coilgun(b, sx * 1.0, 5.0, z - .2, 2.6, 4)
    b.anchor('engine', (0, -7.5, z))

def boss(b):
    z = 3.0
    rod(b, -11, 11, .25, z)
    for k, (y, R) in enumerate(((6, 2.5), (3, 3.4), (0, 4.5), (-3, 3.4), (-6, 2.5))):
        hoop(b, R, .25, 0 if k % 2 == 0 else 30, 14, center=(0, y, z))
        ball(b, 0, y, z, R * .5 if k != 2 else 2.2, R * .6, 0, band=k == 2, m3=k == 2)
    for k in range(3):
        a = k * 2 * math.pi / 3
        ball(b, 1.4 * math.sin(a), 9, z + 1.4 * math.cos(a), .7, 1.0, 90, band=False)
    for sx, y in ((-1.2, 4), (1.2, 4), (-2.4, 4), (2.4, 4)): coilgun(b, sx, y, z - 1.4 if abs(sx) > 2 else z + 1.4, 5.0, 5)
    b.anchor('engine', (0, -11.0, z))

def station(b):
    """The Gate Ring, drawn at 75 cells and scaled to 150: nested hoops round a flat dock disc."""
    with b.at(scale=(2, 2, 1.5)):
        for R, n, t in ((36, 48, 0), (28, 40, 8), (20, 32, -8)): hoop(b, R, .5, t, n, center=(0, 0, 1.5))
        b.prism([(13 * math.cos(k * math.pi / 12), 13 * math.sin(k * math.pi / 12)) for k in range(24)], -1.3, -1.0, 'torin_1', top='torin_1')
        for k in range(24):
            a = k * math.pi / 12
            b.box(13.7 * math.cos(a), 13.7 * math.sin(a), -1.0, .9, .3, .05, 'torin_glow')
        b.anchor('dock', (0, 0, -.8))
        for k in range(4):
            a = k * math.pi / 2 + math.pi / 4
            b.cyl((13 * math.sin(a), 13 * math.cos(a), -.5), (20 * math.sin(a), 20 * math.cos(a), 1.5), .25, .25, 4, 'torin_2')
        for k in range(8):                                                               # berths: a pad under two coil arcs
            a = k * math.pi / 4 + math.pi / 8
            x, y = 20 * math.sin(a), 20 * math.cos(a)
            with b.at((x, y, -1.0), rz=-a):
                b.box(0, 0, 0, 6, 3.5, .08, 'torin_1')
                for sy in (-1, 1):
                    for j in range(6):
                        a0, a1 = j * math.pi / 6, (j + 1) * math.pi / 6
                        b.cyl((2.4 * math.cos(a0), sy * 1.75, 2.4 * math.sin(a0)), (2.4 * math.cos(a1), sy * 1.75, 2.4 * math.sin(a1)), .08, .08, 3, 'torin_3')
                b.box(0, 1.7, .08, 5, .15, .05, 'torin_glow')
            b.anchor('berth', (x, y, -.9))
        for k in range(6):                                                               # cargo spheres in hoops at radius 28
            a = k * math.pi / 3 + math.pi / 6
            ball(b, 28 * math.sin(a), 28 * math.cos(a), 1.5, 2.2, 3.4, 90 if k % 2 else 0, band=False)
        for k in range(16):                                                              # the collider: glowing segments on a ring
            a = k * math.pi / 8
            with b.at((24 * math.sin(a), 24 * math.cos(a), 1.5), rz=-a + math.pi / 2):
                b.box(0, 0, 0, 3.0, 1.2, 1.0, 'torin_glow' if k % 2 == 0 else 'torin_2')
        for k in range(6):                                                               # habitat spheres
            a = k * math.pi / 3
            ball(b, 32 * math.sin(a), 32 * math.cos(a), 1.5, 2.4, 3.2, 0, band=True)
        for k in range(6):                                                               # coil guns on the outer hoop pointing outward
            a = k * math.pi / 3 + math.pi / 6
            with b.at((36 * math.sin(a), 36 * math.cos(a), 1.5), rz=-a):
                coilgun(b, 0, 0, 0, 5.0, 5)

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('torin_' + role, 'alien', f, role)
for role, f in (('miner', miner), ('fighter', fighter), ('transporter', transporter), ('boss', boss)):
    draw('torin_' + role, 'race', f, role)
draw('astation_torin', 'rstation', station)
