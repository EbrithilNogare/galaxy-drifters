# Which surfaces fight for the same depth where a player sees them (docs/design/06-art-style.md -> Check a model). Run by
# art/check_model.py --zfight-wide. The picture test that shows the same flicker in Unity: node tools/unity.js zfight (Editor/ZFightShot.cs).
# Two faces are a finding when all of this holds:
#   near      they are closer than a camera's gap over an area of at least PIXELS pixels of that camera (within 4 degrees of parallel, facing the
#             same way or opposite ways: the game draws both sides of a face);
#   different the player sees which one wins: another colour, metal or glow, another baked shade (estimated with rays, as aograd), or another
#             shading normal. Two faces that look the same may lie in one plane;
#   seen      from outside along the directions of that camera, past the hull and the parts the two belong to.
# The cameras and their gaps, in cells (each finding names those that show it, the game's own first):
#   flight    GameCamera: near 1, far 4000, up to zoomMax (data/camera.json) times the normal height. Ships in every heading.
#   stage     Garage, Fit, Trade, Lab, Missions and the film draw 40 000 cells out (ShipPicture). Their near planes (0.2 or 0.3 of the distance)
#             leave the depth buffer fine, but 32-bit positions out there are multiples of 1/256 cell, and that rounding is the gap.
#   viewer    ModelViewer: near = 1% of the distance, up to 4 times the distance that frames the model; from every side, also below.
import math, collections, json, os
import bpy
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
import kit, catalog, fleet

HERE = os.path.dirname(os.path.abspath(__file__))
def data(name):
    with open(os.path.join(HERE, '..', 'data', name + '.json'), encoding='utf8') as f: return json.load(f)

DEPTH = 2 ** 24             # the web build's depth buffer: 24 bits, the near plane at 0
STEPS = 1.5                 # depth steps two surfaces need: half a step of rounding each, and some from 32-bit positions (ZFightShot.Gaps measured up to 1.4)
STAGE = 40000.0             # ShipPicture: where the pictures' models stand
STAGE_ULPS = 1.65           # roundings of a position out there that two walls need (ZFightShot.Gaps measured up to 1.64)
def stage_share(n, deck):
    """The share of that gap a face with this normal needs. The stage is far out along the plane, not up: a roof needs a quarter (measured .0015 of
    .0064). A deck is only seen by Fit, from 80 degrees: there a wall needs no more than a roof (.0018), a slope of 45 degrees the most (.0031)."""
    flat = math.hypot(n.x, n.y)
    return .3 + .4 * flat * abs(n.z) if deck else .25 + .75 * flat
SCREEN = 1080               # pixels of the picture's height
PIXELS = 12.0               # a fight smaller than this many pixels is not seen (the picture test asks for as much)
PARALLEL = math.cos(math.radians(4))
LOOK = .04                  # of the screen's brightness: less than this between two faces is not seen
BEND = math.cos(math.radians(8))    # shading normals further apart than this shade differently
RAYS = 24

ART = kit.gdd('art.camera')
FOV, HIGH = math.tan(math.radians(ART['fov'] / 2)), math.hypot(ART['height'], ART['back'])
ZOOMS = [data('camera')[0]['zoomMax'] * k for k in (.1, .2, .35, .5, .75, 1)]
NEAR, FAR = 1.0, 4000.0     # GameCamera, CameraRig.Far

def step(z, near, far): return z * z * (1 / near - 1 / far) / DEPTH

def toward(elevations, yaws):
    """Directions from the model toward a camera; yaw 0 = the camera behind it (-y), as in flight."""
    out = []
    for e in elevations:
        for y in yaws:
            c = math.cos(math.radians(e))
            out.append(Vector((c * math.sin(math.radians(y)), -c * math.cos(math.radians(y)), math.sin(math.radians(e)))))
    return out
AROUND = range(0, 360, 45)
STANDING = toward((48, 66, 86), (0,)) + toward((58,), (-40, 40))        # a model that never turns: the middle and the corners of the picture
FLOWN = toward((50, 66), AROUND) + toward((86,), (0,))
ABOVE = toward((15, 35, 60, 82), AROUND)
FITTED = toward((66, 82), AROUND)
ALL = ABOVE + [-d for d in ABOVE] + toward((0,), AROUND)

def cameras(kind, radius):
    """-> [(name, directions toward the camera, [(gap, a pixel in cells) at each distance, the nearest first])]; kind: ship, deck, room, gear or world."""
    out = []
    if kind in ('ship', 'gear', 'world'):
        edge = 1 / (1 - FOV * ART['back'] / ART['height'])               # how much further than the middle the top of the picture lies on the plane
        out.append(('flight', STANDING if kind == 'world' else FLOWN, [(STEPS * step(HIGH * z * edge, NEAR, FAR), 2 * HIGH * z * FOV / SCREEN) for z in ZOOMS]))
    if kind != 'world':
        out.append(('stage', FITTED if kind == 'deck' else ABOVE, [(STAGE_ULPS * float(np.spacing(np.float32(STAGE))), 2 * radius / SCREEN)]))
    fit = radius / math.sin(math.atan(FOV)) * 1.1
    out.append(('viewer', ALL, [(STEPS * step(fit * z + radius, fit * z * .01, (fit * z + radius) * 20), 2 * fit * z * FOV / SCREEN) for z in (.2, .5, 1, 2, 4)]))
    return out

# ------------------------------------------------------------------ the model as the game puts it together
def assemble(mid, roots):
    """The built model plus what the game mounts on it -> ([(group, root)], the extra roots). Groups are drawn or not on their own (a slot may be
    empty, a crew's ship has no detail layer): a hull face hidden only by a gun is still seen on a ship without that gun."""
    sid = mid.split('_floor_')[0]
    if sid not in fleet.DESIGNS: return [('body', r) for r in roots], []
    extra = []
    def put(model, at, scale=1.0):
        o = catalog.build(model); extra.append(o)
        o.matrix_world = Matrix.Translation(at) @ Matrix.Scale(scale, 4)
        return o
    kinds = data('modules')
    bpy.context.view_layer.update()
    if '_floor_' not in mid:
        ship, det, _, thr = roots
        slots = [o.matrix_world.copy() for o in ship.children_recursive if o.name.startswith('laser_')]
        groups = [('body', ship), ('detail', det), ('thrusters', thr)]
        for k in kinds:
            if k['slot'] == 'outer': groups += [(k['model'], put(k['model'], M.translation, M.to_scale().x)) for M in slots]
        return groups, extra
    groups = [('body', r) for r in roots]
    shape = next((s for s in data('ships') if s['id'] == sid), None)
    if shape:                                                              # Fit stands the modules on the deck's grid: every size of every kind in turn
        floor = min((o.matrix_world @ Vector(c)).z for r in roots for o in [r] + list(r.children_recursive) if o.type == 'MESH' for c in o.bound_box) + .04     # FitPicture.Plate
        w, h = shape['w'], shape['h']
        free = {(x, y) for x in range(w) for y in range(h)}
        stock = sorted((m for m in catalog.ids('all') if any(k['slot'] == 'inner' and m.startswith('module_' + k['id']) for k in kinds)), key=lambda m: ('2x2' not in m, '1x2' not in m, m))
        for i, (y, x) in enumerate((y, x) for y in range(h) for x in range(w)):
            for m in stock[i % len(stock):] + stock[:i % len(stock)]:
                mw, mh = (2, 2) if '2x2' in m else (1, 2) if '1x2' in m else (1, 1)
                tiles = {(x + a, y + b) for a in range(mw) for b in range(mh)}
                if tiles <= free:
                    free -= tiles
                    groups.append(('modules', put(m, Vector((x + mw / 2 - w / 2, h / 2 - y - mh / 2, floor)))))
                    break
    return groups, extra

# ------------------------------------------------------------------ how a face looks
def srgb(x): return 12.92 * x if x <= .0031308 else 1.055 * min(1.0, x) ** (1 / 2.4) - .055

class Looks:
    """The colour of a face at a point, near enough to say whether two faces differ: base colour times the baked shade, plus the glow."""
    def __init__(s, m, group):
        s.m, s.group = m, group                                            # group: object index -> group
        s.ao = kit.light('ao'); s.memo, s.mats, s.bvhs = {}, {}, {}
        s.glow = {x for f in kit.light('finishes') if f.get('glow') for x in f['materials']}
        s.rays = []
        for i in range(RAYS):
            r = math.sqrt((i + .5) / RAYS); a = i * 2.399963
            s.rays.append(Vector((r * math.cos(a), r * math.sin(a), math.sqrt(1 - r * r))))

    def material(s, name):
        if name not in s.mats:
            mt = bpy.data.materials.get(name) if name else None
            n = mt.node_tree.nodes.get('Principled BSDF') if mt and mt.node_tree else None
            get = lambda k: n.inputs[k].default_value
            s.mats[name] = (list(get('Base Color'))[:3], [c * get('Emission Strength') for c in list(get('Emission Color'))[:3]], get('Metallic') > .5) if n else ([.5] * 3, [0] * 3, False)
        return s.mats[name]

    def occluder(s, oi):
        """What shades this object in the bake: a library part is baked alone, a hull together with its detail layer."""
        baked = lambda i: s.m.obs[i].data.name if 'part' in s.m.obs[i] else ('body' if s.group[i] == 'detail' else s.group[i])
        key = baked(oi)
        if key not in s.bvhs:
            obs = {oi} if 'part' in s.m.obs[oi] else {i for i in range(len(s.m.obs)) if baked(i) == key}
            s.bvhs[key] = (oi, tree([t for t, f in zip(s.m.tris, s.m.tri_face) if s.m.faces[f][0] in obs]))
        return s.bvhs[key]

    def shades(s, fi):
        """The baked shade at each corner of the face (light.json ao; the shader raises it to a power)."""
        oi, pi, vids, n, area, c, mname, pid = s.m.faces[fi]
        o = s.m.obs[oi]
        key = (o.data.name if 'part' in o else o.name, pi)
        if key in s.memo: return s.memo[key]
        out = [1.0] * len(vids)
        if mname not in s.glow:
            first, bvh = s.occluder(oi)
            back = s.m.obs[first].matrix_world @ o.matrix_world.inverted_safe() if first != oi and 'part' in o else Matrix()     # another copy of the part: the first one's shade is its own
            n = (back.to_3x3() @ n).normalized(); c = back @ c
            t = n.cross(Vector((1, 0, 0)) if abs(n.x) < .9 else Vector((0, 1, 0))).normalized(); u = n.cross(t)
            for k, v in enumerate(vids):
                p = back @ s.m.V[v]; p = p + (c - p) * .02 + n * .003
                hit = sum(bvh.ray_cast(p, t * g.x + u * g.y + n * g.z, s.ao['distance'])[0] is not None for g in s.rays)
                out[k] = s.ao['min'] + (1 - s.ao['min']) * (1 - hit / RAYS)
            fa = o.data.attributes.get('flat')
            if fa and fa.data[pi].value: out = [sum(out) / len(out)] * len(out)
            out = [x ** s.ao['power'] for x in out]
        s.memo[key] = out
        return out

    def at(s, fi, corners, p):
        """-> (colour, metal, shading normal) of the face at p, inside its triangle of these three corners."""
        oi, pi, vids, n, area, c, mname, pid = s.m.faces[fi]
        a, b, d = (s.m.V[vids[k]] for k in corners)
        up = (b - a).cross(d - a); full = up.length_squared or 1e-20
        w = [(b - p).cross(d - p).dot(up) / full, (d - p).cross(a - p).dot(up) / full]; w.append(1 - w[0] - w[1])
        sh = s.shades(fi); shade = sum(x * sh[k] for x, k in zip(w, corners))
        base, emit, metal = s.material(mname)
        o = s.m.obs[oi]; ls = list(o.data.polygons[pi].loop_indices)
        if o.matrix_world.determinant() < 0: ls = ls[::-1]
        N = o.matrix_world.to_3x3().inverted_safe().transposed()
        cn = sum((o.data.corner_normals[ls[k]].vector * x for x, k in zip(w, corners)), Vector())
        return [srgb(max(0, .6 * x * shade + e)) for x, e in zip(base, emit)], metal, (N @ cn).normalized()

    def differ(s, a, b, p):
        """What tells the two faces apart for a player: colour, shade, normal or None."""
        (ca, ma, na), (cb, mb, nb) = s.at(*a, p), s.at(*b, p)
        if ma != mb or max(abs(x - y) for x, y in zip(ca, cb)) > LOOK: return 'colour' if s.m.faces[a[0]][6] != s.m.faces[b[0]][6] else 'shade'
        return 'normal' if abs(na.dot(nb)) < BEND else None                # a face seen from behind is lit as if turned round

# ------------------------------------------------------------------ the pairs
def tree(tris):
    return BVHTree.FromPolygons([p for t in tris for p in t], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(len(tris))], epsilon=0.0)

def cut(poly, side):
    out = []
    for i, p in enumerate(poly):
        q = poly[(i + 1) % len(poly)]
        a, b = side(p), side(q)
        if a >= 0: out.append(p)
        if (a >= 0) != (b >= 0): out.append(p + (q - p) * (a / (a - b)))
    return out

def overlap(ta, na, tb, gap):
    """The part of triangle ta that has tb within gap over or under it -> (area, its middle, how far tb is there along na) or None."""
    d0 = [(p - ta[0]).dot(na) for p in tb]
    if min(d0) > gap or max(d0) < -gap: return None
    nb = (tb[1] - tb[0]).cross(tb[2] - tb[0])
    if nb.length < 1e-10: return None
    nb.normalize(); c = nb.dot(na)
    flat = [p - na * d for p, d in zip(tb, d0)]
    poly = list(ta)
    for i in range(3):
        inward = na.cross(flat[(i + 1) % 3] - flat[i]) * (1 if c > 0 else -1)
        poly = cut(poly, lambda p: (p - flat[i]).dot(inward))
        if len(poly) < 3: return None
    away = lambda p: (tb[0] - p).dot(nb) / c
    for sign in (1, -1):
        poly = cut(poly, lambda p: gap - sign * away(p))
        if len(poly) < 3: return None
    area, mid = 0.0, Vector()
    for k in range(1, len(poly) - 1):
        x = (poly[k] - poly[0]).cross(poly[k + 1] - poly[0]).length / 2
        area += x; mid += (poly[0] + poly[k] + poly[k + 1]) * (x / 3)
    if area < 1e-8: return None
    mid /= area
    return area, mid, away(mid)

def candidates(m, gap):
    """Pairs of triangles of different faces, nearly parallel, whose boxes come within gap: found by a grid over the model."""
    T = np.array([[tuple(p) for p in t] for t in m.tris])
    lo, hi, C = T.min(1) - gap, T.max(1) + gap, T.mean(1)
    N = np.array([tuple(m.faces[f][3]) for f in m.tri_face]); face = np.array(m.tri_face)
    long = np.linalg.norm(hi - lo, axis=1)
    size = max(.25, float((hi.max(0) - lo.min(0)).max()) / 64)
    a, b = np.floor(lo / size).astype(int), np.floor(hi / size).astype(int)
    grid = collections.defaultdict(list)
    for i in range(len(T)):
        ax = [np.arange(a[i][k], b[i][k] + 1) for k in range(3)]
        cells = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3)
        if len(cells) > 27: cells = cells[np.abs(((cells + .5) * size - C[i]) @ N[i]) < size * .87 + gap]     # a big tilted triangle: only the boxes its plane passes through
        for c in cells: grid[tuple(c)].append(i)
    done = set()
    for ids in grid.values():
        ids = np.array(ids)
        for s in range(0, len(ids) if len(ids) > 1 else 0, 400):
            part = ids[s:s + 400]
            i, j = np.nonzero(np.abs(N[part] @ N[ids].T) > PARALLEL)
            i, j = part[i], ids[j]
            for keep in (lambda: (i < j) & (face[i] != face[j]), lambda: np.all((lo[i] <= hi[j]) & (lo[j] <= hi[i]), 1),
                         lambda: np.abs(np.einsum('ij,ij->i', C[j] - C[i], N[i])) < gap + (long[i] + long[j]) * .07):       # tilted by up to 4 degrees: the middles may lie further apart
                k = keep(); i, j = i[k], j[k]
            done.update(zip(i.tolist(), j.tolist()))
    return done

def triangles(m):
    """Cuts the faces as the export does (Model cuts a fan, which spills out of a hollow outline) -> the three corners of its face each triangle has."""
    m.tris, m.tri_face, corners = [], [], []
    at = {(f[0], f[1]): i for i, f in enumerate(m.faces)}
    for oi, o in enumerate(m.obs):
        turned = o.matrix_world.determinant() < 0                          # a mirrored copy: Model lists its corners the other way round
        o.data.calc_loop_triangles()
        for t in o.data.loop_triangles:
            P = o.data.polygons[t.polygon_index]; f = at[(oi, t.polygon_index)]
            c = [l - P.loop_start for l in t.loops]
            if turned: c = [P.loop_total - 1 - k for k in c][::-1]
            m.tris.append(tuple(m.V[m.faces[f][2][k]] for k in c)); m.tri_face.append(f); corners.append(tuple(c))
    return corners

def kind_of(mid):
    if '_floor_' in mid: return 'deck'
    if mid in fleet.DESIGNS: return 'ship'
    group, fam = (catalog.MODELS.get(mid) or ('', ''))[:2]
    return 'room' if fam in ('lab', 'places') or group == 'place' else 'gear' if fam in ('gear', 'crew') else 'world'

def check(mid, groups, Model):
    """-> findings as art/check_model.py lists them: (area, part, part, place, why)."""
    m = Model([r for _, r in groups])
    if not m.tris: return []
    corners = triangles(m)
    of = {o.name: g for g, r in groups for o in [r] + list(r.children_recursive)}
    group = [of[o.name] for o in m.obs]
    P = np.array([tuple(v) for v in m.V])
    cams = cameras(kind_of(mid), float(np.linalg.norm(P.max(0) - P.min(0))) / 2)
    widest = max(g for _, _, reach in cams for g, _ in reach)
    skies = {}
    def sky(names):
        if names not in skies: skies[names] = tree([t for t, f in zip(m.tris, m.tri_face) if group[m.faces[f][0]] in names])
        return skies[names]
    looks = Looks(m, group)
    guns = {x['model'] for x in data('modules') if x['slot'] == 'outer'}
    pairs = collections.defaultdict(list)
    for i, j in candidates(m, widest):
        fa, fb = m.tri_face[i], m.tri_face[j]
        ga, gb = group[m.faces[fa][0]], group[m.faces[fb][0]]
        if ga != gb and ga in guns and gb in guns: continue                 # one slot, one gun
        hit = overlap(m.tris[i], m.faces[fa][3], m.tris[j], widest)
        if hit: pairs[(min(fa, fb), max(fa, fb))].append((hit, i, j))
    found = {}
    for (fa, fb), pieces in pairs.items():
        pieces.sort(key=lambda h: -h[0][0])
        A, B = m.faces[fa], m.faces[fb]
        over = sky(tuple(sorted({'body', group[A[0]], group[B[0]]})))
        shown = []                                                          # (camera, directions, gap, area) of the cameras near enough to flicker and big enough to see
        for cam, look_from, reach in cams:
            for g, px in reach:
                if cam == 'stage': g *= stage_share(A[3], '_floor_' in mid)
                elif cam == 'flight' and abs(A[3].z) < .3: g *= .5          # a wall, seen at a slant: the way to the one behind is longer (measured .0010 of .0021)
                area = sum(h[0] for h in (overlap(m.tris[a], m.faces[m.tri_face[a]][3], m.tris[b], g) for _, a, b in pieces[:16]) if h)
                if area >= PIXELS * px * px: shown.append((cam, look_from, g, area)); break
        if not shown: continue
        for (_, at, away), i, j in pieces[:4]:
            n = m.faces[m.tri_face[i]][3]; tags, most = [], 0.0
            for cam, look_from, g, area in shown:
                seen = 0
                for d in look_from:
                    s = 1 if n.dot(d) > 0 else -1
                    if abs(n.dot(d)) > .12 and over.ray_cast(at + n * (s * (max(0.0, away * s) + g * .25 + .0005)), d)[0] is None: seen += 1      # from just over the upper of the two
                if seen >= (2 if len(look_from) > 6 else 1): tags.append(cam); most = max(most, area)
            why = tags and looks.differ((m.tri_face[i], corners[i]), (m.tri_face[j], corners[j]), at)
            if not why: continue
            pa, pb = sorted((m.parts[A[7]]['name'], m.parts[B[7]]['name']))
            key = (pa, pb, *sorted((str(A[6]), str(B[6]))))
            rank = ('flight' in tags, 'stage' in tags, most)
            text = '%s: %s and %s %.4f apart over %.3f cells², facing (%.2f, %.2f, %.2f), %s differs' % ('+'.join(tags), A[6], B[6], abs(away), most, *n, why)
            old = found.get(key)
            if not old or rank > old[0]: found[key] = [rank, pa, pb, at, text, (old[5] if old else 0) + 1]
            else: old[5] += 1
            break
    return [(rank[2], pa, pb, at, text + (', %d places' % n if n > 1 else '')) for rank, pa, pb, at, text, n in found.values()]

# ------------------------------------------------------------------ planted faults (art/check_model.py --selftest --zfight-wide)
def selftest(Model):
    """-> the names of the plants it gets wrong: faults it must find, with the camera that shows them, and faces it must leave alone."""
    def plate(z, half, mat='paint_2', at=(0, 0), side=None):
        """A square at height z; side=-1: on the -y side of the block below, z out of it."""
        q = [(-half, -half), (half, -half), (half, half), (-half, half)]
        return lambda b: b.face([b.vert((x + at[0], y + at[1], z) if side is None else (x, -1 - z, y + .5)) for x, y in q], mat)
    block = lambda b: b.box(0, 0, 0, 2, 2, 1, 'metal')
    wall = lambda b: (b.box(0, 0, -.2, 4, 4, .2, 'station_white'), b.box(0, 2.2, -.2, 4, .4, 2.2, 'station_white'))
    cases = [('another colour in one plane', 'flight', (block, plate(1, .5))),
             ('a gap too small for the flight camera', 'flight', (block, plate(1.002, .5))),
             ('a side wall, seen from the side', 'viewer', (block, plate(0, .3, side=-1))),
             ('an underside, seen from below', 'viewer', (block, plate(0, .5))),
             ('one colour with another shade', 'flight', (wall, plate(0, .7, 'station_white', (0, 1.25)))),
             ('a wide gap', None, (block, plate(1.05, .5))),
             ('one colour and shade', None, (block, plate(1, .5, 'metal'))),
             ('hidden under a box', None, (block, plate(1, .5), lambda b: b.box(0, 0, .9, 1.5, 1.5, .5, 'metal')))]
    wrong = []
    for name, cam, draws in cases:
        b = kit.B()
        for d in draws: d(b)
        o = b.build('fx_wide')
        text = ' '.join(f[4].split(':')[0] for f in check('fx_wide', [('body', o)], Model))
        if (cam not in text) if cam else text: wrong.append('%s (%s)' % (name, text or 'nothing'))
        bpy.data.objects.remove(o)
    return wrong
