# The two Models-page pictures of a ship (docs/design/06-art-style.md -> Model spec): design/renders/spec/<id>_q.webp (3/4) and <id>_top.webp (game camera),
# hull + detail layer + guns + thrusters in the steel look, Cycles on the CPU (seconds; EEVEE on software GL takes a minute a picture).
# blender -b --factory-startup -P specshots.py -- <ship>      (one ship per run: a second build in the same Blender session fails)
import sys, os, math, subprocess
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, fleet, shipkit

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.normpath(os.path.join(HERE, '..', 'design', 'renders', 'spec'))
TMP = os.environ.get('SPEC_TMP', '/tmp')
VIEWS = [('top', (0, -.42, .91), 1.19), ('q', (-.62, .55, .55), 1.0)]

def shade(c, k=.3, to='#20242e'):
    a = [int(c[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(to[i:i + 2], 16) for i in (1, 3, 5)]
    return '#' + ''.join('%02x' % round(x * (1 - k) + y * k) for x, y in zip(a, b))

def shot_ship(sid):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    kit.materials()
    look = next(l for l in shipkit.gdd('looks') if l['id'] == 'steel')
    for n, c in (('paint_1', look['color']), ('paint_2', look['accent'])):
        kit.mat(n, c); kit.mat(n + '_dark', shade(c))
    objs = fleet.build(sid)
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 24; sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 2; sc.cycles.diffuse_bounces = 1; sc.cycles.glossy_bounces = 1
    sc.render.resolution_x, sc.render.resolution_y = 720, 540
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); sc.world = w
    try: w.use_nodes = True
    except Exception: pass
    w.node_tree.nodes['Background'].inputs[0].default_value = (*kit.lin('#07080b'), 1)
    def sun(name, energy, rot, color=(1, 1, 1)):
        l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'SUN')); sc.collection.objects.link(l)
        l.data.energy = energy; l.data.color = color; l.rotation_euler = rot
    sun('key', 3.2, (math.radians(35), math.radians(-25), math.radians(35)), (1, .96, .9))
    sun('fill', .9, (math.radians(70), math.radians(30), math.radians(200)), (.7, .8, 1))
    sun('amb', .5, (0, 0, 0))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
    ctr = (lo + hi) / 2; rad = (hi - lo).length / 2
    for tag, d, zoom in VIEWS:
        d = Vector(d).normalized()
        cam.location = ctr + d * rad * 3.1 * zoom
        cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        png = os.path.join(TMP, '%s_%s.png' % (sid, tag))
        sc.render.filepath = png; bpy.ops.render.render(write_still=True)
        subprocess.run(['python3', '-c', "from PIL import Image;import sys;Image.open(sys.argv[1]).convert('RGB').save(sys.argv[2],quality=80,method=6)", png, os.path.join(OUT, '%s_%s.webp' % (sid, tag))], check=True)
        print('SHOT', sid, tag)

shot_ship(sys.argv[sys.argv.index('--') + 1])
