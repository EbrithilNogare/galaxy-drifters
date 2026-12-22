# Ossa: life with its skeleton outside, so every ship is bone (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials ossa_1.._3 and ossa_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from shipkit import hexagon
from catalog import draw

def vertebra(b, y, r, z=.3, spike=True):
    b.lathe((0, y + .1, z), (0, y - .1, z), [(0, r * .85), (.5, r), (1, r * .85)], 6, 'ossa_2')
    if spike: b.prism([(-.04, y + .08), (.04, y + .08), (0, y - .1)], z + r * .8, z + r * 1.5, 'ossa_3', inset=.0)
    b.box(0, y, z - .1, r * 2.1, .06, .2, 'ossa_1')

def bone(b, p0, p1, r0, r1, m='ossa_3'):
    b.cyl(p0, p1, r0, r1, 5, m)

def rib(b, y, side, R, H, segs=5, z=.3, r=.07):
    """A curved rib: from the spine out and round under, five bone segments."""
    pts = [(side * R * math.sin(a), y - (a / 2.4) * .35, z + H * (math.cos(a) * .5 + .1)) for a in [k * 2.2 / segs for k in range(segs + 1)]]
    for p, q in zip(pts, pts[1:]): bone(b, p, q, r, r)

def skull(b, y, L, W, H, jaw=False, teeth=5):
    """A wedge skull from y (back) forward L: a hooked snout, a crest, two eyes, a toothed jaw."""
    pts = [(0, y + L), (-W * .35, y + L * .72), (-W / 2, y + L * .25), (-W * .4, y), (W * .4, y), (W / 2, y + L * .25), (W * .35, y + L * .72)]
    b.prism(pts, 0, H, 'ossa_3', top='ossa_3', inset=.12)
    b.box(0, y + L * .45, H, .16, L * .75, .18, 'ossa_2')
    for sx in (-1, 1):
        b.prism(hexagon(.17, sx * W * .3, y + L * .3), H - .02, H + .04, 'ossa_glow')
    j0 = -(.15 + (.4 if jaw else 0))
    b.prism([(0, y + L * .95), (-W * .3, y + L * .6), (-W * .38, y + L * .1), (W * .38, y + L * .1), (W * .3, y + L * .6)], j0 - .12, j0, 'ossa_2', top='ossa_2')
    for sx in (-1, 1):
        for k in range(teeth):
            t = k / max(1, teeth - 1)
            tx, ty = sx * (W * .3 + (W * .08 - W * .3 + W * .3) * 0 - t * W * .26), y + L * (.2 + .7 * t)
            tx = sx * (W * .38 - t * W * .1)
            b.prism([(tx - .06, ty - .05), (tx + .06, ty - .05), (tx, ty + .18)], j0 - .12, j0 + .22, 'ossa_3', inset=.04)

def scout(b):
    skull(b, 0.4, 1.7, 1.5, .55)
    for i, r in enumerate((.4, .35, .3, .22)): vertebra(b, -.2 - i * .45, r, .25)
    b.prism(hexagon(.1, 0, -2.0), .2, .3, 'ossa_glow')
    b.anchor('laser', (0, 2.0, .2)); b.anchor('engine', (0, -2.0, .2))

def worker(b):
    for i in range(9):
        t = i / 8
        vertebra(b, 3.0 - i * .78, .2 + .15 * math.sin(math.pi * t))
    for y in (.9, 0, -.9):
        for sx in (-1, 1): rib(b, y, sx, 1.4, 1.0)
    for k in range(4):
        b.box(0, -.4 + k * .0, .12 + k * .0, .7, .7, .0, 'ossa_2') if False else None
    for k, (x, y) in enumerate(((-.3, .35), (.3, -.35), (-.3, -.9), (.3, .9))):
        b.box(x, y, .1, .7, .7, .55, 'ossa_2', top='ossa_3', chamfer=.06)
    b.box(0, 0, .65, .12, 1.8, .05, 'ossa_glow')
    skull(b, 2.6, 1.0, 1.0, .4, teeth=3)
    b.anchor('laser', (0, 3.6, .2)); b.anchor('engine', (0, -3.3, .2))

def warship(b):
    skull(b, 3.4, 3.2, 2.4, .9, jaw=True, teeth=6)
    for i in range(12):
        t = i / 11
        vertebra(b, 1.8 - i * .62, .5 - .25 * t, .4)
    for i in range(5):
        y = .8 - i * .8
        for sx in (-1, 1): rib(b, y, sx, 2.3 - i * .18, 1.5, segs=7, z=.4, r=.1)
    b.prism([(math.cos(k * math.pi / 4) * .7, -1.2 + math.sin(k * math.pi / 4) * .7) for k in range(8)], .2, 1.0, 'ossa_glow')
    for i in range(3): vertebra(b, -5.2 - i * .3, .25 - i * .06, .35)
    b.prism([(0, -7.0), (-.3, -6.0), (.3, -6.0)], .3, .45, 'ossa_3')
    for sx in (-1, 1): b.anchor('laser', (sx * .8, 5.8, -.4))
    b.anchor('engine', (0, -5.4, .3))

# ---------------------------------------------------------------- the working fleet: miner, fighter, transporter, boss, and the station
def lance(b, x, y, z, L=2.2, r=.1):
    """A bone lance in a cradle, pointing forward: a long sharpened spine with a glowing tip."""
    for dy in (.2, L * .5):
        b.box(x, y + dy, z - .12, .35, .12, .14, 'ossa_2')
    b.cyl((x, y, z), (x, y + L - .5, z), r, r, 5, 'ossa_3')
    b.lathe((x, y + L - .5, z), (x, y + L, z), [(0, r), (1, .02)], 5, 'ossa_3', cap1='ossa_glow')
    b.anchor('laser', (x, y + L, z))

def heart(b, x, y, z, r):
    b.prism([(x + r * math.cos(k * math.pi / 4), y + r * math.sin(k * math.pi / 4)) for k in range(8)], z, z + .3, 'ossa_glow')

def crates(b, x0, y0, nx, ny, s, z=.1):
    for i in range(nx):
        for j in range(ny):
            b.box(x0 + (i - (nx - 1) / 2) * (s + .08), y0 + (j - (ny - 1) / 2) * (s + .08), z, s, s, s * .75, 'ossa_2', top='ossa_3', chamfer=.06)

def tusk(b, x, y, z, L, r):
    b.lathe((x, y, z), (x, y + L, z), [(0, r), (1, .02)], 6, 'ossa_3')
    for k in (.3, .55, .8): b.lathe((x, y + L * k, z), (x, y + L * k + .08, z), [(0, r * (1 - k) * 1.2), (1, r * (1 - k) * 1.2)], 6, 'ossa_2')

def spine(b, y0, y1, n, r0, r1, z=.3):
    for i in range(n):
        t = i / max(1, n - 1)
        vertebra(b, y0 + (y1 - y0) * t, r0 + (r1 - r0) * t, z)

def miner(b):
    skull(b, 2.4, 2.4, 1.8, .7, jaw=True)
    tusk(b, 0, 4.8, .3, 2.0, .3)
    spine(b, 1.6, -4.0, 7, .35, .2, .3)
    for y in (1.0, 0, -1.0):
        for sx in (-1, 1): rib(b, y, sx, 1.8, 1.1)
    crates(b, 0, -.5, 2, 2, .7)
    heart(b, 0, 2.0, .35, .4)
    for sx in (-1, 1): lance(b, sx * .7, 2.6, .5)
    vertebra(b, -4.5, .15, .25); b.prism([(0, -5.4), (-.2, -4.7), (.2, -4.7)], .2, .35, 'ossa_3')
    b.anchor('engine', (0, -4.4, .2))

def fighter(b):
    skull(b, 1.2, 2.0, 1.2, .5, teeth=4)
    spine(b, 1.0, -3.5, 6, .28, .18, .3)
    for y in (.4, -.5):
        for sx in (-1, 1): rib(b, y, sx, 1.1, .9)
    crates(b, 0, -.05, 1, 1, .7)
    heart(b, 0, 1.0, .35, .3)
    for sx in (-1, 1): lance(b, sx * 1.4, -1.5, .4, 3.4)
    b.anchor('engine', (0, -3.8, .2))

def transporter(b):
    skull(b, 6.0, 1.8, 1.4, .55, jaw=True)
    spine(b, 6.0, -7.5, 16, .4, .25, .3)
    for y in (3, 1.5, 0, -1.5, -3):
        for sx in (-1, 1): rib(b, y, sx, 2.1, 1.5, segs=6, r=.09)
    for i in range(3):
        for sx in (-1, 1): b.box(sx * .95, 1.8 - i * 1.7 - .3, .1, .8, .8, .6, 'ossa_2', top='ossa_3', chamfer=.06)
    heart(b, 0, 4.2, .35, .5); heart(b, 0, -4.5, .35, .5)
    for sx in (-1, 1): lance(b, sx * .9, 6.5, .5, 2.6)
    b.anchor('engine', (0, -8.0, .2))

def boss(b):
    skull(b, 6.5, 4.2, 3.2, 1.2, jaw=True, teeth=8)
    for sx in (-1, 1): tusk(b, sx * 1.1, 9.4, .5, 2.0, .35)
    spine(b, 4.5, -9.0, 20, .6, .3, .5)
    for k in range(8):
        y = 3.2 - k * 1.0
        for sx in (-1, 1): rib(b, y, sx, 3.6 - k * .12, 2.4, segs=7, z=.5, r=.12)
    crates(b, 0, -.5, 4, 2, 1.0)
    heart(b, 0, -.5, .5, 1.2); heart(b, 0, 3.4, .5, .5); heart(b, 0, -5.2, .5, .5)
    for sx, y in ((-1.4, 6.5), (1.4, 6.5), (-2.4, 3.2), (2.4, 3.2), (-3.2, .8), (3.2, .8)): lance(b, sx, y, .6, 3.4)
    b.prism([(0, -12.5), (-.7, -10.0), (.7, -10.0)], .3, .5, 'ossa_3')
    b.anchor('engine', (0, -10.5, .3))

def station(b):
    """The Ossuary, drawn at 75 cells and scaled to 150: a ring of vertebrae with inward rib hooks round a pale floor."""
    with b.at(scale=(2, 2, 1.5)):
        floor = [(34 * math.cos(k * math.pi / 16), 34 * math.sin(k * math.pi / 16)) for k in range(32)]
        b.prism(floor, -1.6, -1.1, 'ossa_1', top='ossa_1')
        for k in range(40):
            a = k * 2 * math.pi / 40
            x, y = 35 * math.cos(a), 35 * math.sin(a)
            b.lathe((x * 1.0, y * 1.0, -.3), (x * 1.0, y * 1.0, -.3), [(0, 1), (1, 1)], 3, 'ossa_2') if False else None
            with b.at((x, y, -.8), rz=a - math.pi / 2):
                b.lathe((0, .5, 0), (0, -.5, 0), [(0, 1.1), (.5, 1.4), (1, 1.1)], 6, 'ossa_2')
                b.prism([(-.15, .3), (.15, .3), (0, -.3)], 1.0, 2.0, 'ossa_3')
            for j in range(6):                                                      # the rib hook: an arch from the ring inward
                t0, t1 = j / 6, (j + 1) / 6
                p = lambda t: (35 * math.cos(a) * (1 - .22 * t), 35 * math.sin(a) * (1 - .22 * t), -.3 + 3.2 * math.sin(math.pi * t * .9))
                bone(b, p(t0), p(t1), .28, .28)
        b.prism([(14 * math.cos(k * math.pi / 12), 14 * math.sin(k * math.pi / 12)) for k in range(24)], -1.1, -1.0, 'ossa_3')
        for k in range(24):
            a = k * math.pi / 12
            b.box(14.8 * math.cos(a), 14.8 * math.sin(a), -1.0, .9, .3, .05, 'ossa_glow')
        b.anchor('dock', (0, 0, -.8))
        for k in range(8):
            a = k * math.pi / 4 + math.pi / 8
            x, y = 22 * math.sin(a), 22 * math.cos(a)
            with b.at((x, y, -1.1), rz=-a):
                b.box(0, 0, 0, 6, 3.4, .08, 'ossa_3')
                for dx in (-2.7, 2.7): b.box(dx, 0, .08, .5, .15, .05, 'ossa_glow')
            b.anchor('berth', (x, y, -1.0))
        for a in (45, 135, 225, 315):
            x, y = 28 * math.sin(math.radians(a)), 28 * math.cos(math.radians(a))
            crates(b, x, y, 3, 3, 1.2, z=-1.1)
        for x in (-8, 8):
            with b.at((x, 30, -1.0), scale=1.4):
                skull(b, -1, 3.0, 2.2, .8, jaw=True)
            b.prism([(x + 1.0 * math.cos(k * math.pi / 3), 31.5 + 1.0 * math.sin(k * math.pi / 3)) for k in range(6)], -1.0, 0, 'ossa_glow')
        for a in (0, 90, 180, 270):
            x, y = 30 * math.sin(math.radians(a)), 30 * math.cos(math.radians(a))
            with b.at((x, y, -1.0), rz=-math.radians(a), scale=1.6):
                skull(b, -1, 2.2, 1.6, .7)
        for a in (20, 100, 160, 200, 260, 340):
            x, y = 33 * math.sin(math.radians(a)), 33 * math.cos(math.radians(a))
            with b.at((x, y, -.8), rz=-math.radians(a)):
                for dx in (-.8, .8): b.cyl((dx, 0, 0), (0, 1.2, 1.6), .12, .12, 4, 'ossa_2')
                lance(b, 0, 1.0, 1.8, 5.0, .14)

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('ossa_' + role, 'alien', f, role)
for role, f in (('miner', miner), ('fighter', fighter), ('transporter', transporter), ('boss', boss)):
    draw('ossa_' + role, 'race', f, role)
draw('astation_ossa', 'rstation', station)
