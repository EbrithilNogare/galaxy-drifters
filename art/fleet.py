# The ship classes in the new style, built by the recipe (docs/design/06-art-style.md -> Ship model recipe, code in shipkit.py).
# Each class: hull (every ship), detail (the player's ship only), floor (one per floor, inside), people (check renders only).
# Heights are in units (grid cells), but think in metres: S.u(m). Preview: blender -b --factory-startup -P preview.py -- maxf <out>
import math
import bpy
import kit
from kit import B, part_def, tri_count
from shipkit import (Ship, Loft, mirror, flip, span, lerp_table, hexagon, barbette, engine_mount, gun, thruster, blade, GUN,
                     decal_rect, slope_dashes, greeble, Props, lab_room, person, tris, check_fit, check_paint, check_plan, check_swing, check_lab)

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
    """One deck seen from inside: walls the full floor height (5 m, the tallest a module may be) with light caps, grated walkways,
    rooms packed with equipment like the pixel art. Lights (light_<kind> anchors, art.lights) only where people work: the lab,
    the middle of the body and the engines; the four pods are dark machinery. Furniture and machines are library parts."""
    z = f * S.F
    u = S.u
    P = Props(b, S, z)
    cut = S.F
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
        b.place(part_def('lab', lambda bb: lab_room(bb, S)), (0, lab_y, z))              # the shared lab model, placed like the game does
        for x in (-W / 4, W / 4):
            b.anchor('light_lab', (x, lab_y, z + u(3.5)))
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
NANO_AIRLOCK = (.7, .12)                                   # the roof hatch and the airlock under it
NANO_BODY_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1_dark', 'paint_base', 'paint_1_dark', 'paint_base_dark', 'paint_base_dark']

def nano_hull(b, S):
    def sec(y, x0, w):
        zb, za, zr = lerp_table(NANO_BODY, y)
        wb, wu = .42 * w, max(.22, w - .27)
        zs = zr - .24
        right = [(wb, zb), (w, za), (w - .04, zs), (wu, zr)]
        return [(-wb, zb)] + right + [(-x, z) for x, z in right[::-1][:-1]]
    H = Loft(b, S.body[0], [y for y, _ in NANO_BODY], sec, NANO_BODY_MATS)

    # roof: a ridge down the middle with a sensor head, armour plates in colour 1 (one is a patch in colour 2), an airlock hatch
    ridge = mirror([(.2, 1.401), (.2, -1.801)])
    Loft(b, ridge, [1.4, -1.8], lambda y, x0, x1: [(x0, .95 - .02), (x1, .95 - .02), (x1 * .6, 1.08), (x0 * .6, 1.08)],
         ['metal_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark'])
    b.lathe((0, 1.2, 1.06), (0, 1.2, 1.2), [(0, .2), (.4, .18), (1, .08)], 6, ['metal_mid', 'metal_light'], cap1='lamp_b')
    def plate(x0, x1, y0, y1, m1='paint_1_dark', m2='paint_1'):
        poly = [(x0 + .06, y0), (x1 - .06, y0), (x1, y0 - .06), (x1, y1 + .06), (x1 - .06, y1), (x0 + .06, y1), (x0, y1 + .06), (x0, y0 - .06)]
        Loft(b, poly, [y0 - .001, y0 - .06, y1 + .06, y1 + .001], lambda y, a, c: [(a, .93), (c, .93), (c - .08, 1.01), (a + .04, 1.01)], ['metal_dark', m1, m2, m1])
    plate(.38, .8, 1.35, .45)                                                            # the right plate has a gap for the roof hatch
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
    hx, hy = NANO_AIRLOCK                                                                # crew airlock hatch on the roof, seen from above
    decal_rect(b, (hx, hy, .955), (S.u(2.2), S.u(2.2)), (0, 0, 1), 'hazard')
    decal_rect(b, (hx, hy, .958), (S.u(1.6), S.u(1.6)), (0, 0, 1), 'metal_black')
    decal_rect(b, (hx, hy - .22, .96), (.06, .06), (0, 0, 1), 'lamp_y')
    for i, j in ((3, 4), (5, 6)):                                                         # skylights over the grid and the engine room
        slope_dashes(b, H, i, j, 1.2, -.9, 3, .3, .6, 'window' if i == 3 else 'window_cool')
        slope_dashes(b, H, i, j, -1.5, -2.2, 2, .3, .6, 'window')

    # engine house: a raised block over the engine slot, a radiator deck in colour 1, a frame round the empty socket
    b.prism([(-.5, -2.0), (.5, -2.0), (.6, -2.15), (.6, -2.95), (.45, -3.1), (-.45, -3.1), (-.6, -2.95), (-.6, -2.15)], .93, 1.12, 'paint_1_dark', top='paint_1', inset=.03)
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
            P = Loft(b, poly, ys, lambda y, x0, x1: [((x0 + x1) / 2 - (x1 - x0) / 4, -.12), ((x0 + x1) / 2 + (x1 - x0) / 4, -.12), (x1, .1), (x1, .6),
                     (x1 - .2, NANO_POD_TOP), (x0 + .2, NANO_POD_TOP), (x0, .6), (x0, .1)], POD_MATS)
            slope_dashes(b, P, 3, 4, ys[1] - .1, ys[-2] + .1, 5, .25, .55, 'window')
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
    """The player's ship only: machinery on everything seen from above."""
    avoid = [(NANO_GUN[0], NANO_GUN[1], .4), (*NANO_AIRLOCK, .3)]
    k = 0
    def g(x0, y0, x1, y1, z, h, **a):
        nonlocal k; k += 1
        greeble(b, S, x0, y0, x1, y1, z, h, seed=40 + k, avoid=avoid, **a)
    g(-.36, -1.8, -.2, 1.3, .95, S.u(1.2), density=.8)                                    # between the ridge and the plates
    g(.2, -1.8, .36, 1.3, .95, S.u(1.2), density=.8)
    g(-.8, 1.5, .8, 2.05, .93, S.u(1.0), density=.7)                                       # in front of the plates
    g(-.5, -3.0, .5, -2.1, 1.12, S.u(1.4), density=.9, paint=0)                            # engine house roof
    for sx in (-1, 1):
        lo, hi = sorted((sx * 1.5, sx * 1.85))
        g(lo, -1.65, hi, 1.3, NANO_POD_TOP, S.u(1.2), density=.8)                          # pod roofs
        for bar in S.bars:                                                                  # cable runs on the struts
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            for dy in (-.1, .1):
                b.box(sx * (bar['x0'] + bar['x1']) / 2, yc + dy, .42 + r * .8, bar['x1'] - bar['x0'], S.u(.6), S.u(.6), 'metal')
    b.box(.5, 1.0, .95, S.u(.3), S.u(.3), S.u(6), 'metal'); b.box(.5, 1.0, .95 + S.u(6), S.u(.6), S.u(.6), S.u(.4), 'lamp_r')   # antenna
    b.lathe((.3, -1.75, .95), (.3, -1.75, .95 + S.u(2.0)), [(0, S.u(.5)), (.5, S.u(.5)), (.55, S.u(2.4)), (1, S.u(2.7))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')

def nano_floor(b, S, f):
    """The one deck: walls the full floor height with light caps, grated walkways, rooms packed with equipment. The lab sits in front of
    the grid (scaled to fit), two seats at its door; the side walls carry lockers, suits and screens, an airlock under the roof hatch;
    the engine room is behind the grid; the two pods are dark machinery (power and fuel). Furniture and the lab are library parts."""
    z = f * S.F
    u = S.u
    P = Props(b, S, z)
    cut = S.F
    def shell(poly, deck='deck_plate'):
        inner = kit.offset_poly(poly, S.wall)
        b.prism(inner, z - .04, z, deck)
        b.ring(poly, inner, z - .04, z + cut, 'furn_dark', top='furn_light')
        return inner
    def low_wall(x0, y0, x1, y1, t=.4):
        b.box((x0 + x1) / 2, (y0 + y1) / 2, z, max(abs(x1 - x0), u(t)), max(abs(y1 - y0), u(t)), cut, 'furn_dark', top='furn_light')
    body = shell(S.body[0])
    for poly in S.pods:
        shell(poly); shell(flip(poly))
    wall = lambda y: span(body, y)[1]
    hx, hy = S.gw / 2, S.gh / 2
    L = S.lab_place()
    sc, lab_y, t = L.scale, L.y, L.t
    W, D = S.lab[0] * sc, S.lab[1] * sc

    # the grid in its well, lit edges; the engine slot tile behind it
    b.box(0, 0, z, 2 * hx + .24, 2 * hy + .24, .015, 'furn_dark', top='tile_edge')
    for i in range(S.gw):
        for j in range(S.gh):
            decal_rect(b, (-hx + i + .5, -hy + j + .5, z + .018), (.94, .94), (0, 0, 1), 'tile')
    for e in (-1, 1):
        decal_rect(b, (e * (hx + .09), 0, z + .018), (u(.2), 2 * hy + .1), (0, 0, 1), 'lamp_b')
        decal_rect(b, (0, e * (hy + .09), z + .018), (2 * hx + .1, u(.2)), (0, 0, 1), 'lamp_b')
    ey0, ey1 = S.p['engineRow']['y0'], S.p['engineRow']['y1']
    b.box(0, (ey0 + ey1) / 2, z, S.per + .24, 1.24, .015, 'furn_dark', top='tile_edge')
    for x in S.engine_x:
        decal_rect(b, (x, (ey0 + ey1) / 2, z + .018), (.94, .94), (0, 0, 1), 'tile_engine')
        b.prism([(x - .25, ey0 + .55), (x, ey0 + .3), (x + .25, ey0 + .55), (x + .25, ey0 + .7), (x, ey0 + .45), (x - .25, ey0 + .7)], z + .02, z + .03, 'lamp_b')
    P.walk(-.93, L.walk[0], .93, L.walk[1])                                               # cross walkway in front of the grid
    P.walk(-.93, -hy - .31, .93, -hy - .1)                                                # and behind it

    struts = [((q['y0'] + q['y1']) / 2) for q in S.bars]
    def pod(poly):
        xs = [x for x, _ in poly]; ys = [y for _, y in poly]
        x0, x1 = min(xs) + S.wall, max(xs) - S.wall
        ya, yb = min(ys) + .45, max(ys) - .45
        xc = (x0 + x1) / 2
        P.walk(xc - .08, ya - .25, xc + .08, yb + .25)
        for sy in struts:
            P.walk(x0, sy - .13, xc - .08, sy + .13)
        gaps = sorted(struts)
        P.bank(x1, ya, x1, yb, 1.0, 3.2, 'cells', side=-1)                                # power cells along the outer wall
        for ya_, yb_ in ((ya, gaps[0] - .22), (gaps[0] + .22, gaps[1] - .22), (gaps[1] + .22, yb)):
            P.bank(x0, ya_, x0, yb_, .8, 3.0, 'pipes', side=1)                            # pipe walls on the inner wall
        P.bank(xc - .3, yb + .22, xc + .3, yb + .22, .6, 2.6, 'servers', side=-1)
        P.bank(xc - .3, ya - .22, xc + .3, ya - .22, .6, 2.6, 'pipes', side=1)

    def side():
        P.walk(hx + .13, -hy - .1, hx + .45, hy + .12)                                    # walkway beside the grid
        for y in (1.3, .65, 0, -.65, -1.3, -2.0):                                          # wall ribs
            b.box(wall(y) - u(.2), y, z, u(.4), u(.4), cut + .01, 'metal_dark')
        for poly in S.pods:
            pod(poly)
        for sy in struts:                                                                  # corridors through the struts into the pods
            P.walk(hx + .45, sy - .13, wall(sy), sy + .13)
            P.walk(wall(sy) + .14, sy - .13, 1.4, sy + .13)
            for e in (-1, 1):
                low_wall(wall(sy) + .14, sy + e * .2, 1.4, sy + e * .2, .3)
            P.door(wall(sy) - u(.3), sy, 90, w=2.0)
        P.bank(wall(1.4), 1.4, wall(.95), .95, .7, 2.2, 'suits', side=-1)                  # along the side wall: suits, lockers, screens, cells
        P.bank(wall(.55), .55, wall(-.3), -.3, .6, 2.0, 'lockers', side=-1)
        P.bank(wall(-1.1), -1.1, wall(-1.45), -1.45, .6, 1.2, 'screens', side=-1)
        P.bank(wall(-.45), -.45, wall(-.95), -.95, .6, 1.9, 'cells', side=-1)
        # engine room: power machines and a coolant tank either side of the engine tile, conduits, screens on the stern wall
        P.machine(.78, -2.25, 2.4, 3.2, 2.4, glow='mod_power_glow')
        P.tank(.78, -2.75, r=.9, h=3.0, m='mod_engine', glow='engine_glow')
        P.bank(.12, S.end + .15, .62, S.end + .15, .6, 1.3, 'screens', side=1)
    b.sym(side)
    P.airlock(*NANO_AIRLOCK, 1.8, 2.2)                                                    # right under the roof hatch: ladder, red light
    P.stool(-.74, .1)
    P.plant(-.8, -.1)
    P.lamps(-.9, -1.5, .9, 1.9, 'cool', 8)
    P.lamps(-.9, -2.8, .9, -1.6, 'teal', 8)
    P.pipes(-.62, -1.95, -.62, -2.6, n=2, h0=2.2)

    # the lab in front of the grid, scaled to fit (S.lab_place); a door in its back wall; two seats facing screens beside it
    for x0, x1 in ((-W / 2 - t, -u(1.2)), (u(1.2), W / 2 + t)):
        low_wall(x0, lab_y - D / 2 - t / 2, x1, lab_y - D / 2 - t / 2)
    for e in (-1, 1):
        low_wall(e * (W / 2 + t / 2), lab_y - D / 2, e * (W / 2 + t / 2), lab_y + D / 2)
    low_wall(-W / 2 - t, lab_y + D / 2 + t / 2, W / 2 + t, lab_y + D / 2 + t / 2)
    P.door(0, lab_y - D / 2 - t / 2, 0, w=2.4)
    b.anchor('lab', (0, lab_y, z), scale=sc)
    b.place(part_def('lab', lambda bb: lab_room(bb, S)), (0, lab_y, z), 0, (sc, sc, sc))
    for x in (-W / 4, W / 4):
        b.anchor('light_lab', (x, lab_y, z + u(3.5)))
    wy = lab_y - D / 2 - t
    for e in (-1, 1):
        P.bank(e * .5, wy, e * .78, wy, .5, 1.1, 'screens', side=-1)
        P.seat(e * .62, wy - .12, 0, m='furn_yellow' if e < 0 else None)
    P.bank(-.4, 3.08, .4, 3.08, .6, 1.6, 'servers', side=-1)                               # in the nose, in front of the lab

def nano_people(b, S, f):
    """People for the check render: crew at work, at human size (1.8 m)."""
    z = f * S.F
    for x, y in ((-.62, 1.5), (.2, 1.78), (.76, -.6), (-.72, -2.3)):
        person(b, S, x, y, z)

# ================================================================= MICRO
# The tug: a broad armoured body holding the 2 x 3 grid, a pod either side welded to its flank (fuel left, power right), a grabber arm
# on a strut in front of each pod, one gun on a plate in the middle of the roof, one engine. The lab sits in the nose, scaled to fit.
# Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 2 m shoulder.
MICRO_BODY = [(3.374, (.14, .30, .72)), (2.9375, (.04, .22, .84)), (2.0, (-.30, .04, .92)), (1.5, (-.40, 0, .95)),
              (-2.375, (-.38, 0, .95)), (-3.1865, (-.20, .06, .95))]
MICRO_POD_TOP, MICRO_GUN, MICRO_MOUNT, MICRO_DECK = .88, (0, .3), .25, 1.0
MICRO_AIRLOCK = (1.42, .08)                                # the roof hatch and the airlock under it (right side)
MICRO_ARM = (.40, .62)                                      # the grabber arm's top z at its tip and at its root
MICRO_BODY_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1_dark', 'paint_base', 'paint_1_dark', 'paint_base_dark', 'paint_base_dark']

def micro_hull(b, S):
    def sec(y, x0, w):
        zb, za, zr = lerp_table(MICRO_BODY, y)
        wb, wu = .42 * w, max(.22, w - .27)
        zs = zr - .24
        right = [(wb, zb), (w, za), (w - .04, zs), (wu, zr)]
        return [(-wb, zb)] + right + [(-x, z) for x, z in right[::-1][:-1]]
    H = Loft(b, S.body[0], [y for y, _ in MICRO_BODY], sec, MICRO_BODY_MATS)

    # roof: armour plates in colour 1 each side of a gun deck, a sensor dish in front of it, a roof hatch over the airlock
    def plate(x0, x1, y0, y1, m1='paint_1_dark', m2='paint_1'):
        poly = [(x0 + .06, y0), (x1 - .06, y0), (x1, y0 - .06), (x1, y1 + .06), (x1 - .06, y1), (x0 + .06, y1), (x0, y1 + .06), (x0, y0 - .06)]
        Loft(b, poly, [y0 - .001, y0 - .06, y1 + .06, y1 + .001], lambda y, a, c: [(a, .93), (c, .93), (c - .08, 1.01), (a + .04, 1.01)], ['metal_dark', m1, m2, m1])
    plate(.72, 1.55, 1.95, .55)                                                          # right: a gap for the roof hatch
    plate(.72, 1.55, -.4, -1.85)
    plate(-1.55, -.72, 1.95, .3)
    plate(-1.55, -.72, -.5, -1.85)
    plate(-1.4, -.85, .26, -.46, 'paint_2_dark', 'paint_2')                              # the patch: a mismatched plate between them
    for x, y in ((-1.34, .2), (-.9, .2), (-1.34, -.4), (-.9, -.4)):
        decal_rect(b, (x, y, 1.012), (.045, .045), (0, 0, 1), 'metal_light')
    b.prism([(-.6, -.3), (.6, -.3), (.7, -.2), (.7, .8), (.6, .9), (-.6, .9), (-.7, .8), (-.7, -.2)], .93, MICRO_DECK, 'metal_dark', top='metal_mid', inset=.03)
    b.sym(lambda: b.decal([(.2, 1.12, .96), (.55, .95, .96), (.62, 1.05, .96), (.2, 1.28, .96)], 'paint_2', (0, 0, 1)))        # chevrons ahead of the deck
    b.sym(lambda: b.decal([(.2, -.5, .96), (.55, -.64, .96), (.62, -.54, .96), (.2, -.36, .96)], 'paint_2', (0, 0, 1)))
    b.lathe((0, 1.55, .95), (0, 1.55, 1.1), [(0, .28), (.4, .26), (1, .1)], 6, ['metal_mid', 'metal_light'], cap1='lamp_b')       # sensor dish
    for y, w, h in ((2.2, 1.3, .07), (2.45, 1.0, .06)):                                  # stripes across the nose
        decal_rect(b, (0, y, H.roof(y) + .005), (w, h), (0, 0, 1), 'paint_2')
    hx, hy = MICRO_AIRLOCK                                                               # crew airlock hatch on the roof, seen from above
    decal_rect(b, (hx, hy, .955), (S.u(2.2), S.u(2.2)), (0, 0, 1), 'hazard')
    decal_rect(b, (hx, hy, .958), (S.u(1.6), S.u(1.6)), (0, 0, 1), 'metal_black')
    decal_rect(b, (hx, hy - .2, .96), (.06, .06), (0, 0, 1), 'lamp_y')
    for i, j in ((3, 4), (5, 6)):                                                         # skylights over the grid and the engine room
        slope_dashes(b, H, i, j, 1.75, -1.0, 5, .3, .6, 'window' if i == 3 else 'window_cool')
        slope_dashes(b, H, i, j, -1.4, -2.25, 2, .3, .6, 'window')

    # engine house: a raised block over the engine slot, a radiator deck in colour 1, a frame round the empty socket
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
            P = Loft(b, poly, ys, lambda y, x0, x1: [((x0 + x1) / 2 - (x1 - x0) / 4, -.12), ((x0 + x1) / 2 + (x1 - x0) / 4, -.12), (x1, .1), (x1, .6),
                     (x1 - .2, MICRO_POD_TOP), (x0 + .2, MICRO_POD_TOP), (x0, .6), (x0, .1)], POD_MATS)
            slope_dashes(b, P, 3, 4, ys[1] - .1, ys[-2] + .1, 6, .25, .55, 'window')
            cx = sum(x for x, _ in poly) / len(poly)
            decal_rect(b, (cx + .05, (ys[0] + ys[-1]) / 2, MICRO_POD_TOP + .006), (.05, abs(ys[0] - ys[-1]) - .6), (0, 0, 1), 'paint_2')
            for yy in (ys[0] - .17, ys[-1] + .17):                                          # colour 2 end caps on the pods
                decal_rect(b, (cx + .05, yy, MICRO_POD_TOP + .006), (.5, .1), (0, 0, 1), 'paint_2')
        for f in S.fins:                                                                  # the grabber arm: the plan's outline, a plate that rises to its root
            ys = sorted({y for _, y in f}, reverse=True)                                  # stations at the plan's corners, like the pods
            ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
            zt = lambda y: MICRO_ARM[0] + (MICRO_ARM[1] - MICRO_ARM[0]) * (ys[0] - y) / (ys[0] - ys[-1])      # the plate rises from the tip to the root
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
    """The player's ship only: machinery on everything seen from above."""
    avoid = [(MICRO_GUN[0], MICRO_GUN[1], .8), (*MICRO_AIRLOCK, .3), (0, 1.55, .35)]
    k = 0
    def g(x0, y0, x1, y1, z, h, **a):
        nonlocal k; k += 1
        greeble(b, S, x0, y0, x1, y1, z, h, seed=60 + k, avoid=avoid, **a)
    g(-.5, -1.85, .5, -.45, .95, S.u(1.2), density=.8)                                    # behind the gun deck
    g(-.5, 1.0, .5, 2.0, .95, S.u(1.0), density=.7)                                       # in front of it
    g(-.7, 2.1, .7, 2.9, .85, S.u(.8), density=.6)                                        # the nose
    g(-.95, -3.0, .95, -2.15, 1.12, S.u(1.4), density=.9, paint=0)                         # engine house roof
    g(-1.5, -1.9, -.75, -1.5, .95, S.u(1.0), density=.8, paint=0)
    for sx in (-1, 1):
        lo, hi = sorted((sx * 2.0, sx * 2.6))
        g(lo, -1.8, hi, .6, MICRO_POD_TOP, S.u(1.2), density=.8)                           # pod roofs
        for bar in S.bars:                                                                  # cable runs on the struts
            xc = (bar['x0'] + bar['x1']) / 2
            for dx in (-.1, .1):
                b.box(sx * xc + dx, (bar['y0'] + bar['y1'] - .18) / 2, .4 + (bar['x1'] - bar['x0']) / 2 * .8, S.u(.6), bar['y1'] - bar['y0'] - .18, S.u(.6), 'metal')
    b.box(-.5, -1.25, .95, S.u(.3), S.u(.3), S.u(6), 'metal'); b.box(-.5, -1.25, .95 + S.u(6), S.u(.6), S.u(.6), S.u(.4), 'lamp_r')   # antenna
    b.lathe((.4, -2.6, 1.12), (.4, -2.6, 1.12 + S.u(2.0)), [(0, S.u(.5)), (.5, S.u(.5)), (.55, S.u(2.4)), (1, S.u(2.7))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')

def micro_floor(b, S, f):
    """The one deck: walls the full floor height with light caps, grated walkways, rooms packed with equipment. The lab fills the nose
    (scaled to fit, S.lab_place), the grid is in the middle with a walkway all round, suits and an airlock under the roof hatch on the
    right, a galley and screens on the left, the engine room behind; the pods are dark machinery: fuel tanks (left), power cells (right)."""
    z = f * S.F
    u = S.u
    P = Props(b, S, z)
    cut = S.F
    def shell(poly, deck='deck_plate'):
        inner = kit.offset_poly(poly, S.wall)
        b.prism(inner, z - .04, z, deck)
        b.ring(poly, inner, z - .04, z + cut, 'furn_dark', top='furn_light')
        return inner
    def low_wall(x0, y0, x1, y1, t=.4):
        b.box((x0 + x1) / 2, (y0 + y1) / 2, z, max(abs(x1 - x0), u(t)), max(abs(y1 - y0), u(t)), cut, 'furn_dark', top='furn_light')
    body = shell(S.body[0])
    wx = span(body, 0)[1]                                                                  # inner wall of the body beside the grid
    for poly in S.pods:                                                                    # a pod shares the body's flank wall
        pod = [(wx, y) if x < wx else (x, y) for x, y in poly]
        shell(pod); shell(flip(pod))
    wall = lambda y: span(body, y)[1]
    hx, hy = S.gw / 2, S.gh / 2
    L = S.lab_place()
    sc, lab_y, t = L.scale, L.y, L.t
    W, D = S.lab[0] * sc, S.lab[1] * sc

    # the grid in its well, lit edges; the engine slot tile behind it
    b.box(0, 0, z, 2 * hx + .24, 2 * hy + .24, .015, 'furn_dark', top='tile_edge')
    for i in range(S.gw):
        for j in range(S.gh):
            decal_rect(b, (-hx + i + .5, -hy + j + .5, z + .018), (.94, .94), (0, 0, 1), 'tile')
    for e in (-1, 1):
        decal_rect(b, (e * (hx + .09), 0, z + .018), (u(.2), 2 * hy + .1), (0, 0, 1), 'lamp_b')
        decal_rect(b, (0, e * (hy + .09), z + .018), (2 * hx + .1, u(.2)), (0, 0, 1), 'lamp_b')
    ey0, ey1 = S.p['engineRow']['y0'], S.p['engineRow']['y1']
    b.box(0, (ey0 + ey1) / 2, z, S.per + .24, 1.24, .015, 'furn_dark', top='tile_edge')
    for x in S.engine_x:
        decal_rect(b, (x, (ey0 + ey1) / 2, z + .018), (.94, .94), (0, 0, 1), 'tile_engine')
        b.prism([(x - .25, ey0 + .55), (x, ey0 + .3), (x + .25, ey0 + .55), (x + .25, ey0 + .7), (x, ey0 + .45), (x - .25, ey0 + .7)], z + .02, z + .03, 'lamp_b')
    P.walk(-1.52, L.walk[0], 1.52, L.walk[1])                                              # cross walkway in front of the grid
    P.walk(-1.52, -hy - .31, 1.52, -hy - .1)                                               # and behind it
    P.walk(hx + .13, -hy - .1, hx + .45, hy + .12)                                         # walkways down both sides of the grid
    P.walk(-hx - .45, -hy - .1, -hx - .13, hy + .12)

    # right wall: suits, the airlock under the roof hatch, lockers; left wall: screens, a galley, racks
    P.bank(wall(1.45), 1.45, wall(.75), .75, .7, 2.2, 'suits', side=-1)
    P.bank(wall(-.85), -.85, wall(-1.4), -1.4, .6, 2.0, 'lockers', side=-1)                  # below the pod door (y -.74 .. -.36)
    P.airlock(*MICRO_AIRLOCK, 1.8, 2.2)
    for e, (ya, yb, kind, d, h) in enumerate(((1.45, .75, 'screens', .6, 1.2), (.55, -.35, 'galley', .7, 1.0), (-.85, -1.45, 'racks', .7, 1.8))):
        P.bank(-wall(ya), ya, -wall(yb), yb, d, h, kind, side=1)
    P.stool(-1.55, .1); P.plant(-1.6, .65)                                              # off the walkway, in front of the galley
    for y in (1.3, .65, 0, -1.1, -2.0):                                                  # wall ribs, none at the pod doors
        for e in (-1, 1):
            b.box(e * (wall(y) - u(.2)), y, z, u(.4), u(.4), cut + .01, 'metal_dark')

    # the pods: a door in the flank wall, a walkway down the middle, banks of machines along the walls (dark)
    for e, poly in ((1, S.pods[0]), (-1, S.pods[0])):
        ya, yb = -1.55, .3
        x0, x1 = wx + .02, max(x for x, _ in poly) - S.wall
        xc = (x0 + x1) / 2
        door_y = -.55
        P.door(e * (wx - u(.3)), door_y, 90 * e, w=2.0)
        sx = lambda x: e * x
        P.walk(sx(xc) - .08, ya - .2, sx(xc) + .08, yb + .25)
        P.walk(min(sx(x0), sx(xc)), door_y - .13, max(sx(x0), sx(xc)), door_y + .13)
        if e > 0:                                                                          # power: cells along the outer wall, pipes inside
            P.bank(x1, ya, x1, door_y - .25, 1.0, 3.2, 'cells', side=-1)
            P.bank(x1, door_y + .25, x1, yb, 1.0, 3.2, 'cells', side=-1)
            P.bank(x0, ya, x0, door_y - .25, .8, 3.0, 'pipes', side=1)
            P.bank(x0, door_y + .25, x0, yb, .8, 3.0, 'servers', side=1)
            P.bank(xc - .3, yb + .22, xc + .3, yb + .22, .6, 2.6, 'servers', side=-1)
        else:                                                                              # fuel: a tank each side of the door, pipes along the walls
            for ty in (-1.2, .25):
                P.tank(-xc - .2, ty, r=1.3, h=3.2, glow='engine_glow')
            P.bank(-x0, ya, -x0, door_y - .25, .8, 3.0, 'pipes', side=-1)
            P.bank(-x1, ya, -x1, yb, .8, 3.0, 'pipes', side=1)
    P.lamps(-1.5, -1.5, 1.5, 1.9, 'cool', 8)
    P.lamps(-1.0, -3.0, 1.0, -1.6, 'teal', 8)

    # engine room: a power machine and a coolant tank either side of the engine tile, screens on the stern wall
    P.machine(1.2, -2.35, 4.0, 5.6, 2.6, glow='mod_power_glow')
    P.tank(-1.2, -2.35, r=1.4, h=3.0, m='mod_engine', glow='engine_glow')
    P.bank(-.5, S.end + .15, .5, S.end + .15, .6, 1.3, 'screens', side=1)
    P.pipes(-1.62, -2.0, -1.62, -2.9, n=2, h0=2.2)

    # the lab in the nose, scaled to fit (S.lab_place); a door in its back wall; two seats facing screens beside it
    for x0, x1 in ((-W / 2 - t, -u(1.2)), (u(1.2), W / 2 + t)):
        low_wall(x0, lab_y - D / 2 - t / 2, x1, lab_y - D / 2 - t / 2)
    for e in (-1, 1):
        low_wall(e * (W / 2 + t / 2), lab_y - D / 2, e * (W / 2 + t / 2), lab_y + D / 2)
    low_wall(-W / 2 - t, lab_y + D / 2 + t / 2, W / 2 + t, lab_y + D / 2 + t / 2)
    P.door(0, lab_y - D / 2 - t / 2, 0, w=2.4)
    b.anchor('lab', (0, lab_y, z), scale=sc)
    b.place(part_def('lab', lambda bb: lab_room(bb, S)), (0, lab_y, z), 0, (sc, sc, sc))
    for x in (-W / 4, W / 4):
        b.anchor('light_lab', (x, lab_y, z + u(3.5)))
    wy = lab_y - D / 2 - t
    for e in (-1, 1):
        P.bank(e * .6, wy, e * .9, wy, .5, 1.1, 'screens', side=-1)
        P.seat(e * .75, wy - .12, 0, m='furn_yellow' if e < 0 else None)

def micro_people(b, S, f):
    """People for the check render: crew at work, at human size (1.8 m)."""
    z = f * S.F
    for x, y in ((-1.4, -.1), (1.25, .6), (.4, -1.72), (-.62, -2.6), (-.3, 1.75)):
        person(b, S, x, y, z)

# ================================================================= MILI
# The all-rounder: a broad low armoured body holding the 3 x 3 grid, a gun pod either side on two struts (fuel left, power right; one laser
# slot on the roof of each pod), one engine. The lab sits in the nose, scaled to fit (S.lab_place). The crew sleep in capsules beside the grid.
# Body stations: y -> (keel z, chine z, roof z); the roof is as wide as the plan less a 3 m shoulder.
MILI_BODY = [(3.5615, (.14, .30, .70)), (3.0, (.05, .22, .86)), (2.3, (-.28, .06, .97)), (1.75, (-.40, 0, 1.0)),
             (-2.25, (-.38, 0, 1.0)), (-3.1865, (-.20, .06, 1.0))]
MILI_POD_TOP, MILI_MOUNT = .86, .30                        # pod roof; the barbette lifts the barrels well clear of the body roof
MILI_GUNS = [(sx * 3.25, 1.25) for sx in (-1, 1)]          # the two laser slots: the roof of each pod, in front of the struts
MILI_AIRLOCK = (1.45, -2.4)                                # the roof hatch and the airlock under it (engine room, right side)
MILI_BODY_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1_dark', 'paint_base', 'paint_1_dark', 'paint_base_dark', 'paint_base_dark']

def mili_hull(b, S):
    def sec(y, x0, w):
        zb, za, zr = lerp_table(MILI_BODY, y)
        wb, wu = .42 * w, max(.3, w - .4)
        zs = zr - .26
        right = [(wb, zb), (w, za), (w - .05, zs), (wu, zr)]
        return [(-wb, zb)] + right + [(-x, z) for x, z in right[::-1][:-1]]
    H = Loft(b, S.body[0], [y for y, _ in MILI_BODY], sec, MILI_BODY_MATS)

    # roof: a ridge down the middle with a sensor dish, long armour plates in colour 1 on the shoulders, stripes across the nose
    ridge = mirror([(.3, 1.951), (.3, -1.801)])
    Loft(b, ridge, [1.95, -1.8], lambda y, x0, x1: [(x0, .98), (x1, .98), (x1 * .62, 1.12), (x0 * .62, 1.12)],
         ['metal_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark'])
    b.lathe((0, 2.35, H.roof(2.35) - .02), (0, 2.35, 1.1), [(0, .3), (.4, .28), (1, .1)], 6, ['metal_mid', 'metal_light'], cap1='lamp_b')
    def plate(x0, x1, y0, y1, m1='paint_1_dark', m2='paint_1'):
        poly = [(x0 + .08, y0), (x1 - .08, y0), (x1, y0 - .08), (x1, y1 + .08), (x1 - .08, y1), (x0 + .08, y1), (x0, y1 + .08), (x0, y0 - .08)]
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
    hx, hy = MILI_AIRLOCK                                                                # crew airlock hatch on the roof, seen from above
    decal_rect(b, (hx, hy, 1.005), (S.u(2.2), S.u(2.2)), (0, 0, 1), 'hazard')
    decal_rect(b, (hx, hy, 1.008), (S.u(1.6), S.u(1.6)), (0, 0, 1), 'metal_black')
    decal_rect(b, (hx, hy - .2, 1.01), (.06, .06), (0, 0, 1), 'lamp_y')
    for i, j in ((3, 4), (5, 6)):                                                         # skylights over the grid and the engine room
        slope_dashes(b, H, i, j, 1.4, -1.4, 6, .3, .6, 'window' if i == 3 else 'window_cool')
        slope_dashes(b, H, i, j, -1.9, -2.9, 3, .3, .6, 'window')

    # engine house: a raised block over the engine slot, a radiator deck in colour 1, a frame round the empty socket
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
            P = Loft(b, poly, ys, lambda y, x0, x1: [((x0 + x1) / 2 - (x1 - x0) / 4, -.12), ((x0 + x1) / 2 + (x1 - x0) / 4, -.12), (x1, .1), (x1, .62),
                     (x1 - .24, MILI_POD_TOP), (x0 + .24, MILI_POD_TOP), (x0, .62), (x0, .1)], POD_MATS)
            slope_dashes(b, P, 3, 4, ys[1] - .1, ys[-2] + .1, 7, .25, .55, 'window')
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
    """The player's ship only: machinery on everything seen from above."""
    avoid = [(*g, .5) for g in MILI_GUNS] + [(*MILI_AIRLOCK, .35), (0, 2.35, .4)]
    k = 0
    def g(x0, y0, x1, y1, z, h, **a):
        nonlocal k; k += 1
        greeble(b, S, x0, y0, x1, y1, z, h, seed=80 + k, avoid=avoid, **a)
    for sx in (-1, 1):
        lo, hi = sorted((sx * .4, sx * 1.15))
        g(lo, 1.6, hi, -.1, 1.0, S.u(1.3), density=.8)                                      # the machinery field beside the ridge
        g(lo, -.2, hi, -1.75, 1.0, S.u(1.3), density=.8)
    g(-1.0, 2.05, 1.0, 2.2, .98, S.u(.8), density=.5)
    g(-1.2, 2.65, 1.2, 3.0, .88, S.u(.8), density=.5)                                       # the nose
    g(-.95, -3.0, .95, -2.15, 1.2, S.u(1.4), density=.9, paint=0)                           # engine house roof
    g(-1.8, -2.0, -1.2, -2.9, 1.0, S.u(1.2), density=.8, paint=0)
    for sx in (-1, 1):
        lo, hi = sorted((sx * 2.9, sx * 3.6))
        g(lo, -2.1, hi, -.1, MILI_POD_TOP, S.u(1.2), density=.8)                             # pod roofs, behind the gun
        for bar in S.bars:                                                                  # cable runs on the struts
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            for dy in (-.1, .1):
                b.box(sx * (bar['x0'] + bar['x1']) / 2, yc + dy, .45 + r * .8, bar['x1'] - bar['x0'], S.u(.6), S.u(.6), 'metal')
    b.box(-.8, -1.2, 1.0, S.u(.3), S.u(.3), S.u(6), 'metal'); b.box(-.8, -1.2, 1.0 + S.u(6), S.u(.6), S.u(.6), S.u(.4), 'lamp_r')   # antenna
    b.lathe((-1.45, -2.5, 1.0), (-1.45, -2.5, 1.0 + S.u(2.0)), [(0, S.u(.5)), (.5, S.u(.5)), (.55, S.u(2.4)), (1, S.u(2.7))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')

def mili_floor(b, S, f):
    """The one deck: walls the full floor height with light caps, grated walkways, rooms packed with equipment. The lab fills the nose
    (scaled to fit, S.lab_place); the grid is in the middle with a walkway all round; beside it suits, tools and lockers on the right,
    screens, sleeping capsules and racks on the left; the engine room behind with the airlock under the roof hatch. Two corridors
    through the struts lead into the pods: power cells (right) and fuel tanks (left), dark machinery."""
    z = f * S.F
    u = S.u
    P = Props(b, S, z)
    cut = S.F
    def shell(poly, deck='deck_plate'):
        inner = kit.offset_poly(poly, S.wall)
        b.prism(inner, z - .04, z, deck)
        b.ring(poly, inner, z - .04, z + cut, 'furn_dark', top='furn_light')
        return inner
    def low_wall(x0, y0, x1, y1, t=.4):
        b.box((x0 + x1) / 2, (y0 + y1) / 2, z, max(abs(x1 - x0), u(t)), max(abs(y1 - y0), u(t)), cut, 'furn_dark', top='furn_light')
    body = shell(S.body[0])
    for poly in S.pods:
        shell(poly); shell(flip(poly))
    wall = lambda y: span(body, y)[1]
    hx, hy = S.gw / 2, S.gh / 2
    L = S.lab_place()
    sc, lab_y, t = L.scale, L.y, L.t
    W, D = S.lab[0] * sc, S.lab[1] * sc
    sw = hx + .3                                                                           # outer edge of the walkways beside the grid
    struts = sorted((q['y0'] + q['y1']) / 2 for q in S.bars)

    # the grid in its well, lit edges; the engine slot tile behind it
    b.box(0, 0, z, 2 * hx + .24, 2 * hy + .24, .015, 'furn_dark', top='tile_edge')
    for i in range(S.gw):
        for j in range(S.gh):
            decal_rect(b, (-hx + i + .5, -hy + j + .5, z + .018), (.94, .94), (0, 0, 1), 'tile')
    for e in (-1, 1):
        decal_rect(b, (e * (hx + .09), 0, z + .018), (u(.2), 2 * hy + .1), (0, 0, 1), 'lamp_b')
        decal_rect(b, (0, e * (hy + .09), z + .018), (2 * hx + .1, u(.2)), (0, 0, 1), 'lamp_b')
    ey0, ey1 = S.p['engineRow']['y0'], S.p['engineRow']['y1']
    b.box(0, (ey0 + ey1) / 2, z, S.per + .24, 1.24, .015, 'furn_dark', top='tile_edge')
    for x in S.engine_x:
        decal_rect(b, (x, (ey0 + ey1) / 2, z + .018), (.94, .94), (0, 0, 1), 'tile_engine')
        b.prism([(x - .25, ey0 + .55), (x, ey0 + .3), (x + .25, ey0 + .55), (x + .25, ey0 + .7), (x, ey0 + .45), (x - .25, ey0 + .7)], z + .02, z + .03, 'lamp_b')
    scr = u(.55)                                                                           # the screens on the lab's front wall stand clear of the walkway
    P.walk(-sw, L.walk[0], sw, L.walk[1] - scr)                                            # cross walkway in front of the grid
    P.walk(-.2, L.walk[1] - scr, .2, L.walk[1])                                            # to the lab door
    P.walk(-sw, -hy - .31, sw, -hy - .1)                                                   # and behind it
    for e in (-1, 1):
        P.walk(e * (hx + .13), -hy - .1, e * sw, hy + .12)                                 # walkways down both sides of the grid
        for sy in struts:                                                                  # corridors through the struts into the pods
            P.walk(e * sw, sy - .13, e * 3.25, sy + .13)
        for y in (1.64, -1.62):                                                            # wall ribs, none at the doors
            b.box(e * (wall(y) - u(.2)), y, z, u(.4), u(.4), cut + .01, 'metal_dark')

    # right wall: suits, tools, lockers; left wall: screens, sleeping capsules, racks; none at the strut doors
    ra, rb, rc = (1.55, .98), (.52, -.65), (-1.1, -1.55)
    P.bank(wall(ra[0]), ra[0], wall(ra[1]), ra[1], 1.0, 2.2, 'suits', side=-1)
    P.bank(wall(rb[0]), rb[0], wall(rb[1]), rb[1], .8, 1.8, 'tools', side=-1)
    P.bank(wall(rc[0]), rc[0], wall(rc[1]), rc[1], .6, 2.0, 'lockers', side=-1)
    P.bank(-wall(ra[0]), ra[0], -wall(ra[1]), ra[1], .6, 1.2, 'screens', side=1)
    P.bank(-wall(.5), .5, -wall(-.5), -.5, 2.1, 2.4, 'capsules', side=1)
    P.bank(-wall(rc[0]), rc[0], -wall(rc[1]), rc[1], .7, 1.8, 'racks', side=1)

    # the pods: a door in the body wall and one in the pod wall at each strut, a walkway down the middle, banks of machines (dark)
    pod = S.pods[0]
    px0, px1 = min(x for x, _ in pod), max(x for x, _ in pod)
    x0, x1 = px0 + S.wall, px1 - S.wall
    xc = (x0 + x1) / 2
    ya, yb = -1.55, 1.55
    for e, poly in ((1, pod), (-1, pod)):
        sx = lambda x: e * x
        for sy in struts:
            b.box(e * (wall(sy) + x0) / 2, sy, z - .04, x0 - wall(sy), .42, .04, 'deck_plate')                  # the floor of the strut corridor
            P.door(e * (wall(sy) - u(.3)), sy, 90 * e, w=2.0)
            P.door(e * (px0 + u(.3)), sy, 90 * e, w=2.0)
            for d in (-1, 1):
                low_wall(e * (wall(sy) + .14), sy + d * .2, e * (px0 + .02), sy + d * .2, .3)
        P.walk(sx(xc) - .08, -2.1, sx(xc) + .08, 2.1)
        if e > 0:                                                                          # power: cells along the outer wall, pipes inside
            P.bank(x1, ya, x1, yb, 1.0, 3.2, 'cells', side=-1)
            segs = [(ya, struts[0] - .25), (struts[0] + .25, struts[1] - .25), (struts[1] + .25, yb)]
            for sa, sb in segs:
                P.bank(x0, sa, x0, sb, .8, 3.0, 'pipes' if sb - sa > .5 else 'servers', side=1)
            P.bank(xc - .3, 2.2, xc + .3, 2.2, .6, 2.6, 'servers', side=-1)
            P.bank(xc - .3, -2.2, xc + .3, -2.2, .6, 2.6, 'servers', side=1)
        else:                                                                              # fuel: tanks along the outer wall, pipes inside
            for ty in (-1.3, 0, 1.3):
                P.tank(-(x1 - .27), ty, r=1.3, h=3.2, glow='engine_glow')
            for sa, sb in [(ya, struts[0] - .25), (struts[0] + .25, struts[1] - .25), (struts[1] + .25, yb)]:
                P.bank(-x0, sa, -x0, sb, .8, 3.0, 'pipes', side=-1)
            P.bank(-xc - .3, 2.2, -xc + .3, 2.2, .6, 2.6, 'pipes', side=-1)
            P.bank(-xc - .3, -2.2, -xc + .3, -2.2, .6, 2.6, 'pipes', side=1)
    P.lamps(-1.5, -1.5, 1.5, 1.9, 'cool', 8)
    P.lamps(-1.8, -3.0, 1.8, -1.8, 'teal', 8)

    # engine room: the airlock under the roof hatch, a power machine and a coolant tank, screens on the stern wall
    P.airlock(*MILI_AIRLOCK, 1.8, 2.2)
    P.machine(-1.5, -2.35, 4.0, 5.6, 2.6, glow='mod_power_glow')
    P.tank(1.4, -2.85, r=1.0, h=3.0, m='mod_engine', glow='engine_glow')
    P.tank(-1.45, -2.9, r=.9, h=3.0, m='mod_engine', glow='engine_glow')
    P.bank(-.5, S.end + .15, .5, S.end + .15, .6, 1.3, 'screens', side=1)

    # the lab in the nose, scaled to fit (S.lab_place); a door in its back wall, screens beside it
    for x0_, x1_ in ((-W / 2 - t, -u(1.2)), (u(1.2), W / 2 + t)):
        low_wall(x0_, lab_y - D / 2 - t / 2, x1_, lab_y - D / 2 - t / 2)
    for e in (-1, 1):
        low_wall(e * (W / 2 + t / 2), lab_y - D / 2, e * (W / 2 + t / 2), lab_y + D / 2)
    low_wall(-W / 2 - t, lab_y + D / 2 + t / 2, W / 2 + t, lab_y + D / 2 + t / 2)
    P.door(0, lab_y - D / 2 - t / 2, 0, w=2.4)
    b.anchor('lab', (0, lab_y, z), scale=sc)
    b.place(part_def('lab', lambda bb: lab_room(bb, S)), (0, lab_y, z), 0, (sc, sc, sc))
    for x in (-W / 4, W / 4):
        b.anchor('light_lab', (x, lab_y, z + u(3.5)))
    wy = lab_y - D / 2 - t
    for e in (-1, 1):
        P.bank(e * .45, wy, e * .95, wy, .5, 1.1, 'screens', side=-1)

def mili_people(b, S, f):
    """People for the check render: crew at work, at human size (1.8 m)."""
    z = f * S.F
    for x, y in ((-1.72, .1), (1.72, -.3), (0, -1.72), (-.9, -2.5), (.4, 1.76)):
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
