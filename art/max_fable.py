# The Max, a second design ("Max Fable Medium", spec art/specs/max_fable_medium.md), drawn from the class's blueprint alone: the plan,
# 2 floors, the 5 x 8 grid, where the 10 laser slots and the 4 engine slots are (plan.js -> VARIANTS). The Debug model viewer shows it;
# the game flies the class's own model. Units: grid cells (1 = 7.27 m); S.u(m) turns metres into units.
import math
from shipkit import Loft, mirror, lerp_table, hexagon, engine_mount, decal_rect, slope_dashes, bridge, deck_core, person, GLASS, LAB_NAMES, _gpart, _g_box, _g_mast, _g_conduit
from fleet import ROOM_H, sofa, bed, treadmill, weights, washroom
from maxf_fable import slab, mount, pylon, PYLON, Deck, counter, washer, grow_bed, ladder

ID = 'max_fable_medium'

# ================================================================= HULL
# A company's long-haul workhorse: it carries, fights and mends. From the bow: a cargo door in the blunt nose, the bridge right over it
# behind a wall of glass, two chase guns on a higher gun deck firing over the bridge, a flight deck for its tender drone on the roof over
# the grid (a marked pad between cargo hatches), the engine house with two stacks. Either side a long, low hold on two pylons, four
# guns in a line on its spine: a broadside.
LOW = [(7.3115, (.1, .3)), (6.75, (-.1, .2)), (5.5, (-.3, .08)), (4.5, (-.45, 0)), (-4.625, (-.42, 0)), (-5.6865, (-.25, .05))]   # y -> keel z, chine z
DECK = .74                                                # the lower hull's top: the side decks round the citadel
ROOF, GUNDECK, BRIDGE, HOUSE = 1.62, 2.0, 1.55, 2.15      # roof z of the flight deck, the gun deck, the bridge and the engine house
# the citadel (deck 2): y -> (half width, wall top z, roof z, roof edge inset)
UP = [(7.3115, (1.3, .8, .84, .1)), (6.85, (1.85, 1.25, BRIDGE, .3)), (6.75, (1.95, 1.25, BRIDGE, .3)), (5.95, (2.05, 1.25, BRIDGE, .3)),
      (5.85, (2.06, 1.5, GUNDECK, .3)), (5.5, (2.1, 1.5, GUNDECK, .3)), (4.5, (3.0, 1.5, GUNDECK, .35)), (4.4, (3.0, 1.35, ROOF, .35)),
      (-4.3, (3.0, 1.35, ROOF, .35)), (-4.42, (3.0, 1.6, HOUSE, .4)), (-4.625, (3.0, 1.6, HOUSE, .4)), (-5.0, (2.75, 1.6, HOUSE, .4)), (-5.6865, (2.3, 1.3, 1.55, .4))]
BODY = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_base_dark', 'metal_mid', 'paint_base_dark', 'paint_base', 'paint_base',
        'paint_base', 'paint_base_dark', 'metal_mid', 'paint_base_dark', 'paint_base_dark', 'paint_base_dark']
HOLD = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1', 'paint_base', 'paint_1_dark', 'paint_base_dark', 'paint_base_dark']
EAVES, SPINE = .82, 1.2                                    # a hold's wall top and the top of its gun spine
SPINES = [(4.375, (.95,)), (4.0, (SPINE,)), (-3.5, (SPINE,)), (-3.875, (.95,))]
MOUNT = .25
PAD = (0, 1.2, 1.25)                                       # the tender's pad on the flight deck: x, y, radius
STACKS = (1.7, -4.72)
ISLAND = (2.43, 1.2)                                       # flight control: a cupola on the starboard edge of the flight deck, abeam the pad
GUNS = [(sx * 1.15, 5.3, GUNDECK) for sx in (-1, 1)] + [(sx * 5.38, y, SPINE) for y in (3.2, 1.2, -.8, -2.8) for sx in (-1, 1)]   # the blueprint's 10 laser slots

def upper(S):
    """The outline of deck 2 (the citadel): right half from the nose, mirrored."""
    return mirror([(1.75, 6.95), (1.95, 6.75), (2.1, 5.5), (3.0, 4.5), (3.0, -4.625), (2.3, -5.6865)])

def hull(b, S):
    def sec(y, x0, w):
        zb, za = lerp_table(LOW, y); wu, zw, zr, ri = lerp_table(UP, y)
        wb = .42 * w
        right = [(wb, zb), (w, za), (w - .07, DECK - .08), (w - .16, DECK), (wu, DECK + .02), (wu, zw), (wu - ri, zr)]
        return [(-wb, zb)] + right + [(-x, z) for x, z in right[::-1][:-1]]
    H = Loft(b, S.body[0], [y for y, _ in UP], sec, BODY, cap='metal_dark')

    # the bow: the cargo door in the nose plate (a hazard frame), the bridge's glass over it and round its corners
    for w, h, m, dy in ((2.3, .56, 'hazard', .006), (2.1, .46, 'metal_black', .012)):
        decal_rect(b, (0, 7.3115 + dy, .38), (w, h), (0, 1, 0), m)
    for k in range(5):
        slope_dashes(b, H, 7, 8, 7.24, 6.92, 1, .06 + k * .18, .22 + k * .18, GLASS, fill=1.0, out=.01)
    for i, j in ((6, 7), (8, 9)):
        bridge(b, H, i, j, 6.8, 6.0, 3, .15, .85)
    for sx in (-1, 1): decal_rect(b, (sx * 1.9, 6.4, DECK + .006), (.08, .08), (0, 0, 1), 'lamp_y')

    # the flight deck: the tender's pad (a ring, a lamp at each corner), six hatches round it, the approach line from the stern
    px, py, pr = PAD
    b.decal([(x, y, ROOF + .006) for x, y in hexagon(pr, px, py)], 'paint_2', (0, 0, 1))
    b.decal([(x, y, ROOF + .012) for x, y in hexagon(pr - .1, px, py)], 'paint_base_dark', (0, 0, 1))
    b.decal([(x, y, ROOF + .018) for x, y in hexagon(.22, px, py)], 'paint_2', (0, 0, 1))
    for x, y in hexagon(pr + .12, px, py): decal_rect(b, (x, y, ROOF + .006), (.07, .07), (0, 0, 1), 'lamp_y')
    def hatches():
        for y0, y1 in ((2.75, 4.2), (-2.1, -.35), (-4.1, -2.3)):
            slab(b, .32, y0, 2.5, y1, ROOF - .02, ROOF + .06, 'paint_1_dark', 'paint_1')
            decal_rect(b, (1.41, (y0 + y1) / 2, ROOF + .068), (.05, y1 - y0 - .2), (0, 0, 1), 'metal_black')
    b.sym(hatches)
    decal_rect(b, (0, -2.2, ROOF + .006), (.07, 3.9), (0, 0, 1), 'paint_2')
    ix, iy = ISLAND                                                                       # flight control: glass toward the pad and aft, a beacon on top
    b.box(ix, iy, ROOF - .02, .42, 1.1, .8, 'paint_base_dark', top='paint_base', inset=.03)
    decal_rect(b, (ix - .2, iy, ROOF + .58), (.9, .2), (-1, 0, 0), GLASS)
    decal_rect(b, (ix, iy - .54, ROOF + .58), (.3, .2), (0, -1, 0), GLASS)
    b.box(ix, iy + .3, ROOF + .78, .08, .08, .5, 'metal'); b.box(ix, iy + .3, ROOF + 1.28, .13, .13, .07, 'lamp_b')

    # the engine house: two stacks with the company's band, louvres down the fantail, four engine slots in the stern plate
    def stack():
        x, y = STACKS
        b.lathe((x, y, HOUSE - .04), (x, y, HOUSE + 1.1), [(0, .36), (.62, .3), (.64, .32), (.82, .32), (.84, .29), (1, .27)], 6,
                ['paint_base_dark', 'metal_dark', 'paint_2', 'metal_dark', 'metal_dark'], cap1='metal_black', phase=math.pi / 6)
    b.sym(stack)
    slab(b, -1.1, -4.98, 1.1, -4.5, HOUSE - .02, HOUSE + .05, 'paint_1_dark', 'paint_1')
    slope_dashes(b, H, 7, 8, -5.1, -5.62, 4, .12, .88, 'metal_black', fill=.5)
    for x, z in S.engine_slots():
        engine_mount(b, x, z, S.end - .002, .36)

    # pylons and holds
    def side():
        for bar in S.bars:
            yc = (bar['y0'] + bar['y1']) / 2
            pylon(b, bar['x0'] + .1, bar['x1'] + .1, yc, (bar['y1'] - bar['y0']) / 2)
            decal_rect(b, (4.0, yc, PYLON[1] + .006), (.4, .12), (0, 0, 1), 'hazard')        # the catwalk from the side deck to the hold's roof
        for poly in S.pods:
            ys = sorted({y for _, y in poly} | {y for y, _ in SPINES[1:-1]}, reverse=True)
            ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
            def psec(y, x0, x1):
                t = lerp_table(SPINES, y)[0]; c = (x0 + x1) / 2
                return [(c - .45, -.2), (c + .45, -.2), (x1, .1), (x1, EAVES), (c + .5, t), (c - .5, t), (x0, EAVES), (x0, .1)]
            Loft(b, poly, ys, psec, HOLD)
            for y0, y1 in ((2.45, 1.95), (.45, -.05), (-1.55, -2.05)):                    # a loading hatch between the guns
                decal_rect(b, (5.375, (y0 + y1) / 2, SPINE + .006), (.6, y0 - y1), (0, 0, 1), 'hazard')
                decal_rect(b, (5.375, (y0 + y1) / 2, SPINE + .012), (.46, y0 - y1 - .14), (0, 0, 1), 'metal_black')
    b.sym(side)
    for sx, m in ((1, 'lamp_g'), (-1, 'lamp_r')):                                         # navigation lights on the holds' ends
        for y in (3.9, -3.42): decal_rect(b, (sx * 5.375, y, SPINE + .006), (.1, .1), (0, 0, 1), m)
    for x, y, t in GUNS:
        mount(b, x, y, t, MOUNT)
    return H, [(x, y, t + MOUNT) for x, y, t in GUNS]

# ================================================================= DETAIL (the player's ship only): every piece placed by hand, each with a job
def detail(b, S):
    u = S.u
    px, py, _ = PAD                                                                       # the tender on its pad: a cargo drone with four lifters
    b.box(px, py, ROOF + .02, .5, .62, .13, 'metal_mid', top='hazard', chamfer=.08)
    for dx in (-.36, .36):
        for dy in (-.36, .36): b.box(px + dx, py + dy, ROOF + .02, .26, .26, .07, 'metal_dark', top='metal_black')
    b.box(-2.45, -1.2, ROOF, .2, .2, 1.0, 'metal_mid'); b.box(-1.75, -1.2, ROOF + .9, 1.6, .14, .12, 'hazard', top='metal_dark')   # the deck crane over the port hatches
    b.box(-1.05, -1.2, ROOF + .72, .12, .12, .18, 'metal_dark')
    b.lathe((0, 6.4, BRIDGE), (0, 6.4, BRIDGE + u(2.2)), [(0, u(.5)), (.5, u(.5)), (.55, u(2.2)), (1, u(2.6))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')   # the dish on the bridge roof
    for sx, lamp in ((-1, 'lamp_r'), (1, 'lamp_g')):
        b.place(_g_mast(lamp), (sx * 1.45, 6.2, BRIDGE), 0, (u(4), u(4), u(4)))
        b.place(_g_mast(lamp), (sx * 2.25, -4.5, HOUSE), 0, (u(4), u(4), u(4)))            # stern lights
    b.place(_g_box('paint_1'), (0, 5.3, GUNDECK), 0, (.4, .4, .16))                        # the chase guns' director
    for sx in (-1, 1):
        for ya, yb in ((2.55, 4.2), (-1.7, 1.3), (-4.4, -2.95)):                          # the fuel and water mains along both side decks, broken at the pylons
            b.place(_gpart('conduit', _g_conduit), (sx * 3.3, (ya + yb) / 2, DECK), 0, (.5, yb - ya, .09))
        b.place(_gpart('conduit', _g_conduit), (sx * 5.75, .2, SPINE), 0, (.4, 6.9, .06))   # the power trunk along a hold's guns
        for bar in S.bars:
            b.box(sx * 4.0, (bar['y0'] + bar['y1']) / 2 - .27, PYLON[1], .52, u(.6), u(.6), 'metal')

# ================================================================= INSIDE (spec -> Crew and rooms): a crew of 17
C0, C1, RW = 2.63, 2.79, 2.81            # the corridor beside the grid (its two edges) and the middle of the rooms' wall (deck 1)
RI = RW + .025
LADDER = (2.72, -4.6)                    # between the two engine rooms (starboard)
STAIRS = (2.2, 4.72)                     # the main stairs, starboard of the lab: they climb toward the hull
LAB_FRONT = 5.6

def rooms(D, e, rows, back):
    """A row of rooms along the corridor on side e: rows = [(y of its front wall, furnish)], each ends where the next starts, the last at `back`."""
    P, u = D.P, D.u
    ys = [r[0] for r in rows] + [back]
    for (y0, fn), y1 in zip(rows, ys[1:]):
        ym = (y0 + y1) / 2
        P.wall_y(e * RW, y1, y0, h=ROOM_H, gaps=[(ym, 2.0)]); P.door(e * RW, ym, 90, w=2.0)
        P.wall_x(y0, e * (RW + u(.15)), e * D.W(y0), h=ROOM_H)
        fn(D, e, y0 - u(.15), y1 + u(.15), ym, D.W(ym))
        D.lamp(e * (RI + D.W(ym)) / 2, ym, getattr(fn, 'light', 'cool'))
    P.wall_x(back, e * (RW + u(.15)), e * D.W(back), h=ROOM_H)

def lit(kind):
    def mark(fn): fn.light = kind; return fn
    return mark

@lit('warm')
def mess(D, e, y0, y1, ym, xo):
    for k in range(3):                                                                    # six tables of four: the whole crew eats together
        for dx in (1.5, 4.1): D.Dr.table(e * (RI + D.u(dx)), y0 - .25 - k * .43, 0)
@lit('warm')
def galley(D, e, y0, y1, ym, xo):
    D.P.bank(e * xo, y0, e * xo, y1, .7, 1.0, 'galley', side=-e)
    counter(D.Dr, e * (RI + D.u(2.6)), ym, 0, 1.0, 2.6)
    D.P.crate(e * (RI + D.u(.9)), y1 + D.u(.9), 0, 'furn_light', 'mod_cargo')
@lit('warm')
def cabin4(D, e, y0, y1, ym, xo):
    """A crew cabin for four: two double bunks end to end on the outer wall, lockers between them, a table."""
    rot = 0 if e > 0 else 180
    D.Dr.bunk(e * (xo - D.u(.55)), y0 - D.u(1.15), rot); D.Dr.bunk(e * (xo - D.u(.55)), y1 + D.u(1.15), rot)
    D.P.bank(e * xo, ym + D.u(.6), e * xo, ym - D.u(.6), .6, 2.0, 'lockers', side=-e)
    counter(D.Dr, e * (RI + D.u(1.6)), y1 + D.u(1.4), 0, .8, 1.2, .75)
    for dy in (.55, 2.25): D.P.stool(e * (RI + D.u(1.6)), y1 + D.u(dy))
@lit('warm')
def wash(D, e, y0, y1, ym, xo):
    L = (y0 - y1) / 2
    for k in range(2): washroom(D.Dr, e * (xo - D.u(1.2)), y0 - (k + .5) * L, -90 * e, (L - D.u(.3)) * D.S.m, 2.4)
def laundry(D, e, y0, y1, ym, xo):
    for k in range(4): washer(D.Dr, e * (xo - D.u(.42)), y0 - D.u(.6) - k * D.u(1.05), -90 * e)
    D.P.bank(e * RI, ym - D.u(1.4), e * RI, y1, .6, 1.8, 'racks', side=e)
@lit('warm')
def lounge(D, e, y0, y1, ym, xo):
    for yy in (ym + .2, ym - .2):
        sofa(D.Dr, e * (xo - D.u(.45)), yy, -90 * e, 2.6); counter(D.Dr, e * (xo - D.u(1.8)), yy, 0, .7, 1.4, .45)
    D.P.bank(e * RI, y0, e * RI, ym + D.u(1.4), .5, 1.2, 'screens', side=e)
def gym(D, e, y0, y1, ym, xo):
    for k in range(2): treadmill(D.Dr, e * (xo - D.u(.7 + k * 1.2)), y0 - D.u(1.4), 0)
    weights(D.Dr, e * (xo - D.u(.9)), y1 + D.u(1.1), -90 * e)
    D.mark(e * (RI + D.u(1.6)), ym, D.u(2.2), D.u(3.0), 'furn_mid')
def workshop(D, e, y0, y1, ym, xo):
    D.P.bank(e * xo, y0, e * xo, y1, .7, 1.8, 'tools', side=-e)
    D.P.desk(e * (xo - D.u(1.4)), ym, -90 * e, 2.4, 1.0)
    for k in range(2): D.P.drone(e * (RI + D.u(1.5)), y0 - .2 - k * .36)                   # two repair drones on their pads
def store(D, e, y0, y1, ym, xo):
    D.P.bank(e * xo, y0, e * xo, y1, .7, 1.8, 'racks', side=-e)
    for k, (c, top) in enumerate((('furn_yellow', 'mod_cargo'), ('mod_cargo', None))):
        D.P.crate(e * (RI + D.u(1.0) + k * D.u(1.4)), y1 + D.u(.9), 0, c, top)
def sick_bay(D, e, y0, y1, ym, xo):
    bed(D.Dr, e * (xo - D.u(.5)), y0 - D.u(1.1), 0); bed(D.Dr, e * (xo - D.u(.5)), y1 + D.u(1.1), 180)
    D.P.console(e * (xo - D.u(.45)), ym, -90 * e); D.P.stool(e * (xo - D.u(1.3)), ym)
    D.P.bank(e * RI, y0, e * RI, ym + D.u(1.4), .6, 2.0, 'lockers', side=e)
def life(D, e, y0, y1, ym, xo):
    D.P.machine(e * (xo - D.u(1.5)), y0 - D.u(2.0), 2.4, 3.2, 2.4, glow='mod_power_glow')
    for k in range(2): D.P.tank(e * (xo - D.u(1.1)), y1 + D.u(1.1) + k * D.u(2.0), r=.8, h=2.2, glow='trim_glow')
    D.P.bank(e * RI, ym - D.u(1.4), e * RI, y1, .5, 2.6, 'pipes', side=e)
@lit('warm')
def garden(D, e, y0, y1, ym, xo):
    L = (y0 - y1) * D.S.m - 1.0
    for dx in (.6, 2.3, 4.0):
        grow_bed(D.Dr, e * (xo - D.u(dx)), ym, 0, L)
    D.P.plant(e * (xo - D.u(2.3)), ym)
def provisions(D, e, y0, y1, ym, xo):
    D.P.bank(e * xo, y0, e * xo, y1, .7, 1.8, 'racks', side=-e)
    with D.Dr._at(e * (RI + D.u(1.3)), y1 + D.u(1.3), 0):                                 # the cold store
        D.Dr.box(0, 0, 2.0, 2.0, 2.3, D.Dr.L, top=D.Dr.M, chamfer=.1); D.Dr.face(0, 1.01, 1.1, 1.0, 1.9, D.Dr.DK, (0, 1, 0))
def suits(D, e, y0, y1, ym, xo):
    D.P.bank(e * xo, y0, e * xo, y1, 1.0, 2.2, 'suits', side=-e)
    counter(D.Dr, e * (RI + D.u(2.2)), ym, 0, .6, 2.6, .5, 'furn_mid')
    D.P.bank(e * RI, y0, e * RI, ym + D.u(1.4), .6, 2.0, 'lockers', side=e)
def damage(D, e, y0, y1, ym, xo):
    D.P.bank(e * xo, y0, e * xo, ym, 1.0, 2.2, 'suits', side=-e); D.P.bank(e * xo, ym, e * xo, y1, .6, 2.0, 'lockers', side=-e)

def hold(D, e, poly):
    """A hold (deck 1 of a side hull): the gun trunks down its middle, an aisle on the inboard side. Port carries cargo, starboard ore and fuel."""
    P, u = D.P, D.u
    xs = [x for x, _ in poly]; ys = [y for _, y in poly]
    x0, x1, ya, yb = min(xs) + D.S.wall, max(xs) - D.S.wall, min(ys) + D.S.wall, max(ys) - D.S.wall
    X = lambda x: e * x
    P.walk(X(x0 + .16), ya + .3, X(x0 + .46), yb - .3)
    for sy in D.K.struts:
        P.walk(X(x0), sy - .16, X(x0 + .16), sy + .16); P.door(X(x0 + u(.2)), sy, 90, w=2.0)
    gys = [y for x, y, t in GUNS if x > 4]
    for gy in gys: P.hoist(X(5.38), gy)                                                   # a trunk under every gun
    for gy in gys[:-1]:
        ym = gy - 1.0
        if e < 0:                                                                         # cargo: stacked crates between the trunks, racks on the outer wall
            for k, (c, top) in enumerate((('furn_yellow', 'mod_cargo'), ('mod_cargo', 'furn_mid'))):
                P.crate(X(5.2 + k * .36), ym + (.15 if k else -.15), 0, c, top)
        else:                                                                             # ore and fuel: two tanks between each pair of trunks
            for tx in (5.15, 5.75): P.tank(X(tx), ym, r=1.5, h=3.8, m='furn_mid', glow='trim_glow')
    P.bank(X(x1), ya + .45, X(x1), yb - .45, 1.2, 3.4, 'racks' if e < 0 else 'pipes', side=-e)
    for yy in (2.2, -1.8): D.lamp(X(5.0), yy, 'cool')

def passages(D, e):
    P, u, W = D.P, D.u, D.W
    for k, sy in enumerate(D.K.struts):
        P.walk(e * C1, sy - .16, e * W(sy), sy + .16); P.walk(e * (W(sy) + .14), sy - .16, e * 4.38, sy + .16)
        for d in (-1, 1):
            D.K.low_wall(e * (W(sy) + .14), sy + d * .22, e * 4.38, sy + d * .22, .3)
            P.wall_x(sy + d * .2, e * (RW + u(.15)), e * W(sy), h=ROOM_H)
        P.door(e * (W(sy) - u(.3)), sy, 90, w=2.0)
        if k == 1: D.b.anchor('light_red', (e * 4.0, sy, D.z + u(3.0)))                    # the rear passages are the airlocks: next to the suit room

def engine_room(D):
    P, u, W, K, b, z = D.P, D.u, D.W, D.K, D.b, D.z
    for e in (-1, 1):
        if D.f == 0:
            P.door(e * RW, -4.1, 0, w=2.0)
            P.walk(e * C0, -4.42, e * (C1 + .14), -4.1); P.walk(e * 1.16, -4.42, e * C0, -4.22)
            P.machine(e * 2.0, -4.88, 4.0, 5.6, 2.6, glow='mod_power_glow')                  # the two reactors
            P.tank(e * 2.88, -5.0, r=1.3, h=3.2, glow='engine_glow')
            P.bank(e * 1.45, D.S.end + .15, e * 2.3, D.S.end + .15, .7, 1.3, 'screens', side=1)
        else:
            P.walk(e * 1.16, -4.42, e * C1, -4.22)
            P.machine(e * 1.95, -4.9, 3.2, 4.2, 2.4, glow='mod_power_glow')                  # power distribution
            P.bank(e * 1.45, D.S.end + .15, e * 2.1, D.S.end + .15, .6, 2.0, 'cells', side=1)
        P.walk(e * 1.16, K.ey0 - .05, e * 1.4, -4.42)
        b.box(e * 1.3, (K.ey0 + K.ey1) / 2, z, .34, u(.8), u(.5), 'furn_mid', top='mod_engine')
        D.lamp(e * 1.8, -4.8, 'teal')
    ladder(D, *LADDER, D.f == 0)
    if D.f == 0:
        P.console(-(W(-4.35) - u(.45)), -4.35, 90); P.seat(-(W(-4.35) - u(1.45)), -4.35, 90, m=None)   # the chief engineer's station

def deck1(D):
    b, S, K, P, Dr, u, W, z = D.b, D.S, D.K, D.P, D.Dr, D.u, D.W, D.z
    hy = K.hy
    s0, s1 = K.struts
    P.walk(-C1, hy + .14, C1, hy + .3)
    for e in (-1, 1):
        P.walk(e * C0, -4.1, e * C1, hy + .14)
        passages(D, e)
        for poly in S.pods: hold(D, e, poly)
    rooms(D, -1, [(4.1, mess), (2.78, galley)], s0 + .2)                                    # port: where the crew lives
    rooms(D, -1, [(s0 - .2, cabin4), (.89, cabin4), (.04, cabin4), (-.81, wash), (-1.5, laundry)], s1 + .2)
    rooms(D, -1, [(s1 - .2, lounge), (-3.3, gym)], -4.1)
    rooms(D, 1, [(4.1, workshop), (3.0, store)], s0 + .2)                                   # starboard: where it works
    rooms(D, 1, [(s0 - .2, sick_bay), (1.0, life), (0, garden), (-1.0, provisions)], s1 + .2)
    rooms(D, 1, [(s1 - .2, suits), (-3.3, damage)], -4.1)
    for yy in (3, 1, -1, -3): D.lamp(0, yy, 'cool')
    engine_room(D)

    # in front of the grid: the lab in the middle, a corridor past each side of it to the bow hold; the gas plant to port, the stairs to starboard
    K.lab_walls(1.6, 3.2)
    LX, BH = K.W / 2 + K.t, LAB_FRONT + K.t                                               # the lab's side wall, the bow hold's bulkhead (the lab's back wall)
    for e in (-1, 1):
        P.walk(e * (LX + .03), hy + .3, e * (LX + .25), BH - .02)
        P.wall_y(e * (LX + .29), hy + .34, BH, h=ROOM_H, gaps=[(4.9, 2.0)]); P.door(e * (LX + .29), 4.9, 90, w=2.0)
        P.wall_x(hy + .34, e * (LX + .31), e * W(hy + .34), h=ROOM_H)
        P.wall_x(BH, e * LX, e * W(BH), h=ROOM_H, gaps=[(e * (LX + .14), 2.0)])
    P.machine(-2.62, 4.72, 2.4, 3.2, 2.4, glow='mod_power_glow'); P.pump(-2.25, 5.12, 0)      # the gas plant: compressor, pump, a tank for each of the lab's four gases
    for k, (tx, ty) in enumerate(((-1.72, 4.58), (-2.06, 4.58), (-1.72, 5.12), (-1.72, 5.4))):
        Dr.tank(tx, ty, r=.85, h=2.6, m='furn_light', glow='gas_' + LAB_NAMES[k][len('collector_'):])
    D.lamp(-2.1, 4.9, 'cool')
    P.stairs(STAIRS[0], STAIRS[1], -90)                                                   # the main stairs up to the officers' deck
    P.bank(LX + .31, 5.08, LX + .31, 5.55, .6, 2.0, 'lockers', side=1)
    P.plant(1.75, 5.35)
    D.lamp(2.0, 4.9, 'cool')
    # the bow hold behind the cargo door: a lane up the middle, stacked crates either side, racks on the bulkhead, a loader drone
    P.walk(-.25, BH + .05, .25, 7.05)
    D.mark(0, 6.98, u(8.0), u(1.0), 'hazard', .008)
    P.bank(-1.0, BH + .03, 1.0, BH + .03, .7, 1.8, 'racks', side=1)
    for e in (-1, 1):
        for k, (c, top) in enumerate((('furn_yellow', 'mod_cargo'), ('mod_cargo', 'mod_cargo'), ('furn_light', 'furn_mid'), ('furn_mid', None))):
            P.crate(e * (1.75 - (k % 2) * .26), 5.98 + (k // 2) * .26, 0, c, top)
    P.drone(.85, 6.75)
    D.lamp(0, 6.3, 'cool'); D.lamp(-1.4, 6.3, 'cool'); D.lamp(1.4, 6.3, 'cool')

def deck2(D):
    b, S, K, P, Dr, u, W, z = D.b, D.S, D.K, D.P, D.Dr, D.u, D.W, D.z
    hy = K.hy
    P.walk(-C1, hy + .14, C1, hy + .3)                                                     # a corridor all round the grid, the engine room behind it
    for e in (-1, 1): P.walk(e * C0, -4.22, e * C1, hy + .14)
    for yy in (3, 1, -1, -3): D.lamp(0, yy, 'cool')
    ladder(D, 2.71, ISLAND[1], True)                                                      # up into flight control
    engine_room(D)
    # the officers' deck under the gun deck: a middle corridor from the grid to the bridge; cabins, the two chase guns' magazines
    B0, M0, M1, BR = hy + .42, 5.05, 5.55, 6.0
    P.wall_x(B0, -W(B0), W(B0), h=ROOM_H, gaps=[(0, 2.4)]); P.door(0, B0, 0, w=2.4)
    P.wall_x(BR, -W(BR), W(BR), h=ROOM_H, gaps=[(0, 2.4)]); P.door(0, BR, 0, w=2.4)
    P.walk(-.14, B0 + .03, .14, BR - .03)
    for e in (-1, 1):
        P.wall_y(e * .17, B0, BR, h=ROOM_H, gaps=[(4.75, 2.0), (5.3, 2.0), (5.78, 2.0)])
        for yy in (4.75, 5.3, 5.78): P.door(e * .17, yy, 90, w=2.0)
        for yy in (M0, M1): P.wall_x(yy, e * .19, e * W(yy), h=ROOM_H)
        P.hoist(e * 1.15, 5.3)                                                            # the magazine: the gun's trunk, ready charges
        P.bank(e * 1.5, M0 + .03, e * 2.05, M0 + .03, .7, 2.2, 'charges', side=1)
        P.crate(e * .75, 5.3, 0, 'mod_laser', 'mod_laser')
        D.lamp(e * 1.2, 5.3, 'red')
    # port: two officers, then the captain; starboard: the stairwell, then two officers
    for x in (-1.3, -1.85): bed(Dr, x, M0 - u(1.3), 0)
    Dr.desk(-.75, B0 + u(.6), 180, 1.6, .7); P.stool(-.75, B0 + u(1.35))
    D.lamp(-1.3, 4.75, 'warm')
    bed(Dr, -1.45, BR - u(1.3), 0); Dr.desk(-.7, M1 + u(.6), 180, 1.6, .7); P.stool(-.7, M1 + u(1.35)); P.plant(-1.75, M1 + u(.6))
    D.lamp(-1.0, 5.78, 'warm')
    for x in (.62, 1.3): bed(Dr, x, BR - u(1.3), 0)
    D.lamp(1.0, 5.78, 'warm')
    sx, sy = STAIRS
    D.mark(sx, sy, u(4.0), u(1.8), 'hazard', .008); D.mark(sx, sy, u(3.6), u(1.4), 'metal_black', .010)
    P.rail(sx - u(1.9), sy + u(.8), sx + u(1.9), sy + u(.8)); P.rail(sx - u(1.9), sy - u(.8), sx + u(1.9), sy - u(.8)); P.rail(sx - u(1.9), sy - u(.8), sx - u(1.9), sy + u(.8))
    P.bank(.3, B0 + .03, 1.3, B0 + .03, .6, 2.0, 'lockers', side=1)
    D.lamp(1.3, 4.75, 'cool')
    # the bridge at the bow, over the cargo door: pilot and navigator at the glass, gunnery and sensors at the sides, the captain behind the plot table
    for e in (-1, 1):
        P.console(e * .6, 6.8, 0); P.seat(e * .6, 6.8 - u(1.0), 0, m=None)
        P.console(e * (W(6.4) - u(.45)), 6.4, -90 * e, screens=3); P.seat(e * (W(6.4) - u(1.45)), 6.4, -90 * e, m=None)
        D.lamp(e * .9, 6.5, 'cool')
    P.holo_table(0, 6.5, 1.0); P.seat(0, 6.24, 0, m='furn_yellow')

def floor(b, S, f):
    D = Deck(b, S, f, deck_core(b, S, f, body=None if f == 0 else upper(S), pods=None if f == 0 else [], lab_front=LAB_FRONT))
    (deck1 if f == 0 else deck2)(D)

def people(b, S, f):
    """People for the check render (1.8 m): the crew of 17."""
    z = f * S.F
    spots = {0: [(-3.2, 3.6), (-3.0, 3.2), (-3.3, 2.5), (-3.2, -2.9), (3.2, 3.5), (3.2, .5), (3.1, -.5), (.1, 4.25), (0, 6.6), (-5.0, 1.0), (5.0, -1.0), (-3.3, -4.35)],
             1: [(-.6, 6.72), (.6, 6.72), (0, 6.2), (1.6, 6.4), (0, 5.0)]}
    for x, y in spots[f]: person(b, S, x, y, z)

DESIGNS = {ID: (hull, detail, floor, people)}
