# Everything that is not a ship: modules, turrets, bolts, station, rocks, the Hush, wreck, planets.
import math, random
from mathutils import Vector
from kit import B, mirror_x, chamfer_rect, offset_poly

# ---------------------------------------------------------------- modules: fit one 1x1 cell, base at z=0
def mod_base(b, accent):
    b.box(0, 0, 0, .88, .88, .07, 'metal_mid', bevel=.02, chamfer=.08)
    b.box(0, 0, .07, .8, .8, .03, 'metal_dark', chamfer=.06)
    for x in (-.34, .34):
        for y in (-.34, .34):
            b.lathe((x, y, .07), (x, y, .12), [(0, .04), (1, .03)], 6, 'metal_light')
    b.box(0, -.37, .07, .42, .08, .04, 'metal_black')
    for i in range(4):   # level lamps
        b.box(-.15 + i * .1, -.37, .11, .06, .05, .03, 'lamp')
    b.box(-.37, .05, .07, .05, .5, .05, accent)
    b.box(.37, .05, .07, .05, .5, .05, accent)

def module(kind):
    b = B()
    if kind == 'shield':
        mod_base(b, 'mod_defense')
        b.lathe((0, .03, .1), (0, .03, .32), [(0, .34), (.3, .34), (.35, .3), (.7, .3), (.75, .27), (1, .25)], 6, ['mod_defense', 'metal_dark', 'mod_defense', 'metal_dark', 'mod_defense'], phase=math.pi / 6)
        b.lathe((0, .03, .32), (0, .03, .52), [(0, .22), (.35, .2), (.7, .14), (1, .02)], 8, 'shield_glow')
        for a in range(3):
            ang = a * 2 * math.pi / 3 + .5
            x, y = math.cos(ang) * .28, .03 + math.sin(ang) * .28
            b.cyl((x, y, .3), (x * .7, y * .7 + .01, .48), .025, .02, 4, 'metal_light')
    elif kind == 'generator':
        mod_base(b, 'mod_power')
        b.box(0, .03, .1, .7, .56, .14, 'mod_power', bevel=.03, chamfer=.06)
        for x in (-.24, .24):
            b.vents(x, .03, .24, .16, .44, 4)
        b.lathe((0, .03, .24), (0, .03, .6), [(0, .15), (1, .15)], 8, 'mod_power_glow')
        for z in (.3, .42, .54):
            b.lathe((0, .03, z), (0, .03, z + .04), [(0, .2), (1, .2)], 8, 'metal_dark')
        for a in range(4):
            ang = a * math.pi / 2 + math.pi / 4
            b.cyl((math.cos(ang) * .2, .03 + math.sin(ang) * .2, .24), (math.cos(ang) * .2, .03 + math.sin(ang) * .2, .62), .025, .025, 4, 'metal')
        b.lathe((0, .03, .6), (0, .03, .66), [(0, .22), (1, .16)], 8, 'metal_dark')
    elif kind == 'cargo':
        mod_base(b, 'mod_cargo')
        b.box(0, .03, .1, .7, .7, .38, 'mod_cargo', bevel=.04)
        for x in (-.21, 0, .21):
            b.box(x, .03, .48, .04, .62, .02, 'metal_dark')
        for x in (-.3, .3):
            b.box(x, .03, .09, .07, .74, .43, 'metal_dark')
        b.box(0, -.33, .22, .16, .04, .12, 'metal_light')
    elif kind == 'repair':
        mod_base(b, 'mod_boost')
        b.lathe((0, 0, .1), (0, 0, .2), [(0, .27), (1, .24)], 8, 'mod_boost', cap1='metal_dark')
        b.cyl((0, 0, .2), (0, 0, .32), .09, .08, 6, 'metal')
        b.box(.0, .0, .3, .14, .14, .1, 'mod_boost', bevel=.02)
        b.cyl((0, 0, .36), (.18, .14, .56), .045, .04, 5, 'metal_light')
        b.box(.18, .14, .52, .1, .1, .08, 'mod_boost', bevel=.015)
        b.cyl((.18, .14, .56), (.06, .34, .46), .04, .035, 5, 'metal_light')
        b.cyl((.06, .34, .46), (.06, .4, .38), .035, .0, 5, 'mod_boost_glow')
        b.box(-.25, -.2, .1, .22, .22, .16, 'metal_dark', bevel=.03)
        b.box(-.25, -.2, .26, .14, .14, .03, 'mod_boost_glow')
    elif kind == 'pickup':
        mod_base(b, 'mod_boost')
        b.lathe((0, .03, .1), (0, .03, .2), [(0, .22), (1, .2)], 8, 'metal_dark')
        b.lathe((0, .03, .2), (0, .03, .42), [(0, .1), (.3, .2), (.7, .33), (1, .37)], 10, 'mod_boost', cap1='metal_light')
        b.lathe((0, .03, .38), (0, .03, .43), [(0, .3), (1, .3)], 10, 'metal_black')
        b.cyl((0, .03, .38), (0, .03, .62), .04, .03, 6, 'metal_light')
        b.lathe((0, .03, .62), (0, .03, .7), [(0, .06), (.5, .07), (1, 0)], 6, 'mod_boost_glow')
        for z in (.48, .55):
            b.lathe((0, .03, z), (0, .03, z + .02), [(0, .07), (1, .07)], 6, 'mod_boost_glow')
    elif kind == 'thruster':
        mod_base(b, 'mod_engine')
        b.box(0, .15, .1, .56, .44, .28, 'mod_engine', bevel=.03, chamfer=.05)
        b.vents(0, .15, .38, .4, .3, 3)
        b.lathe((0, -.05, .26), (0, -.36, .26), [(0, .2), (.3, .18), (1, .25)], 8, ['metal_dark', 'metal'], cap1='engine_glow')
        b.lathe((0, -.35, .26), (0, -.38, .26), [(0, .27), (1, .27)], 8, 'metal_light')
    return b.build('module_' + kind)

def turret(kind):
    b = B()
    heavy = kind == 'heavy'
    s = 1.2 if heavy else 1.0
    b.lathe((0, 0, 0), (0, 0, .08 * s), [(0, .26 * s), (1, .24 * s)], 10, 'metal_dark')
    b.lathe((0, 0, .08 * s), (0, 0, .12 * s), [(0, .2 * s), (1, .2 * s)], 10, 'metal_black')
    head = [(-.17, -.2), (.17, -.2), (.22, -.05), (.2, .12), (.12, .2), (-.12, .2), (-.2, .12), (-.22, -.05)]
    head = [(x * s, y * s) for x, y in head]
    b.prism(head, .12 * s, .3 * s, 'metal', bevel=.05 * s, bev='metal_light')
    b.box(0, -.08 * s, .3 * s, .26 * s, .16 * s, .04 * s, 'mod_laser', bevel=.015)
    b.box(.1 * s, -.16 * s, .3 * s, .06 * s, .06 * s, .05 * s, 'metal_dark')
    muz = []
    if heavy:
        b.lathe((0, .12, .22 * s), (0, .85, .22 * s), [(0, .1), (.15, .1), (.15, .085), (.85, .075), (.88, .09), (1, .09)], 8, ['metal_dark', 'metal_mid', 'metal_mid', 'metal_dark', 'metal_dark'], cap1='laser_glow')
        b.box(0, .3, .22 * s + .07, .1, .26, .05, 'mod_laser')
        muz.append((0, .87, .22 * s))
    else:
        for x in (-.075, .075):
            b.lathe((x, .12, .21), (x, .55, .21), [(0, .045), (.7, .04), (.75, .05), (1, .05)], 6, ['metal_mid', 'metal_dark', 'metal_dark'], cap1='laser_glow')
            muz.append((x, .56, .21))
    for p in muz:
        b.anchor('muzzle', p)
    return b.build('turret_' + kind)

def bolt(kind):
    b = B()
    L, r = (1.4, .13) if kind == 'heavy' else (.85, .075)
    b.lathe((0, -L / 2, 0), (0, L / 2, 0), [(0, 0), (.2, r * .7), (.7, r), (.85, r * .8), (1, 0)], 6, 'laser_glow')
    return b.build('bolt_' + kind)

# ---------------------------------------------------------------- Earth Station (human: round and white)
def truss(b, p0, p1, w, m='station_grey'):
    """Two rails with cross braces between p0 and p1 (in the XY plane at z)."""
    p0, p1 = Vector(p0), Vector(p1)
    d = (p1 - p0); L = d.length; d.normalize()
    n = Vector((-d.y, d.x, 0)) * (w / 2)
    for s in (1, -1):
        b.cyl(p0 + n * s, p1 + n * s, .16, .16, 6, m)
    k = max(2, int(L / 1.4))
    for i in range(k + 1):
        q = p0 + d * (L * i / k)
        b.cyl(q - n, q + n, .1, .1, 5, 'station_dark')
        if i < k:
            q2 = p0 + d * (L * (i + 1) / k)
            b.cyl(q - n * (1 if i % 2 else -1), q2 + n * (1 if i % 2 else -1), .08, .08, 4, 'station_dark')

def crane(b, x, y, z, h, jib, rz=0.0):
    """Lattice tower with a jib, counterweight, cab and a hanging hook."""
    with b.at((x, y, z), rz=rz):
        s = .32
        corners = [(-s, -s), (s, -s), (s, s), (-s, s)]
        for cx, cy in corners:
            b.cyl((cx, cy, 0), (cx, cy, h), .06, .06, 4, 'trim_orange')
        k = int(h / .7)
        for i in range(k):
            z0, z1 = h * i / k, h * (i + 1) / k
            for j in range(4):
                a, c = corners[j], corners[(j + 1) % 4]
                b.cyl((a[0], a[1], z0), (c[0], c[1], z1), .03, .03, 4, 'paint_accent_dark')
        b.box(0, 0, h, .9, .9, .3, 'station_dark', bevel=.04)
        b.box(.45, 0, h + .3, .5, .5, .4, 'trim_orange', bevel=.05)
        b.box(.68, 0, h + .38, .04, .34, .2, 'glass')
        # jib and counter-jib
        for sy in (-.15, .15):
            b.cyl((-1.4, sy, h + .35), (jib, sy, h + .35), .05, .05, 4, 'trim_orange')
        b.cyl((-1.4, 0, h + .7), (jib, 0, h + .55), .04, .04, 4, 'trim_orange')
        for i in range(int((jib + 1.4) / .6)):
            xx = -1.4 + i * .6
            b.cyl((xx, -.15, h + .35), (xx + .3, 0, h + .65), .025, .025, 4, 'paint_accent_dark')
            b.cyl((xx, .15, h + .35), (xx + .3, 0, h + .65), .025, .025, 4, 'paint_accent_dark')
        b.box(-1.2, 0, h + .05, .6, .6, .32, 'station_dark', bevel=.04)
        b.cyl((jib * .75, 0, h + .33), (jib * .75, 0, h * .45), .015, .015, 3, 'metal_black')
        b.box(jib * .75, 0, h * .45 - .2, .2, .2, .2, 'hazard', bevel=.03)
        b.box(0, 0, h + .9, .1, .1, .08, 'lamp_r')

def station():
    b = B()
    R, N = 16, 12
    rnd = random.Random(3)
    for i in range(N):
        a = 2 * math.pi * i / N
        L = 2 * math.pi * R / N * .9
        with b.at((math.cos(a) * R, math.sin(a) * R, 0), rz=a + math.pi / 2):
            seg = chamfer_rect(0, 0, L, 4.4, .6)
            b.stack(seg, [(-1.2, -.6, .12, 0, 'station_grey'), (-.6, .7, 0, 0, 'station_white'), (.7, 1.0, 0, .3, 'station_white')])
            kind = i % 3
            if kind == 0:     # runway with yellow dashes and edge lights
                b.box(0, 0, .98, L * .86, 2.6, .06, 'runway')
                for k in range(6):
                    b.box(-L * .36 + k * L * .145, 0, 1.04, L * .07, .1, .02, 'hazard')
                for k in range(7):
                    for sy in (-1.2, 1.2):
                        b.box(-L * .4 + k * L * .133, sy, 1.04, .12, .12, .03, 'lamp_b' if k % 2 else 'trim_orange')
            elif kind == 1:   # hangar bay
                b.box(0, 0, .98, L * .55, 3.0, .05, 'station_dark')
                for k in range(5):
                    b.box(-L * .22 + k * L * .11, 0, 1.03, .06, 2.8, .03, 'station_grey')
                b.box(0, -1.5, 1.0, L * .5, .1, .06, 'lamp_y')
                b.plates(L * .3, -1.7, L * .44, 1.7, .98, 1, 3, 'station_white', base='station_grey', h=.05)
                b.plates(-L * .44, -1.7, -L * .3, 1.7, .98, 1, 3, 'station_white', base='station_grey', h=.05)
            else:             # habitat roof with windows and machinery
                b.plates(-L * .42, -1.7, L * .42, 1.7, .98, 4, 2, 'station_white', base='station_grey', h=.06)
                b.box(-L * .18, 0, 1.03, .8, .8, .3, 'station_grey', bevel=.06)
                b.lathe((L * .2, .3, 1.03), (L * .2, .3, 1.35), [(0, .35), (1, .3)], 8, 'station_grey', cap1='station_dark')
                b.lathe((L * .2, .3, 1.35), (L * .2, .3, 1.7), [(0, .05), (.4, .05), (.5, .45), (1, .5)], 8, ['metal', 'station_white', 'station_white'], cap1='station_grey')
                if i in (2, 8):
                    crane(b, L * .36, -1.3, 1.0, 4.2, 4.0, rz=-.6)
            # support legs below the ring
            for sx in (-L * .3, L * .3):
                b.box(sx, 0, -3.4, .5, 3.2, .5, 'station_dark', bevel=.05)
                b.cyl((sx, -1.5, -3.2), (sx, -1.5, -1.2), .12, .12, 5, 'station_grey')
                b.cyl((sx, 1.5, -3.2), (sx, 1.5, -1.2), .12, .12, 5, 'station_grey')
                b.cyl((sx, -1.5, -3.2), (sx, 1.5, -1.2), .07, .07, 4, 'station_dark')
            # window strips on both sides
            for sy in (-2.22, 2.22):
                b.box(0, sy, -.05, L * .7, .06, .35, 'glass_dark')
                for k in range(8):
                    b.box(-L * .32 + k * L * .092, sy, .0, L * .05, .08, .22, 'glass')
            for sx in (-L / 2 + .15, L / 2 - .15):
                b.box(sx, 0, .9, .3, 3.9, .14, 'trim_orange', bevel=.03)
        # connector between segments
        a2 = a + math.pi / N
        c = (math.cos(a2) * R, math.sin(a2) * R)
        b.lathe((c[0], c[1], -1.3), (c[0], c[1], 1.25), [(0, 1.0), (.15, 1.15), (.85, 1.15), (1, 1.0)], 10, ['station_grey', 'station_white', 'station_grey'], cap1='station_dark')
        b.lathe((c[0], c[1], 1.25), (c[0], c[1], 1.5), [(0, .5), (1, .35)], 8, 'station_dark', cap1='lamp_b' if i % 2 else 'trim_orange')
    # hub with landing pad
    b.lathe((0, 0, -1.8), (0, 0, 1.3), [(0, 4.2), (.1, 4.8), (.8, 4.8), (1, 4.5)], 16, ['station_grey', 'station_white', 'station_white'])
    b.lathe((0, 0, 1.3), (0, 0, 1.6), [(0, 4.3), (1, 3.9)], 16, 'station_grey', cap1='runway')
    b.lathe((0, 0, 1.6), (0, 0, 1.64), [(0, 3.0), (1, 3.0)], 16, 'hazard')
    b.lathe((0, 0, 1.64), (0, 0, 1.68), [(0, 2.7), (1, 2.7)], 16, 'runway')
    b.box(0, 0, 1.68, 2.0, .3, .03, 'station_white'); b.box(0, 0, 1.68, .3, 2.0, .03, 'station_white')
    for i in range(12):
        a = 2 * math.pi * (i + .5) / 12
        b.box(math.cos(a) * 4.8, math.sin(a) * 4.8, -.2, .35, .35, .5, 'lamp_y' if i % 2 else 'glass')
        b.box(math.cos(a) * 3.6, math.sin(a) * 3.6, 1.6, .2, .2, .06, 'lamp_b')
    # spokes: trusses with a pipe
    for i in range(4):
        a = 2 * math.pi * i / 4 + math.pi / 4
        p0 = (math.cos(a) * 4.6, math.sin(a) * 4.6, 0); p1 = (math.cos(a) * 14.4, math.sin(a) * 14.4, 0)
        truss(b, p0, p1, 1.5)
        b.cyl((p0[0], p0[1], .45), (p1[0], p1[1], .45), .25, .25, 8, 'station_white')
    # solar wings
    for sgn in (1, -1):
        b.box(0, sgn * (R + 3.8), -.4, 1.0, 6.4, .8, 'station_grey', bevel=.1)
        for k in range(2):
            y = sgn * (R + 5.4 + k * 3.6)
            b.cyl((-9.6, y, 0), (9.6, y, 0), .15, .15, 6, 'station_grey')
            for side in (-1, 1):
                b.box(side * 4.9, y, -.1, 8.0, 3.0, .14, 'station_dark')
                for gx in range(5):
                    for gy in range(2):
                        b.box(side * 4.9 - 3.2 + gx * 1.6, y - .72 + gy * 1.44, .04, 1.48, 1.32, .06, 'solar')
        b.lathe((0, sgn * (R + 13.2), -.3), (0, sgn * (R + 13.2), .6), [(0, .4), (1, .3)], 8, 'station_grey', cap1='lamp_r')
    # docks with guide lights, radiators
    for i in range(2):
        with b.at((0, 0, 0), rz=i * math.pi):
            b.box(R + 4.6, 0, -.6, 6.2, 1.6, 1.0, 'station_grey', bevel=.12)
            b.box(R + 7.9, 0, -.9, 1.2, 4.4, 1.6, 'station_white', bevel=.2)
            b.box(R + 8.5, 0, -.6, .1, 3.0, 1.0, 'station_dark')
            for k in range(5):
                for sy in (.95, -.95):
                    b.box(R + 2.4 + k * 1.25, sy, .1, .3, .2, .16, 'lamp_b' if k % 2 else 'trim_orange')
            for k in range(3):
                b.box(R + 3.5 + k * 1.6, 2.6, -.2, 1.1, 2.4, .1, 'station_grey', bevel=.03)
                b.box(R + 3.5 + k * 1.6, -2.6, -.2, 1.1, 2.4, .1, 'station_grey', bevel=.03)
    # antenna mast
    b.cyl((0, 0, 1.6), (0, 0, 6.0), .14, .06, 6, 'station_grey')
    b.lathe((.6, 0, 3.6), (.9, 0, 4.3), [(0, .05), (.3, .5), (1, .6)], 10, 'station_white', cap1='station_grey')
    b.box(0, 0, 6.0, .3, .3, .3, 'lamp_r')
    return b.build('station_wheel')

# ---------------------------------------------------------------- rocks: ore (glowing veins, recoloured per mineral) and plain
def noise_dirs(seed, n):
    r = random.Random(seed)
    return [Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))).normalized() for _ in range(n)]

def crystal(b, base, d, length, r, m='vein'):
    d = Vector(d).normalized()
    b.lathe(base, base + d * length, [(0, r * .8), (.65, r), (1, 0)], 6, m)

def ore(k):
    b = B()
    rnd = random.Random(100 + k)
    shape = [(1, .95, .8), (1.2, .85, .75), (.9, 1.1, .85), (1.1, 1.0, .7)][k]
    planes = noise_dirs(200 + k, 3)
    tones = noise_dirs(300 + k, 4)
    def mf(c, n, i):
        t = max(c.normalized().dot(q) for q in tones)
        return 'rock_light' if t > .85 else 'rock_dark' if t < .35 else 'rock'
    b.ico(2, .85, mf, jitter=.1, scale=shape, seed=210 + k)
    # glowing cracks: arcs over the surface with a few short branches
    for j, p in enumerate(planes):
        u = p.orthogonal().normalized(); w = p.cross(u)
        a0 = rnd.uniform(0, 6.28); span = rnd.uniform(2.2, 3.4)
        prev = None
        for s in range(15):
            t = a0 + span * s / 14
            d = (u * math.cos(t) + w * math.sin(t)) + p * math.sin(s * 1.7 + j) * .12
            d.normalize()
            q = Vector((d.x * shape[0], d.y * shape[1], d.z * shape[2])) * .8
            if prev is not None:
                b.cyl(prev, q, .05, .05, 4, 'vein')
            if s in (4, 10):
                br = (q + Vector((rnd.uniform(-.3, .3), rnd.uniform(-.3, .3), rnd.uniform(-.3, .3)))).normalized()
                q2 = Vector((br.x * shape[0], br.y * shape[1], br.z * shape[2])) * .78
                b.cyl(q, q2, .04, .02, 4, 'vein')
            prev = q
    for c in range(2 + k % 2):
        d = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(.3, 1))).normalized()
        p0 = Vector((d.x * shape[0], d.y * shape[1], d.z * shape[2])) * .66
        for j in range(3):
            dd = (d + Vector((rnd.uniform(-.5, .5), rnd.uniform(-.5, .5), rnd.uniform(-.2, .3)))).normalized()
            crystal(b, p0 + dd * .05, dd, rnd.uniform(.3, .55), rnd.uniform(.07, .12))
    return b.build('ore_%d' % k)

def rock(k):
    b = B()
    tones = noise_dirs(400 + k, 3)
    b.ico(2, 1, lambda c, n, i: 'rock_plain_dark' if max(c.normalized().dot(q) for q in tones) < .3 else 'rock_plain',
          jitter=.22, seed=500 + k, scale=[(1, .9, .8), (1.3, .8, .7), (.9, .9, 1)][k])
    return b.build('rock_%d' % k)

# ---------------------------------------------------------------- wreck and salvage
def wreck():
    b = B()
    rnd = random.Random(55)
    for (cx, cy, rz, s) in [(0, .7, .3, 1.1), (-.8, -1.0, -.5, .8), (1.0, -1.2, 1.1, .7)]:
        with b.at((cx, cy, 0), rz=rz):
            n = 9
            pts = [(math.cos(2 * math.pi * i / n) * rnd.uniform(.45, .95) * s, math.sin(2 * math.pi * i / n) * rnd.uniform(.6, 1.25) * s) for i in range(n)]
            b.prism(pts, -.15, .3, 'wreck', top='paint_main_dark', bevel=.06, bev='metal_dark')
            for j in range(3):   # exposed ribs
                y = (j - 1) * .35 * s
                b.box(0, y, .25, 1.1 * s, .07, .08, 'metal_mid')
            b.box(rnd.uniform(-.2, .2), rnd.uniform(-.3, .3), .3, .35 * s, .5 * s, .05, 'wreck_burn')
            b.box(rnd.uniform(-.3, .3), rnd.uniform(-.3, .3), .3, .25, .2, .12, 'metal_dark', bevel=.03)
    b.lathe((-.2, -1.9, .15), (-.35, -2.7, .2), [(0, .25), (.4, .27), (1, .36)], 8, ['metal_dark', 'metal'], cap1='metal_black')
    b.prism([(1.2, .4), (2.4, -.3), (2.5, -.8), (1.3, -.2)], 0, .12, 'paint_main_dark', bevel=.03)
    b.pipe([(.3, .5, .3), (.8, .9, .45), (1.2, .7, .2)], .06)
    return b.build('wreck')

def salvage():
    b = B()
    b.box(0, 0, -.22, .5, .5, .44, 'metal_light', bevel=.06)
    for x in (-.18, .18):
        b.box(x, 0, -.24, .07, .54, .48, 'metal_dark')
    b.box(0, 0, .22, .26, .26, .05, 'metal_dark', bevel=.02)
    b.box(0, 0, .27, .16, .16, .05, 'salvage_glow')
    return b.build('salvage')

# ---------------------------------------------------------------- the Hush: life in dark matter
def hush_drone():
    b = B()
    rnd = random.Random(3)
    veins = noise_dirs(31, 2)
    def body(c, n, i):
        d = c.normalized()
        if min(abs(d.dot(p)) for p in veins) < .06: return 'hush_glow'
        return 'hush_light' if d.z > .55 else 'hush_dark' if d.z < -.2 else 'hush_body'
    b.ico(2, .6, body, jitter=.08, scale=(1.0, 1.55, .5), seed=3)
    # mantle wings
    for sx in (1, -1):
        with b.at(scale=(sx, 1, 1)):
            b.prism([(.45, .55), (1.35, -.1), (1.2, -.6), (.45, -.35)], -.05, .08, 'hush_body', bevel=.04, bev='hush_light')
            b.cyl((1.25, -.3, .02), (1.65, -.75, -.02), .07, 0, 5, 'hush_glow')
            # mandible
            b.lathe((.22, .75, 0), (.32, 1.25, 0), [(0, .09), (.6, .06), (1, 0)], 5, 'hush_dark')
            b.lathe((.32, 1.22, 0), (.18, 1.45, 0), [(0, .05), (1, 0)], 5, 'hush_glow')
    # spine row
    for k in range(5):
        y = .55 - k * .32
        b.lathe((0, y, .22), (0, y - .18, .52 - k * .05), [(0, .09), (1, 0)], 4, 'hush_dark')
    # tail tendrils
    for sx in (-.22, 0, .22):
        pts = [(sx, -.8, 0)]
        for j in range(4):
            pts.append((sx * (1 + j * .3) + rnd.uniform(-.08, .08), -1.05 - j * .32, rnd.uniform(-.05, .05)))
        for j in range(1, len(pts)):
            b.cyl(pts[j - 1], pts[j], .07 * (1 - j * .18), .07 * (1 - (j + 1) * .18) + .005, 5, 'hush_body' if j < 4 else 'hush_glow')
    b.ico(1, .14, lambda c, n, i: 'hush_glow', center=(0, .62, .22))
    b.anchor('socket', (0, .9, .1))
    b.anchor('engine', (0, -1.0, 0))
    return b.build('hush_drone')

def hush_hive():
    b = B()
    rnd = random.Random(7)
    veins = noise_dirs(71, 3)
    def body(c, n, i):
        d = c.normalized()
        if min(abs(d.dot(p)) for p in veins) < .03: return 'hush_glow'
        return 'hush_light' if d.z > .6 else 'hush_dark' if d.z < -.1 else 'hush_body'
    b.ico(3, 2.2, body, jitter=.07, scale=(1, 1.4, .5), seed=9)
    for k in range(6):
        a = k * math.pi / 3 + .3
        c = Vector((math.cos(a) * 2.15, math.sin(a) * 2.9, .15))
        b.ico(2, .72, lambda cc, n, i: 'hush_glow' if (cc - c).normalized().z > .93 else 'hush_light' if (cc - c).normalized().z > .6 else 'hush_body', jitter=.12, seed=k + 20, center=tuple(c), scale=(1, 1, .7))
        b.lathe(tuple(c + Vector((0, 0, .4))), tuple(c + Vector((0, 0, .75))), [(0, .22), (.6, .16), (1, 0)], 5, 'hush_dark')
        b.anchor('socket', c + Vector((0, 0, .5)))
    for k in range(18):
        a = rnd.uniform(0, 2 * math.pi)
        d = Vector((math.cos(a) * 1.5, math.sin(a) * 2.1, rnd.uniform(-.1, .35)))
        b.lathe(tuple(d), tuple(d * rnd.uniform(1.75, 2.3) + Vector((0, 0, rnd.uniform(0, .5)))), [(0, .28), (.5, .17), (1, 0)], 5, 'hush_dark')
    for sx in (-.8, -.3, .3, .8):   # trailing tendrils
        pts = [(sx, -2.8, 0)]
        for j in range(5):
            pts.append((sx * (1 + j * .25) + rnd.uniform(-.2, .2), -3.3 - j * .55, rnd.uniform(-.1, .1)))
        for j in range(1, len(pts)):
            b.cyl(pts[j - 1], pts[j], .18 * (1 - j * .15), .18 * (1 - (j + 1) * .15) + .01, 6, 'hush_body' if j < 5 else 'hush_glow')
    b.ico(2, .75, lambda c, n, i: 'hush_glow' if c.z > -.1 else 'hush_dark', center=(0, 1.3, .75))
    b.anchor('engine', (0, -3.2, 0))
    return b.build('hush_hive')

# ---------------------------------------------------------------- planets
def planets():
    obs = []
    b = B()
    bands = ['sand_1', 'sand_2', 'sand_4', 'sand_3', 'sand_1', 'sand_4', 'sand_2', 'sand_1', 'sand_3']
    wob = noise_dirs(1, 3)
    b.ico(3, 10, lambda c, n, i: bands[int((c.z / 10 + 1) * 4.5 + .4 * max(c.normalized().dot(w) for w in wob)) % len(bands)], jitter=.01, seed=1)
    with b.at(rx=.45):
        for (r0, r1, m) in [(12.8, 14.2, 'ring_3'), (14.4, 15.9, 'ring_1'), (16.3, 17.6, 'ring_2'), (17.8, 18.3, 'ring_3')]:
            N = 48
            o = [(math.cos(2 * math.pi * i / N) * r1, math.sin(2 * math.pi * i / N) * r1) for i in range(N)]
            inn = [(math.cos(2 * math.pi * i / N) * r0, math.sin(2 * math.pi * i / N) * r0) for i in range(N)]
            b.ring(o, inn, -.08, .08, m)
    obs.append(b.build('planet_ringed'))
    seeds = noise_dirs(4, 9)
    def earth(c, n, i):
        d = c.normalized()
        if abs(d.z) > .94: return 'ice'
        land = max(d.dot(s) for s in seeds)
        if land > .84: return 'land_dark' if land > .93 else ('land_dry' if abs(d.z) < .25 else 'land')
        return 'ocean_shallow' if land > .78 else 'ocean' if land > .55 else 'ocean_deep'
    b = B(); b.ico(3, 8, earth, jitter=.01, seed=2)
    cl = noise_dirs(9, 7)
    b.ico(2, 8.35, lambda c, n, i: 'cloud' if max(c.normalized().dot(q) for q in cl) > .94 else None, seed=3)
    obs.append(b.build('planet_earth'))
    spots = noise_dirs(5, 6)
    b = B(); b.ico(3, 6, lambda c, n, i: 'ice' if c.z > 5.5 else ('mars_2' if max(c.normalized().dot(s) for s in spots) > .9 else 'mars_3' if (i * 7) % 5 == 0 else 'mars_1'), jitter=.02, seed=3)
    obs.append(b.build('planet_red'))
    cr = noise_dirs(6, 8)
    b = B(); b.ico(2, 2.5, lambda c, n, i: 'moon_2' if max(c.normalized().dot(s) for s in cr) > .93 else 'moon_3' if (i % 7) == 0 else 'moon_1', jitter=.05, seed=5)
    obs.append(b.build('moon'))
    sp = noise_dirs(8, 10)
    b = B(); b.ico(3, 12, lambda c, n, i: 'sun_dark' if max(c.normalized().dot(s) for s in sp) > .95 else 'sun_hot' if i % 6 == 0 else 'sun', jitter=.01, seed=6)
    obs.append(b.build('sun'))
    return obs

BUILDERS = {'station_wheel': station, 'wreck': wreck, 'salvage': salvage, 'hush_drone': hush_drone, 'hush_hive': hush_hive}
for k in range(4):
    BUILDERS['ore_%d' % k] = (lambda k=k: ore(k))
for k in range(3):
    BUILDERS['rock_%d' % k] = (lambda k=k: rock(k))
for k in ('shield', 'generator', 'cargo', 'repair', 'pickup', 'thruster'):
    BUILDERS['module_' + k] = (lambda k=k: module(k))
for k in ('pulse', 'heavy'):
    BUILDERS['turret_' + k] = (lambda k=k: turret(k))
    BUILDERS['bolt_' + k] = (lambda k=k: bolt(k))

SHEETS = {
    'rocks': ['ore_0', 'ore_1', 'ore_2', 'ore_3', 'rock_0', 'rock_1', 'wreck', 'salvage'],
    'hush': ['hush_drone', 'hush_hive'],
}

def build(name):
    if name == 'planets':
        obs = planets()
        for i, o in enumerate(obs): o.location = (i * 30, 0, 0)
        return obs
    if name in SHEETS:
        obs = []
        for i, n in enumerate(SHEETS[name]):
            o = BUILDERS[n](); o.location = ((i % 4) * (3.2 if name == 'rocks' else 7), -(i // 4) * 3.5, 0); obs.append(o)
        return obs
    if name == 'modules':   # preview sheet
        obs = []
        for i, n in enumerate(['module_shield', 'module_generator', 'module_cargo', 'module_repair', 'module_pickup', 'module_thruster', 'turret_pulse', 'turret_heavy']):
            o = BUILDERS[n](); o.location = ((i % 4) * 1.15, -(i // 4) * 1.3, 0); obs.append(o)
        return obs
    return BUILDERS[name]()
