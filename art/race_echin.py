# Echin: armoured spheres from a heavy moon, so every ship is a spiked ball (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials echin_1.._3 and echin_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math, random
from catalog import draw

def sphere_dirs(n, seed=1):
    """n directions spread evenly over the sphere (Fibonacci)."""
    out = []
    for i in range(n):
        z = 1 - 2 * (i + .5) / n
        r = math.sqrt(1 - z * z)
        a = i * math.pi * (3 - math.sqrt(5))
        out.append((r * math.cos(a), r * math.sin(a), z))
    return out

def core(b, r, belt=False, z=0.0):
    rnd = random.Random(5)
    b.ico(2, r, lambda c, n, i: 'echin_1' if (belt and abs(c.z) < r * .3) else ('echin_2' if rnd.random() < .5 else 'echin_1'), jitter=.03, seed=5, center=(0, 0, z))

def spike(b, d, r0, L, rb, z, m='echin_3', tip=None):
    x, y, zz = d
    p0 = (x * r0 * .9, y * r0 * .9, z + zz * r0 * .9); p1 = (x * (r0 + L), y * (r0 + L), z + zz * (r0 + L))
    b.lathe(p0, p1, [(0, rb), (1, .03)], 4, m, cap1=tip or m)
    return p1

def urchin(b, r, n, L, rb, front_n, front_L, z):
    tips = []
    for d in sphere_dirs(n):
        front = d[1] > .6
        spike(b, d, r, front_L if front else L, rb, z, tip=None)
    return tips

def scout(b):
    z = 2.0
    core(b, 1.0, z=z)
    for d in sphere_dirs(18):
        front = d[1] > .6
        tip = spike(b, d, 1.0, 1.2 if front else 1.0, .14, z)
        if front and d[1] > .6: b.ico(1, .12, lambda c, n, i: 'echin_glow', seed=1, center=tip)
    b.anchor('laser', (0, 2.2, z)); b.anchor('engine', (0, -1.2, z))

def worker(b):
    z = 2.5
    core(b, 1.8, z=z)
    for d in sphere_dirs(24):
        spike(b, d, 1.8, 1.6 if d[1] > .7 else 1.2, .2, z)
    for k in range(8):
        a = k * math.pi / 4
        px, py = 2.8 * math.cos(a), 2.8 * math.sin(a)
        b.cyl((px * .55, py * .55, z), (px * .85, py * .85, z), .12, .12, 4, 'echin_1')
        b.ico(1, .65, lambda c, n, i: 'echin_2', seed=k, center=(px, py, z))
        b.lathe((px, py, z + .04), (px, py, z - .04), [(0, .68), (1, .68)], 6, 'echin_glow')
    b.anchor('laser', (0, 3.4, z)); b.anchor('engine', (0, -2.0, z))

def warship(b):
    z = 4.0
    core(b, 3.0, belt=True, z=z)
    cannons = []
    for d in sphere_dirs(40):
        spike(b, d, 3.0, 2.0 + .5 * math.sin(d[0] * 9), .3, z)
    fronts = sorted([d for d in sphere_dirs(40) if d[1] > .35], key=lambda d: -d[1])[:6]
    for d in fronts:
        x, y, zz = d
        tip = spike(b, d, 3.0, 3.4, .45, z, m='echin_2')
        b.ico(1, .4, lambda c, n, i: 'echin_glow', seed=1, center=tip)
        b.anchor('laser', tip)
    b.anchor('engine', (0, -3.4, z))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('echin_' + role, 'alien', f, role)
