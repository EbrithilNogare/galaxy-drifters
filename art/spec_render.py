# The two pictures of every model for the Models page (docs/design/06-art-style.md -> Model spec): design/renders/spec/<id>_top.webp (the game
# camera's angle) and <id>_q.webp (3/4 from the front left), in the game's look (kit.studio) with the final AO (GD_AO=dev for a quick look).
# blender -b --factory-startup -P art/spec_render.py -- [id ...]      (nothing = every spec in art/specs, and <ship>_inside: deck 1 of the ships planned like real places, INSIDE)
# Ships: 720 x 540, the player's ship (detail layer, guns, thrusters) in the steel look, framed as check.py frames them; other models: 480 x 360,
# framed as review.py's far stills (nothing cropped); rocks with their veins in the colour of the first mineral that has their look (iron for the others).
import sys, os, time
import bpy
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kit, catalog, fleet, shipkit

if 'GD_AO' not in os.environ: kit.AO_MODE = 'final'           # the published pictures carry the game's AO
INSIDE = {'nano': (900, 1300), 'micro': (1200, 1240), 'mili': (1300, 1200), 'mids': (1200, 1300), 'midt': (1400, 1300), 'bigs': (1400, 1300), 'bigt': (1300, 1300), 'max': (1500, 1300), 'maxs': (1400, 1300), 'maxt': (1400, 1300), 'maxf': (1500, 1200)}                  # ship: size of its deck's picture
OUT = os.path.join(HERE, '..', 'design', 'renders', 'spec')
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
ids = args or sorted(f[:-3] for f in os.listdir(os.path.join(HERE, 'specs')) if f.endswith('.md')) + [i + '_inside' for i in INSIDE]
sc = kit.scene()
kit.studio()
sc.render.image_settings.file_format = 'WEBP'; sc.render.image_settings.quality = 82
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 50; cam.data.clip_start = .02; cam.data.clip_end = 5000
look = {l['id']: l for l in shipkit.gdd('paints')}['steel']
for n, c in (('paint_1', look['color']), ('paint_2', look['accent'])):         # the game's tint, as check.py paints it
    kit.mat(n, c); kit.mat(n + '_dark', kit.darken(c))
res = [r for r in kit.gdd('resources') if r['src'] == 'asteroid']
by_look = {}
for r in res:
    if r.get('look'): by_look.setdefault(r['look'], r['color'])   # the first (lowest) mineral of a look: Copper for nodes, not white Titanium
TOP, Q = Vector((0, -.42, .91)).normalized(), Vector((-.62, -.55, .55)).normalized()

def tree(o): return [o] + list(o.children_recursive)
def shot(name, obs, d, dist_k, size):
    """obs alone in the picture, the camera along d at dist_k times the bounding radius from its middle."""
    shown = {x for o in obs for x in tree(o)}
    for o in sc.objects:
        if o.type in ('MESH', 'EMPTY'): o.hide_render = o not in shown
    bpy.context.view_layer.update()
    pts = [x.matrix_world @ Vector(c) for x in shown if x.type == 'MESH' for c in x.bound_box]
    lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
    ctr, rad = (lo + hi) / 2, max((hi - lo).length / 2, .3)
    sc.render.resolution_x, sc.render.resolution_y = size
    cam.location = ctr + d * rad * dist_k
    cam.data.clip_start = rad * dist_k * .01                     # a near plane far enough for EEVEE's depth (else flat decals flicker on big models)
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
    kit.render(os.path.join(OUT, name + '.webp'))

ships = set(fleet.DESIGNS)
models = set(catalog.ids('all'))
t0 = time.time()
for mid in ids:
    if mid in ships:
        obs = fleet.build(mid)
        shot(mid + '_top', obs, TOP, 3.1, (720, 540)); shot(mid + '_q', obs, Vector((-.62, .55, .55)).normalized(), 3.1, (720, 540))
    elif mid.endswith('_inside'):
        obs = fleet.build(mid[:-7] + '_floor_0', people=True)
        shot(mid + '_top', obs, TOP, 2.6, INSIDE[mid[:-7]]); shot(mid + '_q', obs, Vector((.35, -.6, .75)).normalized(), 2.2, (1400, 1000))
    elif mid in models:
        kit.vein(by_look.get(mid.split('_')[1], res[0]['color']) if mid.startswith('ore_') else res[0]['color'])
        obs = [catalog.build(mid, picture=True)]
        shot(mid + '_top', obs, TOP, 3.3, (480, 360)); shot(mid + '_q', obs, Q, 3.3 * .9, (480, 360))
    else:
        print('SKIP', mid, '(not a ship or a catalog model)'); continue
    for o in [x for o in obs for x in tree(o)]: bpy.data.objects.remove(o, do_unlink=True)
    for o in [o for o in sc.objects if o.type in ('MESH', 'EMPTY')]: bpy.data.objects.remove(o, do_unlink=True)   # what the build made besides
    print('SPEC_RENDER', mid, flush=True)
print('SPEC_RENDER_DONE %d ids in %.0f s (AO %s)' % (len(ids), time.time() - t0, kit.AO_MODE))
