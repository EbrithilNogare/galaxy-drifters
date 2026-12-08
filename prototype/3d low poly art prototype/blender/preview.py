# Render one model to check it while modelling.
# blender -b --factory-startup -P preview.py -- <model> <out_prefix> [paint main accent]
import sys, os, math, importlib
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, ships, props, variants, scifi, fleet
args = sys.argv[sys.argv.index('--') + 1:]
name, out = args[0], args[1]
main, accent = (args[2], args[3]) if len(args) > 3 else ('#3f7fe0', '#d8433a')

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
kit.materials()

def shade(c, k, to):
    a = [int(c[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(to[i:i + 2], 16) for i in (1, 3, 5)]
    return '#' + ''.join('%02x' % round(x * (1 - k) + y * k) for x, y in zip(a, b))
kit.mat('paint_main', main); kit.mat('paint_main_dark', shade(main, .3, '#20242e'))
kit.mat('paint_accent', accent); kit.mat('paint_accent_light', shade(accent, .45, '#eef1f4')); kit.mat('paint_accent_dark', shade(accent, .3, '#20242e'))

obs = fleet.build(name) if name.split('_floor_')[0] in fleet.DESIGNS else scifi.build(name) if name in scifi.DESIGNS else ships.build(name) if name in ships.DESIGNS or name.startswith('interior_') else props.build(name)
obs = obs if isinstance(obs, list) else [obs]
bpy.context.view_layer.update()
pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
ctr = (lo + hi) / 2; rad = (hi - lo).length / 2
tris = sum(len(p.vertices) - 2 for o in obs if o.type == 'MESH' for p in o.data.polygons)
print('TRIS', tris, 'SIZE', tuple(round(v, 2) for v in (hi - lo)))

eng = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in eng else 'BLENDER_EEVEE'
sc.render.resolution_x, sc.render.resolution_y = 720, 540
sc.view_settings.view_transform = 'Standard'
w = bpy.data.worlds.new('w'); sc.world = w
try: w.use_nodes = True
except Exception: pass
bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (*kit.lin('#07080b'), 1); bg.inputs[1].default_value = 1  # the game's space black
def light(kind, energy, rot, color=(1, 1, 1)):
    l = bpy.data.objects.new(kind, bpy.data.lights.new(kind, 'SUN')); sc.collection.objects.link(l)
    l.data.energy = energy; l.data.color = color; l.rotation_euler = rot
light('key', 3.2, (math.radians(35), math.radians(-25), math.radians(35)), (1, .96, .9))
light('fill', 0.9, (math.radians(70), math.radians(30), math.radians(200)), (.7, .8, 1))
amb = bpy.data.objects.new('amb', bpy.data.lights.new('amb', 'SUN')); sc.collection.objects.link(amb); amb.data.energy = .5
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 50
for tag, d in [('A', Vector((0, -.42, .91))), ('B', Vector((-.62, .55, .55)))]:
    d.normalize()
    cam.location = ctr + d * rad * (3.7 if tag == 'A' else 3.1) * float(os.environ.get('ZOOM', '1'))
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = out + '_' + tag + '.png'
    bpy.ops.render.render(write_still=True)
