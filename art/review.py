# Check pictures of catalog models (docs/design/11-models.md): every model from the game camera and at 3/4, and one line-up
# of the family at true size beside the Max Fighter. Then: python3 sheet.py <out dir> <out.png> catalog "<title>"
# blender -b --factory-startup -P review.py -- <family|group|id> <out dir> [no-lineup] [far]   (far: camera 3.3 instead of 2.6, nothing cropped; the design doc's stills)
import sys, os, math, json
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, catalog

args = sys.argv[sys.argv.index('--') + 1:]
which, OUT = args[0], args[1]
FAR = 3.3 if 'far' in args else 2.6
lineup = 'no-lineup' not in args and which not in ('gear', 'space')   # too small or not to scale
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
catalog.materials()

sc.render.engine = 'CYCLES'               # EEVEE runs on software GL here: about 1 min a picture; Cycles on the CPU: seconds
sc.cycles.device = 'CPU'; sc.cycles.samples = 24; sc.cycles.use_denoising = True
sc.cycles.max_bounces = 2; sc.cycles.diffuse_bounces = 1; sc.cycles.glossy_bounces = 1
sc.render.resolution_x, sc.render.resolution_y = 480, 360
sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w'); sc.world = w
try: w.use_nodes = True
except Exception: pass
w.node_tree.nodes['Background'].inputs[0].default_value = (*kit.lin('#07080b'), 1)
def sun(name, energy, rot, color=(1, 1, 1)):
    l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'SUN')); sc.collection.objects.link(l)
    l.data.energy = energy; l.data.color = color; l.rotation_euler = [math.radians(a) for a in rot]
sun('key', 3.2, (35, -25, 35), (1, .96, .9)); sun('fill', .9, (70, 30, 200), (.7, .8, 1)); sun('amb', .5, (0, 0, 0))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.clip_end = 5000

def tree(o): return [o] + list(o.children_recursive)
def bounds(obs):
    bpy.context.view_layer.update()
    pts = [x.matrix_world @ Vector(c) for o in obs for x in tree(o) if x.type == 'MESH' for c in x.bound_box]
    lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
    return (lo + hi) / 2, max((hi - lo).length / 2, .3)
def shot(key, obs, d, zoom=1.0):
    vis = {x for o in obs for x in tree(o)}
    for o in sc.objects:
        if o.type in ('MESH', 'EMPTY'): o.hide_render = o not in vis
    ctr, rad = bounds(obs)
    d = Vector(d).normalized(); cam.data.lens = 50
    cam.location = ctr + d * rad * FAR * zoom
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(OUT, key + '.png'); bpy.ops.render.render(write_still=True)

TOP, Q = (0, -.42, .91), (-.62, -.55, .55)    # the game camera; a 3/4 view from the front left
ORES = [r['color'] for r in catalog.shipkit.gdd('resources') if r['src'] == 'asteroid']
cells, built = [], []
for n, mid in enumerate(catalog.ids(which)):
    kit.mat('vein', ORES[n % len(ORES)], emit=1.2)      # the game sets the mineral's colour
    ob = catalog.build(mid)
    built.append(ob)
    m = ob['cells'] * 7.27
    label = '%s  %.1f cells = %s  %d tris%s' % (mid, ob['cells'], ('%.0f m' % m) if m >= 10 else ('%.1f m' % m), ob['tris'], '' if ob['ok'] else '  OVER')
    shot(mid + '_top', [ob], TOP); shot(mid + '_q', [ob], Q, .9)
    cells.append([label + '  (game camera)', mid + '_top']); cells.append(['3/4', mid + '_q'])
    for x in tree(ob): x.hide_render = True
    ob.location.z -= 1000 + 200 * len(built)

if lineup and len(built) > 1:
    import fleet
    ref = fleet.build('maxf')                     # the Max Fighter for scale (100 m wide)
    x = 0
    for group in [ref] + [[o] for o in built]:
        ctr, rad = bounds(group)
        for o in group: o.location += Vector((x + rad - ctr.x, -ctr.y, -ctr.z))
        x += 2 * rad + 1
    sc.render.resolution_x = 1920
    shot('lineup', ref + built, (0, -.25, 1), 1.1)
    sc.render.resolution_x = 480
    cells.insert(0, ['Line-up at true size, the Max Fighter (100 m) on the left', 'lineup'])
json.dump({'cells': cells}, open(os.path.join(OUT, 'meta.json'), 'w'))
print('REVIEW_DONE', OUT, len(built))
