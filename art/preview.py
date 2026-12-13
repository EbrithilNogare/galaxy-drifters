# Render one model to check it while modelling.
# blender -b --factory-startup -P preview.py -- <model> <out_prefix> [paint main accent]
import sys, os, math, importlib
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, ships, fleet, catalog
args = sys.argv[sys.argv.index('--') + 1:]
name, out = args[0], args[1]
sc = kit.scene()
if len(args) > 3:                                   # an old model in a test paint (the game's tint, not a model colour)
    main, accent = args[2], args[3]
    kit.mat('paint_main', main); kit.mat('paint_main_dark', kit.darken(main))
    kit.mat('paint_accent', accent); kit.mat('paint_accent_light', kit.darken(accent, .45, kit.PALETTE['pale'])); kit.mat('paint_accent_dark', kit.darken(accent))

obs = fleet.build(name) if name.split('_floor_')[0] in fleet.DESIGNS else ships.build(name) if name in ships.DESIGNS or name.startswith('interior_') else catalog.build(name)
obs = obs if isinstance(obs, list) else [obs]
bpy.context.view_layer.update()
pts = [o.matrix_world @ Vector(c) for o in obs for c in o.bound_box]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
ctr = (lo + hi) / 2; rad = (hi - lo).length / 2
tris = sum(len(p.vertices) - 2 for o in obs if o.type == 'MESH' for p in o.data.polygons)
print('TRIS', tris, 'SIZE', tuple(round(v, 2) for v in (hi - lo)))

kit.studio('EEVEE', (720, 540))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 50
for tag, d in [('A', Vector((0, -.42, .91))), ('B', Vector((-.62, .55, .55)))]:
    d.normalize()
    cam.location = ctr + d * rad * (3.7 if tag == 'A' else 3.1) * float(os.environ.get('ZOOM', '1'))
    cam.rotation_euler = (ctr - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = out + '_' + tag + '.png'
    bpy.ops.render.render(write_still=True)
