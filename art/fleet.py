# The ship classes in the new style, built by the recipe (docs/design/06-art-style.md -> Ship model recipe, code in shipkit.py).
# Each class: hull (every ship), detail (the player's ship only), floor (one per floor, inside), people (check renders only).
# Heights are in units (grid cells), but think in metres: S.u(m). Preview: blender -b --factory-startup -P preview.py -- maxf <out>
import math
import bpy
import kit
from kit import B, part_def, tri_count
from shipkit import (Ship, deck_core, hull_door, Loft, mirror, flip, span, lerp_table, hexagon, barbette, engine_mount, gun, thruster, blade, GUN,
                     decal_rect, bridge, portholes, greeble, Props, place_lab, LAB_FRONT_WALL, person, tris, check_fit, check_paint, check_plan, check_swing, check_lab)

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
    with b.flat():
        H = Loft(b, S.body[0], [y for y, _ in MAXF_BODY], sec, BODY_MATS)

    # nose: two sensor horns where the plan has its notch. No window: deck 1 of the nose is the lab.
    b.sym(lambda: blade(b, [(.95, 7.1875), (1.1, 7.1875), (1.22, 6.3), (.6, 6.3)], .45, .9, 1.3, 'paint_2_dark', 'paint_2'))

    # dorsal spine: a sensor head at its nose, then a ridge of radiators running into the engine house
    sp = [(4.6, (.3, 1.75)), (3.8, (.7, 2.0)), (-1.8, (.8, 2.05)), (-2.65, (.8, 2.05))]
    spine = mirror([(.3, 4.601), (.7, 3.8), (.8, -1.8), (.8, -2.651)])
    with b.flat():
        Loft(b, spine, [4.6, 3.8, -1.8, -2.65], lambda y, x0, x1: [(-lerp_table(sp, y)[0], H.roof(y) - .04), (lerp_table(sp, y)[0], H.roof(y) - .04),
             (lerp_table(sp, y)[0] * .6, lerp_table(sp, y)[1]), (-lerp_table(sp, y)[0] * .6, lerp_table(sp, y)[1])], ['metal_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark'])
    b.lathe((0, 4.25, 1.85), (0, 4.25, 2.2), [(0, .32), (.4, .3), (1, .12)], 6, ['metal_mid', 'metal_light'], cap1='lamp_b')     # sensor head
    for k in range(5):                                                                    # radiator slots along the ridge
        decal_rect(b, (0, 2.9 - k * 1.1, 2.03 + .012), (.55, .5), (0, 0, 1), 'metal_black')

    # roof: armour plates in colour 1 beside the spine, accent stripes, skylights of both decks on the upper slopes
    def roof():
        for y0, y1 in ((3.25, 2.45), (2.25, -.75), (-.95, -2.3)):
            poly = [(1.05, y0), (1.75, y0), (2.0, y0 - .25), (2.0, y1 + .25), (1.75, y1), (1.05, y1)]
            with b.flat():
                Loft(b, poly, [y0 - .001, y0 - .25, y1 + .25, y1 + .001],
                     lambda y, x0, x1: [(x0, 1.6), (x1, 1.6), (x1 - .14, 1.76), (x0 + .04, 1.76)], ['metal_dark', 'paint_1_dark', 'paint_1', 'paint_1_dark'])
        decal_rect(b, (.92, .3, 1.66), (.05, 5.6), (0, 0, 1), 'paint_2')
    b.sym(roof)
    for i, j in ((6, 7), (8, 9)):                                                         # windows: right and left upper slope
        portholes(b, H, i, j, 3.3, 2.0, 4, .35, .6)
        portholes(b, H, i, j, -1.1, -2.3, 3, .35, .6)
        bridge(b, H, i, j, 5.4, 3.9, 3, .35, .6)
    for sx in (-1, 1):                                                                    # crew airlocks on the ledges at the waist, seen from above
        w = span(S.body[0], .45)[1] - S.u(1.3)
        decal_rect(b, (sx * w, .45, LEDGE + .028), (S.u(1.9), S.u(2.8)), (0, 0, 1), 'hazard')
        decal_rect(b, (sx * (w + S.u(.2)), .45, LEDGE + .036), (S.u(1.5), S.u(1.9)), (0, 0, 1), 'metal_black')     # .008 over the hazard: still apart when the Hush shrinks it
        decal_rect(b, (sx * (w - S.u(.75)), .45, LEDGE + .044), (.05, .05), (0, 0, 1), 'lamp_r')

    # engine house: a raised block over the engine slots with a radiator deck in colour 1
    with b.flat():
        b.prism([(-1.7, -2.8), (1.7, -2.8), (1.9, -3.0), (1.9, -4.7), (1.6, -5.0), (-1.6, -5.0), (-1.9, -4.7), (-1.9, -3.0)], 1.86, 2.0, 'paint_1_dark', top='paint_1', inset=.04)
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
            with b.flat():
                P = Loft(b, poly, ys, lambda y, x0, x1: [((x0 + x1) / 2 - (x1 - x0) / 4, -.2), ((x0 + x1) / 2 + (x1 - x0) / 4, -.2), (x1, .12), (x1, 1.12),
                         (x1 - .28, POD_TOP), (x0 + .28, POD_TOP), (x0, 1.12), (x0, .12)], POD_MATS)
            pods.append(P)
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
        a['density'] = a.get('density', .75) * .5                                          # half the roof machinery (user, 2026-12-11)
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
            for dy in (0,):
                b.box(sx * ((bar['x0'] + bar['x1']) / 2 + .1), yc + dy, .55 + r * .8, bar['x1'] - bar['x0'], S.u(.6), S.u(.6), 'metal')
    # antennas on the spine and a dish on the engine house
    for y in (-1.4,):
        b.box(.25, y, 2.04, S.u(.3), S.u(.3), S.u(6), 'metal'); b.box(.25, y, 2.04 + S.u(6), S.u(.6), S.u(.6), S.u(.4), 'lamp_r')
    b.lathe((-1.1, -4.2, 2.0), (-1.1, -4.2, 2.0 + S.u(2.2)), [(0, S.u(.6)), (.5, S.u(.6)), (.55, S.u(2.6)), (1, S.u(2.9))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')

def maxf_floor(b, S, f):
    """One deck seen from inside: walls the full floor height (5 m, the tallest a module may be) with light caps, grated walkways,
    rooms packed with equipment like the pixel art. Lights (light_<kind> anchors, data/lights.json) only where people work: the lab,
    the middle of the body and the engines; the four pods are dark machinery. Furniture and machines are library parts."""
    K = deck_core(b, S, f, body=None if f == 0 else maxf_upper(S), lab_front=6.1, door_w=3.0)
    z, u, P, cut, low_wall, wall, hx, hy, ey0, ey1, struts = K.z, K.u, K.P, K.cut, K.low_wall, K.wall, K.hx, K.hy, K.ey0, K.ey1, K.struts
    iw = lambda y: wall(y) - S.wall                                                       # the inner face of the side wall: rows stand against it
    D, lab_y, t = K.D, K.lab_y, K.t
    P.walk(-2.45, hy + .12, 2.45, hy + .42)                                               # cross walkway in front of the grid

    def pod(poly):
        xs = [x for x, _ in poly]; ys = [y for _, y in poly]
        x0, x1 = min(xs) + S.wall, max(xs) - S.wall
        ya, yb = min(ys) + .45, max(ys) - .45
        xc = (x0 + x1) / 2
        sy = [y for y in struts if min(ys) < y < max(ys)][0]
        P.walk(xc - .2, ya - .25, xc + .2, yb + .25)
        P.walk(x0, sy - .2, xc - .2, sy + .2)
        if f == 0:                     # gun power: capacitor banks, pipe walls, coolant tanks and pumps, no lights, no crew
            P.bank(x1, ya, x1, yb, 1.6, 3.6, 'cells', side=-1)
            P.bank(x0, ya, x0, sy - .3, 1.2, 3.4, 'pipes', side=1)
            P.bank(x0, sy + .3, x0, yb, 1.2, 3.4, 'pipes', side=1)
            for k in range(3):
                yy = ya + .35 + k * (yb - ya - .7) / 2
                P.tank((xc + .2 + x1 - u(1.6)) / 2 + .02, yy, r=1.5, h=3.8, m='furn_mid', glow='trim_glow')
                if k < 2: P.pump((xc + .2 + x1 - u(1.6)) / 2 + .02, yy + (yb - ya - .7) / 4, 90)
            for yy in (ya + .45, yb - .45):
                P.machine((x0 + u(1.2) + xc - .2) / 2, yy, 3.4, 3.0, 3.2, m='furn_mid', glow='mod_power_glow')
            P.fan((x0 + u(1.2) + xc - .2) / 2, (ya + yb) / 2 + (.5 if sy < (ya + yb) / 2 else -.5), 2.4)
            P.bank(xc - .75, max(ys) - S.wall - .02, xc + .75, max(ys) - S.wall - .02, .8, 3.0, 'servers', side=-1)
            P.bank(xc - .75, min(ys) + S.wall + .02, xc + .75, min(ys) + S.wall + .02, .8, 3.0, 'pipes', side=1)
        else:                          # magazine, automatic and dark: racks of charges, an ammunition hoist under every gun, loader rails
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
                    P.crates(gx + (.42 if gx < xc else -.42), gy, 0, n=1, m='mod_laser')

    def side():
        P.walk(hx + .13, -hy - .1, hx + .45, hy + .12)                                    # walkway beside the grid
        for k in range(12):                                                                # wall ribs
            y = 3.4 - k * .65
            b.box(wall(y) - u(.2), y, z, u(.4), u(.4), cut + .01, 'metal_dark')
        for ya, yb in ((3.4 if f else 2.9, -2.8), (-3.35, -3.6)) if f == 0 else ((3.4, -3.6),):                 # the pipe along the wall, none across the doors to the pods
            P.pipes(wall(ya) - u(.55), ya, wall(yb) - u(.55), yb, n=1, h0=1.2)
        for poly in S.pods:
            pod(poly)
            P.ladder((min(x for x, _ in poly) + max(x for x, _ in poly)) / 2, max(y for _, y in poly) - .62, 0, up=f == 0)       # from the gun power room up to the magazine
        if f == 0:
            for sy in struts:                                                              # corridors through the struts
                P.walk(hx + .45, sy - .2, wall(sy), sy + .2)
                P.walk(wall(sy) + .14, sy - .2, 4.0, sy + .2)
                for e in (-1, 1):
                    low_wall(wall(sy) + .14, sy + e * .26, 4.0, sy + e * .26, .3)
                P.door(wall(sy) - u(.3), sy, 90, w=3.0)
            # along the side: space suits, lockers, the airlock, terminals, the stairs up, power cells
            P.bank(iw(2.5), 2.5, iw(1.4), 1.4, 1.0, 2.2, 'suits', side=-1)
            P.bank(iw(1.15), 1.15, iw(.95), .95, .6, 2.0, 'lockers', side=-1)
            P.airlock_room(wall(.45) - u(3.0), wall(.45), .26, .64)
            P.bank(iw(-.1), -.1, iw(-1.2), -1.2, .8, 1.2, 'screens', side=-1)
            P.stairs(span(kit.offset_poly(maxf_upper(S), S.wall), -2.0)[1] - u(1.0), -2.0, 0)   # inside the narrower deck above too
            P.bank(iw(-2.6), -2.6, iw(-2.75), -2.75, .6, 1.9, 'cells', side=-1)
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
            P.bank(iw(3.4), 3.4, iw(1.9), 1.9, .6, 2.2, 'servers', side=-1)
            P.rail(wall(-1.65) - u(2.1), -1.65, wall(-1.65) - u(2.1), -2.35)
            P.rail(hx + .45, -2.35, wall(-2.35) - u(.3), -2.35)                             # the stairs come up at its front end
            P.bank(iw(-2.55), -2.55, iw(-3.4), -3.4, .6, 2.0, 'cells', side=-1)
            P.lamps(hx + .45, -3.4, wall(0) + .05, 3.4, 'cool', 10)
            # power room at the stern: machines with a lit top, capacitor banks
            P.machine(1.85, -4.3, 3.2, 4.2, 2.4, glow='mod_power_glow')
            P.bank(1.3, S.end + .15, 2.1, S.end + .15, .7, 2.0, 'cells', side=1)
            P.lamps(1.2, ey0, 2.2, -hy, 'warm', 8)
    b.sym(side)

    if f == 0:
        # the lab fills the nose (its own model on the 'lab' anchor); behind it the command room with the holo table
        K.lab_walls(1.6, 3.2)
        cy = (hy + .42 + lab_y - D / 2) / 2
        P.holo_table(0, cy - .03, 1.8)
        for e in (-1, 1):
            P.bank(e * u(2.0), lab_y - D / 2 - t, e * 2.15, lab_y - D / 2 - t, .8, 1.1, 'screens', side=-1)
            P.console(e * .45, cy - .03, -90 * e)
            P.console(e * 1.65, cy, 0, screens=3)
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
            P.console(e * .5, 4.85, 180 + 30 * e); P.console(e * .62, 5.6, 90 * e)
        P.lamps(-1.0, 4.5, 1.0, 6.2, 'cool', 8)
        P.drone(-1.6, 4.05); P.drone(-.95, 4.05)
        P.bank(.3, 4.43, 2.0, 4.43, .7, 1.8, 'tools', side=-1)
        P.desk(.6, 4.05, 0, 2.4, 1.0); P.desk(1.2, 4.05, 0, 2.4, 1.0)
        P.crates(1.85, 4.05, 0, n=2); P.crates(-2.05, 4.0, 90, n=2)
        P.bank(-.3, 4.43, -1.3, 4.43, .7, 1.8, 'racks', side=-1)
        P.lamps(-2.1, hy + .42, 2.1, 4.45, 'warm', 9)

def maxf_people(b, S, f):
    """People for the check render: crew at work, at human size (1.8 m)."""
    z = f * S.F
    spots = {0: [(2.3, 1.0), (-.35, 4.25), (.35, 4.2), (-1.2, 4.45), (1.3, -4.2), (-2.3, -.6)],
             1: [(.5, 4.65), (-1.0, 4.2), (2.25, 2.4), (1.5, -3.85)]}
    for x, y in spots[f]:
        person(b, S, x, y, z)

# ================================================================= NANO
# The starter: a patched-up service pod. A short armoured body holding the 1 x 3 grid, two fuel and power pods on short struts,
# one gun on a mount on the centre line at the nose, one engine. The lab sits in front of the grid, scaled down to fit (S.lab_place).
# Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 2 m shoulder.
NANO_BODY = [(3.4365, (.12, .30, .74)), (3.0625, (.02, .20, .90)), (2.125, (-.30, .04, .92)), (1.5, (-.40, 0, .95)),
             (-2.25, (-.38, 0, .95)), (-3.1865, (-.20, .06, .95))]
NANO_POD_TOP, NANO_GUN, NANO_MOUNT = .88, (0, 2.6), .25
NANO_AIRLOCK = (-.15, .2)                                  # the airlock's chamber along y, on the right side: its outer door is in the hull's shoulder
NANO_BODY_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1_dark', 'paint_base', 'paint_1_dark', 'paint_base_dark', 'paint_base_dark']

def nano_hull(b, S):
    def sec(y, x0, w):
        zb, za, zr = lerp_table(NANO_BODY, y)
        wb, wu = .42 * w, max(.22, w - .27)
        zs = zr - .24
        right = [(wb, zb), (w, za), (w - .04, zs), (wu, zr)]
        return [(-wb, zb)] + right + [(-x, z) for x, z in right[::-1][:-1]]
    with b.flat():    # hull panels: one AO value each, or the sides and roof fade from dark to light like smoke (check_model aograd)
        H = Loft(b, S.body[0], [y for y, _ in NANO_BODY], sec, NANO_BODY_MATS)

    # roof: a ridge down the middle with a sensor head, armour plates in colour 1 (one is a patch in colour 2)
    ridge = mirror([(.2, 1.401), (.2, -1.801)])
    Loft(b, ridge, [1.4, -1.8], lambda y, x0, x1: [(x0, .95 - .02), (x1, .95 - .02), (x1 * .6, 1.08), (x0 * .6, 1.08)],
         ['metal_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark'])
    b.lathe((0, 1.2, 1.06), (0, 1.2, 1.2), [(0, .2), (.4, .18), (1, .08)], 6, ['metal_mid', 'metal_light'], cap1='lamp_b')
    def plate(x0, x1, y0, y1, m1='paint_1_dark', m2='paint_1'):
        poly = [(x0 + .06, y0), (x1 - .06, y0), (x1, y0 - .06), (x1, y1 + .06), (x1 - .06, y1), (x0 + .06, y1), (x0, y1 + .06), (x0, y0 - .06)]
        with b.flat(): Loft(b, poly, [y0 - .001, y0 - .06, y1 + .06, y1 + .001], lambda y, a, c: [(a, .93), (c, .93), (c - .08, 1.01), (a + .04, 1.01)], ['metal_dark', m1, m2, m1])
    plate(.38, .8, 1.35, .45)                                                            # the right side has a gap over the airlock's door
    plate(.38, .8, -.2, -1.9)
    plate(-.8, -.38, 1.35, .25)
    plate(-.8, -.38, -.95, -1.9)
    plate(-.74, -.42, .12, -.82, 'paint_2_dark', 'paint_2')                              # the patch: a mismatched plate bolted on
    for x, y in ((-.72, .02), (-.44, .02), (-.72, -.72), (-.44, -.72)):
        decal_rect(b, (x, y, 1.012), (.045, .045), (0, 0, 1), 'metal_light')
    decal_rect(b, (-.58, -.4, 1.014), (.05, .8), (0, 0, 1), 'metal_dark')
    decal_rect(b, (.6, .9, 1.012), (.05, .75), (0, 0, 1), 'paint_2')
    decal_rect(b, (.6, -1.05, 1.012), (.05, 1.5), (0, 0, 1), 'paint_2')
    b.sym(lambda: b.decal([(.3, 2.93, .915), (.7, 2.62, .92), (.7, 2.7, .92), (.3, 3.01, .915)], 'paint_2', (0, 0, 1)))   # chevrons round the gun
    decal_rect(b, (0, -2.95, 1.126), (.8, .07), (0, 0, 1), 'paint_2')
    hull_door(b, S, lambda y: sec(y, 0, span(S.body[0], y)[1])[3], lambda y: sec(y, 0, span(S.body[0], y)[1])[4], sum(NANO_AIRLOCK) / 2)      # the airlock's outer door, at the hull's edge
    for i, j in ((3, 4), (5, 6)):                                                         # skylights over the grid and the engine room
        if i == 5: bridge(b, H, i, j, 1.2, -.9, 3, .3, .6)                              # the cockpit: a small ship has no portholes
        else:                                                                             # right: the airlock's door stands between the panes
            bridge(b, H, i, j, 1.2, .3, 2, .3, .6); bridge(b, H, i, j, -.25, -.9, 1, .3, .6)

    # engine house: a raised block over the engine slot, a radiator deck in colour 1, a frame round the empty socket
    with b.flat(): b.prism([(-.5, -2.0), (.5, -2.0), (.6, -2.15), (.6, -2.95), (.45, -3.1), (-.45, -3.1), (-.6, -2.95), (-.6, -2.15)], .93, 1.12, 'paint_1_dark', top='paint_1', inset=.03)
    for k in range(3):
        decal_rect(b, (0, -2.35 - k * .25, 1.126), (.7, .1), (0, 0, 1), 'metal_black')
    for x, z in S.engine_slots():
        decal_rect(b, (x, S.end - .001, z), (.9, S.u(5.6)), (0, -1, 0), 'paint_1_dark')
        engine_mount(b, x, z, S.end - .002, .36)

    # struts and pods
    def side():
        for bar in S.bars:
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            b.lathe((bar['x0'], yc, .42), (bar['x1'] + .1, yc, .42), [(0, r), (1, r)], 6, 'metal_mid')
            decal_rect(b, ((bar['x0'] + bar['x1']) / 2 + .1, yc, .42 + r * .87 + .004), (.06, r), (0, 0, 1), 'lamp_y')
        for poly in S.pods:
            ys = sorted({y for _, y in poly}, reverse=True)
            ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
            with b.flat():
                P = Loft(b, poly, ys, lambda y, x0, x1: [((x0 + x1) / 2 - (x1 - x0) / 4, -.12), ((x0 + x1) / 2 + (x1 - x0) / 4, -.12), (x1, .1), (x1, .6),
                         (x1 - .2, NANO_POD_TOP), (x0 + .2, NANO_POD_TOP), (x0, .6), (x0, .1)], POD_MATS)
            cx = sum(x for x, _ in poly) / len(poly)
            decal_rect(b, (cx, (ys[0] + ys[-1]) / 2, NANO_POD_TOP + .006), (.05, abs(ys[0] - ys[-1]) - .6), (0, 0, 1), 'paint_2')
            for yy in (ys[0] - .17, ys[-1] + .17):                                          # colour 2 end caps on the pods
                decal_rect(b, (cx, yy, NANO_POD_TOP + .006), (.42, .1), (0, 0, 1), 'paint_2')
    b.sym(side)
    for sx, m in ((1, 'lamp_g'), (-1, 'lamp_r')):                                         # navigation lights on the outer pod corners
        decal_rect(b, (sx * 1.85, 1.2, NANO_POD_TOP + .006), (.1, .1), (0, 0, 1), m)

    gx, gy = NANO_GUN
    z = H.roof(gy)
    barbette(b, gx, gy, z, NANO_MOUNT)
    return H, [(gx, gy, z + NANO_MOUNT)]

def nano_detail(b, S):
    """The player's ship only. Light on purpose (user, 2026-12-11): a small ship carries a quarter of the Micro's roof machinery per area:
    a cable run on each strut, one antenna and one dish."""
    for sx in (-1, 1):
        for bar in S.bars:                                                                  # one cable run on each strut
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            b.box(sx * (bar['x0'] + bar['x1']) / 2, yc, .42 + r * .8, bar['x1'] - bar['x0'], S.u(.6), S.u(.6), 'metal')
    b.box(.5, 1.0, .95, S.u(.3), S.u(.3), S.u(6), 'metal'); b.box(.5, 1.0, .95 + S.u(6), S.u(.6), S.u(.6), S.u(.4), 'lamp_r')   # antenna
    b.lathe((.3, -1.75, .95), (.3, -1.75, .95 + S.u(2.0)), [(0, S.u(.5)), (.5, S.u(.5)), (.55, S.u(2.4)), (1, S.u(2.7))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')

ROOM_H = 2.8           # metres: the rooms' walls inside a deck (above a door frame's 2.6 m)

# The crew's own furniture (spec nano.md -> Crew and rooms), drawn straight into the floor mesh (no new library parts): metres, local,
# a piece faces -y (its front, where you sit or stand), its back at +y, like the rows against a wall.
def sofa(D, x, y, rot, L=2.6):
    with D._at(x, y, rot):
        D.box(0, .05, L - .06, .8, .22, D.DK)
        D.box(0, -.02, L - .44, .72, .22, 'mod_cargo', z=.22, chamfer=.06)
        D.box(0, .3, L - .44, .22, .55, 'mod_cargo', z=.44, chamfer=.06)
        for e in (-1, 1): D.box(e * (L / 2 - .1), 0, .2, .8, .4, D.M, z=.22)
        D.face(0, -.41, .06, L - .2, .03, D.GLOW)

def bed(D, x, y, rot):
    with D._at(x, y, rot):
        D.box(0, 0, .95, 2.05, .3, D.DK)
        D.box(0, 0, .9, 2.0, .16, D.L, z=.3)
        D.box(0, -.25, .88, 1.4, .1, D.Y, z=.46); D.box(0, .75, .6, .35, .1, D.L, z=.46)
        D.box(0, 1.0, .95, .08, .9, D.M)

def treadmill(D, x, y, rot):
    with D._at(x, y, rot):
        D.box(0, 0, .8, 2.0, .18, D.DK); D.face(0, 0, .182, .55, 1.7, 'metal_black', (0, 0, 1))
        for e in (-1, 1): D.box(e * .36, .85, .06, .06, 1.2, D.M)
        D.box(0, .85, .8, .25, .08, D.M, z=1.2); D.face(0, .72, 1.3, .4, .14, 'screen')

def weights(D, x, y, rot):
    with D._at(x, y, rot):
        D.box(0, 0, .4, 1.2, .45, D.M, top=D.L)
        for e in (-1, 1): D.box(e * .45, .55, .06, .06, 1.2, D.DK)
        D.box(0, .55, 1.6, .05, .05, 'metal', z=1.1)
        for e in (-1, 1): D.box(e * .62, .55, .06, .35, .35, D.DK, z=.93)

def washroom(D, x, y, rot, w, d):
    """The bathroom: a closed box (shower and toilet inside), its door on the front (-y)."""
    with D._at(x, y, rot):
        D.box(0, 0, w, d, 2.6, D.L, top=D.M)
        D.face(-w / 4, -d / 2 - .01, 1.05, .9, 2.1, D.DK); D.face(-w / 4, -d / 2 - .025, 2.2, .7, .05, D.GLOW)
        D.face(w / 4, 0, 2.602, w * .35, d * .3, D.DK, (0, 0, 1))

def nano_floor(b, S, f):
    """The one deck, planned like a real place (spec nano.md -> Crew and rooms): crew of 5. Corridors run beside the grid; the rooms
    fill the strips between the grid and the hull and the two pods, behind 2.6 m walls with doorways: bridge, server room, mess and
    galley, gym, airlock lobby, workshop, life support; the right pod holds the cabins and the bathroom, the left pod the store and
    the fuel. The lab sits in front of the grid (scaled to fit), the engine room behind it, the nose is a closed sensor bay.
    The grid and the engine tile never move. Library parts only where one exists; the crew's own pieces are drawn into the floor."""
    K = deck_core(b, S, f)
    z, u, P, cut, low_wall, wall, hx, hy = K.z, K.u, K.P, K.cut, K.low_wall, K.wall, K.hx, K.hy
    L, lab_y, t, D = K.L, K.lab_y, K.t, K.D
    Dr = Props(b, S, z, direct=True)                                                      # pieces drawn into the floor
    RW, CW = .72, .695                                                                    # the rooms' wall (x of its middle), the corridor's outer edge
    PW, PC = 1.55, 1.525                                                                  # in a pod: the rooms' wall, the corridor's outer edge
    FRONT, MID, REAR = (.87, 1.58), (-.76, .57), (-1.62, -1.06)                           # the strip's three stretches between the strut passages
    P.walk(-.93, L.walk[0], .93, L.walk[1])                                               # cross walkway in front of the grid
    P.walk(-.93, -hy - .31, .93, -hy - .1)                                                # and behind it
    struts = K.struts

    def side(e):
        """One side: e = +1 right, -1 left (mirror by hand, the two sides hold different rooms)."""
        X = lambda x: e * x
        W = lambda y: e * wall(y)
        P.walk(X(hx + .13), -hy - .1, X(CW), hy + .12)                                    # the corridor beside the grid
        for sy in struts:                                                                 # passages through the struts into the pod
            P.walk(X(CW), sy - .13, W(sy), sy + .13)
            P.walk(W(sy) + X(.14), sy - .13, X(1.4), sy + .13)
            for d in (-1, 1):
                low_wall(W(sy) + X(.14), sy + d * .2, X(1.4), sy + d * .2, .3)
                P.wall_x(sy + d * .15, X(RW + u(.15)), W(sy), h=ROOM_H)                       # the passage's walls between the rooms
            P.door(W(sy) - X(u(.3)), sy, 90, w=2.0)
        # the rooms' wall beside the corridor, with a doorway into each room; and the cross walls at the strip's ends
        doors = {1: [(FRONT, [1.0]), ((-.76, -.15), [-.45]), (REAR, [-1.47])], -1: [(FRONT, [1.0]), (MID, [.05]), (REAR, [-1.47])]}[e]
        for (y0, y1), gs in doors:
            P.wall_y(X(RW), y0, y1, h=ROOM_H, gaps=[(g, 2.0) for g in gs])
            for g in gs: P.door(X(RW), g, 90, w=2.0)
        P.wall_x(FRONT[1], X(RW - u(.15)), W(FRONT[1]), h=ROOM_H)
        P.wall_x(REAR[0], X(RW - u(.15)), W(REAR[0]), h=ROOM_H)
        # the pod: a corridor on its inner side, rooms behind a wall on its outer side
        for poly in S.pods:
            ys = [y for _, y in poly]
            P.walk(X(1.395), min(ys) + .2, X(PC), max(ys) - .2)
            x0, x1 = 1.3875, 1.8625
            if e > 0:                                                                     # right pod: captain, crew, bathroom
                P.wall_y(X(PW), .9, 1.33, h=ROOM_H, gaps=[(1.12, 2.0)]); P.door(X(PW), 1.12, 90, w=2.0)
                P.wall_y(X(PW), MID[0], MID[1], h=ROOM_H, gaps=[(-.1, 2.0)]); P.door(X(PW), -.1, 90, w=2.0)
                for yy in (.9, MID[1], MID[0]): P.wall_x(yy, X(PW + u(.15)), X(x1), h=ROOM_H)
                bed(Dr, X(1.79), 1.07, 0)                                               # the captain's cabin
                Dr.desk(X(1.66), 1.27, 0, 1.0, .55, False)
                P.stool(X(1.66), 1.2)
                for yy in (.38, .07): Dr.bunk(X(1.79), yy, 0)                                 # the crew cabin: two double bunks, four beds
                P.bank(X(x1), -.7, X(x1), -.15, .6, 2.0, 'lockers', side=-e)
                washroom(Dr, X(1.715), -1.31, -90 * e, 3.4, 2.0)                             # the bathroom, its door to the pod corridor
                P.lamps(X(1.4), .9, X(1.86), 1.33, 'warm', 4)
                P.lamps(X(1.4), -.76, X(1.86), .57, 'warm', 5)
                P.lamps(X(1.4), -1.6, X(1.86), -1.06, 'warm', 5)
            else:                                                                         # left pod: the store, fuel and power at the rear
                P.crate(X(1.77), 1.12, 0, 'furn_yellow', 'mod_cargo'); P.crate(X(1.6), 1.12, 0, 'furn_light', None)
                for k, yy in enumerate((.4, .23, .06, -.11, -.28, -.45, -.62)):
                    c, top = (('furn_yellow', 'furn_mid'), ('mod_cargo', None), ('furn_light', 'mod_cargo'), ('furn_mid', None), ('mod_cargo', 'mod_cargo'), ('furn_yellow', None), ('furn_light', 'furn_mid'))[k]
                    P.crate(X(1.77), yy, 0, c, top)
                    if k % 2 == 0: P.crate(X(1.6), yy, 0, top or 'furn_mid', None)
                P.wall_y(X(PW), REAR[0], -1.06, h=ROOM_H, gaps=[(-1.3, 2.0)]); P.door(X(PW), -1.3, 90, w=2.0)
                P.wall_x(-1.06, X(PW + u(.15)), X(x1), h=ROOM_H)
                for yy in (-1.2, -1.42): P.pump(X(1.78), yy, -90 * e)
                P.bank(X(1.57), -1.72, X(1.78), -1.72, .6, 2.0, 'cells', side=1)
                P.lamps(X(1.4), -.76, X(1.86), 1.33, 'cool', 6)
                P.lamps(X(1.4), -1.6, X(1.86), -1.06, 'cool', 5)
        if e < 0:
            # bridge: three seats facing the left wall under the cockpit glass, a console each; the captain's seat in the middle is yellow
            for k, yy in enumerate((1.46, 1.3, 1.14)):
                P.console(X(.9875 - u(.45)), yy, 90)
                P.seat(X(.9875 - u(1.45)), yy, 90, m='furn_yellow' if k == 1 else None)
            # mess and galley: a sofa for three and a table with a stool at each end (five seats), the galley counter on the wall
            sofa(Dr, X(.9875 - u(.45)), .37, 90, 2.6)
            with Dr._at(X(.81), .37, 0):
                Dr.box(0, 0, .5, 1.1, .7, Dr.DK); Dr.box(0, 0, .7, 1.4, .06, Dr.L, z=.7, chamfer=.15)
            for yy in (.37 + u(1.0), .37 - u(1.0)): P.stool(X(.81), yy)
            P.bank(W(-.1), -.1, W(-.7), -.7, .7, 1.0, 'galley', side=-e)
            # gym
            treadmill(Dr, X(.92), -1.24, 0)
            weights(Dr, X(.83), -1.5, 90)
            P.lamps(X(.74), FRONT[0], X(.98), FRONT[1], 'cool', 4)
            P.lamps(X(.74), MID[0], X(.98), MID[1], 'warm', 4)
            P.lamps(X(.74), REAR[0], X(.98), REAR[1], 'cool', 5)
        else:
            # server room, then the airlock lobby with suits and lockers, the workshop, life support
            P.bank(W(1.52), 1.52, W(.93), .93, .6, 2.0, 'servers', side=-1)
            P.bank(W(.55), .55, W(.4), .4, .7, 2.2, 'suits', side=-1)
            P.bank(W(.38), .38, W(.24), .24, .6, 2.0, 'lockers', side=-1)
            P.airlock_room(X(RW), W(.02), *NANO_AIRLOCK, h=ROOM_H)                        # sealed, at the hull's edge
            P.bank(W(-.54), -.54, W(-.74), -.74, .7, 1.8, 'tools', side=-1); P.bank(W(-.2), -.2, W(-.36), -.36, .7, 1.8, 'tools', side=-1)
            P.desk(X(.822), -.64, -90, 1.2, 1.0)                                          # beside the door, not in it
            for yy in (-1.2, -1.43): P.pump(X(.89), yy, 90)
            P.lamps(X(.74), FRONT[0], X(.98), FRONT[1], 'cool', 4)
            P.lamps(X(.74), -.76, X(.98), -.15, 'cool', 4)
            P.lamps(X(.74), REAR[0], X(.98), REAR[1], 'cool', 5)
        # engine room: power machines and a coolant tank either side of the engine tile, screens on the stern wall
        P.machine(X(.78), -2.25, 2.4, 3.2, 2.4, glow='mod_power_glow')
        P.tank(X(.78), -2.75, r=.9, h=3.0, m='mod_engine', glow='engine_glow')
        P.bank(X(.12), S.end + .15, X(.62), S.end + .15, .6, 1.3, 'screens', side=1)
    side(1); side(-1)
    P.lamps(-.6, -1.55, .6, 1.55, 'cool', 9)                                              # the corridors and the grid
    P.lamps(-.9, -2.8, .9, -1.6, 'teal', 8)
    P.pipes(-.62, -1.95, -.62, -2.6, n=2, h0=2.2)

    # the lab in front of the grid, scaled to fit (S.lab_place); the nose in front of it is the closed sensor and comms bay
    K.lab_walls()
    b.box(0, 3.05, z, .9, .3, u(2.6), 'furn_light', top='furn_mid')
    decal_rect(b, (0, 3.05, z + u(2.6) + .002), (u(1.6), u(1.6)), (0, 0, 1), 'hazard')
    decal_rect(b, (0, 3.05, z + u(2.6) + .004), (u(1.2), u(1.2)), (0, 0, 1), 'metal_black')

def nano_people(b, S, f):
    """People for the check render: the five crew at work and at rest, at human size (1.8 m)."""
    z = f * S.F
    for x, y in ((-.79, 1.22), (-.8, 1.0), (-.72, .5), (.8, -.3), (1.46, .2)):
        person(b, S, x, y, z)

# ================================================================= MICRO
# The tug: a broad armoured body holding the 2 x 3 grid, a pod either side welded to its flank (fuel left, power right), a grabber arm
# on a strut in front of each pod, one gun on a plate in the middle of the roof, one engine. The lab sits in the nose, scaled to fit.
# Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 2 m shoulder.
MICRO_BODY = [(3.374, (.14, .30, .72)), (2.9375, (.04, .22, .84)), (2.0, (-.30, .04, .92)), (1.5, (-.40, 0, .95)),
              (-2.375, (-.38, 0, .95)), (-3.1865, (-.20, .06, .95))]
MICRO_POD_TOP, MICRO_GUN, MICRO_MOUNT, MICRO_DECK = .88, (0, .3), .25, 1.0
MICRO_AIRLOCK = (1.0, 1.45)                                  # the airlock's chamber along y (right side), its outer door in the hull's shoulder
MICRO_ARM = (.40, .62)                                      # the grabber arm's top z at its tip and at its root
MICRO_BODY_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1_dark', 'paint_base', 'paint_1_dark', 'paint_base_dark', 'paint_base_dark']

def micro_hull(b, S):
    def sec(y, x0, w):
        zb, za, zr = lerp_table(MICRO_BODY, y)
        wb, wu = .42 * w, max(.22, w - .27)
        zs = zr - .24
        right = [(wb, zb), (w, za), (w - .04, zs), (wu, zr)]
        return [(-wb, zb)] + right + [(-x, z) for x, z in right[::-1][:-1]]
    with b.flat():
        H = Loft(b, S.body[0], [y for y, _ in MICRO_BODY], sec, MICRO_BODY_MATS)

    # roof: armour plates in colour 1 each side of a gun deck, a sensor dish in front of it
    def plate(x0, x1, y0, y1, m1='paint_1_dark', m2='paint_1'):
        poly = [(x0 + .06, y0), (x1 - .06, y0), (x1, y0 - .06), (x1, y1 + .06), (x1 - .06, y1), (x0 + .06, y1), (x0, y1 + .06), (x0, y0 - .06)]
        with b.flat():
            Loft(b, poly, [y0 - .001, y0 - .06, y1 + .06, y1 + .001], lambda y, a, c: [(a, .93), (c, .93), (c - .08, 1.01), (a + .04, 1.01)], ['metal_dark', m1, m2, m1])
    plate(.72, 1.55, 1.95, .55)                                                          # right: a gap over the airlock's door
    plate(.72, 1.55, -.4, -1.85)
    plate(-1.55, -.72, 1.95, .3)
    plate(-1.55, -.72, -.5, -1.85)
    plate(-1.4, -.85, .26, -.46, 'paint_2_dark', 'paint_2')                              # the patch: a mismatched plate between them
    for x, y in ((-1.34, .2), (-.9, .2), (-1.34, -.4), (-.9, -.4)):
        decal_rect(b, (x, y, 1.012), (.045, .045), (0, 0, 1), 'metal_light')
    with b.flat():
        b.prism([(-.6, -.3), (.6, -.3), (.7, -.2), (.7, .8), (.6, .9), (-.6, .9), (-.7, .8), (-.7, -.2)], .93, MICRO_DECK, 'metal_dark', top='metal_mid', inset=.03)
    b.sym(lambda: b.decal([(.2, 1.12, .96), (.55, .95, .96), (.62, 1.05, .96), (.2, 1.28, .96)], 'paint_2', (0, 0, 1)))        # chevrons ahead of the deck
    b.sym(lambda: b.decal([(.2, -.5, .96), (.55, -.64, .96), (.62, -.54, .96), (.2, -.36, .96)], 'paint_2', (0, 0, 1)))
    b.lathe((0, 1.55, .95), (0, 1.55, 1.1), [(0, .28), (.4, .26), (1, .1)], 6, ['metal_mid', 'metal_light'], cap1='lamp_b')       # sensor dish
    for y, w, h in ((2.2, 1.3, .07), (2.45, 1.0, .06)):                                  # stripes across the nose
        decal_rect(b, (0, y, H.roof(y) + .005), (w, h), (0, 0, 1), 'paint_2')
    hull_door(b, S, lambda y: sec(y, 0, span(S.body[0], y)[1])[3], lambda y: sec(y, 0, span(S.body[0], y)[1])[4], sum(MICRO_AIRLOCK) / 2)      # the airlock's outer door, at the hull's edge
    for i, j in ((3, 4), (5, 6)):                                                         # skylights over the grid and the engine room
        if i == 5: bridge(b, H, i, j, 1.75, -1.0, 5, .3, .6)                            # the cockpit: a small ship has no portholes
        else: bridge(b, H, i, j, .9, -1.0, 3, .3, .6)   # right: the airlock's door in front of the panes

    # engine house: a raised block over the engine slot, a radiator deck in colour 1, a frame round the empty socket
    with b.flat():
        b.prism([(-.9, -1.95), (.9, -1.95), (1.05, -2.1), (1.05, -2.9), (.9, -3.05), (-.9, -3.05), (-1.05, -2.9), (-1.05, -2.1)], .93, 1.12, 'paint_1_dark', top='paint_1', inset=.03)
    for k in range(3):
        decal_rect(b, (0, -2.3 - k * .27, 1.126), (1.5, .1), (0, 0, 1), 'metal_black')
    for x, z in S.engine_slots():
        decal_rect(b, (x, S.end - .001, z), (.9, S.u(5.6)), (0, -1, 0), 'paint_1_dark')
        engine_mount(b, x, z, S.end - .002, .36)

    # pods welded to the flanks, the strut and the grabber arm in front of each pod
    def side():
        for bar in S.bars:
            xc = (bar['x0'] + bar['x1']) / 2; r = (bar['x1'] - bar['x0']) / 2
            b.lathe((xc, bar['y0'], .4), (xc, bar['y1'] - .18, .4), [(0, r), (1, r)], 6, 'metal_mid')
            decal_rect(b, (xc, (bar['y0'] + bar['y1']) / 2 - .1, .4 + r * .87 + .004), (.06, bar['y1'] - bar['y0'] - .4), (0, 0, 1), 'lamp_y')
        for poly in S.pods:
            ys = sorted({y for _, y in poly}, reverse=True)
            ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
            with b.flat():
                P = Loft(b, poly, ys, lambda y, x0, x1: [((x0 + x1) / 2 - (x1 - x0) / 4, -.12), ((x0 + x1) / 2 + (x1 - x0) / 4, -.12), (x1, .1), (x1, .6),
                         (x1 - .2, MICRO_POD_TOP), (x0 + .2, MICRO_POD_TOP), (x0, .6), (x0, .1)], POD_MATS)
            cx = sum(x for x, _ in poly) / len(poly)
            decal_rect(b, (cx + .05, (ys[0] + ys[-1]) / 2, MICRO_POD_TOP + .006), (.05, abs(ys[0] - ys[-1]) - .6), (0, 0, 1), 'paint_2')
            for yy in (ys[0] - .17, ys[-1] + .17):                                          # colour 2 end caps on the pods
                decal_rect(b, (cx + .05, yy, MICRO_POD_TOP + .006), (.5, .1), (0, 0, 1), 'paint_2')
        for f in S.fins:                                                                  # the grabber arm: the plan's outline, a plate that rises to its root
            ys = sorted({y for _, y in f}, reverse=True)                                  # stations at the plan's corners, like the pods
            ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
            zt = lambda y: MICRO_ARM[0] + (MICRO_ARM[1] - MICRO_ARM[0]) * (ys[0] - y) / (ys[0] - ys[-1])      # the plate rises from the tip to the root
            with b.flat():
                A = Loft(b, f, ys, lambda y, x0, x1: [(x0, .26), (x1, .26), (x1 - .05, zt(y)), (x0 + .05, zt(y))],
                         ['metal_dark', 'paint_2_dark', 'paint_2', 'paint_2_dark'])
            for k in (.2, .55, .85):                                                       # dark grooves across the arm, a lamp at its tip
                yy = ys[0] + (ys[-1] - ys[0]) * k
                r = A.ring(yy)
                decal_rect(b, ((r[2][0] + r[3][0]) / 2, yy, r[2][1] + .005), (r[2][0] - r[3][0] - .02, .05), (0, 0, 1), 'metal_black')
            yy = ys[0] - .08
            r = A.ring(yy)
            decal_rect(b, ((r[2][0] + r[3][0]) / 2, yy, r[2][1] + .005), (.12, .08), (0, 0, 1), 'lamp_y')
    b.sym(side)
    for sx, m in ((1, 'lamp_g'), (-1, 'lamp_r')):                                         # navigation lights on the outer pod corners
        decal_rect(b, (sx * 2.7, .3, MICRO_POD_TOP + .006), (.1, .1), (0, 0, 1), m)

    gx, gy = MICRO_GUN
    barbette(b, gx, gy, MICRO_DECK, MICRO_MOUNT)
    return H, [(gx, gy, MICRO_DECK + MICRO_MOUNT)]

def micro_detail(b, S):
    """The player's ship only. Light on purpose (user, 2026-12-11): a small ship carries about 6 detail triangles per cell of plan:
    one block of machinery on the engine house, a cable run on each strut, one antenna and one dish."""
    avoid = [(MICRO_GUN[0], MICRO_GUN[1], .8), (0, 1.55, .35)]
    greeble(b, S, -.95, -3.0, .95, -2.15, 1.12, S.u(1.4), seed=61, avoid=avoid, density=.35, paint=0)       # engine house roof
    for sx in (-1, 1):
        for bar in S.bars:                                                                  # one cable run on each strut
            xc = (bar['x0'] + bar['x1']) / 2
            b.box(sx * xc, (bar['y0'] + bar['y1'] - .18) / 2, .4 + (bar['x1'] - bar['x0']) / 2 * .8, S.u(.6), bar['y1'] - bar['y0'] - .18, S.u(.6), 'metal')
    b.box(-.5, -1.25, .95, S.u(.3), S.u(.3), S.u(6), 'metal'); b.box(-.5, -1.25, .95 + S.u(6), S.u(.6), S.u(.6), S.u(.4), 'lamp_r')   # antenna
    b.lathe((.4, -2.6, 1.12), (.4, -2.6, 1.12 + S.u(2.0)), [(0, S.u(.5)), (.5, S.u(.5)), (.55, S.u(2.4)), (1, S.u(2.7))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')

def micro_floor(b, S, f):
    """The one deck, planned like a real place (spec micro.md -> Crew and rooms): crew of 6. A corridor runs down each side of the grid; the strips
    between it and the hull hold bridge, mess and gym (left), airlock lobby, workshop and life support (right), behind 2.6 m walls with doorways.
    The right pod is the crew's home (captain's cabin, crew cabin, bathroom), the left pod the tug's store and fuel. The lab fills the nose, the
    engine room the stern. The grid and the engine tile never move."""
    wx = span(kit.offset_poly(S.body[0], S.wall), 0)[1]                                    # inner wall of the body beside the grid
    PD = -.55                                                                              # the way into the pods
    K = deck_core(b, S, f, pods=[[(wx, y) if x < wx else (x, y) for x, y in poly] for poly in S.pods], doors=[PD], door_w=2.0)   # a pod shares the body's flank wall
    z, u, P, cut, wall, hx, hy = K.z, K.u, K.P, K.cut, K.wall, K.hx, K.hy
    L, lab_y, t, D = K.L, K.lab_y, K.t, K.D
    Dr = Props(b, S, z, direct=True)                                                       # pieces drawn into the floor
    RW, CW = 1.32, 1.285                                                                   # the rooms' wall (x of its middle), the corridor's outer edge
    PW, PC = 1.99, 1.95                                                                    # in a pod: the rooms' wall, the corridor's outer edge
    FRONT, MID, REAR = (.72, 1.6), (-.36, .66), (-1.56, -.74)                              # the strip's three stretches; the pod's passage between the last two
    px1 = max(x for x, _ in S.pods[0]) - S.wall                                            # the pod's outer wall, inside
    P.walk(-1.52, L.walk[0], 1.52, L.walk[1])                                              # cross walkway in front of the grid
    P.walk(-1.52, -hy - .31, 1.52, -hy - .1)                                               # and behind it

    def side(e):
        """One side: e = +1 right, -1 left (the two sides hold different rooms)."""
        X = lambda x: e * x
        W = lambda y: e * wall(y)
        P.walk(X(hx + .13), -hy - .1, X(CW), hy + .12)                                     # the corridor beside the grid
        rooms = {1: [(FRONT, .86), (MID, .2), (REAR, -1.0)], -1: [(FRONT, .86), (MID, .16), (REAR, -1.0)]}[e]
        for (y0, y1), g in rooms:
            P.wall_y(X(RW), y0, y1, h=ROOM_H, gaps=[(g, 2.0)]); P.door(X(RW), g, 90, w=2.0)
            for yy in (y0, y1): P.wall_x(yy, X(RW - u(.15)), W(yy), h=ROOM_H)
        # the passage into the pod, and the pod: a corridor along the body's flank, rooms behind a wall on its outer side
        P.walk(X(CW), PD - .13, X(PC), PD + .13)
        P.door(X(wx - u(.3)), PD, 90 * e, w=2.0)
        P.walk(X(wx + .05), -1.72, X(PC), .5)
        if e < 0:
            # bridge: three seats facing the left wall under the cockpit glass; the captain's in the middle is yellow, the third works the grabber arms
            for k, yy in enumerate((1.45, 1.22, .99)):
                P.console(X(wall(yy) - u(.45)), yy, 90)
                P.seat(X(wall(yy) - u(1.45)), yy, 90, m='furn_yellow' if k == 1 else None)
            # mess and galley: a sofa, a table with stools (six seats), the galley counter on the wall
            sofa(Dr, X(wx - u(.45)), .44, 90, 2.6)
            with Dr._at(X(wx - u(1.6)), .44, 0):
                Dr.box(0, 0, .5, 1.1, .7, Dr.DK); Dr.box(0, 0, .8, 1.8, .06, Dr.L, z=.7, chamfer=.15)
            P.stool(X(wx - u(1.6)), .44 + u(1.2)); P.stool(X(wx - u(1.6)), .44 - u(1.2)); P.stool(X(wx - u(.5)), .44 - u(1.75))
            P.bank(W(.1), .1, W(-.33), -.33, .7, 1.0, 'galley', side=1)
            P.plant(X(RW + u(.6)), -.29)
            # gym
            treadmill(Dr, X(wx - u(.6)), -.93, 0)
            weights(Dr, X(wx - u(1.3)), -1.33, 90)
            P.bank(W(-1.44), -1.44, W(-1.53), -1.53, .5, 2.0, 'lockers', side=1)
        else:
            # airlock at the hull's edge with the suits in its lobby; the workshop; life support
            P.airlock_room(wall(1.22) - u(2.0), wall(1.22), *MICRO_AIRLOCK, h=ROOM_H)
            P.bank(W(.98), .98, W(.76), .76, .7, 2.2, 'suits', side=-1)
            P.bank(W(.62), .62, W(.36), .36, .7, 1.8, 'tools', side=-1); P.bank(W(.02), .02, W(-.32), -.32, .7, 1.8, 'tools', side=-1)
            P.desk(X(wx - u(.45)), .19, 90, 1.8, .8)
            P.stool(X(wx - u(1.25)), .19)
            P.crate(X(RW + u(.95)), -.25, 0, 'furn_yellow', None)
            for yy in (-.86, -1.42): P.pump(X(wx - u(.75)), yy, 90)
            P.bank(W(-1.0), -1.0, W(-1.28), -1.28, .6, 2.2, 'pipes', side=-1)
        P.lamps(X(RW), FRONT[0], X(wx), FRONT[1], 'cool', 6)
        P.lamps(X(RW), MID[0], X(wx), MID[1], 'warm' if e < 0 else 'cool', 6)
        P.lamps(X(RW), REAR[0], X(wx), REAR[1], 'cool', 6)
    side(1); side(-1)

    # the right pod: the crew's home. Captain's cabin in front, the crew cabin with three double bunks, the bathroom at the rear
    CAP, CREW, BATH = (.12, .6), (-1.2, .12), (-1.84, -1.2)
    for (y0, y1), g in ((CAP, .3), (CREW, -.25)):
        P.wall_y(PW, y0, y1, h=ROOM_H, gaps=[(g, 2.0)]); P.door(PW, g, 90, w=2.0)
    for yy in (CAP[0], BATH[1]): P.wall_x(yy, PW - u(.15), px1, h=ROOM_H)
    bed(Dr, px1 - u(.62), .3, 0)
    Dr.desk(PW + u(1.4), .55, 0, 1.6, .7); P.stool(PW + u(1.4), .55 - u(.85))
    sofa(Dr, PW + u(2.3), .12 + u(.75), 180, 1.9)                                            # for a visitor
    P.bank(PW + u(2.5), .6, PW + u(4.0), .6, .5, 2.0, 'lockers', side=-1); P.plant(PW + u(.8), .19)
    for yy in (-.06, -.4, -.74): Dr.bunk(px1 - u(.6), yy, 0)
    P.table(PW + u(2.1), -.62, 0)
    P.bank(PW + u(.4), .1, px1 - u(1.6), .1, .55, 2.0, 'lockers', side=-1)
    washroom(Dr, (PW + px1) / 2 - .03, (BATH[0] + BATH[1]) / 2 + .02, -90, 3.4, 4.2)
    P.lamps(PW, CAP[0], px1, CAP[1], 'warm', 6)
    P.lamps(PW, CREW[0], px1, CREW[1], 'warm', 6)
    P.lamps(PW, BATH[0], px1, BATH[1], 'warm', 6)

    # the left pod: the tug's store in front (what the arms bring in), fuel and power behind a wall at the rear
    P.wall_x(-.95, -PW + u(.15), -px1, h=ROOM_H)
    P.wall_y(-PW, -1.84, -.95, h=ROOM_H, gaps=[(-1.4, 2.0)]); P.door(-PW, -1.4, 90, w=2.0)
    cols = (('furn_yellow', 'furn_mid'), ('mod_cargo', None), ('furn_light', 'mod_cargo'), ('furn_mid', None), ('mod_cargo', 'mod_cargo'), ('furn_yellow', None))
    for r, x in enumerate((px1 - u(.8), px1 - u(2.2), px1 - u(3.6))):
        for k in range((7, 8, 6)[r]):
            if (r, k) in ((2, 2), (2, 3), (1, 5)): continue                                # a gap to reach the back row
            c, top = cols[(k + r * 2) % 6]
            P.crate(-x, -.82 + k * .19, 0, c, top if r < 2 else None)
    for yy in (-1.16, -1.56): P.tank(-px1 + u(2.0), yy, r=1.2, h=3.2, glow='engine_glow')
    P.bank(-PW - u(.4), -1.0, -px1 + u(3), -1.0, .7, 2.4, 'cells', side=-1)
    P.lamps(-PW, -.95, -px1, .6, 'cool', 7)
    P.lamps(-PW, -1.84, -px1, -.95, 'cool', 6)

    # engine room: a power machine and a coolant tank either side of the engine tile, screens on the stern wall
    P.machine(1.2, -2.35, 4.0, 5.6, 2.6, glow='mod_power_glow')
    P.tank(-1.2, -2.35, r=1.4, h=3.0, m='mod_engine', glow='engine_glow')
    P.bank(-.5, S.end + .15, .5, S.end + .15, .6, 1.3, 'screens', side=1)
    P.pipes(-1.54, -1.75, -1.54, -2.35, n=2, h0=2.2)                                       # where the flank is still straight: the stern narrows behind it
    P.lamps(-1.0, -1.55, 1.0, 1.6, 'cool', 8)
    P.lamps(-1.0, -3.0, 1.0, -1.6, 'teal', 8)

    # the lab in the nose, scaled to fit (S.lab_place); the ship's servers stand in the corners either side of it
    K.lab_walls()
    lx = K.W / 2 + t + .01
    for e in (-1, 1): P.bank(e * lx, lab_y - D / 2 + .05, e * lx, lab_y + .12, .6, 2.0, 'servers', side=e)

def micro_people(b, S, f):
    """People for the check render: the six crew at work and at rest, at human size (1.8 m)."""
    z = f * S.F
    for x, y in ((-1.45, 1.1), (-1.42, .2), (1.45, .33), (2.2, -.4), (-2.1, -.4), (-.62, -2.6)):
        person(b, S, x, y, z)

# ================================================================= MILI
# The all-rounder: a broad low armoured body holding the 3 x 3 grid, a gun pod either side on two struts (fuel left, power right; one laser
# slot on the roof of each pod), one engine. The lab sits in the nose, scaled to fit (S.lab_place).
# Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 3 m shoulder.
MILI_BODY = [(3.5615, (.14, .30, .70)), (3.0, (.05, .22, .86)), (2.3, (-.28, .06, .97)), (1.75, (-.40, 0, 1.0)),
             (-2.25, (-.38, 0, 1.0)), (-3.1865, (-.20, .06, 1.0))]
MILI_POD_TOP, MILI_MOUNT = .86, .30                        # pod roof; the barbette lifts the barrels well clear of the body roof
MILI_GUNS = [(sx * 3.25, 1.25) for sx in (-1, 1)]          # the two laser slots: the roof of each pod, in front of the struts
MILI_AIRLOCK = (.02, .45)                                   # the airlock's chamber along y (right side), its outer door in the hull's shoulder
MILI_BODY_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1_dark', 'paint_base', 'paint_1_dark', 'paint_base_dark', 'paint_base_dark']

def mili_hull(b, S):
    def sec(y, x0, w):
        zb, za, zr = lerp_table(MILI_BODY, y)
        wb, wu = .42 * w, max(.3, w - .4)
        zs = zr - .26
        right = [(wb, zb), (w, za), (w - .05, zs), (wu, zr)]
        return [(-wb, zb)] + right + [(-x, z) for x, z in right[::-1][:-1]]
    with b.flat():
        H = Loft(b, S.body[0], [y for y, _ in MILI_BODY], sec, MILI_BODY_MATS)

    # roof: a ridge down the middle with a sensor dish, long armour plates in colour 1 on the shoulders, stripes across the nose
    ridge = mirror([(.3, 1.951), (.3, -1.801)])
    with b.flat():
        Loft(b, ridge, [1.95, -1.8], lambda y, x0, x1: [(x0, .98), (x1, .98), (x1 * .62, 1.12), (x0 * .62, 1.12)],
             ['metal_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark'])
    b.lathe((0, 2.35, H.roof(2.35) - .02), (0, 2.35, 1.1), [(0, .3), (.4, .28), (1, .1)], 6, ['metal_mid', 'metal_light'], cap1='lamp_b')
    def plate(x0, x1, y0, y1, m1='paint_1_dark', m2='paint_1'):
        poly = [(x0 + .08, y0), (x1 - .08, y0), (x1, y0 - .08), (x1, y1 + .08), (x1 - .08, y1), (x0 + .08, y1), (x0, y1 + .08), (x0, y0 - .08)]
        with b.flat():
            Loft(b, poly, [y0 - .001, y0 - .08, y1 + .08, y1 + .001], lambda y, a, c: [(a, .98), (c, .98), (c - .09, 1.06), (a + .05, 1.06)], ['metal_dark', m1, m2, m1])
    for sx in (-1, 1):
        for y0, y1 in ((1.6, .62), (.48, -.55), (-.7, -1.75)):
            lo, hi = sorted((sx * 1.25, sx * 1.85))
            plate(lo, hi, y0, y1, *(('paint_2_dark', 'paint_2') if (sx < 0 and y0 == .48) else ('paint_1_dark', 'paint_1')))
    for x in (-1.0, 1.0):
        decal_rect(b, (x, .275, 1.003), (.05, 2.95), (0, 0, 1), 'paint_2')                  # stripes down the roof beside the machinery field
    for x, y in ((-1.8, .05), (-1.3, .05), (-1.8, .95), (-1.3, .95)):
        decal_rect(b, (x, y, 1.062), (.045, .045), (0, 0, 1), 'metal_light')
    for y, w, h in ((2.55, 1.9, .08), (2.8, 1.3, .07)):                                  # stripes across the nose
        decal_rect(b, (0, y, H.roof(y) + .012), (w, h), (0, 0, 1), 'paint_2')
    hull_door(b, S, lambda y: sec(y, 0, span(S.body[0], y)[1])[3], lambda y: sec(y, 0, span(S.body[0], y)[1])[4], sum(MILI_AIRLOCK) / 2)      # the airlock's outer door, at the hull's edge
    for i, j in ((3, 4), (5, 6)):                                                         # skylights over the grid and the engine room
        if i == 5: bridge(b, H, i, j, 1.4, -1.4, 6, .3, .6)                            # the cockpit: a small ship has no portholes
        else: bridge(b, H, i, j, 1.4, .467, 2, .3, .6); bridge(b, H, i, j, 0, -1.4, 3, .3, .6)   # right: the airlock's door between the panes

    # engine house: a raised block over the engine slot, a radiator deck in colour 1, a frame round the empty socket
    with b.flat():
        b.prism([(-.95, -1.95), (.95, -1.95), (1.1, -2.1), (1.1, -2.95), (.95, -3.1), (-.95, -3.1), (-1.1, -2.95), (-1.1, -2.1)], .98, 1.2, 'paint_1_dark', top='paint_1', inset=.03)
    for k in range(4):
        decal_rect(b, (0, -2.3 - k * .22, 1.206), (1.5, .1), (0, 0, 1), 'metal_black')
    for x, z in S.engine_slots():
        decal_rect(b, (x, S.end - .001, z), (1.0, S.u(5.6)), (0, -1, 0), 'paint_1_dark')
        engine_mount(b, x, z, S.end - .002, .36)

    # struts and pods
    def side():
        for bar in S.bars:
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            b.lathe((bar['x0'], yc, .45), (bar['x1'], yc, .45), [(0, r), (1, r)], 6, 'metal_mid')
            decal_rect(b, ((bar['x0'] + bar['x1']) / 2 + .15, yc, .45 + r * .87 + .004), (.06, r), (0, 0, 1), 'lamp_y')
        for poly in S.pods:
            ys = sorted({y for _, y in poly}, reverse=True)
            ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
            with b.flat():
                P = Loft(b, poly, ys, lambda y, x0, x1: [((x0 + x1) / 2 - (x1 - x0) / 4, -.12), ((x0 + x1) / 2 + (x1 - x0) / 4, -.12), (x1, .1), (x1, .62),
                         (x1 - .24, MILI_POD_TOP), (x0 + .24, MILI_POD_TOP), (x0, .62), (x0, .1)], POD_MATS)
            cx = sum(x for x, _ in poly) / len(poly)
            decal_rect(b, (cx + .35, (ys[0] + ys[-1]) / 2 - .45, MILI_POD_TOP + .006), (.1, 2.7), (0, 0, 1), 'paint_2')
            decal_rect(b, (cx - .35, (ys[0] + ys[-1]) / 2 - .45, MILI_POD_TOP + .006), (.1, 2.7), (0, 0, 1), 'paint_2')
            for yy in (ys[0] - .17, ys[-1] + .17):                                          # colour 2 end caps on the pods
                decal_rect(b, (cx, yy, MILI_POD_TOP + .006), (.6, .1), (0, 0, 1), 'paint_2')
            for y in (1.8, -1.8):                                                           # wide colour 2 bands where the pod is full width
                decal_rect(b, (cx, y, MILI_POD_TOP + .006), (1.1, .26), (0, 0, 1), 'paint_2')
            for y in (-.5, -1.25):                                                           # service hatches behind the gun, in front of the struts
                decal_rect(b, (cx, y, MILI_POD_TOP + .006), (.5, .3), (0, 0, 1), 'metal_dark')
    b.sym(side)
    for sx, m in ((1, 'lamp_g'), (-1, 'lamp_r')):                                         # navigation lights on the outer pod corners
        decal_rect(b, (sx * 3.72, -1.4, MILI_POD_TOP + .006), (.1, .1), (0, 0, 1), m)

    slots = []
    for gx, gy in MILI_GUNS:
        barbette(b, gx, gy, MILI_POD_TOP, MILI_MOUNT)
        slots.append((gx, gy, MILI_POD_TOP + MILI_MOUNT))
    return H, slots

def mili_detail(b, S):
    """The player's ship only. Light on purpose (user, 2026-12-11): a small ship carries a quarter of the Micro's roof machinery per area:
    one block of machinery on the engine house, a cable run on each strut, one antenna and one dish."""
    avoid = [(*g, .5) for g in MILI_GUNS] + [(0, 2.35, .4)]
    greeble(b, S, -.95, -3.0, .95, -2.15, 1.2, S.u(1.4), seed=81, avoid=avoid, density=.6, paint=0)    # engine house roof
    for sx in (-1, 1):
        for bar in S.bars:                                                                  # one cable run on each strut
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            b.box(sx * (bar['x0'] + bar['x1']) / 2, yc, .45 + r * .8, bar['x1'] - bar['x0'], S.u(.6), S.u(.6), 'metal')
    b.box(-.8, -1.2, 1.0, S.u(.3), S.u(.3), S.u(6), 'metal'); b.box(-.8, -1.2, 1.0 + S.u(6), S.u(.6), S.u(.6), S.u(.4), 'lamp_r')   # antenna
    b.lathe((-1.45, -2.5, 1.0), (-1.45, -2.5, 1.0 + S.u(2.0)), [(0, S.u(.5)), (.5, S.u(.5)), (.55, S.u(2.4)), (1, S.u(2.7))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')

def mili_floor(b, S, f):
    """The one deck, planned like a real place (spec mili.md -> Crew and rooms): crew of 8. Beside the grid a corridor each side and rooms behind
    2.6 m walls: bridge, mess, gym (left), suit room, airlock, gunnery, life support (right). Two passages through the struts lead into each pod: home
    on the right (captain, two cabins, lounge, bathroom), store, workshop and fuel on the left. The lab fills the nose, the engine room the stern.
    The grid and the engine tile never move."""
    K = deck_core(b, S, f)
    z, u, P, low_wall, wall, hx, hy = K.z, K.u, K.P, K.low_wall, K.wall, K.hx, K.hy
    L, lab_y, t, D = K.L, K.lab_y, K.t, K.D
    Dr = Props(b, S, z, direct=True)                                                       # pieces drawn into the floor
    s1, s0 = max(K.struts), min(K.struts)
    pod = S.pods[0]
    px0, px1 = min(x for x, _ in pod), max(x for x, _ in pod)
    x0, x1 = px0 + S.wall, px1 - S.wall                                                    # a pod, inside
    RW, CW = 1.80, 1.765                                                                   # the rooms' wall (x of its middle), the corridor's outer edge
    PW, PC = 2.90, 2.86                                                                    # in a pod: the same two
    FRONT, MID, REAR = (s1 + .2, 1.6), (s0 + .2, s1 - .2), (-1.56, s0 - .2)                # the strip's three stretches, the passages between them
    P.walk(-CW, L.walk[0], CW, L.walk[1])                                                  # cross walkway in front of the grid
    P.walk(-CW, -hy - .31, CW, -hy - .1)                                                   # and behind it

    def side(e):
        """One side: e = +1 right, -1 left (the two sides hold different rooms)."""
        X = lambda x: e * x
        W = lambda y: e * wall(y)
        P.walk(X(hx + .13), -hy - .1, X(CW), hy + .12)                                     # the corridor beside the grid
        def room(y0, y1, g):
            P.wall_y(X(RW), y0, y1, h=ROOM_H, gaps=[(g, 2.0)]); P.door(X(RW), g, 90, w=2.0)
            for yy in (y0, y1): P.wall_x(yy, X(RW - u(.15)), W(yy), h=ROOM_H)
        for sy in (s1, s0):                                                                # through the struts into the pod
            b.box(X((wall(sy) + x0) / 2), sy, z - .04, x0 - wall(sy), .42, .04, 'deck_plate')
            P.walk(X(CW), sy - .13, X(PC), sy + .13)
            P.door(X(wall(sy) - u(.3)), sy, 90 * e, w=2.0)
            for d in (-1, 1): low_wall(X(wall(sy) + .14), sy + d * .2, X(px0 + .02), sy + d * .2, .3)
        P.walk(X(x0 + .02), -2.1, X(PC), 2.1)                                              # the pod's corridor, on its inner side
        xw = wall(0)
        if e < 0:
            room(*FRONT, 1.28)
            for k, yy in enumerate((1.42, 1.13)):                                          # bridge: captain (yellow) and pilot, facing the left wall under the cockpit glass
                P.console(X(xw - u(.42)), yy, 90); P.seat(X(xw - u(1.3)), yy, 90, m='furn_yellow' if k == 0 else None)
            room(*MID, -.05)
            sofa(Dr, X(xw - u(.42)), .3, 90, 2.6)                                          # mess for eight in two sittings: sofa, table, stools; the galley beside it
            with Dr._at(X(xw - u(1.35)), .3, 0):
                Dr.box(0, 0, .4, 1.1, .7, Dr.DK); Dr.box(0, 0, .7, 1.9, .06, Dr.L, z=.7, chamfer=.15)
            for yy in (.3 + u(1.25), .3 - u(1.25)): P.stool(X(xw - u(1.35)), yy)
            P.bank(W(-.14), -.14, W(-.63), -.63, .7, 1.0, 'galley', side=1)
            room(*REAR, -1.26)
            treadmill(Dr, X(xw - u(.55)), -1.29, 0)                                        # gym
        else:
            room(*FRONT, 1.28)
            P.bank(W(1.55), 1.55, W(1.0), 1.0, .7, 2.2, 'suits', side=-1)
            P.airlock_room(wall(.24) - u(2.2), wall(.24), *MILI_AIRLOCK, h=ROOM_H)         # sealed, at the hull's edge, its door straight on the corridor
            room(MID[0], -.03, -.34)                                                       # gunnery: a gunner for each pod's gun
            for yy in (-.19, -.49): P.console(X(xw - u(.42)), yy, -90); P.seat(X(xw - u(1.3)), yy, -90)
            room(*REAR, -1.26)
            for yy in (-1.19, -1.43): P.pump(X(xw - u(.75)), yy, 90)                       # life support
        P.lamps(X(RW), FRONT[0], X(xw), FRONT[1], 'cool', 5)
        P.lamps(X(RW), MID[0], X(xw), MID[1] if e < 0 else -.03, 'warm' if e < 0 else 'cool', 6)
        P.lamps(X(RW), REAR[0], X(xw), REAR[1], 'cool', 6)
    side(1); side(-1)

    def pod_rooms(e, rooms, cross):
        """The walls of a pod's rooms: [(y0, y1, door y)], cross walls at the given y."""
        for y0, y1, g in rooms:
            P.wall_y(e * PW, y0, y1, h=ROOM_H, gaps=[(g, 2.0)]); P.door(e * PW, g, 90, w=2.0)
        for yy in cross: P.wall_x(yy, e * (PW - u(.15)), e * x1, h=ROOM_H)

    # the right pod: home. From the front: the captain's cabin, two crew cabins, the lounge, the bathroom
    CAP, CA, CB, LO, BA = (1.46, 2.2), (.5, 1.46), (-.46, .5), (-1.46, -.46), (-2.2, -1.5)
    pod_rooms(1, [(*CAP, 1.66), (*CA, 1.15), (*CB, .2), (*LO, -.7)], (CAP[0], CA[0], CB[0], LO[0]))
    bed(Dr, x1 - u(.6), 1.46 + u(1.4), 0)
    Dr.desk(PW + u(2.2), 2.24 - u(.4), 0, 1.6, .7); P.stool(PW + u(2.2), 2.24 - u(1.25))
    P.plant(PW + u(3.6), 2.14)
    for y0, y1 in (CA, CB):
        for yy in (y1 - .2, y1 - .53): Dr.bunk(x1 - u(.6), yy, 0)
        P.bank(PW + u(.4), y1 - .02, x1 - u(1.6), y1 - .02, .55, 2.0, 'lockers', side=-1)
        P.table(PW + u(2.6), y0 + .3, 90)
    sofa(Dr, x1 - u(.5), -.86, -90, 2.8); sofa(Dr, PW + u(3.2), -1.46 + u(.6), 180, 2.8)
    P.table(PW + u(3.2), -.98, 90)
    P.bank(PW + u(1.2), -.48, x1 - u(1.2), -.48, .5, 1.4, 'screens', side=-1); P.plant(x1 - u(.5), -1.36)
    washroom(Dr, (PW + x1) / 2 - .06, (BA[0] + BA[1]) / 2, -90, 3.8, 4.0)
    for y0, y1 in (CAP, CA, CB, LO, BA): P.lamps(PW, y0, x1, y1, 'warm', 7)

    # the left pod: work. The store in front, the workshop with the repair drone, fuel and power at the rear
    pod_rooms(-1, [(-.96, .14, -.6), (-2.2, -.96, -1.3)], (.14, -.96))
    cols = (('furn_yellow', 'furn_mid'), ('mod_cargo', None), ('furn_light', 'mod_cargo'), ('furn_mid', None), ('mod_cargo', 'mod_cargo'), ('furn_yellow', None))
    for r, back in enumerate((.8, 2.2, 3.6)):
        for k in range((9, 9, 6)[r]):
            if (r, k) in ((1, 4), (2, 3), (2, 4)): continue                                # a gap to reach the back row
            c, top = cols[(k + r * 2) % 6]
            P.crate(-x1 + u(back), .28 + k * .19, 0, c, top if r < 2 else None)
    P.bank(-x1, .06, -x1, -.9, .8, 1.8, 'tools', side=1)
    P.desk(-PW - u(3.0), .14 - u(.6), 0, 2.4, .9); P.stool(-PW - u(3.0), .14 - u(1.5))
    P.drone(-PW - u(2.7), -.62)
    for yy in (-1.22, -1.66): P.tank(-x1 + u(1.5), yy, r=1.3, h=3.2, glow='engine_glow')
    P.bank(-PW - u(.4), -.98, -x1 + u(3.2), -.98, .8, 2.6, 'cells', side=-1)
    P.pump(-PW - u(1.8), -1.95, 0)
    P.lamps(-PW, .14, -x1, 2.2, 'cool', 8)
    P.lamps(-PW, -.96, -x1, .14, 'cool', 8)
    P.lamps(-PW, -2.2, -x1, -.96, 'cool', 8)

    # engine room: a power machine and two coolant tanks, screens on the stern wall
    P.machine(-1.5, -2.35, 4.0, 5.6, 2.6, glow='mod_power_glow')
    P.tank(1.4, -2.85, r=1.0, h=3.0, m='mod_engine', glow='engine_glow')
    for yy in (-2.1, -2.4): P.pump(1.55, yy, 90)                                           # coolant pumps
    P.tank(-1.45, -2.9, r=.9, h=3.0, m='mod_engine', glow='engine_glow')
    P.bank(-.5, S.end + .15, .5, S.end + .15, .6, 1.3, 'screens', side=1)
    P.lamps(-1.5, -1.5, 1.5, 1.6, 'cool', 9)
    P.lamps(-1.8, -3.0, 1.8, -1.8, 'teal', 8)

    # the lab in the nose, scaled to fit (S.lab_place); the ship's servers stand either side of it
    K.lab_walls()
    lx = K.W / 2 + t + .01
    for e in (-1, 1): P.bank(e * lx, lab_y - D / 2 + .05, e * lx, lab_y + .05, .6, 2.0, 'servers', side=e)

def mili_people(b, S, f):
    """People for the check render: the eight crew at work and at rest, at human size (1.8 m)."""
    z = f * S.F
    for x, y in ((-1.9, 1.28), (-1.9, -.03), (1.9, -.34), (3.2, .85), (3.2, -.75), (-3.1, -.3), (-3.0, 1.2), (-.9, -2.5)):
        person(b, S, x, y, z)

DESIGNS = {'maxf': (maxf_hull, maxf_detail, maxf_floor, maxf_people), 'nano': (nano_hull, nano_detail, nano_floor, nano_people),
           'micro': (micro_hull, micro_detail, micro_floor, micro_people),
           'mili': (mili_hull, mili_detail, mili_floor, mili_people)}

def build(name, people=False):
    """'maxf' -> [hull, detail, guns, thrusters]: guns and thrusters are copies of one library part on every slot (the game places
    them on the laser_ and engine_ anchors); the detail only on the player's ship.
    'maxf_floor_0' -> [deck] (+ people with people=True). Furniture, machines and the lab are copies of library parts."""
    sid = name.split('_floor_')[0]
    S = Ship(sid)
    hull, detail, floor, crowd = DESIGNS[sid]
    if '_floor_' in name:
        f = int(name.split('_floor_')[1])
        b = B(); floor(b, S, f)
        out = [b.build(name)]
        if people:
            p = B(); crowd(p, S, f); out.append(p.build(name + '_people'))
        check_lab(S, out[0])
        print('FLOOR_TRIS', f, 'drawn', tri_count(out[0]), 'unique', tri_count(out[0], drawn=False), 'parts', len(out[0].children))
        return out
    b, d, g, t = B(), B(), B(), B()
    H, slots = hull(b, S)
    detail(d, S)
    for x, y, z in slots:
        gun(g, x, y, z)
    for x, z in S.engine_slots():
        thruster(t, x, S.end - .01, z)
    ship, det, guns, thr = b.build(sid), d.build(sid + '_detail'), g.build(sid + '_guns'), t.build(sid + '_thrusters')
    bpy.context.view_layer.update()
    check_plan(S, ship); check_fit(S, ship); check_swing(S, slots, [ship, det]); check_paint(ship)
    n = lambda k: sum(1 for o in bpy.data.objects if o.name.startswith(k + '_') and o.parent == ship)
    T = lambda o: tri_count(o)
    print('TRIS hull', T(ship), 'guns', T(guns), 'thrusters', T(thr), 'total', T(ship) + T(guns) + T(thr),
          '| detail drawn', T(det), 'unique', tri_count(det, drawn=False), '| laser slots', n('laser'), 'engine slots', n('engine'))
    return [ship, det, guns, thr]

import fleet2                                   # the seven bigger classes (art/fleet2.py), built the same way
DESIGNS.update(fleet2.DESIGNS)
import maxf_fable, max_fable                    # second designs of the Max Fighter and the Max (art/maxf_fable.py, art/max_fable.py): the model viewer only
VARIANTS = set(maxf_fable.DESIGNS) | set(max_fable.DESIGNS)   # models of a class that already has one: never a source of the Hush's chunks
DESIGNS.update(maxf_fable.DESIGNS); DESIGNS.update(max_fable.DESIGNS)
