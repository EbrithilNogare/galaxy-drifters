# Exports the models for the game (docs/design/06-art-style.md -> Files; docs/design/11-models.md).
# blender -b --factory-startup -P export.py -- <out dir> [all | ship | family | id ...]     (nothing = all)
# <out> is game/Assets/_Game/Art/Models. Ships go to <out>/Ships/, catalog models to <out>/<Family>/<id>.glb (folders in Unity's
# capitalised style). parts.glb is written only by a run of all: a run of
# some models would lose the others' parts, so it keeps the file. The lab room's parts (lab_*) go to Lab/lab_parts.glb instead.
# <ship>.glb  its own geometry only: hull, <ship>_detail, <ship>_floor_<n>; the anchors (laser_, engine_, light_, lab);
#             and every copy of a library part as an empty node 'part:<name>#<n>' that the game fills from parts.glb.
# Every mesh carries baked AO in vertex colours (kit.bake_ao -> glTF COLOR_0; numbers: data/light.json -> ao).
# parts.glb   every library part once, as mesh 'part:<name>' at its own origin: furniture, rows, machines, roof detail, gun,
#             thruster, the lab. One mesh per part for all ships, so the game can draw all copies of a part in one call.
import sys, os
import bpy
from mathutils import Matrix
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, fleet, shipkit, catalog

args = sys.argv[sys.argv.index('--') + 1:]
OUT = args[0]
want = args[1:] or ['all']
ships = [s for s in fleet.DESIGNS if 'all' in want or s in want]
models = [m for w in want if w not in fleet.DESIGNS for m in catalog.ids(w)]
models = [m for m in models if not catalog.MODELS[m][1].startswith('race_') or any(w == 'races' or w == m for w in want)]   # the candidate races are not in the game yet: pictures only (`export.py -- <dir> races` writes them)

export = kit.export

def placements(root):
    """Copies of library parts -> empty nodes 'part:<name>#<n>' that the game fills from parts.glb (instancing)."""
    for i, c in enumerate([c for c in root.children_recursive if c.type == 'MESH' and 'part' in c]):
        e = bpy.data.objects.new('part:%s#%d' % (c['part'], i), None)
        bpy.context.scene.collection.objects.link(e)
        e.parent = c.parent; e.matrix_basis = c.matrix_basis.copy()
        bpy.data.objects.remove(c)

kit.scene()
os.makedirs(os.path.join(OUT, 'Ships'), exist_ok=True)
for sid in ships:
    S = shipkit.Ship(sid)
    ship, det, guns, thr = fleet.build(sid)
    for o in (guns, thr):                       # the game puts guns and thrusters on the anchors itself
        for c in list(o.children): bpy.data.objects.remove(c)
        bpy.data.objects.remove(o)
    roots = [ship, det] + [fleet.build('%s_floor_%d' % (sid, f))[0] for f in range(S.floors)]
    bpy.context.view_layer.update()
    for root in roots: placements(root)
    tree = lambda rs: [o for r in rs for o in [r] + list(r.children_recursive)]
    export(tree(roots), os.path.join(OUT, 'Ships', sid + '.glb'), groups=[tree(roots[:2])] + [tree([r]) for r in roots[2:]])   # the AO of the hull (with its detail) and of each floor is baked alone
    for r in roots:
        for o in [r] + list(r.children_recursive): bpy.data.objects.remove(o)

for mid in models:
    root = catalog.build(mid)
    root.location = (0, 0, 0)
    placements(root)
    fam = catalog.MODELS[mid][1].capitalize()
    os.makedirs(os.path.join(OUT, fam), exist_ok=True)
    export([root] + list(root.children_recursive), os.path.join(OUT, fam, mid + '.glb'), flat=fam in ('Space', 'Lab'))   # plain white: the backdrops (planets, sun, hole: their plates would read as dirt) and the lab room (catalog.build)
    for o in [root] + list(root.children_recursive): bpy.data.objects.remove(o)

parts = []
LAB_PARTS = 'lab_'                                       # the Lab screen's room (art/lab.py) keeps its level parts in Lab/lab_parts.glb: only the Lab screen loads them
for name, me in sorted(kit.MESHES.items()):
    o = bpy.data.objects.new('part:' + name, me)
    bpy.context.scene.collection.objects.link(o)
    parts.append(o)
for path, group in ((os.path.join(OUT, 'parts.glb'), [o for o in parts if not o.name.startswith('part:' + LAB_PARTS)]),
                    (os.path.join(OUT, 'Lab', 'lab_parts.glb'), [o for o in parts if o.name.startswith('part:' + LAB_PARTS)])):
    if not group: continue                              # a run without library parts of that kind writes no file
    if path.endswith('%sparts.glb' % os.sep) and 'all' not in want:   # this run built only some models: the file would lose the others' parts
        print('PARTS parts.glb kept as it is: run with "all" to write it'); continue
    for i, o in enumerate(group): o.location = ((i % 10) * 1.5, -(i // 10) * 1.5, 0)   # laid out in rows to look at; the game uses each at its own origin
    os.makedirs(os.path.dirname(path), exist_ok=True)
    export(group, path, groups=[[o] for o in group])    # each part's AO is baked alone
    print('PARTS', os.path.basename(path), len(group), 'TRIS', sum(len(p.vertices) - 2 for o in group for p in o.data.polygons))
