# Sparr: zero-gravity web spinners, so every ship is an open truss with pods hung on its nodes (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials sparr_1.._3 and sparr_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def frame(cx, y, z, rho, s=1.0):
    """Three nodes of a triangular frame (the point up)."""
    return [(cx + rho * math.cos(math.radians(a)) * s, y, z + rho * math.sin(math.radians(a))) for a in (90, 210, 330)]

def strut(b, p, q, r=.07):
    b.cyl(p, q, r, r, 3, 'sparr_2')

def node(b, p, glow=False, r=.1):
    x, y, z = p
    b.lathe((x, y, z - r * 1.2), (x, y, z + r * 1.2), [(0, 0), (.5, r * 1.2), (1, 0)], 3, 'sparr_glow' if glow else 'sparr_3')       # a small double pyramid

def truss(b, cx, ys, z, rho, glow_ends=True, r=.07, tilt=0.0, x0=0.0, y0=0.0):
    """A triangular truss tube along Y: a frame at every y, edge struts and diagonals between them. Returns the frames."""
    frames = [frame(cx, y, z, rho) for y in ys]
    for k, f in enumerate(frames):
        for i in range(3):
            strut(b, f[i], f[(i + 1) % 3], r)
            node(b, f[i], glow=glow_ends and k in (0, len(frames) - 1), r=r * 1.5)
        if k:
            g = frames[k - 1]
            for i in range(3):
                strut(b, f[i], g[i], r)
                strut(b, f[i], g[(i + 1) % 3], r * .7)
    return frames

def pod(b, x, y, z, rx, ry, glow=False):
    b.ico(2, 1.0, lambda c, n, i: 'sparr_1' if abs(c.z) > .3 or not glow else 'sparr_glow', scale=(rx, ry, rx), seed=3, center=(x, y, z))

def scout(b):
    fr = truss(b, 0, (1.8, 0, -1.8), .6, .55)
    pod(b, 0, -1.8, .0, .5, .9)
    b.cyl((0, -1.8, .2), (0, -1.8, .6 - .55 * .5), .05, .05, 4, 'sparr_2')
    b.anchor('laser', (0, 1.8, 1.0)); b.anchor('engine', (0, -1.8, .1))

def worker(b):
    fr = truss(b, 0, (3.2, 1.6, 0, -1.6, -3.2), 1.0, .8)
    for sx in (-1, 1):
        for y in (1.6, -1.6):
            pod(b, sx * 1.7, y, .2, .7, 1.2)
            for dy in (-.4, .4): b.cyl((sx * 1.7, y + dy, .7), (sx * .55, y, 1.0 - .4), .035, .035, 4, 'sparr_2')
    b.anchor('laser', (0, 3.2, 1.8)); b.anchor('engine', (0, -3.2, 1.0))

def warship(b):
    z = 1.4
    truss(b, 0, [5.4 - k * 1.8 for k in range(7)], z, 1.1)
    pod(b, 0, 0, z, 1.2, 1.5, glow=True)
    guns = []
    for sx in (-1, 1):
        a = math.radians(40)
        for k in range(4):
            d = 1.6 * (k + 1)
            cx, cy = sx * (1.1 + d * math.sin(a)), d * math.cos(a)
            frs = frame(0, 0, 0, .6)
            f = [(cx + (p[0]) * 1.0, cy, z + (p[2])) for p in frs]
            for i in range(3):
                strut(b, f[i], f[(i + 1) % 3], .06); node(b, f[i], glow=k == 3, r=.09)
            if k:
                pcx, pcy = sx * (1.1 + 1.6 * k * math.sin(a)), 1.6 * k * math.cos(a)
                g = [(pcx + p[0], pcy, z + p[2]) for p in frs]
                for i in range(3): strut(b, f[i], g[i], .06); strut(b, f[i], g[(i + 1) % 3], .045)
            else:
                for i in range(3): strut(b, f[i], (sx * .9, 0, z + [.55, -.275, -.275][i] * 2 * .0 + [1.1, -.55, -.55][i] * .0 + [1.1, -.55, -.55][i]), .06)
        pod(b, sx * (1.1 + 6.4 * math.sin(a) + .6), 6.4 * math.cos(a) + .5, z, .6, 1.0, glow=True)
        guns.append((sx * (1.1 + 6.4 * math.sin(a) + .6), 6.4 * math.cos(a) + 1.4, z))
    for g in guns: b.anchor('laser', g)
    b.anchor('engine', (0, -5.4, z))

# ---------------------------------------------------------------- the working fleet: miner, fighter, transporter, boss, and the station
def cage(b, x, y, z, sx, sy, sz, items=2, r=.05, rocks=False):
    """An open cube frame (twelve struts) with `items` crates or rocks hung in it: a cargo bay."""
    c = [(x + dx * sx / 2, y + dy * sy / 2, z + dz * sz / 2) for dx in (-1, 1) for dy in (-1, 1) for dz in (-1, 1)]
    for i in range(8):
        for j in range(i + 1, 8):
            d = sum(a != b2 for a, b2 in zip([c[i][k] for k in range(3)], [c[j][k] for k in range(3)]))
            if d == 1: strut(b, c[i], c[j], r)
    for p in c: node(b, p, r=r * 1.4)
    for k in range(items):
        ix, iy = x + (k - (items - 1) / 2) * sx * .4, y + (k - (items - 1) / 2) * sy * .3
        if rocks: b.ico(1, min(sx, sy) * .28, lambda cc, n, i: 'sparr_1', jitter=.15, seed=k + 1, center=(ix, iy, z))
        else: b.box(ix, iy, z - sz * .3, sx * .38, sy * .32, sz * .55, 'sparr_1', top='sparr_3', chamfer=.05)

def caster(b, x, y, z):
    """A web caster: a hexagonal ring nozzle on a short boom, a spool behind it, a net cone of eight glowing filaments loaded."""
    b.cyl((x, y - .8, z), (x, y, z), .12, .12, 5, 'sparr_2')
    b.lathe((x, y - .5, z), (x, y - .1, z), [(0, .3), (1, .3)], 6, 'sparr_1', cap0='sparr_2', cap1='sparr_2')
    ring = [(x + .38 * math.cos(k * math.pi / 3), z + .38 * math.sin(k * math.pi / 3)) for k in range(6)]
    for i in range(6):
        p, q = ring[i], ring[(i + 1) % 6]
        b.cyl((p[0], y, p[1]), (q[0], y, q[1]), .06, .06, 4, 'sparr_3')
    for k in range(8):
        a = k * math.pi / 4
        b.cyl((x + .3 * math.cos(a), y, z + .3 * math.sin(a)), (x + .05 * math.cos(a), y + 1.1, z + .05 * math.sin(a)), .018, .018, 3, 'sparr_glow')
    b.anchor('laser', (x, y + 1.1, z))

def claw(b, x, y, z, L, spread):
    for k in (-1, 0, 1):
        p0 = (x, y, z)
        pm = (x + k * spread * .6, y + L * .55, z - .1)
        p1 = (x + k * spread * .3, y + L, z - .2)
        strut(b, p0, pm, .06); strut(b, pm, p1, .05); node(b, p1, glow=True, r=.1)

def drum(b, x, y, z, L, r):
    b.lathe((x - L / 2, y, z), (x + L / 2, y, z), [(0, r), (1, r)], 8, 'sparr_2', cap0='sparr_3', cap1='sparr_3')
    b.lathe((x - .05, y, z), (x + .05, y, z), [(0, r * 1.06), (1, r * 1.06)], 8, 'sparr_glow')

def miner(b):
    truss(b, 0, (3.2, 1.6, 0, -1.6, -3.2), 1.0, .7)
    claw(b, 0, 3.2, 1.2, 1.8, 1.2)
    for sx in (-1, 1):
        cage(b, sx * 1.9, -.3, 1.0, 1.6, 2.2, 1.2, 2, rocks=True)
        for dy in (-1.4, 1.0): strut(b, (sx * .65, dy, 1.0), (sx * 1.1, dy, 1.0), .05)
        caster(b, sx * 1.2, 2.6, 1.0)
    drum(b, 0, -4.0, 1.0, 1.6, .8)
    pod(b, 0, 1.0, .1, .6, 1.0)
    b.anchor('engine', (0, -4.6, 1.0))

def fighter(b):
    truss(b, 0, (3.0, 1.0, -1.0, -3.0), 1.0, .5)
    for sx in (-1, 1):
        strut(b, (sx * .4, -1.0, .75), (sx * 2.0, -1.5, 1.0), .05); strut(b, (sx * .4, 1.0, .75), (sx * 2.0, -1.5, 1.0), .05); node(b, (sx * 2.0, -1.5, 1.0), glow=True)
        caster(b, sx * 1.7, 2.6, 1.0)
    cage(b, 0, -1.2, 1.0, 1.2, 1.4, .9, 1)
    pod(b, 0, 1.0, .35, .4, .7)
    b.anchor('engine', (0, -3.4, 1.0))

def transporter(b):
    truss(b, 0, [7.2 - k * 1.8 for k in range(9)], 1.2, .9)
    for sx in (-1, 1):
        for y in (3.2, 0, -3.2):
            cage(b, sx * 2.5, y, 1.2, 1.8, 2.6, 1.4, 2)
            strut(b, (sx * .9, y, 1.2), (sx * 1.6, y, 1.2), .05)
        caster(b, sx * 1.5, 6.5, 1.2)
    for y in (4, 0, -4):
        pod(b, 0, y, .1, .7, 1.2)
        b.lathe((0, y + .05, .1), (0, y - .05, .1), [(0, .76), (1, .76)], 8, 'sparr_glow')
    b.anchor('engine', (0, -7.6, 1.2))

def boss(b):
    z = 1.5
    truss(b, 0, [10.5 - k * 2.1 for k in range(11)], z, 1.3)
    pod(b, 0, 0, z, 1.8, 1.8, glow=True)
    for y in (6, 2, -2, -6):
        for sx in (-1, 1):
            cage(b, sx * 3.0, y, z, 2.2, 3.0, 1.6, 2)
            strut(b, (sx * 1.3, y, z), (sx * 1.9, y, z), .06)
    for y in (3, 0, -3): pod(b, 0, y, .0, .9, 1.4)
    for sx in (-1, 1):
        a = math.radians(40)
        prev = None
        for k in range(5):
            d = 2.0 * (k + 1)
            cx, cy = sx * (1.3 + d * math.sin(a)), 2 + d * math.cos(a)
            f = frame(0, 0, 0, .7)
            f = [(cx + p[0], cy, z + p[2]) for p in f]
            for i in range(3): strut(b, f[i], f[(i + 1) % 3], .06); node(b, f[i], glow=k == 4, r=.1)
            if prev:
                for i in range(3): strut(b, f[i], prev[i], .06); strut(b, f[i], prev[(i + 1) % 3], .045)
            else:
                for i in range(3): strut(b, f[i], (sx * 1.3, 2, z + [1.3, -.65, -.65][i] * .8), .06)
            prev = f
        caster(b, cx, cy + .3, z)
        caster(b, sx * 1.7, 10.0, z)
    b.anchor('engine', (0, -11.0, z))

def station(b):
    """The Lattice Anchorage, drawn at 75 cells and scaled to 150: an open space frame round a flat landing deck."""
    with b.at(scale=(2, 2, 1.5)):
        b.prism([(12 * math.cos(k * math.pi / 12), 12 * math.sin(k * math.pi / 12)) for k in range(24)], -1.3, -1.0, 'sparr_1', top='sparr_1')
        for k in range(24):
            a = k * math.pi / 12
            b.box(12.6 * math.cos(a), 12.6 * math.sin(a), -1.0, .9, .3, .05, 'sparr_glow')
        b.anchor('dock', (0, 0, -.8))
        ring = [(13.5 * math.sin(k * math.pi / 12), 13.5 * math.cos(k * math.pi / 12)) for k in range(24)]
        for i in range(24):
            p, q = ring[i], ring[(i + 1) % 24]
            for dz in (-1.0, 1.0): strut(b, (p[0], p[1], dz), (q[0], q[1], dz), .14)
            strut(b, (p[0], p[1], -1.0), (p[0], p[1], 1.0), .12); strut(b, (p[0], p[1], -1.0), (q[0], q[1], 1.0), .1)
            node(b, (p[0], p[1], 1.0), r=.25)
        for k in range(6):
            a = math.radians(k * 60)
            dx, dy = math.sin(a), math.cos(a)
            prevf = None
            for j in range(9):
                d = 14 + j * 2.5
                f = [(dx * d + (-dy) * 1.2 * math.cos(t) , dy * d + dx * 1.2 * math.cos(t), 1.2 * math.sin(t)) for t in (math.radians(90), math.radians(210), math.radians(330))]
                for i in range(3): strut(b, f[i], f[(i + 1) % 3], .1)
                if prevf:
                    for i in range(3): strut(b, f[i], prevf[i], .1); strut(b, f[i], prevf[(i + 1) % 3], .07)
                prevf = f
                if j % 3 == 2: node(b, f[0], r=.2)
            ex, ey = dx * 36.5, dy * 36.5
            with b.at((ex, ey, -1.0), rz=-a):
                b.box(0, 0, 0, 6, 4, .08, 'sparr_1')
                for sx in (-1, 1): strut(b, (sx * 3, -2, 0), (sx * 3, 2, 0), .08)
                for sy in (-1, 1): strut(b, (-3, sy * 2, 0), (3, sy * 2, 0), .08); node(b, (-3, sy * 2, 0), glow=True); node(b, (3, sy * 2, 0), glow=True)
            b.anchor('berth', (ex, ey, -.9))
            caster(b, dx * 33 + (-dy) * 3, dy * 33 + dx * 3, 1.2) if False else None
            with b.at((dx * 33, dy * 33, 1.2), rz=-a):
                caster(b, 0, 1.0, 0)
            gx, gy = math.sin(a + math.pi / 6) * 24, math.cos(a + math.pi / 6) * 24
            b.box(gx, gy, -1.0, 6, 4, .08, 'sparr_1')
            b.anchor('berth', (gx, gy, -.9))
            cx_, cy_ = dx * 22 - dy * 2.5, dy * 22 + dx * 2.5
            cage(b, cx_, cy_, -2.2, 3, 3, 2, 3)
            pod(b, dx * 28 + dy * 2.2, dy * 28 - dx * 2.2, 2.3, 1.5, 2.4, glow=True)
            pod(b, dx * 18 + dy * 2.2, dy * 18 - dx * 2.2, 2.3, 1.5, 2.4, glow=True) if k < 2 else None
        for sy in (-1, 1):
            drum(b, 0, sy * 26, 0, 5, 3)
            strut(b, (-3.0, sy * 26 - 3, 0), (3.0, sy * 26 + 3, 0), .08) if False else None
            for dx2 in (-2.8, 2.8):
                for dy2 in (-3.2, 3.2): strut(b, (dx2, sy * 26 + dy2, 3.2), (dx2, sy * 26 + dy2, -3.2), .1)

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('sparr_' + role, 'alien', f, role)
for role, f in (('miner', miner), ('fighter', fighter), ('transporter', transporter), ('boss', boss)):
    draw('sparr_' + role, 'race', f, role)
draw('astation_sparr', 'rstation', station)
