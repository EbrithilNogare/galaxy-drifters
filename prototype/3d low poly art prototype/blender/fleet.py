# The ship classes in the new style, built by the recipe (docs/design/06-art-style.md -> Ship model recipe, code in shipkit.py).
# Each class: hull(b, S) draws the hull with its slot mounts; floor(b, S, f) draws one floor inside. Heights are in units, but think in metres: S.u(m).
# Preview: blender -b --factory-startup -P preview.py -- maxf <out>
import math
import bpy
import kit
from kit import B
from shipkit import (Ship, Loft, mirror, flip, span, lerp_table, hexagon, laser_slot, engine_mount, gun, thruster, blade,
                     decal_rect, window_band, person, tris, check_fit, check_paint, check_plan)

BODY_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_base', 'paint_base', 'paint_base', 'paint_base_dark', 'paint_base_dark']
POD_MATS = ['metal_dark', 'paint_base_dark', 'paint_base_dark', 'paint_1', 'paint_1', 'paint_1', 'paint_base_dark', 'paint_base_dark']

# ================================================================= MAX FIGHTER
# A gun platform: a long armoured body with the grid, and four gun pods on struts, four guns each (16 laser slots).
# Body: keel, wide chine at deck 0, near-vertical walls for two floors, a sloped roof and a dorsal spine with the bridge on its nose.
def maxf_hull(b, S):
    body = S.body[0]
    # cross sections: y -> (keel z, chine z, shoulder z, roof z, roof inset)
    prof = [(6.87, (.10, .30, .70, .95, .30)), (6.25, (-.05, .22, .85, 1.15, .40)), (5.0, (-.25, .10, 1.05, 1.42, .55)),
            (3.5, (-.42, 0, 1.15, 1.62, .75)), (0, (-.55, 0, 1.15, 1.62, .75)), (-3.75, (-.42, 0, 1.15, 1.62, .75)), (-5.18, (-.25, .05, 1.1, 1.5, .7))]
    def sec(y, x0, x1):
        w = x1; zb, za, zs, zr, ri = lerp_table(prof, y); wb = .42 * w; si = .1
        return [(-wb, zb), (wb, zb), (w, za), (w - si, zs), (w - ri, zr), (-(w - ri), zr), (-(w - si), zs), (-w, za)]
    H = Loft(b, body, [y for y, _ in prof], sec, BODY_MATS)

    # nose: two sensor horns (the notch of the plan) and the bridge window across the front
    def horn():
        blade(b, [(.95, 7.1875), (1.1, 7.1875), (1.22, 6.3), (.6, 6.3)], .45, .95, 1.4, 'paint_2_dark', 'paint_2')
    b.sym(horn)
    window_band(b, (-.85, 6.885), (.85, 6.885), .36, S.window, 3, (0, 1, 0), 'window_cool', fill=.8)

    # dorsal spine: bridge at its nose, then a long sensor and radiator ridge
    sp = [(5.7, (.32, 1.9)), (4.9, (.72, 2.25)), (3.6, (.85, 2.1)), (-2.5, (.85, 2.05)), (-4.2, (.65, 1.95)), (-4.9, (.4, 1.75))]
    def ssec(y, x0, x1):
        w, zt = lerp_table(sp, y)
        return [(-w, 1.58), (w, 1.58), (w * .62, zt), (-w * .62, zt)]
    spine = mirror([(.32, 5.71), (.72, 4.9), (.85, 3.6), (.85, -2.5), (.65, -4.2), (.4, -4.91)])
    Loft(b, spine, [y for y, _ in sp], ssec, ['metal_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark'])
    window_band(b, (-.4, 5.36), (.4, 5.36), 2.02, S.window, 2, (0, 1, 0), 'window_cool', fill=.8)   # bridge windows, facing forward
    for k in range(6):                                                                     # radiator slots along the ridge
        y = 2.9 - k * 1.1
        decal_rect(b, (0, y, lerp_table(sp, y)[1] + .006), (.6, .5), (0, 0, 1), 'metal_black')
    # armour plates on the roof beside the spine, three per side, in colour 1: they step the roof and break up the slab
    def plates():
        for y0, y1 in ((3.25, 2.45), (2.25, -.75), (-.95, -3.45)):
            poly = [(1.05, y0), (1.75, y0), (2.02, y0 - .3), (2.02, y1 + .3), (1.75, y1), (1.05, y1)]
            Loft(b, poly, [y0 - .001, y0 - .3, y1 + .3, y1 + .001],
                 lambda y, x0, x1: [(x0, 1.6), (x1, 1.6), (x1 - .14, 1.75), (x0 + .04, 1.75)], ['metal_dark', 'paint_1_dark', 'paint_1', 'paint_1_dark'])
    b.sym(plates)
    for sx in (-1, 1):
        decal_rect(b, (sx * 2.12, -.1, 1.626), (.08, 7.0), (0, 0, 1), 'paint_2')           # accent stripes along the roof edges
        n = (sx, 0, 0)
        wx = lambda y, z: sx * (H.wall_x(y, z, sx) + .006)
        window_band(b, (wx(4.6, .3), 4.6), (wx(3.7, .3), 3.7), .17, S.window, 3, n)         # bridge crew, front quarters
        for f in range(S.floors):                                                          # windows between the pods, one band per floor
            z = f * S.F + S.u(1.2)
            window_band(b, (wx(1.3, z), 1.3), (wx(-.6, z), -.6), z, S.window, 6, n)
        # a crew airlock in the gap between the pods: frame, door, lamp
        x = wx(.35, .2)
        decal_rect(b, (x, .35, S.u(1.7)), (S.u(3.4), S.u(3.4)), n, 'hazard')
        decal_rect(b, (x + sx * .004, .35, S.u(1.4)), (S.u(1.6), S.u(2.4)), n, 'metal_black')
        decal_rect(b, (x, .35, S.u(3.8)), (.06, .05), n, 'lamp_y')

    # engine bay on the stern: one dark socket per engine slot, inside a painted frame. Empty slots show only the socket.
    zb = S.u(-.5)
    b.box(0, S.end + .1, zb, 2.6, .2, S.top + .2 - zb, 'paint_1_dark', top='paint_1')
    for x, z in S.engine_slots():
        engine_mount(b, x, z, S.end - .002, .36)

    # struts and pods
    def side():
        for bar in S.bars:                                                                 # hexagonal struts, as wide as the plan's bars
            yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
            b.lathe((bar['x0'] + .1, yc, .55), (bar['x1'] + .1, yc, .55), [(0, r), (1, r)], 6, 'metal_mid', phase=0)
            decal_rect(b, ((bar['x0'] + bar['x1']) / 2 + .1, yc, .55 + r * .87 + .004), (.06, r), (0, 0, 1), 'lamp_y')
        for poly in S.pods:
            ys = sorted({y for _, y in poly}, reverse=True)
            ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
            def psec(y, x0, x1):
                c, hw = (x0 + x1) / 2, (x1 - x0) / 2
                return [(c - hw * .5, -.2), (c + hw * .5, -.2), (x1, .12), (x1, 1.12), (x1 - .28, 1.42), (x0 + .28, 1.42), (x0, 1.12), (x0, .12)]
            Loft(b, poly, ys, psec, POD_MATS)
            y0, y1 = ys[0], ys[-1]
            x1 = max(x for x, _ in poly)
            for f in range(S.floors):                                                      # pod windows: crew on both floors
                window_band(b, (x1 + .006, y0 - .5), (x1 + .006, y1 + .5), f * S.F + S.u(1.2), S.window, 6, (1, 0, 0), fill=.5)
            cx = sum(x for x, _ in poly) / len(poly)
            decal_rect(b, (cx, (y0 + y1) / 2, 1.426), (.06, abs(y0 - y1) - .8), (0, 0, 1), 'paint_2')
        for f in S.fins:                                                                   # the plan's fins: swept blades in accent paint
            blade(b, f, .3, .85, 1.9, 'paint_2_dark', 'paint_2')
    b.sym(side)
    decal_rect(b, (6.881, 5.5, 1.0), (.1, .1), (1, 0, 0), 'lamp_g'); decal_rect(b, (-6.881, 5.5, 1.0), (.1, .1), (-1, 0, 0), 'lamp_r')   # navigation lights

    # 16 laser slots: four on every pod roof (the pixel art's turret places)
    slots = []
    for sx in (-1, 1):
        for y in (4.75, 2.65, -1.85, -3.95):
            for x in (4.75, 6.0):
                slots.append((sx * x, y, 1.42))
    for x, y, z in slots:
        laser_slot(b, x, y, z)
    return H, slots

def maxf_floor(b, S, f):
    """One floor seen from inside: deck, walls cut at 3 m, the grid as plates, engine slot tiles, rooms at human size."""
    z = f * S.F
    cut = S.u(3)
    def shell(poly):
        inner = kit.offset_poly(poly, S.wall)
        b.prism(inner, z - .04, z, 'deck')
        b.ring(poly, inner, z - .04, z + cut, 'paint_base_dark', top='paint_base')
    shell(S.body[0])
    for poly in S.pods:
        shell(poly); shell(flip(poly))
    for bar in S.bars:
        for sx in (-1, 1):
            b.box(sx * (bar['x0'] + bar['x1']) / 2, (bar['y0'] + bar['y1']) / 2, z, bar['x1'] - bar['x0'] - .2, bar['y1'] - bar['y0'], .3, 'metal_dark')
    # the grid: exactly the cells, in a metal well; the engine slot tiles behind it
    hx, hy = S.gw / 2, S.gh / 2
    b.box(0, 0, z, 2 * hx + .2, 2 * hy + .2, .015, 'metal')
    b.plates(-hx, -hy, hx, hy, z + .015, S.gw, S.gh, 'tile', gap=.06, h=.02, base='tile_edge')
    ey0, ey1 = S.p['engineRow']['y0'], S.p['engineRow']['y1']
    b.box(0, (ey0 + ey1) / 2, z, S.per + .2, 1.2, .015, 'metal')
    b.plates(-S.per / 2, ey0, S.per / 2, ey1, z + .015, S.per, 1, 'tile_engine', gap=.06, h=.02, base='tile_edge')
    for x in S.engine_x:                                                                   # blue arrows: thrust goes out the back
        b.prism([(x - .25, ey0 + .55), (x, ey0 + .3), (x + .25, ey0 + .55), (x + .25, ey0 + .7), (x, ey0 + .45), (x - .25, ey0 + .7)], z + .035, z + .045, 'lamp_b')
    u = S.u
    def at_wall(x, y, w, d, h, m, top=None):
        b.box(x, y, z, w, d, h, m, top=top)
    def side():
        # strips beside the grid: lockers and consoles along the hull wall, a 2.4 m door to each strut
        for k in range(8):
            y = 3.0 - k * .85
            if abs(y - 3.19) < .4 or abs(y + 3.06) < .4: continue
            at_wall(2.72, y, u(.7), u(2.0), u(2.1), 'metal_mid', top='metal_light')
        for bar in S.bars:
            yc = (bar['y0'] + bar['y1']) / 2
            b.box(2.88, yc, z, .05, S.door * 1.3, S.door, 'hazard')
        if f == 0:
            for poly in S.pods:                                                            # crew quarters: bunks 2 x 1 m
                cx = sum(x for x, _ in poly) / len(poly); ys = [y for _, y in poly]; cy = (max(ys) + min(ys)) / 2
                for i in range(3):
                    for j in range(2):
                        at_wall(cx - .6 + i * .6, cy + (j - .5) * 1.6, u(1.0), u(2.0), u(.6), 'paint_1_dark', top='metal_light')
        else:
            for poly in S.pods:                                                            # ammunition and coolant: tanks 2.5 m wide
                cx = sum(x for x, _ in poly) / len(poly); ys = [y for _, y in poly]; cy = (max(ys) + min(ys)) / 2
                for i in range(2):
                    for j in range(3):
                        b.cyl((cx - .45 + i * .9, cy + (j - 1) * 1.0, z), (cx - .45 + i * .9, cy + (j - 1) * 1.0, z + u(3)), u(1.25), u(1.25), 6, 'metal_mid', cap1='metal_light')
    b.sym(side)
    if f == 0:   # bridge in the nose: console under the window, two seats
        b.box(0, 6.62, z, 1.4, u(.8), u(1.0), 'metal_dark', top='screen')
        for x in (-.3, .3):
            b.box(x, 6.25, z, u(.7), u(.7), u(1.1), 'paint_2_dark')
    else:        # sensor core in the nose
        b.cyl((0, 6.0, z), (0, 6.0, z + u(2.6)), u(3), u(2.2), 8, 'metal_mid', cap1='core_glow')

def maxf_people(b, S, f):
    """People for the check render: next to the grid, at a console and in a pod."""
    z = f * S.F
    person(b, S, 2.35, 1.0, z); person(b, S, 2.45, 1.25, z); person(b, S, 5.2, 3.5, z)
    if f == 0: person(b, S, .3, 6.0, z)

DESIGNS = {'maxf': (maxf_hull, maxf_floor, maxf_people)}

def build(name, people=False):
    """'maxf' -> [hull, guns, thrusters] (guns and thrusters are their own models, one on every slot).
    'maxf_floor_0' -> [floor] (with people=True also the people for the check render)."""
    sid = name.split('_floor_')[0]
    S = Ship(sid)
    hull, floor, crowd = DESIGNS[sid]
    if '_floor_' in name:
        f = int(name.split('_floor_')[1])
        b = B(); floor(b, S, f)
        out = [b.build(name)]
        if people:
            p = B(); crowd(p, S, f); out.append(p.build(name + '_people'))
        print('FLOOR_TRIS', tris(out[0]))
        return out
    b, g, t = B(), B(), B()
    H, slots = hull(b, S)
    for x, y, z in slots:
        gun(g, x, y, z + .025)
    for x, z in S.engine_slots():
        thruster(t, x, S.end - .01, z, .36, .95)
    ship, guns, thr = b.build(sid), g.build(sid + '_guns'), t.build(sid + '_thrusters')
    bpy.context.view_layer.update()
    check_plan(S, ship); check_fit(S, ship); check_paint(ship)
    n = lambda k: sum(1 for o in bpy.data.objects if o.name.startswith(k + '_') and o.parent == ship)
    print('TRIS hull', tris(ship), 'guns', tris(guns), 'thrusters', tris(thr), 'total', tris(ship) + tris(guns) + tris(thr),
          '| laser slots', n('laser'), 'engine slots', n('engine'))
    return [ship, guns, thr]
