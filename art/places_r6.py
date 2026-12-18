# Proposals round 6 (board: proposals-r6): 20 Garage rooms and 20 Trade places, built by code for the user to pick from. Pictures only:
# never exported, never in the game. The picked ones become real models (card place-models), spec first.
# blender -b --factory-startup -P art/places_r6.py -- <garage|trade> <1..20 | all | n,n,...> [out dir, default design/renders/r6/<kind>]
# UNITS ARE METRES (1 unit = 1 m). The game's ships come from their .glb (cells) scaled by the cell (7.27 m).
# The picture: from the front right and above (the Garage camera the user asked for, 2026-12-18), lit by lamps in the room (the user asked for
# lamps and deferred light, 2026-12-18), so these renders use Blender's own lit materials, not kit.studio's lamp-less game look.
import os, sys, math, random
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from kit import B

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
MODELS = os.path.join(ROOT, 'game', 'Assets', '_Game', 'Art', 'Models')
CELL = 7.27
AZ = 38.0          # the camera's turn from +y toward +x (degrees): the picture is from the front right
pi = math.pi

# ---------------------------------------------------------------- materials: role -> (palette colour, glow, metal, roughness, alpha)
BASE = {
    'floor': ('iron', 0, .3, .55), 'floor2': ('hull', 0, .2, .6), 'floor_gloss': ('black', 0, .2, .08), 'seam': ('black', 0, 0, .9),
    'wall': ('hull', 0, .1, .8), 'wall2': ('plate', 0, .1, .75), 'wall_dk': ('ink', 0, .1, .8), 'panel': ('plate', 0, .2, .6),
    'beam': ('iron', 0, .6, .4), 'steel': ('steel', 0, .8, .3), 'metal': ('metal', 0, .7, .35), 'dark': ('ink', 0, .3, .5),
    'hazard': ('yellow', 0, 0, .6), 'hazard_k': ('black', 0, 0, .6), 'line_y': ('yellow', .6, 0, .6), 'line_w': ('pale', .3, 0, .6),
    'line_c': ('cyan', 2.0), 'line_o': ('amber', 2.0), 'line_r': ('red', 2.0), 'line_g': ('green', 2.0),
    'paint_o': ('rust', 0, .1, .5), 'paint_t': ('teal', 0, .1, .5), 'paint_n': ('navy', 0, .1, .5), 'paint_y': ('yellow', 0, .1, .5),
    'paint_m': ('moss', 0, .1, .5), 'paint_r': ('rust_dark', 0, .1, .5), 'paint_s': ('sand', 0, .1, .6), 'paint_v': ('violet_light', 0, .1, .5),
    'wood': ('umber', 0, 0, .6), 'cloth': ('ocean', 0, 0, .95), 'cloth2': ('rust_dark', 0, 0, .95), 'rubber': ('black', 0, 0, .9),
    'glass': ('frost', 0, 0, .04, .15), 'field': ('cyan', .25, 0, .1, .05), 'holo': ('cyan', 2.5, 0, .2, .35), 'holo_o': ('amber', 2.5, 0, .2, .35),
    'screen_bg': ('navy', .6, 0, .3), 'screen_k': ('ink', .15, 0, .3), 'scr_c': ('cyan', 3.0), 'scr_g': ('green', 3.0), 'scr_r': ('red', 3.0),
    'scr_a': ('amber', 3.0), 'scr_w': ('pale', 2.2), 'scr_dim': ('ocean', 1.4),
    'lamp': ('white', 12), 'lamp_w': ('warm', 10), 'lamp_c': ('cyan', 8), 'lamp_a': ('amber', 8), 'lamp_r': ('red', 8), 'spark': ('amber', 30),
    'vest': ('rust', 0, 0, .8), 'suit': ('plate', 0, 0, .8), 'suit2': ('ocean', 0, 0, .8), 'skin': ('dune', 0, 0, .7), 'helm': ('pale', 0, .1, .4),
    'ore_i': ('rust', 0, .3, .6), 'ore_c': ('rust_dark', .1, .5, .4), 'ore_t': ('teal', .2, .3, .4), 'ore_v': ('lilac', 1.2, .1, .3),
    'ore_g': ('green', .8, .1, .3), 'ore_b': ('frost', .8, .1, .3), 'molten': ('amber', 14), 'space': ('black', 0, 0, 1),
    'planet': ('ocean', .25, 0, .8), 'star': ('white', 20),
    'wall_w': ('pale', 0, .1, .7), 'floor_w': ('steel', 0, .2, .5), 'paint_rw': ('rust', 0, .2, .7), 'floor_r': ('umber', 0, .2, .6),
}
# A colour scheme per room (wall, trim, floor, glow strip, lamp colour, floor paint): the rooms must not all be the same grey box.
SCHEMES = {
    'grey':  ('wall', 'beam', 'floor', 'line_o', 'white', 'line_y'),
    'rust':  ('paint_rw', 'beam', 'floor_r', 'line_y', 'warm', 'line_y'),
    'clean': ('wall_w', 'steel', 'floor_w', 'line_c', 'frost', 'line_c'),
    'navy':  ('paint_n', 'dark', 'floor2', 'line_c', 'frost', 'line_c'),
    'teal':  ('paint_t', 'beam', 'floor', 'line_g', 'white', 'line_w'),
    'black': ('wall_dk', 'dark', 'floor2', 'line_r', 'warm', 'line_r'),
}

def make_mats():
    for role, v in BASE.items():
        v = list(v) + [0, 0, .7, 1][len(v) - 1:]
        kit.mat(role, kit.PALETTE[v[0]], emit=v[1], metal=v[2], rough=v[3], alpha=v[4])
        if v[4] < 1:
            m = kit.MATS[role]
            m.surface_render_method = 'BLENDED' if role in ('field', 'holo', 'holo_o', 'glass') else 'DITHERED'
            m.use_backface_culling = False

# ---------------------------------------------------------------- the scene parts every room uses
class Ctx:
    def __init__(s, kind, n, seed=1):
        s.kind, s.n = kind, n
        s.b = B()
        s.rnd = random.Random(seed * 101 + n)
        s.lights = []          # (kind, location, energy, colour role, size, rotation or None)
        s.texts = []           # (text, location, rotation, size, material role, align)
        s.ships = []           # (file, location, rz, scale, ghost material or None)
        s.glbs = []            # (path, location, rz, scale)
        s.target = Vector((0, 0, 8))
        s.frame = []           # points the camera must see
        s.az, s.el, s.fov = AZ, 42.0, 38.0
        s.exposure = 0.6
        s.world = .08          # ambient light from the world
        s.title, s.idea = '', ''
        s.scheme = SCHEMES['grey']
        s.room = None          # (x0, y0, W, D, H) of the main room, for the painted marks
        s.pull = 1.0           # <1 moves the camera in after the fit (crops the empty front floor)
        s.marks = True         # a bay number on the floor and the owner's name on the back wall

def light(c, kind, p, e, col='white', size=4.0, rot=None):
    c.lights.append((kind, p, e, col, size, rot))

def text(c, s, p, face='+x', size=1.0, m='scr_w', align='CENTER'):
    c.texts.append((s, p, face, size, m, align))

def ship(c, name, p=(0, 0, 0), rz=0.0, scale=CELL, ghost=None):
    c.ships.append((os.path.join(MODELS, 'Ships', name + '.glb'), p, rz, scale, ghost))

def glb(c, rel, p, rz=0.0, scale=1.0):
    c.glbs.append((os.path.join(MODELS, rel), p, rz, scale))

def basis(face):
    """A wall's normal and the viewer's right on it."""
    n = Vector({'+x': (1, 0, 0), '-x': (-1, 0, 0), '+y': (0, 1, 0), '-y': (0, -1, 0)}[face])
    r = (-n).cross(Vector((0, 0, 1)))
    return n, r

def quad(b, c, r, u, w, h, m, n):
    c = Vector(c)
    pts = [c - r * w / 2 - u * h / 2, c + r * w / 2 - u * h / 2, c + r * w / 2 + u * h / 2, c - r * w / 2 + u * h / 2]
    b.decal([tuple(p) for p in pts], m, tuple(n))

def floor(c, W, D, m=None, tile=6.0, x0=None, y0=None, z=0.0):
    b = c.b
    m = m or c.scheme[2]
    x0 = -W / 2 if x0 is None else x0; y0 = -D / 2 if y0 is None else y0
    b.box(x0 + W / 2, y0 + D / 2, z - .5, W, D, .5, m)
    for k in range(1, int(W / tile)):
        quad(b, (x0 + k * tile, y0 + D / 2, z + .01), Vector((0, 1, 0)), Vector((1, 0, 0)), D, .06, 'seam', (0, 0, 1))
    for k in range(1, int(D / tile)):
        quad(b, (x0 + W / 2, y0 + k * tile, z + .01), Vector((1, 0, 0)), Vector((0, 1, 0)), W, .06, 'seam', (0, 0, 1))

def walls(c, W, D, H, m=None, ribs=8.0, x0=None, y0=None, left=True, back=True, trim=None, glow=None):
    """The two walls the camera looks at: the back (-y) and the left (-x), with ribs and a top beam."""
    b = c.b
    x0 = -W / 2 if x0 is None else x0; y0 = -D / 2 if y0 is None else y0
    m, trim, glow = m or c.scheme[0], trim or c.scheme[1], glow or c.scheme[3]
    if c.room is None: c.room = (x0, y0, W, D, H)
    if back:
        b.box(x0 + W / 2, y0 - .6, 0, W + 1.2, 1.2, H, m)
        for k in range(int(W / ribs) + 1):
            b.box(x0 + k * W / int(W / ribs), y0 + .3, 0, .8, .6, H, trim)
        b.box(x0 + W / 2, y0 + .5, H - 1.2, W, 1.0, 1.2, trim)
    if left:
        b.box(x0 - .6, y0 + D / 2, 0, 1.2, D, H, m)
        for k in range(int(D / ribs) + 1):
            b.box(x0 + .3, y0 + k * D / int(D / ribs), 0, .6, .8, H, trim)
        b.box(x0 + .5, y0 + D / 2, H - 1.2, 1.0, D, 1.2, trim)
    if glow:
        if back: b.box(x0 + W / 2, y0 + .02, H * .12, W, .08, .25, glow)
        if left: b.box(x0 + .02, y0 + D / 2, H * .12, .08, D, .25, glow)

def stripes(c, cx, cy, sx, sy, n=8, z=.02, along='x'):
    """Yellow and black hazard stripes on the floor."""
    b = c.b
    b.box(cx, cy, z - .02, sx, sy, .02, 'hazard_k')
    L = sx if along == 'x' else sy
    w = L / n
    for i in range(n):
        if along == 'x':
            x = cx - sx / 2 + w * (i + .5)
            b.prism([(x - w * .25 - sy * .3, cy - sy / 2), (x + w * .25 - sy * .3, cy - sy / 2), (x + w * .25 + sy * .3, cy + sy / 2), (x - w * .25 + sy * .3, cy + sy / 2)], z, z + .01, 'hazard')
        else:
            y = cy - sy / 2 + w * (i + .5)
            b.prism([(cx - sx / 2, y - w * .25 - sx * .3), (cx + sx / 2, y - w * .25 + sx * .3), (cx + sx / 2, y + w * .25 + sx * .3), (cx - sx / 2, y + w * .25 - sx * .3)], z, z + .01, 'hazard')

def ring_line(c, cx, cy, r, w, m, z=.03, n=64):
    o = [(cx + (r + w / 2) * math.cos(2 * pi * i / n), cy + (r + w / 2) * math.sin(2 * pi * i / n)) for i in range(n)]
    i_ = [(cx + (r - w / 2) * math.cos(2 * pi * i / n), cy + (r - w / 2) * math.sin(2 * pi * i / n)) for i in range(n)]
    c.b.ring(o, i_, z - .01, z, m)

def person(c, x, y, rz=0.0, m='vest', s=1.0):
    b = c.b
    with b.at((x, y, 0), rz=rz, scale=s):
        b.box(-.12, 0, 0, .16, .22, .85, 'suit'); b.box(.12, 0, 0, .16, .22, .85, 'suit')
        b.box(0, 0, .85, .5, .28, .65, m, chamfer=.05)
        b.box(-.32, 0, .9, .12, .14, .58, m); b.box(.32, 0, .9, .12, .14, .58, m)
        b.cyl((0, 0, 1.52), (0, 0, 1.82), .13, .12, 8, 'helm')

def crate(c, x, y, z=0.0, s=1.2, m='paint_o', rz=0.0):
    b = c.b
    with b.at((x, y, z), rz=rz):
        b.box(0, 0, 0, s, s, s, m, chamfer=s * .05)
        b.box(0, 0, s * .45, s * 1.02, s * 1.02, s * .1, 'beam')

def container(c, x, y, z=0.0, rz=0.0, m='paint_o', L=12.2):
    b = c.b
    with b.at((x, y, z), rz=rz):
        b.box(0, 0, 0, L, 2.44, 2.6, m)
        for k in range(1, 12): b.box(-L / 2 + k * L / 12, 1.23, .15, .14, .06, 2.3, m)
        for k in range(1, 12): b.box(-L / 2 + k * L / 12, -1.23, .15, .14, .06, 2.3, m)
        b.box(0, 0, 2.55, L + .1, 2.5, .08, 'beam')
        for sx in (-1, 1):
            for sy in (-1, 1): b.box(sx * (L / 2 - .15), sy * 1.07, 0, .3, .3, 2.65, 'beam')

def lamp_bar(c, x, y, z, L=6.0, along='x', m='lamp', e=4000, col=None):
    col = col or c.scheme[4]
    b = c.b
    light(c, 'AREA', (x, y, z - .3), e * (10 if c.kind == 'trade' else 2.5), col, (L, .6) if along == 'x' else (.6, L))

def spot(c, p, aim, e=60000, col='white', angle=40):
    d = (Vector(aim) - Vector(p)).normalized()
    c.lights.append(('SPOT', p, e, col, angle, d.to_track_quat('-Z', 'Y').to_euler()))
    c.b.cyl(tuple(Vector(p) - d * 1.6), tuple(Vector(p) - d * .25), .35, .5, 10, 'dark', cap1='lamp' if col == 'white' else 'lamp_w')   # the lamp's can, behind the light (a light inside it would light nothing)

def gantry(c, x0, x1, y0, y1, z, at=.5):
    """An overhead crane: two rails along x, a bridge across them, a trolley and its hook."""
    b = c.b
    b.box((x0 + x1) / 2, y0, z, x1 - x0, 1.0, 1.4, 'beam')
    bx = x0 + (x1 - x0) * at
    b.box(bx, (y0 + y1) / 2, z + .4, 2.0, y1 - y0 + 1, 2.0, 'paint_y')
    stripes(c, bx, y0 + 2, 2.2, 1.0, 4, z=z + 2.42, along='x')
    b.box(bx, (y0 + y1) / 2 + 3, z - 1.4, 3.0, 3.0, 1.8, 'paint_y')
    b.cyl((bx, (y0 + y1) / 2 + 3, z - 1.4), (bx, (y0 + y1) / 2 + 3, z - 9), .08, .08, 6, 'steel')
    b.box(bx, (y0 + y1) / 2 + 3, z - 10.2, 1.4, .6, 1.2, 'paint_y')

def robot_arm(c, x, y, rz=0.0, reach=6.0, m='paint_o', up=.6, s=1.0):
    b = c.b
    with b.at((x, y, 0), rz=rz, scale=s):
        b.cyl((0, 0, 0), (0, 0, .8), 1.4, 1.2, 14, 'dark')
        b.cyl((0, 0, .8), (0, 0, 1.6), .9, .9, 12, m)
        e = Vector((0, reach * .45 * math.cos(up), 1.6 + reach * .45 * math.sin(up)))
        b.cyl((0, 0, 1.6), tuple(e), .45, .38, 10, m)
        w = e + Vector((0, reach * .5, -reach * .12))
        b.cyl(tuple(e), tuple(w), .34, .26, 10, m)
        b.cyl(tuple(e + Vector((-.5, 0, 0))), tuple(e + Vector((.5, 0, 0))), .5, .5, 10, 'dark')
        b.cyl(tuple(w), tuple(w + Vector((0, .5, -.6))), .2, .12, 8, 'steel')
        b.box(w.x, w.y + .5, w.z - 1.0, .16, .16, .4, 'lamp_a')

def pad(c, x, y, r=18.0, m='floor2', rim='line_c', h=.4, hexa=False):
    b = c.b
    n = 6 if hexa else 48
    pts = [(x + r * math.cos(2 * pi * i / n + (pi / 6 if hexa else 0)), y + r * math.sin(2 * pi * i / n + (pi / 6 if hexa else 0))) for i in range(n)]
    b.prism(pts, 0, h, m, top=m)
    inner = [(x + (r - .6) * math.cos(2 * pi * i / n + (pi / 6 if hexa else 0)), y + (r - .6) * math.sin(2 * pi * i / n + (pi / 6 if hexa else 0))) for i in range(n)]
    b.ring(pts, inner, h, h + .05, rim)

def screen(c, p, w, h, face='+x', kind='compare', frame='dark', m_bg='screen_bg', stand=False):
    """A big wall screen: a frame, a lit face and what it shows, drawn as geometry. kind: compare (the focused ship's stats against the
    current ship's: grey bar = current, green longer / red shorter = the focused one), ship (an outline of the hull with call-outs),
    prices (rows of trade prices with up and down marks), map (rings and dots), blank."""
    b = c.b
    n, r = basis(face)
    u = Vector((0, 0, 1))
    P = Vector(p)
    with b.at((0, 0, 0)):
        b.box(*(P - n * .35).xy, P.z - h / 2 - .3, *((abs(r.x) * (w + .6) + abs(n.x) * .5, abs(r.y) * (w + .6) + abs(n.y) * .5)), h + .6, frame)
    quad(b, P + n * .02, r, u, w, h, m_bg, n)
    c.frame += [P + r * w / 2 + u * h / 2, P - r * w / 2 - u * h / 2]
    if stand:
        b.box(*(P - n * .35).xy, 0, .4 + abs(r.x) * .4, .4 + abs(r.y) * .4, P.z - h / 2, 'beam')
    def at(x, y): return P + n * .05 + r * (x * w / 2) + u * (y * h / 2)
    def bar(x0, x1, y, t, m):
        quad(b, at((x0 + x1) / 2, y), r, u, (x1 - x0) * w / 2, t * h / 2, m, n)
    if kind == 'compare':
        bar(-.92, .92, .82, .1, 'scr_dim')
        rows = [(.55, .72), (.4, .62), (.8, .66), (.5, .3), (.6, .75)]
        for k, (cur, foc) in enumerate(rows):
            y = .5 - k * .33
            bar(-.9, -.55, y, .1, 'scr_w')
            bar(-.45, -.45 + 1.3 * cur, y + .06, .07, 'scr_dim')
            bar(-.45, -.45 + 1.3 * foc, y - .06, .07, 'scr_g' if foc >= cur else 'scr_r')
    elif kind == 'ship':
        pts = [(0, .8), (.35, .35), (.35, -.55), (.15, -.8), (-.15, -.8), (-.35, -.55), (-.35, .35)]
        for (x0, y0), (x1, y1) in zip(pts, pts[1:] + pts[:1]):
            a, z = at(x0 * .7, y0), at(x1 * .7, y1)
            d = (z - a); L = d.length
            if L < 1e-4: continue
            rr = d.normalized(); uu = n.cross(rr)
            quad(b, (a + z) / 2, rr, uu, L, h * .025, 'scr_c', n)
        for k, (x, y) in enumerate(((.55, .5), (.62, 0), (.55, -.5))):
            bar(x, x + .32, y, .06, 'scr_a'); bar(.25, x, y, .015, 'scr_c')
        bar(-.92, -.5, .85, .08, 'scr_w')
    elif kind == 'prices':
        for k in range(7):
            y = .78 - k * .25
            bar(-.92, -.3, y, .1, 'scr_w')
            bar(-.2, .4, y, .1, 'scr_a')
            up = (k * 7 + c.n) % 3
            bar(.55, .9, y, .1, 'scr_g' if up else 'scr_r')
    elif kind == 'map':
        for k in range(4):
            ring = [(math.cos(2 * pi * i / 40) * (.2 + .2 * k), math.sin(2 * pi * i / 40) * (.2 + .2 * k) * w / h * .55) for i in range(40)]
            for (x0, y0), (x1, y1) in zip(ring, ring[1:] + ring[:1]):
                a, z = at(x0, y0), at(x1, y1); d = z - a
                quad(b, (a + z) / 2, d.normalized(), n.cross(d.normalized()), d.length, h * .012, 'scr_dim', n)
        for k in range(9):
            bar(-.7 + .17 * k, -.66 + .17 * k, math.sin(k * 1.7) * .5, .06, 'scr_a' if k % 3 else 'scr_c')

def railing(c, x0, y0, x1, y1, z=0.0, h=1.1, m='paint_y'):
    b = c.b
    a, e = Vector((x0, y0, z)), Vector((x1, y1, z))
    L = (e - a).length
    k = max(1, int(L / 2.5))
    for i in range(k + 1):
        p = a + (e - a) * i / k
        b.cyl(tuple(p), tuple(p + Vector((0, 0, h))), .05, .05, 6, m)
    b.cyl(tuple(a + Vector((0, 0, h))), tuple(e + Vector((0, 0, h))), .06, .06, 6, m)
    b.cyl(tuple(a + Vector((0, 0, h * .5))), tuple(e + Vector((0, 0, h * .5))), .04, .04, 6, m)

def scaffold(c, x0, y0, x1, y1, h, step=4.0, deck=None):
    b = c.b
    nx, ny, nz = max(1, int((x1 - x0) / step)), max(1, int((y1 - y0) / step)), max(1, int(h / step))
    for i in range(nx + 1):
        for j in range(ny + 1):
            x, y = x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny
            if 0 < i < nx and 0 < j < ny: continue
            b.cyl((x, y, 0), (x, y, h), .1, .1, 6, 'steel')
    for k in range(1, nz + 1):
        z = h * k / nz
        for (a, e) in (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))):
            b.cyl((*a, z), (*e, z), .08, .08, 6, 'steel')
        if deck and k in deck:
            b.box((x0 + x1) / 2, y0, z - .1, x1 - x0, 1.6, .1, 'panel'); b.box(x0, (y0 + y1) / 2, z - .1, 1.6, y1 - y0, .1, 'panel')

def stars(c, x0, x1, z0, z1, y, n=160):
    """Points of light behind an open door or a window (on a plane at y, facing +y)."""
    b = c.b
    for k in range(n):
        x, z = c.rnd.uniform(x0, x1), c.rnd.uniform(z0, z1)
        s = c.rnd.choice((.15, .2, .25, .4))
        b.box(x, y, z, s, s, s, 'star')

def module_box(c, x, y, z, s=1.0, m='paint_t', glow='line_c'):
    """A generic module crate on show (a 1x1 module in its frame), for the trade places."""
    b = c.b
    with b.at((x, y, z), scale=s):
        b.box(0, 0, 0, 1.0, 1.0, .5, 'dark', chamfer=.06)
        b.box(0, 0, .5, .8, .8, .3, m, chamfer=.05)
        b.box(0, 0, .8, .3, .3, .12, glow)
        for sx in (-1, 1):
            b.cyl((sx * .35, -.35, .55), (sx * .35, .35, .55), .07, .07, 6, 'steel')

# ---------------------------------------------------------------- build, light, camera, render
def import_glb(path, p, rz, scale, ghost=None, rx=0.0):
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.context.scene.objects if o not in before]
    root = bpy.data.objects.new('glb', None); bpy.context.scene.collection.objects.link(root)
    for o in new:
        if o.parent is None: o.parent = root
        if ghost and o.type == 'MESH':
            if any(k in o.name.lower() for k in ('floor', 'deck', 'detail', 'lab', '#')): o.hide_render = True; continue   # a holo copy is the hull only
            o.data.materials.clear(); o.data.materials.append(kit.MATS[ghost])
    root.location = p; root.rotation_euler = (rx, 0, rz); root.scale = (scale,) * 3
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(cc) for o in new if o.type == 'MESH' for cc in o.bound_box]
    return pts

def add_text(s, p, face, size, m, align):
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = s; cu.size = size; cu.align_x = align; cu.align_y = 'CENTER'
    cu.extrude = .02
    o = bpy.data.objects.new('t', cu); bpy.context.scene.collection.objects.link(o)
    o.data.materials.append(kit.MATS[m])
    o.location = p
    o.rotation_euler = {'+x': (pi / 2, 0, pi / 2), '-x': (pi / 2, 0, -pi / 2), '+y': (pi / 2, 0, pi), '-y': (pi / 2, 0, 0), 'up': (0, 0, pi - math.radians(AZ)), 'upx': (0, 0, pi / 2)}[face]

def marks(c):
    """The owner's name along the back wall and a big bay number painted on the floor in front of the room's middle."""
    if not c.marks or not c.room: return
    x0, y0, W, D, H = c.room
    big = W > 60
    text(c, 'EARTH MINING OFFICE' if c.kind == 'garage' else 'EARTH STATION  ·  EXCHANGE', (x0 + W * .5, y0 + 1.3, H * .86), '+y', H * .06, 'line_w')
    if c.kind == 'garage':
        text(c, '%02d' % c.n, (x0 + W * .78, y0 + D * .78, .06), 'up', D * .12, c.scheme[5])

def render(c, path, res=(1600, 900)):
    sc = bpy.context.scene
    marks(c)
    ob = c.b.build('%s-%02d' % (c.kind, c.n))
    pts = list(c.frame)
    if c.room and (c.kind == 'trade' or len(pts) < 4):     # a small room is seen whole: its floor corners and the tops of the two walls
        x0, y0, W, D, H = c.room
        pts += [Vector((x0, y0, 0)), Vector((x0 + W, y0, 0)), Vector((x0, y0 + D, 0)), Vector((x0 + W, y0 + D, 0)), Vector((x0, y0, H)), Vector((x0 + W, y0, H)), Vector((x0, y0 + D, H))]
    for sh in c.ships:
        q = import_glb(*sh)
        if c.kind == 'garage': pts += q
    for (f, p, rz, s) in c.glbs: import_glb(f, p, rz, s)
    for t in c.texts: add_text(*t)
    for (kind, p, e, col, size, rot) in c.lights:
        if c.kind == 'trade' and kind == 'POINT': e *= 3
        l = bpy.data.lights.new('l', kind); l.energy = e; l.color = kit.lin(kit.PALETTE[col]) if col in kit.PALETTE else (1, 1, 1)
        l.use_shadow = e >= 400
        if kind == 'AREA':
            l.shape = 'RECTANGLE'; l.size, l.size_y = (size if isinstance(size, tuple) else (size, size))
        elif kind == 'SPOT':
            l.spot_size = math.radians(size); l.spot_blend = .4; l.shadow_soft_size = .6
        elif kind == 'POINT':
            l.shadow_soft_size = size if not isinstance(size, tuple) else size[0]
        o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); o.location = p
        if rot is not None: o.rotation_euler = rot
    # world: a dim fill so nothing goes fully black
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (*kit.lin(kit.PALETTE['navy']), 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = c.world
    sc.render.engine = 'BLENDER_EEVEE'
    ee = sc.eevee
    for k, v in dict(use_shadows=True, use_gtao=True, gtao_distance=4.0, use_raytracing=True, taa_render_samples=48, use_soft_shadows=True,
                     shadow_ray_count=2, shadow_step_count=6, use_fast_gi=True).items():
        if hasattr(ee, k): setattr(ee, k, v)
    sc.render.resolution_x, sc.render.resolution_y = res
    vs = sc.view_settings; vs.view_transform = 'AgX'; vs.look = 'AgX - Medium High Contrast'; vs.exposure = c.exposure
    sc.render.image_settings.file_format = 'WEBP'; sc.render.image_settings.quality = 86
    cam = camera(c, pts)
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)

def camera(c, pts, margin=.015):
    from bpy_extras.object_utils import world_to_camera_view
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.sensor_fit = 'HORIZONTAL'; cam.data.angle = math.radians(c.fov); cam.data.clip_end = 5000; cam.data.clip_start = .5
    az, el = math.radians(c.az), math.radians(c.el)
    d = Vector((math.sin(az) * math.cos(el), math.cos(az) * math.cos(el), math.sin(el)))
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    focus = [p for p in pts] if pts else [c.target]
    lo, hi = 5.0, 2000.0
    for _ in range(40):
        mid = (lo + hi) / 2
        cam.location = c.target + d * mid
        bpy.context.view_layer.update()
        ok = all(margin <= v.x <= 1 - margin and margin <= v.y <= 1 - margin and v.z > 0 for v in (world_to_camera_view(sc, cam, p) for p in focus))
        if ok: hi = mid
        else: lo = mid
    cam.location = c.target + d * hi * c.pull
    return cam

# ---------------------------------------------------------------- the garages: a hangar at the station where your ships wait; the focused ship
# stands in the middle, seen from the front right; big screens compare it with the ship you fly now (decisions 2026-12-18: a real 3D garage)
GARAGES = {}
def garage(n, title, idea):
    def deco(fn):
        GARAGES[n] = (title, idea, fn); return fn
    return deco

@garage(1, 'Dry dock', 'The ship rests on four clamp cradles in a long dock; a yellow gantry crane rides over it; three screens on the left wall compare it with the ship you fly.')
def g01(c):
    c.scheme = SCHEMES['grey']
    W, D, H = 120, 110, 42
    floor(c, W, D); walls(c, W, D, H)
    for sx in (-1, 1):
        for sy in (-1, 1):
            c.b.box(sx * 14, sy * 16, 0, 6, 8, 3.2, 'paint_y', chamfer=.6); c.b.box(sx * 14, sy * 16, 3.2, 4, 6, 1.5, 'dark')
    stripes(c, 0, -38, 70, 2.5, 24, along='x'); stripes(c, 0, 40, 70, 2.5, 24, along='x')
    gantry(c, -60, 60, -45, 45, 34, at=.3)
    ship(c, 'mids', (0, 0, 4.7))
    for k, kind in enumerate(('compare', 'ship', 'compare')):
        screen(c, (-59.3, -30 + k * 26, 20), 22, 13, '+x', kind)
    text(c, 'MID SPEED', (-58.6, -4, 30.5), '+x', 3.2, 'scr_w')
    for k in range(4): lamp_bar(c, -40 + k * 26, 0, H - 2, 70, 'y', e=30000)
    for k in range(5): person(c, 20 + k * 3, 30 - k * 4, k)
    c.target = Vector((-6, -4, 10))

@garage(2, 'Turntable', 'The ship turns slowly on a round pad with a lit rim in a dark hall; five screens stand in an arc behind it, the middle one the comparison.')
def g02(c):
    c.scheme = SCHEMES['black']
    W, D, H = 130, 120, 40
    floor(c, W, D); walls(c, W, D, H)
    pad(c, 0, 0, 44, rim='line_c')
    ring_line(c, 0, 0, 48, .6, 'line_c')
    ship(c, 'mids', (0, 0, .4), rz=math.radians(-25))
    for k in range(5):
        a = math.radians(-150 + k * 30)
        x, y = 58 * math.cos(a) + 0, 58 * math.sin(a)
        face = '+x' if abs(math.cos(a)) > abs(math.sin(a)) else '+y'
        screen(c, (x - 8, y - 2 if face == '+y' else y, 14), 16, 10, face, 'compare' if k == 2 else ('ship' if k in (1, 3) else 'map'), stand=True)
    for k in range(8):
        a = 2 * pi * k / 8
        spot(c, (60 * math.cos(a), 60 * math.sin(a), H - 3), (0, 0, 4), 140000, 'white', 30)
    light(c, 'AREA', (0, 0, H - 1), 60000, 'frost', (90, 90))
    c.target = Vector((-4, -6, 6))

@garage(3, 'Ship rack', 'Your other ships hang on shelves of a tall rack behind; the focused one stands lowered on the floor lift, the rack\'s frame holds the screens.')
def g03(c):
    c.scheme = SCHEMES['rust']
    W, D, H = 140, 120, 70
    floor(c, W, D); walls(c, W, D, H)
    for k, (nm, x) in enumerate((('micro', -36), ('nano', 0), ('mili', 36))):
        z = 24
        c.b.box(x, -48, z - 1.2, 32, 34, 1.2, 'beam'); railing(c, x - 16, -31, x + 16, -31, z, 1.2)
        ship(c, nm, (x, -48, z))
    for x in (-54, -18, 18, 54): c.b.box(x, -48, 0, 2, 36, 62, 'paint_y')
    c.b.box(0, -48, 60, 112, 36, 2, 'paint_y')
    pad(c, 0, 14, 38, 'floor2', 'line_o', h=.6, hexa=True)
    ship(c, 'mids', (0, 14, .6), rz=math.radians(-10))
    for k, x in enumerate((-36, 0, 36)): screen(c, (x, -30, 52), 26, 10, '+y', 'compare' if k == 1 else 'ship')
    for k in range(4): lamp_bar(c, -50 + k * 33, 10, H - 2, 80, 'y', e=36000)
    c.target = Vector((0, -10, 18))

@garage(4, 'Hangar row', 'Three bays side by side behind painted walls; your focused ship\'s bay is lit, the next ones dim with your other ships; its number and stats hang above.')
def g04(c):
    c.scheme = SCHEMES['grey']
    W, D, H = 210, 110, 38
    floor(c, W, D); walls(c, W, D, H)
    for k, (nm, x) in enumerate((('micro', -70), ('mids', 0), ('mili', 70))):
        stripes(c, x, -36, 60, 2, 20, along='x')
        if k: c.b.box(x - 35, -10, 0, 2, 90, 8, 'paint_o', top='beam')
        ship(c, nm, (x, 0, 0))
        text(c, 'BAY %02d' % (6 + k), (x, -54.2, 30), '+y', 4.0, 'scr_a' if k == 1 else 'line_w')
        lamp_bar(c, x, 0, H - 2, 60, 'y', e=60000 if k == 1 else 6000)
    c.b.box(35, -10, 0, 2, 90, 8, 'paint_o', top='beam')
    screen(c, (0, -54.3, 18), 30, 11, '+y', 'compare')
    for k in range(3): person(c, 22 + k * 2.5, 38 - k * 2, k)
    c.target = Vector((0, -6, 8)); c.az = 30

@garage(5, 'Lift shaft', 'The ship rises from the deck on a lift platform out of a lit shaft; screens hang on the railings round the hole.')
def g05(c):
    c.scheme = SCHEMES['navy']
    W, D, H = 130, 120, 40
    b = c.b
    # the deck with a square hole; the shaft walls go down
    S = 44
    for (cx, cy, sx, sy) in ((0, -(S + (D / 2 - S)) / 2 - 0, W, D / 2 - S), (0, (S + D / 2) / 2, W, D / 2 - S), (-(S + W / 2) / 2, 0, W / 2 - S, 2 * S), ((S + W / 2) / 2, 0, W / 2 - S, 2 * S)):
        b.box(cx, cy, -.5, sx, sy, .5, 'floor')
    for (cx, cy, sx, sy) in ((0, -S, 2 * S, 1), (0, S, 2 * S, 1), (-S, 0, 1, 2 * S), (S, 0, 1, 2 * S)):
        b.box(cx, cy, -40, sx, sy, 40, 'wall_dk')
    for k in range(6): b.box(0, -S + .6, -5 - k * 6, 2 * S, .2, .3, 'line_c')
    for k in range(6): b.box(-S + .6, 0, -5 - k * 6, .2, 2 * S, .3, 'line_c')
    stripes(c, 0, -S - 2, 2 * S, 3, 30, along='x'); stripes(c, -S - 2, 0, 3, 2 * S, 30, along='y')
    b.box(0, 0, 2, 2 * S - 2, 2 * S - 2, 1.2, 'floor2')
    ship(c, 'mids', (0, 0, 3.2), rz=math.radians(-15))
    railing(c, -S - 4, -S - 4, S + 4, -S - 4); railing(c, -S - 4, -S - 4, -S - 4, S + 4)
    screen(c, (-S - 4, -10, 9), 16, 8, '+x', 'compare', stand=True); screen(c, (12, -S - 4, 9), 16, 8, '+y', 'ship', stand=True)
    walls(c, W, D, H)
    light(c, 'AREA', (0, 0, -20), 300000, 'cyan', (80, 80))
    for k in range(3): lamp_bar(c, -40 + k * 40, 0, H - 2, 90, 'y', e=25000)
    c.frame += [Vector((-W / 2, -D / 2, 0)), Vector((W / 2, D / 2, 0))]
    c.target = Vector((-4, -6, 6))

@garage(6, 'Open door', 'The back wall is one huge opening held by a thin blue field; space and a planet behind it; the ship faces the stars, screens on the door frame.')
def g06(c):
    c.scheme = SCHEMES['clean']
    W, D, H = 140, 110, 56
    floor(c, W, D); walls(c, W, D, H, back=False)
    b = c.b
    b.box(-W / 2 + 6, -D / 2 - .6, 0, 12, 1.2, H, 'wall'); b.box(W / 2 - 6, -D / 2 - .6, 0, 12, 1.2, H, 'wall')
    b.box(0, -D / 2 - .6, H - 8, W, 1.2, 8, 'wall')
    quad(b, (0, -D / 2, (H - 8) / 2), Vector((-1, 0, 0)), Vector((0, 0, 1)), W - 24, H - 8, 'field', (0, 1, 0))
    stripes(c, 0, -D / 2 + 2, W - 24, 2.5, 30)
    for k in range(400):                                           # stars on a deep plane under the opening's line of sight
        x, y = c.rnd.uniform(-500, 500), c.rnd.uniform(-900, -80)
        s_ = c.rnd.choice((.6, .9, 1.2, 2.0)); b.box(x, y, -320, s_, s_, s_, 'star')
    b.ico(3, 160, lambda *a: 'planet', center=(-120, -420, -260))
    ship(c, 'mids', (0, 6, 0), rz=pi)
    screen(c, (-W / 2 + 6, -D / 2 + 1, 26), 9, 18, '+y', 'compare'); screen(c, (W / 2 - 6, -D / 2 + 1, 26), 9, 18, '+y', 'ship')
    for k in range(3): lamp_bar(c, -40 + k * 40, 10, H - 2, 80, 'y', e=22000)
    light(c, 'AREA', (0, -D / 2 - 4, 25), 120000, 'frost', (110, 40), rot=(pi / 2, 0, 0))
    light(c, 'SUN', (0, 0, 100), 3.0, 'frost', 1.0, rot=(math.radians(60), 0, math.radians(200)))
    c.target = Vector((0, -10, 12))

@garage(7, 'Service pit', 'The ship sits over a lit trench; two robot arms work on its flanks, sparks fly, tool carts wait; the screen on the wall lists what the work changes.')
def g07(c):
    c.scheme = SCHEMES['rust']
    W, D, H = 130, 110, 38
    floor(c, W, D); walls(c, W, D, H)
    b = c.b
    b.box(0, 0, -.02, 16, 80, .03, 'dark')
    b.box(0, 0, -.01, 14, 78, .03, 'line_o')
    light(c, 'AREA', (0, 0, .5), 30000, 'amber', (12, 70), rot=(pi, 0, 0))
    ship(c, 'mids', (0, 0, 1.0))
    robot_arm(c, -38, 4, rz=-pi / 2, reach=8, up=.7, s=3.2); robot_arm(c, 38, -6, rz=pi / 2, reach=8, up=.7, s=3.2)
    for k in range(14):
        b.box(-24 + c.rnd.uniform(-2, 2), 4 + c.rnd.uniform(-3, 3), 9 + c.rnd.uniform(-2, 3), .3, .3, .3, 'spark')
    light(c, 'POINT', (-24, 4, 10), 60000, 'amber', 1.0)
    for k in range(4): crate(c, 46 + k * 3, 36, 0, 1.4, 'paint_r', k * .3)
    screen(c, (-64.3, -20, 20), 26, 14, '+x', 'compare')
    for k in range(3): lamp_bar(c, -40 + k * 40, 0, H - 2, 80, 'y', e=16000)
    for k in range(3): person(c, 16 + k * 3, 32 - k * 3, k)
    c.target = Vector((-6, -4, 6))

@garage(8, 'Showroom', 'A dark polished floor, spotlights from above, nearly nothing else: the ship alone in the light, its stats as glowing holo rings round it and one screen on the back wall.')
def g08(c):
    c.scheme = SCHEMES['black']
    W, D, H = 130, 120, 40
    floor(c, W, D, 'floor_gloss', tile=20); walls(c, W, D, H, ribs=20)
    ship(c, 'mids', (0, 0, .3))
    for k, (r, z) in enumerate(((42, 3), (46, 5), (50, 7))):
        ring_line(c, 0, 0, r, .5, 'holo', z=z)
    for k in range(4):
        a = math.radians(30 + k * 25)
        c.b.box(50 * math.cos(a) - 2, 50 * math.sin(a), 7, 4, .2, 3, 'holo')
    for (x, y) in ((40, 40), (-40, 40), (40, -40), (-40, -40), (0, 50)):
        spot(c, (x, y, H - 2), (0, 0, 2), 220000, 'white', 28)
    text(c, 'MID SPEED', (-30, -59, 20), '+y', 6, 'scr_w')
    screen(c, (20, -59.3, 18), 26, 14, '+y', 'compare')
    light(c, 'AREA', (0, 0, H - 1), 50000, 'warm', (80, 80))
    c.target = Vector((0, -4, 4))

@garage(9, 'Scaffold', 'Scaffold towers and walkways round three sides of the ship, screens bolted to the scaffold, workers on the decks: the ship as a work in progress.')
def g09(c):
    c.scheme = SCHEMES['teal']
    W, D, H = 130, 120, 40
    floor(c, W, D); walls(c, W, D, H)
    ship(c, 'mids', (0, 0, 0))
    scaffold(c, -40, -44, 40, -36, 24, 4, deck=(3, 6)); scaffold(c, -44, -40, -36, 40, 24, 4, deck=(3, 6))
    screen(c, (-36, -10, 16), 14, 8, '+x', 'compare'); screen(c, (6, -36, 16), 14, 8, '+y', 'ship')
    for k in range(3): person(c, -40, -20 + k * 6, -pi / 2)
    for k in range(3): lamp_bar(c, -40 + k * 40, 0, H - 2, 80, 'y', e=20000)
    for k in range(3): spot(c, (-38, -38 + k * 0, 26), (0, 0, 4), 60000, 'warm', 35)
    c.target = Vector((-6, -6, 8))

@garage(10, 'Control booth', 'Seen from the dock master\'s booth: its desk and screens fill the bottom of the picture, the ship below in the bay beyond the window frame.')
def g10(c):
    c.scheme = SCHEMES['clean']
    W, D, H = 130, 120, 40
    floor(c, W, D); walls(c, W, D, H)
    ship(c, 'mids', (0, -6, 0))
    b = c.b
    # the booth: a floor slab high up near the camera with a desk, its window frame
    bx, by, bz = 46, 52, 22
    b.box(bx, by, bz - 1, 50, 20, 1, 'floor2')
    b.box(bx, by - 6, bz, 40, 4, 2.2, 'dark')
    for k in range(4): screen(c, (bx - 15 + k * 10, by - 4.5, bz + 3.6), 8, 3.6, '+y', ('compare', 'ship', 'map', 'prices')[k])
    for x in (bx - 25, bx + 25): b.box(x, by - 9, bz, 1, 1, 12, 'beam')
    b.box(bx, by - 9, bz + 12, 51, 1, 1, 'beam'); b.box(bx, by - 9, bz - 1.5, 51, 1, 1.5, 'beam')
    person(c, bx - 4, by - 2, pi, 'suit2'); person(c, bx + 8, by - 1, pi + .4, 'suit2')
    light(c, 'AREA', (bx, by, bz + 10), 8000, 'warm', (30, 14))
    for k in range(3): lamp_bar(c, -40 + k * 40, -6, H - 2, 80, 'y', e=20000)
    c.frame += [Vector((bx, by + 8, bz)), Vector((-50, -50, 0))]
    c.target = Vector((10, 0, 10)); c.az, c.el = 35, 34

@garage(11, 'Hung in the frame', 'The ship hangs from four arms in a deep frame, the deck far below; you look across from a balcony with the screens on its rail.')
def g11(c):
    c.scheme = SCHEMES['navy']
    W, D, H = 130, 120, 70
    floor(c, W, D, 'floor2'); walls(c, W, D, H)
    b = c.b
    ship(c, 'mids', (0, 0, 24))
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.cyl((sx * 18, sy * 22, 28), (sx * 30, sy * 34, H - 2), .8, .8, 8, 'beam')
            b.box(sx * 30, sy * 34, H - 4, 4, 4, 4, 'paint_y')
    for k in range(4): stripes(c, -30 + k * 20, 0, 6, 60, 10, along='y')
    b.box(-50, 0, 22, 18, 100, 1.2, 'panel'); railing(c, -41, -50, -41, 50, 23.2)
    screen(c, (-41, -14, 28.5), 14, 7, '+x', 'compare', stand=False); screen(c, (-41, 14, 28.5), 14, 7, '+x', 'ship')
    for k in range(3): person(c, -46, -30 + k * 4, -pi / 2)
    light(c, 'AREA', (0, 0, 1), 60000, 'cyan', (60, 80), rot=(pi, 0, 0))
    for k in range(3): lamp_bar(c, -40 + k * 40, 0, H - 2, 80, 'y', e=26000)
    c.target = Vector((-8, -4, 22))

@garage(12, 'Container yard', 'The ship parks on a pad among stacked cargo containers of the Mining Office, a crane overhead: a working yard, not a showroom.')
def g12(c):
    c.scheme = SCHEMES['rust']
    W, D, H = 150, 130, 44
    floor(c, W, D); walls(c, W, D, H)
    pad(c, 0, 4, 40, 'floor2', 'line_y', h=.3)
    ship(c, 'mids', (0, 4, .3), rz=math.radians(-12))
    cols = ['paint_o', 'paint_t', 'paint_n', 'paint_y', 'paint_m', 'paint_r']
    for k in range(6):
        for lvl in range(1 + k % 3):
            container(c, -60, -50 + k * 9, lvl * 2.7, pi / 2, cols[(k + lvl) % 6])
    for k in range(7):
        for lvl in range(1 + (k + 1) % 3):
            container(c, -40 + k * 13.5, -58, lvl * 2.7, 0, cols[(k * 2 + lvl) % 6])
    gantry(c, -75, 75, -55, 55, 36, at=.68)
    screen(c, (-30, -63, 18), 22, 10, '+y', 'compare'); screen(c, (-74.3, 30, 16), 18, 9, '+x', 'ship')
    for k in range(4): lamp_bar(c, -50 + k * 33, 0, H - 2, 90, 'y', e=26000)
    for k in range(4): person(c, 30 + k * 3, 40, k * .7)
    c.target = Vector((-6, -6, 8))

@garage(13, 'Ring deck', 'The hangar sits in the station\'s turning ring: the floor curves up into the walls behind, the ship parked on the bottom of the curve.')
def g13(c):
    c.scheme = SCHEMES['clean']
    b = c.b
    R, L = 90, 120
    n = 28
    for k in range(n):
        a0, a1 = -pi / 2 - .9 + 1.8 * k / n, -pi / 2 - .9 + 1.8 * (k + 1) / n
        p0 = (R * math.cos(a0), R * math.sin(a0) + R); p1 = (R * math.cos(a1), R * math.sin(a1) + R)
        for y0 in range(-L // 2, L // 2, 20):
            m = 'floor' if (k + y0 // 20) % 2 else 'floor2'
            v = [b.vert((p0[0], y0, p0[1])), b.vert((p1[0], y0, p1[1])), b.vert((p1[0], y0 + 20, p1[1])), b.vert((p0[0], y0 + 20, p0[1]))]
            b.face(v, m)
            if k % 4 == 0:
                b.box(p0[0], 0, p0[1], .5, L, .3, 'line_c')
    b.box(0, -L / 2 - .6, 0, 2 * R, 1.2, 80, 'wall')
    ship(c, 'mids', (0, 0, 0))
    for k, x in enumerate((-60, 60)):
        a = math.atan2(-R, x)
        screen(c, (x * .9, -L / 2 + 1, 30), 20, 10, '+y', 'compare' if k == 0 else 'ship')
    for k in range(3): lamp_bar(c, -50 + k * 50, 0, 70, 100, 'y', e=40000)
    c.frame += [Vector((-80, -60, 40)), Vector((80, 60, 40)), Vector((-60, 60, 0)), Vector((60, -60, 0))]
    c.target = Vector((0, -4, 14))

@garage(14, 'Ship wall', 'Your ships stand nose up in slots along the back wall like boards in a rack; the focused one is swung down and parked in front.')
def g14(c):
    c.scheme = SCHEMES['teal']
    W, D, H = 150, 120, 80
    floor(c, W, D); walls(c, W, D, H)
    b = c.b
    for k, nm in enumerate(('nano', 'micro', 'mili', 'midt')):
        x = -54 + k * 36
        b.box(x, -56, 0, 34, 4, 76, 'wall2'); stripes(c, x, -52, 30, 2, 10)
        c.ships.append((os.path.join(MODELS, 'Ships', nm + '.glb'), (x, -50, 36), 0, CELL, None, pi / 2))
    ship(c, 'mids', (0, 18, 0), rz=math.radians(-8))
    screen(c, (-74.3, 0, 30), 24, 13, '+x', 'compare'); screen(c, (-74.3, 34, 30), 18, 10, '+x', 'ship')
    for k in range(4): lamp_bar(c, -50 + k * 33, 0, H - 2, 90, 'y', e=36000)
    c.target = Vector((-4, -4, 20))

@garage(15, 'Measuring bay', 'A test bay with a grid and scale marks on the floor; two lit measuring arches span the ship and draw red laser lines across it; numbers on the screens.')
def g15(c):
    c.scheme = SCHEMES['clean']
    W, D, H = 130, 120, 40
    floor(c, W, D, 'floor2', tile=10); walls(c, W, D, H)
    b = c.b
    for k in range(-5, 6):
        b.box(k * 10, 0, .01, .15, 100, .02, 'line_w'); b.box(0, k * 10, .01, 100, .15, .02, 'line_w')
    ship(c, 'mids', (0, 0, 0))
    for y in (-20, 16):
        b.box(-34, y, 0, 3, 3, 26, 'paint_y'); b.box(34, y, 0, 3, 3, 26, 'paint_y'); b.box(0, y, 24, 71, 3, 2.5, 'paint_y')
        b.box(0, y, 22, 66, .2, .2, 'line_r')
        for k in range(9): b.box(-32 + k * 8, y, 0, .15, .15, 22, 'line_r')
    screen(c, (-64.3, -10, 18), 26, 14, '+x', 'compare'); screen(c, (10, -59.3, 18), 22, 12, '+y', 'ship')
    for k in range(3): lamp_bar(c, -40 + k * 40, 0, H - 2, 80, 'y', e=22000)
    c.target = Vector((-6, -6, 8))

@garage(16, 'Twin pads', 'The ship you fly and the focused one side by side on two pads, one big comparison screen between them: the difference you see, not read.')
def g16(c):
    c.scheme = SCHEMES['navy']
    W, D, H = 180, 120, 40
    floor(c, W, D); walls(c, W, D, H)
    pad(c, -42, 0, 30, 'floor2', 'line_w', h=.4); pad(c, 36, 0, 40, 'floor2', 'line_g', h=.4)
    ship(c, 'micro', (-42, 0, .4)); ship(c, 'mids', (36, 0, .4))
    text(c, 'YOU FLY', (-42, 36, .5), 'up', 4, 'line_w'); text(c, 'FOCUSED', (36, 46, .5), 'up', 4, 'line_g')
    screen(c, (-4, -40, 15), 26, 14, '+y', 'compare', stand=True)
    for k in range(4): lamp_bar(c, -60 + k * 40, 0, H - 2, 80, 'y', e=24000)
    c.target = Vector((-4, -6, 6)); c.az = 28

@garage(17, 'Holo table', 'The focused ship is real on its pad; a holo table in front shows the ship you fly as a small glowing copy beside a holo of this one, to scale.')
def g17(c):
    c.scheme = SCHEMES['navy']
    W, D, H = 130, 120, 40
    floor(c, W, D); walls(c, W, D, H)
    pad(c, -6, -10, 40, 'floor2', 'line_c')
    ship(c, 'mids', (-6, -10, .4))
    b = c.b
    tx, ty = 34, 36
    tx, ty = 30, 30
    b.cyl((tx, ty, 0), (tx, ty, 1.0), 15, 15, 32, 'dark'); b.cyl((tx, ty, 1.0), (tx, ty, 1.15), 14.6, 14.6, 32, 'screen_bg')
    ship(c, 'micro', (tx - 6, ty, 3.0), scale=2.4, ghost='holo'); ship(c, 'mids', (tx + 6, ty, 3.0), scale=2.4, ghost='holo_o')
    for k in range(4): person(c, tx + 16 * math.cos(k * 1.2 + 2), ty + 16 * math.sin(k * 1.2 + 2), k * 1.2 + 2 + pi / 2, 'suit2')
    screen(c, (-64.3, -6, 18), 26, 13, '+x', 'compare')
    for k in range(3): lamp_bar(c, -40 + k * 40, 0, H - 2, 80, 'y', e=18000)
    light(c, 'POINT', (tx, ty, 6), 8000, 'cyan', 2)
    c.target = Vector((4, 4, 6))

@garage(18, 'Paint booth', 'A closed booth with spray gantries over the ship and colour swatches on the wall screen: where paints are bought and tried.')
def g18(c):
    c.scheme = SCHEMES['clean']
    W, D, H = 120, 110, 36
    floor(c, W, D, 'floor2'); walls(c, W, D, H, 'wall2')
    b = c.b
    ship(c, 'mids', (0, 0, 0))
    for y in (-24, 0, 24):
        b.box(0, y, 26, 90, 2, 2, 'steel'); b.box(-18 + y, y, 22, 4, 3, 4, 'paint_y')
        for k in range(6): b.box(-18 + y + c.rnd.uniform(-3, 3), y + c.rnd.uniform(-2, 2), c.rnd.uniform(14, 21), 1.2, 1.2, 1.2, 'glass')
    cols = ['paint_t', 'paint_o', 'paint_m', 'paint_s', 'paint_n', 'paint_v']
    screen(c, (-59.3, -8, 18), 26, 14, '+x', 'blank')
    for k, m in enumerate(cols):
        c.b.box(-58.9, -18 + k * 4, 18, .3, 3, 3, m)
    text(c, 'PAINTS', (-58.6, -8, 23.5), '+x', 2.6, 'scr_w')
    for x in (-60, 60):
        for y in (-55, 55): b.cyl((x, y, 0), (x, y, H), 1, 1, 8, 'beam')
    light(c, 'AREA', (0, 0, H - 1), 90000, 'white', (100, 90))
    c.target = Vector((-6, -4, 6))

@garage(19, 'Cargo lift', 'A huge freight elevator with hazard-striped edges, beacons on its corner posts and screens on the railing; it brings ships up from the deck below.')
def g19(c):
    c.scheme = SCHEMES['rust']
    W, D, H = 130, 120, 40
    floor(c, W, D); walls(c, W, D, H)
    b = c.b
    S = 46
    b.box(0, 0, 0, 2 * S, 2 * S, .5, 'floor2')
    stripes(c, 0, -S, 2 * S, 3, 30); stripes(c, 0, S, 2 * S, 3, 30); stripes(c, -S, 0, 3, 2 * S, 30, along='y'); stripes(c, S, 0, 3, 2 * S, 30, along='y')
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.box(sx * (S + 3), sy * (S + 3), 0, 3, 3, 14, 'paint_y'); b.box(sx * (S + 3), sy * (S + 3), 14, 2, 2, 1.2, 'lamp_a')
            light(c, 'POINT', (sx * (S + 3), sy * (S + 3), 15.5), 6000, 'amber', .6)
    ship(c, 'mids', (0, 0, .5), rz=math.radians(10))
    railing(c, -S - 5, -S - 5, S + 5, -S - 5)
    screen(c, (-14, -S - 5, 8), 14, 6, '+y', 'compare', stand=True); screen(c, (14, -S - 5, 8), 14, 6, '+y', 'ship', stand=True)
    for k in range(3): lamp_bar(c, -40 + k * 40, 0, H - 2, 80, 'y', e=20000)
    c.target = Vector((-4, -6, 6))

@garage(20, 'Night shift', 'The garage after hours: dim, warm work lamps on stands, tool carts, cables, a crate used as a table with mugs; the screen glows amber.')
def g20(c):
    c.scheme = SCHEMES['grey']
    W, D, H = 120, 110, 36
    floor(c, W, D); walls(c, W, D, H)
    b = c.b
    ship(c, 'mids', (0, 0, 0))
    for (x, y) in ((-34, 20), (30, -30), (34, 30), (-30, -34)):
        b.cyl((x, y, 0), (x, y, 7), .2, .2, 6, 'steel'); b.box(x, y, 7, 1.6, 1, 1, 'lamp_w')
        light(c, 'SPOT', (x, y, 6.6), 500000, 'warm', 70)
        c.lights[-1] = ('SPOT', (x, y, 6.6), 500000, 'warm', 70, (Vector((0, 0, 4)) - Vector((x, y, 6.6))).normalized().to_track_quat('-Z', 'Y').to_euler())
    for k in range(5): crate(c, 40 + (k % 2) * 3, 40 - k * 3, 0, 1.6, 'paint_r', k)
    b.box(44, 22, 0, 3, 5, 1.8, 'paint_o'); b.box(44, 22, 1.8, 3.2, 5.2, .1, 'steel')
    for k in range(3): b.cyl((43 + k * .7, 22, 1.9), (43 + k * .7, 22, 2.2), .12, .12, 8, 'helm')
    for k in range(6):
        b.pipe([(-40 + k * 6, 44, .1), (-20 + k * 4, 20 - k * 3, .1), (-6 + k * 2, 0, .1)], .15, 'rubber', 6, 'rubber')
    screen(c, (-59.3, -10, 16), 22, 11, '+x', 'compare', m_bg='screen_k')
    person(c, 40, 26, 2.2, 'vest'); person(c, 46, 19, -1.0, 'suit2')
    light(c, 'AREA', (0, 0, H - 1), 15000, 'warm', (90, 90))
    c.world = .03
    c.target = Vector((-4, -4, 6))

# ---------------------------------------------------------------- the trade places: where you sell ore and buy modules at a station (metres, a person 1.8 m)
TRADES = {}
def trade(n, title, idea):
    def deco(fn):
        TRADES[n] = (title, idea, fn); return fn
    return deco

def room(c, W, D, H, m=None):
    floor(c, W, D, tile=3); walls(c, W, D, H, m, ribs=4)

@trade(1, 'Loading dock', 'Your ore rolls in on a conveyor from the dock door, is weighed and priced; the station\'s buy prices run on a board over the door.')
def t01(c):
    c.scheme = SCHEMES['rust']
    W, D, H = 30, 24, 10
    room(c, W, D, H)
    b = c.b
    b.box(-4, -D / 2 + .2, 0, 10, .4, 6, 'dark'); stripes(c, -4, -D / 2 + 1.2, 10, .8, 10)
    for k in range(10): b.box(-4 - 4.6 + k * 1.02, -D / 2 + .45, 0, .9, .1, 6, 'panel')
    b.box(-4, -2, 0, 2.2, 22, .9, 'dark'); b.box(-4, -2, .9, 2, 22, .08, 'rubber')
    for k in range(5): crate(c, -4, -10 + k * 4, .98, 1.2, ('ore_i', 'ore_c', 'ore_i', 'ore_t', 'ore_i')[k])
    b.box(-4, 4, 0, 4, 4, .6, 'paint_y'); screen(c, (0.5, 4, 1.8), 2.4, 1.2, '+x', 'prices', stand=True)
    screen(c, (-4, -D / 2 + .5, 8), 9, 2.6, '+y', 'prices')
    for k in range(3): person(c, 3 + k * 1.5, 6 - k, k)
    for k in range(3): lamp_bar(c, -8 + k * 8, 0, H - .5, 18, 'y', e=900)
    c.target = Vector((-3, -2, 2))

@trade(2, 'Exchange floor', 'A wall of live prices like a stock exchange, green and red, over rows of trader desks; you sell by walking to the board.')
def t02(c):
    c.scheme = SCHEMES['black']
    W, D, H = 34, 26, 12
    room(c, W, D, H)
    for i in range(4):
        for j in range(3):
            screen(c, (-12 + i * 8, -D / 2 + .5, 4 + j * 2.8), 7.4, 2.4, '+y', 'prices', frame='dark')
    for i in range(3):
        for j in range(3):
            x, y = -8 + i * 8, -4 + j * 6
            c.b.box(x, y, 0, 5, 1.4, .8, 'dark'); screen(c, (x, y - .5, 1.3), 1.4, .7, '+y', 'prices')
            person(c, x - 1, y + 1.2, pi)
    for k in range(4): lamp_bar(c, -12 + k * 8, 0, H - .5, 22, 'y', e=700)
    c.target = Vector((0, -3, 3))

@trade(3, 'Market street', 'A covered street of stalls under strings of lamps, each stall one kind of goods with its own awning: ores, modules, salvage, fuel.')
def t03(c):
    c.scheme = SCHEMES['grey']
    W, D, H = 34, 26, 10
    room(c, W, D, H)
    b = c.b
    cols = ['cloth', 'cloth2', 'paint_t', 'paint_y', 'paint_m', 'paint_v']
    for k in range(6):
        x = -13 + (k % 3) * 9; y = -6 if k < 3 else 6
        b.box(x, y, 0, 6, 2.2, 1.0, 'wood'); b.box(x, y - .2, 2.6, 6.6, 3.0, .12, cols[k])
        for sx in (-1, 1): b.cyl((x + sx * 3, y + 1, 0), (x + sx * 3, y + 1, 2.6), .06, .06, 6, 'steel')
        for i in range(4): module_box(c, x - 2.1 + i * 1.4, y, 1.0, .6, ('paint_t', 'paint_o', 'paint_n', 'paint_m')[i % 4])
        person(c, x, y - 1.8, 0, 'suit2')
    for k in range(18):
        x = -16 + k * 1.9
        b.box(x, 0, 4.2, .3, .3, .3, 'lamp_w'); light(c, 'POINT', (x, 0, 4.0), 60, 'warm', .2)
    b.cyl((-16, 0, 4.4), (16, 0, 4.4), .03, .03, 4, 'rubber')
    for k in range(3): lamp_bar(c, -10 + k * 10, 0, H - .5, 20, 'y', e=400)
    for k in range(4): person(c, -10 + k * 6, 1 + (k % 2), k)
    c.target = Vector((-1, -1, 2))

@trade(4, 'Assay lab', 'Your ore goes under a scanner ring; its purity, weight and price light up on the screens round it before you agree to sell.')
def t04(c):
    c.scheme = SCHEMES['clean']
    W, D, H = 24, 20, 9
    room(c, W, D, H)
    b = c.b
    b.cyl((0, 0, 0), (0, 0, 1.0), 2.4, 2.4, 24, 'dark'); b.cyl((0, 0, 1.0), (0, 0, 1.1), 2.2, 2.2, 24, 'line_c')
    for z in (2.0, 3.0):
        ring_line(c, 0, 0, 2.6, .25, 'line_c', z=z)
    glb(c, 'Rocks/ore_cubic_3.glb', (0, 0, 1.2), 0, .5)
    for k, (x, kind) in enumerate(((-6, 'compare'), (0, 'prices'), (6, 'map'))):
        screen(c, (x, -D / 2 + .5, 4), 5, 3, '+y', kind)
    b.box(6, 4, 0, 4, 1.6, 1.0, 'dark')
    person(c, 4, 6, 2.4, 'suit2'); person(c, -3, 3, -1)
    light(c, 'POINT', (0, 0, 3), 400, 'cyan', .3)
    for k in range(2): lamp_bar(c, -5 + k * 10, 0, H - .5, 16, 'y', e=500)
    c.target = Vector((0, -1, 1.8))

@trade(5, 'Vending wall', 'A wall of lit glass cases, one module in each, with its price under it; tap a case and its arm hands the module down to the hatch.')
def t05(c):
    c.scheme = SCHEMES['black']
    W, D, H = 26, 20, 9
    room(c, W, D, H)
    b = c.b
    for i in range(6):
        for j in range(3):
            x, z = -10 + i * 3.6, 1.0 + j * 2.4
            b.box(x, -D / 2 + .6, z, 3.2, 1.2, 2.1, 'dark')
            quad(b, (x, -D / 2 + 1.22, z + 1.05), Vector((-1, 0, 0)), Vector((0, 0, 1)), 2.9, 1.8, 'glass', (0, 1, 0))
            module_box(c, x, -D / 2 + .6, z + .3, .9, ('paint_t', 'paint_o', 'paint_n', 'paint_m', 'paint_v', 'paint_y')[(i + j) % 6])
            b.box(x, -D / 2 + 1.25, z + .05, 1.4, .05, .25, 'scr_a')
            light(c, 'POINT', (x, -D / 2 + .9, z + 1.8), 25, 'white', .2)
    b.box(0, -D / 2 + 2, 0, 4, 1.2, .9, 'paint_y')
    for k in range(3): person(c, -4 + k * 3, 0 + k, pi + k * .3)
    for k in range(2): lamp_bar(c, -6 + k * 12, 0, H - .5, 16, 'y', e=300)
    c.target = Vector((0, -4, 3))

@trade(6, 'Warehouse', 'Tall racks of crated modules and parts; a picker robot runs on a rail between them and fetches what you buy while you watch.')
def t06(c):
    c.scheme = SCHEMES['grey']
    W, D, H = 34, 28, 14
    room(c, W, D, H)
    b = c.b
    for r in range(3):
        x = -11 + r * 9
        for lvl in range(4):
            b.box(x, -2, lvl * 3, 3.2, 20, .15, 'paint_y')
            for k in range(6): crate(c, x, -11 + k * 3.6, lvl * 3 + .15, 1.4 if (k + lvl + r) % 3 else 1.0, ('paint_t', 'paint_o', 'paint_n', 'paint_r')[(k + lvl) % 4])
        for k in range(6): b.box(x + 1.5 * (1 if k % 2 else -1), -12 + k * 4.2, 0, .2, .2, 12, 'beam')
    b.box(-6.5, -2, 12.5, .4, 24, .4, 'steel'); b.box(-6.5, 3, 8, 2, 2, 4.5, 'paint_o'); b.box(-6.5, 3, 7.4, 2.4, 2.4, .6, 'dark')
    screen(c, (-16.3, 6, 5), 6, 3, '+x', 'prices')
    for k in range(4): lamp_bar(c, -12 + k * 8, 0, H - .5, 24, 'y', e=900)
    person(c, -2, 10, 0)
    c.target = Vector((-2, -2, 4))

@trade(7, 'Clerk window', 'The Mining Office counter: numbered windows behind glass, a ticket display, a rope line and a sign that all sales are final. Dry, corporate, funny.')
def t07(c):
    c.scheme = SCHEMES['clean']
    W, D, H = 26, 20, 8
    room(c, W, D, H)
    b = c.b
    b.box(0, -D / 2 + 2.5, 0, W, 1.4, 1.1, 'wood')
    for k in range(4):
        x = -9 + k * 6
        quad(b, (x, -D / 2 + 3.25, 2.2), Vector((-1, 0, 0)), Vector((0, 0, 1)), 4.6, 2.2, 'glass', (0, 1, 0))
        b.box(x, -D / 2 + 3.2, 3.4, 4.8, .2, .4, 'beam'); text(c, '%d' % (k + 1), (x, -D / 2 + 3.4, 3.6), '+y', .45, 'scr_a')
        person(c, x, -D / 2 + 1.2, 0, 'suit')
    screen(c, (0, -D / 2 + .5, 5.4), 5, 1.6, '+y', 'blank'); text(c, 'NOW SERVING 247', (0, -D / 2 + .65, 5.4), '+y', .55, 'scr_g')
    text(c, 'ALL SALES ARE FINAL', (-9, -D / 2 + .7, 6.6), '+y', .45, 'line_w')
    for k in range(6):
        b.cyl((-6 + k * 2.4, 0, 0), (-6 + k * 2.4, 0, 1.0), .05, .05, 6, 'steel')
    b.cyl((-6, 0, .95), (6, 0, .95), .04, .04, 6, 'cloth2')
    for k in range(5): person(c, -4 + k * 2.2, 1.5, pi + c.rnd.uniform(-.3, .3), ('vest', 'suit2', 'suit', 'vest', 'suit2')[k])
    for k in range(3): lamp_bar(c, -8 + k * 8, -2, H - .3, 14, 'y', e=500)
    c.target = Vector((0, -3, 2))

@trade(8, 'Cargo transfer', 'Your ship is docked outside the glass wall; its hold opens and crates float on a tractor beam into the station hatch while the manifest counts them.')
def t08(c):
    c.scheme = SCHEMES['navy']
    W, D, H = 40, 24, 10
    b = c.b
    floor(c, W, D, tile=3); walls(c, W, D, H, back=False)
    b.box(0, -D / 2 - .2, 0, W, .4, 1.0, c.scheme[1])
    quad(b, (0, -D / 2, 5.5), Vector((-1, 0, 0)), Vector((0, 0, 1)), W, 9, 'glass', (0, 1, 0))
    for k in range(7): b.box(-W / 2 + k * W / 6, -D / 2, 0, .4, .5, H, 'beam')
    stars(c, -260, 260, -120, 60, -260, 260)
    ship(c, 'nano', (-30, -D / 2 - 70, -30), rz=pi / 2)
    for k in range(6):
        b.box(-6 + k * 1.5, -D / 2 - 14 + k * 2.4, -9 + k * 1.6, 1.4, 1.4, 1.4, ('paint_o', 'paint_t')[k % 2])
    b.box(-2, -D / 2 - 8, -4, 2.4, 16, 2.4, 'field')
    b.box(-2, -D / 2 + 1, 0, 4, 2, 2.4, 'dark'); stripes(c, -2, -D / 2 + 3, 5, .8, 6)
    screen(c, (8, -D / 2 + 3, 2), 5, 2.6, '+y', 'prices', stand=True)
    for k in range(3): person(c, 4 + k * 2, 0 - k, pi + .3 * k)
    light(c, 'AREA', (0, -60, 40), 120000, 'frost', (80, 40))
    for k in range(3): lamp_bar(c, -12 + k * 12, 0, H - .5, 16, 'y', e=600)
    c.target = Vector((0, -10, 0))

@trade(9, 'Auction ring', 'A round pit with tiers of screens round it and one module turning on the pedestal in the middle: today\'s rare lot.')
def t09(c):
    c.scheme = SCHEMES['black']
    W, D, H = 32, 32, 12
    room(c, W, D, H)
    b = c.b
    for k in range(3):
        ring_line(c, 0, 0, 6 + k * 2.4, 2.2, ('floor2', 'floor', 'floor2')[k], z=.4 + k * .5)
    b.cyl((0, 0, 0), (0, 0, 1.2), 1.4, 1.4, 20, 'dark'); b.cyl((0, 0, 1.2), (0, 0, 1.3), 1.3, 1.3, 20, 'line_o')
    module_box(c, 0, 0, 1.3, 1.6, 'paint_v', 'line_o')
    for k in range(10):
        a = 2 * pi * k / 10
        x, y = 12 * math.cos(a), 12 * math.sin(a)
        if y > 6 and x > 0: continue
        person(c, x, y, a + pi / 2)
    for k in range(3): screen(c, (-10 + k * 10, -D / 2 + .5, 5), 8, 4, '+y', ('prices', 'ship', 'prices')[k])
    spot(c, (0, 0, H - 1), (0, 0, 1), 3000, 'warm', 24)
    for k in range(2): lamp_bar(c, -8 + k * 16, 0, H - .5, 24, 'y', e=250)
    c.target = Vector((0, -2, 2))

@trade(10, 'Pedestal hall', 'Modules on lit pedestals in rows, each with a price plate, like a museum shop; the better the module, the further back it stands.')
def t10(c):
    c.scheme = SCHEMES['black']
    W, D, H = 30, 26, 9
    room(c, W, D, H)
    b = c.b
    for i in range(4):
        for j in range(3):
            x, y = -9 + i * 6, -7 + j * 6
            b.cyl((x, y, 0), (x, y, 1.1), .8, .7, 16, 'dark'); b.cyl((x, y, 1.1), (x, y, 1.15), .72, .72, 16, ('line_c', 'line_g', 'line_o')[j])
            module_box(c, x, y, 1.15, .9, ('paint_t', 'paint_o', 'paint_n', 'paint_v')[i])
            b.box(x, y + 1.0, 0, 1.2, .1, .5, 'scr_a')
            spot(c, (x, y, H - .5), (x, y, 1.5), 2500, 'white', 26)
    for k in range(3): person(c, -6 + k * 5, 9, pi + k)
    for k in range(2): lamp_bar(c, -8 + k * 16, 0, H - .5, 22, 'y', e=150)
    c.world = .9
    c.target = Vector((0, -1, 1.5))

@trade(11, 'Scale and furnace', 'Ore is tipped onto a giant scale; past it a furnace glows and pours; the weight and the price shine on the furnace hood.')
def t11(c):
    c.scheme = SCHEMES['rust']
    W, D, H = 34, 28, 14
    room(c, W, D, H)
    b = c.b
    b.box(-4, 2, 0, 8, 8, .8, 'steel'); b.box(-4, 2, .8, 8.2, 8.2, .1, 'hazard')
    for k in range(40):
        b.ico(1, c.rnd.uniform(.3, .7), lambda *a: 'ore_i', center=(-4 + c.rnd.uniform(-3, 3), 2 + c.rnd.uniform(-3, 3), 1.2 + c.rnd.uniform(0, .8)), seed=k)
    b.box(6, -8, 0, 8, 6, 8, 'dark'); b.box(6, -5, 3, 4, .2, 2, 'molten'); b.box(6, -8, 8, 9, 7, 3, 'beam')
    b.cyl((6, -4.8, 3.2), (6, -2, .2), .3, .5, 8, 'molten')
    light(c, 'POINT', (6, -3, 3), 4000, 'amber', .6)
    screen(c, (6, -4.4, 9.5), 6, 1.8, '+y', 'prices')
    for k in range(3): person(c, -10 + k * 2, 8 - k, k, 'vest')
    for k in range(3): lamp_bar(c, -10 + k * 10, 0, H - .5, 22, 'y', e=500)
    c.target = Vector((0, -2, 2.5))

@trade(12, 'Crane yard', 'A magnet crane swings ore bins from the cargo stacks to the station; bins colour-coded by ore, prices on the crane cab\'s screen.')
def t12(c):
    c.scheme = SCHEMES['rust']
    W, D, H = 50, 40, 20
    floor(c, W, D, tile=5); walls(c, W, D, H, ribs=6)
    b = c.b
    cols = ['ore_i', 'ore_c', 'ore_t', 'ore_v', 'ore_g']
    for i in range(5):
        for j in range(3):
            for lvl in range(1 + (i + j) % 3):
                b.box(-18 + i * 5, -12 + j * 5, lvl * 2.2, 4, 4, 2, cols[i], chamfer=.2)
    b.box(10, -16, 0, 2, 2, 16, 'paint_y'); b.box(4, -16, 15, 22, 2, 1.6, 'paint_y'); b.box(12, -14, 13, 3, 2.4, 2.5, 'dark')
    screen(c, (12, -12.7, 14.2), 2.4, 1.4, '+y', 'prices')
    b.cyl((-2, -16, 15), (-2, -10, 6), .05, .05, 4, 'steel'); b.cyl((-2, -10, 6), (-2, -10, 5.4), 1.2, 1.2, 12, 'dark')
    b.box(-2, -10, 3, 4, 4, 2, 'ore_v', chamfer=.2)
    for k in range(4): lamp_bar(c, -18 + k * 12, 0, H - .5, 30, 'y', e=2000)
    person(c, 14, 6, 2)
    c.target = Vector((-2, -4, 4))

@trade(13, 'Tube office', 'Pneumatic tubes cross the ceiling and drop canisters on the clerks\' desks: your sale travels as a capsule through the station.')
def t13(c):
    c.scheme = SCHEMES['clean']
    W, D, H = 26, 22, 9
    room(c, W, D, H)
    b = c.b
    for k in range(5):
        b.pipe([(-12, -10 + k * 4, 7), (6 - k * 2, -10 + k * 4, 7), (6 - k * 2, -10 + k * 4, 1.6)], .25, 'paint_y', 10, 'steel')
        b.cyl((-6 + k, -10 + k * 4, 6.75), (-4.8 + k, -10 + k * 4, 6.75), .2, .2, 10, 'paint_y')
    for k in range(5):
        x, y = 6 - k * 2, -10 + k * 4
        b.box(x, y, 0, 2.4, 1.2, .8, 'wood'); person(c, x, y - 1.1, 0, 'suit')
    screen(c, (-12.3, 0, 3.5), 5, 3, '+x', 'prices')
    for k in range(3): lamp_bar(c, -8 + k * 8, 0, H - .3, 18, 'y', e=500)
    c.target = Vector((-1, -2, 2.5))

@trade(14, 'Frontier bar', 'A dim bar at the edge of space: stools, a long counter, the prices on a holo menu over the bottles; the barkeep buys your ore.')
def t14(c):
    c.scheme = SCHEMES['black']
    W, D, H = 24, 20, 7
    room(c, W, D, H)
    b = c.b
    b.box(-2, -D / 2 + 3, 0, 16, 1.4, 1.1, 'wood'); b.box(-2, -D / 2 + 3, 1.1, 16.4, 1.6, .1, 'steel')
    for k in range(7): b.cyl((-8 + k * 2.2, -D / 2 + 4.6, 0), (-8 + k * 2.2, -D / 2 + 4.6, .8), .3, .3, 10, 'cloth2')
    for k in range(20): b.cyl((-9 + k * .9, -D / 2 + .8, 2.2 + (k % 2) * .9), (-9 + k * .9, -D / 2 + .8, 2.6 + (k % 2) * .9), .12, .12, 8, ('glass', 'paint_m', 'paint_r')[k % 3])
    b.box(-2, -D / 2 + 1, 4.4, 10, .1, 2, 'holo')
    screen(c, (-2, -D / 2 + 1.1, 4.4), 9, 1.6, '+y', 'prices', frame='dark', m_bg='screen_k')
    person(c, -2, -D / 2 + 1.9, 0, 'suit'); person(c, -5, -D / 2 + 5, pi, 'vest'); person(c, 2, -D / 2 + 5, pi, 'suit2')
    for k in range(4): b.box(-8 + k * 4, -D / 2 + 2, 5.5, .4, .4, .4, 'lamp_r'); light(c, 'POINT', (-8 + k * 4, -D / 2 + 2.5, 5.2), 120, 'red', .2)
    for k in range(2): lamp_bar(c, -6 + k * 12, 2, H - .3, 14, 'y', e=180, col='warm')
    c.world = .9
    c.target = Vector((-2, -5, 2))

@trade(15, 'Barter table', 'A round holo table: your cargo glows on your side, the station\'s stock on the other; drag goods across to trade.')
def t15(c):
    c.scheme = SCHEMES['navy']
    W, D, H = 24, 22, 8
    room(c, W, D, H)
    b = c.b
    b.cyl((0, 0, 0), (0, 0, 1.0), 4, 4, 32, 'dark'); b.cyl((0, 0, 1.0), (0, 0, 1.08), 3.8, 3.8, 32, 'line_c')
    for k in range(6):
        b.box(-2.4 + (k % 3) * .9, -1 + (k // 3) * .9, 1.3, .6, .6, .6, 'holo_o')
        b.box(1.0 + (k % 3) * .9, -1 + (k // 3) * .9, 1.3, .6, .6, .6, 'holo')
    b.box(0, 0, 1.1, .05, 6, 1.4, 'holo')
    for k in range(4): person(c, 4.8 * math.cos(k * 1.4 + 1), 4.8 * math.sin(k * 1.4 + 1), k * 1.4 + 1 + pi / 2, ('vest', 'suit2')[k % 2])
    screen(c, (0, -D / 2 + .5, 4), 8, 3, '+y', 'prices')
    light(c, 'POINT', (0, 0, 2.5), 600, 'cyan', .5)
    lamp_bar(c, 0, 0, H - .3, 10, 'y', e=200)
    c.target = Vector((0, -1, 1.4))

@trade(16, 'Drone port', 'Delivery drones lift modules from a tower of slots and fly them out to your docked ship; the screen tracks each drone and its price.')
def t16(c):
    c.scheme = SCHEMES['teal']
    W, D, H = 40, 32, 18
    room(c, W, D, H)
    b = c.b
    for i in range(3):
        for lvl in range(5):
            b.box(-14, -8 + i * 4, lvl * 3, 3, 3, .2, 'beam'); module_box(c, -14, -8 + i * 4, lvl * 3 + .2, 1.3, ('paint_t', 'paint_o', 'paint_n')[(i + lvl) % 3])
    b.box(-14, -4, 0, .4, 14, 15, 'paint_y')
    for k in range(5):
        x, y, z = -8 + k * 4, -4 + k * 1.5, 6 + k * 1.2
        b.box(x, y, z, 1.4, 1.4, .3, 'dark')
        for sx in (-1, 1):
            for sy in (-1, 1): b.cyl((x + sx * .9, y + sy * .9, z + .3), (x + sx * .9, y + sy * .9, z + .35), .5, .5, 10, 'glass')
        module_box(c, x, y, z - .9, .8, 'paint_t')
        b.box(x, y, z + .3, .2, .2, .2, 'lamp_r')
    screen(c, (-19.3, 6, 6), 8, 4, '+x', 'map')
    for k in range(3): lamp_bar(c, -12 + k * 12, 0, H - .5, 26, 'y', e=1500)
    c.target = Vector((-4, -2, 6))

@trade(17, 'Manifest wall', 'A wall pinned with paper manifests and stamped receipts; a clerk stamps yours with a heavy machine. The Mining Office runs on paper.')
def t17(c):
    c.scheme = SCHEMES['clean']
    W, D, H = 24, 20, 8
    room(c, W, D, H)
    b = c.b
    for i in range(14):
        for j in range(5):
            if c.rnd.random() < .2: continue
            quad(b, (-9.5 + i * 1.4 + c.rnd.uniform(-.1, .1), -D / 2 + .6, 1.6 + j * 1.1), Vector((-1, 0, 0)), Vector((0, 0, 1)), .9, 1.0, ('line_w', 'scr_w')[c.rnd.random() < .3], (0, 1, 0))
            if c.rnd.random() < .35: quad(b, (-9.5 + i * 1.4 + .2, -D / 2 + .62, 1.5 + j * 1.1), Vector((-1, 0, 0)), Vector((0, 0, 1)), .3, .3, 'line_r', (0, 1, 0))
    b.box(0, -2, 0, 6, 2, .9, 'wood'); b.box(1.5, -2, .9, 1.2, 1.2, 1.4, 'paint_r'); b.box(1.5, -2, 2.3, 1.4, 1.4, .3, 'beam')
    person(c, 0, -3.4, 0, 'suit'); person(c, 0, .5, pi, 'vest')
    for k in range(3): lamp_bar(c, -8 + k * 8, 0, H - .3, 16, 'y', e=500)
    c.target = Vector((0, -4, 2.5))

@trade(18, 'Ore sorter', 'Conveyors sort your ore by colour into bins; each bin shows its ore and today\'s price, so you see what your hold was worth.')
def t18(c):
    c.scheme = SCHEMES['teal']
    W, D, H = 36, 28, 12
    room(c, W, D, H)
    b = c.b
    b.box(-6, -6, 0, 2, 24, 1.2, 'dark'); b.box(-6, -6, 1.2, 1.8, 24, .08, 'rubber')
    cols = ['ore_i', 'ore_c', 'ore_t', 'ore_v', 'ore_g', 'ore_b']
    for k in range(6):
        y = -14 + k * 3.4
        b.box(-1, y, 0, 6, 1.4, .9, 'dark'); b.box(-1, y, .9, 5.8, 1.2, .06, 'rubber')
        b.box(5, y, 0, 3, 2.8, 2.4, 'paint_y'); b.box(5, y, 2.4, 2.6, 2.4, .2, cols[k])
        screen(c, (6.6, y, 1.4), 1.6, .9, '+x', 'prices')
        for i in range(4): b.ico(1, .25, lambda *a, kk=k: cols[kk], center=(-3 + i * 1.3, y, 1.2), seed=k * 7 + i)
    for i in range(14): b.ico(1, .25, lambda *a, ii=i: cols[ii % 6], center=(-6, -16 + i * 1.6, 1.5), seed=100 + i)
    for k in range(4): lamp_bar(c, -12 + k * 8, 0, H - .5, 22, 'y', e=800)
    person(c, 10, 8, 2.5)
    c.target = Vector((0, -3, 2))

@trade(19, 'Back room', 'Past a curtain: one lamp over a table, crates of alien salvage with an odd glow, a dealer who does not ask questions.')
def t19(c):
    c.scheme = SCHEMES['black']
    W, D, H = 18, 16, 6
    room(c, W, D, H)
    b = c.b
    b.box(0, 0, 0, 3, 2, .9, 'wood')
    for k in range(3): b.box(-.8 + k * .8, 0, .9, .5, .5, .3, ('ore_v', 'ore_g', 'ore_b')[k])
    b.cyl((0, 0, H), (0, 0, 3.2), .02, .02, 4, 'rubber'); b.cyl((0, 0, 3.2), (0, 0, 2.8), .2, .7, 12, 'dark', cap1='lamp_w')
    light(c, 'SPOT', (0, 0, 2.7), 5000, 'warm', 80, (0, 0, 0))
    for k in range(6): crate(c, -6 + (k % 3) * 1.6, -5 + (k // 3) * 1.6, 0, 1.4, 'paint_r', k)
    for k in range(3): b.box(-6 + k * 1.6, -5, 1.4, .5, .5, .1, 'ore_v')
    light(c, 'POINT', (-4.4, -4.4, 2), 80, 'lilac', .3)
    b.box(6, -7.6, 0, 4, .1, 5, 'cloth2')
    person(c, 0, -1.6, 0, 'suit'); person(c, 0, 1.6, pi, 'vest')
    light(c, 'AREA', (0, 0, H - .2), 1500, 'lilac', (14, 12))
    c.world = .9
    c.target = Vector((0, -1, 1.2))

@trade(20, 'Kiosk', 'One terminal pillar in a quiet corridor; through the long window your ship waits at the dock. Fast and plain: the shop without a place.')
def t20(c):
    c.scheme = SCHEMES['clean']
    W, D, H = 30, 10, 6
    b = c.b
    floor(c, W, D, tile=2); walls(c, W, D, H, back=False)
    b.box(0, -D / 2 - .2, 0, W, .4, .8, 'steel'); b.box(0, -D / 2 - .2, H - .4, W, .4, .4, 'steel')
    quad(b, (0, -D / 2, H / 2), Vector((-1, 0, 0)), Vector((0, 0, 1)), W, H - 1.2, 'glass', (0, 1, 0))
    for k in range(6): b.box(-W / 2 + k * W / 5, -D / 2, 0, .3, .4, H, 'steel')
    stars(c, -260, 260, -120, 60, -260, 260)
    ship(c, 'micro', (-30, -D / 2 - 70, -30), rz=pi / 2)
    b.box(3, 0, 0, 1.0, .8, 1.9, 'dark'); screen(c, (3, .45, 1.5), .9, 1.0, '+y', 'prices')
    person(c, 3, 1.6, pi, 'vest'); person(c, -8, 2, 1.2, 'suit2')
    for k in range(3): lamp_bar(c, -10 + k * 10, 0, H - .2, 4, 'x', e=250)
    light(c, 'AREA', (0, -60, 40), 120000, 'frost', (80, 40))
    c.target = Vector((0, -10, 0))

# ---------------------------------------------------------------- main
def main():
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['garage', '1']
    kind, which = args[0], args[1] if len(args) > 1 else 'all'
    reg = GARAGES if kind == 'garage' else TRADES
    out = args[2] if len(args) > 2 else os.path.join(ROOT, 'design', 'renders', 'r6', kind)
    os.makedirs(out, exist_ok=True)
    ids = sorted(reg) if which == 'all' else [int(x) for x in which.split(',')]
    for n in ids:
        title, idea, fn = reg[n]
        kit.scene(); make_mats()
        c = Ctx(kind, n)
        if kind == 'trade': c.pull, c.world = .8, .45
        fn(c)
        render(c, os.path.join(out, '%02d.webp' % n))
        print('R6 %s %02d %s | %s' % (kind, n, title, idea), flush=True)

if __name__ == '__main__':
    main()
