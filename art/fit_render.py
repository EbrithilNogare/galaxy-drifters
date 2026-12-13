# Straight top-down, orthographic pictures for the Fit screen proposals (design/proposals.html, round 3): every deck of one ship and the module,
# gun and thruster models, at an exact number of pixels a grid cell, so a module picture fits its grid cell to the pixel. Transparent background.
# blender -b --factory-startup -P fit_render.py -- <ship> <out dir> [px per cell]
# Writes <ship>_deck<n>.png, <module id>.png and meta.json (px per cell; for each deck the pixel of the grid's top-left corner and the grid size).
import sys, os, math, json
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, fleet, shipkit, catalog

args = sys.argv[sys.argv.index('--') + 1:]
sid, OUT = args[0], args[1]
PPC = int(args[2]) if len(args) > 2 else 96
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
kit.materials()
catalog.materials()
S = shipkit.Ship(sid)

sc.render.engine = 'CYCLES'
sc.cycles.device = 'CPU'; sc.cycles.samples = 32; sc.cycles.use_denoising = True
sc.cycles.max_bounces = 2; sc.cycles.diffuse_bounces = 1; sc.cycles.glossy_bounces = 1
sc.view_settings.view_transform = 'Standard'
sc.render.film_transparent = True
sc.render.image_settings.color_mode = 'RGBA'
w = bpy.data.worlds.new('w'); sc.world = w
try: w.use_nodes = True
except Exception: pass
w.node_tree.nodes['Background'].inputs[0].default_value = (*kit.lin('#07080b'), 1)

def sun(name, energy, rot, color=(1, 1, 1)):
    l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'SUN')); sc.collection.objects.link(l)
    l.data.energy = energy; l.data.color = color; l.rotation_euler = [math.radians(a) for a in rot]
    return l
key = sun('key', 3.2, (35, -25, 35), (1, .96, .9)); fill = sun('fill', .9, (70, 30, 200), (.7, .8, 1)); amb = sun('amb', .5, (0, 0, 0))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.clip_end = 5000; cam.rotation_euler = (0, 0, 0)

def tree(o): return [o] + list(o.children_recursive)
def bounds(obs):
    bpy.context.view_layer.update()
    pts = [x.matrix_world @ Vector(c) for o in obs for x in tree(o) if x.type == 'MESH' for c in x.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])

def shot(name, obs, cx, cy, wc, hc, top):
    """Looks straight down at (cx, cy); the picture is wc x hc cells, PPC pixels a cell."""
    vis = {x for o in obs for x in tree(o)}
    for o in sc.objects:
        if o.type in ('MESH', 'EMPTY'): o.hide_render = o not in vis
    sc.render.resolution_x, sc.render.resolution_y = round(wc * PPC), round(hc * PPC)
    cam.data.sensor_fit = 'HORIZONTAL' if wc >= hc else 'VERTICAL'
    cam.data.ortho_scale = max(wc, hc)
    cam.location = (cx, cy, top + 50)
    sc.render.filepath = os.path.join(OUT, name + '.png'); bpy.ops.render.render(write_still=True)

meta = {'ppc': PPC, 'ship': sid, 'grid': [S.gw, S.gh], 'decks': [], 'parts': {}}

# the decks, lit by their own light anchors as in check.py
floors = [fleet.build('%s_floor_%d' % (sid, f)) for f in range(S.floors)]
for f, objs in enumerate(floors):
    for o in objs: o.location.x += 40 * f                 # side by side, so each deck has only its own lamps
bpy.context.view_layer.update()
lights, M = shipkit.gdd('art.lights'), S.m
for e in [o for o in sc.objects if o.type == 'EMPTY' and o.name.startswith('light_')]:
    col, rng = lights[e.name.split('_')[1]]
    l = bpy.data.objects.new('L', bpy.data.lights.new('L', 'POINT')); sc.collection.objects.link(l)
    l.data.color = kit.lin(col); l.data.energy = 30; l.data.shadow_soft_size = .15
    try: l.data.use_custom_distance = True; l.data.cutoff_distance = rng / M
    except Exception: pass
    l.location = e.matrix_world.translation
key.data.energy, fill.data.energy, amb.data.energy = .5, .2, .25
for f, objs in enumerate(floors):
    lo, hi = bounds(objs)
    X = 40 * f
    wc, hc = 2 * math.ceil(max(X - lo.x, hi.x - X) + .5), 2 * math.ceil(max(-lo.y, hi.y) + .5)   # centred on the grid, whole cells
    shot('%s_deck%d' % (sid, f + 1), objs, X, 0, wc, hc, hi.z)
    # the grid box is x +-gw/2, y +-gh/2 round the origin (shipkit); +y (the bow) is up in the picture
    meta['decks'].append({'file': '%s_deck%d.png' % (sid, f + 1), 'size': [wc * PPC, hc * PPC],
                          'gridTopLeft': [(wc / 2 - S.gw / 2) * PPC, (hc / 2 - S.gh / 2) * PPC]})
for g in floors:
    for o in g: o.location.z -= 2000

# the parts, each in a frame of whole cells (its footprint), lit as in review.py
key.data.energy, fill.data.energy, amb.data.energy = 3.2, .9, .5
for mid in [m for m in catalog.ids('all') if m.startswith('module_') or m in ('gun_laser', 'gun_heavy', 'thruster')]:
    ob = catalog.build(mid)
    lo, hi = bounds([ob])
    c = (lo + hi) / 2
    wc, hc = max(1, math.ceil(hi.x - lo.x - .1)), max(1, math.ceil(hi.y - lo.y - .1))   # a module is a few hundredths under its cells; a gun pokes out
    shot(mid, [ob], c.x, c.y, wc, hc, hi.z)
    meta['parts'][mid] = {'cells': [wc, hc], 'extent': [round(hi.x - lo.x, 3), round(hi.y - lo.y, 3)]}
    for x in tree(ob): x.hide_render = True
    ob.location.z -= 1000

json.dump(meta, open(os.path.join(OUT, 'meta.json'), 'w'), indent=1)
print('FIT_RENDER', json.dumps(meta))
