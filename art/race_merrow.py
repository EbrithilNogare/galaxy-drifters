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

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('merrow_' + role, 'alien', f, role)
