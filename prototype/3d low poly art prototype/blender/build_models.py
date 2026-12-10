# Galaxy Drifters - 3D low poly art prototype: builds every model and exports them.
# Run:  blender -b --factory-startup -P blender/build_models.py -- models   (from the art test's folder)
# Writes <out>/models.glb and <out>/models.blend. Then: node blender/pack.js. The kit (kit.py, ships.py) is in art/.
#
# kit.py      materials + mesh builder (flat colours only, no textures)
# ships.py    the 11 ship classes and their floors (inside views)
# props.py    modules, turrets, bolts, station, rocks, ore, wreck, the Hush, planets
# (preview.py in art/ renders one model to check it while modelling)
import sys, os
import bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'art'))   # the kit (kit.py, ships.py) lives in art/
import kit, ships, props

OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else 'models'
bpy.ops.wm.read_factory_settings(use_empty=True)
kit.materials()

row = {'x': 0, 'y': 0}
def place(ob, gap):
    ob.location = (row['x'], row['y'], 0); row['x'] += gap
def newrow(gap):
    row['x'] = 0; row['y'] -= gap

for sid in ships.SHIPS:
    place(ships.build('ship_' + sid), 14)
newrow(18)
for sid, sh in ships.SHIPS.items():
    for f in range(sh['floors']):
        place(ships.build('interior_%s_%d' % (sid, f)), 13)
newrow(18)
for name in ['hush_drone', 'hush_hive', 'ore_0', 'ore_1', 'ore_2', 'ore_3', 'rock_0', 'rock_1', 'rock_2', 'wreck', 'salvage']:
    place(props.BUILDERS[name](), 7 if name == 'hush_hive' else 4)
newrow(8)
for name in ['module_shield', 'module_generator', 'module_cargo', 'module_repair', 'module_pickup', 'module_thruster', 'turret_pulse', 'turret_heavy', 'bolt_pulse', 'bolt_heavy']:
    place(props.BUILDERS[name](), 1.6)
newrow(45)
place(props.BUILDERS['station_wheel'](), 70)
for o in props.planets():
    place(o, 45)

os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(os.path.join(OUT, 'models.blend')))
bpy.ops.export_scene.gltf(filepath=os.path.abspath(os.path.join(OUT, 'models.glb')), export_format='GLB', export_apply=True, export_yup=True, use_selection=False, export_normals=False)
meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
print('MODELS_OK', len(meshes), 'TRIS', sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons))
