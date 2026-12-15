# The lab, round 4 (board: proposals-r4): ten variants of a NEW lab room, built by code for the user to pick from. Pictures only:
# never exported, never in a ship (the game's lab is art/lab.py + shipkit.lab_*, spec art/specs/lab.md). Contents and layout: design/renders/lab-r4/plan.md.
# blender -b --factory-startup -P art/lab_r4.py -- <1..10 | all | levels-a | levels-b | n,n,...> [out dir, default design/renders/lab-r4]
# blender -b --factory-startup -P art/lab_r4.py -- menu [out dir, default out/lab-r5]: variant 01 for the Lab menu proposals (round 5), a PNG and a JSON of every
#   interactive thing's screen point and box, at 1920 x 1080 and at phone landscape 2436 x 1125 (room-<w>x<h>.png / .json; @2x.png the same frame twice as large).
# One 3/4 picture per variant from the Lab screen's camera (from the south, 50 degrees from straight down, 40 degree field), Eevee,
# soft lights without shadows, glowing see-through liquids. UNITS HERE ARE METRES (1 unit = 1 m), not cells: it is a proposal.
# Three blocks, left to right: GAS (collectors on the wall catch gas from space and liquefy it into the tanks below; level 1..10:
# the collector gets heavier, the tanks bigger and more), CRAFT (the crafter bench, the queue rack, the cell store), RESEARCH
# (the research desk and its sample scanner, the specimen tube, a library, the server closet, a reading corner).
import os, sys, math, json, random
from contextlib import contextmanager
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from kit import B
from shipkit import decal_rect, hexagon

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
GASES = json.load(open(os.path.join(ROOT, 'data', 'labgases.json')))
GAS = [g['id'] for g in GASES]
GASCOL = {g['id']: g['color'] for g in GASES}          # the gases' own colours (game data, the GUI's too)
pi = math.pi
MARKS = None   # picture mode 'menu' only: the points of every interactive thing, by id (see mark, menu_picture)

@contextmanager
def mark(b, key):
    """Remembers the vertices drawn inside the block under `key` (the menu picture's screen boxes); does nothing in the other modes."""
    a = len(b.v)
    try: yield
    finally:
        if MARKS is not None: MARKS.setdefault(key, []).extend(b.v[a:])

# ---------------------------------------------------------------- colours and materials (palette names; liquids in the gases' data colours)
def colour(c):
    if isinstance(c, tuple):                            # ('mix', a, b, t): t of the way from a to b
        a, b = (colour(x) for x in c[1:3]); t = c[3]
        va, vb = [int(a[i:i + 2], 16) for i in (1, 3, 5)], [int(b[i:i + 2], 16) for i in (1, 3, 5)]
        return '#' + ''.join('%02x' % round(x * (1 - t) + y * t) for x, y in zip(va, vb))
    return kit.PALETTE.get(c, c)

BOOKS = ['rust', 'moss', 'navy', 'umber', 'olive', 'violet_light', 'sand', 'teal', 'rust_dark', 'ocean', 'dune', 'plate']
BASE = {   # role: (colour, glow, metal, roughness, alpha)
    'wall_gas': ('hull', 0, 0, .85), 'wall_craft': ('hull', 0, 0, .85), 'wall_res': ('umber', 0, 0, .85), 'panel': ('plate', 0, 0, .75),
    'skirt': ('iron', 0, .2, .6), 'beam': ('iron', 0, .4, .45), 'soffit': ('iron', 0, .2, .6),
    'floor_gas': ('iron', 0, .55, .38), 'floor_craft': ('hull', 0, 0, .7), 'floor_res': ('umber', 0, 0, .65), 'seam': ('black', 0, 0, .9),
    'line_gas': ('cyan', 1.4), 'line_craft': ('yellow', .5), 'line_res': ('amber', 1.2),
    'machine': ('plate', 0, .35, .45), 'machine_dk': ('iron', 0, .3, .5), 'machine_hi': ('steel', 0, .6, .3), 'coll': ('plate', 0, .4, .45),
    'pipe': ('metal', 0, .8, .3), 'copper': ('rust', 0, .85, .32), 'brass': ('yellow', 0, .85, .3), 'hazard': ('yellow', 0, 0, .6),
    'black': ('black', 0, 0, .7), 'rubber': ('ink', 0, 0, .9),
    'wood': ('umber', 0, 0, .55), 'wood_lt': ('dune', 0, 0, .55), 'fabric': ('teal', 0, 0, .95), 'fabric2': ('rust_dark', 0, 0, .95),
    'rug': ('navy', 0, 0, 1), 'rug_edge': ('dune', 0, 0, 1),
    'glass': ('frost', 0, 0, .04, .12), 'glass_tint': ('ocean', 0, 0, .05, .28),
    'screen': ('cyan', 1.5), 'screen_w': ('amber', 1.3), 'screen_g': ('green', 1.2), 'screen_dk': ('ink', 0, .2, .3),
    'led_g': ('green', 3), 'led_c': ('cyan', 3), 'led_a': ('amber', 3), 'led_r': ('red', 3), 'pip_off': ('ink', 0, 0, .5),
    'cell': ('cyan', 2.6), 'shade': ('warm', 2.2), 'bulb': ('warm', 5),
    'leaf': ('moss', 0, 0, .8), 'leaf2': ('olive', 0, 0, .8), 'pot': ('pale', 0, 0, .6), 'paper': ('pale', 0, 0, .9),
    'spec_liq': ('mint', 1.1, 0, .1, .42), 'creature': ('pink', 1.4), 'creature2': ('lilac', 1.0),
    'mist': ('white', .2, 0, 1, .07), 'bubble': ('white', 2.5, 0, .2, .75), 'dust': ('warm', 2.2), 'spark': ('amber', 9),
    'holo': ('cyan', 2.2, 0, .3, .35), 'sample': ('lilac', 3.5), 'chart': ('navy', 0, 0, .8),
    'part_v': ('violet_light', 0, .2, .5), 'part_o': ('olive', 0, .2, .5), 'part_b': ('ocean', 0, .2, .5), 'part_r': ('rust_dark', 0, .2, .5),
    'part_glow': ('lilac', 2.2),
}
for _k, _c in enumerate(BOOKS): BASE['book%d' % _k] = (_c, 0, 0, .8)

def make_mats(over):
    spec = dict(BASE)
    for g in GAS:
        c = GASCOL[g]
        lum = sum(int(c[i:i + 2], 16) for i in (1, 3, 5)) / 765
        spec['liq_' + g] = (c, 1.9 - 1.3 * lum, 0, .1, .55)     # the liquid: see-through, glowing a little (pale gases less, or they read white)
        spec['top_' + g] = (c, 3.4 - 2.0 * lum, 0, .1, .85)     # its surface, brighter
        spec['lit_' + g] = (c, 3.5)                             # pips, lamps, flow bands
    spec.update(over)
    for role, v in spec.items():
        v = list(v) + [0, 0, .7, 1][len(v) - 1:]
        kit.mat('r4_' + role, colour(v[0]), emit=v[1], metal=v[2], rough=v[3], alpha=v[4])
        m = kit.MATS['r4_' + role]
        if v[4] < 1:
            m.surface_render_method = 'DITHERED'
            m.use_backface_culling = False
        kit.MATS[role] = m                                       # the builders below name roles

# ---------------------------------------------------------------- small helpers (metres)
def circle(r, n=14, cx=0, cy=0):
    return [(cx + r * math.cos(2 * pi * k / n), cy + r * math.sin(2 * pi * k / n)) for k in range(n)]

def lathe_z(b, x, y, z0, prof, segs, mats, cap0=None, cap1=None, phase=0.0):
    """A solid of revolution round a vertical axis at (x, y) from a profile [(z, r)] (z from z0)."""
    za, zb = prof[0][0], prof[-1][0]
    b.lathe((x, y, z0 + za), (x, y, z0 + zb), [((z - za) / (zb - za), r) for z, r in prof], segs, mats, cap0=cap0, cap1=cap1, phase=phase)

def band(b, x, y, z, r, h, m, segs=14):
    """A ring round a tube (no cap across it, so the glass stays see-through)."""
    b.ring(circle(r + .012, segs, x, y), circle(r, segs, x, y), z, z + h, m)

def bubbles(b, rnd, x, y, z0, z1, r, n, m='bubble'):
    for _ in range(n):
        a, rr = rnd.uniform(0, 2 * pi), r * math.sqrt(rnd.random())
        b.ico(0, rnd.uniform(.012, .035), lambda c, nn, i: m, center=(x + rr * math.cos(a), y + rr * math.sin(a), rnd.uniform(z0, z1)))

def lt(b, lights, p, c, e, r=.2):
    """A point light at p in the builder's current frame (stored in world space)."""
    lights.append((tuple(b.T @ Vector(p)), c, e, r))

def plate_decal(b, x, y, z, w, h, m, n=(0, -1, 0)):
    decal_rect(b, (x, y, z), (w, h), n, m)

# ---------------------------------------------------------------- gas: tanks and collectors (one stack per gas, levels 1..10)
def tank_n(L): return [1, 1, 1, 2, 2, 2, 3, 3, 4, 4][L - 1]
def tank_rh(L): return .22 + .024 * L, .8 + .12 * L            # radius, height of the glass: 0.25 x 0.9 m at level 1, 0.46 x 2.0 m at level 10

def profile(style, r, h):
    if style in ('cyl', 'hex'):
        return [(0, r * .86), (.05, r), (h - .05, r), (h, r * .86)]
    if style == 'pill':
        bot = [(r + r * math.sin(a), r * math.cos(a)) for a in [-pi / 2 + k * pi / 10 for k in range(6)]]
        top = [(h - r + r * math.sin(a), r * math.cos(a)) for a in [k * pi / 10 for k in range(6)]]
        return bot + top
    if style == 'sphere':
        return [(r + r * math.sin(a), r * math.cos(a)) for a in [-pi / 2 + k * pi / 12 for k in range(13)]]
    if style == 'dewar':
        return [(0, r), (h * .78, r), (h * .9, r * .8), (h, r * .32)]
    raise ValueError(style)

def cut(prof, zc, k=.9):
    out = [(prof[0][0], prof[0][1] * k)]
    for z, r in prof[1:]:
        if z < zc: out.append((z, r * k)); continue
        z0, r0 = out[-1][0], out[-1][1] / k
        t = (zc - z0) / (z - z0) if z > z0 else 0
        out.append((zc, (r0 + (r - r0) * t) * k)); break
    return out

def tank(b, lights, rnd, x, y, style, L, gas, fill):
    """A glass tank of liquefied gas on a short base: the liquid glows in the gas colour, bubbles rise, rings mark 1/4, 1/2, 3/4."""
    r, h = tank_rh(L)
    if style == 'sphere': h = 2 * r
    segs = 6 if style == 'hex' else 14
    prof = profile(style, r, h)
    zb = .3 if style == 'sphere' else .1
    if style == 'sphere':
        for k in range(3):
            a = k * 2 * pi / 3 + .5
            b.box(x + r * .7 * math.cos(a), y + r * .7 * math.sin(a), 0, .07, .07, zb + r * .5, 'machine_dk')
        band(b, x, y, zb + r - .03, r, .06, 'machine_hi')
    else:
        lathe_z(b, x, y, 0, [(0, r * 1.1), (zb, r * 1.1)], segs, 'machine_dk', cap1='machine')
    if style == 'dewar':                                   # a metal body with a glass band you look through
        lathe_z(b, x, y, zb, [(0, r), (h * .12, r), (h * .7, r), (h * .78, r), (h * .9, r * .8), (h, r * .32)], segs,
                ['coll', 'glass', 'coll', 'coll', 'coll'], cap1='machine_hi')
    else:
        lathe_z(b, x, y, zb, prof, segs, 'glass', phase=pi / 6 if style == 'hex' else 0)
    zc = max(.06, min(.94, fill)) * (h * .7 if style == 'dewar' else h)
    lp = cut(prof, zc)
    if MARKS is not None:   # the menu picture: the glass's front line, bottom / liquid surface / top
        MARKS.setdefault('glass-' + gas, []).append([b.T @ Vector((x, y - r, zb + z)) for z in (0, zc, h)])
    lathe_z(b, x, y, zb + .01, lp, segs, 'liq_' + gas, cap1='top_' + gas, phase=pi / 6 if style == 'hex' else 0)
    bubbles(b, rnd, x, y, zb + .08, zb + zc - .04, lp[-1][1] * .7 if style != 'sphere' else r * .5, int(5 + 10 * fill))
    if style in ('cyl', 'hex', 'pill'):
        z0, z1 = (r, h - r) if style == 'pill' else (0, h)
        for q in (.25, .5, .75): band(b, x, y, zb + z0 + (z1 - z0) * q, r * (1.0 if style != 'hex' else 1.0), .012, 'black', segs)
        lathe_z(b, x, y, zb + h - (0 if style != 'pill' else 0), [(0, r * .5), (.08, r * .5)], segs, 'machine', cap1='machine_hi')
        if style in ('cyl', 'hex'):
            band(b, x, y, zb - .02, r, .1, 'machine_hi', segs)
            band(b, x, y, zb + h - .1, r, .12, 'machine_hi', segs)
            for k in range(3 if style == 'cyl' else 6):          # posts of the frame
                a = k * 2 * pi / (3 if style == 'cyl' else 6) + pi / 2
                b.box(x + (r + .03) * math.cos(a), y + (r + .03) * math.sin(a), zb, .035, .035, h, 'machine_dk')
    lt(b, lights, (x, y, zb + zc * .55), GASCOL[gas], 14 + 50 * r * fill, .3)
    return zb + h

def collector(b, rnd, L, gas, housing, w, ztop, H):
    """The collector over the tanks (local frame: the wall at y 0, the room at -y): a duct from the ceiling (the hull scoop), a housing
    (compressor), a copper condenser coil under it dripping into the tanks, and a level plate with 10 pips. It grows with the level."""
    hw = min(w * .92, .75 + .11 * L); hh = .5 + .07 * L; hd = .5 + .05 * L
    zb = ztop + .55 + .03 * L
    if housing == 'hex': R = min(hw / 2, .35 + .05 * L); yc = -(R + .12); hd = 2 * R
    elif housing == 'dome': R = min(hw / 2 * .8, .3 + .045 * L); yc = -(R + .12); hd = 2 * R
    else: yc = -(hd / 2 + .12)
    yf = yc - hd / 2
    # brackets to the wall
    for e in (-1, 1):
        bw = .06 + .012 * L
        b.box(e * hw * .3, -.06, zb - .25, bw, .12 + abs(yc) * 2 - hd, .08 + .01 * L, 'beam')
        b.box(e * hw * .3, -.03, zb - .45, bw * 1.6, .06, .5 + .05 * L, 'beam')
    # the housing
    if housing == 'box':
        b.box(0, yc, zb, hw, hd, hh, 'coll', top='machine_hi', chamfer=.05 + .006 * L)
        plate_decal(b, 0, yf - .004, zb + hh * .5, hw * .82, hh * .78, 'machine_dk')
        if L >= 2:                                                  # the fan on its front
            nf = 1 if L < 5 else 2 if L < 9 else 3
            for k in range(nf):
                fx = (k - (nf - 1) / 2) * hw / nf; rf = min(hw / nf * .38, hh * .38)
                b.cyl((fx, yf - .005, zb + hh * .5), (fx, yf - .05, zb + hh * .5), rf, rf, 14, 'machine', cap1='black')
                for a in range(5):
                    with b.at((fx, yf - .06, zb + hh * .5), ry=a * 2 * pi / 5 + .3):
                        b.box(rf * .45, 0, -.03, rf * .8, .015, .06, 'machine_hi')
                b.cyl((fx, yf - .05, zb + hh * .5), (fx, yf - .08, zb + hh * .5), rf * .2, rf * .2, 8, 'coll')
    elif housing == 'drum':
        R = hh / 2
        b.cyl((-hw / 2, yc, zb + R), (hw / 2, yc, zb + R), R, R, 14, 'coll', cap0='machine_hi', cap1='machine_hi')
        for k in range(2 + L // 2):
            xx = -hw / 2 + hw * (k + .5) / (2 + L // 2)
            b.lathe((xx - .02, yc, zb + R), (xx + .02, yc, zb + R), [(0, R * 1.07), (1, R * 1.07)], 14, 'machine_dk')
        yf = yc - R
    elif housing == 'hex':
        b.prism(hexagon(R, 0, yc, pi / 6), zb, zb + hh, 'coll', top='machine_hi', inset=0)
        b.prism(hexagon(R * .7, 0, yc, pi / 6), zb + hh, zb + hh + .06 + .01 * L, 'machine_dk', top='machine')
        yf = yc - R * .87
    elif housing == 'dome':
        lathe_z(b, 0, yc, zb, [(0, R * .9), (.06, R), (hh * .55, R), (hh * .75, R * .9), (hh * .92, R * .6), (hh, R * .2)], 14,
                ['machine_dk', 'coll', 'coll', 'coll', 'coll'], cap1='machine_hi')
        band(b, 0, yc, zb + hh * .3, R, .05, 'machine_dk')
        yf = yc - R
    # cooling fins at the sides (level 3+), armour (6+), a hazard band (7+), a cage of beams (9+)
    nfin = max(0, min(L - 2, int((w * .98 - hw) / 2 / .055)))
    for e in (-1, 1):
        for k in range(nfin):
            b.box(e * (hw / 2 + .04 + k * .055), yc, zb + hh * .1, .018, hd * .85, hh * .8, 'machine_hi' if k % 2 else 'pipe')
    if L >= 6:
        for e in (-1, 1):
            b.box(e * hw * .3, yf - .03, zb - .02, hw * .32, .05, hh * .35, 'machine_dk', chamfer=.03)
            for dx in (-.1, .1): b.box(e * hw * .3 + dx * hw, yf - .06, zb + hh * .25, .03, .02, .03, 'machine_hi')
    if L >= 7:
        b.box(0, yf - .02, zb + hh * .02, hw * .96, .03, .07, 'hazard')
        for k in range(9): b.box(-hw * .44 + k * hw * .11, yf - .036, zb + hh * .02, .03, .01, .07, 'black')
    if L >= 9:
        for ex in (-1, 1):
            for ey in (yf - .08, -.08):
                b.box(ex * (hw / 2 + .1 + nfin * .055), ey, zb - .3, .09, .09, hh + .5, 'beam')
            b.box(ex * (hw / 2 + .1 + nfin * .055), (yf - .08 - .08) / 2, zb + hh + .1, .09, abs(yf), .09, 'beam')
        b.box(0, yf - .08, zb + hh + .1, hw + .3 + 2 * nfin * .055, .09, .09, 'beam')
    # ducts up to the hull scoop
    nd = 1 if L < 5 else 2
    rd = .07 + .018 * L
    for k in range(nd):
        dx = (k - (nd - 1) / 2) * hw * .5
        z0 = zb + hh
        b.cyl((dx, yc * .7, z0), (dx, yc * .7, H + .3), rd, rd, 12, 'pipe')
        for zz in [z0 + .12] + ([z0 + .5] if L >= 4 else []) + [H - .15]:
            band(b, dx, yc * .7, zz, rd, .06, 'machine_dk', 12)
        if L >= 8: lathe_z(b, dx, yc * .7, H - .45, [(0, rd), (.3, rd * 1.6), (.45, rd * 1.6)], 12, 'machine_dk')
    # the condenser coil under the housing, a drip line into the tanks, frost mist
    nc = 2 + L // 2; rc = .1 + .014 * L
    zc0 = zb - .08
    b.cyl((0, yc, zc0 - .1 - nc * .05), (0, yc, zb), .035, .035, 8, 'pipe')
    for k in range(nc):
        b.ring(circle(rc + .03, 12, 0, yc), circle(rc, 12, 0, yc), zc0 - k * .05, zc0 - k * .05 + .03, 'copper')
    # the level plate: 10 pips, the lit ones = the level, and a lamp in the gas colour
    pz = zb + (hh * .12 if housing in ('box', 'hex') else -.2)
    py = (yf - .02) if housing in ('box', 'hex') else yc - hd / 2 - .02
    if housing in ('drum', 'dome'): b.box(0, py + .02, pz - .03, .7, .03, .12, 'machine_dk')
    for k in range(10):
        plate_decal(b, -.27 + k * .06, py - .004, pz + .03, .04, .05, 'lit_' + gas if k < L else 'pip_off')
    plate_decal(b, hw * .38 if housing == 'box' else .3, (yf - .006) if housing in ('box', 'hex') else py - .006, zb + hh * .82 if housing in ('box', 'hex') else pz + .03, .07, .07, 'lit_' + gas)
    for _ in range(3 + L // 2):
        b.ico(1, rnd.uniform(.04, .09 + .006 * L), lambda c, n, i: 'mist', center=(rnd.uniform(-.25, .25), yc + rnd.uniform(-.2, .2), zc0 - nc * .05 - rnd.uniform(0, .3)))
    return yc, zc0 - nc * .05 - .1

def tank_slots(L, w, r):
    n = tank_n(L)
    per = n if n * (2 * r + .14) <= w else min(n, 2)
    rows = [n] if n == per else [per, n - per]
    out = []
    for ri, m in enumerate(rows):
        yy = -(r + .3) - ri * (2 * r + .16)
        off = (r + .07) * ri if len(rows) > 1 and m < per else 0
        for k in range(m): out.append(((k - (m - 1) / 2) * (2 * r + .14) + off, yy))
    return out

def gas_stack(b, lights, rnd, gas, L, fill, style, housing, w, H):
    """One gas (local frame: the wall at y 0, the room at -y, centred on x 0, w wide): plinth, tanks, collector above, the drip line."""
    r, h = tank_rh(L)
    slots = tank_slots(L, w, r)
    depth = -min(y for _, y in slots) + r + .25
    b.box(0, -depth / 2, 0, w - .1, depth, .1, 'machine_dk', top='machine')
    plate_decal(b, 0, -depth - .004, .05, w - .2, .04, 'hazard')
    with mark(b, 'tanks-' + gas): tops = [tank(b, lights, rnd, x, y, style, L, gas, fill) for x, y in slots]
    tz = max(tops)
    with mark(b, 'collector-' + gas): yc, zd = collector(b, rnd, L, gas, housing, w, tz, H)
    hz = tz + .22                                                  # the header from the coil to every tank top
    b.pipe([(0, yc, zd + .1), (0, yc, hz)], .035, 'pipe', 8)
    for x, y in slots:
        t = tops[slots.index((x, y))]
        pts = [(0, yc, hz), (x, yc, hz), (x, y, hz), (x, y, t + .02)] if abs(y - yc) > .05 else [(0, yc, hz), (x, yc, hz), (x, y, t + .02)]
        pts = [p for i, p in enumerate(pts) if i == 0 or (Vector(p) - Vector(pts[i - 1])).length > .02]
        b.pipe(pts, .028, 'pipe', 8)
    return depth

# ---------------------------------------------------------------- craft: the crafter, the queue rack, the cell store, the tool wall
def crafter(b, lights, rnd):
    """The crafter: a big workbench (local: faces -y). A glass fabrication chamber on the left prints a part (lit plate, print head,
    sparks); a robot arm on the right holds a finished part; a screen on an arm; gas pipes come into its back."""
    b.box(0, 0, 0, 3.0, 1.3, .84, 'machine', top='machine_dk', chamfer=.05)
    b.box(0, 0, .84, 3.12, 1.42, .06, 'machine_hi', chamfer=.03)
    plate_decal(b, 0, -.655, .06, 2.8, .04, 'line_craft')
    for k in range(3):
        plate_decal(b, -1.0 + k * 1.0, -.654, .5, .85, .5, 'machine_dk')
        plate_decal(b, -1.0 + k * 1.0, -.66, .68, .3, .04, 'machine_hi')
    # the fabrication chamber
    cx = -.72
    b.box(cx, .05, .9, 1.1, 1.0, .06, 'machine_dk')
    plate_decal(b, cx, .05, .965, .8, .7, 'holo', (0, 0, 1))
    b.box(cx, .05, .96, 1.06, .96, .92, 'glass')
    for ex in (-1, 1):
        for ey in (-1, 1): b.box(cx + ex * .53, .05 + ey * .48, .96, .05, .05, .92, 'machine_dk')
    b.box(cx, .05, 1.86, 1.12, 1.02, .08, 'machine_dk', top='machine')
    b.box(cx, .05, 1.7, 1.0, .06, .05, 'machine_hi')                         # the print head's rail
    b.box(cx + .12, .05, 1.52, .16, .14, .2, 'coll'); b.cyl((cx + .12, .05, 1.52), (cx + .12, .05, 1.38), .04, .01, 8, 'machine_hi')
    b.box(cx + .1, .05, .97, .36, .3, .14, 'part_v'); b.box(cx + .1, .05, 1.11, .3, .24, .1, 'part_glow')    # the part being printed
    for _ in range(14):
        b.ico(0, rnd.uniform(.006, .014), lambda c, n, i: 'spark', center=(cx + .12 + rnd.uniform(-.1, .1), .05 + rnd.uniform(-.1, .1), 1.24 + rnd.uniform(-.06, .1)))
    lt(b, lights, (cx, -.1, 1.4), kit.PALETTE['lilac'], 12, .2)
    # the robot arm on the right, holding a finished part
    ax, ay = .55, .25
    b.prism(hexagon(.22, ax, ay), .9, 1.0, 'machine_dk', top='hazard')
    b.cyl((ax, ay, 1.0), (ax, ay, 1.25), .14, .12, 10, 'coll', cap1='machine_hi')
    with b.at((ax, ay, 1.25), ry=math.radians(-40)):
        b.box(0, 0, 0, .14, .14, .75, 'hazard', chamfer=.03)
        b.cyl((0, -.1, .75), (0, .1, .75), .1, .1, 10, 'machine_dk', cap0='machine_hi', cap1='machine_hi')
        with b.at((0, 0, .75), ry=math.radians(120)):
            b.box(0, 0, 0, .11, .11, .6, 'hazard', chamfer=.025)
            b.box(0, 0, .6, .16, .2, .08, 'machine_dk')
            for e in (-1, 1): b.box(0, e * .08, .68, .04, .03, .12, 'machine_hi')
            b.box(0, 0, .74, .3, .2, .16, 'part_o'); plate_decal(b, 0, -.104, .82, .2, .03, 'led_g')
    # finished parts on a tray at the right end
    b.box(1.2, -.1, .9, .5, .7, .04, 'machine_dk')
    b.box(1.15, -.2, .94, .26, .2, .16, 'part_b'); plate_decal(b, 1.15, -.305, 1.02, .16, .03, 'led_c')
    b.box(1.25, .15, .94, .22, .2, .14, 'part_r')
    # the screen on an arm, facing the user (and the camera)
    b.box(.2, .55, .9, .06, .06, .7, 'machine_dk')
    b.box(.2, .52, 1.55, .9, .05, .55, 'black', chamfer=.02)
    plate_decal(b, .2, .494, 1.82, .82, .47, 'screen')
    for k in range(4): plate_decal(b, .05 + (k % 2) * .25, .488, 1.95 - k * .08, .3 - k * .04, .025, 'screen_dk')
    plate_decal(b, .45, .488, 1.7, .18, .18, 'screen_w')
    # gas pipes into its back, one band per gas
    for k, g in enumerate(GAS):
        x = -1.2 + k * .2
        b.pipe([(x, .9, .05), (x, .9, .5), (x, .66, .5)], .035, 'pipe', 8)
        band(b, x, .9, .28, .035, .06, 'lit_' + g, 8)
    lt(b, lights, (0, -.6, 2.6), kit.PALETTE['white'], 60, 1.0)

def queue_rack(b, slots=5, full=3):
    """The queue rack (local: against a wall at y 0, faces -y): an upright rack of slot bays, a lamp per slot (lit = a job in it)."""
    w, d, h = 1.1, .55, 2.1
    for e in (-1, 1): b.box(e * (w / 2 - .03), -d / 2, 0, .06, d, h, 'machine_dk')
    b.box(0, -.02, 0, w, .04, h, 'machine_dk')
    cols = ['part_v', 'part_o', 'part_b', 'part_r', 'hazard']
    for k in range(slots):
        z = .1 + k * (h - .1) / slots
        b.box(0, -d / 2, z, w - .06, d - .04, .04, 'machine_hi')
        plate_decal(b, w / 2 - .12, -d - .004, z + .2, .06, .06, 'led_g' if k < full else 'pip_off')
        plate_decal(b, -w / 2 + .14, -d - .004, z + .2, .14, .03, 'hazard')
        if k < full: b.box(-.02, -d / 2, z + .04, .5, .34, .26, cols[k % 5], chamfer=.03)
    b.box(0, -d / 2, h, w, d, .05, 'machine', top='machine_hi')

def cell_store(b, lights, cells=14):
    """The cell store (local: against a wall at y 0, faces -y): a cabinet with a glass door, fuel cells glowing in rows inside."""
    w, d, h = 1.3, .6, 2.0
    b.box(0, -d / 2, 0, w, d, .1, 'machine_dk')
    for e in (-1, 1): b.box(e * (w / 2 - .03), -d / 2, .1, .06, d, h - .1, 'machine')
    b.box(0, -.03, .1, w, .06, h - .1, 'machine_dk')
    b.box(0, -d / 2, h, w, d, .08, 'machine', top='machine_hi')
    n = 0
    for r in range(4):
        z = .2 + r * .44
        b.box(0, -d / 2, z - .03, w - .08, d - .08, .03, 'machine_hi')
        for k in range(5):
            if n < cells:
                x = -.44 + k * .22
                b.cyl((x, -.3, z), (x, -.3, z + .3), .06, .06, 8, 'machine_dk', cap1='machine_hi')
                band(b, x, -.3, z + .08, .06, .14, 'cell', 8)
            n += 1
    b.box(0, -d + .01, .1, w - .1, .02, h - .12, 'glass_tint')
    b.box(w / 2 - .1, -d - .03, .9, .03, .04, .3, 'machine_hi')
    plate_decal(b, 0, -d - .005, h + .04, .5, .04, 'cell')
    lt(b, lights, (0, -d - .2, 1.0), kit.PALETTE['cyan'], 12, .3)

def tool_wall(b, rnd, w=2.4):
    """Decor: a pegboard of tools and a shelf of parts bins (local: on a wall at y 0)."""
    b.box(0, -.02, 1.2, w, .04, 1.3, 'panel')
    for k in range(9):
        x = -w / 2 + .2 + k * (w - .4) / 8
        L = rnd.uniform(.25, .5)
        b.box(x, -.05, 1.5 - L / 2, .04, .02, L, rnd.choice(['pipe', 'hazard', 'machine_hi', 'copper']))
        if k % 3 == 0: b.ring(circle(.06, 8, x, -.05), circle(.035, 8, x, -.05), 1.55, 1.57, 'pipe')
    b.box(0, -.15, 1.05, w, .3, .04, 'machine_dk')
    for k in range(8):
        b.box(-w / 2 + .17 + k * (w - .34) / 7, -.15, 1.09, .22, .24, .14, rnd.choice(['part_b', 'part_o', 'hazard', 'part_r']))

# ---------------------------------------------------------------- research: desk + sample scanner, specimen tube, library, servers, reading corner
def desk(b, lights, rnd):
    """The research desk (local: against a wall at y 0, the user sits at -y and looks at +y; the screens face the user and the camera)."""
    w, d = 2.3, .85
    yc = -d / 2 - .05
    b.box(0, yc, .72, w, d, .05, 'wood', chamfer=.02)
    for e in (-1, 1): b.box(e * (w / 2 - .05), yc, 0, .06, d - .05, .72, 'wood_lt')
    b.box(0, yc + d / 2 - .06, .2, w - .1, .04, .5, 'wood_lt')
    for k, (x, wd) in enumerate(((-.55, .8), (.4, .95))):                         # two screens
        b.box(x, -.15, .77, .12, .12, .28, 'black')
        b.box(x, -.12, 1.0, wd, .04, wd * .56, 'black', chamfer=.015)
        plate_decal(b, x, -.144, 1.0 + wd * .28, wd - .06, wd * .56 - .06, 'screen' if k else 'screen_w')
        for j in range(4): plate_decal(b, x - wd * .15, -.15, 1.0 + wd * .45 - j * .07, wd * .5 - j * .05, .02, 'screen_dk')
    b.box(-.05, yc - .15, .77, .55, .18, .02, 'machine_dk'); plate_decal(b, -.05, yc - .15, .792, .5, .13, 'machine_hi', (0, 0, 1))
    for k in range(4): b.box(.85, yc + .1, .77 + k * .045, .32, .24, .04, 'book%d' % (k * 3 % 12))       # a stack of books
    with b.at((-.85, yc - .1, .772), rz=.3):                                     # an open book
        b.box(-.13, 0, 0, .25, .3, .02, 'paper'); b.box(.13, 0, 0, .25, .3, .02, 'paper')
    b.cyl((.55, yc - .25, .77), (.55, yc - .25, .88), .045, .045, 10, 'pot', cap1='rust_dark' if 'rust_dark' in kit.MATS else 'wood')   # a mug
    lx, ly = -1.0, yc + .25                                                       # the desk lamp
    b.cyl((lx, ly, .77), (lx, ly, .8), .09, .09, 10, 'machine_dk')
    with b.at((lx, ly, .8), ry=math.radians(20)):
        b.box(0, 0, 0, .03, .03, .5, 'brass')
    lathe_z(b, lx + .2, ly - .05, 1.12, [(0, .14), (.12, .05), (.16, .03)], 10, 'brass', cap0='shade')
    lt(b, lights, (lx + .2, ly - .1, 1.0), kit.PALETTE['warm'], 30, .2)
    # the chair, its back to the camera
    cy = yc - .85
    for k in range(5):
        with b.at((0, cy, 0), rz=k * 2 * pi / 5): b.box(.17, 0, .02, .34, .05, .05, 'machine_dk')
    b.cyl((0, cy, .05), (0, cy, .45), .03, .03, 8, 'machine_hi')
    b.box(0, cy, .45, .5, .5, .1, 'fabric', chamfer=.04)
    b.box(0, cy - .24, .55, .48, .08, .6, 'fabric', chamfer=.04)
    for e in (-1, 1): b.box(e * .27, cy, .6, .05, .35, .05, 'machine_dk')

def scanner(b, lights, rnd):
    """The sample scanner (replaces the old hologram cone): a lit pedestal, a glass bell over a glowing alien sample, a scanning ring."""
    lathe_z(b, 0, 0, 0, [(0, .32), (.08, .3), (.12, .16), (.8, .14), (.86, .3), (.95, .32)], 10, ['machine_dk', 'machine_dk', 'coll', 'coll', 'machine'], cap1='holo')
    lathe_z(b, 0, 0, .96, [(0, .25), (.3, .25), (.42, .22), (.5, .15), (.54, 0.0)], 14, 'glass')
    b.ico(1, .08, lambda c, n, i: 'sample', jitter=.3, seed=7, scale=(.7, .7, 1.4), center=(0, 0, 1.12))
    b.ring(circle(.33, 16), circle(.3, 16), 1.1, 1.13, 'led_c')
    for e in (-1, 1): b.box(e * .315, 0, .95, .03, .05, .2, 'machine_hi')
    for _ in range(10):
        b.ico(0, rnd.uniform(.006, .012), lambda c, n, i: 'holo', center=(rnd.uniform(-.15, .15), rnd.uniform(-.15, .15), rnd.uniform(1.0, 1.4)))
    lt(b, lights, (0, -.2, 1.2), kit.PALETTE['lilac'], 10, .2)

def specimen(b, lights, rnd):
    """The specimen tube: a tall glass tube of green liquid with a creature floating in it, tubes to the ceiling, a console."""
    r, h = .5, 2.3
    b.prism(hexagon(.75, 0, 0, pi / 6), 0, .3, 'machine_dk', top='machine')
    lathe_z(b, 0, 0, .3, [(0, r), (h, r)], 14, 'glass')
    lathe_z(b, 0, 0, .31, [(0, r * .92), (h * .85, r * .92)], 14, 'spec_liq', cap1='spec_liq')
    band(b, 0, 0, .3, r, .12, 'machine_hi'); band(b, 0, 0, .3 + h - .12, r, .14, 'machine_hi')
    lathe_z(b, 0, 0, .3 + h, [(0, r * 1.05), (.1, r * 1.05), (.25, r * .4)], 14, 'machine', cap1='machine_dk')
    b.ico(1, .2, lambda c, n, i: 'creature' if i % 3 else 'creature2', jitter=.25, seed=5, scale=(1, .9, .8), center=(0, 0, 1.55))
    for k in range(4):
        a = k * pi / 2 + .4
        b.cyl((.12 * math.cos(a), .12 * math.sin(a), 1.45), (.3 * math.cos(a), .3 * math.sin(a), .8), .04, .012, 5, 'creature2')
    bubbles(b, rnd, 0, 0, .45, .3 + h * .8, r * .7, 18)
    for k in range(3):
        a = k * 2 * pi / 3
        b.pipe([(.2 * math.cos(a), .2 * math.sin(a), .3 + h + .2), (.2 * math.cos(a), .2 * math.sin(a), 4.9)], .04, 'rubber', 6)
    b.box(.0, -.95, 0, .5, .4, 1.0, 'machine', top='machine_dk', chamfer=.03)
    with b.at((0, -.95, 1.0), rx=math.radians(-30)): plate_decal(b, 0, 0, .002, .4, .26, 'screen_g', (0, 0, 1))
    lt(b, lights, (0, -.3, 1.4), kit.PALETTE['mint'], 40, .4)

def bookcase(b, rnd, w=2.0, h=2.6, shelves=5, art=True):
    """Decor: a full-height bookcase (local: against a wall at y 0, faces -y), coloured books, a few alien finds."""
    d = .4
    for e in (-1, 1): b.box(e * (w / 2 - .03), -d / 2, 0, .06, d, h, 'wood')
    b.box(0, -.02, 0, w, .04, h, 'wood_lt')
    b.box(0, -d / 2, h, w + .04, d + .02, .06, 'wood')
    for k in range(shelves + 1):
        z = .08 + k * (h - .14) / shelves
        b.box(0, -d / 2, z - .03, w - .06, d - .02, .03, 'wood')
        if k == shelves: break
        x = -w / 2 + .08
        top = (h - .14) / shelves - .06
        while x < w / 2 - .1:
            if art and rnd.random() < .05:                                   # an alien find instead of books
                m = rnd.choice(['sample', 'pot', 'creature2'])
                b.ico(0 if m != 'pot' else 1, .07, lambda c, n, i, m=m: m, jitter=.2, seed=rnd.randint(1, 99), center=(x + .1, -d / 2, z + .08))
                x += .24; continue
            if rnd.random() < .06: x += rnd.uniform(.08, .2); continue
            bw, bh = rnd.uniform(.03, .065), rnd.uniform(.6, 1.0) * top
            if rnd.random() < .08 and x > -w / 2 + .3:                       # a leaning book
                with b.at((x + bh * .25, -d / 2 + .02, z), ry=math.radians(-20)): b.box(0, 0, 0, bw, d * .7, bh, 'book%d' % rnd.randrange(12))
                x += bh * .45; continue
            b.box(x + bw / 2, -d / 2 + .02, z, bw, d * rnd.uniform(.6, .8), bh, 'book%d' % rnd.randrange(12))
            x += bw + .004

def ladder(b, h=2.6):
    for e in (-1, 1): b.box(e * .22, -.6, 0, .05, .05, h, 'wood')
    for k in range(7): b.box(0, -.6, .3 + k * .33, .44, .04, .03, 'brass')

def servers(b, lights, rnd, n=2):
    """Decor: the server closet (local: against a wall at y 0, faces -y), racks of blinking lights behind a glass wall."""
    for k in range(n):
        x = (k - (n - 1) / 2) * .7
        b.box(x, -.45, 0, .64, .9, 2.0, 'black', top='machine_dk')
        plate_decal(b, x, -.905, 1.0, .56, 1.85, 'machine_dk')
        for r in range(14):
            for c in range(3):
                if rnd.random() < .7: plate_decal(b, x - .18 + c * .18, -.91, .2 + r * .12, .05, .02, rnd.choice(['led_g', 'led_c', 'led_g', 'led_a', 'pip_off']))
    b.box(0, -.45, 2.4, n * .7, .3, .06, 'machine_dk')
    for k in range(5): b.box(-n * .3 + k * n * .15, -.45, 2.0, .04, .04, .4, 'rubber')
    lt(b, lights, (0, -1.1, 1.2), kit.PALETTE['cyan'], 8, .3)

def armchair(b):
    b.box(0, 0, 0, .9, .85, .42, 'fabric2', chamfer=.08)
    b.box(0, .32, .42, .9, .22, .55, 'fabric2', chamfer=.08)
    for e in (-1, 1): b.box(e * .38, 0, .42, .16, .8, .22, 'fabric2', chamfer=.06)
    b.box(0, -.05, .42, .6, .6, .1, 'fabric', chamfer=.05)

def floor_lamp(b, lights):
    b.cyl((0, 0, 0), (0, 0, .04), .18, .18, 10, 'machine_dk')
    b.cyl((0, 0, .04), (0, 0, 1.5), .02, .02, 6, 'brass')
    lathe_z(b, 0, 0, 1.4, [(0, .24), (.3, .14)], 12, 'shade', cap0='bulb', cap1='shade')
    lt(b, lights, (0, 0, 1.3), kit.PALETTE['warm'], 45, .2)

def plant(b, rnd, s=1.0):
    lathe_z(b, 0, 0, 0, [(0, .16 * s), (.38 * s, .22 * s)], 6, 'pot', cap1='rubber')
    for k in range(11):
        a = k * 2 * pi / 11 + rnd.uniform(-.25, .25); t = rnd.uniform(.35, .75)
        L = rnd.uniform(.45, .8) * s
        b.cyl((0, 0, .36 * s), (L * t * math.cos(a), L * t * math.sin(a), .36 * s + L), .05 * s, .004, 4, 'leaf' if k % 3 else 'leaf2')

def reading_corner(b, lights, rnd):
    """Decor (local: faces -y, the wall at +y): rug, armchair, side table and mug, floor lamp, plant."""
    b.box(0, -.6, 0, 2.6, 1.9, .012, 'rug')
    for (x, y, w, d) in ((0, -1.5, 2.6, .08), (0, .3, 2.6, .08), (-1.26, -.6, .08, 1.9), (1.26, -.6, .08, 1.9)):
        b.box(x, y, .012, w, d, .004, 'rug_edge')
    with b.at((-.3, -.4, .016), rz=math.radians(-25)): armchair(b)
    b.cyl((.45, -.4, .016), (.45, -.4, .55), .22, .22, 12, 'wood', cap1='wood_lt')
    b.cyl((.45, -.45, .55), (.45, -.45, .65), .04, .04, 8, 'pot')
    for k in range(2): b.box(.5, -.3, .55 + k * .04, .22, .16, .04, 'book%d' % (k + 4))
    with b.at((-1.05, .05, 0)): floor_lamp(b, lights)
    with b.at((1.0, .05, 0)): plant(b, rnd, 1.3)

def star_chart(b, w=1.6, h=1.0, z=1.6):
    b.box(0, -.02, z - h / 2, w, .04, h, 'wood')
    plate_decal(b, 0, -.044, z, w - .1, h - .1, 'chart')
    rnd = random.Random(4)
    for _ in range(18): plate_decal(b, rnd.uniform(-w / 2 + .1, w / 2 - .1), -.048, z + rnd.uniform(-h / 2 + .1, h / 2 - .1), .025, .025, rnd.choice(['led_c', 'led_a', 'paper']))

def sconce(b, lights, col='warm'):
    b.box(0, -.06, 0, .16, .12, .26, 'brass'); plate_decal(b, 0, -.125, .13, .1, .18, 'shade')
    lt(b, lights, (0, -.3, .2), kit.PALETTE[col], 18, .1)

# ---------------------------------------------------------------- gas decor
def bottle_rack(b, rnd):
    b.box(0, -.25, 0, 1.0, .5, .06, 'machine_dk')
    b.box(0, -.04, 0, 1.0, .06, 1.3, 'machine_dk')
    for k in range(4):
        x = -.36 + k * .24
        lathe_z(b, x, -.25, .06, [(0, .1), (1.1, .1), (1.2, .06), (1.28, .03)], 10, rnd.choice(['coll', 'machine', 'hazard', 'part_b']), cap1='machine_hi')
    b.box(0, -.4, .9, 1.0, .03, .05, 'hazard')

def cryo_cart(b, lights, rnd):
    """Decor: a cart with small dewar flasks and a hose, for carrying a sample of liquid gas."""
    b.box(0, 0, .15, 1.0, .6, .04, 'machine_dk'); b.box(0, 0, .7, 1.0, .6, .04, 'machine')
    for ex in (-1, 1):
        for ey in (-1, 1):
            b.box(ex * .46, ey * .26, .05, .04, .04, .7, 'machine_hi'); b.cyl((ex * .46, ey * .26, 0), (ex * .46, ey * .26, .1), .05, .05, 8, 'rubber')
    for k, g in enumerate(GAS[:3]):
        x = -.3 + k * .3
        lathe_z(b, x, 0, .74, [(0, .1), (.3, .1), (.36, .06), (.4, .04)], 10, 'machine_hi', cap1='machine_dk')
        band(b, x, 0, .84, .1, .05, 'lit_' + g, 10)
    b.box(0, .27, .74, 1.0, .04, .3, 'machine_dk')
    b.ring(circle(.18, 10, 0, 0), circle(.15, 10, 0, 0), .19, .25, 'rubber')

def wall_gauges(b, n=3):
    for k in range(n):
        x = (k - (n - 1) / 2) * .35
        b.cyl((x, -.01, 1.8), (x, -.06, 1.8), .12, .12, 12, 'machine_hi', cap1='paper')
        with b.at((x, -.065, 1.8), ry=.7 + k): b.box(0, 0, 0, .015, .004, .09, 'led_r')

# ---------------------------------------------------------------- the room
class V:
    """One variant: the room's size, where each block sits, its style and its light."""
    def __init__(s, **k): s.__dict__.update(k)

def room(b, v, rnd):
    W, D, H = v.W, v.D, v.H
    xs = v.zones                                                   # [(x0, x1, zone)] left to right
    for x0, x1, z in xs:
        zh = v.raise_.get(z, 0)
        b.box((x0 + x1) / 2, 0, -.2, x1 - x0, D, .2 + zh, 'floor_' + z)
        step = .5 if z == 'res' else 1.2
        n = int((x1 - x0) / step)
        for k in range(1, n):
            decal_rect(b, (x0 + k * (x1 - x0) / n, 0, zh + .002), (.015 if z == 'res' else .02, D), (0, 0, 1), 'seam')
        if z != 'res':
            for k in range(1, int(D / 1.2)): decal_rect(b, ((x0 + x1) / 2, -D / 2 + k * D / int(D / 1.2), zh + .002), (x1 - x0, .02), (0, 0, 1), 'seam')
        # the back wall and the side walls of this block
        b.box((x0 + x1) / 2, D / 2 + .15, -.2, x1 - x0, .3, H + .2, 'wall_' + z, top='beam')
        for k in range(int((x1 - x0) / 1.5)):
            px = x0 + (k + .5) * (x1 - x0) / int((x1 - x0) / 1.5)
            decal_rect(b, (px, D / 2 - .004, zh + 2.2), ((x1 - x0) / int((x1 - x0) / 1.5) - .12, 3.0), (0, -1, 0), 'panel' if z != 'res' else 'wood')
        decal_rect(b, ((x0 + x1) / 2, D / 2 - .008, zh + .1), (x1 - x0, .2), (0, -1, 0), 'skirt')
        decal_rect(b, ((x0 + x1) / 2, D / 2 - .012, zh + .03), (x1 - x0, .04), (0, -1, 0), 'line_' + z)
    for e, x in ((-1, -W / 2), (1, W / 2)):
        z = xs[0][2] if e < 0 else xs[-1][2]
        b.box(x + e * .15, 0, -.2, .3, D + .6, H + .2, 'wall_' + z, top='beam')
        decal_rect(b, (x - e * .004, 0, v.raise_.get(z, 0) + .1), (D, .2), (-e, 0, 0), 'skirt')
        decal_rect(b, (x - e * .008, 0, v.raise_.get(z, 0) + .03), (D, .04), (-e, 0, 0), 'line_' + z)
    b.box(0, D / 2 - .45, H - .3, W, .9, .3, 'soffit', top='beam')                  # the ceiling edge the ducts go into
    if v.layout == 'left': b.box(-W / 2 + .45, -.45, H - .3, .9, D - .9, .3, 'soffit', top='beam')
    # the seams between the blocks
    for (x0, x1, z0), (_, _, z1) in zip(xs, xs[1:]):
        x = x1
        if v.sep in ('floor', 'pillars', 'arches', 'glass', 'half', 'planters', 'ring'):
            decal_rect(b, (x, 0, max(v.raise_.get(z0, 0), v.raise_.get(z1, 0)) + .004), (.08, D), (0, 0, 1), 'line_' + (z1 if z1 != 'craft' else z0))
        if v.sep == 'pillars':
            b.box(x, D / 2 - .3, 0, .5, .6, H, 'beam', chamfer=.06)
            decal_rect(b, (x, D / 2 - .604, 2.0), (.06, 3.0), (0, -1, 0), 'line_' + (z1 if z1 != 'craft' else z0))
            b.box(x, D / 2 - 1.6, H - .55, .4, 3.2, .35, 'beam')
        elif v.sep == 'arches':
            for y in (D / 2 - .3, D / 2 - 3.3):
                b.box(x, y, 0, .35, .35, H - .4, 'beam', chamfer=.05)
            b.box(x, D / 2 - 1.8, H - .5, .35, 3.4, .3, 'beam')
            for y in (D / 2 - 1.0, D / 2 - 2.2): b.box(x, y, H - .5, .2, .2, .3, 'brass')
        elif v.sep == 'half':
            b.box(x, D / 2 - 1.6, 0, .25, 3.2, 1.1, 'wall_' + z1, top='beam')
            b.box(x, D / 2 - 1.6, 1.1, .06, 3.2, 1.3, 'glass')
            b.box(x, D / 2 - 1.6, 2.4, .1, 3.2, .06, 'beam')
        elif v.sep == 'glass':
            b.box(x, D / 2 - 1.75, 0, .08, 3.5, 2.6, 'glass_tint')
            for y in (D / 2 - .02, D / 2 - 1.75, D / 2 - 3.48): b.box(x, y, 0, .1, .06, 2.65, 'beam')
            b.box(x, D / 2 - 1.75, 2.6, .1, 3.5, .06, 'beam')
        elif v.sep == 'planters':
            b.box(x, D / 2 - 2.0, 0, .5, 3.6, .55, 'wood', top='rubber')
            for k in range(4):
                with b.at((x, D / 2 - .6 - k * .9, .5)): plant(b, rnd, .9)
    if v.sep == 'platform':                                                         # steps up to the research block
        x = [x1 for x0, x1, z in xs if z == 'craft'][0]
        hz = v.raise_['res']
        for k in range(2): b.box(x - .3 + k * .3, 0, -.2, .3, D, .2 + hz * (k + 1) / 3, 'floor_res')
        for k in range(2): decal_rect(b, (x - .3 + k * .3 + .14, 0, hz * (k + 1) / 3 + .002), (.03, D), (0, 0, 1), 'line_res')
        for y in (-D / 2 + .2, D / 2 - 3.4):
            for k in range(3): b.box(x + .3, y + k * .9 if y > 0 else y + k * 1.2, hz, .05, .05, 1.0, 'brass')
        b.box(x + .3, D / 2 - 2.5, hz + 1.0, .06, 1.9, .05, 'brass'); b.box(x + .3, -D / 2 + 1.4, hz + 1.0, .06, 2.4, .05, 'brass')
    if v.sep == 'ring':
        cx, cy = v.craft_at[0], v.craft_at[1]
        b.ring(circle(2.7, 48, cx, cy), circle(2.6, 48, cx, cy), 0, .006, 'line_craft')
        b.ring(circle(2.4, 48, cx, cy), circle(2.36, 48, cx, cy), 0, .006, 'hazard')

def zone_of(v, name):
    return [(x0, x1) for x0, x1, z in v.zones if z == name][0]

def build_variant(v):
    sc = kit.scene()
    make_mats(v.mats)
    rnd = random.Random(v.seed)
    b, lights = B(), []
    room(b, v, rnd)
    W, D, H = v.W, v.D, v.H
    # GAS
    gx0, gx1 = zone_of(v, 'gas')
    outlets = []
    for k, g in enumerate(GAS):
        L, fill = v.levels[k], v.fills[k]
        x, y, rz, w = v.gas_at(k)
        with b.at((x, y, v.raise_.get('gas', 0)), rz=rz):
            if v.layout == 'arc':
                b.box(0, .15, 0, w + .25, .3, H - .4, 'wall_gas', top='beam')
                decal_rect(b, (0, -.004, 2.0), (w - .2, 2.6), (0, -1, 0), 'panel')
            depth = gas_stack(b, lights, rnd, g, L, fill, v.tank, v.housing, w, H - v.raise_.get('gas', 0))
        outlets.append((g, x + math.sin(rz) * (depth + .2), y - math.cos(rz) * (depth + .2)))
    # floor pipes from every stack to the crafter's back, one band of its gas colour each
    cx, cy, crz = v.craft_at
    for k, (g, ox, oy) in enumerate(outlets):
        hx, hy = cx - 1.2 + k * .2, cy + 1.0 + .05
        mid = (ox, hy + .35 + k * .12) if abs(oy - hy) > .3 else (ox, oy)
        pts = [(ox, oy, .06), (mid[0], mid[1], .06), (hx, mid[1], .06), (hx, hy, .06)]
        pts = [p for i, p in enumerate(pts) if i == 0 or (Vector(p) - Vector(pts[i - 1])).length > .03]
        b.pipe(pts, .045, 'pipe', 6)
        for p, q in zip(pts, pts[1:]):
            m = (Vector(p) + Vector(q)) / 2
            if (Vector(q) - Vector(p)).length > .8:
                d = (Vector(q) - Vector(p)).normalized() * .08
                b.cyl(tuple(m - d), tuple(m + d), .055, .055, 8, 'lit_' + g)
    gx0, gx1 = zone_of(v, 'gas')
    if v.layout != 'left':
        cxm, cym = (gx0 + gx1) / 2, -D / 2 + 1.6
        for (x, y, w_, d_) in ((cxm, cym + .9, gx1 - gx0 - 1.2, .08), (cxm, cym - .9, gx1 - gx0 - 1.2, .08)):
            decal_rect(b, (x, y, .004), (w_, d_), (0, 0, 1), 'hazard')
        with b.at((gx1 - 1.4, -D / 2 + 1.5, 0), rz=-.25): cryo_cart(b, lights, rnd)
    else:
        with b.at((gx1 - .2, -D / 2 + 1.4, 0), rz=.3): cryo_cart(b, lights, rnd)
    for (dx, dy, rz, what) in v.gas_decor:
        with b.at((dx, dy, v.raise_.get('gas', 0)), rz=rz):
            if what == 'bottles': bottle_rack(b, rnd)
            elif what == 'gauges': wall_gauges(b)
    # CRAFT
    if v.craft_feat == 'dais':
        b.prism(hexagon(2.3, cx, cy, pi / 6), 0, .18, 'machine_dk', top='floor_craft')
        b.ring(hexagon(2.3, cx, cy, pi / 6), hexagon(2.18, cx, cy, pi / 6), .18, .186, 'hazard')
    if v.craft_feat == 'gantry':
        for e in (-1, 1):
            b.box(cx + e * 2.1, cy + .2, 0, .22, .22, 3.6, 'hazard', chamfer=.03)
            b.box(cx + e * 2.1, cy + .2, 0, .5, .5, .1, 'machine_dk')
        b.box(cx, cy + .2, 3.6, 4.44, .3, .3, 'hazard', chamfer=.03)
        b.box(cx - .6, cy + .2, 3.35, .4, .5, .25, 'machine_dk')
        b.cyl((cx - .6, cy + .2, 3.35), (cx - .6, cy + .2, 2.4), .012, .012, 4, 'black')
        b.box(cx - .6, cy + .2, 2.25, .16, .1, .15, 'machine_hi')
    zc = .18 if v.craft_feat == 'dais' else 0
    with b.at((cx, cy, zc), rz=crz), mark(b, 'crafter'): crafter(b, lights, rnd)
    for (x, y, rz, what) in v.craft_parts:
        with b.at((x, y, 0), rz=rz):
            if what == 'rack':
                with mark(b, 'rack'): queue_rack(b)
            elif what == 'store':
                with mark(b, 'store'): cell_store(b, lights)
            elif what == 'tools': tool_wall(b, rnd, 2.4)
            elif what == 'stool':
                b.cyl((0, 0, 0), (0, 0, .62), .04, .04, 6, 'machine_dk'); b.cyl((0, 0, .62), (0, 0, .68), .2, .2, 10, 'fabric')
            elif what == 'cart':
                b.box(0, 0, .15, .9, .6, .04, 'machine_dk'); b.box(0, 0, .55, .9, .6, .04, 'machine_dk')
                for ex in (-1, 1):
                    for ey in (-1, 1): b.box(ex * .42, ey * .27, .05, .04, .04, .55, 'machine_hi')
                b.box(-.15, 0, .59, .4, .35, .3, 'hazard', chamfer=.03); b.box(.25, 0, .19, .35, .4, .25, 'part_o', chamfer=.03)
    # RESEARCH
    rz0 = v.raise_.get('res', 0)
    for (x, y, rz, what) in v.res_parts:
        with b.at((x, y, rz0), rz=rz):
            if what in ('desk', 'scanner', 'specimen'):
                with mark(b, what): {'desk': desk, 'scanner': scanner, 'specimen': specimen}[what](b, lights, rnd)
            elif what.startswith('books'): bookcase(b, rnd, float(what.split(':')[1]) if ':' in what else 2.0, 2.8)
            elif what == 'ladder': ladder(b, 2.7)
            elif what == 'servers': servers(b, lights, rnd)
            elif what == 'corner': reading_corner(b, lights, rnd)
            elif what == 'chart': star_chart(b)
            elif what.startswith('sconce'): sconce(b, lights, what.split(':')[1] if ':' in what else 'warm')
            elif what == 'plant': plant(b, rnd, 1.2)
            elif what == 'glasswall':
                b.box(0, 0, 0, .06, 2.6, 2.6, 'glass'); b.box(0, 0, 2.6, .1, 2.6, .06, 'beam')
                for yy in (-1.3, 1.3): b.box(0, yy, 0, .1, .06, 2.65, 'beam')
    # dust in the warm light
    for _ in range(v.dust):
        x0, x1 = zone_of(v, 'res')
        b.ico(0, rnd.uniform(.008, .018), lambda c, n, i: 'dust', center=(rnd.uniform(x0, x1), rnd.uniform(-D / 2, D / 2), rnd.uniform(.6, 3.2)))
    ob = b.build('lab_r4_%02d' % v.n)
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    # light: soft area lights per block (no shadows anywhere), point lights at lamps, tanks and screens, an ambient that the camera never sees
    for (x0, x1, z) in v.zones:
        col, e = v.light[z]
        l = bpy.data.lights.new('area_' + z, 'AREA'); l.shape = 'RECTANGLE'; l.size, l.size_y = (x1 - x0) * .9, D * .8
        l.energy, l.color, l.use_shadow = e, kit.lin(colour(col)), False
        o = bpy.data.objects.new('area_' + z, l); sc.collection.objects.link(o); o.location = ((x0 + x1) / 2, D * .12, H + .6)
    for k, (p, c, e, r) in enumerate(lights):
        l = bpy.data.lights.new('pt%d' % k, 'POINT'); l.energy, l.color, l.use_shadow, l.shadow_soft_size = e * v.lamp_gain, kit.lin(colour(c)), False, r
        o = bpy.data.objects.new('pt%d' % k, l); sc.collection.objects.link(o); o.location = p
    return ob, tris

def setup_render(v, res=(1600, 900)):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.eevee.taa_render_samples = 48
    sc.eevee.use_shadows = False
    sc.eevee.use_raytracing = True
    sc.eevee.use_fast_gi = True
    for vt, look in (('AgX', 'AgX - Medium High Contrast'), ('Standard', 'None')):
        try:
            sc.view_settings.view_transform = vt
            try: sc.view_settings.look = look
            except Exception: pass
            break
        except Exception: pass
    sc.view_settings.exposure = v.exposure
    w = bpy.data.worlds.new('w'); sc.world = w
    nt = w.node_tree; nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputWorld'); mix = nt.nodes.new('ShaderNodeMixShader'); lp = nt.nodes.new('ShaderNodeLightPath')
    amb = nt.nodes.new('ShaderNodeBackground'); blk = nt.nodes.new('ShaderNodeBackground')
    amb.inputs[0].default_value = (*kit.lin(colour(v.ambient[0])), 1); amb.inputs[1].default_value = v.ambient[1]
    blk.inputs[0].default_value = (*kit.lin(kit.SPACE), 1); blk.inputs[1].default_value = 1
    nt.links.new(lp.outputs['Is Camera Ray'], mix.inputs[0]); nt.links.new(amb.outputs[0], mix.inputs[1]); nt.links.new(blk.outputs[0], mix.inputs[2])
    nt.links.new(mix.outputs[0], out.inputs[0])
    sc.render.image_settings.file_format = 'WEBP'
    sc.render.image_settings.quality = 86
    sc.render.film_transparent = False

def camera(v, tilt=50.0, aim=None, pts=None, margin=.02):
    """The Lab screen's camera: from the south, `tilt` degrees from straight down, 40 degree vertical field, moved back until the room fits."""
    from bpy_extras.object_utils import world_to_camera_view
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(40); cam.data.clip_end = 200
    t = math.radians(tilt)
    d = Vector((0, -math.sin(t), math.cos(t)))
    aim = Vector(aim or (0, .3, 1.0))
    pts = pts or [Vector((x, y, z)) for x in (-v.W / 2 - .3, v.W / 2 + .3) for y in (-v.D / 2, v.D / 2 + .3) for z in (0, v.H)]
    cam.rotation_euler = (t, 0, 0)
    lo, hi = 2.0, 80.0
    for _ in range(40):
        mid = (lo + hi) / 2
        cam.location = aim + d * mid
        bpy.context.view_layer.update()
        ok = all(margin <= c.x <= 1 - margin and margin <= c.y <= 1 - margin for c in (world_to_camera_view(sc, cam, p) for p in pts))
        if ok: hi = mid
        else: lo = mid
    cam.location = aim + d * hi
    bpy.context.view_layer.update()
    ys = [world_to_camera_view(sc, cam, p).y for p in pts]                       # centre the room in the frame, then fit again
    off = ((max(ys) + min(ys)) / 2 - .5)
    aim = aim + Vector((0, math.cos(t), math.sin(t))) * 0 + (cam.matrix_world.to_3x3() @ Vector((0, 1, 0))) * off * 2 * hi * math.tan(math.radians(20))
    lo, hi = 2.0, 80.0
    for _ in range(40):
        mid = (lo + hi) / 2
        cam.location = aim + d * mid
        bpy.context.view_layer.update()
        ok = all(margin <= c.x <= 1 - margin and margin <= c.y <= 1 - margin for c in (world_to_camera_view(sc, cam, p) for p in pts))
        if ok: hi = mid
        else: lo = mid
    cam.location = aim + d * hi
    return cam

# ---------------------------------------------------------------- the ten variants
def stack_w(L):
    """The width one gas needs at level L: two tanks side by side at most (more go in a second row)."""
    n, r = tank_n(L), tank_rh(L)[0]
    return max(1.25, min(n, 2) * (2 * r + .14) + .12)

def make(n, name, idea, D=8.0, H=4.6, layout='back', sep='pillars', tank='cyl', housing='box', levels=(7, 5, 3, 1),
         fills=(.8, .55, .4, .2), mats=None, light=None, ambient=('warm', .35), exposure=0.0, lamp_gain=1.0, raise_=None, dust=30,
         craft_w=4.8, res_w=5.6, res='A', craft_feat=None, seed=1):
    v = V(craft_feat=craft_feat, n=n, name=name, idea=idea, D=D, H=H, layout=layout, sep=sep, tank=tank, housing=housing, levels=levels, fills=fills,
          mats=mats or {}, ambient=ambient, exposure=exposure, lamp_gain=lamp_gain, raise_=raise_ or {}, dust=dust, seed=seed)
    v.light = {'gas': ('frost', 500), 'craft': ('white', 650), 'res': ('warm', 750)}
    v.light.update(light or {})
    ws = [stack_w(L) for L in levels]
    G = sum(ws) + .4 if layout != 'left' else 3.4
    if layout == 'arc': G += 1.2
    W = v.W = G + craft_w + res_w
    x0 = -W / 2
    v.zones = zones = [(x0, x0 + G, 'gas'), (x0 + G, x0 + G + craft_w, 'craft'), (x0 + G + craft_w, W / 2, 'res')]
    gx0, gx1 = zones[0][0], zones[0][1]
    cx0, cx1 = zones[1][0], zones[1][1]; cm = (cx0 + cx1) / 2
    rx0, rx1 = zones[2][0], zones[2][1]
    edges = [sum(ws[:k]) for k in range(5)]
    if layout == 'back':
        v.gas_at = lambda k: (gx0 + .2 + edges[k] + ws[k] / 2, D / 2, 0.0, ws[k])
        v.gas_decor = [(-W / 2, -2.4, pi / 2, 'bottles'), (-W / 2, -.6, pi / 2, 'gauges')]
    elif layout == 'left':
        v.gas_at = lambda k: (-W / 2, D / 2 - .4 - edges[k] - ws[k] / 2, pi / 2, ws[k])
        v.gas_decor = [(gx1 - .2, D / 2, 0.0, 'gauges'), (gx1 + .3, D / 2, 0.0, 'bottles')]
    elif layout == 'arc':
        c = Vector((cm, -6.0))
        R = 9.6
        def at(k):
            a = math.radians(160 - (edges[k] + ws[k] / 2) / R * 180 / pi * 1.0)
            p = c + Vector((math.cos(a), math.sin(a))) * R
            f = (c - p).normalized()
            return (p.x, p.y, math.atan2(f.x, -f.y), ws[k])
        v.gas_at = at
        v.gas_decor = [(-W / 2, -2.6, pi / 2, 'bottles')]
    v.craft_at = (cm, .3, 0.0)
    v.craft_parts = [(cx0 + .7, D / 2, 0.0, 'rack'), (cm, D / 2, 0.0, 'tools'), (cx1 - .75, D / 2, 0.0, 'store'),
                     (cm + 1.1, -1.3, 0.0, 'stool'), (cx0 + .9, -2.6, .3, 'cart')]
    if res == 'A':        # desk on the back wall, library down the right wall, server closet and reading corner at the front
        v.res_parts = [(rx0 + 1.45, D / 2, 0.0, 'desk'), (rx0 + 3.05, D / 2 - .9, 0.0, 'scanner'), (W / 2 - 1.0, D / 2 - 1.0, 0.0, 'specimen'),
                       (W / 2, 1.1, -pi / 2, 'books:2.0'), (W / 2, -.95, -pi / 2, 'books:2.0'), (W / 2, -1.25, -pi / 2, 'ladder'),
                       (W / 2, -D / 2 + 1.2, -pi / 2, 'servers'), (W / 2 - 1.75, -D / 2 + 1.25, 0.0, 'glasswall'),
                       (rx0 + 1.9, -1.9, 0.0, 'corner'), (rx0 + 3.3, D / 2, 0.0, 'chart'), (rx0 + .2, D / 2, 0.0, 'sconce'), (rx0 + 2.65, D / 2, 0.0, 'plant')]
    elif res == 'B':      # the library is the back wall; the desk stands free in front of it, the specimen tube in the corner
        v.res_parts = [(rx0 + 1.15, D / 2, 0.0, 'books:2.1'), (rx0 + 3.3, D / 2, 0.0, 'books:2.1'), (rx0 + 2.1, D / 2, 0.0, 'ladder'),
                       (W / 2 - .95, D / 2 - 1.0, 0.0, 'specimen'), (rx0 + 2.2, 1.6, 0.0, 'desk'), (rx0 + 4.0, 1.2, 0.0, 'scanner'),
                       (W / 2, -D / 2 + 1.2, -pi / 2, 'servers'), (W / 2 - 1.75, -D / 2 + 1.25, 0.0, 'glasswall'),
                       (rx0 + 1.8, -1.9, 0.0, 'corner'), (W / 2, .6, -pi / 2, 'chart'), (W / 2, -.6, -pi / 2, 'sconce'), (W / 2 - .5, 2.2, 0.0, 'plant')]
    else:                 # 'C': a study: the desk on the right wall, books on the back wall, the specimen tube stands out in the room
        v.res_parts = [(rx0 + 1.1, D / 2, 0.0, 'books:2.0'), (rx0 + 3.15, D / 2, 0.0, 'books:2.0'), (W / 2 - .75, D / 2, 0.0, 'servers'),
                       (W / 2, 1.2, -pi / 2, 'desk'), (W / 2 - .9, -.4, 0.0, 'scanner'), (rx0 + 1.6, .8, 0.0, 'specimen'),
                       (rx0 + 2.3, -2.2, 0.0, 'corner'), (W / 2, 2.8, -pi / 2, 'chart'), (W / 2, -1.6, -pi / 2, 'sconce'), (W / 2 - .5, -3.4, 0.0, 'plant')]
    return v

def VARIANTS():
    out = []
    out.append(make(1, 'Warm workshop', 'the baseline: three blocks along the back wall split by steel pillars; cool gas, white craft, amber research; glass cylinders, box compressors with fans'))
    out.append(make(2, 'Cryo and hearth', 'temperature tells the blocks apart: a blue cryo bay of glass spheres behind glass walls, a hearth-warm study with a rust rug',
                    sep='glass', tank='sphere', housing='drum', levels=(5, 4, 2, 1), seed=2, res='B', craft_feat=None,
                    mats={'wall_gas': ('navy', 0, 0, .8), 'floor_gas': ('navy', 0, .5, .35), 'line_gas': ('cyan', 2.0), 'wall_res': ('umber', 0, 0, .85),
                          'rug': ('rust_dark', 0, 0, 1), 'rug_edge': ('sand', 0, 0, 1), 'fabric': ('moss', 0, 0, .95), 'fabric2': ('rust', 0, 0, .95), 'coll': ('steel', 0, .5, .35)},
                    light={'gas': ('cyan', 420), 'res': ('amber', 800)}, ambient=('violet_light', .35)))
    out.append(make(3, 'Three bays', 'each block in its own bay: half walls with glass, the back wall painted per block (teal, grey, violet); pill tanks, hexagonal collectors',
                    sep='half', tank='pill', housing='hex', levels=(6, 4, 3, 2), seed=3, res='C', craft_feat='dais',
                    mats={'wall_gas': ('teal', 0, 0, .8), 'wall_craft': ('plate', 0, 0, .8), 'wall_res': ('violet_light', 0, 0, .85), 'floor_res': ('violet', 0, 0, .8),
                          'rug': ('teal', 0, 0, 1), 'fabric2': ('violet_light', 0, 0, .95), 'line_res': ('lilac', 1.4)},
                    light={'res': ('warm', 650)}))
    out.append(make(4, 'Research loft', 'the gas wall runs down the left side, the crafter stands in the middle, research sits up two steps on a wooden platform with a brass rail',
                    layout='left', sep='platform', tank='cyl', housing='drum', levels=(8, 6, 3, 1), raise_={'res': .45}, seed=4, res='A', craft_feat='gantry',
                    mats={'floor_res': ('sand', 0, 0, .6), 'wall_res': ('umber', 0, 0, .85)}))
    out.append(make(5, 'Brass and copper', 'an old engine room made homely: copper collectors, brass pipes, arches of dark steel, squat dewars with a window band',
                    sep='arches', tank='dewar', housing='box', levels=(4, 3, 2, 1), seed=5, res='B', craft_feat='gantry',
                    mats={'coll': ('rust', 0, .85, .35), 'pipe': ('yellow', 0, .85, .3), 'machine': ('dune', 0, .3, .5), 'machine_dk': ('umber', 0, .2, .6),
                          'beam': ('rust_dark', 0, .5, .45), 'wall_gas': ('hull', 0, 0, .85), 'wall_craft': ('iron', 0, 0, .85), 'wall_res': ('umber', 0, 0, .85),
                          'floor_craft': ('umber', 0, 0, .75), 'panel': ('plate', 0, 0, .7), 'line_gas': ('amber', 1.2)},
                    light={'gas': ('warm', 420), 'craft': ('warm', 520), 'res': ('warm', 650)}, ambient=('warm', .3)))
    out.append(make(6, 'Greenhouse lab', 'living room in a steel box: planters split the blocks, green walls, hexagonal tanks under domed collectors, mint and warm light',
                    sep='planters', tank='hex', housing='dome', levels=(6, 5, 4, 2), seed=6, res='C', craft_feat=None,
                    mats={'wall_gas': ('teal', 0, 0, .85), 'wall_craft': ('moss', 0, 0, .85), 'wall_res': ('olive', 0, 0, .85), 'floor_res': ('umber', 0, 0, .7),
                          'coll': ('pale', 0, .2, .5), 'rug': ('moss', 0, 0, 1), 'fabric2': ('olive', 0, 0, .95)},
                    light={'gas': ('mint', 450), 'craft': ('pale', 600), 'res': ('warm', 700)}, ambient=('moss', .35)))
    out.append(make(7, 'Night shift', 'the room lit by its own work: the tanks, the screens and the desk lamp carry the light, the ceiling lights are low',
                    sep='floor', tank='cyl', housing='box',
                    levels=(9, 6, 4, 2), fills=(.9, .7, .5, .3), seed=7, res='A', craft_feat='dais', lamp_gain=2.2, exposure=.35,
                    light={'gas': ('navy', 120), 'craft': ('frost', 180), 'res': ('amber', 160)}, ambient=('navy', .25)))
    out.append(make(8, 'Clean white lab', 'a bright science room: pale walls and benches, glass partitions, pill tanks, hexagonal collectors, violet accents; one warm reading corner',
                    sep='glass', tank='pill', housing='hex', levels=(5, 5, 3, 1), seed=8, res='B', craft_feat=None,
                    mats={'wall_gas': ('pale', 0, 0, .7), 'wall_craft': ('pale', 0, 0, .7), 'wall_res': ('sand', 0, 0, .8), 'panel': ('white', 0, 0, .6),
                          'floor_gas': ('steel', 0, .3, .4), 'floor_craft': ('metal', 0, 0, .6), 'floor_res': ('dune', 0, 0, .6),
                          'machine': ('pale', 0, .1, .4), 'coll': ('white', 0, .1, .4), 'machine_dk': ('plate', 0, .2, .5), 'beam': ('steel', 0, .4, .4),
                          'line_gas': ('lilac', 1.4), 'line_craft': ('violet_light', 0), 'rug': ('violet_light', 0, 0, 1), 'skirt': ('steel', 0, .2, .5)},
                    light={'gas': ('white', 450), 'craft': ('white', 500), 'res': ('warm', 550)}, ambient=('pale', .3), exposure=-.2))
    out.append(make(9, 'Gas wall', 'an industrial column of the four gases down the left wall at their top levels, spheres on legs under heavy drums; a library alcove with the server closet',
                    layout='left', sep='pillars', tank='sphere', housing='drum', levels=(10, 7, 4, 1), fills=(.75, .6, .45, .3), seed=9, res='C', craft_feat='gantry',
                    mats={'wall_gas': ('iron', 0, 0, .8), 'floor_gas': ('hull', 0, .6, .35), 'coll': ('hull', 0, .5, .4), 'wall_res': ('umber', 0, 0, .85),
                          'fabric2': ('navy', 0, 0, .95), 'rug': ('rust_dark', 0, 0, 1)},
                    light={'gas': ('frost', 600)}))
    out.append(make(10, 'Amphitheatre', 'the blocks stand in an arc round a lit ring in the floor: gas stacks turned to face the crafter, research curving round the other side',
                    layout='arc', sep='ring', tank='cyl', housing='dome', levels=(6, 4, 2, 1), seed=10, res='B', craft_feat=None,
                    mats={'wall_gas': ('navy', 0, 0, .85), 'wall_res': ('rust_dark', 0, 0, .85), 'floor_craft': ('iron', 0, 0, .7), 'line_craft': ('cyan', 1.2)},
                    light={'gas': ('frost', 500), 'craft': ('white', 600), 'res': ('warm', 800)}))
    return out

def levels_picture(v, path, res=(1400, 700)):
    """Collector and tanks at levels 1, 5 and 10 side by side, in the variant's style."""
    sc = kit.scene()
    make_mats(v.mats)
    rnd = random.Random(1)
    b, lights = B(), []
    W, D, H = 9.0, 4.0, 4.6
    b.box(0, 0, -.2, W, D, .2, 'floor_gas')
    for k in range(1, 8): decal_rect(b, (-W / 2 + k * W / 8, 0, .002), (.02, D), (0, 0, 1), 'seam')
    b.box(0, D / 2 + .15, -.2, W, .3, H + .2, 'wall_gas', top='beam')
    for k in range(6): decal_rect(b, (-W / 2 + (k + .5) * W / 6, D / 2 - .004, 2.2), (W / 6 - .12, 3.0), (0, -1, 0), 'panel')
    decal_rect(b, (0, D / 2 - .008, .1), (W, .2), (0, -1, 0), 'skirt')
    b.box(0, D / 2 - .45, H - .3, W, .9, .3, 'soffit', top='beam')
    for k, (L, g) in enumerate(((1, 'hydrogen'), (5, 'helium'), (10, 'xenon'))):
        with b.at((-3.0 + k * 3.0, D / 2, 0)):
            gas_stack(b, lights, rnd, g, L, (.6, .6, .6)[k], v.tank, v.housing, 2.6, H)
    b.build('levels')
    vv = V(**{**v.__dict__}); vv.W, vv.D, vv.H = W, D, H
    for (x0, x1) in ((-4.5, -1.5), (-1.5, 1.5), (1.5, 4.5)):
        l = bpy.data.lights.new('a', 'AREA'); l.size, l.size_y = 2.6, 3.0; l.energy, l.color, l.use_shadow = 380, kit.lin(colour(v.light['gas'][0])), False
        o = bpy.data.objects.new('a', l); sc.collection.objects.link(o); o.location = ((x0 + x1) / 2, 0, H + .6)
    for k, (p, c, e, r) in enumerate(lights):
        l = bpy.data.lights.new('p', 'POINT'); l.energy, l.color, l.use_shadow, l.shadow_soft_size = e * v.lamp_gain, kit.lin(colour(c)), False, r
        o = bpy.data.objects.new('p', l); sc.collection.objects.link(o); o.location = p
    setup_render(v, res)
    camera(vv, 50, aim=(0, .5, 1.6), pts=[Vector((x, y, z)) for x in (-W / 2, W / 2) for y in (-D / 2, D / 2) for z in (0, H)])
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print('LEVELS', path)

MENU_IDS = ['collector-' + g for g in GAS] + ['tanks-' + g for g in GAS] + ['crafter', 'rack', 'store', 'desk', 'scanner', 'specimen']

def menu_picture(v, out, res):
    """The room for the Lab menu proposals: the variant from the Lab screen's camera at res, and beside it a JSON of every interactive thing on the screen,
    in pixels from the top left: point (its 3D box's middle), top (the middle of its top: where a plate's pin goes), box (round all its vertices)."""
    from bpy_extras.object_utils import world_to_camera_view
    sc = bpy.context.scene
    setup_render(v, res)
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    cam = camera(v, 50)
    bpy.context.view_layer.update()
    w, h = res
    def px(p):
        c = world_to_camera_view(sc, cam, Vector(p))
        return [round(c.x * w, 1), round((1 - c.y) * h, 1)]
    items = []
    for key in MENU_IDS:
        pts = MARKS.get(key, [])
        if not pts: raise SystemExit('menu: nothing drawn for ' + key)
        lo = [min(p[i] for p in pts) for i in range(3)]; hi = [max(p[i] for p in pts) for i in range(3)]
        mid = [(lo[i] + hi[i]) / 2 for i in range(3)]
        sp = [px(p) for p in pts]
        kind, _, gas = key.partition('-')
        it = {'id': key, 'kind': kind, 'point': px(mid), 'top': px((mid[0], mid[1], hi[2])),
              'box': [round(min(p[0] for p in sp), 1), round(min(p[1] for p in sp), 1), round(max(p[0] for p in sp), 1), round(max(p[1] for p in sp), 1)]}
        if gas: it.update(gas=gas, level=v.levels[GAS.index(gas)], fill=v.fills[GAS.index(gas)])
        if kind == 'tanks': it['glass'] = [c for g in MARKS['glass-' + gas] for q in g for c in px(q)]   # 6 numbers per tank: x, y of its glass's front at the bottom, the liquid's surface, the top
        items.append(it)
    name = os.path.join(out, 'room-%dx%d' % res)
    sc.render.filepath = name + '.png'
    bpy.ops.render.render(write_still=True)
    sc.render.resolution_x, sc.render.resolution_y = w * 2, h * 2   # the same frame at twice the size, for a close-up crop
    sc.render.filepath = name + '@2x.png'
    bpy.ops.render.render(write_still=True)
    json.dump({'variant': v.n, 'name': v.name, 'size': [w, h], 'tilt': 50, 'fov': 40, 'items': items}, open(name + '.json', 'w'), indent=1)
    print('MENU', name, len(items), 'items', flush=True)

def main():
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['1']
    which = args[0]
    out = args[1] if len(args) > 1 else os.path.join(ROOT, 'design', 'renders', 'lab-r4')
    os.makedirs(out, exist_ok=True)
    vs = {v.n: v for v in VARIANTS()}
    if which == 'menu':
        global MARKS
        out = args[1] if len(args) > 1 else os.path.join(ROOT, 'out', 'lab-r5')
        os.makedirs(out, exist_ok=True)
        MARKS = {}
        build_variant(vs[1])
        for res in ((1920, 1080), (2436, 1125)): menu_picture(vs[1], out, res)
        return
    if which.startswith('levels-'):
        k = {'a': int(os.environ.get('LEVELS_A', '1')), 'b': int(os.environ.get('LEVELS_B', '2'))}[which[-1]]
        levels_picture(vs[k], os.path.join(out, which + '.webp'))
        return
    ids = list(vs) if which == 'all' else [int(x) for x in which.split(',')]
    for n in ids:
        v = vs[n]
        ob, tris = build_variant(v)
        setup_render(v)
        camera(v, 50)
        bpy.context.scene.render.filepath = os.path.join(out, 'lab-r4-%02d.webp' % n)
        bpy.ops.render.render(write_still=True)
        print('VARIANT %02d %s | tris %d | %s' % (n, v.name, tris, v.idea), flush=True)

if __name__ == '__main__':
    main()
