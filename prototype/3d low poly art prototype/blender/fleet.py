# The ship classes in the new style, built by the recipe (docs/design/06-art-style.md -> Ship model recipe, code in shipkit.py).
# Each class: hull (every ship), detail (the player's ship only), floor (one per floor, inside), people (check renders only).
# Heights are in units (grid cells), but think in metres: S.u(m). Preview: blender -b --factory-startup -P preview.py -- maxf <out>
import math
import bpy
import kit
from kit import B
from shipkit import (Ship, Loft, mirror, flip, span, lerp_table, hexagon, barbette, engine_mount, gun, thruster, blade, GUN,
                     decal_rect, slope_dashes, greeble, Props, lab_room, person, tris, check_fit, check_paint, check_plan, check_swing)

POD_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1_dark', 'paint_1', 'paint_1_dark', 'paint_base_dark', 'paint_base_dark']
# the two-tier body: keel, chine (the plan's outline), lower wall up to a ledge at floor 2, the upper hull, its sloped edge and the roof
BODY_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1_dark', 'metal_mid', 'paint_base_dark', 'paint_base', 'paint_base',
             'paint_base', 'paint_base_dark', 'metal_mid', 'paint_1_dark', 'paint_base_dark', 'paint_base_dark']

# ================================================================= MAX FIGHTER
# A gun platform: a long armoured body holding the grid, four gun pods on struts with four guns each (16 laser slots), 4 engine slots.
# The lab fills the nose of deck 1; the bridge is not a window but the sensors and screens of the crew.
# Body stations: y -> (keel z, chine z, upper hull half width, roof z). The upper hull pinches in at the waist between the pods
# and rises at the stern into the engine house.
MAXF_BODY = [(6.87, (.10, .30, .78, .95)), (6.25, (-.05, .22, .95, 1.15)), (5.0, (-.25, .10, 1.65, 1.45)), (3.6, (-.42, 0, 2.7, 1.65)),
             (1.9, (-.48, 0, 2.7, 1.65)), (1.3, (-.52, 0, 2.42, 1.62)), (-.4, (-.52, 0, 2.42, 1.62)), (-1.0, (-.48, 0, 2.7, 1.65)),
             (-2.4, (-.45, 0, 2.7, 1.65)), (-2.6, (-.45, 0, 2.7, 1.95)), (-3.75, (-.42, 0, 2.7, 1.95)), (-5.18, (-.25, .05, 2.05, 1.85))]
LEDGE = .74
MAXF_GUNS = [(sx * x, y) for sx in (-1, 1) for y in (4.75, 2.65, -1.85, -3.95) for x in (4.5, 6.2)]
POD_TOP, MOUNT = 1.42, .25                      # pod roof, barbette height (1.8 m): the barrels clear the pod, fins and roof detail

def maxf_upper(S):
    """The outline of the upper hull (deck 2): narrower than the plan, pinched at the waist."""
    return mirror([(v[2], y) for y, v in MAXF_BODY])

def maxf_hull(b, S):
    def sec(y, x0, w):
        zb, za, wu, zr = lerp_table(MAXF_BODY, y)
        wb, zw, ri = .42 * w, max(.85, zr - .32), min(.35, wu * .35)
        right = [(wb, zb), (w, za), (w - .06, .62), (w - .15, LEDGE), (wu, LEDGE + .02), (wu, zw), (wu - ri, zr)]
        return [(-wb, zb)] + right + [(-x, z) for x, z in right[::-1][:-1]]
    H = Loft(b, S.body[0], [y for y, _ in MAXF_BODY], sec, BODY_MATS)

    # nose: two sensor horns where the plan has its notch. No window: deck 1 of the nose is the lab.
    b.sym(lambda: blade(b, [(.95, 7.1875), (1.1, 7.1875), (1.22, 6.3), (.6, 6.3)], .45, .9, 1.3, 'paint_2_dark', 'paint_2'))

    # dorsal spine: a sensor head at its nose, then a ridge of radiators running into the engine house
    sp = [(4.6, (.3, 1.75)), (3.8, (.7, 2.0)), (-1.8, (.8, 2.05)), (-2.65, (.8, 2.05))]
    spine = mirror([(.3, 4.601), (.7, 3.8), (.8, -1.8), (.8, -2.651)])
    Loft(b, spine, [4.6, 3.8, -1.8, -2.65], lambda y, x0, x1: [(-lerp_table(sp, y)[0], H.roof(y) - .04), (lerp_table(sp, y)[0], H.roof(y) - .04),
         (lerp_table(sp, y)[0] * .6, lerp_table(sp, y)[1]), (-lerp_table(sp, y)[0] * .6, lerp_table(sp, y)[1])], ['metal_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark'])
    b.lathe((0, 4.25, 1.85), (0, 4.25, 2.2), [(0, .32), (.4, .3), (1, .12)], 6, ['metal_mid', 'metal_light'], cap1='lamp_b')     # sensor head
    for k in range(5):                                                                    # radiator slots along the ridge
        decal_rect(b, (0, 2.9 - k * 1.1, 2.03 + .006), (.55, .5), (0, 0, 1), 'metal_black')

    # roof: armour plates in colour 1 beside the spine, accent stripes, skylights of both decks on the upper slopes
    def roof():
        for y0, y1 in ((3.25, 2.45), (2.25, -.75), (-.95, -2.3)):
            poly = [(1.05, y0), (1.75, y0), (2.0, y0 - .25), (2.0, y1 + .25), (1.75, y1), (1.05, y1)]
            Loft(b, poly, [y0 - .001, y0 - .25, y1 + .25, y1 + .001],
                 lambda y, x0, x1: [(x0, 1.6), (x1, 1.6), (x1 - .14, 1.76), (x0 + .04, 1.76)], ['metal_dark', 'paint_1_dark', 'paint_1', 'paint_1_dark'])
        decal_rect(b, (.92, .3, 1.66), (.05, 5.6), (0, 0, 1), 'paint_2')
    b.sym(roof)
    for i, j in ((6, 7), (8, 9)):                                                         # windows: right and left upper slope
        slope_dashes(b, H, i, j, 3.3, 2.0, 4, .35, .6, 'window')
        slope_dashes(b, H, i, j, -1.1, -2.3, 3, .35, .6, 'window')
        slope_dashes(b, H, i, j, 5.4, 3.9, 3, .35, .6, 'window_cool')
    for sx in (-1, 1):                                                                    # crew airlocks on the ledges at the waist, seen from above
        x = sx * 2.65
        decal_rect(b, (x, .45, LEDGE + .028), (S.u(3.6), S.u(3.6)), (0, 0, 1), 'hazard')
        decal_rect(b, (x, .45, LEDGE + .032), (S.u(2.6), S.u(2.6)), (0, 0, 1), 'metal_black')
        decal_rect(b, (x, -.1, LEDGE + .03), (.06, .06), (0, 0, 1), 'lamp_y')

    # engine house: a raised block over the engine slots with a radiator deck in colour 1
    b.prism([(-1.7, -2.8), (1.7, -2.8), (1.9, -3.0), (1.9, -4.7), (1.6, -5.0), (-1.6, -5.0), (-1.9, -4.7), (-1.9, -3.0)], 1.9, 2.0, 'paint_1_dark', top='paint_1', inset=.04)
    for k in range(4):
        decal_rect(b, (0, -3.2 - k * .45, 2.006), (2.8, .2), (0, 0, 1), 'metal_black')
    b.box(0, S.end + .1, S.u(-.5), 2.6, .2, S.top + .2 - S.u(-.5), 'paint_1_dark', top='paint_1')       # the engine frame on the stern
    for x, z in S.engine_slots():
        engine_mount(b, x, z, S.end - .002, .36)

    # struts and pods
    pods = []
    def side():
        for bar in S.bars:                                                                # hexagonal struts, as wide as the plan's bars
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            b.lathe((bar['x0'] + .1, yc, .55), (bar['x1'] + .1, yc, .55), [(0, r), (1, r)], 6, 'metal_mid')
            decal_rect(b, ((bar['x0'] + bar['x1']) / 2 + .1, yc, .55 + r * .87 + .004), (.06, r), (0, 0, 1), 'lamp_y')
        for poly in S.pods:
            ys = sorted({y for _, y in poly}, reverse=True)
            ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
            P = Loft(b, poly, ys, lambda y, x0, x1: [((x0 + x1) / 2 - (x1 - x0) / 4, -.2), ((x0 + x1) / 2 + (x1 - x0) / 4, -.2), (x1, .12), (x1, 1.12),
                     (x1 - .28, POD_TOP), (x0 + .28, POD_TOP), (x0, 1.12), (x0, .12)], POD_MATS)
            pods.append(P)
            slope_dashes(b, P, 3, 4, ys[1] - .1, ys[-2] + .1, 6, .25, .55, 'window')        # crew windows on the outer slope
            cx = sum(x for x, _ in poly) / len(poly)
            decal_rect(b, (cx + .05, (ys[0] + ys[-1]) / 2, POD_TOP + .006), (.05, abs(ys[0] - ys[-1]) - .9), (0, 0, 1), 'paint_2')
        for f in S.fins:                                                                  # the plan's fins: swept blades, below the gun barrels
            blade(b, f, .3, .8, 1.6, 'paint_2_dark', 'paint_2')
    b.sym(side)
    for sx, m in ((1, 'lamp_g'), (-1, 'lamp_r')):                                         # navigation lights on the outer pod corners
        for y in (5.5, -4.6):
            decal_rect(b, (sx * 6.55, y, POD_TOP + .006), (.1, .1), (0, 0, 1), m)

    slots = [(x, y, POD_TOP + MOUNT) for x, y in MAXF_GUNS]                               # 16 laser slots: four on every pod
    for x, y, _ in slots:
        barbette(b, x, y, POD_TOP, MOUNT)
    return H, slots

def maxf_detail(b, S):
    """The player's ship only: machinery on everything seen from above."""
    avoid = [(x, y, .38) for x, y in MAXF_GUNS]
    k = 0
    def g(x0, y0, x1, y1, z, h, **a):
        nonlocal k; k += 1
        greeble(b, S, x0, y0, x1, y1, z, h, seed=k, avoid=avoid, **a)
    for sx in (-1, 1):
        lo, hi = sorted((sx * .95, sx * .2))                                              # roof between the spine and the plates
        g(lo, -2.3, hi, 3.3, 1.65, S.u(1.5), density=.8)
        lo, hi = sorted((sx * 2.05, sx * 2.32))                                           # beside the plates, front and rear block
        g(lo, 2.0, hi, 3.4, 1.65, S.u(1.2), density=.8, paint=0)
        g(lo, -2.35, hi, -1.0, 1.65, S.u(1.2), density=.8, paint=0)
        lo, hi = sorted((sx * 2.45, sx * 2.84))                                           # the ledges at the waist (not the airlock)
        g(lo, -.4, hi, .05, LEDGE + .02, S.u(1.2), density=.9, paint=0)
        g(lo, .85, hi, 1.3, LEDGE + .02, S.u(1.2), density=.9, paint=0)
        lo, hi = sorted((sx * 1.0, sx * 1.85))                                            # nose roof in front of the plates
        g(lo, 3.5, hi, 4.8, 1.52, S.u(1.0), density=.7)
        for y0, y1 in ((2.0, 5.4), (-4.55, -1.2)):                                        # pod roofs round the barbettes, under the barrels
            lo, hi = sorted((sx * 4.2, sx * 6.55))
            g(lo, y0, hi, y1, POD_TOP, MOUNT * .8, density=.8)
    # engine house roof: radiator fins and pipes
    for sx in (-1, 1):
        lo, hi = sorted((sx * .3, sx * 1.75))
        g(lo, -4.85, hi, -2.95, 2.0, S.u(1.4), density=.9, paint=0)
    # struts: cable runs on top
    for sx in (-1, 1):
        for bar in S.bars:
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            for dy in (-.12, .12):
                b.box(sx * ((bar['x0'] + bar['x1']) / 2 + .1), yc + dy, .55 + r * .8, bar['x1'] - bar['x0'], S.u(.6), S.u(.6), 'metal')
    # antennas on the spine and a dish on the engine house
    for y in (3.3, -1.4):
        b.box(.25, y, 2.04, S.u(.3), S.u(.3), S.u(6), 'metal'); b.box(.25, y, 2.04 + S.u(6), S.u(.6), S.u(.6), S.u(.4), 'lamp_r')
    b.lathe((-1.1, -4.2, 2.0), (-1.1, -4.2, 2.0 + S.u(2.2)), [(0, S.u(.6)), (.5, S.u(.6)), (.55, S.u(2.6)), (1, S.u(2.9))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')

def maxf_floor(b, S, f):
    """One deck seen from inside, as a cutaway: walls cut low with light caps so the camera sees into every room, grated walkways
    joining everything, rooms packed with equipment like the pixel art, and ceiling lights as light_<kind> anchors (art.lights)."""
    z = f * S.F
    u = S.u
    P = Props(b, S, z)
    cut = u(1.6)
    def shell(poly, deck='deck_plate'):
        inner = kit.offset_poly(poly, S.wall)
        b.prism(inner, z - .04, z, deck)
        b.ring(poly, inner, z - .04, z + cut, 'furn_dark', top='furn_light')
        return inner
    def low_wall(x0, y0, x1, y1, t=.4):
        b.box((x0 + x1) / 2, (y0 + y1) / 2, z, max(abs(x1 - x0), u(t)), max(abs(y1 - y0), u(t)), cut, 'furn_dark', top='furn_light')
    body = shell(S.body[0] if f == 0 else maxf_upper(S))
    for poly in S.pods:
        shell(poly); shell(flip(poly))
    wall = lambda y: span(body, y)[1]
    hx, hy = S.gw / 2, S.gh / 2
    W, D = S.lab
    lab_y = 6.1 - D / 2

    # the grid in its well, lit edges; the engine slot tiles behind it
    b.box(0, 0, z, 2 * hx + .24, 2 * hy + .24, .015, 'furn_dark', top='tile_edge')
    for i in range(S.gw):                                                                  # the cells: flat plates, one face each
        for j in range(S.gh):
            decal_rect(b, (-hx + i + .5, -hy + j + .5, z + .018), (.94, .94), (0, 0, 1), 'tile')
    for e in (-1, 1):
        decal_rect(b, (e * (hx + .09), 0, z + .018), (u(.2), 2 * hy + .1), (0, 0, 1), 'lamp_b')
        decal_rect(b, (0, e * (hy + .09), z + .018), (2 * hx + .1, u(.2)), (0, 0, 1), 'lamp_b')
    ey0, ey1 = S.p['engineRow']['y0'], S.p['engineRow']['y1']
    b.box(0, (ey0 + ey1) / 2, z, S.per + .24, 1.24, .015, 'furn_dark', top='tile_edge')
    for x in S.engine_x:
        decal_rect(b, (x, (ey0 + ey1) / 2, z + .018), (.94, .94), (0, 0, 1), 'tile_engine')
    for x in S.engine_x:
        b.prism([(x - .25, ey0 + .55), (x, ey0 + .3), (x + .25, ey0 + .55), (x + .25, ey0 + .7), (x, ey0 + .45), (x - .25, ey0 + .7)], z + .02, z + .03, 'lamp_b')
    P.walk(-2.45, hy + .12, 2.45, hy + .42)                                               # cross walkway in front of the grid

    struts = [((q['y0'] + q['y1']) / 2) for q in S.bars]
    def pod(poly):
        xs = [x for x, _ in poly]; ys = [y for _, y in poly]
        x0, x1 = min(xs) + S.wall, max(xs) - S.wall
        ya, yb = min(ys) + .45, max(ys) - .45
        xc = (x0 + x1) / 2
        sy = [y for y in struts if min(ys) < y < max(ys)][0]
        P.walk(xc - .2, ya - .25, xc + .2, yb + .25)
        P.walk(x0, sy - .2, xc - .2, sy + .2)
        if f == 0:                     # crew deck: sleeping capsules along both walls, tables, galley, lockers
            P.bank(x1, ya, x1, yb, 2.2, 2.4, 'capsules', side=-1)
            P.bank(x0, ya, x0, sy - .3, 2.2, 2.4, 'capsules', side=1)
            P.bank(x0, sy + .3, x0, yb, 2.2, 2.4, 'capsules', side=1)
            for k in range(3):
                P.table((xc + .2 + x1 - u(2.2)) / 2 + .02, ya + .35 + k * (yb - ya - .7) / 2, 90)
            for k in range(2):
                P.locker((xc + .2 + x1 - u(2.2)) / 2 + .02, ya + .35 + (k + .5) * (yb - ya - .7) / 2, 90)
            for yy in (ya + .5, yb - .5):
                P.table((x0 + u(2.2) + xc - .2) / 2, yy, 90)
            P.console((x0 + u(2.2) + xc - .2) / 2, (sy + (yb - .5 if sy < (ya + yb) / 2 else ya + .5)) / 2, 0)
            P.bank(xc - .75, max(ys) - S.wall - .02, xc + .75, max(ys) - S.wall - .02, .7, 1.0, 'galley', side=-1)
            P.bank(xc - .75, min(ys) + S.wall + .02, xc + .75, min(ys) + S.wall + .02, .6, 2.0, 'lockers', side=1)
            P.plant(xc - .45, sy + .45); P.plant(xc + .45, sy - .45)
            P.lamps(x0, ya, x1, yb, 'warm', 8)
        else:                          # magazine: racks of charges, an ammunition hoist under every gun, loader rails
            P.bank(x1, ya, x1, yb, 1.4, 2.4, 'charges', side=-1)
            P.bank(x0, ya, x0, sy - .3, 1.4, 2.4, 'charges', side=1)
            P.bank(x0, sy + .3, x0, yb, 1.4, 2.4, 'charges', side=1)
            for gx, gy in MAXF_GUNS:
                if gx > 0 and min(ys) < gy < max(ys):
                    P.hoist(gx, gy)
                    decal_rect(b, ((gx + (x1 if gx > xc else x0)) / 2, gy, z + .006), (abs(gx - (x1 if gx > xc else x0)), u(.4)), (0, 0, 1), 'hazard')
            gys = sorted(gy for gx, gy in MAXF_GUNS if gx > 0 and min(ys) < gy < max(ys))
            for yy in (ya + .1, (gys[0] + gys[1]) / 2, yb - .1):                          # racks of charges across the bays, back to back
                for bx0, bx1 in ((x0 + u(1.6), xc - .25), (xc + .25, x1 - u(1.6))):
                    if abs(yy - sy) > .4 or bx0 > xc:
                        P.bank(bx0, yy, bx1, yy, .7, 2.2, 'charges', side=1); P.bank(bx0, yy, bx1, yy, .7, 2.2, 'charges', side=-1)
            for gx, gy in MAXF_GUNS:
                if gx > 0 and min(ys) < gy < max(ys):
                    P.crates(gx + (.42 if gx < xc else -.42), gy, 0, n=1, m='mod_laser'); P.seat(gx, gy - .38, 0)
            P.lamps(x0, ya, x1, yb, 'red', 9)

    def side():
        P.walk(hx + .13, -hy - .1, hx + .45, hy + .12)                                    # walkway beside the grid
        for k in range(12):                                                                # wall ribs
            y = 3.4 - k * .65
            b.box(wall(y) - u(.2), y, z, u(.4), u(.4), cut + .01, 'metal_dark')
        P.pipes(wall(3.4) - u(.55), 3.4, wall(-3.6) - u(.55), -3.6, n=1, h0=1.2)
        for poly in S.pods:
            pod(poly)
        if f == 0:
            for sy in struts:                                                              # corridors through the struts
                P.walk(hx + .45, sy - .2, wall(sy), sy + .2)
                P.walk(wall(sy) + .14, sy - .2, 4.0, sy + .2)
                for e in (-1, 1):
                    low_wall(wall(sy) + .14, sy + e * .26, 4.0, sy + e * .26, .3)
                P.door(wall(sy) - u(.3), sy, 90, w=3.0)
            # along the side: space suits, lockers, an airlock under the roof hatch, terminals, the stairs up, power cells
            P.bank(wall(2.5), 2.5, wall(1.4), 1.4, 1.0, 2.2, 'suits', side=-1)
            P.bank(wall(1.15), 1.15, wall(.95), .95, .6, 2.0, 'lockers', side=-1)
            P.airlock(2.65, .45)
            P.bank(wall(-.1), -.1, wall(-1.2), -1.2, .8, 1.2, 'screens', side=-1)
            for y in (-.35, -.95):
                P.seat(wall(y) - u(1.7), y, 90)
            P.stairs(wall(-2.0) - u(1.0), -2.0, 0)
            P.bank(wall(-2.6), -2.6, wall(-2.75), -2.75, .6, 1.9, 'cells', side=-1)
            P.lamps(hx + .45, -3.4, wall(0), 3.4, 'cool', 9)
            # engine room at the stern: coolant tanks, conduits from the engine slots, screens on the stern wall
            P.walk(S.per / 2 + .13, ey0 - .05, S.per / 2 + .4, -hy - .1)
            P.tank(1.85, -4.35, r=1.4, h=3.2, m='mod_engine', glow='engine_glow'); P.tank(1.85, -3.85, r=.8, h=2.2, glow='trim_glow')
            b.box(1.35, (ey0 + ey1) / 2, z, .5, u(.8), u(.6), 'furn_mid', top='mod_engine')
            P.bank(1.3, S.end + .15, 2.1, S.end + .15, .7, 1.3, 'screens', side=1)
            P.lamps(1.2, ey0, 2.2, -hy, 'teal', 8)
        else:
            P.walk(S.per / 2 + .13, ey0 - .05, S.per / 2 + .4, -hy - .1)
            # along the side: computer racks at the front, life support at the back, the stairwell from deck 1
            P.bank(wall(3.4), 3.4, wall(1.9), 1.9, .6, 2.2, 'servers', side=-1)
            P.rail(wall(-1.65) - u(2.1), -1.65, wall(-1.65) - u(2.1), -2.35)
            P.rail(hx + .45, -1.65, wall(-1.65) - u(.3), -1.65)
            P.bank(wall(-2.55), -2.55, wall(-3.4), -3.4, .6, 2.0, 'cells', side=-1)
            P.lamps(hx + .45, -3.4, wall(0) + .05, 3.4, 'cool', 10)
            # power room at the stern: machines with a lit top, capacitor banks
            P.machine(1.85, -4.3, 3.2, 4.2, 2.4, glow='mod_power_glow')
            P.bank(1.3, S.end + .15, 2.1, S.end + .15, .7, 2.0, 'cells', side=1)
            P.lamps(1.2, ey0, 2.2, -hy, 'warm', 8)
    b.sym(side)

    if f == 0:
        # the lab fills the nose (its own model on the 'lab' anchor); behind it the command room with the holo table
        t = u(.4)
        for x0, x1 in ((-W / 2 - t, -u(1.6)), (u(1.6), W / 2 + t)):
            low_wall(x0, lab_y - D / 2 - t / 2, x1, lab_y - D / 2 - t / 2)
        for e in (-1, 1):
            low_wall(e * (W / 2 + t / 2), lab_y - D / 2, e * (W / 2 + t / 2), lab_y + D / 2)
        low_wall(-W / 2 - t, lab_y + D / 2 + t / 2, W / 2 + t, lab_y + D / 2 + t / 2)
        P.door(0, lab_y - D / 2 - t / 2, 0, w=3.2)
        b.anchor('lab', (0, lab_y, z))
        cy = (hy + .42 + lab_y - D / 2) / 2
        P.holo_table(0, cy - .03, 1.8)
        for e in (-1, 1):
            P.bank(e * u(2.0), lab_y - D / 2 - t, e * 2.15, lab_y - D / 2 - t, .8, 1.1, 'screens', side=-1)
            for k in range(3):
                P.seat(e * (u(3.0) + k * .3), lab_y - D / 2 - t - u(1.4), 180)
            P.console(e * .45, cy - .03, -90 * e)
            P.console(e * 1.65, cy, 0, screens=3); P.seat(e * 1.65, cy - .12, 0)
            P.plant(e * 2.1, hy + .55)
        P.seat(0, cy - .4, 0, m='furn_yellow')
        P.lamps(-2.2, hy + .42, 2.2, lab_y - D / 2, 'cool', 9)
        b.anchor('light_red', (0, cy, z + u(3.5)))
        # the sensor horns' space in the very nose
        P.bank(-.5, 6.55, .5, 6.55, .6, 1.6, 'servers', side=-1)
    else:
        # the sensor room over the lab, a workshop behind it with a repair drone
        low_wall(-2.0, 4.45, -u(1.6), 4.45); low_wall(u(1.6), 4.45, 2.0, 4.45)
        P.door(0, 4.45, 0, w=3.2)
        P.tank(0, 5.55, r=1.8, h=3.0, glow='core_glow')
        for e in (-1, 1):
            P.bank(e * 1.0, 4.65, e * 1.0, 5.8, .6, 2.0, 'servers', side=-e)
            P.console(e * .5, 4.85, 180 + 30 * e); P.seat(e * .5, 4.7, 30 * e)
            P.console(e * .62, 5.6, 90 * e); P.seat(e * .5, 5.6, -90 * e)
        P.lamps(-1.0, 4.5, 1.0, 6.2, 'cool', 8)
        P.drone(-1.6, 4.05); P.drone(-.95, 4.05)
        P.bank(.3, 4.43, 2.0, 4.43, .7, 1.8, 'tools', side=-1)
        P.desk(.6, 4.05, 0, 2.4, 1.0); P.desk(1.2, 4.05, 0, 2.4, 1.0); P.seat(.6, 3.97, 0); P.seat(1.2, 3.97, 0)
        P.crates(1.85, 4.05, 0, n=2); P.crates(-2.05, 4.0, 90, n=2)
        P.bank(-.3, 4.43, -1.3, 4.43, .7, 1.8, 'racks', side=-1)
        P.lamps(-2.1, hy + .42, 2.1, 4.45, 'warm', 9)

def maxf_people(b, S, f):
    """People for the check render: crew at work, at human size (1.8 m)."""
    z = f * S.F
    spots = {0: [(2.3, 1.0), (2.3, 1.12), (-.35, 4.25), (.35, 4.2), (-1.4, 4.45), (5.38, 3.8), (5.0, 2.4), (-5.38, -2.2), (1.3, -4.2), (-2.3, -.6)],
             1: [(5.3, 3.4), (-5.4, -2.6), (.5, 4.65), (-.5, 4.7), (-1.0, 4.2), (2.25, 2.4), (1.5, -3.85)]}
    for x, y in spots[f]:
        person(b, S, x, y, z)

DESIGNS = {'maxf': (maxf_hull, maxf_detail, maxf_floor, maxf_people)}

def build(name, people=False):
    """'maxf' -> [hull, detail, guns, thrusters]: guns and thrusters are their own models on every slot, the detail only on the player's ship.
    'maxf_floor_0' -> [floor (+ lab on deck 1)] (+ people with people=True)."""
    sid = name.split('_floor_')[0]
    S = Ship(sid)
    hull, detail, floor, crowd = DESIGNS[sid]
    if '_floor_' in name:
        f = int(name.split('_floor_')[1])
        b = B(); floor(b, S, f)
        out = [b.build(name)]
        bpy.context.view_layer.update()
        labs = [o for o in bpy.data.objects if o.name.startswith('lab_') and o.parent == out[0]]
        if labs:
            l = B(); lab_room(l, S); lob = l.build('lab'); lob.location = labs[0].location
            out.append(lob); print('LAB_TRIS', tris(lob))
        if people:
            p = B(); crowd(p, S, f); out.append(p.build(name + '_people'))
        print('FLOOR_TRIS', f, tris(out[0]))
        return out
    b, d, g, t = B(), B(), B(), B()
    H, slots = hull(b, S)
    detail(d, S)
    for x, y, z in slots:
        gun(g, x, y, z)
    for x, z in S.engine_slots():
        thruster(t, x, S.end - .01, z, .36, .95)
    ship, det, guns, thr = b.build(sid), d.build(sid + '_detail'), g.build(sid + '_guns'), t.build(sid + '_thrusters')
    bpy.context.view_layer.update()
    check_plan(S, ship); check_fit(S, ship); check_swing(S, slots, [ship, det]); check_paint(ship)
    n = lambda k: sum(1 for o in bpy.data.objects if o.name.startswith(k + '_') and o.parent == ship)
    print('TRIS hull', tris(ship), 'guns', tris(guns), 'thrusters', tris(thr), 'total', tris(ship) + tris(guns) + tris(thr),
          '| detail', tris(det), '| laser slots', n('laser'), 'engine slots', n('engine'))
    return [ship, det, guns, thr]
