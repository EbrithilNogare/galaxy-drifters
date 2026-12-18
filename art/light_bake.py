# Lamps baked into the models, for the lamp comparison (board card lights-compare; decisions 2026-12-18 "Lamps light the whole game"). A proposal tool:
# delete it with the comparison once the user picks a render path. For each model: a point light at every light_<kind> anchor (art.lights: colour and
# range; a lab tank's light_gas takes its gas's colour), the world black, Cycles bakes the lamps' direct light (diffuse) into a colour
# attribute of every mesh, exported as glTF COLOR_0 (in place of the AO) to game/Assets/_Game/Editor/Proposals/Lights/<id>_baked.glb, which only the
# Editor's comparison renders read. Shared library parts are made single (each copy gets its own light), so the file shows what baking costs too.
# blender -b --factory-startup -P art/light_bake.py -- [lab] [nano_floor_0] [--samples N]
import os, sys, json
import bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, catalog, fleet, shipkit

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
OUT = os.path.join(ROOT, 'game', 'Assets', '_Game', 'Editor', 'Proposals', 'Lights')
LIGHTS = shipkit.gdd('art.lights')
GASCOL = {g['id']: g['color'] for g in json.load(open(os.path.join(ROOT, 'data', 'labgases.json')))}
POWER = 4.0          # watts per square of its range in cells (the model's unit): a lamp lights about half its range brightly, fading toward its range
K = 1 / shipkit.gdd('art.scale')['cell']
LAMP_ATTR = 'lamp'

def tree(o): return [o] + list(o.children_recursive)

def build(mid):
    if mid in fleet.DESIGNS or '_floor_' in mid: return fleet.build(mid)[0]
    return catalog.build(mid, picture=True)

def lamp_of(e):
    """(colour, range in metres) of a light_ empty, or None."""
    if not e.name.startswith('light_'): return None
    kind = e.name[len('light_'):].split('_')[0]
    if kind not in LIGHTS: return None
    col, rng = LIGHTS[kind]
    if kind == 'gas':
        p = e.parent
        while p is not None and not p.name.startswith('lab_collector_'): p = p.parent
        col = GASCOL.get(p.name.split('_')[2], col) if p is not None else col
    return col, rng

EDGE = .6           # metres: a vertex bake lights per corner, so longer edges are cut first (a big floor face would only take a gradient)

def split_long(me, scale):
    import bmesh, math
    bm = bmesh.new(); bm.from_mesh(me)
    for _ in range(4):                                                # a few passes over the faces big in both directions (floors, walls); thin decals stay whole
        big = [f for f in bm.faces if len(f.verts) == 4 and min(e.calc_length() for e in f.edges) * scale / K > EDGE * 1.5]
        if not big: break
        bmesh.ops.subdivide_edges(bm, edges=list({e for f in big for e in f.edges}), cuts=1, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bm.to_mesh(me); bm.free()

def bake(mid, samples):
    kit.scene()
    root = build(mid)
    bpy.context.view_layer.update()
    obs = tree(root)
    for o in obs:                                                     # every copy its own mesh: a shared part cannot hold the light of each place
        if o.type == 'MESH' and o.data.users > 1: o.data = o.data.copy()
    meshes = [o for o in obs if o.type == 'MESH' and len(o.data.polygons)]
    before = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
    for o in meshes: split_long(o.data, o.matrix_world.to_scale()[0])
    after = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
    print('SPLIT %s tris %d -> %d (edges over %.1f m cut, so the light can make pools)' % (mid, before, after, EDGE))
    sc = bpy.context.scene
    lamps = 0
    for e in obs:
        if e.type != 'EMPTY': continue
        lp = lamp_of(e)
        if not lp: continue
        col, rng = lp
        l = bpy.data.lights.new(e.name, 'POINT'); l.color = kit.lin(col); l.energy = POWER * (rng * K) ** 2; l.shadow_soft_size = .05; l.use_shadow = False   # no shadows (decisions 2026-12-18), as the real-time lamps
        lo = bpy.data.objects.new(e.name + '_lamp', l); sc.collection.objects.link(lo); lo.matrix_world = e.matrix_world.copy()
        lamps += 1
    w = bpy.data.worlds.new('black'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 0; sc.world = w
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples; sc.cycles.use_denoising = False
    sc.unit_settings.scale_length = 1.0
    for o in meshes:
        me = o.data
        while LAMP_ATTR in me.color_attributes: me.color_attributes.remove(me.color_attributes[LAMP_ATTR])
        for a in list(me.color_attributes): me.color_attributes.remove(a)
        me.color_attributes.new(LAMP_ATTR, 'FLOAT_COLOR', 'CORNER')
        me.color_attributes.active_color = me.color_attributes[LAMP_ATTR]
        me.color_attributes.render_color_index = 0
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    sc.render.bake.target = 'VERTEX_COLORS'
    sc.render.bake.use_pass_color = False; sc.render.bake.use_pass_direct = True; sc.render.bake.use_pass_indirect = False
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT'}, target='VERTEX_COLORS')   # direct only: a vertex bake of the bounce is noise at any sane sample count
    vals = sorted(max(c.color[:3]) for o in meshes for c in o.data.color_attributes[LAMP_ATTR].data)
    print('BAKED %s lamps %d meshes %d corners %d  p50 %.3f p90 %.3f p99 %.3f max %.3f' % (mid, lamps, len(meshes), len(vals),
          vals[len(vals) // 2], vals[int(len(vals) * .9)], vals[int(len(vals) * .99)], vals[-1]))
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    path = os.path.join(OUT, mid + '_baked.glb')
    bpy.ops.export_scene.gltf(filepath=path, **kit.GLTF)
    print('EXPORTED', path, os.path.getsize(path) // 1024, 'KB')

if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    samples = int(args[args.index('--samples') + 1]) if '--samples' in args else 64
    ids = [a for a in args if not a.startswith('--') and not a.isdigit()] or ['lab', 'nano_floor_0']
    for mid in ids: bake(mid, samples)
    os.makedirs(OUT, exist_ok=True)                                   # the lamp table the Unity comparison reads, so both sides light alike
    json.dump({'note': 'Written by art/light_bake.py from design/gdd-data.js art.lights (kind: [colour, range in metres]) and data/labgases.json; proposal only (card lights-compare).',
               'cell': 1 / K, 'bakePower': POWER, 'kinds': LIGHTS, 'gases': GASCOL}, open(os.path.join(OUT, 'lamps.json'), 'w'), indent=1)
