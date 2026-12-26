# The list of every model besides the human ships (docs/design/11-models.md; numbers: gdd-data.js -> art.models, art.budget).
# A family file (gear.py, rocks.py, ...) registers one builder per model; this file builds, checks and lists them.
#   register('ore_nodule_2', 'rock', fn)        fn(name) -> the model's root object (children: library-part copies, chunks)
#   draw('gun_heavy', 'gun', f)               the same for the usual case: f(b) draws into one kit.B
#   build(id) -> object, printing MODEL <id> TRIS <n>/<budget> SIZE <cells> OK|OVER
import os, sys, importlib
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, shipkit

_HERE = os.path.dirname(os.path.abspath(__file__))
FAMILIES = [f for f in ['gear', 'rocks', 'ores', 'loot', 'stations', 'space', 'aliens', 'hush', 'lab', 'crew', 'places'] if os.path.exists(os.path.join(_HERE, f + '.py'))] + sorted(f[:-3] for f in os.listdir(_HERE) if f.startswith('race_') and f.endswith('.py'))   # race_<id>.py: the candidate races
MODELS = {}      # id -> (group, family, fn, role)
_loaded = False

CLIPPED = set()  # models whose pieces grow into each other by design (intergrown rock, fused bells, webs bound to rocks): the checker allows it

POSES = {}      # id -> fn(root): the model as its pictures show it (one of its alternatives each), never for export (see build)

def register(mid, group, fn, role=None, allow_clip=False, pose=None):
    MODELS[mid] = (group, None, fn, role)
    if allow_clip: CLIPPED.add(mid)
    if pose: POSES[mid] = pose

def draw(mid, group, f, role=None, allow_clip=False):
    """A model drawn into one builder: f(b). Repeating pieces inside it should be library parts (b.place)."""
    def fn(name):
        b = kit.B()
        if 'umbra' in mid or 'merrow' in mid: b.gap = 0      # thin organic pieces: a lift pushes them through each other
        f(b)
        return b.build(name)
    register(mid, group, fn, role, allow_clip)

def load():
    global _loaded
    if _loaded: return
    _loaded = True
    for fam in FAMILIES:
        n = len(MODELS)
        importlib.import_module(fam)
        for mid in list(MODELS)[n:]:
            g, _, fn, role = MODELS[mid]; MODELS[mid] = (g, fam, fn, role)

def ids(which='all'):
    """Model ids of a family, of an art.models group, with a prefix (krett -> krett_scout ...), or one id; 'all' = every model."""
    load()
    if which == 'all': return list(MODELS)
    return [m for m, (g, fam, _, _) in MODELS.items() if which in (m, g, fam) or m.startswith(which + '_')]

_spec = {}
def spec(group):
    if not _spec:
        for e in shipkit.gdd('art.models'): _spec[e['id']] = e
        _spec['_budget'] = {b['id']: b['tris'] for b in shipkit.gdd('art.budget') if 'id' in b}
    return _spec[group], _spec['_budget']

def tris(ob):
    """Triangles drawn: every mesh and copy, but a node marked 'alts' (alternatives the game shows one at a time, e.g. the lab's levels) counts as its biggest child."""
    n = sum(len(p.vertices) - 2 for p in ob.data.polygons) if ob.type == 'MESH' else 0
    kids = [tris(c) for c in ob.children]
    return n + (max(kids, default=0) if ob.get('alts') else sum(kids))

def extent(ob):
    """(across x, along y, height) of everything drawn, in cells."""
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in [ob] + list(ob.children_recursive) if o.type == 'MESH' for c in o.bound_box]
    if not pts: return (0, 0, 0)
    return tuple(max(p[i] for p in pts) - min(p[i] for p in pts) for i in range(3))

def build(mid, picture=False):
    """picture=True: posed as its pictures show it (POSES: one alternative of each 'alts' node); the export takes it unposed, with every alternative."""
    load()
    group, fam, fn, role = MODELS[mid]
    ob = fn(mid)
    if mid in CLIPPED:
        for o in [ob] + list(ob.children_recursive): o['allow_clip'] = True
    if fam in ('space', 'lab') or group == 'place': ob['ao_flat'] = True   # plain white AO in the game (export.py): the backdrops, and the lab room (its pick is lit without shadows; a closed room's AO turns its floors black); kit.ready() does the same for pictures
    e, budgets = spec(group)
    n, ext = tris(ob), extent(ob)
    if role:
        cap, want = budgets[e['budgets'][role]], e['roles'][role]
        size, lo, hi = max(ext[0], ext[1]), want * .8, want * 1.25
    else:
        cap, (lo, hi) = budgets[e['budget']], e['size']
        size = max(ext[0], ext[1])
    ok = n <= cap and lo * .9 <= size <= hi * 1.1          # sizes are rough: 10% either way
    print('MODEL %-22s TRIS %5d/%-5d SIZE %5.2f [%g-%g] %s' % (mid, n, cap, size, lo, hi, 'OK' if ok else 'OVER'))
    ob['tris'], ob['cells'], ob['ok'] = n, round(size, 2), ok
    if picture and mid in POSES: POSES[mid](ob)
    return ob

def main():
    """blender -b --factory-startup -P catalog.py -- [family|group|id]     builds and checks, renders nothing"""
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    kit.scene()
    for m in ids(args[0] if args else 'all'):
        build(m)

if __name__ == '__main__':
    import catalog          # the family files register into the module 'catalog', not into this script's '__main__'
    catalog.main()
