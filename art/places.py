# The rooms of the station screens and their robots (specs art/specs/place_garage.md, place_trade.md, place_tags.md, robot_arm.md, robot_drone.md) and the Missions screen's table (table_holo.md):
#   place_garage  the Garage's Dry dock (the user's round-6 pick #1): dock, cradles, gantry crane, three huge monitors
#   place_trade   the Trade's Crane line: platforms on the dock's crane in the open bay door, stars behind it
#   place_tags    the Achievements' wall: a board on a station wall, and the single pieces the game builds it from (rails, hooks, tags, empty places)
#   robot_arm     a repair arm, one object per joint;  robot_drone  a small hexagonal repair drone
# Drawn in metres inside `with b.at(scale=K)`, so every model is in cells. Every object is a direct child of the model's root (the game finds
# them by name; art/catalog.py counts direct children). A room faces -y (the camera): a back wall and two side walls turned 45 degrees back.
import os, sys, math, random
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, shipkit
from kit import B
from catalog import register

K = 1 / shipkit.gdd('art.scale')['cell']          # metres -> cells
pi = math.pi
YEL, BLK, STEEL, DARK, MID, LIGHT = 'hazard', 'metal_black', 'metal', 'metal_dark', 'metal_mid', 'metal_light'

def _empty(name, parent, p):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = .03
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent; e.location = tuple(c * K for c in p)
    return e

def _mesh(name, parent, draw, origin=(0, 0, 0), rz=None):
    """One object drawn in metres; its origin at `origin` (metres), so the game moves or turns it round that point. With `rz` it is drawn round its origin and the object itself is turned (a screen the game writes on)."""
    b = B()
    with b.at(scale=K): draw(b)
    me = shipkit.strip_undersides(b.mesh(name))
    o = [c * K for c in origin]
    if rz is None:
        for v in me.vertices: v.co.x -= o[0]; v.co.y -= o[1]; v.co.z -= o[2]
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = parent; ob.location = o; ob.rotation_euler.z = rz or 0
    return ob

def _root(name):
    r = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(r)
    return r

def _at(b, p, draw):
    with b.at(p): draw(b)

def _turned(b, p, rz, draw):
    with b.at(p, rz=rz): draw(b)

# ---------------------------------------------------------------- helpers (metres)
def quad(b, p0, p1, p2, p3, m, n):
    b.decal([p0, p1, p2, p3], m, n)

def wall(b, x0, y0, x1, y1, h, t, m, ribs=15.0, rib_m=DARK, band=YEL, line='trim_glow', short=0.0):
    """A straight wall from (x0, y0) to (x1, y1), its face toward the room's inside (right of the direction), with ribs, a base band and a light line; the ribs end `short` under its top."""
    dx, dy = x1 - x0, y1 - y0; L = math.hypot(dx, dy); ux, uy = dx / L, dy / L; nx, ny = uy, -ux      # n: toward the inside (right of the direction)
    def strip(a, b_, off, d, z0, z1, mm):
        p = [(x0 + ux * a + nx * off, y0 + uy * a + ny * off), (x0 + ux * b_ + nx * off, y0 + uy * b_ + ny * off),
             (x0 + ux * b_ + nx * (off + d), y0 + uy * b_ + ny * (off + d)), (x0 + ux * a + nx * (off + d), y0 + uy * a + ny * (off + d))]
        b.prism(p, z0, z1, mm)
    with b.flat():
        strip(0, L, -t, t, 0, h, m)                                               # the wall itself
        strip(2.6, L - 2.6, 0, .6, 0, 6, band)                                    # base band (short of the corner columns)
        strip(2.6, L - 2.6, 0, .3, h - 4, h - 3.4, line)                                 # light line near the top
        n = max(1, int(L // ribs))
        for k in range(n + 1):
            a = min(L - 5.4, max(4.2, k * L / n - .6))
            strip(a, a + 1.2, 0, 1.4, 6, h - short, rib_m)                               # ribs
    return (ux, uy), (nx, ny)

def tiles(b, pts, z, m, seam, step, bounds):
    """A flat floor polygon with seams every `step` metres (thin dark strips) inside the bounding box."""
    with b.flat():
        b.prism(pts, z - .5, z, m)
    x0, y0, x1, y1 = bounds
    x = x0 + step
    while x < x1:
        quad(b, (x - .15, y0, z + .01), (x + .15, y0, z + .01), (x + .15, y1, z + .01), (x - .15, y1, z + .01), seam, (0, 0, 1)); x += step
    y = y0 + step
    while y < y1:
        quad(b, (x0, y - .15, z + .01), (x1, y - .15, z + .01), (x1, y + .15, z + .01), (x0, y + .15, z + .01), seam, (0, 0, 1)); y += step

def stripes(b, x0, y0, x1, y1, w=3.0, step=6.0, z=.03):
    """A hazard band along a line: yellow under black diagonal dashes."""
    dx, dy = x1 - x0, y1 - y0; L = math.hypot(dx, dy); ux, uy = dx / L, dy / L; nx, ny = -uy * w / 2, ux * w / 2
    quad(b, (x0 - nx, y0 - ny, z), (x1 - nx, y1 - ny, z), (x1 + nx, y1 + ny, z), (x0 + nx, y0 + ny, z), YEL, (0, 0, 1))
    a = 0.0
    while a + step / 2 <= L:
        p = lambda s, side: (x0 + ux * s + side * nx, y0 + uy * s + side * ny, z + .01)
        quad(b, p(a, -1), p(a + step / 2, -1), p(a + step / 2 + w * .6, 1), p(a + w * .6, 1), BLK, (0, 0, 1))
        a += step

def crate(b, x, y, z, s, m='mod_cargo'):
    b.box(x, y, z, s, s, s * .8, m, chamfer=s * .06)
    b.box(x, y, z + s * .35, s * 1.02, s * 1.02, s * .1, DARK)

def cart(b, x, y, rz=0.0):
    with b.at((x, y, 0), rz=rz):
        b.box(0, 0, .6, 3.0, 1.8, 1.6, 'furn_mid', chamfer=.1)
        b.box(0, 0, 2.2, 3.1, 1.9, .2, DARK)
        for sx in (-1, 1): b.box(sx * 1.3, 0, 0, .3, 1.6, .6, BLK)
        b.box(-.6, -.2, 2.4, .9, .6, .5, 'light_red')

def reel(b, x, y, r=1.6):
    b.cyl((x - .6, y, r), (x + .6, y, r), r, r, 10, 'furn_mid')
    b.cyl((x - .7, y, r), (x + .7, y, r), r * .45, r * .45, 8, YEL)

def screen_frame(b, cx, y, cz, w, h, bez=1.6, depth=1.5):
    """A monitor's frame on a wall at y (its face toward -y), the struts back to the wall; the face itself is its own object."""
    yf = y - depth
    with b.flat():
        b.box(cx, yf + depth / 2, cz - h / 2 - bez, w + 2 * bez, depth, h + 2 * bez, BLK)
        b.box(cx, yf - .25, cz - h / 2 - bez, w + 2 * bez, .5, bez, DARK)                     # lower lip
    b.box(cx - w / 2 + 1, yf - .3, cz - h / 2 - bez + .3, 1.2, .2, .5, 'lamp_g')              # a power light
    for sx in (-1, 1): b.box(cx + sx * w * .35, y - .4, cz + h / 2 + bez, 1.2, .8, 3, DARK)    # hangers

def screen_face(cx, y, cz, w, h, depth=1.5):
    def draw(b):
        yf = y - depth - .02
        quad(b, (cx - w / 2, yf, cz - h / 2), (cx + w / 2, yf, cz - h / 2), (cx + w / 2, yf, cz + h / 2), (cx - w / 2, yf, cz + h / 2), 'window_glass', (0, -1, 0))
    return draw

# ---------------------------------------------------------------- Garage: Dry dock
GW, GY, GH, GS = 90.0, 70.0, 60.0, 85.0                   # half the back wall, its y, wall height, side wall length
GSX, GSY = GW + GS / math.sqrt(2), GY - GS / math.sqrt(2)  # the side walls' front ends
DOCK = (65.0, 50.0)                                       # half the dock
CRADLES = [(-22, -12), (22, -12), (-22, 12), (22, 12)]    # under a Mid Speed
RAIL_X, RAIL_Z, RAIL_Y0, RAIL_Y1 = 78.0, 52.0, 22.0, GY - 2   # short rails at the back: the paint wall stands in front of the right one
CRANE_Y, TROLLEY_X = 44.0, -14.0

def cradle(b):
    """A clamp cradle: a chamfered yellow base, two clamp arms leaning in, rubber pads on top; origin at its foot."""
    b.box(0, 0, 0, 8, 10, 3, YEL, chamfer=.6)
    b.box(0, 0, 3, 6, 8, .8, DARK)
    for sx in (-1, 1):
        with b.at((sx * 2.6, 0, 3.8), ry=sx * .35):
            b.box(0, 0, 0, 1.4, 7, 3.4, YEL, chamfer=.2)
            b.box(0, 0, 3.4, 1.6, 7.2, .5, 'deck')
        with b.allow_clip():                                                                   # rams, sunk into the base and the arm on purpose
            b.cyl((sx * 3.6, -3, 1.5), (sx * 2.4, -3, 4.8), .35, .35, 6, STEEL)
            b.cyl((sx * 3.6, 3, 1.5), (sx * 2.4, 3, 4.8), .35, .35, 6, STEEL)
    b.box(0, 0, 3.8, 3, 6, .6, 'deck')
    for sy in (-1, 1): b.box(0, sy * 5.05, .6, 6, .1, 1.2, BLK)                               # stencilled bands
CRADLE_TOP = 4.4

def garage_room(b):
    floor = [(-GSX - 10, GSY), (-GW, GY), (GW, GY), (GSX + 10, GSY), (GSX + 10, -95), (-GSX - 10, -95)]
    tiles(b, floor, 0, 'runway', BLK, 12.0, (-GSX - 10, -95, GSX + 10, GY))
    dx, dy = DOCK
    with b.flat(): b.prism([(-dx, -dy), (dx, -dy), (dx, dy), (-dx, dy)], 0, .05, 'deck_plate')   # the dock floor, a shade lighter
    for (x0, y0, x1, y1) in [(-dx, -dy, dx, -dy), (dx, -dy, dx, dy), (dx, dy, -dx, dy), (-dx, dy, -dx, -dy)]:
        stripes(b, x0, y0, x1, y1, 3.0, 7.0, .08)
    for sx in (-1, 1):                                                                         # walkway lines to the door and the booth
        quad(b, (sx * (dx + 6), -dy, .04), (sx * (dx + 7), -dy, .04), (sx * (dx + 7), dy + 8, .04), (sx * (dx + 6), dy + 8, .04), 'trim_yellow', (0, 0, 1))
        for sy in (-1, 1): b.box(sx * (dx - 2), sy * (dy - 2), .05, 2.4, 2.4, .3, 'lamp_y')   # corner floor lamps
    wall(b, -GW, GY, GW, GY, GH, 2.0, 'furn_dark')                                            # back wall (inside toward -y: drawn right to left)
    wall(b, -GSX, GSY, -GW, GY, GH, 2.0, 'furn_dark')                                         # left wall
    wall(b, GW, GY, GSX, GSY, GH, 2.0, 'furn_dark')                                           # right wall
    for sx in (-1, 1):                                                                         # corner columns
        b.box(sx * GW, GY - 1, 0, 5, 5, GH + 2, DARK, chamfer=.5)
    # monitors: main in the middle, one each side
    for (cx, cz, w, h) in MONITORS.values(): screen_frame(b, cx, MON_Y, cz, w, h)
    b.box(0, GY - 2.5, 8, 170, 1.5, 1.2, BLK)                                                 # cable tray under the monitors
    cw = GY - 1.0                                                                              # a catwalk along the back wall, under the monitors
    with b.flat(): b.box(0, cw - 1.5, 10, 2 * GW - 8, 3, .5, MID)
    for k in range(-14, 15): b.box(k * 6, cw - 2.9, 10.5, .25, .25, 1.1, YEL)
    b.box(0, cw - 2.9, 11.5, 2 * GW - 8, .3, .3, YEL)
    for sx in (-1, 1):
        for k in range(10): b.box(sx * (GW - 8 - k * 1.4), cw - 4.5, k * 1.0, 1.4, 3, .3, MID)       # stairs down to the floor
        for x in (sx * 44, sx * 48):                                                           # pipe runs up the wall
            b.cyl((x, GY - 1.6, 0), (x, GY - 1.6, GH - 4), .8, .8, 8, 'trim_orange' if x * sx < 46 else STEEL)
            for z in (6, 24, 44): b.box(x, GY - 1.2, z, 2.2, 1.2, .8, DARK)
    for k in range(7):                                                                         # wall lamps under the light line
        b.box(-75 + k * 25, GY - 1.6, GH - 9, 4, 1.2, 1.2, DARK); b.box(-75 + k * 25, GY - 2.25, GH - 8.8, 3.4, .1, .8, 'lamp_y')
    # control booth on the left wall: a box with a band of lit windows
    ux, uy = (GSX - GW) / GS, (GY - GSY) / GS
    with b.at((-GSX + ux * 40 + 6 * uy, GSY + uy * 40 - 6 * ux, 14), rz=math.atan2(uy, ux)):
        with b.flat():
            b.box(0, 0, 0, 22, 10, 9, 'hull_mid', chamfer=.4)
            b.box(0, 0, 9, 23, 11, .8, DARK)
        quad(b, (-10, -5.02, 2.5), (10, -5.02, 2.5), (10, -5.02, 7), (-10, -5.02, 7), 'window', (0, -1, 0))
        for k in range(5): b.box(-8 + k * 4, -5.2, 2.3, .5, .4, 4.9, DARK)
        b.box(0, 0, -14, 3, 3, 14, DARK)                                                       # its leg
        for k in range(7): b.box(-9, -6.5, -14 + k * 2, 3, 2, .3, MID)                         # stairs
    with b.at((*PAINT_AT, 0), rz=PAINT_RZ): screen_frame(b, 0, 1.5, PAINT_Z, PAINT_W, PAINT_H)          # the paint monitor on the right wall
    # rails on pylons along y, at the crane's height
    for sx in (-1, 1):
        x = sx * RAIL_X
        with b.flat(): b.box(x, (RAIL_Y0 + RAIL_Y1) / 2, RAIL_Z, 3, RAIL_Y1 - RAIL_Y0, 3, DARK)
        b.box(x, (RAIL_Y0 + RAIL_Y1) / 2, RAIL_Z + 3, 1.2, RAIL_Y1 - RAIL_Y0, .6, STEEL)
        for y in (RAIL_Y0 + 2, (RAIL_Y0 + RAIL_Y1) / 2):                                       # lattice pylons
            b.box(x, y, 0, 4, 4, .8, BLK)
            for cx in (-1.4, 1.4):
                for cy in (-1.4, 1.4): b.box(x + cx, y + cy, .8, .7, .7, RAIL_Z - .8, YEL)
            for k in range(1, 7):
                b.box(x, y - 1.4, k * 7.4, 3.4, .5, .5, DARK); b.box(x + sx * 1.4, y, k * 7.4 - 3.7, .5, 3.4, .5, DARK)
    # decor by the walls
    for (x, y, rz) in [(-70, 50, .2), (-50, 58, -.1), (35, 60, 0)]: cart(b, x, y, rz)
    for (x, y, s) in [(-80, 30, 5), (-80, 36, 5), (-80, 33, 5)]: crate(b, x, y, 0, s)
    crate(b, -80, 33, 4, 4.5)
    for (x, y) in [(-40, 62), (-30, 62), (45, 62)]: reel(b, x, y)
    b.box(0, GY - 6, 0, 30, 4, 2.2, 'furn_dark', chamfer=.2)                                   # a workbench under the main monitor
    for k in range(5): b.box(-12 + k * 6, GY - 6, 2.2, 3, 2, 1.2, ['mod_defense', 'mod_power', 'furn_mid', 'mod_cargo', 'mod_laser'][k])

MON_Y = GY - 2.2                                          # the monitors' backs, clear of the wall's ribs
MONITORS = {'main': (0, 34, 72, 36), 'left': (-62, 30, 32, 24), 'right': (62, 30, 32, 24)}

PAINT_AT, PAINT_RZ, PAINT_Z, PAINT_W, PAINT_H = (112.0, 45.2), -pi / 4, 45.6, 46, 24      # the paint monitor: its face's middle on the right wall, a hair off its ribs

# ---------------------------------------------------------------- the paint wall: every paint sprayed on a dark board, drips and all, a stripe of its second colour across
WALL_AT, WALL_RZ, WALL_LEAN = (114.5, -25.0), -.27, .30      # where the board stands, turned to the camera, and how far it leans back
WALL_W, WALL_H = 81.8, 46.0
SHOP, PLACES = 12, 18                                      # places: three rows of four, beside them two more columns (the achievements' paints)

def spot(n):
    """The middle of place n on the board: x across, y up the board from its foot."""
    row, col = divmod(n, 4) if n < SHOP else ((n - SHOP) // 2, 4 + (n - SHOP) % 2)
    return ((col - 2.5) * 13.25, 38.0 - row * 14.7)

def on_wall(draw, n=None):
    """Something drawn on the board's face: x across, y up, z out of it; with a place: round its middle."""
    def fn(b):
        with b.at((0, 0, 0), rx=pi / 2 - WALL_LEAN):
            if n is None: draw(b); return
            with b.at((*spot(n), 0)), b.allow_clip(): draw(b)
    return fn

def paint_wall(b):
    """The board: a dark steel sheet on two feet, a yellow edge on top, rivets down its sides."""
    b.box(0, WALL_H / 2, -2.2, WALL_W, WALL_H, 2.2, BLK, chamfer=.5)
    b.box(0, WALL_H + .5, -2.4, WALL_W + 1.6, 1.4, 2.9, YEL, chamfer=.3)
    for e in (-1, 1):
        b.box(e * (WALL_W / 2 + .72), WALL_H / 2, -2.4, 1.4, WALL_H, 2.7, DARK, chamfer=.3)
        for k in range(4): b.lathe((e * (WALL_W / 2 + .72), 6 + k * 11.4, .3), (e * (WALL_W / 2 + .72), 6 + k * 11.4, .6), [(0, .42), (1, .3)], 6, MID, cap1=MID)

def wall_feet(b):
    for e in (-1, 1): b.box(e * 26, -2.2, 0, 4, 4, 1.6, DARK, chamfer=.4); b.box(e * 26, 9.2, 0, 4, 12, 1.6, DARK, chamfer=.4); b.box(e * 26, 11.4, 1.6, 2.4, 2.4, 22, DARK)

def splash(n):
    """Paint n sprayed on: a ragged blot, drops round it, two or three runs down, and a wide stroke of the second colour (paint_1 and paint_2: the game paints them as a ship)."""
    def draw(b):
        k = .98; rnd = random.Random(n * 7 + 3); m = 22
        pts = [(5.7 * k * rnd.uniform(.86, 1.06) * math.cos(2 * pi * i / m), 5.5 * k * rnd.uniform(.86, 1.06) * math.sin(2 * pi * i / m)) for i in range(m)]
        b.prism(pts, .02, .26, 'paint_1')
        for i in range(7):
            a, r, d = rnd.uniform(0, 2 * pi), rnd.uniform(6.05, 6.75) * k, rnd.uniform(.24, .55) * k
            b.prism([(r * math.cos(a) + d * math.cos(pi * q / 3), r * math.sin(a) + d * math.sin(pi * q / 3)) for q in range(6)], .02, .2, 'paint_1')
        for x in rnd.sample((-3.2, -1.7, -.4, 1.1, 2.6), 3):
            long = rnd.uniform(1.4, 3.0) * k
            b.box(x * k, -5.0 * k - long / 2, .02, .62 * k, long + 1.2 * k, .2, 'paint_1', chamfer=.2 * k)
        with b.at((0, .2 * k, .26), rz=.5): b.box(0, 0, 0, 9.6 * k, 2.5 * k, .2, 'paint_2', chamfer=.7 * k)
    return draw

def tag(b):
    """For sale: a yellow price tag stuck at its lower right."""
    with b.at((4.9, -4.7, .3), rz=-.12): b.box(0, 0, 0, 3.0, 1.9, .5, YEL, chamfer=.3); b.box(-.9, 0, .5, .5, .5, .06, BLK)

def owned(b):
    """Yours: a small green lamp at its lower right."""
    b.box(4.9, -4.7, .02, 3.0, 3.0, .5, DARK, chamfer=.5); b.box(4.9, -4.7, .52, 2.2, 2.2, .3, 'lamp_g', chamfer=.4)

def lock(b):
    """Not earned yet: a short steel bar with a padlock under the stroke, so both colours stay in sight."""
    b.box(0, -3.9, .6, 9.4, 1.2, .7, MID, chamfer=.2)
    b.box(0, -4.2, 1.3, 3.4, 3.2, 1.1, YEL, chamfer=.4); b.box(0, -4.3, 2.4, .8, 1.4, .06, BLK)

def frame_light(b):
    """The light round the paint shown on the ship."""
    o, i = 6.35, 5.75
    with b.flat(): b.ring([(-o, -o), (o, -o), (o, o), (-o, o)], [(-i, -i), (i, -i), (i, i), (-i, i)], .3, .9, 'trim_glow')

def crane_bridge(b):
    with b.flat():
        b.box(0, CRANE_Y, RAIL_Z + 3.6, 2 * RAIL_X + 8, 4, 4, YEL)
        for sx in (-1, 1): b.box(sx * (RAIL_X), CRANE_Y, RAIL_Z + 3.6, 6, 8, 5, DARK)          # end trucks
    for k in range(-7, 8): b.box(k * 10, CRANE_Y - 2.05, RAIL_Z + 4, 5, .1, 3.2, BLK)        # stripes along its face
    b.box(-RAIL_X + 6, CRANE_Y - 2.2, RAIL_Z + 4.4, 1.2, .4, .8, 'light_orange')

def trolley(b):
    with b.flat(): b.box(TROLLEY_X, CRANE_Y, RAIL_Z + 7.6, 9, 7, 3.4, YEL)
    b.box(TROLLEY_X, CRANE_Y, RAIL_Z + 11, 6, 5, 1, DARK)
    b.cyl((TROLLEY_X - 1, CRANE_Y, RAIL_Z + 3.6), (TROLLEY_X - 1, CRANE_Y, 30), .2, .2, 5, STEEL)
    b.cyl((TROLLEY_X + 1, CRANE_Y, RAIL_Z + 3.6), (TROLLEY_X + 1, CRANE_Y, 30), .2, .2, 5, STEEL)

def hook(b):
    b.box(TROLLEY_X, CRANE_Y, 27, 4, 2, 3, YEL, chamfer=.3)
    b.box(TROLLEY_X, CRANE_Y, 24.2, 1, 1, 2.8, DARK)
    for k in range(4): b.box(TROLLEY_X, CRANE_Y - 1.02, 27.4 + k * .6, 4, .05, .3, BLK)

def build_garage(name='place_garage'):
    root = _root(name)
    _mesh('garage_room', root, garage_room)
    for key, (cx, cz, w, h) in MONITORS.items():
        _mesh('garage_screen_' + key, root, screen_face(cx, MON_Y, cz, w, h), (cx, MON_Y - 1.5, cz))
    for n, (x, y) in enumerate(CRADLES):                                     # four objects (not a library part): the game moves each under the ship
        _mesh('garage_cradle_%d' % n, root, lambda b, x=x, y=y: _at(b, (x, y, .05), cradle), (x, y, .05))
    with_wall = lambda draw: (lambda b: _turned(b, (*WALL_AT, 0), WALL_RZ, draw))
    _mesh('garage_paint_wall', root, with_wall(lambda b: (on_wall(paint_wall)(b), wall_feet(b))), (*WALL_AT, 0))
    for n in range(PLACES):                                             # one object per splash, its tag, its lamp, its lock and its light: the game shows what the player's paints need
        for key, draw in (('splash', splash(n)), ('sale', tag), ('own', owned), ('lock', lock), ('ring', frame_light)): _mesh('garage_%s_%d' % (key, n), root, with_wall(on_wall(draw, n)), (*WALL_AT, 0))
    _mesh('garage_screen_paint', root, screen_face(0, 1.5, 0, PAINT_W, PAINT_H), (*PAINT_AT, PAINT_Z), PAINT_RZ)
    _mesh('garage_crane', root, crane_bridge, (0, CRANE_Y, RAIL_Z + 3.6))
    _mesh('garage_trolley', root, trolley, (TROLLEY_X, CRANE_Y, RAIL_Z + 7.6))
    _mesh('garage_hook', root, hook, (TROLLEY_X, CRANE_Y, 24.2))
    _empty('ship_dock', root, (0, 0, .05 + CRADLE_TOP))
    dx, dy = DOCK
    for n, sx in enumerate((-1, 1)): _empty('robot_arm_%d' % n, root, (sx * (dx - 6), dy - 6, .05))        # only behind the ship: nothing stands between it and the player
    for n, (x, y, z) in enumerate([(-38, -30, 22), (40, 20, 28)]): _empty('robot_drone_%d' % n, root, (x, y, z))
    _empty('light_warm_0', root, (-GSX + 34, GSY + 30, 22))
    return root

def hexpts(r, cx=0, cy=0, rot=pi / 6): return [(cx + r * math.cos(rot + k * pi / 3), cy + r * math.sin(rot + k * pi / 3)) for k in range(6)]
def ring_pts(r, n, cx=0, cy=0): return [(cx + r * math.cos(2 * pi * k / n), cy + r * math.sin(2 * pi * k / n)) for k in range(n)]

# ---------------------------------------------------------------- Trade: the Crane line
# Eight platforms hang from the dock's crane in the open bay door; the game hangs the Earth of the space view far below. The floor of the front row is z = 0.
PLAT_W, PLAT_D = 24.0, 18.0
BACK_Y, BACK_Z = 9.0, 8.0
PEDS = [(x, -28, 0) for x in (-48, -16, 16, 48)] + [(x, BACK_Y, BACK_Z) for x in (-48, -16, 16, 48)]
CABLE_TOP = 78.0

def bay(b):
    """The door's frame: two jambs, the lintel with its two light lines, the sill in front, and what stands beside the opening."""
    for sx in (-1, 1):
        x = sx * 78.0
        with b.flat():
            b.box(x + sx * 5, 24, -30, 10, 12, 92, 'hull_dark', chamfer=.8)                        # the jamb
            b.box(x - sx * .2, 20, -30, 1.6, 4, 90, BLK)
            for k in range(11):                                                                  # hazard blocks up the jamb's inner edge
                b.box(x - sx * 1.2, 19, -26 + k * 8, .8, 5, 4, YEL)
            b.box(x + sx * 6, 17.5, 4, 3, 1.2, 30, DARK, chamfer=.3)                               # a service hatch on its face
        b.box(x + sx * 6, 16.8, 30, 1.6, .4, .8, 'lamp_g'); b.box(x + sx * 6, 16.8, 8, 1.6, .4, .8, 'lamp_y')
        # the side gallery that runs from the jamb toward the camera: deck, rail, what the dockers left there
        with b.flat():
            b.box(sx * 83, -20, -8, 20, 76, 3, 'deck', top='deck_plate', chamfer=.4)
            b.box(sx * 73.4, -20, -5.6, .8, 76, .8, YEL)
            for k in range(8): b.box(sx * 73.4, -56 + k * 10, -5, .7, .7, 5, DARK)
            b.box(sx * 73.4, -20, 0, 1.0, 76, .9, LIGHT)                                           # the hand rail
        for k, (dy, w, h, m) in enumerate([(-30, 7, 7, 'runway'), (-22, 5, 5, DARK), (-2, 6, 9, MID)]):
            with b.at((sx * (83 - k), dy, -5), rz=sx * (.18 - .14 * k)):
                with b.flat():
                    b.box(0, 0, 0, w, w, h, m, chamfer=.6)
                    b.box(0, 0, h * .42, w + .25, w + .25, .7, YEL, chamfer=.6)
    with b.flat():
        b.box(0, 30, 58, 172, 9, 8, 'hull_dark', chamfer=1.0)                                       # the lintel
        for x in range(-72, 73, 24): b.box(x, 25, 56.5, 3, 2, 11, BLK, chamfer=.3)
    for x in range(-60, 61, 24):                                                                   # between the ribs
        b.box(x, 25.25, 59.4, 20, .5, .5, 'trim_yellow'); b.box(x, 25.25, 63.6, 20, .5, .5, 'trim_yellow')
    for sx in (-1, 1):                                                                            # two work lamps hanging under it
        b.box(sx * 44, 25, 49, 1.0, 1.0, 9, DARK)
        with b.flat(): b.box(sx * 44, 25, 45, 12, 6, 4.5, BLK, chamfer=1.0)
        b.box(sx * 44, 22, 46.2, 8, .4, 1.6, 'lamp_y')
    # the sill at the camera's feet
    with b.flat():
        b.box(0, -52, -16, 150, 9, 5, 'hull_dark', chamfer=.8)
        for k in range(-9, 10): b.box(k * 8, -52, -11, 3.6, 9.2, .35, YEL if k % 2 else BLK)

def gantry(b):
    """The crane over the platforms: two rails across the opening, a trolley and three idle hooks between the lifts."""
    with b.flat():
        for y in (33.0, 40.0):
            b.box(0, y, 34, 156, 1.6, 2.6, MID, chamfer=.3); b.box(0, y, 36.6, 156, 2.4, .7, DARK)
            b.box(0, y - .9, 34.9, 156, .2, .8, YEL)
        for x in range(-70, 71, 14): b.box(x, 36.5, 34.4, 1.2, 8.6, 1.0, DARK)
        b.box(27, 36.5, 29.5, 11, 11, 4.5, YEL, chamfer=.9)                                        # the trolley's cab
        b.box(27, 36.5, 34, 13, 12, 1.0, BLK)
    b.box(27, 30.8, 30.8, 6, .3, 2.0, 'screen')
    for x, z in ((-32.0, 22.0), (0.0, 26.0), (32.0, 18.0)):
        b.cyl((x, 33, z + 3), (x, 33, 34), .28, .28, 5, LIGHT)
        with b.flat():
            b.box(x, 33, z, 4.2, 3.2, 3.6, YEL, chamfer=.7)
            b.box(x, 33, z + 3.6, 2.4, 2.0, .7, BLK)
        b.box(x, 33, z - 2.2, .7, .7, 2.2, LIGHT); b.box(x + .8, 33, z - 2.2, 2.2, .7, .7, LIGHT)

def lift(x, y, z):
    """One hanging platform, its top at z: the deck, four corner posts, the cables up to the crane, and the freight plate's frame below its front edge."""
    def draw(b):
        hw, hd = PLAT_W / 2, PLAT_D / 2
        with b.flat():
            b.box(x, y, z - 2.0, PLAT_W, PLAT_D, 1.4, BLK, chamfer=1.6)                            # the frame
            b.box(x, y, z - .6, PLAT_W - 2.4, PLAT_D - 2.4, .6, 'deck_plate', top=MID, chamfer=1.2)
            b.box(x, y, z - 2.9, PLAT_W - 6, PLAT_D - 6, .9, DARK, chamfer=1.0)                     # the belly
        for sx in (-1, 1):                                                                         # corner brackets round where the goods sit
            for sy in (-1, 1):
                cx, cy = x + sx * 8.0, y + sy * 6.0
                for ax, ay, lx, ly in ((cx - sx * 1.6, cy, 3.6, .5), (cx, cy - sy * 1.6, .5, 3.6)):
                    quad(b, (ax - lx / 2, ay - ly / 2, z + .02), (ax + lx / 2, ay - ly / 2, z + .02), (ax + lx / 2, ay + ly / 2, z + .02), (ax - lx / 2, ay + ly / 2, z + .02), YEL, (0, 0, 1))
        for sx in (-1, 1):
            for sy in (-1, 1):
                px, py = x + sx * (hw - 1.1), y + sy * (hd - 1.1)
                with b.flat():
                    b.box(px, py, z - 1.0, 2.2, 2.2, 1.4, BLK, chamfer=.4)                          # the post's shoe
                    b.box(px, py, z + .4, 1.1, 1.1, 5.4 if sy > 0 else 2.2, YEL, chamfer=.25)
            px, py = x + sx * (hw - 1.1), y + hd - 1.1                                             # cables from the two back posts only: the goods stay clear
            b.box(px, py, z + 5.8, 1.5, 1.5, .8, DARK)
            b.cyl((px, py, z + 6.6), (px, py, CABLE_TOP), .22, .22, 4, LIGHT)
        yf = y - hd - .2
        for sx in (-1, 1): b.box(x + sx * 6.2, yf + .5, z - 2.6, .7, .7, 1.4, LIGHT)                # the plate's two straps
        with b.flat():
            b.box(x, yf + .4, z - 8.0, 17.0, .9, 5.8, BLK, chamfer=.2)
        for sx in (-1, 1):
            b.box(x + sx * 7.7, yf - .15, z - 5.5, .7, .25, .7, 'lamp_y' if sx > 0 else 'lamp_g')
    return draw

def plate_face(x, y, z):
    def draw(b):
        yf = y - PLAT_D / 2 - .3
        quad(b, (x - 7.0, yf, z - 7.5), (x + 7.0, yf, z - 7.5), (x + 7.0, yf, z - 2.7), (x - 7.0, yf, z - 2.7), YEL, (0, -1, 0))
    return draw

def stars(b):
    rnd = random.Random(12)
    for k in range(110):
        x, z = rnd.uniform(-300, 300), rnd.uniform(-190, 40)
        s = rnd.choice((.7, .9, 1.1, 1.7))
        quad(b, (x - s / 2, 330, z - s / 2), (x + s / 2, 330, z - s / 2), (x + s / 2, 330, z + s / 2), (x - s / 2, 330, z + s / 2), 'trim_glow' if k % 7 == 0 else 'sl_glow', (0, -1, 0))

def build_trade(name='place_trade'):
    root = _root(name)
    _mesh('trade_room', root, bay)
    _mesh('trade_crane', root, gantry, (0, 36.5, 34))
    _mesh('trade_stars', root, stars, (0, 330, 0))
    for n, (x, y, z) in enumerate(PEDS):
        _mesh('trade_lift_%d' % n, root, lift(x, y, z), (x, y, z))
        _mesh('trade_plate_%d' % n, root, plate_face(x, y, z), (x, y - PLAT_D / 2 - .3, z - 5.1))
        _empty('item_%d' % n, root, (x, y, z + .05))
        _empty('light_cool_%d' % n, root, (x, y - 2, z + 12))
    for n, (x, y, z) in enumerate([(-44, 20, 44), (44, 20, 44), (0, 22, 52)]): _empty('light_hall_%d' % n, root, (x, y, z))
    return root

# ---------------------------------------------------------------- the Achievements' wall of shift tags (spec art/specs/place_tags.md)
TAG_WALL, TAG_FACE = 26.0, 21.6                           # y of the wall's face and of the board's
TAGS = {'tall': (13.6, 15.6), 'wide': (19.0, 13.2)}       # a tag's width and height; it hangs TAG_DROP under its hook
TAG_DROP = 2.0

def tags_room(b):
    tiles(b, [(-200, TAG_WALL), (200, TAG_WALL), (200, -90), (-200, -90)], 0, 'runway', BLK, 12.0, (-200, -90, 200, TAG_WALL))
    wall(b, -200, TAG_WALL, 200, TAG_WALL, 150, 2.0, 'furn_dark', ribs=16.0, short=1.0)
    for x in range(-196, 197, 14): quad(b, (x - 5, 4, .03), (x + 5, 4, .03), (x + 5, 5, .03), (x - 5, 5, .03), 'trim_yellow', (0, 0, 1))     # the line nobody parks over

def tags_side(sx):
    """Lockers with helmets on top, a bench in front; its origin at the board's edge on the floor."""
    def draw(b):
        for k in range(4):
            x = sx * (11 + k * 15); top = 52
            with b.flat():
                b.box(x, 19, 0, 14, 13, top, 'furn_dark', chamfer=.5); b.box(x, 12.3, 3, 12, .5, top - 6, 'hull_mid' if k != 2 else 'hull_dark', chamfer=.4)
                for j in range(3): b.box(x, 11.9, top - 11 - j * 2.2, 7, .3, .9, BLK)
                b.box(x + 4.4, 11.8, 24, .9, .8, 5, YEL if k % 2 else LIGHT)
            b.box(x - 4, 11.9, top - 18, 1.0, .3, 1.0, 'lamp_g' if k != 2 else 'lamp_y')
            if k != 1:                                                                          # a helmet: shell, visor, collar
                b.cyl((x, 18, top), (x, 18, top + 1.2), 4.6, 4.6, 12, BLK)
                b.lathe((x, 18, top + 1.2), (x, 18, top + 10.2), [(0, 4.2), (.35, 5.0), (.7, 4.2), (.93, 2.0), (1, .6)], 12, ['hull_light' if k else 'trim_orange'] * 4, cap1='hull_light' if k else 'trim_orange')
                with b.allow_clip(): b.box(x, 14.2, top + 3.4, 6.6, 2.6, 3.6, 'glass_dark', chamfer=.5)
            else: crate(b, x, 18, top, 7)
        with b.flat():
            b.box(sx * 34, -1, 9, 46, 9, 1.6, 'furn_mid', chamfer=.4)
            for x in (16, 52): b.box(sx * x, -1, 0, 2, 7, 9, DARK)
    return draw

def tag_plate(w, h):
    def draw(b):
        with b.flat():
            b.box(0, 0, -TAG_DROP - h, w, 1.2, h, 'paint_1_dark', chamfer=.35)
            b.box(0, -.72, -TAG_DROP - h + .3, w - .6, .24, h - .6, 'paint_1')
    return draw

def tag_clip(b):
    with b.flat():
        b.box(0, -.2, -TAG_DROP - 1.5, 4.4, 1.9, 2.4, 'paint_2', chamfer=.3); b.box(0, -1.3, -TAG_DROP - .9, 3.0, .3, .5, BLK)
        for x in (-.9, .9): b.box(x, 0, -TAG_DROP + .9, .5, .5, 1.5, 'paint_2')
        b.box(0, 0, -.1, 2.3, .5, .5, 'paint_2')

def tag_slot(w, h):
    """The empty place: a black recess in a thin steel frame; its origin is the tag's, its back on the board."""
    def draw(b):
        z = -TAG_DROP - h; y = TAG_FACE - TAG_HANG
        with b.flat():
            b.box(0, y - .15, z, w, .3, h, BLK)
            for sx in (-1, 1): b.box(sx * (w / 2 + .25), y - .35, z - .5, .5, .7, h + 1, MID)
            for zz in (z - .5, z + h): b.box(0, y - .35, zz, w, .7, .5, MID)
    return draw

TAG_HANG = 17.6                                           # y where the tags hang, in front of the board
def tag_hook(b):
    b.cyl((0, TAG_FACE - TAG_HANG - 1.2, .35), (0, -1.6, .35), .42, .42, 8, YEL)
    b.box(0, -1.75, .1, .9, .5, 1.5, YEL)

def build_tags(name='place_tags'):
    root = _root(name)
    _mesh('tags_room', root, tags_room)
    for n, sx in enumerate((-1, 1)): _mesh('tags_side_%d' % n, root, tags_side(sx), (0, 0, 0))
    def flat(m, w, d, h, **k):
        def draw(b):
            with b.flat(): b.box(0, 0, 0, w, d, h, m, **k)
        return draw
    _mesh('board_panel', root, flat('hull_dark', 10, 2, 10))
    def beam(b):
        with b.flat(): b.box(0, 0, 0, 10, 4.6, 4.6, YEL); b.box(0, -.1, -1.2, 10, 3.4, 1.2, BLK)
    _mesh('board_beam', root, beam)
    def rail(b):
        with b.flat(): b.box(0, 0, 0, 10, 1.6, 1.5, LIGHT); b.box(0, .5, -.7, 10, 1.0, .7, BLK)
    _mesh('board_rail', root, rail)
    _mesh('tag_hook', root, tag_hook); _mesh('tag_clip', root, tag_clip)
    for k, (w, h) in TAGS.items(): _mesh('tag_' + k, root, tag_plate(w, h)); _mesh('slot_' + k, root, tag_slot(w, h))
    for n, o in enumerate(o for o in root.children if not o.name.startswith('tags_')): o.location = ((n - 4) * 26 * K, -50 * K, 30 * K)      # the single pieces side by side on the empty floor: the game copies and places them
    for n, sx in enumerate((-1, 1)): bpy.data.objects['tags_side_%d' % n].location.x = sx * 75 * K
    for n, x in enumerate((-62, 0, 62)): _empty('light_hall_%d' % n, root, (x, -26, 74))
    return root

# ---------------------------------------------------------------- robots
ARM = {'base': (0, 0, 0), 'upper': (0, 0, 5.2), 'fore': (0, 3.4, 14.2), 'tool': (0, 11.6, 16.8)}

def arm_base(b):
    b.cyl((0, 0, 0), (0, 0, .8), 3.6, 3.6, 12, BLK)
    for k in range(12):
        a = 2 * pi * k / 12; b.box(3.3 * math.cos(a), 3.3 * math.sin(a), .8, .5, .5, .3, STEEL)
    b.cyl((0, 0, .8), (0, 0, 1.4), 3.2, 3.2, 12, YEL)
    b.cyl((0, 0, 1.4), (0, 0, 3.0), 2.4, 2.1, 12, YEL)                                          # turret
    b.box(0, 0, 3.0, 4.4, 3.4, .35, DARK, chamfer=.1)

def arm_upper(b):
    x, y, z = ARM['upper']
    b.cyl((x - 2.4, y, z), (x + 2.4, y, z), 1.8, 1.8, 12, DARK)                                 # shoulder drum
    fx, fy, fz = ARM['fore']
    L = math.hypot(fy - y, fz - z); a = math.atan2(fz - z, fy - y)
    with b.at((x, y, z), rx=a):
        b.box(0, L / 2, -1.3, 2.6, L, 2.6, YEL, chamfer=.3)
        b.box(0, L / 2, 1.3, 1.6, L * .7, .3, BLK)
    b.cyl((x + 1.8, y + 1.2, z - 1.5), (x + 1.6, fy - 1.2, fz - 1.5), .4, .4, 6, STEEL)          # ram

def arm_fore(b):
    x, y, z = ARM['fore']
    b.cyl((x - 1.8, y, z), (x + 1.8, y, z), 1.5, 1.5, 12, DARK)                                 # elbow drum
    tx, ty, tz = ARM['tool']
    L = math.hypot(ty - y, tz - z); a = math.atan2(tz - z, ty - y)
    with b.at((x, y, z), rx=a):
        b.box(0, L / 2, -1.0, 2.0, L, 2.0, YEL, chamfer=.25)
        for k in range(3): b.box(0, 1.6 + k * 2.4, 1.0, 2.05, .4, .1, BLK)
    b.cyl((x - 1.3, y + 1, z + 1.2), (x - 1.2, ty - 1.4, tz + 1.0), .3, .3, 6, STEEL)

def arm_tool(b):
    x, y, z = ARM['tool']
    b.cyl((x - 1.2, y, z), (x + 1.2, y, z), 1.1, 1.1, 10, DARK)                                 # wrist
    b.box(x, y + 1.6, z - 1.0, 1.8, 2.6, 2.0, YEL, chamfer=.2)
    b.cyl((x, y + 2.9, z - .2), (x, y + 4.6, z - 1.8), .45, .18, 8, STEEL)                       # the nozzle
    b.box(x, y + 4.9, z - 2.3, .3, .3, .3, 'light_orange')
    b.box(x + 1.0, y + 2.4, z + .2, .5, .6, .5, 'lamp')                                          # work lamp

def build_arm(name='robot_arm'):
    root = _root(name)
    _mesh('robot_arm_base', root, arm_base, ARM['base'])
    _mesh('robot_arm_upper', root, arm_upper, ARM['upper'])
    _mesh('robot_arm_fore', root, arm_fore, ARM['fore'])
    _mesh('robot_arm_tool', root, arm_tool, ARM['tool'])
    tx, ty, tz = ARM['tool']
    _empty('light_lamp_0', root, (tx + 1.0, ty + 2.4, tz + .9))
    _empty('weld', root, (tx, ty + 5.0, tz - 2.2))
    return root

def drone(b):
    with b.flat():
        b.prism(hexpts(1.6, rot=0), .6, 1.4, YEL, top=YEL)
        b.prism(hexpts(1.2, rot=0), 1.4, 1.7, DARK)
    b.prism(hexpts(1.65, rot=0), .3, .6, DARK)
    for k in range(4):                                                                         # four ducted fans on struts
        a = pi / 4 + k * pi / 2; fx, fy = 2.4 * math.cos(a), 2.4 * math.sin(a)
        b.box(fx * .55, fy * .55, .9, .4 + abs(fx) * .3, .4 + abs(fy) * .3, .3, DARK)
        b.ring(ring_pts(1.0, 12, fx, fy), ring_pts(.8, 12, fx, fy), .7, 1.3, BLK, top=YEL)
        b.prism(ring_pts(.25, 8, fx, fy), .8, 1.1, STEEL)
        for j in range(3):
            c = j * 2 * pi / 3 + k
            b.box(fx + .45 * math.cos(c), fy + .45 * math.sin(c), .95, .7 * abs(math.cos(c)) + .25, .7 * abs(math.sin(c)) + .25, .08, MID)
    b.box(0, -1.55, .8, .9, .3, .5, BLK); b.box(0, -1.7, .9, .5, .1, .3, 'light_blue')        # sensor eye (front = -y)
    b.box(0, .2, 1.7, .5, .5, .3, 'light_orange')                                                # top lamp
    b.cyl((0, -.6, .3), (0, -1.6, -.4), .15, .15, 6, STEEL); b.cyl((0, -1.6, -.4), (0, -2.2, -.2), .12, .08, 6, STEEL)   # folded welding arm

def build_drone(name='robot_drone'):
    root = _root(name)
    _mesh('robot_drone_body', root, drone)
    _empty('light_lamp_0', root, (0, .2, 2.1))
    _empty('weld', root, (0, -2.3, -.2))
    return root

# ---------------------------------------------------------------- table_holo: the Missions screen's projector table (spec art/specs/table_holo.md), front = -y
def arc_seg(r0, r1, a0, a1, n=3):
    """An outline between two radii and two angles (degrees), counter-clockwise."""
    A = [math.radians(a0 + (a1 - a0) * k / n) for k in range(n + 1)]
    return [(r1 * math.cos(a), r1 * math.sin(a)) for a in A] + [(r0 * math.cos(a), r0 * math.sin(a)) for a in reversed(A)]

def table_room(b):
    with b.flat():
        b.prism(ring_pts(8.5, 36), -.3, 0, DARK, top='deck')
        b.ring(ring_pts(8.5, 36), ring_pts(8.2, 36), 0, .06, BLK)
    b.ring(ring_pts(6.6, 36), ring_pts(6.52, 36), 0, .02, 'trim_glow')                          # one thin light line in the floor
    for k in range(24):                                                                        # the grating: bars from the table's foot to the floor's edge
        a = 2 * pi * k / 24; c, s = math.cos(a), math.sin(a)
        p = lambda r, w: (r * c - w * s, r * s + w * c, .012)
        quad(b, p(6.7, -.05), p(8.1, -.05), p(8.1, .05), p(6.7, .05), BLK, (0, 0, 1))

def table_body(b):
    for k in range(4):                                                                         # four feet
        with b.at(rz=pi / 4 + k * pi / 2):
            b.box(3.7, 0, 0, 1.5, 1.1, .2, BLK, chamfer=.05)
            b.box(3.5, 0, .2, 1.0, .8, .25, MID, chamfer=.05)
            b.box(4.12, 0, .3, .1, .5, .16, YEL)
    with b.flat():
        b.prism(ring_pts(4.2, 24), .45, .7, BLK)                                               # the well's floor
        b.ring(ring_pts(4.75, 24), ring_pts(4.1, 24), .55, 1.0, DARK)
    b.ring(ring_pts(4.78, 24), ring_pts(4.7, 24), .74, .8, 'trim_glow')                          # a light line under the rim
    b.prism(ring_pts(1.0, 16), .7, .82, DARK); b.prism(ring_pts(.62, 16), .82, .86, 'light_blue')  # the main lens
    for k in range(12):                                                                        # twelve small lenses in the well
        a = 2 * pi * k / 12
        b.prism(ring_pts(.24, 8, 3.1 * math.cos(a), 3.1 * math.sin(a)), .7, .8, MID); b.prism(ring_pts(.12, 8, 3.1 * math.cos(a), 3.1 * math.sin(a)), .8, .83, 'light_blue')
    for k in range(12):                                                                        # the rim: twelve console segments with gaps
        a0 = k * 30 - 90 - 14; a1 = a0 + 28
        with b.flat():
            b.prism(arc_seg(4.15, 5.0, a0, a1), 1.0, 1.3, MID if k % 3 else DARK, top=DARK)
        b.prism(arc_seg(4.15, 4.24, a0 + 1, a1 - 1), 1.3, 1.34, 'trim_glow')
        with b.at(rz=math.radians(a0 + 14)):                                                   # keys on the top, every segment its own set
            for j in range(5):
                if (k * 5 + j * 3) % 7 < 2: continue
                b.box(4.62, -.8 + j * .4, 1.3, .3, .26, .05, (STEEL, BLK, STEEL, 'lamp_y' if k % 4 == 1 else BLK, STEEL)[j])
            if k % 2 == 0: b.box(5.02, 0, 1.05, .06, 1.2, .14, BLK)

def build_table(name='table_holo'):
    root = _root(name)
    _mesh('table_room', root, table_room)
    _mesh('table_body', root, table_body)
    _empty('holo', root, (0, 0, 1.42))
    _empty('light_cool_0', root, (0, 0, 2.4))
    for n, x in enumerate((-4.6, 4.6)): _empty('light_hall_%d' % n, root, (x, 4.6, 3.4))
    return root

# ---------------------------------------------------------------- picture poses (never exported): the rooms in use
MODELS_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'game', 'Assets', '_Game', 'Art', 'Models')

def _glb(path, at, rz=0.0):
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.context.scene.objects if o not in before]
    r = bpy.data.objects.new('pose_' + os.path.basename(path), None); bpy.context.scene.collection.objects.link(r)
    for o in new:
        if o.parent is None: o.parent = r
    r.matrix_world = at.matrix_world.copy(); r.rotation_euler = (0, 0, rz)
    return r

def _robot(mid, at, rz):
    import catalog
    r = catalog.build(mid); r.matrix_world = at.matrix_world.copy(); r.rotation_euler = (0, 0, rz)

def pose_garage(root):
    kids = {o.name: o for o in root.children}
    _glb(os.path.join(MODELS_DIR, 'Ships', 'mids.glb'), kids['ship_dock'], -.6)
    for n in range(2):
        a = kids['robot_arm_%d' % n]; _robot('robot_arm', a, math.atan2(-a.location.y, -a.location.x) - pi / 2)
    for n in range(2): _robot('robot_drone', kids['robot_drone_%d' % n], n * 2.0)

def pose_trade(root):
    kids = {o.name: o for o in root.children}
    mods = ['module_cargo_2x2', 'module_shield_1x2', 'module_generator_1x1', 'module_repair_1x1', 'module_shield_2x2', 'module_generator_1x2', 'module_cargo_1x2', 'module_pickup_1x1']
    for n, m in enumerate(mods): _glb(os.path.join(MODELS_DIR, 'Gear', m + '.glb'), kids['item_%d' % n], .5)

def pose_tags(root):
    """The wall as the game puts it together: nine tall places in three rows, every third with its tag."""
    kids = {o.name: o for o in root.children}; made = []
    def put(name, x, y, z, sx=1, sz=1, tilt=0.0):
        o = kids[name].copy(); bpy.context.scene.collection.objects.link(o); o.parent = root; o.location = (x * K, y * K, z * K); o.scale = (sx, 1, sz); o.rotation_euler = (0, tilt, 0); made.append(o)
    W, z0 = 156.0, 12.0
    put('board_panel', 0, TAG_FACE + 1, z0, W / 10, 8.6); put('board_beam', 0, TAG_FACE - .4, z0 + 86, W / 10)
    for n, sx in enumerate((-1, 1)): kids['tags_side_%d' % n].location.x = sx * (W / 2 + 4) * K
    for q in range(3):
        z = z0 + 78 - q * 26; put('board_rail', 0, TAG_FACE - .8, z + 1.4, (W - 6) / 10)
        for c in range(9):
            x = (c - 4) * 16.4; put('tag_hook', x, TAG_HANG, z); put('slot_tall', x, TAG_HANG, z)
            if (c + q) % 3 == 0:
                for n in ('tag_tall', 'tag_clip'): put(n, x, TAG_HANG, z, tilt=.05 * (-1) ** c)
    for n in ('board_panel', 'board_beam', 'board_rail', 'tag_hook', 'tag_clip', 'tag_tall', 'tag_wide', 'slot_tall', 'slot_wide'): kids[n].hide_render = True

register('place_garage', 'place', build_garage, pose=pose_garage)
register('place_trade', 'place', build_trade, pose=pose_trade)
register('place_tags', 'place', build_tags, pose=pose_tags)
register('robot_arm', 'robot', build_arm)
register('robot_drone', 'robot', build_drone)
register('table_holo', 'table', build_table)
