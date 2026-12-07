# The 11 player ship classes, designed one by one after the pixel art fleet (design/ship-sprites.js).
# Every design draws the right half (x > 0) and mirrors it. The inner grid sits at the centre:
# cell (c, r) centre = (c - (w-1)/2, (h-1)/2 - r); engine slots in a row below it at y = -h/2 - .5.
import math
from kit import B, mirror_x, chamfer_rect

SHIPS = {s['id']: s for s in [
    dict(id='nano', role='Starter', floors=1, w=1, h=3, engines=1, outer=1),
    dict(id='micro', role='Starter', floors=1, w=2, h=3, engines=1, outer=1),
    dict(id='mili', role='All-round', floors=1, w=3, h=3, engines=1, outer=2),
    dict(id='mids', role='Speed', floors=2, w=2, h=5, engines=4, outer=4),
    dict(id='midt', role='Transporter', floors=2, w=3, h=6, engines=2, outer=4),
    dict(id='bigs', role='Speed', floors=2, w=3, h=7, engines=6, outer=6),
    dict(id='bigt', role='Transporter', floors=2, w=4, h=8, engines=4, outer=6),
    dict(id='max', role='All-round', floors=2, w=5, h=8, engines=4, outer=10),
    dict(id='maxs', role='Speed', floors=2, w=4, h=6, engines=8, outer=8),
    dict(id='maxf', role='Fighter', floors=2, w=4, h=7, engines=4, outer=16),
    dict(id='maxt', role='Transporter', floors=3, w=5, h=9, engines=6, outer=8),
]}

# ---------------------------------------------------------------- shared parts
def hull(b, right, z0, z1, mat='paint_main', skirt='metal_dark', round_=.14, top=None):
    """A rounded hull from its right-half outline: dark skirt, painted body, bevelled top. Inside views draw the tub instead."""
    pts = mirror_x(right)
    if b.interior: return pts
    zs = z0 + (z1 - z0) * .3
    b.stack(pts, [(z0, zs, .08, 0, skirt), (zs, z1 - round_, 0, 0, mat), (z1 - round_, z1, 0, round_, top or mat)])
    return pts

def canopy(b, right, z, h=.14, frame='metal_dark'):
    pts = mirror_x(right)
    from kit import offset_poly
    b.prism(offset_poly(pts, -.06), z - .02, z + .05, frame, bevel=.02)
    b.prism(pts, z + .05, z + .05 + h, 'glass', bevel=h * .55)
    # glint strip
    ys = [p[1] for p in right]
    b.box(-.08, max(ys) - (max(ys) - min(ys)) * .35, z + .05 + h - .005, .06, (max(ys) - min(ys)) * .3, .02, 'metal_light')

# ---------------------------------------------------------------- Nano: patched-up service pod
def nano(b, sh):
    top = .72
    hull(b, [(0, 2.55), (.3, 2.48), (.55, 2.25), (.72, 1.85), (.8, 1.3), (.82, -1.9), (.74, -2.45), (.5, -2.7), (0, -2.75)], 0, top)
    canopy(b, [(0, 2.3), (.3, 2.17), (.44, 1.8), (.42, 1.3), (.26, 1.08), (0, 1.02)], top - .03, frame='paint_accent')

    def side():
        # long side tank on struts, fed by a pipe over the hull
        b.tank(1.13, -1.75, 1.15, .4, .3, 'paint_accent', ends='metal')
        for y in (-1.0, .35):
            b.box(.95, y, .22, .38, .26, .26, 'metal_dark', bevel=.04)
            b.cyl((.78, y, .35), (1.0, y, .35), .07, .07, 6, 'metal')
        b.pipe([(1.05, -1.3, .62), (.78, -1.3, .8), (.3, -1.3, .8), (.3, -.95, .8)], .05)
        b.lamp(1.13, 1.0, .69, 'lamp_y', .07)
        # cheek vents, nose thruster, running light
        b.vents(.62, -1.45, top - .02, .22, .55, 3, axis='x')
        b.cyl((.66, 1.95, .38), (.86, 1.95, .38), .08, .1, 6, 'metal_dark', cap1='metal_black')
        b.box(.8, .2, .44, .06, .2, .1, 'lamp_g')
    b.sym(side)

    # deck: plates, spine, socket, rear machinery
    b.plates(-.5, -.95, .5, .5, top - .02, 2, 2, 'paint_main', h=.05)
    b.box(0, -.25, top + .02, .2, 1.3, .07, 'metal_mid', chamfer=.04, bevel=.02)
    b.socket(0, .78, top + .02, .24)
    b.box(0, -1.75, top - .03, .9, .95, .06, 'metal', bevel=.03)
    b.vents(0, -1.75, top + .03, .7, .7, 4)
    b.hazard(0, -2.42, top - .06, .7, .2, 4)
    # rear engine block
    b.box(0, -2.62, .1, .86, .62, .5, 'metal_dark', bevel=.06)
    b.box(0, -2.62, .6, .5, .5, .06, 'metal_mid', bevel=.02)
    b.engine(0, -2.9, .36, .3, .5)
    # the patch: a mismatched plate bolted on one side, an antenna on the other
    b.box(.42, -.55, top - .01, .32, .5, .05, 'paint_accent', bevel=.015)
    b.rivets([(.3, -.35), (.54, -.35), (.3, -.75), (.54, -.75)], top + .04)
    b.cyl((-.5, -2.05, top - .05), (-.5, -2.05, top + .45), .03, .02, 5, 'metal')
    b.lathe((-.5, -2.05, top + .45), (-.5, -2.05, top + .55), [(0, .05), (.5, .06), (1, 0)], 6, 'lamp_r')
    # underside keel, nose bumper
    b.box(0, -.2, -.06, .5, 3.2, .08, 'metal_dark', bevel=.02)
    b.box(0, 2.5, .12, .44, .18, .26, 'metal_dark', chamfer=.06, bevel=.03)

# ---------------------------------------------------------------- Micro: tug with grabber arms
def claw(b, x, y, z, reach=1.0, s=1.0):
    """Grabber on an arm, pointing forward (+Y), centred on x."""
    b.cyl((x, y, z), (x, y + .5 * s, z), .2 * s, .2 * s, 8, 'metal_dark', cap1='metal_mid')
    b.cyl((x, y + .5 * s, z), (x, y + .75 * s, z), .12 * s, .12 * s, 8, 'metal')
    b.box(x, y + .9 * s, z - .17 * s, .62 * s, .32 * s, .34 * s, 'metal', bevel=.04 * s, chamfer=.06 * s)
    for side in (-1, 1):
        fx = x + side * .22 * s
        b.prism([(fx - .07 * s, y + .95 * s), (fx + .07 * s, y + .95 * s), (fx + .06 * s, y + (.95 + reach * .6) * s), (fx - .06 * s, y + (.95 + reach * .6) * s)], z - .1 * s, z + .1 * s, 'metal', bevel=.025 * s)
        tip = y + (.95 + reach * .6) * s
        b.prism([(fx - .06 * s, tip - .02), (fx + .06 * s, tip - .02), (fx - side * .02 * s, tip + .22 * s), (fx - side * .16 * s, tip + .2 * s)], z - .09 * s, z + .09 * s, 'metal_light')
        b.cyl((fx, y + .95 * s, z), (fx, y + .95 * s, z + .14 * s), .06 * s, .06 * s, 6, 'metal_dark')
    b.cyl((x - .2 * s, y + .4 * s, z + .2 * s), (x - .2 * s, y + .95 * s, z + .1 * s), .04 * s, .04 * s, 5, 'metal_light')

def micro(b, sh):
    top = .78
    hull(b, [(0, 2.5), (.7, 2.45), (1.08, 2.2), (1.3, 1.75), (1.32, -2.2), (1.15, -2.65), (.6, -2.82), (0, -2.85)], 0, top)
    # red hood over the front, glass in it
    hood = mirror_x([(0, 2.52), (.72, 2.47), (1.1, 2.22), (1.24, 1.8), (1.2, .95), (0, .9)])
    b.stack(hood, [(top - .1, top + .12, 0, 0, 'paint_accent'), (top + .12, top + .22, 0, .1, 'paint_accent')])
    canopy(b, [(0, 2.25), (.62, 2.2), (.85, 1.95), (.88, 1.55), (.7, 1.3), (0, 1.28)], top + .2)
    b.box(0, 1.0, top + .12, 1.9, .14, .08, 'paint_accent_dark')

    def side():
        # side pod with accent band and vents, arm with claw in front of it
        b.tank(1.8, -2.45, .55, .45, .44, 'paint_main', bands=(.3, .34), band='paint_accent', ends='metal')
        b.vents(1.8, -1.55, .87, .42, .7, 4)
        b.box(1.8, -.1, .55, .16, .4, .38, 'metal_dark', bevel=.03)
        b.lamp(1.8, -2.35, .86, 'lamp_r', .07)
        claw(b, 1.8, .3, .45, reach=1.1, s=1.35)
        b.box(1.65, -.35, top + .02, .55, .42, .1, 'metal_dark', bevel=.03)
        b.cyl((1.4, -.35, top + .07), (1.95, -.35, top + .07), .07, .07, 6, 'metal')
        # struts to the hull
        b.box(1.5, -1.9, .3, .5, .36, .32, 'metal_dark', bevel=.04)
        b.box(1.5, -.6, .3, .5, .36, .32, 'metal_dark', bevel=.04)
        # nose thruster
        b.cyl((1.25, 2.05, .4), (1.45, 2.05, .4), .08, .1, 6, 'metal_dark', cap1='metal_black')
    b.sym(side)

    # crossbar with the gun in the middle
    b.box(0, -.35, top - .02, 1.5, .55, .12, 'metal_dark', bevel=.04, chamfer=.06)
    b.socket(0, -.35, top + .1, .28)
    b.plates(-1.05, -2.05, 1.05, -.75, top - .02, 2, 2, 'paint_main', h=.05)
    b.plates(-1.05, .05, 1.05, .8, top - .02, 2, 1, 'paint_main', h=.05)
    b.hazard(0, -2.35, top - .02, 1.3, .3, 6)
    # engine block
    b.box(0, -2.75, .1, 1.05, .6, .55, 'metal_dark', bevel=.06)
    b.vents(0, -2.75, .65, .7, .4, 3, axis='y')
    b.engine(0, -3.05, .38, .38, .55)
    b.box(0, -.2, -.06, .9, 3.8, .08, 'metal_dark', bevel=.02)

# ---------------------------------------------------------------- Mili: gunboat with twin gun pods
def gun_pod(b, x, y0, y1, z, r):
    """Armoured pod: pointed armoured nose ring, painted body, gun socket on top, small thruster behind."""
    L = y1 - y0
    b.lathe((x, y0, z), (x, y1, z),
            [(0, r * .55), (.04, r * .85), (.08, r), (.62, r), (.62, r * 1.06), (.7, r * 1.06), (.7, r), (.86, r * .9), (.96, r * .55), (1, r * .2)],
            12, ['metal_dark', 'metal_dark', 'paint_main', 'paint_accent', 'paint_accent', 'paint_accent', 'paint_main', 'metal', 'metal'], cap0='metal_black')
    b.box(x, y0 + L * .42, z + r * .82, r * 1.2, L * .4, .12, 'paint_main_dark', bevel=.04, chamfer=.08)
    b.socket(x, y0 + L * .42, z + r * .82 + .12, .3)
    b.vents(x, y0 + L * .14, z + r * .9, r * .9, L * .12, 3)
    b.engine(x, y0 + .02, z, r * .42, .3)

def mili(b, sh):
    top = .85
    hull(b, [(0, 3.25), (.45, 3.1), (1.0, 2.45), (1.62, 1.6), (1.8, .8), (1.8, -2.3), (1.55, -2.85), (.8, -3.02), (0, -3.02)], 0, top)
    nose = mirror_x([(0, 3.27), (.47, 3.12), (1.0, 2.47), (1.2, 2.2), (0, 2.2)])
    b.stack(nose, [(top - .1, top + .04, 0, 0, 'paint_accent'), (top + .04, top + .2, 0, .32, 'paint_accent')])
    canopy(b, [(0, 2.05), (.4, 1.95), (.62, 1.55), (.62, .95), (.4, .75), (0, .72)], top - .02)

    def side():
        gun_pod(b, 2.85, -2.45, 2.15, .5, .56)
        # strut with pipes
        b.prism([(1.7, -1.3), (2.4, -1.6), (2.4, .7), (1.7, .5)], .25, .62, 'metal_dark', bevel=.05)
        b.pipe([(1.75, -.9, .72), (2.35, -.9, .72)], .07)
        b.pipe([(1.75, .1, .72), (2.35, .1, .72)], .07)
        # deck side panels
        b.vents(1.1, -1.15, top - .02, .5, 1.1, 5)
        b.lamp(1.55, -2.55, top - .03, 'lamp_y', .07)
        b.box(1.62, 1.4, .45, .12, .3, .1, 'lamp_r')
    b.sym(side)

    # metal crossbar over the deck, plates, hazard, engine
    b.cyl((-2.35, -.35, top + .12), (2.35, -.35, top + .12), .14, .14, 8, 'metal')
    for x in (-1.2, 1.2):
        b.box(x, -.35, top - .02, .3, .4, .16, 'metal_dark', bevel=.03)
    b.plates(-.65, -2.3, .65, -.65, top - .02, 2, 2, 'paint_main', h=.05)
    b.box(0, .15, top - .02, .9, .7, .08, 'metal_mid', bevel=.03, chamfer=.08)
    b.vents(0, .15, top + .06, .6, .45, 3)
    b.hazard(0, -2.6, top - .02, 1.2, .26, 6)
    b.box(0, -2.85, .1, 1.2, .55, .6, 'metal_dark', bevel=.06)
    b.engine(0, -3.1, .42, .45, .6)
    b.box(0, -.2, -.06, 1.4, 4.4, .08, 'metal_dark', bevel=.02)

# ---------------------------------------------------------------- Mid Speed: racer between two engine booms
def mids(b, sh):
    top = .8
    hull(b, [(0, 5.0), (.25, 4.6), (.62, 3.6), (1.32, 2.75), (1.32, 1.6), (1.32, -3.0), (1.1, -3.55), (.5, -3.72), (0, -3.72)], 0, top)
    tip = mirror_x([(0, 5.02), (.27, 4.62), (.5, 3.95), (0, 3.95)])
    b.stack(tip, [(top - .12, top + .03, 0, 0, 'paint_accent'), (top + .03, top + .12, 0, .12, 'paint_accent')])
    canopy(b, [(0, 3.45), (.32, 3.25), (.5, 2.7), (.52, 1.9), (.34, 1.55), (0, 1.5)], top - .02)

    def side():
        boom = [(2.95, 2.9), (3.25, 2.65), (3.62, 1.5), (3.68, -3.15), (3.48, -3.6), (2.52, -3.6), (2.32, -3.15), (2.38, 1.2)]
        b.stack(boom, [(0, .22, .06, 0, 'metal_dark'), (.22, .64, 0, 0, 'paint_main'), (.64, .76, 0, .1, 'paint_main')])
        b.stack([(2.95, 2.92), (3.27, 2.66), (3.48, 1.95), (2.62, 1.95), (2.5, 2.3)], [(.5, .82, 0, .1, 'paint_accent')])
        b.plates(2.62, -2.9, 3.42, 1.4, .75, 1, 4, 'paint_main', h=.05)
        b.socket(3.02, .75, .8, .27)
        b.socket(3.02, -1.25, .8, .27)
        for x in (2.74, 3.3):
            b.lathe((x, -2.9, .4), (x, -3.6, .4), [(0, .2), (.3, .31), (1, .31)], 10, 'metal_mid')
            b.engine(x, -3.6, .4, .29, .5)
        b.box(3.02, -3.3, .1, 1.1, .45, .6, 'metal_dark', bevel=.04)
        # intakes at the front of the boom
        b.box(2.42, 1.0, .25, .16, .9, .36, 'metal_black', bevel=.03)
        b.box(3.6, .6, .25, .14, .9, .36, 'metal_black', bevel=.03)
        # swept accent fin
        b.prism([(3.62, -.4), (4.45, -2.5), (4.5, -3.55), (3.66, -3.3)], .14, .34, 'paint_accent', bevel=.06)
        b.box(4.38, -3.2, .34, .1, .4, .06, 'lamp_r')
        # connectors and pipe
        b.box(1.85, .55, .22, 1.1, .5, .36, 'metal_dark', bevel=.05)
        b.box(1.85, -2.3, .22, 1.1, .6, .36, 'metal_dark', bevel=.05)
        b.pipe([(1.3, -.9, .5), (1.85, -.9, .62), (2.4, -.9, .5)], .07)
        # glow lamps along the spine
        for k in range(6):
            b.box(.42, -2.6 + k * .55, top - .02, .1, .22, .07, 'core_glow')
    b.sym(side)

    b.cyl((-3.0, 1.0, top + .12), (3.0, 1.0, top + .12), .12, .12, 8, 'metal')
    b.vents(0, -1.0, top - .02, .5, 3.2, 8)
    b.box(0, -3.3, top - .1, 1.6, .5, .12, 'metal', bevel=.04)
    b.hazard(0, -3.3, top + .02, 1.3, .25, 6)
    b.box(0, -.4, -.06, 1.6, 6.0, .08, 'metal_dark', bevel=.02)

# ---------------------------------------------------------------- Mid Transporter: container hauler
def container(b, cx, cy, z, sx, sy, sz, m):
    b.box(cx, cy, z, sx, sy, sz, m, bevel=.03)
    n = max(3, int(sx / .22))
    for i in range(1, n):
        x = cx - sx / 2 + sx * i / n
        b.box(x, cy, z + sz - .005, .035, sy * .92, .03, 'paint_accent_dark' if m != 'paint_accent_dark' else 'metal_dark')
    for dx in (-1, 1):
        for dy in (-1, 1):
            b.box(cx + dx * (sx / 2 - .05), cy + dy * (sy / 2 - .05), z, .12, .12, sz + .04, 'metal_dark')
    b.box(cx, cy - sy / 2 + .02, z + sz * .3, sx * .3, .04, sz * .4, 'metal_light')

def midt(b, sh):
    deck = .55
    # cargo deck (bare metal) with rails
    hull(b, [(0, 2.95), (1.9, 2.95), (2.02, 2.7), (2.02, -3.9), (1.75, -4.3), (0, -4.35)], 0, deck, mat='metal_mid', round_=.08)
    cols = ['paint_accent', 'paint_accent_light', 'paint_accent_dark']
    for r, y in enumerate((1.75, -.15, -2.05)):
        for c, x in enumerate((-.85, .85)):
            container(b, x, y, deck, 1.45, 1.75, .62, cols[(r + c * 2) % 3])
    # cab
    cab = [(0, 4.75), (.9, 4.72), (1.55, 4.35), (1.85, 3.7), (1.9, 2.85), (0, 2.85)]
    hull(b, cab, 0, 1.0)
    canopy(b, [(0, 4.55), (.8, 4.5), (1.25, 4.15), (1.35, 3.8), (0, 3.78)], .98, h=.12)
    b.vents(0, 3.25, .98, 1.6, .5, 8, axis='y')

    def side():
        b.box(2.08, -.4, .15, .2, 6.0, .55, 'metal_dark', bevel=.04)
        for k in range(5):
            b.lamp(2.2, 2.2 - k * 1.3, .55, 'lamp_y', .06)
        # front gun pod
        b.stack(chamfer_rect(2.78, 2.0, .9, 1.7, .25), [(.05, .2, .05, 0, 'metal_dark'), (.2, .7, 0, 0, 'paint_main'), (.7, .8, 0, .1, 'paint_main')])
        b.socket(2.78, 1.95, .8, .26)
        b.box(2.78, 2.78, .3, .5, .12, .2, 'lamp_b')
        # rear engine pod
        b.tank(2.78, -3.85, -.35, .5, .45, 'paint_main', bands=(.62,), band='paint_accent_light', ends='metal')
        b.box(2.78, -1.55, .9, .7, .8, .1, 'paint_main_dark', bevel=.03, chamfer=.08)
        b.socket(2.78, -1.55, 1.0, .26)
        b.hazard(2.78, -3.15, .92, .5, .5, 3)
        b.engine(2.78, -3.75, .5, .34, .45)
        for y in (-.9, 1.2):
            b.box(2.35, y, .25, .5, .4, .3, 'metal_dark', bevel=.04)
        b.cyl((1.9, 4.05, .5), (2.15, 4.05, .5), .1, .12, 6, 'metal_dark', cap1='metal_black')
    b.sym(side)
    b.vents(0, -3.95, deck, 2.6, .5, 12, axis='y')
    b.box(0, -.4, -.06, 2.4, 7.5, .08, 'metal_dark', bevel=.02)

# ---------------------------------------------------------------- Big Speed: long-nosed interceptor
def nacelle(b, x, y0, y1, z, r, engines, sockets):
    """Engine nacelle along Y with accent band; engines side by side at the back, gun sockets on top."""
    b.lathe((x, y0, z), (x, y1, z),
            [(0, r * .9), (.05, r), (.55, r), (.55, r * 1.05), (.62, r * 1.05), (.62, r), (.9, r), (.97, r * .7), (1, r * .35)],
            12, ['metal_dark', 'metal_dark', 'paint_accent', 'paint_accent', 'paint_accent', 'metal_dark', 'metal', 'metal'], cap0='metal_black')
    b.box(x, (y0 + y1) / 2 - .1, z + r * .7, r * 1.3, (y1 - y0) * .55, .14, 'paint_main_dark', bevel=.04, chamfer=.1)
    for sx, sy in sockets:
        b.socket(sx, sy, z + r * .7 + .14, .26)
    for ex in engines:
        b.engine(ex, y0 + .02, z, r * .44, .45)

def bigs(b, sh):
    top = .85
    hull(b, [(0, 7.3), (.2, 6.9), (.55, 5.3), (1.2, 4.4), (1.85, 3.75), (1.85, -4.5), (1.55, -4.95), (.6, -5.0), (0, -5.0)], 0, top)
    tip = mirror_x([(0, 7.32), (.22, 6.92), (.45, 5.9), (0, 5.9)])
    b.stack(tip, [(top - .14, top + .02, 0, 0, 'paint_accent'), (top + .02, top + .1, 0, .1, 'paint_accent')])
    canopy(b, [(0, 4.95), (.38, 4.7), (.62, 4.0), (.66, 3.3), (.45, 2.95), (0, 2.9)], top - .02)

    def side():
        wing = [(1.8, .6), (3.2, -1.7), (4.3, -.5), (4.95, .35), (5.3, -.3), (5.3, -4.9), (3.9, -5.3), (1.8, -4.3)]
        b.prism(wing, .12, .44, 'paint_main', bottom='metal_dark', bevel=.07)
        b.plates(2.3, -4.0, 4.6, -1.9, .43, 3, 2, 'paint_main', h=.04, skip=((1, 0), (1, 1)))
        # accent leading edge and prong
        b.prism([(5.05, -.25), (5.3, -.3), (5.35, -4.85), (5.08, -4.85)], .4, .5, 'paint_accent', bevel=.03)
        b.prism([(4.3, -.5), (4.95, .35), (5.3, -.3), (5.05, -.25), (4.6, -.6)], .4, .5, 'paint_accent', bevel=.03)
        b.box(5.2, -4.6, .5, .12, .3, .06, 'lamp_r')
        nacelle(b, 3.6, -5.45, -1.6, .55, .58, (3.36, 3.84), ((3.6, -2.4), (3.6, -3.55)))
        # inner engine and dorsal guns
        b.box(1.15, -4.6, .1, .8, .6, .6, 'metal_dark', bevel=.05)
        b.engine(1.15, -4.9, .42, .3, .45)
        b.box(1.48, -1.5, top - .03, .2, 4.2, .06, 'paint_accent', bevel=.02)
        for k in range(5):
            b.box(.95, -3.3 + k * .75, top - .02, .3, .4, .06, 'metal_mid', bevel=.02)
    b.sym(side)

    b.box(0, 2.05, top - .02, 1.9, .9, .1, 'metal_dark', bevel=.03, chamfer=.15)
    b.socket(.55, 2.05, top + .08, .26)
    b.socket(-.55, 2.05, top + .08, .26)
    b.vents(0, -2.4, top - .02, .6, 3.2, 9)
    b.hazard(0, -4.4, top - .02, 1.2, .25, 6)
    b.box(0, -.4, -.06, 1.8, 8.5, .08, 'metal_dark', bevel=.02)

# ---------------------------------------------------------------- Big Transporter: armoured bulk freighter
def hatch(b, cx, cy, z, sx, sy):
    b.box(cx, cy, z, sx, sy, .1, 'paint_accent', bevel=.04)
    n = 5
    for i in range(1, n):
        b.box(cx - sx / 2 + sx * i / n, cy, z + .1, .05, sy * .86, .03, 'paint_accent_dark')
    b.box(cx, cy, z + .1, sx * .3, sx * .3, .05, 'metal_dark', bevel=.01)
    b.box(cx, cy, z + .15, sx * .14, sx * .14, .04, 'paint_accent_light')

def bigt(b, sh):
    top = 1.0
    hull(b, [(0, 5.75), (1.4, 5.72), (2.2, 4.95), (2.48, 3.8), (2.48, -4.6), (2.12, -5.3), (0, -5.38)], 0, top)
    # dark recessed cargo bay with hatches and a spine
    b.box(0, -.7, top - .04, 3.3, 7.6, .06, 'metal_dark', chamfer=.2)
    for y in (1.85, -.65, -3.15):
        for x in (-.82, .82):
            hatch(b, x, y, top, 1.35, 2.15)
    b.cyl((0, -4.45, top + .12), (0, 3.05, top + .12), .14, .14, 8, 'metal')
    for y in (-4.45, 3.05):
        b.box(0, y, top, .4, .3, .2, 'metal_dark', bevel=.03)
    # cab
    hood = mirror_x([(0, 5.8), (1.35, 5.75), (1.75, 5.25), (1.8, 4.0), (1.5, 3.6), (0, 3.55)])
    b.stack(hood, [(top - .1, top + .15, 0, 0, 'paint_accent_light'), (top + .15, top + .25, 0, .12, 'paint_accent_light')])
    canopy(b, [(0, 5.55), (1.15, 5.5), (1.45, 5.1), (1.45, 4.55), (0, 4.5)], top + .22, h=.12)
    b.lamp(0, 3.85, top + .22, 'lamp_y', .1)

    def side():
        # armour blocks with guns
        for (y0, y1, guns) in ((-.85, 3.1, (2.25, .55)), (-4.95, -1.25, (-3.05,))):
            blk = chamfer_rect(3.2, (y0 + y1) / 2, 1.35, y1 - y0, .3)
            b.stack(blk, [(.05, .3, .06, 0, 'metal_dark'), (.3, 1.0, 0, 0, 'paint_main'), (1.0, 1.12, 0, .12, 'paint_main')])
            b.plates(2.7, y0 + .3, 3.7, y1 - .3, 1.11, 2, int((y1 - y0) / .9), 'paint_main', h=.04)
            for gy in guns:
                b.box(3.2, gy, 1.12, .78, .78, .08, 'metal_dark', bevel=.03, chamfer=.15)
                b.socket(3.2, gy, 1.2, .28)
            for k in range(int((y1 - y0) / .8)):
                b.lamp(3.92, y0 + .4 + k * .8, .7, 'lamp_y', .06)
            b.box(2.55, (y0 + y1) / 2, .3, .2, (y1 - y0) * .7, .5, 'metal_dark')
        # side grille
        for k in range(10):
            b.box(2.3, -4.2 + k * .75, top - .02, .35, .12, .06, 'metal_dark')
        # engines
        b.box(1.3, -5.2, .12, 2.0, .6, .72, 'metal_dark', bevel=.06)
        b.engine(.75, -5.5, .48, .42, .55)
        b.engine(1.85, -5.5, .48, .42, .55)
        b.box(4.0, 2.9, .5, .12, .3, .08, 'lamp_r')
    b.sym(side)
    b.hazard(0, -4.9, top - .02, 2.8, .3, 10)
    b.box(0, -.2, -.06, 3.0, 9.5, .08, 'metal_dark', bevel=.02)

# ---------------------------------------------------------------- Max: carrier battleship
def pod_block(b, cx, y0, y1, w, z1, chamfer=.35):
    blk = chamfer_rect(cx, (y0 + y1) / 2, w, y1 - y0, chamfer)
    b.stack(blk, [(.05, .3, .06, 0, 'metal_dark'), (.3, z1 - .12, 0, 0, 'paint_main'), (z1 - .12, z1, 0, .12, 'paint_main')])

def max_(b, sh):
    top = 1.05
    hull(b, [(0, 6.15), (1.0, 6.12), (1.6, 5.62), (2.0, 4.8), (2.75, 4.35), (3.05, 3.8), (3.05, -4.6), (2.6, -5.5), (0, -5.62)], 0, top)
    # nose: accent cap with a black slit and a glowing line
    nose = mirror_x([(0, 6.18), (1.02, 6.15), (1.62, 5.65), (1.7, 5.0), (0, 5.0)])
    b.stack(nose, [(top - .1, top + .14, 0, 0, 'paint_accent'), (top + .14, top + .24, 0, .12, 'paint_accent')])
    b.box(0, 5.62, top + .2, 1.9, .3, .06, 'metal_black')
    b.box(0, 5.62, top + .24, 1.6, .1, .04, 'core_glow')
    canopy(b, [(0, 4.9), (.9, 4.85), (1.2, 4.5), (1.2, 4.05), (.9, 3.85), (0, 3.82)], top - .02)
    # deck plates, central guns
    b.plates(-1.9, -1.6, 1.9, 4.6, top - .02, 4, 6, 'paint_main', h=.05, skip=((1, 2), (2, 2), (1, 3), (2, 3)))
    b.box(0, .9, top - .02, 2.2, 1.6, .14, 'metal_dark', bevel=.04, chamfer=.25)
    b.socket(-.62, .9, top + .12, .32)
    b.socket(.62, .9, top + .12, .32)
    # rear bridge tower
    br = mirror_x([(0, -1.9), (1.5, -1.95), (1.8, -2.4), (1.8, -4.6), (1.4, -4.9), (0, -4.9)])
    b.stack(br, [(top - .05, top + .4, 0, 0, 'paint_accent'), (top + .4, top + .52, 0, .12, 'paint_accent')])
    b.box(0, -2.0, top + .18, 2.4, .08, .14, 'glass')
    b.box(0, -3.4, top + .5, 1.8, 1.9, .08, 'paint_main', bevel=.03)
    b.vents(0, -3.4, top + .58, 1.3, 1.4, 6)
    for x in (-1.2, -.4, .4, 1.2):
        b.lamp(x, -4.55, top + .5, 'lamp_y', .07)
    b.cyl((1.4, -4.4, top + .52), (1.4, -4.4, top + 1.2), .04, .03, 5, 'metal')
    b.lathe((1.4, -4.4, top + 1.2), (1.4, -4.4, top + 1.3), [(0, .06), (.5, .07), (1, 0)], 6, 'lamp_r')

    def side():
        # glowing spine lamps
        for k in range(5):
            b.box(1.45, 2.1 + k * .45, top - .02, .12, .25, .07, 'core_glow')
        # front gun pod (2x2 guns), rear hangar pod
        pod_block(b, 4.7, .3, 3.9, 2.1, 1.05)
        b.box(4.7, 2.1, 1.05, 1.8, 3.1, .08, 'paint_main_dark', bevel=.03, chamfer=.2)
        for gx in (4.22, 5.18):
            for gy in (2.95, 1.35):
                b.socket(gx, gy, 1.13, .3)
        pod_block(b, 4.7, -5.0, -.9, 2.1, 1.05)
        b.box(4.6, -2.95, 1.03, 1.45, 3.4, .04, 'metal_black')
        b.box(4.6, -2.95, 1.07, .06, 3.2, .03, 'metal_dark')
        for k in range(7):
            b.box(4.02, -4.4 + k * .48, 1.07, .08, .14, .04, 'lamp_y')
            b.box(5.18, -4.4 + k * .48, 1.07, .08, .14, .04, 'lamp_y')
        # red fins on the outer corners
        b.prism([(5.5, 2.9), (6.3, 4.9), (6.0, 5.1), (5.15, 3.85)], .35, .62, 'paint_accent', bevel=.06)
        b.prism([(5.5, -4.0), (6.3, -6.0), (6.0, -6.2), (5.15, -4.95)], .35, .62, 'paint_accent', bevel=.06)
        # struts and pipes
        for y in (2.05, -2.95):
            b.box(3.3, y, .3, .65, .9, .5, 'metal_dark', bevel=.05)
            b.pipe([(3.0, y + .55, .7), (3.65, y + .55, .7)], .08)
        b.engine(5.25, -5.0, .5, .3, .4)
        # main engines
        b.box(1.4, -5.45, .12, 2.3, .55, .8, 'metal_dark', bevel=.06)
        b.engine(.8, -5.72, .52, .45, .6)
        b.engine(2.0, -5.72, .52, .45, .6)
        b.vents(2.6, 1.5, top - .02, .5, 2.5, 6)
    b.sym(side)
    b.hazard(0, -5.25, top - .02, 3.0, .3, 10)
    b.box(0, -.2, -.06, 4.0, 10.0, .08, 'metal_dark', bevel=.02)

# ---------------------------------------------------------------- Max Speed: needle ship with split blades
def maxs(b, sh):
    top = .95
    hull(b, [(0, 8.4), (.3, 7.8), (.8, 5.8), (1.6, 4.4), (2.3, 3.3), (2.42, 2.0), (2.42, -3.6), (2.0, -4.35), (0, -4.45)], 0, top)
    tip = mirror_x([(0, 8.42), (.32, 7.82), (.62, 6.7), (0, 6.7)])
    b.stack(tip, [(top - .14, top + .02, 0, 0, 'paint_accent'), (top + .02, top + .1, 0, .1, 'paint_accent')])
    canopy(b, [(0, 6.25), (.4, 6.0), (.68, 5.2), (.7, 4.45), (.45, 4.15), (0, 4.1)], top - .02)
    # glowing core spine with dark rings
    b.lathe((0, -3.9, top + .05), (0, .6, top + .05), [(0, .1), (.02, .24), (.98, .24), (1, .1)], 10, 'core_glow')
    for k in range(9):
        y = -3.7 + k * .5
        b.lathe((0, y - .06, top + .05), (0, y + .06, top + .05), [(0, .28), (1, .28)], 10, 'metal_black')
    b.box(0, -1.65, top - .04, .75, 4.8, .08, 'metal_dark', chamfer=.15)

    def side():
        blade = [(3.55, 4.7), (3.8, 4.7), (4.35, 1.5), (4.8, -.5), (4.8, -4.4), (4.5, -4.95), (3.3, -4.95), (3.05, -4.4), (3.05, -.8)]
        b.prism(blade, .1, .62, 'paint_main', bottom='metal_dark', bevel=.1)
        b.prism([(3.8, 4.7), (4.35, 1.5), (4.8, -.5), (4.8, -4.4), (4.6, -4.4), (4.6, -.6), (4.15, 1.4), (3.66, 4.5)], .62, .7, 'paint_accent', bevel=.03)
        b.plates(3.3, -4.2, 4.4, -.3, .61, 2, 4, 'paint_main', h=.04)
        b.box(3.85, -.75, .66, .8, 2.9, .08, 'metal_dark', bevel=.03, chamfer=.15)
        b.socket(3.85, .2, .74, .28)
        b.socket(3.85, -1.7, .74, .28)
        b.vents(3.85, -3.2, .66, .7, 1.0, 5)
        for x in (3.5, 4.3):
            b.engine(x, -4.95, .36, .3, .5)
        b.box(4.72, -4.5, .7, .1, .3, .06, 'lamp_r')
        # connectors and pipes
        for y in (-.9, -3.3):
            b.box(2.75, y, .2, .75, .7, .4, 'metal_dark', bevel=.05)
        b.pipe([(2.4, -2.0, .55), (2.75, -2.0, .7), (3.1, -2.0, .55)], .07)
        b.pipe([(2.4, -2.4, .55), (2.75, -2.4, .7), (3.1, -2.4, .55)], .07)
        # inner gun deck
        b.box(1.3, 1.8, top - .02, 1.0, 2.4, .1, 'metal_dark', bevel=.03, chamfer=.2)
        b.socket(1.3, 2.55, top + .08, .27)
        b.socket(1.3, 1.05, top + .08, .27)
        b.box(1.65, -1.8, top - .03, .35, 3.2, .07, 'paint_accent', bevel=.02)
        # main engines
        b.box(1.3, -4.25, .12, 1.8, .5, .62, 'metal_dark', bevel=.05)
        b.engine(.85, -4.5, .42, .33, .5)
        b.engine(1.75, -4.5, .42, .33, .5)
    b.sym(side)
    b.box(0, .8, -.06, 2.4, 9.5, .08, 'metal_dark', bevel=.02)

# ---------------------------------------------------------------- Max Fighter: four-armed war machine
def maxf(b, sh):
    top = 1.0
    hull(b, [(0, 4.55), (.45, 4.95), (.95, 5.75), (1.35, 4.7), (2.42, 3.8), (2.42, 2.4), (2.42, -3.4), (2.1, -4.3), (1.3, -4.82), (0, -4.82)], 0, top)
    canopy(b, [(0, 4.15), (.5, 4.0), (.85, 3.5), (.85, 2.85), (.55, 2.6), (0, 2.55)], top - .02)
    # glowing core in a dark ring
    b.lathe((0, -.5, top - .05), (0, -.5, top + .22), [(0, 1.05), (.7, 1.05), (1, .9)], 12, 'metal_dark', cap1='metal_black')
    b.lathe((0, -.5, top + .2), (0, -.5, top + .55), [(0, .72), (.5, .6), (1, .1)], 12, 'core_glow')
    b.vents(0, -3.0, top - .02, 1.4, 1.6, 7)
    b.box(0, 1.55, top - .02, 1.6, .9, .08, 'metal_mid', bevel=.03, chamfer=.15)

    def side():
        # forked nose prongs in accent
        b.prism([(.5, 4.98), (.95, 5.78), (1.35, 4.72), (1.15, 4.5)], top - .1, top + .12, 'paint_accent', bevel=.05)
        for (y0, y1) in ((.55, 4.45), (-4.65, -.75)):
            pod_block(b, 5.0, y0, y1, 2.6, 1.0, chamfer=.45)
            b.box(5.0, (y0 + y1) / 2, 1.0, 2.2, y1 - y0 - .45, .08, 'paint_main_dark', bevel=.03, chamfer=.25)
        for gx in (4.38, 5.62):
            for gy in (3.5, 1.55, -1.75, -3.7):
                b.box(gx, gy, 1.07, .74, .74, .06, 'metal_dark', bevel=.02, chamfer=.12)
                b.socket(gx, gy, 1.13, .28)
        # horns and tail spikes
        b.prism([(5.8, 4.2), (6.25, 4.25), (6.15, 6.0), (5.95, 6.05)], .3, .7, 'paint_accent', bevel=.06)
        b.prism([(3.85, 4.25), (4.25, 4.25), (4.15, 5.35), (3.95, 5.35)], .3, .66, 'paint_accent', bevel=.06)
        b.prism([(5.8, -4.4), (6.25, -4.45), (6.15, -6.2), (5.95, -6.25)], .3, .7, 'paint_accent', bevel=.06)
        b.box(6.3, 2.5, .5, .1, 2.6, .25, 'paint_accent', bevel=.03)
        b.box(6.3, -2.7, .5, .1, 2.6, .25, 'paint_accent', bevel=.03)
        # connectors with pipes
        for y in (2.5, -2.7):
            b.prism([(2.35, y - .7), (3.75, y - .9), (3.75, y + .9), (2.35, y + .7)], .3, .72, 'metal_dark', bevel=.05)
            b.pipe([(2.3, y + .35, .85), (3.0, y + .35, 1.0), (3.8, y + .35, .85)], .08)
            b.pipe([(2.3, y - .35, .85), (3.0, y - .35, 1.0), (3.8, y - .35, .85)], .08)
        b.lamp(5.0, 4.25, 1.0, 'lamp_r', .08)
        # engines
        b.box(1.05, -4.6, .12, 1.7, .55, .7, 'metal_dark', bevel=.05)
        b.engine(.6, -4.88, .46, .36, .5)
        b.engine(1.5, -4.88, .46, .36, .5)
        b.box(1.9, .8, top - .03, .2, 3.4, .06, 'paint_accent', bevel=.02)
        b.plates(1.05, -4.0, 2.2, -1.7, top - .02, 2, 3, 'paint_main', h=.05)
        b.plates(1.25, 2.2, 1.75, 3.4, top - .02, 1, 2, 'paint_main', h=.05)
        b.lamp(2.2, -4.25, top - .03, 'lamp_y', .07)
    b.sym(side)
    b.box(0, -.2, -.06, 3.0, 9.0, .08, 'metal_dark', bevel=.02)

# ---------------------------------------------------------------- Max Transporter: deep-space cargo train
def maxt(b, sh):
    deck = .6
    hull(b, [(0, 4.7), (2.75, 4.7), (2.88, 4.4), (2.88, -5.2), (2.55, -5.7), (0, -5.7)], 0, deck, mat='metal_mid', round_=.08)
    cols = ['paint_accent', 'paint_main', 'paint_accent_light', 'paint_accent_dark']
    for r, y in enumerate((3.35, 1.2, -.95, -3.1)):
        for c, (x, w) in enumerate(((.95, 1.35), (2.05, .8))):
            for sgn in (1, -1):
                container(b, sgn * x, y, deck, w, 1.95, .75 if c == 0 else .6, cols[(r + c + (sgn > 0) * 2) % 4])
    # dark spine with a line of yellow lights
    b.box(0, -.4, deck, .42, 8.5, .35, 'metal_dark', bevel=.05)
    for k in range(16):
        b.box(0, -4.3 + k * .52, deck + .35, .1, .14, .05, 'lamp_y')
    # cab
    hull(b, [(0, 6.9), (1.2, 6.85), (2.0, 6.3), (2.45, 5.3), (2.5, 4.55), (0, 4.55)], 0, 1.15)
    hood = mirror_x([(0, 6.92), (1.0, 6.87), (1.55, 6.45), (1.75, 5.7), (1.6, 5.3), (0, 5.25)])
    b.stack(hood, [(1.05, 1.25, 0, 0, 'paint_accent_light'), (1.25, 1.33, 0, .1, 'paint_accent_light')])
    canopy(b, [(0, 6.7), (.9, 6.65), (1.3, 6.3), (1.4, 5.85), (0, 5.8)], 1.3, h=.1)
    b.plates(-2.1, 4.65, 2.1, 5.2, 1.13, 4, 1, 'paint_main', h=.04)
    # engine block at the back
    hull(b, [(0, -4.65), (2.55, -4.65), (2.55, -5.6), (2.2, -6.0), (0, -6.0)], 0, 1.0)
    b.plates(-2.2, -5.8, 2.2, -4.8, .98, 4, 1, 'paint_main', h=.04)
    b.hazard(0, -4.6, 1.0, 4.4, .2, 14)

    def side():
        for x in (.9, 1.95):
            b.engine(x, -6.0, .5, .42, .6)
        # front gun pod, rear tank pod
        pod_block(b, 3.75, .1, 4.5, 1.4, .95, chamfer=.3)
        b.plates(3.35, .4, 4.15, 4.2, .94, 1, 3, 'paint_main', h=.04)
        b.socket(3.75, 3.4, .99, .28)
        b.socket(3.75, 1.3, .99, .28)
        b.tank(3.75, -6.15, -.5, .5, .52, 'paint_main', bands=(.55, .6), band='paint_accent_light', ends='metal')
        b.box(3.75, -2.6, 1.0, .75, 3.2, .08, 'paint_main_dark', bevel=.03, chamfer=.12)
        b.socket(3.75, -1.6, 1.08, .28)
        b.socket(3.75, -3.6, 1.08, .28)
        b.hazard(3.75, -5.3, .98, .55, .4, 3)
        b.engine(3.75, -6.05, .5, .34, .45)
        for y in (3.3, 1.2, -.95, -3.1):
            b.box(3.15, y, .2, .5, .5, .45, 'metal_dark', bevel=.04)
        b.lamp(4.42, 4.2, .5, 'lamp_r', .07)
    b.sym(side)
    b.box(0, .4, -.06, 4.0, 12.0, .08, 'metal_dark', bevel=.02)

DESIGNS = {'nano': nano, 'micro': micro, 'mili': mili, 'mids': mids, 'midt': midt, 'bigs': bigs, 'bigt': bigt, 'max': max_, 'maxs': maxs, 'maxf': maxf, 'maxt': maxt}

# ---------------------------------------------------------------- inside views
# The hull outline the tub follows (must hold the grid and the engine row) and the wall height.
INSIDE = {
    'nano': ([(0, 2.55), (.3, 2.48), (.55, 2.25), (.72, 1.85), (.8, 1.3), (.82, -1.9), (.74, -2.45), (.5, -2.7), (0, -2.75)], .72),
    'micro': ([(0, 2.5), (.7, 2.45), (1.08, 2.2), (1.3, 1.75), (1.32, -2.2), (1.15, -2.65), (.6, -2.82), (0, -2.85)], .78),
    'mili': ([(0, 3.25), (.45, 3.1), (1.0, 2.45), (1.62, 1.6), (1.8, .8), (1.8, -2.3), (1.55, -2.85), (.8, -3.02), (0, -3.02)], .85),
    'mids': ([(0, 5.0), (.25, 4.6), (.62, 3.6), (1.32, 2.75), (1.32, 1.6), (1.32, -3.0), (1.1, -3.55), (.5, -3.72), (0, -3.72)], .8),
    'midt': ([(0, 4.75), (.9, 4.72), (1.55, 4.35), (1.85, 3.7), (2.02, 2.7), (2.02, -3.9), (1.75, -4.3), (0, -4.35)], .85),
    'bigs': ([(0, 7.3), (.2, 6.9), (.55, 5.3), (1.2, 4.4), (1.85, 3.75), (1.85, -4.5), (1.55, -4.95), (.6, -5.0), (0, -5.0)], .85),
    'bigt': ([(0, 5.75), (1.4, 5.72), (2.2, 4.95), (2.48, 3.8), (2.48, -4.6), (2.12, -5.3), (0, -5.38)], 1.0),
    'max': ([(0, 6.15), (1.0, 6.12), (1.6, 5.62), (2.0, 4.8), (2.75, 4.35), (3.05, 3.8), (3.05, -4.6), (2.6, -5.5), (0, -5.62)], 1.05),
    'maxs': ([(0, 8.4), (.3, 7.8), (.8, 5.8), (1.6, 4.4), (2.3, 3.3), (2.42, 2.0), (2.42, -3.6), (2.0, -4.35), (0, -4.45)], .95),
    'maxf': ([(0, 4.55), (.45, 4.95), (.95, 5.75), (1.35, 4.7), (2.42, 3.8), (2.42, 2.4), (2.42, -3.4), (2.1, -4.3), (1.3, -4.82), (0, -4.82)], 1.0),
    'maxt': ([(0, 6.9), (1.2, 6.85), (2.0, 6.3), (2.45, 5.3), (2.88, 4.6), (2.88, -5.6), (2.45, -6.0), (0, -6.05)], 1.0),
}
TILE_Z = .36   # top of the grid tiles; the game puts modules there

def tub(b, sh, right, top, floor):
    from kit import offset_poly, half_width
    w, h, fl = sh['w'], sh['h'], sh['floors']
    pts = mirror_x(right)
    inner = offset_poly(pts, .22)
    b.stack(pts, [(0, .14, .08, 0, 'metal_dark')])
    b.prism(inner, .14, .2, 'deck')
    b.ring(pts, inner, .14, top, 'paint_main', top='paint_accent')
    z0 = TILE_Z - .06
    # grid
    b.box(0, 0, .2, w + .16, h + .16, z0 - .2, 'metal_black')
    for c in range(w):
        for r in range(h):
            b.box(c - (w - 1) / 2, (h - 1) / 2 - r, z0, .9, .9, .06, 'tile', bevel=.025, bev='tile_edge')
    # engine slots with chevrons
    n = sh['engines'] // fl + (1 if floor < sh['engines'] % fl else 0)
    sp = w / max(n, 1); ey = -h / 2 - .5
    for i in range(n):
        x = -w / 2 + sp * (i + .5); sz = min(.9, sp * .9); a = sz * .28
        b.box(x, ey, .2, sz + .08, .98, z0 - .2, 'metal_black')
        b.box(x, ey, z0, sz, .9, .06, 'tile_engine', bevel=.02, bev='metal_dark')
        for yc in (ey + .12, ey - .14):
            b.prism([(x - a, yc + .1), (x, yc - .1), (x + a, yc + .1), (x + a, yc + .2), (x, yc), (x - a, yc + .2)], TILE_Z, TILE_Z + .03, 'engine_glow')
        b.anchor('eslot', (x, ey, TILE_Z))
    gx, gy = w / 2 + .08, h / 2 + .08
    # wall consoles in the gap beside the grid
    def side():
        y = -h / 2 + .35
        k = 0
        while y < h / 2 - .2:
            free = half_width(inner, y) - gx - .03
            if free > .14:
                d = min(free, .5)
                x = gx + .03 + d / 2
                b.box(x, y, .2, d, .55, .28, 'metal_dark', bevel=.03)
                b.box(x, y, .48, d * .7, .4, .04, ['lamp_r', 'screen', 'lamp_b', 'metal_mid'][k % 4])
                k += 1
            y += .75
        # lamps and vents on the rim of the wall
        y = -h / 2 - .6
        k = 0
        while y < h / 2 + .2:
            xr = (half_width(pts, y) + half_width(inner, y)) / 2
            if k % 3 == 2:
                b.box(xr, y, top - .01, .12, .36, .04, 'metal_dark')
                for q in (-.1, 0, .1):
                    b.box(xr, y + q, top + .03, .08, .04, .02, 'metal')
            else:
                b.box(xr, y, top - .01, .12, .16, .04, 'metal_dark')
                b.box(xr, y, top + .03, .07, .1, .03, 'lamp_r' if k % 3 else 'lamp_b')
            k += 1
            y += .5
        # pipe along the wall
        yb, yt = -h / 2 - 1.0, h / 2
        xp = min(half_width(inner, yb + .05), half_width(inner, yt - .05)) - .08
        if xp > gx + .02:
            b.pipe([(xp, yb + .2, .3), (xp, yt - .1, .3)], .05)
    b.sym(side)
    # front of the floor: cockpit on top, stairs below
    ytop = max(p[1] for p in inner)
    room = ytop - gy - .1
    if room > .35:
        cy = gy + min(room, 1.2) / 2 + .05
        if floor == fl - 1:
            b.box(0, cy + .15, .2, min(1.4, half_width(inner, cy) * 1.6), .3, .3, 'metal_dark', bevel=.04)
            b.box(0, cy + .2, .5, min(1.0, half_width(inner, cy) * 1.2), .12, .04, 'screen')
            b.box(0, cy - .2, .2, .36, .34, .18, 'paint_accent', bevel=.04)
            b.box(0, cy - .34, .38, .36, .1, .2, 'paint_accent', bevel=.03)
        else:
            for k in range(3):
                b.box(0, cy - .25 + k * .16, .2, .6, .16, .05 + k * .07, 'metal', bevel=.015)
            b.hazard(0, cy + .3, .2, .6, .2, 3)
    # behind the engine row: tanks if there is room
    ybot = min(p[1] for p in inner)
    if ey - .5 - ybot > .35:
        yy = (ey - .5 + ybot) / 2
        for x in (-.4, .4):
            b.lathe((x, yy, .2), (x, yy, .55), [(0, .17), (.8, .17), (1, .08)], 8, 'metal')

def build(name):
    if name.startswith('interior_'):
        _, sid, floor = name.split('_')
        b = B()
        right, top = INSIDE[sid]
        tub(b, SHIPS[sid], right, top, int(floor))
        from kit import offset_poly
        b.interior = True
        b.mask = (offset_poly(mirror_x(right), .05), .13)
        DESIGNS[sid](b, SHIPS[sid])
        return b.build(name)
    sid = name.replace('ship_', '')
    b = B()
    DESIGNS[sid](b, SHIPS[sid])
    return b.build('ship_' + sid)
