# Exports the models for the game (docs/design/06-art-style.md -> Files; docs/design/11-models.md).
# blender -b --factory-startup -P export.py -- <out dir> [all | ship | family | id ...]     (nothing = all)
# <out> is game/Assets/_Game/Art/Models. Ships go to <out>/Ships/, catalog models to <out>/<Family>/<id>.glb (folders in Unity's
# capitalised style). parts.glb gets the parts of this run only: export all
# before giving it to the game.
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
if 'lab' not in want: models = [m for m in models if catalog.MODELS[m][1] != 'lab']   # the lab on its own is for pictures (art/lab.py): the game draws the lab on each ship; `export.py -- <dir> lab` still writes it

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
    export([root] + list(root.children_recursive), os.path.join(OUT, fam, mid + '.glb'), flat=fam == 'Space')   # the backdrops (planets, sun, hole) carry plain white: their plates would read as dirt
    for o in [root] + list(root.children_recursive): bpy.data.objects.remove(o)

parts = []
for i, (name, me) in enumerate(sorted(kit.MESHES.items())):
    o = bpy.data.objects.new('part:' + name, me)
    bpy.context.scene.collection.objects.link(o)
    o.location = ((i % 10) * 1.5, -(i // 10) * 1.5, 0)   # laid out in rows to look at; the game uses each at its own origin
    parts.append(o)
export(parts, os.path.join(OUT, 'parts.glb'), groups=[[o] for o in parts])      # each part's AO is baked alone
print('PARTS', len(parts), 'TRIS', sum(len(p.vertices) - 2 for o in parts for p in o.data.polygons))
