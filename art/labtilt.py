# The Lab screen zooms from the Fit view onto the lab of the player's own ship (floor 1) and tilts the camera. This checks what it can see.
# blender -b --factory-startup -P art/labtilt.py -- <ship id> <out dir> [angles, default 0,45,60]
# For each angle: a picture of floor 1 only (hull and upper decks off) from the south, zoomed on the lab, with a pink marker on every plate_ anchor,
# and a line "TILT <ship> <angle> hidden: <plates whose anchor the camera cannot see>" (ray test against the floor and its placed parts).
import sys, os, math
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, fleet, shipkit

args = sys.argv[sys.argv.index('--') + 1:]
sid, OUT = args[0], args[1]
angles = [float(a) for a in args[2].split(',')] if len(args) > 2 and args[2] != '-' else [0, 45, 60]
tall = 'tall' in args        # draw the lab's south wall at the full 5 m floor height, as before the half wall (to see what it hid)
if tall: shipkit.LAB_FRONT_WALL = fleet.LAB_FRONT_WALL = 5.0
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
kit.materials()
sc = bpy.context.scene
S = shipkit.Ship(sid)
objs = fleet.build('%s_floor_0' % sid, people=True)
bpy.context.view_layer.update()
allo = [x for o in objs for x in [o] + list(o.children_recursive)]
lab = next(o for o in allo if o.type == 'EMPTY' and o.name.startswith('lab_0_'))
plates = {o.name.split('_0_')[0][6:]: o.matrix_world.translation.copy() for o in allo if o.type == 'EMPTY' and o.name.startswith('plate_')}
ctr = lab.matrix_world.translation + Vector((0, 0, .15))
Wd = S.lab[0] * lab.scale.x
mk = kit.mat('marker', '#ff2bd6', emit=6)
for n, p in plates.items():
    bpy.ops.mesh.primitive_cube_add(size=Wd * .018, location=p); bpy.context.object.data.materials.append(kit.MATS['marker'])
bvh = shipkit.world_bvh([o for o in objs if o.type == 'MESH'])

sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 24; sc.cycles.use_denoising = True
sc.cycles.max_bounces = 2; sc.cycles.diffuse_bounces = 1
sc.render.resolution_x, sc.render.resolution_y = 960, 640
sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (*kit.lin('#07080b'), 1)
def sun(name, energy, rot, color):
    l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'SUN')); sc.collection.objects.link(l)
    l.data.energy = energy; l.data.color = color; l.rotation_euler = [math.radians(a) for a in rot]
sun('key', 3.2, (35, -25, 35), (1, .96, .9)); sun('fill', .9, (70, 30, 200), (.7, .8, 1)); sun('amb', .5, (0, 0, 0), (1, 1, 1))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 50; cam.data.clip_end = 500
dist = Wd * 1.2 / .72
for a in angles:
    t = math.radians(a)
    d = Vector((0, -math.sin(t), math.cos(t)))
    cam.location = ctr + d * dist
    cam.rotation_euler = (t, 0, 0)
    bpy.context.view_layer.update()
    hidden = []
    for n, p in sorted(plates.items()):
        v = p - cam.location
        hit = bvh.ray_cast(cam.location, v.normalized(), v.length - .004)
        if hit[0] is not None: hidden.append(n)
    print('TILT %s %d hidden: %s' % (sid, a, ', '.join(hidden) if hidden else 'none'), flush=True)
    if not tall: sc.render.filepath = os.path.join(OUT, '%s_%d.png' % (sid, a)); bpy.ops.render.render(write_still=True)
