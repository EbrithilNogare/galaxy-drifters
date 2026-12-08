# Exports ships built by the recipe for the game (docs/design/06-art-style.md -> Files).
# blender -b --factory-startup -P export.py -- <out dir> [ship ...]      (no ship = every ship in fleet.DESIGNS)
# <ship>.glb  its own geometry only: hull, <ship>_detail, <ship>_floor_<n>; the anchors (laser_, engine_, light_, lab);
#             and every copy of a library part as an empty node 'part:<name>#<n>' that the game fills from parts.glb.
# parts.glb   every library part once, as mesh 'part:<name>' at its own origin: furniture, rows, machines, roof detail, gun,
#             thruster, the lab. One mesh per part for all ships, so the game can draw all copies of a part in one call.
import sys, os
import bpy
from mathutils import Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, fleet, shipkit

args = sys.argv[sys.argv.index('--') + 1:]
OUT = args[0]
ships = args[1:] or list(fleet.DESIGNS)
os.makedirs(OUT, exist_ok=True)

def export(objs, path):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=os.path.abspath(path), export_format='GLB', use_selection=True, export_apply=True,
                              export_yup=True, export_normals=False, export_extras=False)
    print('EXPORTED', path, os.path.getsize(path) // 1024, 'KB')

bpy.ops.wm.read_factory_settings(use_empty=True)
kit.materials()
for sid in ships:
    S = shipkit.Ship(sid)
    ship, det, guns, thr = fleet.build(sid)
    for o in (guns, thr):                       # the game puts guns and thrusters on the anchors itself
        for c in list(o.children): bpy.data.objects.remove(c)
        bpy.data.objects.remove(o)
    roots = [ship, det] + [fleet.build('%s_floor_%d' % (sid, f))[0] for f in range(S.floors)]
    bpy.context.view_layer.update()
    for root in roots:                          # copies of parts -> empty placement nodes
        for i, c in enumerate([c for c in root.children if c.type == 'MESH' and 'part' in c]):
            e = bpy.data.objects.new('part:%s#%d' % (c['part'], i), None)
            bpy.context.scene.collection.objects.link(e)
            e.parent = root; e.matrix_basis = c.matrix_basis.copy()
            bpy.data.objects.remove(c)
    export([o for r in roots for o in [r] + list(r.children_recursive)], os.path.join(OUT, sid + '.glb'))
    for r in roots:
        for o in [r] + list(r.children_recursive): bpy.data.objects.remove(o)

parts = []
for i, (name, me) in enumerate(sorted(kit.MESHES.items())):
    o = bpy.data.objects.new('part:' + name, me)
    bpy.context.scene.collection.objects.link(o)
    o.location = ((i % 10) * 1.5, -(i // 10) * 1.5, 0)   # laid out in rows to look at; the game uses each at its own origin
    parts.append(o)
export(parts, os.path.join(OUT, 'parts.glb'))
print('PARTS', len(parts), 'TRIS', sum(len(p.vertices) - 2 for o in parts for p in o.data.polygons))
