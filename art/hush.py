# The Hush: other ships stuck together (docs/design/11-models.md -> The Hush). 1 unit = 1 grid cell.
# Chunks of whatever ships exist (cut like wrecks, loot.pieces) are fused by dark violet growth; pink glow only where pieces join.
# Their own lights are dead. Built from a seed and the ships that exist, so the Hush changes as the fleet grows.
import math, random
import bpy
from mathutils import Vector
from shipkit import hexagon, gdd
import catalog
from catalog import register
from loot import pieces, chunk_object, DEAD

ROLES = next(e for e in gdd('art.models') if e['id'] == 'alien')['roles']
SOURCES = ['krett_warship', 'tesk_warship', 'krett_carrier']     # alien hulls it caught; the human ships built by the recipe come on top
# role: (chunks, chunk size in cells, growth radius, claws)
PLAN = {'scout': (1, 3.2, .9, 3), 'worker': (2, 3.6, 1.6, 2), 'warship': (4, 5, 2.4, 4), 'carrier': (5, 6, 3.6, 0), 'boss': (10, 7, 4.5, 6)}

def dead(n):
    """A caught hull keeps its colours, but its lights are dead."""
    if n.endswith('_glow'): return 'metal_black'
    return DEAD.get(n, n)

_chunks = []
def chunks():
    """Every chunk of every source ship once: (bmesh, names, cut faces, centre, size)."""
    if _chunks: return _chunks
    import fleet
    srcs = []
    for sid in fleet.DESIGNS:
        if sid in fleet.VARIANTS: continue
        objs = fleet.build(sid)
        for x in list(objs[1].children_recursive) + [objs[1]]: bpy.data.objects.remove(x)   # the detail layer, its parts too
        srcs.append([objs[0], objs[2]] + [o for o in objs[3:]])
    for mid in SOURCES:
        srcs.append([catalog.MODELS[mid][2]('src_' + mid)])
    for k, objs in enumerate(srcs):
        cs, _ = pieces(objs, 3, 11 + k)
        for p, names, cutf, c in cs:
            xs = [v.co.x for v in p.verts]; ys = [v.co.y for v in p.verts]
            _chunks.append((p, names, cutf, c, max(max(xs) - min(xs), max(ys) - min(ys))))
        for o in objs:
            for x in [o] + list(o.children_recursive): bpy.data.objects.remove(x)
    return _chunks

def growth(b, x, y, r, seed, z=0.0):
    with b.allow_clip(): b.ico(1, r, lambda c, n, i: 'hush_light' if n.z > .5 else ('hush_dark' if n.z < -.2 else 'hush_body'), jitter=.3, scale=(1, 1, .6), seed=seed, center=(x, y, z))

def claw(b, x, y, a, L, seed):
    """A bent claw reaching forward from (x, y) at angle a (0 = forward)."""
    rnd = random.Random(seed)
    p0 = Vector((x, y, 0)); d = Vector((math.sin(a), math.cos(a), 0))
    p1 = p0 + d * L * .55 + Vector((0, 0, .3)); p2 = p1 + (d + Vector((rnd.uniform(-.4, .4), 0, 0))).normalized() * L * .45
    b.lathe(p0, p1, [(0, .22), (1, .14)], 4, 'hush_body'); b.lathe(p1, p2, [(0, .14), (1, 0)], 4, 'hush_dark')

def hush(role):
    n, size, gr, nclaw = PLAN[role]
    L = ROLES[role]
    def fn(name):
        import kit
        rnd = random.Random(sum(map(ord, role)))
        root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
        pool = [c for c in chunks() if c[4] > 2]
        rnd.shuffle(pool)
        b = kit.B()
        spots = [(0, 0)] if n == 1 else [((L * .3) * math.cos(k * 2 * math.pi / n + .4), (L * .3) * math.sin(k * 2 * math.pi / n + .4)) for k in range(n)]
        for k, (x, y) in enumerate(spots):
            p, names, cutf, c, s = pool[k % len(pool)]
            p.faces.index_update(); q = p.copy(); q.faces.ensure_lookup_table()
            o = chunk_object(q, names, {q.faces[f.index] for f in cutf}, c, dead, 'hush_body', '%s_chunk%d' % (name, k), size / s)
            o.parent = root; o['allow_clip'] = True                        # a caught chunk, half swallowed by the growth: sunk in on purpose
            o.scale = [size / s] * 3
            o.location = (x, y, rnd.uniform(-.2, .2))
            o.rotation_euler = (rnd.uniform(-.4, .4), rnd.uniform(-.4, .4), rnd.uniform(0, 2 * math.pi))
            j = Vector((x, y, 0)) * .55
            growth(b, j.x, j.y, gr * .55, 30 + k)
            b.prism(hexagon(gr * .12, j.x, j.y), gr * .2, gr * .28, 'hush_glow')         # where the pieces join
        growth(b, 0, 0, gr, 7)
        for k in range(nclaw):
            a = (k - (nclaw - 1) / 2) * .45
            claw(b, math.sin(a) * gr * .8, math.cos(a) * gr * .8, a, L * .35, k)
        if role == 'boss':
            b.prism(hexagon(gr * .35, 0, gr * .5), gr * .45, gr * .55, 'hush_glow')     # the Hive's mouth
        if role == 'carrier':
            for k in range(6):            # drones stuck on its shell
                a = k * math.pi / 3
                growth(b, math.cos(a) * gr * 1.1, math.sin(a) * gr * 1.1, .6, 50 + k, .4)
                claw(b, math.cos(a) * gr * 1.1, math.sin(a) * gr * 1.1, math.pi / 2 - a, 1.4, 60 + k)
        b.anchor('laser', (0, gr + L * .3, .3))
        g = b.build(name + '_growth'); g.parent = root
        return root
    return fn

for role in ROLES:
    register('hush_' + role, 'alien', hush(role), role)
