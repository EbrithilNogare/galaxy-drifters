# The Lab screen's room, "the Cellar" (spec art/specs/lab.md; docs/design/10-lab.md; the user's pick on #353).
# Three equal thirds, left to right: GAS (four collectors on the back wall, a lying tank each in front, levels 1..10), CRAFT (the fuel cells on
# the wall, the crafter, the queue along the front; levels 1..5), RESEARCH (the table with the research tree, the creature tank, scanner,
# language booth, bench and data wall; the table's level 1..5).
# Drawn in metres inside `with b.at(scale=K)`, so the model is in cells like every model. Objects (the game finds them by name):
#   lab_room (shell and decor); lab_<machine> for crafter, rack, store, desk (an empty 'alts') > lab_<machine>_<L> (L 1..5) > its meshes; lab_specimen;
#   lab_store_<L> also holds a part:lab_cell per cell it takes (the game shows the first n, from the top left, n = the cells stored);
#   lab_rack_<L> holds job_<L>_<k> empties, one per slot from the left, each with a part:lab_cell and a part:lab_board (the game shows what the waiting job makes);
#   lab_collector_<gas> (an 'alts' empty at its slot) > lab_collector_<gas>_<L> (L 1..10) > part:lab_coll_<L>, part:lab_tank_<L>,
#   part:lab_liquid_<L> (origin at the liquid's left end: the game scales it along x to the gas level);
#   screen_<id> (the dark glass of the display of each machine, a flat face whose object leans toward the camera); flow_<gas>_<n> (the corners of the gas's floor pipe).
# The liquid and the gas lamps are white (lab_liquid, lab_liquid_top, lab_gas_lit): the game tints them per gas.
# blender -b --factory-startup -P art/lab.py -- <out dir> [gas levels, e.g. 7,5,3,1] [fills, e.g. .8,.55,.4,.2] [machines' level]   the Lab screen's view (tinted)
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
HOLDS = next(m['holds'] for m in json.load(open(os.path.join(ROOT, 'data', 'labmachines.json'))) if m['id'] == 'store')   # cells per store level
QUEUE = json.load(open(os.path.join(ROOT, 'data', 'labtuning.json')))[0]['queue']                                          # slots at level 1, one more per level
K = 1 / shipkit.gdd('art.scale')['cell']          # metres -> cells
pi = math.pi
W, D, H = 18.8, 8.0, 4.6                           # the room inside, metres
X1, X2 = -W / 6, W / 6                             # the thirds
SLOT = 1.5                                         # the width of one gas's collector slot (data/labview.json slotMetres)
SLOTS = [-8.55 + k * SLOT for k in range(4)]
ROWS = [1.7 - k * 1.55 for k in range(4)]          # each gas's tank: its axis, hydrogen at the back
TX = -9.1                                          # every tank's left end
CRAFT = (0, .7)
TABLE = (5.6, -.65)                                # the research table
LEVELS = range(1, 11); MLEVELS = range(1, 6)

# the drawing roles -> palette materials (design/gdd-data.js art.materials)
ROLE = {
    'wall_gas': 'furn_dark', 'wall_craft': 'furn_dark', 'wall_res': 'furn_dark', 'panel': 'metal_mid', 'skirt': 'metal_dark', 'beam': 'metal_dark', 'soffit': 'metal_dark',
    'floor_gas': 'lab_grate', 'floor_craft': 'tile', 'floor_res': 'tile_engine', 'seam': 'metal_black',
    'line_gas': 'trim_glow', 'line_craft': 'furn_yellow', 'line_res': 'trim_yellow',
    'machine': 'lab_steel', 'coll': 'lab_steel', 'machine_dk': 'metal_dark', 'machine_hi': 'metal_light', 'pipe': 'metal', 'copper': 'lab_copper',
    'hazard': 'hazard', 'black': 'metal_black', 'rubber': 'deck', 'fabric': 'lab_fabric', 'fabric2': 'lab_fabric_rust',
    'glass': 'lab_glass', 'glass_tint': 'lab_glass_tint',
    'screen': 'screen', 'screen_w': 'lamp_y', 'screen_g': 'lamp_g', 'screen_dk': 'deck', 'pip_off': 'deck',
    'led_g': 'lamp', 'led_c': 'light_blue', 'led_a': 'light_orange', 'led_r': 'light_red', 'cell': 'core_glow',
    'pot': 'furn_light', 'paper': 'furn_light', 'spec_liq': 'lab_specimen', 'creature': 'lab_creature', 'creature2': 'mod_boost_glow',
    'sample': 'mod_boost_glow', 'part_glow': 'mod_boost_glow', 'bubble': 'lab_bubble', 'spark': 'light_orange', 'holo': 'shield_glow',
    'part_v': 'mod_boost', 'part_o': 'mod_cargo', 'part_b': 'mod_defense', 'part_r': 'mod_laser',
    'liq': 'lab_liquid', 'liq_top': 'lab_liquid_top', 'lit': 'lab_gas_lit',
}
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

# ---------------------------------------------------------------- displays (their faces are objects of their own: the game writes on them)
SCREENS = {}                                                             # id -> (x, y, z of the middle, w, h)
LEAN = math.radians(40)                                                  # every display leans back by this, so the camera (45 degrees down) reads it straight on
def frame_screen(b, sid, x, y, z, w, h, hold='foot'):
    """The body of a display: a black frame with a lit line under it, on two feet, or on two arms from the wall behind it."""
    SCREENS[sid] = (x, y, z, w, h)
    with b.at((x, y, z), rx=-LEAN): b.box(0, .06, -h / 2 - .06, w + .12, .1, h + .12, 'black', chamfer=.02); b.box(0, -.01, -h / 2 - .1, w * .5, .08, .04, 'machine_hi')
    for e in (-1, 1):
        if hold == 'foot': top = z - .06 * math.cos(LEAN); b.box(x + e * w * .32, y + .16, 0, .12, .1, max(.1, top), 'machine_dk'); b.box(x + e * w * .32, y + .16, 0, .34, .4, .04, 'machine_dk')
        if hold == 'wall': b.box(x + e * w * .3, (y + D / 2) / 2 + .1, z + .1, .12, D / 2 - y - .2, .12, 'machine_dk')

# ---------------------------------------------------------------- gas: a collector and a tank per level
def col_size(L): t = (L - 1) / 9; return .98 + .42 * t, .62 + .4 * t, 2.05 + 2.25 * t      # width, depth, height

def collector(b, L):
    """The collector on the wall (y 0, the room at -y): a tall housing whose fans pull the gas in; more fans, pipes and armour with the level."""
    w, d, h = col_size(L); f = -d - .02; n = 1 if L < 4 else 2 if L < 7 else 3
    b.box(0, -d / 2 - .02, 0, w, d, h, 'coll', top='machine_dk', chamfer=.05)
    b.box(0, f - .01, .3, w * .8, .04, h - .42, 'machine_dk')
    step = min(1.12, (h - .75) / n); r = min(w * .33, step * .42)
    for k in range(n):
        z = h - .22 - step * (k + .5)
        b.lathe((0, f - .16, z), (0, f - .02, z), [(0, r), (1, r * 1.05)], 12, 'machine_hi', cap0='black')
        for q in range(3):
            with b.at((0, f - .165, z), ry=q * pi / 3 + L): b.box(0, 0, -.045, r * 1.75, .02, .09, 'pipe')
        b.lathe((0, f - .21, z), (0, f - .16, z), [(0, r * .2), (1, r * .24)], 8, 'machine', cap0='lit')
    for k in range(10): dec(b, -w * .36 + k * w * .08, f - .034, .2, w * .055, .09, 'lit' if k < L else 'pip_off')      # its level
    b.box(0, f + .1, 0, w * .92, .3, .1, 'machine_dk')
    if L >= 3:
        for e in (-1, 1): b.cyl((e * w * .44, f - .06, .1), (e * w * .44, f - .06, h - .1), .045 + .003 * L, .045 + .003 * L, 6, 'copper', cap1='copper')
    if L >= 5:
        for e in (-1, 1):
            for k in range(3): b.box(e * w * .44, f - .06, .5 + k * (h - .9) / 2.2, .16, .17, .07, 'machine_dk')
    if L >= 8: b.box(0, f - .04, h - .16, w * .98, .1, .12, 'hazard'); [b.box(-w * .4 + k * w * .2, f - .045, h - .16, w * .08, .1, .121, 'black') for k in range(5)]
    if L >= 6: b.box(0, -d * .45, h, w * .5, d * .5, min(.22, H - .06 - h), 'machine', top='machine_hi')

def tank_size(L): t = (L - 1) / 9; return .32 + .38 * t, 2.1 + 1.9 * t                 # radius, length
def tank_z(L): return tank_size(L)[0] + .16 + .06 * (L > 5)

def tank(b, L):
    """A lying tank (from x 0 along +x, its axis at y 0): glass between steel caps, rings that are its gauge, saddles, and more fittings with the level."""
    r, ln = tank_size(L); z = tank_z(L); n = 4
    for x0, x1 in ((0, .16), (ln - .16, ln)): b.lathe((x0, 0, z), (x1, 0, z), [(0, r * (.72 if x0 == 0 else 1.06)), (.5, r * 1.06), (1, r * (1.06 if x0 == 0 else .72))], 12, 'machine', cap0='machine_dk', cap1='machine_dk')
    b.lathe((.16, 0, z), (ln - .16, 0, z), [(0, r), (1, r)], 12, 'glass')
    for k in range(1, n):                                               # rings at 1/4, 1/2, 3/4
        x = .16 + (ln - .32) * k / n; b.lathe((x - .025, 0, z), (x + .025, 0, z), [(0, r * 1.03), (1, r * 1.03)], 12, 'machine_dk' if k != 2 else 'machine_hi')
    for x in ([.35, ln - .35] if L < 6 else [.35, ln / 2, ln - .35]):   # saddles
        b.box(x, 0, 0, .22, r * 1.7, .09, 'machine_dk'); b.box(x, 0, .09, .12, r * 1.3, z - r * .72 - .09, 'machine_dk')
    b.lathe((ln, 0, z), (ln + .12, 0, z), [(0, r * .3), (1, r * .3)], 8, 'pipe', cap1='lit')
    if L >= 4:
        for e in (-1, 1): b.box(ln / 2, e * r * .8, z + r * .72, ln - .3, .05, .05, 'machine_hi')        # rails along the shoulders
    if L >= 7: b.box(.42, 0, z + r * .98, .5, .3, .12, 'machine', top='machine_hi'); b.cyl((.42, 0, z + r + .08), (.42, 0, z + r + .24), .07, .07, 8, 'hazard', cap1='black')      # a valve
    if L >= 9: b.lathe((ln - .3, 0, z), (ln - .18, 0, z), [(0, r * 1.12), (1, r * 1.12)], 12, 'copper', cap0='copper', cap1='copper'); b.box(ln / 2, 0, z + r * .98, ln * .36, .16, .06, 'hazard')

def liquid(b, L):
    """The liquid of a full tank, its foot at x 0; the game scales it along x. Its end is the piston that holds it."""
    r, ln = tank_size(L); q = ln - .36; rnd = random.Random(L)
    b.lathe((0, 0, 0), (q, 0, 0), [(0, r * .88), (1, r * .88)], 12, 'liq', cap0='liq_top', cap1='liq_top')
    b.lathe((q, 0, 0), (q + .03, 0, 0), [(0, r * .93), (1, r * .93)], 12, 'machine_hi', cap0='machine_dk', cap1='machine_hi')

def cell(b):
    """A fuel cell, its foot at the middle of its cradle: a glowing body between a steel foot and a neck."""
    lathe_z(b, 0, 0, 0, [(0, .11), (.06, .135), (.23, .135), (.3, .08)], 6, ['machine_hi', 'cell', 'machine_hi'], cap1='machine_hi')

def part(name, draw):
    """A library part drawn in metres (kit.part_def), in cells in the file."""
    def fn(b):
        with b.at(scale=K): draw(b)
        mats(b)
    return kit.part_def(name, fn)

def board(b):
    """Module parts, what the other recipe makes: a tray with a stack of boards and two chips, lit."""
    b.box(0, 0, 0, .42, .5, .07, 'machine', top='machine_dk', chamfer=.02)
    for k in range(2): b.box(0, 0, .07 + k * .07, .34, .4, .04, 'machine_hi', top='machine')
    for x, y in ((-.08, .08), (.09, -.09)): b.box(x, y, .18, .12, .12, .06, 'machine_dk', top='cell')

part('lab_cell', cell)
part('lab_board', board)
for _L in LEVELS:
    part('lab_coll_%d' % _L, lambda b, L=_L: collector(b, L))
    part('lab_tank_%d' % _L, lambda b, L=_L: tank(b, L))
    part('lab_liquid_%d' % _L, lambda b, L=_L: liquid(b, L))

# ---------------------------------------------------------------- craft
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

CRAFT_S = (.74, .82, .9, .96, 1.0)                                       # how big the bench is, per level
def crafter_bench(b, rnd, L):
    with b.at(scale=CRAFT_S[L - 1]): crafter(b, rnd)
# what grows round the bench: objects of their own, so a press between them reaches the store behind
def crafter_cabinet(b, rnd, L):
    s = CRAFT_S[L - 1]; b.box(0, .98, 0, 3.3 * s, .34, 1.1 + .3 * L, 'machine', top='machine_dk', chamfer=.04)
    if L >= 3:
        for k in range(L): dec(b, -1.3 * s + k * .28, .806, .95 + .3 * L, .16, .08, 'led_g')
def crafter_hood(b, rnd, L): b.box(0, .5, 2.42, 3.3, 1.2, .14, 'machine_hi', top='machine'); b.box(0, -.11, 2.44, 3.0, .03, .08, 'line_craft')
def crafter_duct(e): return lambda b, rnd, L: b.cyl((e * 1.45, .98, 2.6), (e * 1.45, .98, H - .1), .1, .1, 8, 'copper', cap1='copper')

QX, QP = -2.68, .765                                                      # the queue: its left end, a slot's pitch
def queue(b, rnd, L):
    """The queue along the front: a conveyor of slots, one job each; it grows to the right."""
    n = QUEUE + L - 1; w = n * QP
    with b.at((QX + w / 2, 0, 0)):
        b.box(0, 0, 0, w, 1.6, .42, 'machine_dk', top='black', chamfer=.05); b.box(0, -.815, .06, w * .97, .03, .05, 'line_craft')
        for e in (-1, 1): b.box(e * (w / 2 + .02), 0, 0, .1, 1.7, .5, 'machine')
        for k in range(n):
            x = -w / 2 + (k + .5) * QP; b.box(x, 0, .42, QP - .1, 1.36, .05, 'machine_hi')
            b.box(x, .5, .47, QP - .22, .1, .05, 'machine_dk'); dec(b, x, -.804, .26, QP - .3, .09, 'pip_off')

CELL = .42                                                                # a cell's place in the store: its pitch across and up
def store_at(L):
    """Where the store's cells stand at a level, in the order they fill up: (x, height) of each foot, from the top left (the crafter hides the lowest rows); and its width and rows. The top level leaves room for its display."""
    c = HOLDS[L - 1]; cols = (4, 5, 7, 10, 13)[L - 1]; w = cols * CELL + .2
    free = lambda r, k: .16 + r * CELL < 2.4 or abs(-w / 2 + .1 + (k + .5) * CELL) > 1.4
    at = [(r, k) for r in range(12) for k in range(cols) if free(r, k)][:c]
    return [(-w / 2 + .1 + (k + .5) * CELL, .16 + r * CELL) for r, k in sorted(at, key=lambda p: (-p[0], p[1]))], w, at[-1][0] + 1

def store(b, rnd, L):
    """The cell store on the wall (y 0, the room at -y), empty: a dark bay with a cradle for every cell it holds. The cells are parts of their own (lab_cell): the game shows as many as are stored."""
    at, w, rows = store_at(L); h = rows * CELL + .2
    b.box(0, -.21, 0, w, .42, h, 'machine_dk', top='machine'); b.box(0, -.3, h, w + .06, .62, .06, 'machine_hi')
    for e in (-1, 1): b.box(e * (w / 2 + .03), -.32, 0, .08, .62, h, 'machine')
    for r in range(rows): b.box(0, -.52, .11 + r * CELL, w - .02, .24, .05, 'machine')
    for x, z in at: dec(b, x, -.436, z + .17, .3, .26, 'black'); b.cyl((x, -.54, z), (x, -.54, z + .035), .16, .16, 6, 'machine_dk', cap1='black')

# ---------------------------------------------------------------- research
TREE = [(0, 0, 0)] + [(.4 * math.cos(a), .4 * math.sin(a), 1) for a in (.4, 2.0, 3.6, 5.2)] + [(.74 * math.cos(a), .74 * math.sin(a), 2) for a in (.05, .75, 1.7, 2.35, 3.25, 3.95, 4.85, 5.55)]
def table(b, rnd, L):
    """The research table: the tree of what you know floats over it."""
    r = 1.1 + .16 * L
    b.prism(circle(r * .72, 8), 0, .5, 'machine_dk'); b.prism(circle(r, 8), .5, .8, 'machine_dk', top='black', bevel=.06); b.prism(circle(r * .84, 8), .8, .83, 'machine', top='screen_dk')
    for k in range(8):
        a = pi / 8 + k * pi / 4
        with b.at((r * .93 * math.cos(a), r * .93 * math.sin(a), .8), rz=a): b.box(0, 0, 0, .08, r * .34, .025, 'line_gas' if k < L + 3 else 'machine_hi')
    n = (5, 7, 9, 11, 13)[L - 1]
    for i, (x, y, t) in enumerate(TREE[:n]):
        z = 1.05 + .2 * t; b.ico(1, (.15, .1, .075)[t], lambda c, m, j, i=i: 'led_a' if i % 3 == 0 else 'holo', center=(x * r, y * r, z))
        if i: p = TREE[0 if t == 1 else 1 + (i - 5) // 2]; b.cyl((p[0] * r, p[1] * r, 1.05 + .2 * p[2]), (x * r, y * r, z), .016, .016, 3, 'led_a')

def scanner(b, rnd, L):
    s = .72 + .06 * L
    lathe_z(b, 0, 0, 0, [(0, .78 * s), (.12, .78 * s), (.62, .56 * s), (.7, .62 * s)], 10, ['machine_dk', 'machine', 'machine_dk'], cap1='holo')
    b.ico(1, .27 * s, lambda c, n, i: 'sample', jitter=.3, seed=9, scale=(.8, .8, 1.2), center=(0, 0, .72 + .42 * s))
    for k in range(1 + (L > 1) + (L > 3)): z = .86 + k * .3; b.ring(circle(.6 * s, 14), circle(.54 * s, 14), z, z + .05, 'led_c')
    for e in (-1, 1): b.box(e * .72 * s, 0, 0, .13, .3, 1.6, 'machine_hi'); b.box(e * .72 * s, 0, 1.6, .2, .36, .1, 'machine_dk')

def booth(b, rnd, L):
    """The language booth: a glass cell with a listening post, the glyphs of the races on its back wall."""
    h = 1.75 if L < 4 else 2.1
    b.box(0, 0, 0, 1.8, 1.6, .12, 'machine_dk', top='fabric')
    for e in (-1, 1): b.box(e * .87, 0, .12, .05, 1.54, h, 'glass_tint'); b.box(e * .87, -.77, .12, .08, .08, h, 'machine_hi')
    b.box(0, .77, .12, 1.76, .06, h, 'machine'); b.box(0, .46, h + .125, 1.84, .6, .07, 'machine_dk')
    b.cyl((0, .2, .12), (0, .2, 1.0), .07, .05, 6, 'machine_hi', cap1='machine_dk'); b.box(0, .2, 1.0, .5, .3, .09, 'machine_dk', top='black', chamfer=.02); dec(b, -.0, .045, 1.045, .34, .04, 'led_a')   # a listening post: a thin stand with a slate that shows one line
    for e in (-1, 1): b.box(e * .42, .4, .95, .1, .22, .3, 'black')
    for k in range(L + 1): x, z = -.62 + (k % 3) * .62, h - .2 - (k // 3) * .4; dec(b, x, .735, z, .24, .05, 'led_a'); dec(b, x + (-.07, .07, 0)[k % 3], .735, z, .05, .26, 'led_a')

def bench(b, rnd, L):
    b.box(0, 0, 0, 2.5, .8, .82, 'machine', top='machine_hi', chamfer=.04)
    for k in range(3): dec(b, -.8 + k * .8, -.405, .5, .62, .4, 'machine_dk')
    b.box(-.8, .05, .82, .4, .34, .4, 'part_b', chamfer=.03); b.cyl((0, .1, .82), (0, .1, 1.3), .05, .05, 6, 'machine_hi'); b.box(0, -.02, 1.24, .16, .4, .14, 'black'); b.box(0, 0, .82, .34, .34, .05, 'black')
    for k in range(4): lathe_z(b, .55 + k * .18, .05, .82, [(0, .06), (.2, .06), (.26, .03)], 6, 'glass'); b.cyl((.55 + k * .18, .05, .83), (.55 + k * .18, .05, .94), .05, .05, 6, ('sample', 'cell', 'led_a', 'spec_liq')[k], cap1='screen_g')

def datawall(b, rnd, L):
    """Racks of data on the wall: one more row per level (the wall at y 0)."""
    w, rows = 5.7, (1, 2, 2, 3, 4)[L - 1]; h = .25 + rows * 1.0; n = 6
    b.box(0, -.2, 0, w, .38, h, 'machine_dk', top='machine')
    for k in range(n):
        for r in range(rows):
            x, z = -w / 2 + (k + .5) * w / n, .7 + r * 1.0; dec(b, x, -.394, z, w / n - .1, .86, 'black')
            for q in range(4): dec(b, x - .16 + .1 * ((k + q) % 3), -.4, z - .26 + q * .17, .3 + .1 * (q % 2), .045, ('screen', 'led_a', 'led_c', 'led_g')[(k * 3 + q + r) % 4])

def specimen(b, rnd):
    """The creature tank: green liquid, a creature in it, a console."""
    r, h = .72, 2.5
    lathe_z(b, 0, 0, 0, [(0, r * 1.25), (.2, r * 1.25), (.34, r * 1.08)], 14, 'machine_dk', cap1='machine')
    lathe_z(b, 0, 0, .34, [(0, r), (h, r)], 14, 'glass'); lathe_z(b, 0, 0, .35, [(0, r * .92), (h * .9, r * .92)], 14, 'spec_liq', cap1='spec_liq')
    collar(b, 0, 0, .34, r, .1, 'machine_hi', 14); lathe_z(b, 0, 0, .34 + h, [(0, r * 1.08), (.22, r * 1.08), (.34, r * .6)], 14, ['machine', 'machine_dk'], cap1='machine_dk')
    b.ico(1, .36, lambda c, n, i: 'creature' if i % 3 else 'creature2', jitter=.28, seed=4, scale=(1, 1, 1.35), center=(0, 0, 1.95))
    for k in range(5): a = k * 2 * pi / 5 + .4; b.cyl((.18 * math.cos(a), .18 * math.sin(a), 1.65), (.42 * math.cos(a + .4), .42 * math.sin(a + .4), .75), .05, .012, 4, 'creature2')
    bubbles(b, rnd, 0, 0, .5, h * .85, r * .7, 7)

# ---------------------------------------------------------------- the room
def lane(k): return -3.06 + .08 * k
def floor_pipe(k):
    """The corners of gas k's floor pipe (x, y, metres): from its tank's end to its lane, along the lane, to the crafter's side. No pipe crosses another."""
    y = CRAFT[1] + .22 - .15 * k; return [(-4.98, ROWS[k]), (lane(k), ROWS[k]), (lane(k), y), (-1.2, y)]

def flat(b, x, y, w, d, m, z=.004): decal_rect(b, (x, y, z), (w, d), (0, 0, 1), m)

def shell(b, rnd):
    """Floors, walls, light lines, pillars, the marked places the machines grow into, the floor pipes and the displays' bodies."""
    for x0, x1, z in ((-W / 2, X1, 'gas'), (X1, X2, 'craft'), (X2, W / 2, 'res')):
        m = (x0 + x1) / 2; w = x1 - x0
        b.box(m, 0, -.2, w, D, .2, 'floor_' + z); b.box(m, D / 2 + .15, -.2, w, .3, H + .2, 'wall_' + z, top='beam')
        for k in range(1, 5): flat(b, x0 + k * w / 5, 0, .02, D, 'seam', .002)
        for k in range(1, 6): flat(b, m, -D / 2 + k * D / 6, w, .02, 'seam', .002)
        for k in range(4): dec(b, x0 + (k + .5) * w / 4, D / 2 - .004, 2.3, w / 4 - .12, 4.1, 'skirt')
        dec(b, m, D / 2 - .012, .05, w, .05, 'line_' + z); dec(b, m, D / 2 - .012, H - .12, w, .04, 'line_' + z)
    for e in (-1, 1):
        b.box(e * (W / 2 + .15), 0, -.2, .3, D + .6, H + .2, 'wall_gas', top='beam'); decal_rect(b, (e * (W / 2 - .008), 0, .05), (D, .05), (-e, 0, 0), 'line_gas' if e < 0 else 'line_res')
        x = X1 if e < 0 else X2; b.box(x, D / 2 - .16, 0, .32, .32, H, 'beam', chamfer=.04); flat(b, x, 0, .07, D, 'line_craft', .006)
    ln = tank_size(10)[1]; r = tank_size(10)[0]
    for k, g in enumerate(GAS):                                         # the marked place of each tank, the pipe to the crafter
        x, y = TX + ln / 2, ROWS[k]
        for e in (-1, 1): flat(b, x, y + e * (r + .02), ln, .04, 'machine_hi', .005); flat(b, x + e * ln / 2, y, .04, r * 2, 'machine_hi', .005)
        for q in range(3): flat(b, TX + ln - .25 - q * .22, y - r + .22, .1, .26, 'hazard', .005)
        pts = [(px, py, .045) for px, py in floor_pipe(k)]; b.pipe(pts, .034, 'pipe', 6)
        frame_screen(b, g, -4.06, y - .12, .47, 1.84, .97)
    qw = (QUEUE + 4) * QP
    for e in (-1, 1): flat(b, QX + qw / 2, -2.4 + e * .84, qw, .035, 'hazard', .005)
    for a in range(8):                                                   # a ring round the table's full size
        with b.at((*TABLE, 0), rz=(a + .5) * pi / 4): flat(b, 1.92, 0, .05, 1.3, 'line_res', .005)
    for x, y, w, d in ((8.12, -2.42, 1.9, 1.7), (4.95, -2.87, 2.6, .9)):       # the places of the booth and the bench
        for e in (-1, 1): flat(b, x + e * w / 2, y, .04, d, 'line_res', .005); flat(b, x, y + e * d / 2, w, .04, 'line_res', .005)
    frame_screen(b, 'crafter', 0, -.95, .56, 3.7, 1.4); frame_screen(b, 'rack', 0, -3.5, .36, 3.0, .8); frame_screen(b, 'specimen', 4.1, 1.2, .62, 1.7, .66)
    frame_screen(b, 'store', 0, D / 2 - .95, 3.75, 2.5, 1.5, 'wall'); frame_screen(b, 'desk', 6.27, D / 2 - .95, 3.75, 5.2, 1.5, 'wall')

# the machines with levels: (name, [(where in metres, how it is drawn, from which level)])
LEVELLED = [('crafter', [(CRAFT, crafter_bench, 1), (CRAFT, crafter_cabinet, 2), (CRAFT, crafter_hood, 4), (CRAFT, crafter_duct(-1), 5), (CRAFT, crafter_duct(1), 5)]), ('rack', [((0, -2.4), queue, 1)]), ('store', [((0, D / 2), store, 1)]),
            ('desk', [(TABLE, table, 1), ((8.3, 2.0), scanner, 1), ((6.27, D / 2), datawall, 1), ((8.12, -2.42), booth, 2), ((4.95, -2.87), bench, 3)])]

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
    root = _empty(name, None, (0, 0, 0)); rnd = random.Random(1)
    _mesh('lab_room', root, lambda b: shell(b, rnd))
    for sid, (x, y, z, w, h) in SCREENS.items():                         # the object itself leans, so its box is flat: the game lays its canvas on it
        ob = _mesh('screen_' + sid, root, lambda b, w=w, h=h: dec(b, 0, 0, 0, w, h, 'screen_dk'))
        ob.location = _cells((x, y, z)); ob.rotation_euler.x = -LEAN
    for mname, parts in LEVELLED:
        top = _empty('lab_' + mname, root, _cells((*parts[0][0], 0)), alts=True)
        for L in MLEVELS:
            lv = _empty('lab_%s_%d' % (mname, L), top, (0, 0, 0), level=L); base = parts[0][0]
            for n, (at, draw, first) in enumerate(parts):
                if L < first: continue
                _mesh('lab_%s_%d_%d' % (mname, L, n), lv, lambda b, d=draw: d(b, random.Random(2), L), (at[0] - base[0], at[1] - base[1]))
            if mname == 'rack':                                         # a waiting job stands on each slot: both kinds lie there, the game shows the one it makes
                for k in range(QUEUE + L - 1):
                    job = _empty('job_%d_%d' % (L, k), lv, _cells((QX + (k + .5) * QP, 0, .47)))
                    _copy('lab_cell', job, (0, 0, 0)); _copy('lab_board', job, (0, 0, 0))
            if mname == 'store':
                for x, z in store_at(L)[0]: _copy('lab_cell', lv, _cells((x, -.54, z + .035)))
    _mesh('lab_specimen', root, lambda b: specimen(b, random.Random(2)), (4.2, 2.25))
    for k, g in enumerate(GAS):
        slot = _empty('lab_collector_' + g, root, _cells((SLOTS[k], D / 2, 0)), alts=True)
        tx, ty = TX - SLOTS[k], ROWS[k] - D / 2
        for L in LEVELS:
            lv = _empty('lab_collector_%s_%d' % (g, L), slot, (0, 0, 0), level=L); r, ln = tank_size(L)
            _copy('lab_coll_%d' % L, lv, (0, 0, 0)); _copy('lab_tank_%d' % L, lv, _cells((tx, ty, 0))); _copy('lab_liquid_%d' % L, lv, _cells((tx + .17, ty, tank_z(L))))
            _empty('light_gas_%s_%d' % (g, L), lv, _cells((tx + ln * .4, ty, tank_z(L))))      # the liquid's glow (the game tints it with the gas)
        for n, (x, y) in enumerate(floor_pipe(k)): _empty('flow_%s_%d' % (g, n), root, _cells((x, y, .045)))
    for n, (kind, p) in enumerate(LAMPS): _empty('light_%s_%d' % (kind, n), root, _cells(p))   # light_<kind>_<n>, as the ships' lamps
    return root

# the room's lamps (data/lights.json): a ceiling light per third
LAMPS = [('cool', (-6.2, .5, H - .4)), ('lab', (0, .5, H - .4)), ('cool', (6.2, .5, H - .4))]

def pose(root, levels=None, fills=None, mlevel=None):
    """The model as the pictures show it: one level per gas (LAB_LEVELS, default 7,5,3,1), the machines at LAB_MACHINES (default 3), the liquids filled
    to LAB_FILLS, the store to LAB_CELLS (.6) and tinted in the gases' own colours, as the game does. Pictures only: the export keeps every level, white liquids and full parts."""
    levels = levels or [int(x) for x in os.environ.get('LAB_LEVELS', '7,5,3,1').split(',')]
    fills = fills or [float(x) for x in os.environ.get('LAB_FILLS', '.8,.55,.4,.2').split(',')]
    mlevel = mlevel or int(os.environ.get('LAB_MACHINES', '3'))
    for mname, _ in LEVELLED:
        for L in MLEVELS:
            if L == mlevel: continue
            lv = next(o for o in root.children_recursive if o.name == 'lab_%s_%d' % (mname, L))
            for o in [lv] + list(lv.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    cells = sorted((o for o in root.children_recursive if o.get('part') == 'lab_cell' and not (o.parent and o.parent.name.startswith('job_'))), key=lambda o: (-round(o.location.z, 4), o.location.x))
    for o in cells[round(len(cells) * float(os.environ.get('LAB_CELLS', '.6'))):]: bpy.data.objects.remove(o, do_unlink=True)      # the store part full, as the game shows it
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
                if o.get('part', '').startswith('lab_liquid'): o.scale.x = max(.02, fills[k])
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
    the frame. Args: <out dir> [gas levels] [fills] [machines' level]."""
    args = sys.argv[sys.argv.index('--') + 1:]
    out = args[0]
    os.makedirs(out, exist_ok=True)
    import catalog
    sc = kit.scene()
    root = catalog.build('lab')
    pose(root, [int(x) for x in args[1].split(',')] if len(args) > 1 else None, [float(x) for x in args[2].split(',')] if len(args) > 2 else None, int(args[3]) if len(args) > 3 else None)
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
