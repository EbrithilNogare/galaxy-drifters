# The Lab screen's room, "Warm workshop" (spec art/specs/lab.md; docs/design/10-lab.md; the user's pick of proposals round 4, variant 01).
# Three blocks left to right: GAS (four collectors on the back wall liquefy gas into glass tanks below; levels 1..10), CRAFT (the crafter island,
# the queue rack, the cell store), RESEARCH (the desk and its sample scanner, the specimen tube, a library, the server closet, a reading corner).
# Drawn in metres inside `with b.at(scale=K)`, so the model is in cells like every model. Objects (the game finds them by name):
#   lab_room (shell and decor), lab_crafter, lab_rack, lab_store, lab_desk, lab_specimen (origin at the footprint centre), plate_<machine>;
#   lab_collector_<gas> (an 'alts' empty at its slot) > lab_collector_<gas>_<L> (L 1..10) > part:lab_stack_<L>, part:lab_liquid_<L> (origin at
#   the liquid's foot: the game scales it to the gas level), plate_collector_<gas>_<L>; flow_<gas>_<n> (the corners of the gas's floor pipe).
# The liquid and the gas lamps are white (lab_liquid, lab_liquid_top, lab_gas_lit): the game tints them per gas.
# blender -b --factory-startup -P art/lab.py -- <out dir> [levels, e.g. 7,5,3,1] [fills, e.g. .8,.55,.4,.2]   the Lab screen's view (tinted)
import os, sys, math, json, random
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, shipkit
from kit import B
from shipkit import decal_rect, hexagon
from catalog import register

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
GASES = json.load(open(os.path.join(ROOT, 'data', 'labgases.json')))
GAS = [g['id'] for g in GASES]
K = 1 / shipkit.gdd('art.scale')['cell']          # metres -> cells
pi = math.pi
W, D, H = 18.8, 8.0, 4.6                           # the room inside, metres
SLOT = 2.0                                         # the width of one gas's slot
GX0 = -W / 2; GX1 = GX0 + 4 * SLOT + .4            # the gas bay
CX0, CX1 = GX1, GX1 + 4.8                          # the workshop
RX0 = CX1                                          # the study, to the right wall
CM = (CX0 + CX1) / 2
CRAFT = (CM, .3)
SLOTS = [GX0 + .2 + (k + .5) * SLOT for k in range(4)]
PIPE_Y = 1.6                                       # where every stack's floor pipe leaves its slot (in front of the level-10 plinth)
LEVELS = range(1, 11)

# the drawing roles -> palette materials (design/gdd-data.js art.materials)
ROLE = {
    'wall_gas': 'furn_dark', 'wall_craft': 'furn_dark', 'wall_res': 'lab_wood', 'panel': 'metal_mid', 'skirt': 'metal_dark', 'beam': 'metal_dark', 'soffit': 'metal_dark',
    'floor_gas': 'lab_grate', 'floor_craft': 'tile', 'floor_res': 'lab_wood', 'seam': 'metal_black',
    'line_gas': 'trim_glow', 'line_craft': 'furn_yellow', 'line_res': 'trim_yellow',
    'machine': 'lab_steel', 'coll': 'lab_steel', 'machine_dk': 'metal_dark', 'machine_hi': 'metal_light', 'pipe': 'metal', 'copper': 'lab_copper', 'brass': 'lab_brass',
    'hazard': 'hazard', 'black': 'metal_black', 'rubber': 'deck', 'wood': 'lab_wood', 'wood_lt': 'lab_wood_light', 'fabric': 'lab_fabric', 'fabric2': 'lab_fabric_rust',
    'rug': 'lab_rug', 'rug_edge': 'lab_wood_light', 'chart': 'lab_rug', 'glass': 'lab_glass', 'glass_tint': 'lab_glass_tint',
    'screen': 'screen', 'screen_w': 'lamp_y', 'screen_g': 'lamp_g', 'screen_dk': 'deck', 'pip_off': 'deck',
    'led_g': 'lamp', 'led_c': 'light_blue', 'led_a': 'light_orange', 'led_r': 'light_red', 'cell': 'core_glow', 'shade': 'lab_lamp', 'bulb': 'lab_lamp',
    'leaf': 'lab_leaf', 'pot': 'furn_light', 'paper': 'furn_light', 'spec_liq': 'lab_specimen', 'creature': 'lab_creature', 'creature2': 'mod_boost_glow',
    'sample': 'mod_boost_glow', 'part_glow': 'mod_boost_glow', 'bubble': 'lab_bubble', 'spark': 'light_orange', 'holo': 'shield_glow',
    'part_v': 'mod_boost', 'part_o': 'mod_cargo', 'part_b': 'mod_defense', 'part_r': 'mod_laser',
    'liq': 'lab_liquid', 'liq_top': 'lab_liquid_top', 'lit': 'lab_gas_lit',
}
BOOKS = ['lab_fabric_rust', 'mod_cargo', 'lab_rug', 'lab_wood_light', 'lab_leaf', 'mod_boost', 'lab_fabric', 'mod_defense']
for _k, _m in enumerate(BOOKS): ROLE['book%d' % _k] = _m

def mats(b):
    """Roles -> material names, so equal materials share one slot."""
    b.m[:] = [ROLE.get(m, m) for m in b.m]

# ---------------------------------------------------------------- small helpers (metres)
def circle(r, n=10, cx=0, cy=0):
    return [(cx + r * math.cos(2 * pi * k / n), cy + r * math.sin(2 * pi * k / n)) for k in range(n)]

def lathe_z(b, x, y, z0, prof, segs, m, cap0=None, cap1=None, phase=0.0):
    """A solid of revolution round a vertical axis at (x, y) from a profile [(z, r)] (z from z0)."""
    za, zb = prof[0][0], prof[-1][0]
    b.lathe((x, y, z0 + za), (x, y, z0 + zb), [((z - za) / (zb - za), r) for z, r in prof], segs, m, cap0=cap0, cap1=cap1, phase=phase)

def band(b, x, y, z, r, h, m, segs=10):
    """A thin band round a tube: one surface just outside it (no top, no inside: cheap and the glass stays see-through)."""
    lathe_z(b, x, y, z, [(0, r + .02), (h, r + .02)], segs, m)

def collar(b, x, y, z, r, h, m, segs=10):
    """A thicker ring: its side and its top lip."""
    lathe_z(b, x, y, z, [(0, r + .03), (h, r + .03), (h + .001, r)], segs, m)

def bubbles(b, rnd, x, y, z0, z1, r, n):
    for _ in range(n):
        a, rr = rnd.uniform(0, 2 * pi), r * math.sqrt(rnd.random())
        b.ico(0, rnd.uniform(.028, .045), lambda c, nn, i: 'bubble', center=(x + rr * math.cos(a), y + rr * math.sin(a), rnd.uniform(z0, z1)))

def dec(b, x, y, z, w, h, m, n=(0, -1, 0)):
    decal_rect(b, (x, y, z), (w, h), n, m)

# ---------------------------------------------------------------- gas: one stack per level, drawn in the slot's frame (the wall at y 0, the room at -y)
def tank_n(L): return [1, 1, 1, 2, 2, 2, 3, 3, 4, 4][L - 1]
def tank_rh(L): return .22 + .019 * L, .8 + .12 * L      # radius, height of the glass: 0.24 x 0.9 m at level 1, 0.41 x 2.0 m at level 10
ZB = .1                                                  # the tank's base; its liquid starts 1 cm above

def tank_slots(L):
    n, r = tank_n(L), tank_rh(L)[0]
    per = n if n * (2 * r + .14) <= SLOT else min(n, 2)
    rows = [n] if n == per else [per, n - per]
    out = []
    for ri, m in enumerate(rows):
        yy = -(r + .3) - ri * (2 * r + .16)
        for k in range(m): out.append(((k - (m - 1) / 2) * (2 * r + .14), yy))
    return out

def stack_depth(L):
    return -min(y for _, y in tank_slots(L)) + tank_rh(L)[0] + .25

def tank_glass(b, x, y, L):
    """The glass of one tank on its base, with its frame and the marks at 1/4, 1/2, 3/4 (the glass is the gauge)."""
    r, h = tank_rh(L)
    lathe_z(b, x, y, 0, [(0, r * 1.1), (ZB, r * 1.1)], 10, 'machine_dk', cap1='machine')
    lathe_z(b, x, y, ZB, [(0, r * .86), (.05, r), (h - .05, r), (h, r * .86)], 10, 'glass')
    for q in (.25, .5, .75): band(b, x, y, ZB + h * q, r, .014, 'black')
    lathe_z(b, x, y, ZB + h, [(0, r * .5), (.08, r * .5)], 10, 'machine', cap1='machine_hi')
    collar(b, x, y, ZB - .02, r, .1, 'machine_hi'); collar(b, x, y, ZB + h - .1, r, .1, 'machine_hi')
    for k in range(3):
        a = k * 2 * pi / 3 + pi / 2
        b.box(x + (r + .03) * math.cos(a), y + (r + .03) * math.sin(a), ZB, .035, .035, h, 'machine_dk')
    return ZB + h

def tank_liquid(b, rnd, x, y, L):
    """The liquid of one tank, full (the game scales it down), its foot at z 0: a little inside the glass, a brighter surface, a few bubbles."""
    r, h = tank_rh(L)
    zc = h * .94
    lathe_z(b, x, y, 0, [(0, r * .77), (.05, r * .9), (zc, r * .9)], 10, 'liq', cap1='liq_top')
    bubbles(b, rnd, x, y, .08, zc - .06, r * .6, 3)

def collector(b, L, w, ztop):
    """The collector over the tanks: a duct from the ceiling (the hull scoop), a box housing (compressor) with fans, a copper condenser coil under it,
    a plate of 10 pips (the first L lit) and a lamp. It grows with the level. Returns (y of its centre, z under the coil, the housing's top centre)."""
    hw = min(w * .9, .75 + .11 * L); hh = .5 + .07 * L; hd = .5 + .05 * L
    zb = ztop + .55 + .03 * L
    yc = -(hd / 2 + .12); yf = yc - hd / 2
    for e in (-1, 1):                                                   # brackets to the wall
        bw = .06 + .012 * L
        b.box(e * hw * .3, -.06, zb - .25, bw, .12 + abs(yc) * 2 - hd, .08 + .01 * L, 'beam')
        b.box(e * hw * .3, -.03, zb - .45, bw * 1.6, .06, .5 + .05 * L, 'beam')
    b.box(0, yc, zb, hw, hd, hh, 'coll', top='machine_hi', chamfer=.05 + .006 * L)
    dec(b, 0, yf - .004, zb + hh * .5, hw * .82, hh * .78, 'machine_dk')
    if L >= 2:                                                          # the fans on its front
        nf = 1 if L < 5 else 2 if L < 9 else 3
        for k in range(nf):
            fx = (k - (nf - 1) / 2) * hw / nf; rf = min(hw / nf * .38, hh * .38)
            b.cyl((fx, yf - .005, zb + hh * .5), (fx, yf - .05, zb + hh * .5), rf, rf, 10, 'machine', cap1='black')
            for a in range(4):
                with b.at((fx, yf - .055, zb + hh * .5), ry=a * pi / 2 + .3):
                    b.box(rf * .45, 0, -.03, rf * .8, .012, .06, 'machine_hi')
    nfin = max(0, min(L - 2, int((w * .98 - hw) / 2 / .055)))          # cooling fins (3+), armour (6+), a hazard band (7+), a cage (9+)
    for e in (-1, 1):
        for k in range(nfin):
            b.box(e * (hw / 2 + .04 + k * .055), yc, zb + hh * .1, .018, hd * .85, hh * .8, 'machine_hi' if k % 2 else 'pipe')
    if L >= 6:
        for e in (-1, 1):
            b.box(e * hw * .3, yf - .03, zb - .02, hw * .32, .05, hh * .35, 'machine_dk', chamfer=.03)
    if L >= 7:
        b.box(0, yf - .02, zb + hh * .02, hw * .96, .03, .07, 'hazard')
        for k in range(9): dec(b, -hw * .44 + k * hw * .11, yf - .037, zb + hh * .02 + .035, .03, .07, 'black')
    if L >= 9:
        cx = hw / 2 + .1 + nfin * .055
        for ex in (-1, 1):
            for ey in (yf - .08, -.08):
                b.box(ex * cx, ey, zb - .3, .09, .09, hh + .5, 'beam')
            b.box(ex * cx, (yf - .16) / 2, zb + hh + .1, .09, abs(yf), .09, 'beam')
        b.box(0, yf - .08, zb + hh + .1, 2 * cx + .09, .09, .09, 'beam')
    nd = 1 if L < 5 else 2                                              # ducts up to the hull scoop
    rd = .07 + .018 * L
    for k in range(nd):
        dx = (k - (nd - 1) / 2) * hw * .5
        z0 = zb + hh
        b.cyl((dx, yc * .7, z0), (dx, yc * .7, H - .02), rd, rd, 10, 'pipe')   # into the ceiling edge (the hull scoop is above it)
        for zz in [z0 + .12] + ([z0 + .5] if L >= 4 else []) + [H - .15]:
            band(b, dx, yc * .7, zz, rd, .06, 'machine_dk')
        if L >= 8: lathe_z(b, dx, yc * .7, H - .45, [(0, rd), (.3, rd * 1.6), (.45, rd * 1.6)], 10, 'machine_dk')
    nc = 2 + L // 2; rc = .1 + .014 * L                                 # the condenser coil
    zc0 = zb - .08
    b.cyl((0, yc, zc0 - .1 - nc * .05), (0, yc, zb), .035, .035, 6, 'pipe')
    for k in range(nc):
        lathe_z(b, 0, yc, zc0 - k * .05, [(0, rc + .03), (.03, rc + .03)], 8, 'copper')
    for k in range(10):                                                 # the level plate and the lamp
        dec(b, -.27 + k * .06, yf - .024, zb + hh * .12 + .03, .04, .05, 'lit' if k < L else 'pip_off')
    dec(b, hw * .38, yf - .006, zb + hh * .82, .07, .07, 'lit')
    return yc, zc0 - nc * .05 - .1, (0, yc, zb + hh)

def stack_body(b, L):
    """Everything of a gas stack but its liquid: plinth, tanks, collector, the pipes from the coil to every tank top and the floor pipe to the front."""
    slots = tank_slots(L)
    depth = stack_depth(L)
    b.box(0, -depth / 2, 0, SLOT - .1, depth, .1, 'machine_dk', top='machine')
    dec(b, 0, -depth - .004, .05, SLOT - .2, .04, 'hazard')
    tops = [tank_glass(b, x, y, L) for x, y in slots]
    tz = max(tops)
    yc, zd, top = collector(b, L, SLOT, tz)
    hz = tz + .22                                                       # the header from the coil to every tank top
    b.pipe([(0, yc, zd + .1), (0, yc, hz)], .035, 'pipe', 6)
    for (x, y), t in zip(slots, tops):
        pts = [(0, yc, hz), (x, yc, hz), (x, y, hz), (x, y, t + .02)] if abs(y - yc) > .05 else [(0, yc, hz), (x, yc, hz), (x, y, t + .02)]
        pts = [p for i, p in enumerate(pts) if i == 0 or (Vector(p) - Vector(pts[i - 1])).length > .02]
        b.pipe(pts, .028, 'pipe', 6)
    out = D / 2 - PIPE_Y                                                # the floor pipe from the plinth's front to where the room's pipe starts
    if out - depth > .03: b.pipe([(0, -depth, .06), (0, -out, .06)], .045, 'pipe', 6)
    return top

def stack_liquid(b, L):
    rnd = random.Random(L)
    for x, y in tank_slots(L): tank_liquid(b, rnd, x, y, L)

def part(name, draw):
    """A library part drawn in metres (kit.part_def), in cells in the file."""
    def fn(b):
        with b.at(scale=K): draw(b)
        mats(b)
    return kit.part_def(name, fn)

for _L in LEVELS:
    part('lab_stack_%d' % _L, lambda b, L=_L: stack_body(b, L))
    part('lab_liquid_%d' % _L, lambda b, L=_L: stack_liquid(b, L))

def stack_top(L):
    """The top centre of the collector's housing at level L, in the slot's frame (metres): where its plate's pin points."""
    tz = ZB + tank_rh(L)[1]
    zb, hh, hd = tz + .55 + .03 * L, .5 + .07 * L, .5 + .05 * L
    return (0, -(hd / 2 + .12), zb + hh)

# ---------------------------------------------------------------- craft: the crafter, the queue rack, the cell store, the tool wall (local frames face -y)
def crafter(b, rnd):
    """The crafter island: a glass fabrication chamber printing a part (lit plate, print head, sparks), a robot arm holding a finished part,
    a tray of parts, a screen on an arm toward the camera, gas pipes into its back."""
    b.box(0, 0, 0, 3.0, 1.3, .84, 'machine', top='machine_dk', chamfer=.05)
    b.box(0, 0, .84, 3.12, 1.42, .06, 'machine_hi', chamfer=.03)
    dec(b, 0, -.655, .06, 2.8, .04, 'line_craft')
    for k in range(3):
        dec(b, -1.0 + k * 1.0, -.654, .5, .85, .5, 'machine_dk')
        dec(b, -1.0 + k * 1.0, -.66, .68, .3, .04, 'machine_hi')
    cx = -.72
    b.box(cx, .05, .9, 1.1, 1.0, .06, 'machine_dk')
    dec(b, cx, .05, .965, .8, .7, 'holo', (0, 0, 1))
    b.box(cx, .05, .96, 1.06, .96, .92, 'glass')
    for ex in (-1, 1):
        for ey in (-1, 1): b.box(cx + ex * .53, .05 + ey * .48, .96, .05, .05, .92, 'machine_dk')
    b.box(cx, .05, 1.86, 1.12, 1.02, .08, 'machine_dk', top='machine')
    b.box(cx, .05, 1.7, 1.0, .06, .05, 'machine_hi')
    b.box(cx + .12, .05, 1.52, .16, .14, .2, 'coll'); b.cyl((cx + .12, .05, 1.52), (cx + .12, .05, 1.38), .04, .01, 8, 'machine_hi')
    b.box(cx + .1, .05, .97, .36, .3, .14, 'part_v'); b.box(cx + .1, .05, 1.11, .3, .24, .1, 'part_glow')
    for _ in range(6):
        b.ico(0, rnd.uniform(.018, .026), lambda c, n, i: 'spark', center=(cx + .12 + rnd.uniform(-.1, .1), .05 + rnd.uniform(-.1, .1), 1.24 + rnd.uniform(-.06, .1)))
    ax, ay = .55, .25                                                   # the robot arm
    b.prism(hexagon(.22, ax, ay), .9, 1.0, 'machine_dk', top='hazard')
    b.cyl((ax, ay, 1.0), (ax, ay, 1.25), .14, .12, 10, 'coll', cap1='machine_hi')
    with b.at((ax, ay, 1.25), ry=math.radians(-40)):
        b.box(0, 0, 0, .14, .14, .75, 'hazard', chamfer=.03)
        b.cyl((0, -.1, .75), (0, .1, .75), .1, .1, 10, 'machine_dk', cap0='machine_hi', cap1='machine_hi')
        with b.at((0, 0, .75), ry=math.radians(120)):
            b.box(0, 0, 0, .11, .11, .6, 'hazard', chamfer=.025)
            b.box(0, 0, .6, .16, .2, .08, 'machine_dk')
            for e in (-1, 1): b.box(0, e * .08, .68, .04, .03, .12, 'machine_hi')
            b.box(0, 0, .74, .3, .2, .16, 'part_o'); dec(b, 0, -.104, .82, .2, .03, 'led_g')
    b.box(1.2, -.1, .9, .5, .7, .04, 'machine_dk')                        # finished parts on a tray
    b.box(1.15, -.2, .94, .26, .2, .16, 'part_b'); dec(b, 1.15, -.305, 1.02, .16, .03, 'led_c')
    b.box(1.25, .15, .94, .22, .2, .14, 'part_r')
    b.box(.2, .55, .9, .06, .06, .7, 'machine_dk')                        # the screen on an arm
    b.box(.2, .52, 1.55, .9, .05, .55, 'black', chamfer=.02)
    dec(b, .2, .494, 1.82, .82, .47, 'screen')
    for k in range(4): dec(b, .05 + (k % 2) * .25, .488, 1.95 - k * .08, .3 - k * .04, .025, 'screen_dk')
    dec(b, .45, .488, 1.7, .18, .18, 'screen_w')
    for k in range(4):                                                  # gas pipes into its back (the room's floor pipes end under them)
        x = -1.2 + k * .2
        b.pipe([(x, .9, .05), (x, .9, .5), (x, .66, .5)], .035, 'pipe', 6)

def queue_rack(b, slots=5, full=3):
    w, d, h = 1.1, .55, 2.1
    for e in (-1, 1): b.box(e * (w / 2 - .03), -d / 2, 0, .06, d, h, 'machine_dk')
    b.box(0, -.02, 0, w, .04, h, 'machine_dk')
    cols = ['part_v', 'part_o', 'part_b', 'part_r', 'hazard']
    for k in range(slots):
        z = .1 + k * (h - .1) / slots
        b.box(0, -d / 2, z, w - .06, d - .04, .04, 'machine_hi')
        dec(b, w / 2 - .12, -d - .004, z + .2, .06, .06, 'led_g' if k < full else 'pip_off')
        dec(b, -w / 2 + .14, -d - .004, z + .2, .14, .03, 'hazard')
        if k < full: b.box(-.02, -d / 2, z + .04, .5, .34, .26, cols[k % 5], chamfer=.03)
    b.box(0, -d / 2, h, w, d, .05, 'machine', top='machine_hi')

def cell_store(b, cells=14):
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
    b.box(0, -d + .03, .1, w - .14, .02, h - .12, 'glass_tint')
    b.box(w / 2 - .1, -d - .03, .9, .03, .04, .3, 'machine_hi')
    dec(b, 0, -d - .005, h + .04, .5, .04, 'cell')

def tool_wall(b, rnd, w=2.4):
    b.box(0, -.02, 1.2, w, .04, 1.3, 'panel')
    for k in range(9):
        x = -w / 2 + .2 + k * (w - .4) / 8
        L = rnd.uniform(.25, .5)
        b.box(x, -.05, 1.5 - L / 2, .04, .02, L, rnd.choice(['pipe', 'hazard', 'machine_hi', 'copper']))
    b.box(0, -.15, 1.05, w, .3, .04, 'machine_dk')
    for k in range(8):
        b.box(-w / 2 + .17 + k * (w - .34) / 7, -.15, 1.09, .22, .24, .14, rnd.choice(['part_b', 'part_o', 'hazard', 'part_r']))

# ---------------------------------------------------------------- research
def desk(b):
    """The research desk (against the wall at y 0; the screens face the user and the camera) and its chair."""
    w, d = 2.3, .85
    yc = -d / 2 - .05
    b.box(0, yc, .72, w, d, .05, 'wood', chamfer=.02)
    for e in (-1, 1): b.box(e * (w / 2 - .05), yc, 0, .06, d - .05, .72, 'wood_lt')
    b.box(0, yc + d / 2 - .06, .2, w - .1, .04, .5, 'wood_lt')
    for k, (x, wd) in enumerate(((-.55, .8), (.4, .95))):
        b.box(x, -.15, .77, .12, .12, .28, 'black')
        b.box(x, -.12, 1.0, wd, .04, wd * .56, 'black', chamfer=.015)
        dec(b, x, -.144, 1.0 + wd * .28, wd - .06, wd * .56 - .06, 'screen' if k else 'screen_w')
        for j in range(4): dec(b, x - wd * .15, -.15, 1.0 + wd * .45 - j * .07, wd * .5 - j * .05, .02, 'screen_dk')
    b.box(-.05, yc - .15, .77, .55, .18, .02, 'machine_dk'); dec(b, -.05, yc - .15, .792, .5, .13, 'machine_hi', (0, 0, 1))
    for k in range(4): b.box(.85, yc + .1, .77 + k * .045, .32, .24, .04, 'book%d' % (k * 3 % 8))
    with b.at((-.85, yc - .1, .772), rz=.3):
        b.box(-.13, 0, 0, .25, .3, .02, 'paper'); b.box(.13, 0, 0, .25, .3, .02, 'paper')
    b.cyl((.55, yc - .25, .77), (.55, yc - .25, .88), .045, .045, 8, 'pot', cap1='fabric2')
    lx, ly = -1.0, yc + .25
    b.cyl((lx, ly, .77), (lx, ly, .8), .09, .09, 8, 'machine_dk')
    with b.at((lx, ly, .8), ry=math.radians(20)): b.box(0, 0, 0, .03, .03, .5, 'brass')
    lathe_z(b, lx + .2, ly - .05, 1.12, [(0, .14), (.12, .05), (.16, .03)], 8, 'brass', cap0='shade')
    cy = yc - .85                                                       # the chair, its back to the camera
    for k in range(5):
        with b.at((0, cy, 0), rz=k * 2 * pi / 5): b.box(.17, 0, .02, .34, .05, .05, 'machine_dk')
    b.cyl((0, cy, .05), (0, cy, .45), .03, .03, 6, 'machine_hi')
    b.box(0, cy, .45, .5, .5, .1, 'fabric', chamfer=.04)
    b.box(0, cy - .24, .55, .48, .08, .6, 'fabric', chamfer=.04)
    for e in (-1, 1): b.box(e * .27, cy, .6, .05, .35, .05, 'machine_dk')

def scanner(b, rnd):
    """The sample scanner: a lit pedestal, a glass bell over a glowing alien sample, a scanning ring."""
    lathe_z(b, 0, 0, 0, [(0, .32), (.08, .3), (.12, .16), (.8, .14), (.86, .3), (.95, .32)], 10, ['machine_dk', 'machine_dk', 'coll', 'coll', 'machine'], cap1='holo')
    lathe_z(b, 0, 0, .96, [(0, .25), (.3, .25), (.42, .22), (.5, .15), (.54, 0.0)], 12, 'glass')
    b.ico(1, .08, lambda c, n, i: 'sample', jitter=.3, seed=7, scale=(.7, .7, 1.4), center=(0, 0, 1.12))
    b.ring(circle(.33, 14), circle(.3, 14), 1.1, 1.13, 'led_c')
    for e in (-1, 1): b.box(e * .315, 0, .95, .03, .05, .2, 'machine_hi')

def specimen(b, rnd):
    """The specimen tube: green liquid, a creature floating in it, tubes to the ceiling, a console."""
    r, h = .5, 2.3
    b.prism(hexagon(.75, 0, 0, pi / 6), 0, .3, 'machine_dk', top='machine')
    lathe_z(b, 0, 0, .3, [(0, r), (h, r)], 14, 'glass')
    lathe_z(b, 0, 0, .31, [(0, r * .92), (h * .85, r * .92)], 14, 'spec_liq', cap1='spec_liq')
    collar(b, 0, 0, .3, r, .12, 'machine_hi', 14); collar(b, 0, 0, .3 + h - .14, r, .14, 'machine_hi', 14)
    lathe_z(b, 0, 0, .3 + h, [(0, r * 1.05), (.1, r * 1.05), (.25, r * .4)], 14, 'machine', cap1='machine_dk')
    b.ico(1, .2, lambda c, n, i: 'creature' if i % 3 else 'creature2', jitter=.25, seed=5, scale=(1, .9, .8), center=(0, 0, 1.55))
    for k in range(4):
        a = k * pi / 2 + .4
        b.cyl((.12 * math.cos(a), .12 * math.sin(a), 1.45), (.3 * math.cos(a), .3 * math.sin(a), .8), .04, .012, 5, 'creature2')
    bubbles(b, rnd, 0, 0, .45, .3 + h * .8, r * .7, 8)
    for k in range(3):
        a = k * 2 * pi / 3
        b.pipe([(.2 * math.cos(a), .2 * math.sin(a), .3 + h + .2), (.2 * math.cos(a), .2 * math.sin(a), H + .3)], .04, 'rubber', 6)
    b.box(0, -.95, 0, .5, .4, 1.0, 'machine', top='machine_dk', chamfer=.03)
    with b.at((0, -.95, 1.0), rx=math.radians(-30)): dec(b, 0, 0, .002, .4, .26, 'screen_g', (0, 0, 1))

def bookcase(b, rnd, w=2.0, h=2.8, shelves=5):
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
            if rnd.random() < .05:                                      # an alien find instead of books
                m = rnd.choice(['sample', 'pot', 'creature2'])
                b.ico(0, .07, lambda c, n, i, m=m: m, jitter=.2, seed=rnd.randint(1, 99), center=(x + .1, -d / 2, z + .08))
                x += .24; continue
            if rnd.random() < .06: x += rnd.uniform(.08, .2); continue
            bw, bh = rnd.uniform(.04, .075), rnd.uniform(.6, 1.0) * top
            if rnd.random() < .08 and x > -w / 2 + .3:                  # a leaning book
                with b.at((x + bh * .25, -d / 2 + .02, z), ry=math.radians(-20)): b.box(0, 0, 0, bw, d * .7, bh, 'book%d' % rnd.randrange(8))
                x += bh * .45; continue
            b.box(x + bw / 2, -d / 2 + .02, z, bw, d * rnd.uniform(.6, .8), bh, 'book%d' % rnd.randrange(8))
            x += bw + .004

def ladder(b, h=2.7):
    for e in (-1, 1): b.box(e * .22, -.6, 0, .05, .05, h, 'wood')
    for k in range(7): b.box(0, -.6, .3 + k * .33, .44, .04, .03, 'brass')

def servers(b, rnd, n=2):
    for k in range(n):
        x = (k - (n - 1) / 2) * .7
        b.box(x, -.45, 0, .64, .9, 2.0, 'black', top='machine_dk')
        dec(b, x, -.905, 1.0, .56, 1.85, 'machine_dk')
        for r in range(14):
            for c in range(3):
                if rnd.random() < .7: dec(b, x - .18 + c * .18, -.91, .2 + r * .12, .05, .02, rnd.choice(['led_g', 'led_c', 'led_g', 'led_a', 'pip_off']))
    b.box(0, -.45, 2.4, n * .7, .3, .06, 'machine_dk')
    for k in range(5): b.box(-n * .3 + k * n * .15, -.45, 2.0, .04, .04, .4, 'rubber')

def armchair(b):
    b.box(0, 0, 0, .9, .85, .42, 'fabric2', chamfer=.08)
    b.box(0, .32, .42, .9, .22, .55, 'fabric2', chamfer=.08)
    for e in (-1, 1): b.box(e * .38, 0, .42, .16, .8, .22, 'fabric2', chamfer=.06)
    b.box(0, -.05, .42, .6, .6, .1, 'fabric', chamfer=.05)

def floor_lamp(b):
    b.cyl((0, 0, 0), (0, 0, .04), .18, .18, 10, 'machine_dk')
    b.cyl((0, 0, .04), (0, 0, 1.4), .02, .02, 6, 'brass')
    lathe_z(b, 0, 0, 1.4, [(0, .24), (.3, .14)], 10, 'shade', cap0='bulb', cap1='shade')

def plant(b, rnd, s=1.0):
    lathe_z(b, 0, 0, 0, [(0, .16 * s), (.38 * s, .22 * s)], 6, 'pot', cap1='rubber')
    for k in range(11):
        a = k * 2 * pi / 11 + rnd.uniform(-.25, .25); t = rnd.uniform(.35, .75)
        L = rnd.uniform(.45, .8) * s
        b.cyl((0, 0, .36 * s), (L * t * math.cos(a), L * t * math.sin(a), .36 * s + L), .05 * s, .016, 4, 'leaf')

def reading_corner(b, rnd):
    b.box(0, -.6, 0, 2.6, 1.9, .012, 'rug')
    for (x, y, w, d) in ((0, -1.5, 2.6, .08), (0, .3, 2.6, .08), (-1.26, -.6, .08, 1.9), (1.26, -.6, .08, 1.9)):
        b.box(x, y, .012, w, d, .004, 'rug_edge')
    with b.at((-.3, -.4, .016), rz=math.radians(-25)): armchair(b)
    b.cyl((.45, -.4, .016), (.45, -.4, .55), .22, .22, 10, 'wood', cap1='wood_lt')
    b.cyl((.45, -.45, .55), (.45, -.45, .65), .04, .04, 8, 'pot')
    for k in range(2): b.box(.5, -.3, .55 + k * .04, .22, .16, .04, 'book%d' % (k + 4))
    with b.at((-1.05, .05, 0)): floor_lamp(b)
    with b.at((1.0, .05, 0)): plant(b, rnd, 1.3)

def star_chart(b, w=1.6, h=1.0, z=1.6):
    b.box(0, -.02, z - h / 2, w, .04, h, 'wood')
    dec(b, 0, -.044, z, w - .1, h - .1, 'chart')
    rnd = random.Random(4)
    for _ in range(18): dec(b, rnd.uniform(-w / 2 + .1, w / 2 - .1), -.048, z + rnd.uniform(-h / 2 + .1, h / 2 - .1), .025, .025, rnd.choice(['led_c', 'led_a', 'paper']))

def sconce(b):
    b.box(0, -.06, 1.9, .16, .12, .26, 'brass'); dec(b, 0, -.125, 2.03, .1, .18, 'shade')

# ---------------------------------------------------------------- gas decor
def bottle_rack(b, rnd):
    b.box(0, -.25, 0, 1.0, .5, .06, 'machine_dk')
    b.box(0, -.04, 0, 1.0, .06, 1.3, 'machine_dk')
    for k in range(4):
        x = -.36 + k * .24
        lathe_z(b, x, -.25, .06, [(0, .1), (1.1, .1), (1.2, .06), (1.28, .03)], 8, rnd.choice(['coll', 'machine', 'hazard', 'part_b']), cap1='machine_hi')
    b.box(0, -.4, .9, 1.0, .03, .05, 'hazard')

def cryo_cart(b):
    """A cart with small dewar flasks and a hose, for carrying a sample of liquid gas (decor: no gas colour)."""
    b.box(0, 0, .15, 1.0, .6, .04, 'machine_dk'); b.box(0, 0, .7, 1.0, .6, .04, 'machine')
    for ex in (-1, 1):
        for ey in (-1, 1):
            b.box(ex * .46, ey * .26, .05, .04, .04, .7, 'machine_hi'); b.cyl((ex * .46, ey * .26, 0), (ex * .46, ey * .26, .1), .05, .05, 6, 'rubber')
    for k in range(3):
        x = -.3 + k * .3
        lathe_z(b, x, 0, .74, [(0, .1), (.3, .1), (.36, .06), (.4, .04)], 8, 'machine_hi', cap1='machine_dk')
        band(b, x, 0, .84, .1, .05, 'machine_dk', 8)
    b.box(0, .27, .74, 1.0, .04, .3, 'machine_dk')
    b.ring(circle(.18, 8), circle(.15, 8), .19, .25, 'rubber')

def wall_gauges(b, n=3):
    for k in range(n):
        x = (k - (n - 1) / 2) * .35
        b.cyl((x, -.01, 1.8), (x, -.06, 1.8), .12, .12, 10, 'machine_hi', cap1='paper')
        with b.at((x, -.065, 1.8), ry=.7 + k): b.box(0, 0, 0, .015, .004, .09, 'led_r')

# ---------------------------------------------------------------- the room
ZONES = [(GX0, GX1, 'gas'), (CX0, CX1, 'craft'), (RX0, W / 2, 'res')]

def floor_pipe(k):
    """The corners of gas k's floor pipe (x, y, metres): from its slot down to its lane, along to the crafter's back. The lanes keep the four
    pipes apart: hydrogen (the farthest) runs nearest the crafter, so none crosses another."""
    ox, lane = SLOTS[k], 1.25 + .1 * k
    hx = CRAFT[0] - 1.2 + k * .2
    return [(ox, PIPE_Y), (ox, lane), (hx, lane), (hx, CRAFT[1] + .9)]

def shell(b, rnd):
    """Floors, walls, skirting lines, the ceiling edge, the pillars between the blocks, the floor pipes and all the decor."""
    for x0, x1, z in ZONES:
        b.box((x0 + x1) / 2, 0, -.2, x1 - x0, D, .2, 'floor_' + z)
        step = .5 if z == 'res' else 1.2
        n = int((x1 - x0) / step)
        for k in range(1, n): decal_rect(b, (x0 + k * (x1 - x0) / n, 0, .002), (.015 if z == 'res' else .02, D), (0, 0, 1), 'seam')
        if z != 'res':
            for k in range(1, int(D / 1.2)): decal_rect(b, ((x0 + x1) / 2, -D / 2 + k * D / int(D / 1.2), .002), (x1 - x0, .02), (0, 0, 1), 'seam')
        b.box((x0 + x1) / 2, D / 2 + .15, -.2, x1 - x0, .3, H + .2, 'wall_' + z, top='beam')
        m = int((x1 - x0) / 1.5)
        for k in range(m):
            decal_rect(b, (x0 + (k + .5) * (x1 - x0) / m, D / 2 - .004, 2.2), ((x1 - x0) / m - .12, 3.0), (0, -1, 0), 'panel' if z != 'res' else 'wood_lt')
        decal_rect(b, ((x0 + x1) / 2, D / 2 - .008, .1), (x1 - x0, .2), (0, -1, 0), 'skirt')
        decal_rect(b, ((x0 + x1) / 2, D / 2 - .012, .03), (x1 - x0, .04), (0, -1, 0), 'line_' + z)
    for e, x, z in ((-1, -W / 2, 'gas'), (1, W / 2, 'res')):
        b.box(x + e * .15, 0, -.2, .3, D + .6, H + .2, 'wall_' + z, top='beam')
        decal_rect(b, (x - e * .004, 0, .1), (D, .2), (-e, 0, 0), 'skirt')
        decal_rect(b, (x - e * .008, 0, .03), (D, .04), (-e, 0, 0), 'line_' + z)
    b.box(0, D / 2 - .45, H - .3, W, .9, .3, 'soffit', top='beam')      # the ceiling edge the ducts go into
    for (x0, x1, z0), (_, _, z1) in zip(ZONES, ZONES[1:]):              # steel pillars with a header beam between the blocks
        x, z = x1, (z1 if z1 != 'craft' else z0)
        decal_rect(b, (x, 0, .004), (.08, D), (0, 0, 1), 'line_' + z)
        b.box(x, D / 2 - .3, 0, .5, .6, H, 'beam', chamfer=.06)
        decal_rect(b, (x, D / 2 - .604, 2.0), (.06, 3.0), (0, -1, 0), 'line_' + z)
        b.box(x, D / 2 - 1.6, H - .55, .4, 3.2, .35, 'beam')
    for k, g in enumerate(GAS):                                         # the floor pipes, a band of the gas's colour on each long run
        pts = [(x, y, .06) for x, y in floor_pipe(k)]
        b.pipe(pts, .045, 'pipe', 6)
        for p, q in zip(pts, pts[1:]):
            if (Vector(q) - Vector(p)).length > .8:
                m, d = (Vector(p) + Vector(q)) / 2, (Vector(q) - Vector(p)).normalized() * .08
                b.cyl(tuple(m - d), tuple(m + d), .065, .065, 6, 'gas_' + g)
    cxm, cym = (GX0 + GX1) / 2, -D / 2 + 1.6                            # gas bay decor
    for y in (cym + .9, cym - .9): decal_rect(b, (cxm, y, .004), (GX1 - GX0 - 1.2, .08), (0, 0, 1), 'hazard')
    with b.at((GX1 - 1.4, -D / 2 + 1.5, 0), rz=-.25): cryo_cart(b)
    with b.at((-W / 2, -2.4, 0), rz=pi / 2): bottle_rack(b, rnd)
    with b.at((-W / 2, -.6, 0), rz=pi / 2): wall_gauges(b)
    with b.at((CM, D / 2, 0)): tool_wall(b, rnd, 2.4)                    # workshop decor
    with b.at((CM + 1.1, -1.3, 0)):
        b.cyl((0, 0, 0), (0, 0, .62), .04, .04, 6, 'machine_dk'); b.cyl((0, 0, .62), (0, 0, .68), .2, .2, 10, 'fabric')
    with b.at((CX0 + .9, -2.6, 0), rz=.3):
        b.box(0, 0, .15, .9, .6, .04, 'machine_dk'); b.box(0, 0, .55, .9, .6, .04, 'machine_dk')
        for ex in (-1, 1):
            for ey in (-1, 1): b.box(ex * .42, ey * .27, .05, .04, .04, .55, 'machine_hi')
        b.box(-.15, 0, .59, .4, .35, .3, 'hazard', chamfer=.03); b.box(.25, 0, .19, .35, .4, .25, 'part_o', chamfer=.03)
    for (x, y, rz, f) in ((W / 2, 1.1, -pi / 2, lambda: bookcase(b, rnd)), (W / 2, -.95, -pi / 2, lambda: bookcase(b, rnd)),   # study decor
                          (W / 2, -1.25, -pi / 2, lambda: ladder(b)), (W / 2, -D / 2 + 1.2, -pi / 2, lambda: servers(b, rnd)),
                          (RX0 + 1.9, -1.9, 0, lambda: reading_corner(b, rnd)), (RX0 + 3.3, D / 2, 0, lambda: star_chart(b)),
                          (RX0 + .2, D / 2, 0, lambda: sconce(b)), (RX0 + 2.65, D / 2, 0, lambda: plant(b, rnd, 1.2))):
        with b.at((x, y, 0), rz=rz): f()
    with b.at((W / 2 - 1.75, -D / 2 + 1.25, 0)):                         # the glass wall in front of the server closet
        b.box(0, 0, 0, .06, 2.6, 2.6, 'glass'); b.box(0, 0, 2.6, .1, 2.6, .06, 'beam')
        for yy in (-1.3, 1.3): b.box(0, yy, 0, .1, .06, 2.65, 'beam')

# the machines: (name, where in metres, its rotation, how it is drawn in its own frame)
MACHINES = [('crafter', (CRAFT[0], CRAFT[1]), lambda b, r: crafter(b, r)),
            ('rack', (CX0 + .7, D / 2), lambda b, r: queue_rack(b)),
            ('store', (CX1 - .77, D / 2 - .03), lambda b, r: cell_store(b)),
            ('desk', (RX0 + 1.45, D / 2), lambda b, r: desk_and_scanner(b, r)),
            ('specimen', (W / 2 - 1.0, D / 2 - 1.0), lambda b, r: specimen(b, r))]

def desk_and_scanner(b, rnd):
    desk(b)
    with b.at((1.6, -.9, 0)): scanner(b, rnd)                           # the scanner beside the desk: 1.6 m right, 0.9 m out from the wall

# ---------------------------------------------------------------- the model
def _empty(name, parent, loc, **props):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = .03
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent; e.location = loc
    for k, v in props.items(): e[k] = v
    return e

def _cells(p): return tuple(c * K for c in p)

def _mesh(name, parent, draw, at=(0, 0)):
    """One object drawn in metres in a frame at `at`, its origin moved to its footprint's centre on the floor."""
    b = B()
    with b.at(scale=K): draw(b)
    mats(b)
    me = shipkit.strip_undersides(b.mesh(name))
    xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    for v in me.vertices: v.co.x -= cx; v.co.y -= cy
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = parent; ob.location = (at[0] * K + cx, at[1] * K + cy, 0)
    return ob

def _copy(part_name, parent, loc):
    o = bpy.data.objects.new('%s_%s' % (part_name, parent.name), kit.lib_mesh(part_name))
    bpy.context.scene.collection.objects.link(o)
    o.parent = parent; o.location = loc; o['part'] = part_name
    return o

def build(name='lab'):
    kit.MATS['lab_liquid'].use_backface_culling = False                 # the liquid is seen through: its far side glows too (glTF doubleSided)
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    rnd = random.Random(1)
    _mesh('lab_room', root, lambda b: shell(b, rnd))
    for mname, at, draw in MACHINES:
        ob = _mesh('lab_' + mname, root, lambda b, d=draw: d(b, random.Random(2)), at)
        top = max(v.co.z for v in ob.data.vertices)
        _empty('plate_' + mname, root, (ob.location.x, ob.location.y, top))
    for k, g in enumerate(GAS):
        slot = _empty('lab_collector_' + g, root, _cells((SLOTS[k], D / 2, 0)), alts=True)
        for L in LEVELS:
            lv = _empty('lab_collector_%s_%d' % (g, L), slot, (0, 0, 0), level=L)
            _copy('lab_stack_%d' % L, lv, (0, 0, 0))
            _copy('lab_liquid_%d' % L, lv, _cells((0, 0, ZB + .01)))
            _empty('plate_collector_%s_%d' % (g, L), lv, _cells(stack_top(L)))
            sl = tank_slots(L)                                          # the tanks' glow, in the middle of their liquid (the game tints it with the gas)
            _empty('light_gas_%s_%d' % (g, L), lv, _cells((sum(x for x, _ in sl) / len(sl), sum(y for _, y in sl) / len(sl), ZB + tank_rh(L)[1] * .45)))
        for n, (x, y) in enumerate(floor_pipe(k)): _empty('flow_%s_%d' % (g, n), root, _cells((x, y, .06)))
    for n, (kind, p) in enumerate(LAMPS): _empty('light_%s_%d' % (kind, n), root, _cells(p))   # light_<kind>_<n>, as the ships' lamps
    return root

# the room's lamps (data/lights.json): a ceiling light per block, the study's three work lamps (desk lamp, floor lamp, sconce)
LAMPS = [('cool', ((GX0 + GX1) / 2, .5, H - .4)), ('lab', (CM, .5, H - .4)), ('warm', ((RX0 + W / 2) / 2, 0, H - .4)),
         ('lamp', (RX0 + 1.45 - .8, D / 2 - .3, 1.05)), ('lamp', (RX0 + 1.9 - 1.05, -1.85, 1.45)), ('lamp', (RX0 + .2, D / 2 - .2, 2.0))]

def pose(root, levels=None, fills=None):
    """The model as the pictures show it: one level per gas (LAB_LEVELS, default 7,5,3,1, as the round-4 pictures), the liquids filled to LAB_FILLS
    and tinted in the gases' own colours, as the game does. Pictures only: the export keeps every level, white liquids and full parts."""
    levels = levels or [int(x) for x in os.environ.get('LAB_LEVELS', '7,5,3,1').split(',')]
    fills = fills or [float(x) for x in os.environ.get('LAB_FILLS', '.8,.55,.4,.2').split(',')]
    near = kit.snap_apart([g['color'] for g in GASES])                  # pictures draw a gas in its nearest palette colour (as gas_<id>); the game tints with the data colour
    cols = {g['id']: kit.PALETTE[near[g['color']]] for g in GASES}
    for k, g in enumerate(GAS):
        for lv in [o for o in root.children_recursive if o.name.startswith('lab_collector_%s_' % g) and o.get('level')]:
            if lv['level'] != levels[k]:
                for o in [lv] + list(lv.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
                continue
            for o in lv.children:
                if o.type != 'MESH': continue
                o.data = o.data.copy()                                  # tinted per gas: its own mesh with its own materials
                for i, m in enumerate(o.data.materials):
                    if m and m.name in ('lab_liquid', 'lab_liquid_top', 'lab_gas_lit'):
                        t = m.copy(); t.name = m.name + '_' + g
                        _tint(t, cols[g])
                        o.data.materials[i] = t
                if o.get('part', '').startswith('lab_liquid'): o.scale.z = max(.02, fills[k])
                o.pop('part', None)

def _tint(m, hexcol):
    """A white material of the kit given the gas's colour, keeping its glow and alpha."""
    c = kit.lin(hexcol)
    m.diffuse_color = (*c[:3], m.diffuse_color[3])
    if m.use_nodes:
        for n in m.node_tree.nodes:
            for key in ('Base Color', 'Emission Color', 'Color'):
                if key in n.inputs and n.inputs[key].type == 'RGBA' and not n.inputs[key].is_linked:
                    n.inputs[key].default_value = (*c[:3], 1)

register('lab', 'lab', build, pose=pose)

def main():
    """The Lab screen's view in the game's look: from the south, 45 degrees from straight down (data/labview.json), 40 degree field, the room filling
    the frame. Args: <out dir> [levels] [fills]."""
    args = sys.argv[sys.argv.index('--') + 1:]
    out = args[0]
    os.makedirs(out, exist_ok=True)
    import catalog
    sc = kit.scene()
    root = catalog.build('lab')
    pose(root, [int(x) for x in args[1].split(',')] if len(args) > 1 else None, [float(x) for x in args[2].split(',')] if len(args) > 2 else None)
    print('LAB SHOWN TRIS', catalog.tris(root))
    kit.ready()
    kit.studio(res=(1600, 900))
    tilt = math.radians(json.load(open(os.path.join(ROOT, 'data', 'labview.json')))[0]['tilt'])
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(40); cam.data.clip_end = 100
    cam.rotation_euler = (tilt, 0, 0)
    from bpy_extras.object_utils import world_to_camera_view
    pts = [Vector(_cells((x, y, z))) for x in (-W / 2 - .3, W / 2 + .3) for y in (-D / 2, D / 2 + .3) for z in (0, H)]
    d = Vector((0, -math.sin(tilt), math.cos(tilt))); aim = Vector(_cells((0, .3, 1.0)))
    lo, hi = .2, 20.0
    for _ in range(40):
        mid = (lo + hi) / 2; cam.location = aim + d * mid; bpy.context.view_layer.update()
        ok = all(.02 <= c.x <= .98 and .02 <= c.y <= .98 for c in (world_to_camera_view(sc, cam, p) for p in pts))
        lo, hi = (lo, mid) if ok else (mid, hi)
    cam.location = aim + d * hi
    if os.environ.get('LAB_AIM'):                                       # a close-up: LAB_AIM=x,y,z metres, LAB_ZOOM=k times closer
        cam.location = Vector(_cells([float(v) for v in os.environ['LAB_AIM'].split(',')])) + d * hi / float(os.environ.get('LAB_ZOOM', '3'))
    kit.render(os.path.join(out, 'lab_screen.png'))
    print('LAB_VIEW', out)

if __name__ == '__main__':
    main()
