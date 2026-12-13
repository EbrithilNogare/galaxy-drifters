# One contact sheet of a model in the game's views (docs/design/06-art-style.md -> Check a model): the game camera (perspective,
# above and a little behind, art.camera), and orthographic top, side (from the right) and front (from the nose) views, each labelled.
# blender -b --factory-startup -P art/render_views.py -- <id> [--out dir] [--plain] [--zoom k --at x,y]   -> <dir>/<id>.png (default dir: out/views, not committed)
# --zoom k: k times closer, round the point --at x,y (cells; default the middle): a close-up of one place.
# A ship id shows the player's ship (hull, detail layer, guns, thrusters; --plain: without the detail layer, as other pilots see it);
# <ship>_floor_<n> one floor; every catalog id (art/catalog.py) as built for the game.
import sys, os, math
import bpy
import numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, catalog, fleet

args = sys.argv[sys.argv.index('--') + 1:]
mid = args[0]
OUT = args[args.index('--out') + 1] if '--out' in args else os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'out', 'views')
PLAIN = '--plain' in args
ZOOM = float(args[args.index('--zoom') + 1]) if '--zoom' in args else 1.0
AT = [float(v) for v in args[args.index('--at') + 1].split(',')] if '--at' in args else None
W, H = 720, 540
os.makedirs(OUT, exist_ok=True)
sc = kit.scene()
kit.studio(res=(W, H), samples=24)

def build():
    sid = mid.split('_floor_')[0]
    if sid in fleet.DESIGNS:
        obs = fleet.build(mid)
        if '_floor_' not in mid and PLAIN: obs = [o for o in obs if not o.name.endswith('_detail')]
        return obs
    return [catalog.build(mid)]

roots = build()
bpy.context.view_layer.update()
meshes = [o for r in roots for o in [r] + list(r.children_recursive) if o.type == 'MESH']
pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
ctr, ext = (lo + hi) / 2, hi - lo
rad = max(ext.length / 2, .3)
if AT: ctr = Vector((AT[0], AT[1], ctr.z))
rad /= ZOOM

cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.clip_start = .01; cam.data.clip_end = rad * 40
label_mat = bpy.data.materials.new('label'); label_mat.use_nodes = True
em = label_mat.node_tree.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = (*kit.lin(kit.PALETTE['pale']), 1); em.inputs[1].default_value = 1
label_mat.node_tree.links.new(em.outputs[0], label_mat.node_tree.nodes['Material Output'].inputs[0])

def label(text, half_w, half_h, depth):
    """A caption in the top-left corner of the picture: a text object fixed to the camera."""
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = text; cu.size = half_h * .075
    t = bpy.data.objects.new('t', cu); sc.collection.objects.link(t); t.data.materials.append(label_mat)
    t.parent = cam; t.location = (-half_w * .95, half_h * .86, -depth)
    return t

def shot(key, text, d, ortho, up=(0, 0, 1)):
    d = Vector(d).normalized()
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y' if abs(d.z) < .99 else 'Y').to_euler()
    if abs(d.z) > .999: cam.rotation_euler = (0, 0, 0)                  # straight down: north (+Y, the nose) up
    if ortho:
        cam.data.type = 'ORTHO'
        R = cam.rotation_euler.to_matrix()
        xs = [(R.transposed() @ (p - ctr)) for p in pts]
        span_x = max(v.x for v in xs) - min(v.x for v in xs); span_y = max(v.y for v in xs) - min(v.y for v in xs)
        cam.data.ortho_scale = max(span_x, span_y * W / H) * 1.18 / ZOOM
        cam.location = ctr + d * rad * 3
        hw, hh, depth = cam.data.ortho_scale / 2, cam.data.ortho_scale / 2 * H / W, 1.0
    else:
        cam.data.type = 'PERSP'; cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(fov)
        dist = rad / math.sin(math.radians(fov) / 2) * 1.02
        cam.location = ctr + d * dist
        depth = 1.0; hh = math.tan(math.radians(fov) / 2) * depth; hw = hh * W / H
    t = label(text, hw, hh, depth)
    path = os.path.join(OUT, '_%s_%s.png' % (mid, key))
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(t)
    return path

cfg = kit.gdd('art.camera')
fov = cfg['fov']
tilt = math.atan2(cfg['back'], cfg['height'])                            # about 24 degrees off straight down, from behind
tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
size = '%.1f x %.1f x %.1f cells' % (ext.x, ext.y, ext.z)
views = [shot('game', '%s  game camera  %s  %d tris' % (mid, size, tris), (0, -math.sin(tilt), math.cos(tilt)), False),
         shot('top', 'top (ortho)', (0, 0, 1), True),
         shot('side', 'side, from the right (ortho)', (1, 0, 0), True),
         shot('front', 'front, from the nose (ortho)', (0, 1, 0), True)]

sheet = np.zeros((H * 2, W * 2, 4), dtype=np.float32)
for i, p in enumerate(views):
    im = bpy.data.images.load(p)
    px = np.array(im.pixels[:], dtype=np.float32).reshape(H, W, 4)      # rows from the bottom
    r, c = 1 - i // 2, i % 2
    sheet[r * H:(r + 1) * H, c * W:(c + 1) * W] = px
    bpy.data.images.remove(im); os.remove(p)
sheet[H - 1:H + 1, :, :3] = .25; sheet[:, W - 1:W + 1, :3] = .25        # thin lines between the views
out = bpy.data.images.new('sheet', W * 2, H * 2, alpha=True)
out.pixels = sheet.ravel()
out.filepath_raw = os.path.abspath(os.path.join(OUT, mid + ('_zoom' if ZOOM != 1 else '') + '.png')); out.file_format = 'PNG'; out.save()
print('VIEWS', out.filepath_raw)
