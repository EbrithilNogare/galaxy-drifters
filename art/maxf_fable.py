# The Max Fighter, a second design ("Max Fighter Fable High", spec art/specs/max_fighter_fable_high.md): the class's plan, floors, grid and
# slots (plan.js -> VARIANTS), everything else thought through again from the recipe (docs/design/06-art-style.md -> Ship model recipe).
# The Debug model viewer shows it next to the class's own model (art/fleet.py); the game flies that one.
# Units: grid cells (1 = 7.27 m); S.u(m) turns metres into units.
import math
from mathutils import Vector
from shipkit import (Loft, mirror, lerp_table, hexagon, engine_mount, blade, decal_rect, slope_dashes, bridge, portholes,
                     deck_core, Props, person, GLASS, LAB_NAMES, _gpart, _g_box, _g_mast, _g_tank, _g_conduit)
from fleet import ROOM_H, sofa, bed, treadmill, weights, washroom

ID = 'max_fighter_fable_high'

# ================================================================= HULL
# A destroyer built round its module bay. From the nose: the lab's gas scoop between two guide horns, a low foredeck over the lab, the
# citadel (deck 2) rising behind a glass visor, the gabled roof of bay doors over the grid, the engine house with its radiator fantail.
# Four gun batteries on pylons: in each the pair of guns nearer the waist stands 2 m higher and fires over the end pair.
LOW = [(6.874, (.12, .28)), (6.25, (-.05, .20)), (5.0, (-.25, .10)), (3.5, (-.45, 0)), (-3.75, (-.42, 0)), (-5.187, (-.25, .05))]   # y -> keel z, chine z
FORE = [(6.874, (.44,)), (6.45, (.74,)), (5.549, (.74,))]                                # y -> the foredeck's z: it dips into the scoop at the nose
DECK = .74                                                                               # the lower hull's top: the ledge round the citadel
ROOF, RIDGE, BRIDGE, HOUSE = 1.68, .3, 2.25, 2.3                                                   # roof z over the grid (its edge) and how far its ridge rises, roof z of the bridge block and of the engine house
# the citadel: y -> (half width, wall top z, roof z, roof edge inset). It starts as a lip on the foredeck and rises to the roof over the grid.
UP = [(5.549, (.8, .80, .88, .12)), (5.2, (1.6, .92, 1.15, .32)), (5.0, (1.75, 1.05, 1.4, .4)), (4.55, (2.05, 1.4, 1.95, .5)), (4.2, (2.283, 1.55, BRIDGE, .5)),
      (3.78, (2.563, 1.55, BRIDGE, .5)), (3.5, (2.75, 1.38, ROOF, .5)), (-3.45, (2.75, 1.38, ROOF, .5)), (-3.62, (2.75, 1.6, HOUSE, .5)), (-3.75, (2.75, 1.6, HOUSE, .5)),
      (-4.35, (2.5, 1.6, HOUSE, .5)), (-5.187, (2.1, 1.25, 1.52, .4))]
GABLE = [(3.78, (0,)), (3.5, (RIDGE,)), (-3.45, (RIDGE,)), (-3.62, (0,))]                    # y -> the roof's ridge over its edges: only over the module bay
BODY = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_base_dark', 'metal_mid', 'paint_base_dark', 'paint_base', 'paint_base', 'paint_base',
        'paint_base', 'paint_base_dark', 'metal_mid', 'paint_base_dark', 'paint_base_dark', 'paint_base_dark']
NOSE = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark', 'paint_base_dark', 'paint_base_dark']
POD = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark', 'paint_base_dark', 'paint_base_dark']
GUN_X, MOUNT = (4.5, 6.1), .25
LOW_TOP, HIGH_TOP = 1.5, 1.78                                                            # a battery's two terraces (roof z)
# a battery's roof along y (nose to stern) and its two gun rows (y, terrace): the front pods, then the rear pods
TOPS = [[(5.75, (1.42,)), (5.25, (LOW_TOP,)), (3.85, (LOW_TOP,)), (3.6, (HIGH_TOP,)), (2.125, (HIGH_TOP,)), (1.625, (1.7,))],
        [(-.875, (1.7,)), (-1.375, (HIGH_TOP,)), (-2.8, (HIGH_TOP,)), (-3.05, (LOW_TOP,)), (-4.375, (LOW_TOP,)), (-4.875, (1.42,))]]
ROWS = [(4.75, LOW_TOP), (2.65, HIGH_TOP), (-1.85, HIGH_TOP), (-3.95, LOW_TOP)]
GUNS = [(sx * x, y, t) for sx in (-1, 1) for y, t in ROWS for x in GUN_X]
PYLON = (-.02, .84)                                                                      # a pylon's bottom and top z

def upper(S):
    """The outline of deck 2 (the citadel where a crew can stand under its roof): right half from the nose, mirrored."""
    return mirror([(1.15, 5.3)] + [(v[0], y) for y, v in UP[2:]])

def facing_out(b, start):
    """The faces from index `start` on look away from their own middle: a shell left open where nobody sees it (no underside, no end caps)."""
    vs = [Vector(b.v[k]) for f in b.f[start:] for k in f]
    c = sum(vs, Vector()) / len(vs)
    for i in range(start, len(b.f)):
        pts = [Vector(b.v[k]) for k in b.f[i]]
        b.decals.append((i, sum(pts, Vector()) / len(pts) - c))

def slab(b, x0, y0, x1, y1, z0, z1, m, top, inset=.04):
    """A raised plate lying on a roof: four sloped sides and a top, no underside."""
    n = len(b.f)
    lo = [b.vert(p) for p in ((x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0))]
    hi = [b.vert(p) for p in ((x0 + inset, y0 + inset, z1), (x1 - inset, y0 + inset, z1), (x1 - inset, y1 - inset, z1), (x0 + inset, y1 - inset, z1))]
    for k in range(4): b.face((lo[k], lo[(k + 1) % 4], hi[(k + 1) % 4], hi[k]), m)
    b.face(hi, top)
    facing_out(b, n)

def mount(b, x, y, z, h, r=.34):
    """A laser slot (recipe 5): a raised hexagonal mount, so the gun turns 360 degrees over everything near it; empty, it shows a dark top."""
    n = len(b.f)
    lo = [b.vert((px, py, z - .02)) for px, py in hexagon(r, x, y)]; hi = [b.vert((px, py, z + h - .004)) for px, py in hexagon(r - .05, x, y)]
    for k in range(6): b.face((lo[k], lo[(k + 1) % 6], hi[(k + 1) % 6], hi[k]), 'paint_base_dark')
    b.face(hi, 'metal_black')
    facing_out(b, n)
    b.anchor('laser', (x, y, z + h))

def pylon(b, x0, x1, yc, r):
    """A pylon between the body and a battery: a box girder along x with a flat top to walk on. The crew passage runs inside it."""
    z0, z1 = PYLON
    prof = [(-r, z0 + .2), (-r * .5, z0), (r * .5, z0), (r, z0 + .2), (r, z1 - .12), (r * .68, z1), (-r * .68, z1), (-r, z1 - .12)]
    mats = ['metal_dark', 'metal_dark', 'metal_dark', 'metal_mid', 'metal_mid', 'paint_base', 'metal_mid', 'metal_mid']
    n = len(b.f)
    a = [b.vert((x0, yc + dy, z)) for dy, z in prof]; c = [b.vert((x1, yc + dy, z)) for dy, z in prof]
    for k in range(8):
        b.face((a[k], a[(k + 1) % 8], c[(k + 1) % 8], c[k]), mats[k])
    facing_out(b, n)                                                                      # its ends are inside the body and the battery

def hull(b, S):
    def sec(y, x0, w):
        zb, za = lerp_table(LOW, y); wu, zw, zr, ri = lerp_table(UP, y)
        wb = .42 * w
        right = [(wb, zb), (w, za), (w - .07, DECK - .08), (w - .16, DECK), (wu, DECK + .02), (wu, zw), (wu - ri, zr)]
        return [(-wb, zb)] + right + [(0, zr + lerp_table(GABLE, y)[0])] + [(-x, z) for x, z in right[::-1][:-1]]
    H = Loft(b, S.body[0], [y for y, _ in UP], sec, BODY, cap='metal_dark')
    def nose(y, x0, w):
        zb, za = lerp_table(LOW, y); zd = lerp_table(FORE, y)[0]
        wb = .42 * w
        return [(-wb, zb), (wb, zb), (w, za), (w - .07, zd - .08), (w - .16, zd), (-(w - .16), zd), (-(w - .07), zd - .08), (-w, za)]
    N = Loft(b, S.body[0], [6.874, 6.45, 6.25, 5.549], nose, NOSE, cap='paint_base_dark')

    # nose: the lab's gas scoop (a dark grille on the foredeck's front slope) between the two guide horns of the plan's notch
    slope_dashes(b, N, 4, 5, 6.85, 6.49, 1, .27, .73, 'metal_black', fill=1.0)
    for k in range(3):
        slope_dashes(b, N, 4, 5, 6.78 - k * .1, 6.75 - k * .1, 1, .29, .71, 'metal_mid', fill=1.0, out=.012)
    b.sym(lambda: blade(b, [(1.0, 7.1875), (1.0625, 7.1875), (1.2, 6.2), (.5, 6.2)], .3, .6, 1.15, 'paint_2_dark', 'paint_2'))
    # foredeck: the docking hatch over the lab's lobby, a lamp either side
    decal_rect(b, (0, 5.95, DECK + .006), (.5, .5), (0, 0, 1), 'hazard')
    decal_rect(b, (0, 5.95, DECK + .014), (.36, .36), (0, 0, 1), 'metal_black')
    for sx in (-1, 1): decal_rect(b, (sx * .95, 5.7, DECK + .006), (.07, .07), (0, 0, 1), 'lamp_y')

    # the visor: bridge panes across the canopy's front slope and down both cheeks; portholes of the cabins along the roof's shoulders
    for i, j in ((7, 8), (8, 9)):
        for k in range(3):
            slope_dashes(b, H, i, j, 5.42, 5.06, 1, .1 + k * .3, .34 + k * .3, GLASS, fill=1.0, out=.016)
            slope_dashes(b, H, i, j, 3.73, 3.57, 1, .14 + k * .29, .36 + k * .29, GLASS, fill=1.0, out=.01)   # the bay master's windows look aft over the bay doors
    for i, j in ((6, 7), (9, 10)):
        bridge(b, H, i, j, 4.62, 3.86, 4, .2, .8)
        for y0, y1, n in ((3.25, 1.75, 4), (1.45, -1.05, 6), (-1.35, -3.1, 4)):
            portholes(b, H, i, j, y0, y1, n, .34, .62)
        slope_dashes(b, H, i, j, -3.7, -4.3, 4, .2, .8, 'metal_black', fill=.5)             # the engine house's side intakes

    # the director tower behind the bridge: the ship's rangefinder and main sensor, its highest point
    b.lathe((0, 4.0, BRIDGE - .04), (0, 4.0, BRIDGE + .86), [(0, .34), (.5, .26), (.56, .42), (.8, .42), (1, .22)], 6,
            ['paint_base_dark', 'metal_mid', 'paint_1', 'metal_dark'], cap1='metal_black', phase=math.pi / 6)
    decal_rect(b, (0, 4.0, BRIDGE + .868), (.12, .12), (0, 0, 1), 'lamp_b')

    # the module bay: on each slope of the roof seven armoured doors, one over every row of the grid, opened to crane a module in
    def doors():
        with b.at((0, 0, ROOF + RIDGE), ry=math.atan2(RIDGE, 2.25)):                       # in the slope of the roof: x runs down it from the ridge
            slab(b, .12, -3.4, 2.12, 3.4, -.02, .06, 'paint_1_dark', 'paint_1')
            for k in range(6): decal_rect(b, (1.12, 2.5 - k, .068), (1.9, .05), (0, 0, 1), 'metal_black')
            decal_rect(b, (2.2, 0, .008), (.05, 6.7), (0, 0, 1), 'paint_2')               # the crane rail's line along the doors
    b.sym(doors)
    b.box(0, 0, ROOF + RIDGE - .04, .2, 6.84, .12, 'metal_dark', top='metal_mid')          # the ridge beam: hinges and cable trunk

    # engine house: two radiator plates on its top, louvres down the fantail, four engine slots in the stern plate
    def plates():
        slab(b, .345, -4.28, 2.095, -3.68, HOUSE - .02, HOUSE + .05, 'paint_1_dark', 'paint_1')
        for k in range(3): decal_rect(b, (.72 + k * .5, -3.98, HOUSE + .058), (.3, .46), (0, 0, 1), 'metal_black')
    b.sym(plates)
    for i, j in ((7, 8), (8, 9)): slope_dashes(b, H, i, j, -4.5, -5.1, 4, .14, .86, 'metal_black', fill=.5)
    for x, z in S.engine_slots():
        engine_mount(b, x, z, S.end - .002, .36)

    # pylons and batteries
    def side():
        for k, bar in enumerate(S.bars):
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            pylon(b, bar['x0'] + .1, bar['x1'] + .1, yc, r)
            xm = (3.0 + 3.875) / 2
            if k == 0:                                                                    # the crew airlock on the front pylon: out to the guns
                decal_rect(b, (xm, yc, PYLON[1] + .006), (.46, .46), (0, 0, 1), 'hazard')
                decal_rect(b, (xm, yc, PYLON[1] + .014), (.32, .32), (0, 0, 1), 'metal_black')
            else:
                decal_rect(b, (xm, yc, PYLON[1] + .006), (.5, .07), (0, 0, 1), 'lamp_y')
        for poly, tops in zip(S.pods, TOPS):
            ys = sorted({y for _, y in poly} | {y for y, _ in tops[1:-1]}, reverse=True)
            ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
            def psec(y, x0, x1):
                t = lerp_table(tops, y)[0]; c = (x0 + x1) / 2
                return [(c - .5, -.22), (c + .5, -.22), (x1, .1), (x1 - .08, 1.0), (x1 - .42, t), (x0 + .2, t), (x0, t - .22), (x0, .1)]
            Loft(b, poly, ys, psec, POD)
            front = tops[3][1][0] > tops[2][1][0]                                         # a front battery: its upper terrace is the rear half
            ya, yb = (tops[4][0] + .12, tops[3][0] - .1) if front else (tops[2][0] + .1, tops[1][0] - .12)
            slab(b, 4.1, ya, 6.44, yb, HIGH_TOP - .02, HIGH_TOP + .05, 'paint_1_dark', 'paint_1')   # armour over the upper pair
            ye = yb if front else ya                                                      # the terrace's edge: an accent line
            decal_rect(b, (5.3, ye + (.06 if front else -.06), HIGH_TOP + .006), (2.3, .06), (0, 0, 1), 'paint_2')
            ya, yb = (tops[2][0] + .1, tops[1][0] - .05) if front else (tops[4][0] + .05, tops[3][0] - .1)
            slab(b, 4.1, ya, 6.44, yb, LOW_TOP - .02, LOW_TOP + .05, 'paint_1_dark', 'paint_1')     # and over the lower pair
            ym = ROWS[0][0] if front else ROWS[3][0]                                      # the charge hatch between the lower pair
            decal_rect(b, (5.3, ym, LOW_TOP + .056), (.44, .44), (0, 0, 1), 'hazard')
            decal_rect(b, (5.3, ym, LOW_TOP + .064), (.3, .3), (0, 0, 1), 'metal_black')
        for f in S.fins:                                                                  # the plan's fins: the batteries' radiator vanes
            blade(b, f, .25, .7, 1.4, 'paint_2_dark', 'paint_2')
    b.sym(side)
    for sx, m in ((1, 'lamp_g'), (-1, 'lamp_r')):                                         # navigation lights on the outer corners
        for y in (5.3, -4.42):
            decal_rect(b, (sx * 6.3, y, LOW_TOP + .056), (.1, .1), (0, 0, 1), m)
    for x, y, t in GUNS:                                                                  # 16 laser slots, four on every battery
        mount(b, x, y, t, MOUNT)
    return H, [(x, y, t + MOUNT) for x, y, t in GUNS]

# ================================================================= DETAIL (the player's ship only)
# No machinery fields: every piece is placed by hand and has a job (spec -> Detail).
def detail(b, S):
    u = S.u
    # the module crane: a gantry on two rails along the bay, parked aft; it lowers a module through an open bay door into the grid
    for sx in (-1, 1):
        b.box(sx * 2.19, 0, ROOF + .005, .07, 6.7, .07, 'metal')
        b.box(sx * 2.19, -2.6, ROOF + .075, .16, .34, .5, 'metal_mid')
    b.box(0, -2.6, ROOF + .575, 4.7, .24, .14, 'hazard', top='metal_dark')
    b.box(-.8, -2.6, ROOF + .42, .4, .34, .155, 'metal_dark'); b.box(-.8, -2.6, ROOF + .715, .3, .26, .1, 'metal_mid', top='lamp_y')
    def rams():                                                                           # a ram at every seam lifts the two doors beside it
        with b.at((0, 0, ROOF + RIDGE), ry=math.atan2(RIDGE, 2.25)):
            for k in range(6): b.box(.28, 2.5 - k, .055, .16, .22, .07, 'metal')
    b.sym(rams)
    # the bridge roof: a dish to port, a whip aerial either side of the director tower
    b.lathe((-1.25, 4.0, BRIDGE), (-1.25, 4.0, BRIDGE + u(2.4)), [(0, u(.5)), (.5, u(.5)), (.55, u(2.3)), (1, u(2.7))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')
    for sx, lamp in ((-1, 'lamp_r'), (1, 'lamp_g')):
        b.place(_g_mast(lamp), (sx * 1.72, 3.9, BRIDGE), 0, (u(4), u(4), u(5)))
    # the foredeck: the four gas bottles the scoop fills (one per collector of the lab below), two mooring winches
    for k in range(4):
        b.place(_gpart('tank', _g_tank), (-.45 + k * .3, 6.22, DECK), 0, (.2, .34, .2))
    for sx in (-1, 1):
        b.place(_g_box('metal_mid'), (sx * .78, 5.72, DECK), 0, (.3, .3, .16))
    # the engine house: the coolant header between the radiator plates, a stern light either side
    b.place(_gpart('tank', _g_tank), (0, -3.98, HOUSE - .01), 0, (.5, .62, .5))
    for sx, lamp in ((-1, 'lamp_r'), (1, 'lamp_g')):
        b.place(_g_mast(lamp), (sx * 2.16, -3.65, HOUSE), 0, (u(4), u(4), u(4)))
    # the batteries: a gun director between the upper pair, the power trunk from the charge hatch to the upper terrace
    for sx in (-1, 1):
        for front, (ylow, yhigh) in ((True, (ROWS[0][0], ROWS[1][0])), (False, (ROWS[3][0], ROWS[2][0]))):
            b.place(_g_box('paint_1'), (sx * 5.3, yhigh, HIGH_TOP + .05), 0, (.42, .42, .17))
            ya, yb = sorted((ylow + (-.26 if front else .26), (3.98 if front else -3.18)))
            b.place(_gpart('conduit', _g_conduit), (sx * 5.3, (ya + yb) / 2, LOW_TOP + .05), 0, (.5, yb - ya, .07))
        for bar in S.bars:                                                                # a cable run along every pylon
            yc = (bar['y0'] + bar['y1']) / 2
            b.box(sx * 3.44, yc - .26, PYLON[1], .86, u(.6), u(.6), 'metal')

# ================================================================= INSIDE (spec -> Crew and rooms): a crew of 16 lives and works here
C0, C1, RW = 2.13, 2.29, 2.31            # the corridor beside the grid (its two edges) and the middle of the rooms' wall
RI = RW + .025                           # the rooms' inner face
LADDER = (2.46, -3.48)                   # the aft ladder between the two engine rooms (starboard), the same place on both decks
STAIRS = (1.62, 4.14)                    # the main stairs (starboard, in front of the grid): they climb toward the hull
BOOTH, RUNG = .46, .42                   # in a battery: the chief's booth is this far from the door away from the vanes, the ladder this far toward them

class Deck:
    def __init__(s, b, S, f, K):
        s.b, s.S, s.f, s.K, s.z, s.u, s.P, s.W = b, S, f, K, K.z, K.u, K.P, K.wall
        s.Dr = Props(b, S, K.z, direct=True)                                              # pieces drawn into the floor (no library part for them)
    def lamp(s, x, y, kind):
        s.b.anchor('light_' + kind, (x, y, s.z + s.u(3.5)))
    def mark(s, x, y, w, d, m, lift=.006):
        decal_rect(s.b, (x, y, s.z + lift), (w, d), (0, 0, 1), m)

def counter(Dr, x, y, rot, w, d, h=.9, top='furn_light'):
    """A counter, bench or low table: a dark base and a light top."""
    with Dr._at(x, y, rot):
        Dr.box(0, 0, w - .2, d - .2, h - .06, Dr.DK); Dr.box(0, 0, w, d, .06, top, z=h - .06, chamfer=.08)

def washer(Dr, x, y, rot):
    """A washing machine: its round door is a dark panel, a light strip over it. Front at -y."""
    with Dr._at(x, y, rot):
        Dr.box(0, 0, .9, .8, 1.1, Dr.L, top=Dr.M, chamfer=.06)
        Dr.face(0, -.41, .55, .5, .5, Dr.DK); Dr.face(0, -.41, .95, .6, .05, Dr.GLOW)

def grow_bed(Dr, x, y, rot, L):
    """A hydroponic bed, L long (along its y): a tray of dark soil in a light frame, a light strip along it."""
    with Dr._at(x, y, rot):
        Dr.box(0, 0, .9, L, .7, Dr.L, top='rock_dark', chamfer=.06)
        Dr.face(-.46, 0, .6, .05, L - .3, Dr.GLOW, (-1, 0, 0))

def ladder(D, x, y, up):
    """A ladder between decks on a hazard pad: up = it starts here and climbs through the ceiling; else its hole in this deck."""
    u = D.u
    D.mark(x, y, u(1.8), u(1.8), 'hazard', .008); D.mark(x, y, u(1.3), u(1.3), 'metal_black', .010)
    for dx in (-.3, .3):
        D.b.box(x + u(dx), y, D.z, u(.08), u(.08), u(4.6 if up else 1.2), 'furn_yellow')

def rooms(D, e, rows, back):
    """A row of rooms along the corridor on side e (+1 starboard, -1 port): rows = [(y of its front wall, furnish)] from the front,
    each ends where the next starts, the last at `back`. Every room: a 2.8 m wall to the corridor with a doorway in its middle."""
    P, u = D.P, D.u
    ys = [r[0] for r in rows] + [back]
    for (y0, fn), y1 in zip(rows, ys[1:]):
        ym = (y0 + y1) / 2
        P.wall_y(e * RW, y1, y0, h=ROOM_H, gaps=[(ym, 2.0)]); P.door(e * RW, ym, 90, w=2.0)
        P.wall_x(y0, e * (RW + u(.15)), e * D.W(y0), h=ROOM_H)
        fn(D, e, y0 - u(.15), y1 + u(.15), ym)
    P.wall_x(back, e * (RW + u(.15)), e * D.W(back), h=ROOM_H)

# ---- deck 1 rooms: fn(D, e, y front, y back, y of the door)
def galley(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.P.bank(e * xo, y0, e * xo, y1, .7, 1.0, 'galley', side=-e)
    counter(D.Dr, e * (RI + D.u(1.3)), ym + .12, 0, 1.0, 2.2)                            # the pass: plates go out to the mess
    D.P.crate(e * (RI + D.u(.8)), y1 + D.u(.8), 0, 'furn_light', 'mod_cargo')
    D.lamp(e * (RI + xo) / 2, ym, 'warm')

def mess(D, e, y0, y1, ym):
    xo = D.W(ym)
    for k in range(4):                                                                    # four tables of four: a seat for each of the 16
        D.Dr.table(e * (RI + xo) / 2, y0 - .23 - k * .44, 0)
    D.P.plant(e * (xo - D.u(.5)), y1 + D.u(.5))
    for yy in (y0 - .45, y1 + .45): D.lamp(e * (RI + xo) / 2, yy, 'warm')

def lounge(D, e, y0, y1, ym):
    xo = D.W(ym)
    for yy in (ym + .24, ym - .24):
        sofa(D.Dr, e * (xo - D.u(.45)), yy, -90 * e, 2.6)
        counter(D.Dr, e * (xo - D.u(1.75)), yy, 0, .7, 1.4, .45)
    D.P.bank(e * RI, y0, e * RI, ym + D.u(1.4), .5, 1.2, 'screens', side=e)                # the film wall
    D.P.plant(e * (RI + D.u(.5)), y1 + D.u(.5))
    D.lamp(e * (RI + xo) / 2, ym, 'warm')

def gym(D, e, y0, y1, ym):
    xo = D.W(ym)
    for k in range(2): treadmill(D.Dr, e * (xo - D.u(.6 + k * 1.1)), y0 - D.u(1.3), 0)
    weights(D.Dr, e * (xo - D.u(.8)), y1 + D.u(1.0), -90 * e)
    D.mark(e * (RI + D.u(1.2)), y1 + D.u(2.2), D.u(1.6), D.u(2.6), 'furn_mid')            # the mat
    D.P.bank(e * RI, y0, e * RI, ym + D.u(1.4), .5, 2.0, 'lockers', side=e)
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

def wash(D, e, y0, y1, ym, d=2.0):
    """Washrooms: closed cubicles (shower and toilet) on the outer wall, their doors to the room."""
    xo = D.W(ym); n = 2 if (y0 - y1) > D.u(4.4) else 1; L = (y0 - y1) / n
    d = min(d, (xo - RI) * D.S.m - .25)                                                   # clear of the door frame in the corridor wall
    for k in range(n):
        washroom(D.Dr, e * (xo - D.u(d / 2)), y0 - (k + .5) * L, -90 * e, (L - D.u(.3)) * D.S.m, d)
    D.lamp(e * (RI + xo) / 2, ym, 'warm')

def laundry(D, e, y0, y1, ym):
    xo = D.W(ym); n = max(1, int((y0 - y1) * D.S.m / 1.05))
    for k in range(n):
        washer(D.Dr, e * (xo - D.u(.42)), y0 - D.u(.55) - k * D.u(1.0), -90 * e)
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

def eva(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.P.bank(e * xo, y0, e * xo, y1, 1.0, 2.2, 'suits', side=-e)                           # a suit each for the people who go outside
    D.P.bank(e * RI, y0, e * RI, ym + D.u(1.4), .6, 2.0, 'lockers', side=e)
    counter(D.Dr, e * (RI + D.u(1.5)), ym - .05, 0, .6, 2.4, .5, 'furn_mid')              # the bench to suit up on
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

def workshop(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.P.bank(e * xo, y0, e * xo, ym - .1, .7, 1.8, 'tools', side=-e)
    D.P.desk(e * (xo - D.u(1.4)), y0 - .3, -90 * e, 2.4, 1.0)                              # the workbench under the tool wall
    for k in range(2): D.P.drone(e * (RI + xo) / 2, y1 + .18 + k * .345)                   # two repair drones on their pads
    D.P.crate(e * (RI + D.u(.8)), y0 - D.u(.9), 0, 'furn_yellow', None)
    for yy in (y0 - .3, y1 + .35): D.lamp(e * (RI + xo) / 2, yy, 'cool')

def store(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.P.bank(e * xo, y0, e * xo, y1, .7, 1.8, 'racks', side=-e)
    D.P.bank(e * RI, y0, e * RI, ym + D.u(1.4), .7, 1.8, 'racks', side=e)
    for k, (c, top) in enumerate((('furn_yellow', 'mod_cargo'), ('mod_cargo', None), ('furn_light', 'furn_mid'))):
        D.P.crate(e * (RI + D.u(.85)), y1 + D.u(.85) + k * D.u(1.35), 0, c, top)
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

def life(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.P.machine(e * (xo - D.u(1.4)), y0 - D.u(1.9), 2.4, 3.2, 2.4, glow='mod_power_glow')  # the air plant
    for k in range(2): D.P.tank(e * (xo - D.u(1.0)), y1 + D.u(1.1) + k * D.u(2.0), r=.8, h=2.2, glow='trim_glow')   # water
    D.P.pump(e * (xo - D.u(2.6)), y1 + D.u(1.2), -90 * e)
    D.P.bank(e * RI, ym - D.u(1.4), e * RI, y1, .5, 2.6, 'pipes', side=e)
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

def garden(D, e, y0, y1, ym):
    xo = D.W(ym); L = (y0 - y1) * D.S.m - .8
    for k, dx in enumerate((.55, 2.2)):                                                   # two beds of greens: fresh food, and they scrub the air
        grow_bed(D.Dr, e * (xo - D.u(dx)), ym, 0, L)
        for j in range(2): D.P.plant(e * (xo - D.u(dx)), ym + (.5 - j) * D.u(L / 2))
    D.lamp(e * (RI + xo) / 2, ym, 'warm')

def provisions(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.P.bank(e * xo, y0, e * xo, y1, .7, 1.8, 'racks', side=-e)
    with D.Dr._at(e * (RI + D.u(1.0)), y1 + D.u(1.0), 0):                                 # the cold store
        D.Dr.box(0, 0, 1.6, 1.6, 2.3, D.Dr.L, top=D.Dr.M, chamfer=.1); D.Dr.face(e * .81, 0, 1.1, 1.0, 1.9, D.Dr.DK, (e, 0, 0))
    D.P.crate(e * (RI + D.u(.8)), y0 - D.u(.8), 0, 'mod_cargo', 'mod_cargo')
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

# ---- deck 2 rooms (2 m deep under the roof's shoulder, a porthole over every bed)
def cabin(D, e, y0, y1, ym):
    """An officers' cabin: two beds end to end on the outer wall, a locker between them, a desk at the corridor wall."""
    xo = D.W(ym)
    bed(D.Dr, e * (xo - D.u(.5)), y0 - D.u(1.05), 0); bed(D.Dr, e * (xo - D.u(.5)), y1 + D.u(1.05), 180)
    D.P.bank(e * xo, ym + D.u(.6), e * xo, ym - D.u(.6), .6, 2.0, 'lockers', side=-e)
    D.Dr.desk(e * (RI + D.u(.3)), y0 - D.u(.8), 90 * e, 1.0, .55, False); D.P.stool(e * (RI + D.u(.95)), y0 - D.u(.8))
    D.lamp(e * (RI + xo) / 2, ym, 'warm')

def bunks(n):
    def room(D, e, y0, y1, ym):
        """A crew cabin: double bunks end to end on the outer wall, lockers between."""
        xo = D.W(ym); rot = 0 if e > 0 else 180
        D.Dr.bunk(e * (xo - D.u(.52)), y0 - D.u(1.1), rot)
        if n > 1: D.Dr.bunk(e * (xo - D.u(.52)), y1 + D.u(1.1), rot)
        a, c = (ym + D.u(.9), ym - D.u(.9)) if n > 1 else (ym - D.u(.1), y1)
        D.P.bank(e * xo, a, e * xo, c, .6, 2.0, 'lockers', side=-e)
        D.lamp(e * (RI + xo) / 2, ym, 'warm')
    return room

def wardroom(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.Dr.table(e * (RI + xo) / 2, ym, 0)                                                  # the officers' table: six seats, briefings too
    for yy in (ym + D.u(1.35), ym - D.u(1.35)): D.P.stool(e * (RI + xo) / 2, yy)
    D.P.bank(e * (RI + D.u(.3)), y0, e * (xo - D.u(.2)), y0, .5, 1.2, 'screens', side=-1)
    D.P.plant(e * (xo - D.u(.45)), y1 + D.u(.45))
    D.lamp(e * (RI + xo) / 2, ym, 'warm')

def fire_control(D, e, y0, y1, ym):
    xo = D.W(ym)
    for k in range(3):                                                                    # the gunnery officer and two plotters: 16 guns, four batteries
        yy = ym + .28 - k * .28
        D.P.console(e * (xo - D.u(.45)), yy, -90 * e); D.P.seat(e * (xo - D.u(1.4)), yy, -90 * e, m=None)
    D.lamp(e * (RI + xo) / 2, ym, 'red')

def servers(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.P.bank(e * xo, y0, e * xo, y1, .6, 2.0, 'servers', side=-e)
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

def sick_bay(D, e, y0, y1, ym):
    xo = D.W(ym)
    bed(D.Dr, e * (xo - D.u(.5)), y0 - D.u(1.1), 0); bed(D.Dr, e * (xo - D.u(.5)), y1 + D.u(1.1), 180)
    D.P.console(e * (xo - D.u(.45)), ym, -90 * e); D.P.stool(e * (xo - D.u(1.3)), ym)       # the medic's desk between the two beds
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

def office(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.Dr.desk(e * (xo - D.u(.45)), ym + D.u(.6), -90 * e, 1.6, .7); D.P.stool(e * (xo - D.u(1.2)), ym + D.u(.6))
    D.P.bank(e * xo, ym - D.u(.5), e * xo, y1, .6, 2.0, 'lockers', side=-e)
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

def quiet(D, e, y0, y1, ym):
    xo = D.W(ym)
    sofa(D.Dr, e * (xo - D.u(.45)), ym + D.u(.6), -90 * e, 2.6)
    D.P.bank(e * (RI + D.u(.2)), y1, e * (xo - D.u(.2)), y1, .5, 1.8, 'racks', side=1)     # books and games
    D.P.plant(e * (xo - D.u(.45)), y0 - D.u(.45))
    D.lamp(e * (RI + xo) / 2, ym, 'warm')

def armoury(D, e, y0, y1, ym):
    xo = D.W(ym)
    D.P.bank(e * xo, y0, e * xo, ym, 1.0, 2.2, 'suits', side=-e)                           # fire suits and breathing sets: damage control
    D.P.bank(e * xo, ym, e * xo, y1, .6, 2.0, 'lockers', side=-e)
    D.lamp(e * (RI + xo) / 2, ym, 'cool')

# ---- the batteries (four pods, two decks each)
def battery(D, e, poly, front):
    """One deck of a battery. Deck 1: the plant that feeds its four guns (capacitor banks, the coolant loop to the radiator vanes
    at its end) and the chief's booth by the door. Deck 2: the gun deck (a hoist under every gun, racks of charges)."""
    P, Dr, u, b, z = D.P, D.Dr, D.u, D.b, D.z
    xs = [x for x, _ in poly]; ys = [y for _, y in poly]
    x0, x1 = min(xs) + D.S.wall, max(xs) - D.S.wall
    ya, yb = min(ys) + D.S.wall, max(ys) - D.S.wall
    sy = [y for y in D.K.struts if min(ys) < y < max(ys)][0]
    d = 1 if front else -1                                                                # toward the vanes (the pod's far end)
    ye, yo = (yb, ya) if front else (ya, yb)                                              # the vane end, the other end
    xc = (x0 + x1) / 2
    X = lambda x: e * x
    bx, by = x0 + u(1.5), sy - d * BOOTH                                                  # the booth; the ladder on the door's other side
    lx, ly = x0 + u(4.0), sy + d * RUNG
    P.walk(X(xc - .16), min(yo + d * .3, ye - d * (.95 if D.f == 0 else .3)), X(xc + .16), max(yo + d * .3, ye - d * (.95 if D.f == 0 else .3)))
    if D.f == 0:
        P.walk(X(x0), sy - .16, X(xc - .16), sy + .16)
        P.door(X(x0 + u(.2)), sy, 90, w=2.0)
        P.bank(X(x1), yo + d * .45, X(x1), ye - d * .45, 1.6, 3.6, 'cells', side=-e)       # capacitors along the outer wall
        P.bank(X(x0), sy + d * .3, X(x0), ye - d * .9, 1.2, 3.4, 'pipes', side=e)
        P.bank(X(x0), by - d * u(2.0), X(x0), yo + d * .5, 1.2, 3.4, 'pipes', side=e)
        for k, tx in enumerate((x0 + .5, xc, x1 - u(1.6) - .45)):                          # the coolant loop at the vane end: three tanks and their pump
            P.tank(X(tx), ye - d * .48, r=1.5, h=3.8, m='furn_mid', glow='trim_glow')
        P.pump(X((x0 + .5 + xc) / 2), ye - d * .42, 0)
        P.pipes(X(xc + .25), ye - d * .3, X(x1 - u(1.6) - .7), ye - d * .3, n=1, h0=1.4)
        mx = (xc + .16 + x1 - u(1.6)) / 2                                                 # between the walkway and the capacitors: two heat exchangers, a floor fan
        for k in range(2):
            P.machine(X(mx), yo + d * (.6 + k * .6), 3.4, 3.0, 3.2, m='furn_mid', glow='mod_power_glow')
        P.fan(X(mx), yo + d * 1.85, 2.4)
        # the chief's booth: a half wall round a console and a seat; the ladder up to the gun deck
        P.wall_x(by - d * u(1.4), X(x0), X(bx + u(1.6)), h=1.2, t=.2); P.wall_y(X(bx + u(1.6)), by - d * u(1.4), by + d * u(.3), h=1.2, t=.2)
        P.console(X(x0 + u(.5)), by, 90 * e); P.seat(X(x0 + u(1.5)), by, 90 * e, m=None)
        ladder(D, X(lx), ly, True)
        D.lamp(X(bx), by, 'cool'); D.lamp(X(xc), ye - d * .6, 'teal')
    else:
        rows = ROWS[:2] if front else ROWS[2:]
        P.bank(X(x1), yo + d * .45, X(x1), ye - d * .45, 1.2, 2.4, 'charges', side=-e)     # the ready charges along both walls
        for a, c in ((yo + d * .45, sy - d * .2), (sy + d * .2, ye - d * .45)):
            P.bank(X(x0), a, X(x0), c, 1.2, 2.4, 'charges', side=e)
        for gy, _ in rows:
            for gx in GUN_X:
                P.hoist(X(gx), gy)                                                        # the trunk under a gun: charges go up, heat comes down
                wx = x0 + u(1.2) if gx < xc else x1 - u(1.2)
                D.mark(X((gx + wx) / 2 + (-.07 if gx < xc else .07)), gy, abs(gx - wx) - .16, u(.4), 'hazard')      # the loader's rail from the racks
                P.crate(X(gx + (.36 if gx < xc else -.36)), gy + d * .22, 0, 'mod_laser', 'mod_laser')
        ladder(D, X(lx), ly, False)
        P.console(X(x0 + u(.5)), sy, 90 * e); P.seat(X(x0 + u(1.5)), sy, 90 * e, m=None)   # the local control seat, should the bridge go dark
        D.lamp(X(xc), (ya + yb) / 2, 'red')

def passages(D, e):
    """Deck 1: the passage through each pylon into its battery. The front one holds the airlock under the pylon's roof hatch."""
    P, u, W = D.P, D.u, D.W
    for k, sy in enumerate(D.K.struts):
        P.walk(e * C1, sy - .16, e * W(sy), sy + .16)
        P.walk(e * (W(sy) + .14), sy - .16, e * 4.0, sy + .16)
        for d in (-1, 1):
            D.K.low_wall(e * (W(sy) + .14), sy + d * .22, e * 4.0, sy + d * .22, .3)
        P.door(e * (W(sy) - u(.3)), sy, 90, w=2.0)
        if k == 0: P.airlock_room(e * (3.44 - u(1.3)), e * (3.44 + u(1.3)), sy - .17, sy + .17)

def engine_room(D):
    """Behind the grid on both decks: power either side of the engine tiles, a bulkhead and a door at the end of each corridor."""
    P, u, W, K, b, z = D.P, D.u, D.W, D.K, D.b, D.z
    for e in (-1, 1):
        if D.f == 1: P.wall_x(-3.3, e * (RW + u(1.3)), e * W(-3.3), h=ROOM_H)
        P.door(e * RW, -3.3, 0, w=2.0)
        P.walk(e * C0, -3.66, e * (C0 + .32), -3.34)
        P.walk(e * 1.16, -3.9, e * (C0 + .32), -3.66)
        P.walk(e * 1.16, K.ey0 - .05, e * 1.4, -3.9)
        b.box(e * 1.3, (K.ey0 + K.ey1) / 2, z, .34, u(.8), u(.5), 'furn_mid', top='mod_engine')          # the power bus to the engine tiles
        if D.f == 0:
            P.machine(e * 1.92, -4.42, 3.6, 5.0, 2.6, glow='mod_power_glow')                 # the two reactors
            P.tank(e * 2.42, -4.12, r=1.3, h=3.2, glow='engine_glow')
            P.bank(e * 1.45, D.S.end + .15, e * 2.15, D.S.end + .15, .7, 1.3, 'screens', side=1)
        else:
            P.machine(e * 1.9, -4.4, 3.2, 4.2, 2.4, glow='mod_power_glow')                   # power distribution
            P.bank(e * 1.45, D.S.end + .15, e * 2.0, D.S.end + .15, .6, 2.0, 'cells', side=1)
        D.lamp(e * 1.7, -4.2, 'teal')
    ladder(D, *LADDER, D.f == 0)
    if D.f == 0:                                                                          # the chief engineer's station, port side by the door
        P.console(-(W(-3.5) - u(.45)), -3.55, 90); P.seat(-(W(-3.5) - u(1.45)), -3.55, 90, m=None)
    else:
        P.bank(-W(-3.6), -3.4, -W(-3.6), -3.8, .6, 2.0, 'lockers', side=1)                 # damage control lockers

def deck1(D):
    b, S, K, P, Dr, u, W, z = D.b, D.S, D.K, D.P, D.Dr, D.u, D.W, D.z
    hy = K.hy
    FR, BK = K.struts[0] - .2, K.struts[1] + .2                                           # the room rows run between the two pylon passages
    P.walk(-2.45, hy + .14, 2.45, hy + .44)                                               # the cross walkway in front of the grid
    for e in (-1, 1):
        P.walk(e * C0, -3.34, e * C1, hy + .14)                                           # the corridor beside the grid
        passages(D, e)
        P.wall_x(K.struts[0] + .2, e * (RW + u(.15)), e * W(K.struts[0] + .2), h=ROOM_H)   # the far walls of the two passages
        P.wall_x(K.struts[1] - .2, e * (RW + u(.15)), e * W(K.struts[1] - .2), h=ROOM_H)
        P.wall_y(e * RW, K.struts[0] + .2, hy + .1, h=ROOM_H); P.wall_y(e * RW, -3.3 + u(1.3), K.struts[1] - .2, h=ROOM_H)
        for poly, front in zip(S.pods, (True, False)): battery(D, e, poly, front)
    rooms(D, -1, [(FR, galley), (2.25, mess), (.45, lounge), (-.6, gym), (-1.6, wash), (-2.3, laundry)], BK)     # port: where the crew lives by day
    rooms(D, 1, [(FR, eva), (2.25, workshop), (1.0, store), (0, life), (-1.2, garden), (-2.1, provisions)], BK)   # starboard: where it works
    for yy in (2.4, .8, -.8, -2.4): D.lamp(0, yy, 'cool')                                 # the module bay
    engine_room(D)

    # in front of the grid: the lobby before the lab's door, the gas plant to port, the stairs and the sensor bay to starboard
    K.lab_walls(1.6, 3.2)
    S0, LF = hy + .48, K.lab_y - K.D / 2 - K.t / 2                                        # the rooms' south wall, the lab's front wall
    xin = lambda y: W(y)
    for e in (-1, 1):
        P.wall_y(e * .95, S0, LF, h=ROOM_H)
        P.wall_x(S0, e * .95, e * xin(S0), h=ROOM_H, gaps=[(e * 1.25, 2.0)]); P.door(e * 1.25, S0, 0, w=2.0)
    P.walk(-.2, hy + .44, .2, LF - u(.5))
    P.bank(-.93, S0 + .1, -.93, LF - .1, .5, 1.2, 'screens', side=1)                       # the watch board: who is on, what is fitted
    sofa(Dr, .93 - u(.45), (S0 + LF) / 2, -90, 2.6)
    for e in (-1, 1): P.plant(e * .45, LF - u(.7))
    D.lamp(0, (S0 + LF) / 2, 'cool')
    # the gas plant: the scoop's compressor, a tank for each gas of the lab's four collectors, pipes along the lab's wall
    P.machine(-1.95, 4.32, 2.4, 3.2, 2.4, glow='mod_power_glow')
    P.pump(-1.35, 4.25, 0)
    for k, (tx, ty) in enumerate(((-1.72, 4.78), (-1.5, 5.06), (-1.42, 5.36), (-1.36, 5.64))):
        Dr.tank(tx, ty, r=.85, h=2.6, m='furn_light', glow='gas_' + LAB_NAMES[k][len('collector_'):])
    P.pipes(-1.19, 4.9, -1.19, 6.0, n=2, h0=1.0)
    D.lamp(-1.6, 4.5, 'cool'); D.lamp(-1.45, 5.3, 'cool')
    # the main stairs up to the bridge; behind them the sensor bay beside the lab
    P.stairs(STAIRS[0], STAIRS[1], -90)
    P.bank(.97, S0 + .12, .97, LF - .1, .6, 2.0, 'lockers', side=1)
    P.wall_x(LF, K.W / 2 + K.t, xin(LF), h=ROOM_H, gaps=[(1.56, 2.0)]); P.door(1.56, LF, 0, w=2.0)
    P.bank(K.W / 2 + K.t, LF + .1, K.W / 2 + K.t, 5.95, .6, 2.0, 'servers', side=1)
    P.console(1.52, 5.12, -60)
    D.lamp(1.6, 4.4, 'cool'); D.lamp(1.45, 5.3, 'cool')
    # the nose in front of the lab: the scoop's plenum, a closed box serviced from the foredeck
    b.box(0, 6.42, z, 1.5, .34, u(2.6), 'furn_light', top='furn_mid')
    D.mark(0, 6.42, u(4.0), u(1.2), 'metal_black', u(2.6) + .004)

def deck2(D):
    b, S, K, P, Dr, u, W, z = D.b, D.S, D.K, D.P, D.Dr, D.u, D.W, D.z
    hy = K.hy
    P.walk(-2.25, hy + .14, 2.25, hy + .44)                                               # the cross corridor behind the bridge
    for e in (-1, 1):
        P.walk(e * C0, -3.34, e * C1, hy + .14)
        P.wall_y(e * RW, 3.58, hy + .1, h=ROOM_H)
        for poly, front in zip(S.pods, (True, False)): battery(D, e, poly, front)
    rooms(D, -1, [(3.58, cabin), (2.75, cabin), (1.92, cabin), (1.09, wash), (.6, wardroom), (-.5, bunks(2)), (-1.4, bunks(2)), (-2.3, wash), (-2.85, laundry)], -3.3)
    rooms(D, 1, [(3.58, fire_control), (2.5, servers), (1.8, sick_bay), (.9, office), (.3, bunks(1)), (-.35, quiet), (-1.2, laundry), (-1.8, armoury), (-2.5, wash)], -3.3)
    for yy in (2.4, .8, -.8, -2.4): D.lamp(0, yy, 'cool')
    engine_room(D)

    # behind the bridge: the captain's cabin to port, the stairwell to starboard, the bridge door between two plants
    S0, BW = hy + .48, 4.3                                                                # the rooms' south wall, the bridge's back wall
    P.wall_x(BW, -W(BW), W(BW), h=ROOM_H, gaps=[(0, 2.4)]); P.door(0, BW, 0, w=2.4)
    for e in (-1, 1): P.wall_y(e * .75, S0, BW, h=ROOM_H); P.plant(e * .4, BW - u(.6))
    P.wall_x(S0, -W(S0), -.75, h=ROOM_H, gaps=[(-1.3, 2.0)]); P.door(-1.3, S0, 0, w=2.0)
    bed(Dr, -1.95, BW - u(.75), 90)                                                       # the captain: a bed, a desk, a locker, a chair for a guest
    Dr.desk(-1.05, BW - u(.6), 0, 1.6, .7); P.stool(-1.05, BW - u(1.35))
    P.bank(-.77, S0 + .06, -.77, BW - .16, .6, 2.0, 'lockers', side=-1)
    D.lamp(-1.5, (S0 + BW) / 2, 'warm')
    sx, sy = STAIRS                                                                       # the stairwell: a hole with a rail on three sides, open where the stairs arrive
    D.mark(sx, sy, u(4.0), u(1.8), 'hazard', .008); D.mark(sx, sy, u(3.6), u(1.4), 'metal_black', .010)
    P.rail(sx - u(1.9), sy + u(.8), sx + u(1.9), sy + u(.8)); P.rail(sx - u(1.9), sy - u(.8), sx + u(1.9), sy - u(.8)); P.rail(sx - u(1.9), sy - u(.8), sx - u(1.9), sy + u(.8))
    P.bank(.77, S0 + .06, .77, BW - .06, .6, 2.0, 'lockers', side=1)
    D.lamp(1.5, (S0 + BW) / 2, 'cool'); D.lamp(0, (S0 + BW) / 2, 'cool')

    # the bridge under the visor: helm and navigator in front, gunnery and sensors on the cheeks, the captain behind the plot table
    for e in (-1, 1):
        P.console(e * .5, 5.0, 0); P.seat(e * .5, 5.0 - u(1.0), 0, m=None)
        P.console(e * 1.757, 4.595, -56.5 * e, screens=3); P.seat(e * 1.643, 4.52, -56.5 * e, m=None)
        P.bank(e * .45, BW + u(.15), e * 1.75, BW + u(.15), .5, 1.2, 'screens', side=1)    # status boards on the back wall
    P.holo_table(0, 4.72, 1.0); P.seat(0, 4.46, 0, m='furn_yellow')
    D.lamp(-.8, 4.7, 'cool'); D.lamp(.8, 4.7, 'cool')

def floor(b, S, f):
    D = Deck(b, S, f, deck_core(b, S, f, body=None if f == 0 else upper(S), lab_front=6.1))
    (deck1 if f == 0 else deck2)(D)

def people(b, S, f):
    """People for the check render (1.8 m): the crew of 16 at work and at rest."""
    z = f * S.F
    spots = {0: [(-2.6, 1.5), (-2.55, 1.05), (-2.6, .1), (2.6, 1.9), (2.5, -.4), (.1, 4.3), (-2.75, -3.55), (1.3, 4.6), (4.35, 3.1)],
             1: [(-.5, 4.9), (.5, 4.9), (0, 4.42), (-1.66, 4.5), (2.5, 3.05), (2.45, 1.35), (-2.45, .1)]}
    for x, y in spots[f]:
        person(b, S, x, y, z)

DESIGNS = {ID: (hull, detail, floor, people)}
