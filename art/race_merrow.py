# Merrow: ocean swimmers, so every ship is a manta ray (docs/design/13-races.md). Three ships: scout, worker, warship. 1 unit = 1 grid cell.
# Materials merrow_1.._3 (hull, dark to light) and merrow_glow (the only light) come from races[] (catalog.materials). Anchors: laser_, engine_.
import math
from kit import offset_poly
from shipkit import blade
from catalog import draw

def wing_pts(nose, half, tip_y, rear_x, rear_y, notch):
    """Diamond wing outline, counter-clockwise from the nose: nose, left tip, left rear, notch, right rear, right tip."""
    return [(0, nose), (-half, tip_y), (-rear_x, rear_y), (0, notch), (rear_x, rear_y), (half, tip_y)]

def wing(b, pts, t_under, t_top, step=False):
    """The flat wing: an underside plate, a ledge, then the top plate pulled in (optionally a second, smaller plate on it)."""
    b.stack(pts, [(-t_under, 0, 0, 0, 'merrow_1'), (0, t_top, .28, .5, 'merrow_2')])
    if step: b.stack(pts, [(t_top, t_top * 1.6, .9, 1.1, 'merrow_3')])
    o, n = offset_poly(pts, .04), offset_poly(pts, .26)
    for i, j in ((0, 1), (5, 0)):                 # the leading edges (nose to each tip) glow on the ledge
        b.prism([o[i], o[j], n[j], n[i]], 0, .04, 'merrow_glow')

def ridge(b, x, y0, y1, r, z):
    b.lathe((x, y0, z), (x, y1, z), [(0, .02), (.12, r), (.85, r), (1, .02)], 6, 'merrow_3')

def horn(b, x, y, tx, ty, w, z0, h, m='merrow_3'):
    """A flat curled horn from its root (x, y) to its tip (tx, ty)."""
    dx, dy = tx - x, ty - y
    L = math.hypot(dx, dy) or 1
    nx, ny = -dy / L * w / 2, dx / L * w / 2
    blade(b, [(tx + nx * .1, ty + ny * .1), (tx - nx * .1, ty - ny * .1), (x - nx, y - ny), (x + nx, y + ny)], z0, z0 + h * .3, z0 + h, m, 'merrow_2')

def tail(b, y0, y1, r0, r1, z=0):
    b.lathe((0, y0, z), (0, y1, z), [(0, r0), (1, r1)], 5, 'merrow_1', cap1='merrow_glow')

def scout(b):
    wing(b, wing_pts(1.4, 2.2, -.1, .9, -1.0, -.7), .16, .14)
    ridge(b, 0, 1.1, -.9, .2, .1)
    for sx in (-1, 1): horn(b, sx * .3, 1.2, sx * .55, 1.9, .3, .0, .14)
    tail(b, -.8, -2.2, .1, .02, .03)
    b.anchor('laser', (0, 1.4, .1)); b.anchor('engine', (0, -.9, 0))

def worker(b):
    wing(b, wing_pts(2.4, 3.7, -.2, 1.5, -1.8, -1.3), .25, .24)
    ridge(b, 0, 2.0, -1.6, .35, .15)
    for sx in (-1, 1):
        horn(b, sx * .9, 2.0, sx * 1.9, 3.6, .8, 0, .3)
        horn(b, sx * .9, 2.0, sx * 1.3, 3.3, .35, .1, .25, 'merrow_2')
    for sx in (-1, 1):                                         # the cargo: two sacs on the back beside the ridge, each with a glowing seam
        b.lathe((sx * 1.15, 1.3, .2), (sx * 1.15, -1.3, .2), [(0, .08), (.2, .6), (.5, .68), (.8, .55), (1, .08)], 8, ['merrow_1', 'merrow_2', 'merrow_2', 'merrow_1'])
        b.lathe((sx * 1.15, .1, .2), (sx * 1.15, -.05, .2), [(0, .72), (1, .72)], 8, 'merrow_glow')
    tail(b, -1.4, -3.6, .18, .03, .05)
    blade(b, [(0, -4.1), (0, -4.1), (-.35, -3.4), (.35, -3.4)], .0, .05, .12, 'merrow_3', 'merrow_2')
    b.anchor('laser', (0, 2.4, .1)); b.anchor('engine', (0, -1.5, 0))

def warship(b):
    wing(b, wing_pts(4.0, 5.5, -.5, 2.2, -3.2, -2.4), .4, .35, step=True)
    edge = lambda x: -2.4 - .8 * x / 2.2 if x <= 2.2 else -3.2 + (x - 2.2) / 3.3 * 2.7      # y of the rear wing edge at |x|
    for sx in (-1, 1): ridge(b, sx * .45, 3.2, -2.2, .45, .45)
    b.box(0, .5, .3, .9, 4.4, .25, 'merrow_2')
    for sx in (-1, 1):
        horn(b, sx * .7, 3.6, sx * 1.4, 4.7, .4, .1, .2)
        for x in (1.4, 3.2):                                     # barbs on the rear edge, a gun at each root
            y = edge(x)
            blade(b, [(sx * (x + .5), y - 2.3), (sx * (x + .5), y - 2.3), (sx * (x - .3), y + .1), (sx * (x + .3), y + .1)], -.05, .05, .32, 'merrow_3', 'merrow_2')
            b.box(sx * x, y - .7, .0, .06, 1.5, .36, 'merrow_glow')
            b.anchor('laser', (sx * x, y + .3, .4))
        for k in range(5): b.box(sx * 1.05, 1.8 - k * .6, .56, .06, .38, .03, 'merrow_1')    # gill slits on the top plate
    tail(b, -2.5, -6.2, .28, .04, .1)
    blade(b, [(0, -7.5), (0, -7.5), (-.3, -6.0), (.3, -6.0)], .0, .1, .2, 'merrow_3', 'merrow_2')
    b.prism([(-.35, -2.8), (-.35, -2.4), (.35, -2.4), (.35, -2.8)], .1, .2, 'merrow_glow')
    b.anchor('engine', (0, -2.7, 0))

# ---------------------------------------------------------------- the working fleet: miner, fighter, transporter, boss, and the station
def sac(b, x, y, z, L, r, seam=True):
    """A cargo sac: a faceted ellipsoid along Y with a glowing seam ring."""
    b.lathe((x, y + L / 2, z), (x, y - L / 2, z), [(0, .08), (.2, r * .85), (.5, r), (.8, r * .85), (1, .08)], 8, ['merrow_1', 'merrow_2', 'merrow_2', 'merrow_1'])
    if seam: b.lathe((x, y + .05, z), (x, y - .05, z), [(0, r * 1.04), (1, r * 1.04)], 8, 'merrow_glow')

def bulb(b, x, y, z, r):
    """A cabin bulb for passengers: a faceted dome with a glowing ring."""
    b.ico(1, r, lambda c, n, i: 'merrow_3' if c.z > 0 else 'merrow_1', scale=(1, 1, .8), seed=2, center=(x, y, z))
    b.lathe((x, y + .04, z), (x, y - .04, z), [(0, r * 1.02), (1, r * 1.02)], 8, 'merrow_glow')

def harpoons(b, x, y, z, n, L=1.2):
    """A bundle of n harpoon launch tubes pointing forward, each loaded with a barbed head on a glowing tether. Anchors at the mouths."""
    for i in range(n):
        tx = x + (i - (n - 1) / 2) * .26
        b.cyl((tx, y, z), (tx, y + L, z), .1, .1, 5, 'merrow_1')
        b.lathe((tx, y + L, z), (tx, y + L + .45, z), [(0, .1), (1, .01)], 4, 'merrow_3', cap0='merrow_3')
        b.cyl((tx, y + L * .2, z + .06), (tx, y + L, z + .06), .02, .02, 3, 'merrow_glow')
        b.anchor('laser', (tx, y + L + .45, z))

def comb(b, sx, nose, tip_x, tip_y, n):
    for k in range(n):
        t = (k + .5) / n
        x, y = sx * tip_x * t, nose + (tip_y - nose) * t
        blade(b, [(x + sx * .05, y + .65), (x + sx * .05, y + .65), (x - sx * .12, y), (x + sx * .12, y)], -.3, -.2, 0, 'merrow_3', 'merrow_3')

def miner(b):
    wing(b, wing_pts(3.0, 4.5, -.2, 1.8, -2.3, -1.8), .3, .28)
    ridge(b, 0, 2.6, -1.4, .3, .15)
    for sx in (-1, 1): comb(b, sx, 3.0, 4.5, -.2, 5)
    b.box(0, 3.0, .0, 1.0, .06, .05, 'merrow_glow')
    sac(b, 0, -.7, .55, 3.2, 1.1)
    bulb(b, 0, 1.6, .5, .6)
    for sx in (-1, 1): harpoons(b, sx * 1.0, .4, .3, 3)
    tail(b, -1.9, -4.8, .2, .03, .05)
    b.anchor('engine', (0, -1.9, 0))

def fighter(b):
    wing(b, wing_pts(3.2, 2.8, -.8, 1.0, -2.3, -1.6), .22, .22)
    ridge(b, 0, 2.6, -1.2, .25, .12)
    bulb(b, 0, 1.6, .38, .45)
    sac(b, 0, -.3, .35, 2.4, .45)
    for sx in (-1, 1): harpoons(b, sx * 1.3, .6, .25, 4, 1.5)
    tail(b, -1.6, -4.8, .14, .03, .05)
    blade(b, [(0, -5.3), (0, -5.3), (-.3, -4.4), (.3, -4.4)], .0, .05, .1, 'merrow_3', 'merrow_2')
    b.anchor('engine', (0, -1.6, 0))

def transporter(b):
    wing(b, wing_pts(5.4, 7.5, -.6, 3.4, -4.8, -3.8), .5, .4)
    ridge(b, 0, 4.8, -3.4, .5, .3)
    for sx in (-1, 1):
        sac(b, sx * 2.8, 2.0, .9, 4.2, 1.3); sac(b, sx * 2.8, -2.2, .9, 3.6, 1.2)
    for y in (4.0, 1.0, -2.0): bulb(b, 0, y, .75, .7)
    for sx in (-1, 1): harpoons(b, sx * 5.0, .5, .35, 3, 1.4)
    tail(b, -3.8, -8.5, .3, .04, .1)
    blade(b, [(0, -9.3), (0, -9.3), (-.4, -8.2), (.4, -8.2)], .0, .1, .2, 'merrow_3', 'merrow_2')
    b.anchor('engine', (0, -4.0, 0))

def boss(b):
    wing(b, wing_pts(8.4, 11.0, -1.0, 5.0, -7.5, -6.0), .6, .5, step=True)
    for sx in (-1, 1): ridge(b, sx * .8, 6, -4, .6, .6)
    for k in range(5): b.box(0, 5.2 - k * 2.0, .9, 2.2 - k * .1, 1.2, .35, 'merrow_3', top='merrow_2', chamfer=.1)
    for sx in (-1, 1): sac(b, sx * 3.8, -2.5, 1.2, 5.0, 1.5)
    for y in (5.0, 2.8, .6): bulb(b, 0, y, 1.35, .9)
    for sx in (-1, 1):
        for x, y in ((3.0, 4.5), (6.5, 3.0), (9.5, 1.0)): harpoons(b, sx * x, y, .55, 5, 1.6)
    for sx in (-1, 1):
        tail(b, -6.0, -13.0, .35, .04, .1) if False else b.lathe((sx * 1.2, -6.0, .1), (sx * 1.2, -13.0, .1), [(0, .35), (1, .04)], 5, 'merrow_1', cap1='merrow_glow')
        blade(b, [(sx * 1.2, -14.2), (sx * 1.2, -14.2), (sx * 1.2 - .4, -12.5), (sx * 1.2 + .4, -12.5)], .0, .1, .25, 'merrow_3', 'merrow_2')
        b.anchor('engine', (sx * 1.2, -6.2, .1))

def station(b):
    """A reef harbour, drawn at 75 cells and scaled to 150 (see rstation in art.models): a flat floor in a raised rim; dock oval in the middle, berths round it."""
    with b.at(scale=(2, 2, 1.5)):
        pts = wing_pts(30, 35, -2, 14, -24, -17)
        b.stack(pts, [(-1.6, -1.0, 0, 0, 'merrow_2')])                                   # the floor, below the play plane
        b.ring(offset_poly(pts, .2), offset_poly(pts, 5.0), -1.6, 1.4, 'merrow_1', top='merrow_3')   # the rim of reef plates
        o, n = offset_poly(pts, .3), offset_poly(pts, 1.3)
        for i, j in ((0, 1), (5, 0)): b.prism([o[i], o[j], n[j], n[i]], 1.4, 1.55, 'merrow_glow')
        dock = [(12 * math.cos(k * math.pi / 12), 7 * math.sin(k * math.pi / 12)) for k in range(24)]
        b.prism(dock, -1.0, -.9, 'merrow_1')                                              # the dock: a flat dark oval with its runway line
        b.box(0, 0, -.9, 20, .35, .05, 'merrow_glow')
        for sx in (-1, 1):
            for dy in (-4, 4): b.box(sx * 10.5, dy, -.9, 1.2, .5, .05, 'merrow_glow')
        b.anchor('dock', (0, 0, -.8))
        for sx in (-1, 1):                                                               # eight berths between pairs of fins
            for bx, by in ((20, 6), (22, -1), (20, -8), (11, -13)):
                x = sx * bx
                b.box(x, by, -1.0, 7, 4, .06, 'merrow_1')
                for dy in (-2.3, 2.3): b.box(x, by + dy, -1.0, 7.2, .5, 1.0, 'merrow_3', top='merrow_2')
                b.prism([(x - 3.3, by - 1.7), (x + 3.3, by - 1.7), (x + 3.3, by - 1.55), (x - 3.3, by - 1.55)], -.94, -.88, 'merrow_glow')
                b.anchor('berth', (x, by, -.9))
        for r_, y in enumerate((13.5, 17.5)):                                             # cargo yard in front: two rows of sacs
            for c_ in range(5): sac(b, -6 + c_ * 3, y, -.3, 2.4, 1.0, seam=False)
        for k in range(4):                                                               # industry at the rear: four sieve towers on a pipe
            x = -9 + k * 6
            b.lathe((x, -15, -1), (x, -15, 4.5), [(0, 2.0), (.5, 1.3), (1, .5)], 8, 'merrow_3')
            b.lathe((x, -15, 1.6), (x, -15, 1.75), [(0, 1.45), (1, 1.45)], 8, 'merrow_glow')
        b.cyl((-9, -18, -.4), (9, -18, -.4), .5, .5, 6, 'merrow_2')
        for k in range(8):                                                               # habitat: eight bulbs on stalks along the front rims
            side = -1 if k < 4 else 1
            t = (k % 4 + .6) / 4.4
            x, y = side * 33 * t * .86, 27.5 - 30 * t * .86
            b.lathe((x, y, 1.0), (x, y, 2.4), [(0, .4), (1, .25)], 5, 'merrow_1')
            bulb(b, x, y, 3.0, 2.0)
        for x, y in ((0, 27), (-31, -1), (31, -1), (-12.5, -21), (12.5, -21)): harpoons(b, x, y - 1.0, 1.5, 5, 2.5)
        for sx in (-1, 1): b.cyl((sx * 4, -21, 1.0), (sx * 4, -21, 9), .12, .05, 4, 'merrow_3')

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('merrow_' + role, 'alien', f, role)
for role, f in (('miner', miner), ('fighter', fighter), ('transporter', transporter), ('boss', boss)):
    draw('merrow_' + role, 'race', f, role)
draw('astation_merrow', 'rstation', station)
