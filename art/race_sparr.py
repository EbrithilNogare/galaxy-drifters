# Sparr: zero-gravity web spinners, so every ship is an open truss with pods hung on its nodes (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials sparr_1.._3 and sparr_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def frame(cx, y, z, rho, s=1.0):
    """Three nodes of a triangular frame (the point up)."""
    return [(cx + rho * math.cos(math.radians(a)) * s, y, z + rho * math.sin(math.radians(a))) for a in (90, 210, 330)]

def strut(b, p, q, r=.07):
    b.cyl(p, q, r, r, 4, 'sparr_2')

def node(b, p, glow=False, r=.1):
    b.ico(1, r, lambda c, n, i: 'sparr_glow' if glow else 'sparr_3', seed=1, center=p)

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

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('sparr_' + role, 'alien', f, role)
