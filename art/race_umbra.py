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

def ear(b, x, y, R, spread, heading, ribs, z=.2, th=.08, step=0, m='umbra_2', lip=0, lift=.02):
    """A flat fan with apex (x, y): radius R, `spread` degrees wide, pointing `heading` degrees from forward (clockwise), with ribs."""
    a0 = math.radians(heading - spread / 2); a1 = math.radians(heading + spread / 2)
    n = ribs
    arc = [(x + R * math.sin(a0 + (a1 - a0) * k / (n - 1)), y + R * math.cos(a0 + (a1 - a0) * k / (n - 1))) for k in range(n)]
    pts = [(x, y)] + [(x + (px - x) * (1 + lip), y + (py - y) * (1 + lip)) for px, py in arc]     # lip: the skin reaches past the ribs, or its corners lie under them and bake black
    if poly_area(pts) < 0: pts = pts[::-1]
    b.prism(pts, z - th, z, m)
    for k, (px, py) in enumerate(arc): b.cyl((x, y, z + lift + step * k), (px, py, z + lift), .05, .035, 4, 'umbra_3')     # step: each rib's root this much higher, as they meet in one point
    for p, q in zip(arc, arc[1:]): b.cyl((p[0], p[1], z + lift), (q[0], q[1], z + lift), .05, .05, 4, 'umbra_3')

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

def _at(r, a, x=0):
    """The point r cells from (x, 0) at a degrees."""
    return x + r * math.cos(math.radians(a)), r * math.sin(math.radians(a))
def _disc(r, x=0, y=0, n=24): return [(x + r * math.cos(2 * math.pi * k / n), y + r * math.sin(2 * math.pi * k / n)) for k in range(n)]
def _arc(r0, r1, a0, a1, x=0, n=6):
    A = [a0 + (a1 - a0) * k / n for k in range(n + 1)]
    return [_at(r1, a, x) for a in A] + [_at(r0, a, x) for a in A[::-1]]

def _berth(b, x, y, turn):
    with b.at((x, y, -1.0), rz=math.radians(turn)):
        b.box(0, 0, 0, 6, 3.4, .1, 'umbra_2')
        for dx in (-2.7, 2.7): b.box(dx, 0, .1, .22, 2.4, .05, 'umbra_glow')
        for dx in (-1.2, 1.2): b.box(dx, 0, .1, .14, 2.8, .03, 'umbra_1')
    b.anchor('berth', (x, y, -.9))

def station(b):
    """The Great Ear, drawn at 75 cells and scaled to 150: nine ears side by side in a bow hear the whole system; what they hear runs down three bones to the heart, and the harbour lies behind it."""
    D = -26                                                                        # the dock's middle
    with b.at(scale=(2, 2, 1.5)):
        big = [-80 + 20 * k for k in range(9)]
        for a in big: ear(b, *_at(19.5, a), 15.5, 44, 90 - a, 8, z=.3, th=.4, step=.006, lip=.035, lift=.05)
        for a in big[:-1]: ear(b, *_at(19.0, a + 10), 8.5, 46, 80 - a, 6, z=1.4, th=.3, step=.006, m='umbra_1', lip=.05, lift=.05)     # small dark ones in front of the gaps
        b.stack(_arc(18.7, 20.3, -90, 90, n=18), [(-.6, .2, .35, 0, 'umbra_1'), (.2, 1.0, 0, .35, 'umbra_1')])      # the bow, bevelled
        for a in big:                                                                                            # the drum of each ear
            x, y = _at(19.5, a)
            b.ico(1, 1.5, lambda c, n, i: 'umbra_3', center=(x, y, .9)); b.ring(_disc(1.9, x, y, 12), _disc(1.68, x, y, 12), .7, 1.05, 'umbra_glow')
        for s in (-1, 1):                                                                                        # the bow's ends: long sonic horns
            x, y = _at(19.5, s * 92)
            b.cyl((0, s * 19.5, .2), (-3.1, y, .2), .8, .36, 6, 'umbra_1')
            with b.at((x, y, .2), rz=math.pi / 2): sonic(b, 0, 0, 8.5, 2.0, z=0, rings=3)
        for a in (-60, 0, 60):                                                                                   # three bones: light runs down them, homes hang on them
            b.cyl((*_at(6, a), 0), (*_at(18.75, a), .2), .55, .4, 5, 'umbra_1')
            for r in (8.5, 11, 13.5, 16):
                x, y = _at(r, a)
                with b.at((x, y, .55), rz=math.radians(a)): b.box(0, 0, 0, .2, .9, .12, 'umbra_glow')
        for s in (-1, 1):
            for r, w, k in ((10.7, 1.3, -1), (13.4, 1.05, 1), (15.7, .85, 2)):
                x, y = _at(r, s * (78 + k)); chamber(b, x, y, .3, w)
                b.cyl((x, y, 0), (*_at(r, s * 60), 0), .22, .22, 4, 'umbra_1')
        b.prism(_disc(6.4), -1.4, -.4, 'umbra_1', inset=.5)                                                      # the heart
        b.ico(2, 4.6, lambda c, n, i: 'umbra_1' if abs(c.z) < .12 else 'umbra_3', scale=(1, 1, .85), center=(0, 0, .6)); b.ring(_disc(5.5), _disc(5.15), -.5, .1, 'umbra_glow')
        for k in range(6):
            x, y = _at(5.8, k * 60 + 30)
            with b.at((x, y, -.2), rz=math.radians(k * 60 - 60)): horn(b, 0, 0, 2.6, 1.0, z=0, rings=1)          # the foundry's horns
        b.cyl((-5, 0, -.5), (-17, 0, -.8), 1.1, 1.1, 6, 'umbra_1')
        b.prism(_disc(9.7, D), -2.0, -1.2, 'umbra_1'); b.prism(_disc(8.5, D), -1.2, -1.0, 'umbra_2')              # the dock, with ripples of sound on its floor
        for k in range(24):
            x, y = _at(7.8, k * 15, D)
            with b.at((x, y, -1.0), rz=math.radians(k * 15)): b.box(0, 0, 0, .28, .9, .06, 'umbra_glow')
        for r in (2.2, 4.2, 6.2):
            for k in range(3): b.prism(_arc(r, r + .28, k * 120 + r * 20, k * 120 + r * 20 + 80, D), -1.0, -.96, 'umbra_3')
        b.anchor('dock', (D, 0, -.8))
        for s in (-1, 1):                                                                                        # the stores: echo sacs in two nests
            b.prism([(-16.5, s * 2.2), (-7.5, s * 2.2), (-7.5, s * 9), (-16.5, s * 9)][::s], -1.5, -1.0, 'umbra_1')
            for i in range(3):
                for j in range(3):
                    if (i, j) != (1, 2): sac(b, -15 + i * 3, s * (3.4 + j * 2.3), -.2, 2.5, 1.7, 1.1, band=(i + j) % 3 == 0)
            x, y = _at(9.9, s * 90, D)
            with b.at((x, y, -.6), rz=0 if s > 0 else math.pi): sonic(b, 0, 0, 4.0, 1.1, z=0, rings=2)
            x, y = _at(6.0, s * 120)
            with b.at((x, y, .2), rz=math.radians(s * 120 - 90)): sonic(b, 0, 0, 3.6, 1.0, z=0, rings=2)
        for a in (-44, -16, 16, 44):
            b.cyl((*_at(14.5, a), -1.1), (*_at(19, a), -.4), .4, .55, 5, 'umbra_1'); _berth(b, *_at(13.0, a), a + 90)
        for a in (115, 150, 210, 245):
            b.cyl((*_at(9, a, D), -1.2), (*_at(11.6, a, D), -1.2), .4, .4, 5, 'umbra_1'); _berth(b, *_at(13.2, a, D), a + 90)

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('umbra_' + role, 'alien', f, role)
for role, f in (('miner', miner), ('fighter', fighter), ('transporter', transporter), ('boss', boss)):
    draw('umbra_' + role, 'race', f, role)
draw('astation_umbra', 'rstation', station)
