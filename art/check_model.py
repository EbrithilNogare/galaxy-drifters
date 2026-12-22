# The model checker (docs/design/06-art-style.md -> Check a model): faults a picture hides, found in the geometry. Prints no pictures.
# blender -b --factory-startup -P art/check_model.py -- <id|all|ships|family|prefix ...> [--limit 20] [--why] [--full]
#     [--zfight-wide] [--selftest] [--baseline art/check_baseline.txt] [--write-baseline art/check_baseline.txt]
# --selftest: first one planted fault per category (art/check_model.py -> FIXTURES) must be found, so the checker cannot go blind.
# --baseline: the known findings (one per line: model, category, the two parts); a finding not in it, or a line of it no longer
# found, fails (the file may only shrink). The last line is CHECK_MODEL OK or CHECK_MODEL FAIL (tools/check/art.js reads it).
# Models: a ship id (hull + detail + guns + thrusters, as the player's ship), <ship>_floor_<n>, every catalog id (art/catalog.py).
# Per model one line per category, PASS or FAIL (with many models only the failing ones, unless --full), then a summary and the
# worst findings over all models (at most --limit, 20 by default), each with the two parts and a position in cells; --why adds the reason.
#   zfight      coplanar overlapping faces of different materials (they flicker in the game; one colour on both cannot be seen), where a player sees them:
#               facing up or toward the game camera, and nothing of the model above them
#               --zfight-wide checks it as the player sees it instead (art/zfight.py): one colour with another shade, every side, the gap of every
#               camera of the game, the ship with its guns, thrusters and modules; the report names the cameras (--why). tools/check.js runs it.
#               --zfight-viewer also lists what only the Debug model viewer shows (from below, from very far)
#   clip        a part that passes through another and shows on both sides of it; a part sunk into another (a greeble in a hull)
#               is fine, so is a poke shorter than CLIP_TOL, a part placed with allow_clip (kit.B.allow_clip, part_def(allow_clip=True))
#   normals     an inside-out closed part, faces wound against their neighbours, shading normals that face into their face
#   aograd      a big face facing up (at least AOG_AREA cells²) outside a flat() block whose baked AO would change across it by more than AOG_SPREAD
#               of its shade (a deck beside a wall, a roof under a taller block): the bake is per vertex, so the face fades from dark to light
#               like smoke. Fix: draw it inside kit.B.flat() (one AO value per face) or cut it up; estimated here from rays, not a bake
#               Enforced on AOG_MODELS (the models already fixed); --aograd-all runs it on every model (the work left, card flat-panels-all)
#   degenerate  faces with (almost) no area
#   loose       vertices or edges that belong to no face
#   materials   a face without a material, a material whose colour is not one of the 32 of the palette
import sys, os, math, collections, bisect
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, catalog, fleet, shipkit, zfight

CATS = ['zfight', 'normals', 'aograd', 'clip', 'degenerate', 'loose', 'materials']     # also the order of the findings: the worst kinds first
ZF_GAP = .0019      # cells (1.4 cm): planes closer than this fight in the depth buffer at the game camera's distance (near plane 1, about 120 cells away)
ZF_AREA = 1e-4      # cells² (about 50 cm²): smaller overlaps are edges touching, not faces
CLIP_TOL = .03      # cells (22 cm): a poke shorter than this does not show
FLAT = .05          # cells (36 cm): a part thinner than this (a strip, a plate, a panel) lies on things, it cannot poke through them
DEGEN = 1e-6        # cells²
EPS = 1e-5
AOG_AREA = 1.0      # cells² (a 1 x 1 cell face is about 60 px at the game camera): smaller faces cannot fade across a stretch a player sees
AOG_SPREAD = .2     # of the shade (light.json ao: lo + (1 - lo) x, to the power): this much between two corners of a face is a smoky gradient
AOG_RAYS = 24
AOG_MODELS = ('nano', 'micro', 'mili', 'maxf', 'mids', 'midt', 'bigs', 'bigt', 'max', 'maxs', 'maxt')   # models whose roofs are drawn in flat(): the check is enforced there; add a model when its roofs are fixed (card flat-panels-all); --aograd-all runs it on every model to show the work left
UP = Vector((0, 0, 1))
CAM = Vector((0, -math.sin(math.radians(23.8)), math.cos(math.radians(23.8))))   # toward the game camera: above and a little behind (art.camera)

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
def opt(name, default):
    if name in args:
        i = args.index(name); v = args[i + 1]; del args[i:i + 2]; return type(default)(v)
    return default
LIMIT = opt('--limit', 20)
BASE = opt('--baseline', ''); WRITE = opt('--write-baseline', '')
SELF = '--selftest' in args
ALL_AOG = '--aograd-all' in args
WIDE = '--zfight-wide' in args
AOG_PREFIX = ('module_', 'station_', 'base_')   # families already fixed, by id prefix
VIEWER = '--zfight-viewer' in args
WHY = '--why' in args; FULL = '--full' in args
want = [a for a in args if not a.startswith('--')] or ['all']

def targets():
    ships = list(fleet.DESIGNS)
    out = []
    for w in want:
        if w in ('all', 'ships') or w in ships:
            for sid in ships if w in ('all', 'ships') else [w]:
                out.append(sid); out += ['%s_floor_%d' % (sid, f) for f in range(shipkit.Ship(sid).floors)]
        elif '_floor_' in w: out.append(w)
        if w != 'ships' and w not in ships and '_floor_' not in w: out += catalog.ids(w)
    return list(dict.fromkeys(out))

def build(mid):
    """The model as the game shows it -> its root objects."""
    if mid.split('_floor_')[0] in fleet.DESIGNS:
        return fleet.build(mid) if '_floor_' in mid else fleet.build(mid)
    return [catalog.build(mid, picture=True)]

# ------------------------------------------------------------------ the model as plain data: world triangles, faces, parts
class Model:
    def __init__(s, roots):
        bpy.context.view_layer.update()
        obs = [o for r in roots for o in [r] + list(r.children_recursive) if o.type == 'MESH' and len(o.data.polygons)]
        s.obs = obs
        s.mid = ''          # the model's id (main sets it); a floor is checked for other faults only
        s.V = []            # world vertex positions, all objects
        s.faces = []        # (object index, polygon index, [vertex ids], normal, area, centre, material name, part id)
        s.parts = []        # part id -> dict(name, verts set, faces list, closed, clip_ok)
        s.tris, s.tri_face = [], []
        s.bad_mat = []
        for oi, o in enumerate(obs):
            me, M = o.data, o.matrix_world
            N = M.to_3x3().inverted_safe().transposed()
            mirrored = M.determinant() < 0                                  # a mirrored copy: the game turns its winding round too
            base = len(s.V)
            s.V += [M @ v.co for v in me.vertices]
            ok_attr = me.attributes.get('allow_clip')
            ok = [0] * len(me.polygons)
            if ok_attr and ok_attr.domain == 'FACE': ok = [d.value for d in ok_attr.data]
            # parts: the connected pieces of the mesh (one primitive of the kit each, or one placed library part)
            root = list(range(len(me.vertices)))
            def find(a):
                while root[a] != a: root[a] = root[root[a]]; a = root[a]
                return a
            for p in me.polygons:
                vs = p.vertices
                for k in range(1, len(vs)):
                    a, b = find(vs[0]), find(vs[k])
                    if a != b: root[a] = b
            comp = {}
            mats = me.materials
            for p in me.polygons:
                c = find(p.vertices[0])
                if c not in comp:
                    comp[c] = len(s.parts)
                    s.parts.append(dict(obj=oi, faces=[], verts=set(), clip_ok=bool(o.get('allow_clip')), edges=collections.Counter(), mats=collections.Counter()))
                pid = comp[c]; P = s.parts[pid]
                vids = [base + v for v in p.vertices]
                if mirrored: vids = vids[::-1]
                mi = p.material_index
                m = mats[mi] if mi < len(mats) else None
                mname = m.name if m else None
                pts = [s.V[v] for v in vids]
                n = (N @ p.normal).normalized() * (-1 if mirrored else 1)
                area = sum(((pts[k] - pts[0]).cross(pts[k + 1] - pts[0])).length / 2 for k in range(1, len(pts) - 1))
                fi = len(s.faces)
                s.faces.append((oi, p.index, vids, n, area, sum(pts, Vector()) / len(pts), mname, pid))
                P['faces'].append(fi); P['verts'].update(vids); P['mats'][mname] += area
                if ok[p.index]: P['clip_ok'] = True
                for k in range(len(vids)): P['edges'][(vids[k], vids[(k + 1) % len(vids)])] += 1
                for k in range(1, len(pts) - 1):
                    s.tris.append((pts[0], pts[k], pts[k + 1])); s.tri_face.append(fi)
        for pid, P in enumerate(s.parts):
            und = collections.Counter()
            for (a, b), c in P['edges'].items(): und[(min(a, b), max(a, b))] += c
            P['closed'] = all(c == 2 for c in und.values())
            o = s.obs[P['obj']]
            mat = max(P['mats'], key=P['mats'].get) if P['mats'] else None
            P['name'] = o['part'] if 'part' in o else ('%s/%s' % (o.name, mat))
        s._bvh = {}
        s.sky = BVHTree.FromPolygons([p for t in s.tris for p in t], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(len(s.tris))], epsilon=0.0) if s.tris else None

    def seen(s, p, n):
        """Can a player see the surface at p facing n: it faces up or toward the game camera, and nothing of the model is in the way."""
        for d in (UP, CAM):
            if n.dot(d) > .05 and s.sky.ray_cast(p + n * .004 + d * .001, d)[0] is None: return True
        return False

    def bvh(s, pid):
        """A BVH of one part (world space), made when first needed."""
        if pid not in s._bvh:
            P = s.parts[pid]
            vids = sorted(P['verts']); idx = {v: i for i, v in enumerate(vids)}
            s._bvh[pid] = BVHTree.FromPolygons([s.V[v] for v in vids], [[idx[v] for v in s.faces[f][2]] for f in P['faces']], epsilon=0.0)
        return s._bvh[pid]

    def size(s, pid):
        P = s.parts[pid]
        if 'size' not in P:
            pts = [s.V[v] for v in P['verts']]
            d = Vector([max(p[k] for p in pts) for k in range(3)]) - Vector([min(p[k] for p in pts) for k in range(3)])
            P['size'] = max(d.x, 1e-3) * max(d.y, 1e-3) * max(d.z, 1e-3)          # the box it fills: a long thin beam is small
        return P['size']

    def thin(s, pid):
        """The smallest extent of a part's box."""
        P = s.parts[pid]
        if 'thin' not in P:
            pts = [s.V[v] for v in P['verts']]
            P['thin'] = min(max(p[k] for p in pts) - min(p[k] for p in pts) for k in range(3))
        return P['thin']

    def inside(s, pid, p):
        """Is the point inside the closed part pid (by the face nearest to it)?"""
        loc, n, _, d = s.bvh(pid).find_nearest(p)
        return loc is not None and d > EPS and (p - loc).dot(n) < 0

def fmt(v): return '(%.2f, %.2f, %.2f)' % tuple(v)

# ------------------------------------------------------------------ the checks; each returns findings (severity, a, b, position, why)
def check_materials(m):
    pal = [kit.lin(c) for c in kit.PALETTE.values()]
    out, seen = [], set()
    for oi, pi, vids, n, area, c, mname, pid in m.faces:
        o = m.obs[oi]
        if mname is None:
            if (oi, 'none') not in seen:
                seen.add((oi, 'none')); out.append((1, o.name, 'no material', c, 'a face has no material slot'))
            continue
        if mname in seen: continue
        seen.add(mname)
        mt = bpy.data.materials[mname]
        node = mt.node_tree.nodes.get('Principled BSDF') if mt.node_tree else None
        col = list(node.inputs['Base Color'].default_value)[:3] if node else list(mt.diffuse_color)[:3]
        if not any(max(abs(a - b) for a, b in zip(col, q)) < 1e-4 for q in pal):
            out.append((1, o.name, mname, c, 'material %s has a colour that is not in the palette (gdd-data.js -> art.palette)' % mname))
    return out

def check_loose(m):
    out = []
    for o in m.obs:
        me = o.data
        used = set(v for p in me.polygons for v in p.vertices)
        lv = [v for v in me.vertices if v.index not in used]
        fe = set(k for p in me.polygons for k in p.edge_keys)
        le = [e for e in me.edges if e.key not in fe]
        if lv or le:
            at = o.matrix_world @ (lv[0].co if lv else me.vertices[le[0].vertices[0]].co)
            out.append((len(lv) + len(le), o.name, '-', at, '%d loose vertices, %d loose edges' % (len(lv), len(le))))
    return out

def check_degenerate(m):
    out = []
    for oi, pi, vids, n, area, c, mname, pid in m.faces:
        if area < DEGEN: out.append((DEGEN - area, m.parts[pid]['name'], mname, c, 'face %d of %s has area %.1e cells²' % (pi, m.obs[oi].name, area)))
    return out

FOLDED = .05    # cells²: smaller folded slivers cannot be seen

def check_normals(m):
    out = []
    for pid, P in enumerate(m.parts):
        und = collections.Counter()
        for (a, b), c in P['edges'].items(): und[(min(a, b), max(a, b))] += c
        bad = [e for e, c in P['edges'].items() if c > 1 and und[(min(e), max(e))] == 2]   # a plain edge walked twice the same way: neighbours disagree
        if bad:
            out.append((len(bad), P['name'], '-', m.V[bad[0][0]], '%d edges where neighbouring faces are wound against each other' % len(bad)))
            continue
        if P['closed'] and len(P['faces']) > 3:
            vol = 0.0
            for f in P['faces']:
                pts = [m.V[v] for v in m.faces[f][2]]
                for k in range(1, len(pts) - 1): vol += pts[0].dot(pts[k].cross(pts[k + 1])) / 6
            if vol < -1e-7:
                c = sum((m.V[v] for v in P['verts']), Vector()) / len(P['verts'])
                out.append((-vol * 1000, P['name'], '-', c, 'a closed part is inside out (volume %.2e cells³)' % vol))
    for o in m.obs:                                                          # shading normals pointing into their own face
        me = o.data
        if not hasattr(me, 'corner_normals'): continue
        cn = me.corner_normals
        bad = [p for p in me.polygons if p.area > DEGEN and any(cn[l].vector.dot(p.normal) < -.05 for l in p.loop_indices)]
        if bad:
            out.append((len(bad), o.name, '-', o.matrix_world @ bad[0].center, '%d faces whose shading normals point into the face (dark, flickering shading)' % len(bad)))
        me.calc_loop_triangles()                                             # a face folded over itself: one of its triangles faces the other way, a hole in the game
        bad = [t for t in me.loop_triangles if t.area > FOLDED and t.normal.dot(me.polygons[t.polygon_index].normal) < 0]
        if bad:
            out.append((len(bad), o.name, '-', o.matrix_world @ bad[0].center, '%d triangles of a face that folds over itself (a hole in the game)' % len(bad)))
    return out

def _tri2(t, u, w, o):
    return [((p - o).dot(u), (p - o).dot(w)) for p in t]

def _clip(subj, clipper):
    """Sutherland-Hodgman: convex polygon subj clipped by convex polygon clipper (both counter-clockwise)."""
    out = subj
    for i in range(len(clipper)):
        a, b = clipper[i], clipper[(i + 1) % len(clipper)]
        inp, out = out, []
        if not inp: break
        side = lambda p: (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
        for j in range(len(inp)):
            p, q = inp[j], inp[(j + 1) % len(inp)]
            sp, sq = side(p), side(q)
            if sp >= 0: out.append(p)
            if (sp >= 0) != (sq >= 0):
                t = sp / (sp - sq); out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out

def _area2(poly):
    return sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly))) / 2

def check_zfight(m):
    ftris = collections.defaultdict(list)
    for t, f in zip(m.tris, m.tri_face): ftris[f].append(t)
    buckets = collections.defaultdict(list)
    for fi, (oi, pi, vids, n, area, c, mname, pid) in enumerate(m.faces):
        if area < ZF_AREA: continue
        buckets[(round(n.x * 40), round(n.y * 40), round(n.z * 40))].append((n.dot(c), fi))
    pairs = {}
    for lst in buckets.values(): lst.sort()
    near = [(i, j, k) for i in (-1, 0, 1) for j in (-1, 0, 1) for k in (-1, 0, 1)]
    for key, lst in buckets.items():
        for nb in near:                                                          # the next buckets too: a normal can sit on a rounding edge
            k2 = (key[0] + nb[0], key[1] + nb[1], key[2] + nb[2])
            if k2 < key or k2 not in buckets: continue
            other = buckets[k2]
            for i, (d, fi) in enumerate(lst):
                Fa = m.faces[fi]
                pa = [m.V[v] for v in Fa[2]]
                lo = Vector([min(p[k] for p in pa) for k in range(3)]); hi = Vector([max(p[k] for p in pa) for k in range(3)])
                start = i + 1 if k2 == key else bisect.bisect_left(other, (d - ZF_GAP, -1))
                for d2, fj in other[start:]:
                    if d2 - d > ZF_GAP: break
                    if abs(d2 - d) > ZF_GAP: continue
                    Fb = m.faces[fj]
                    if Fa[6] == Fb[6]: continue                                      # one colour on both: the flicker cannot be seen
                    if Fa[3].dot(Fb[3]) < .9995: continue
                    pb = [m.V[v] for v in Fb[2]]
                    if max(abs(Fa[3].dot(p - pa[0])) for p in pb) > ZF_GAP: continue    # tilted against each other, not one plane
                    if any(min(p[k] for p in pb) > hi[k] + EPS or max(p[k] for p in pb) < lo[k] - EPS for k in range(3)): continue
                    n = Fa[3]; u = n.orthogonal().normalized(); w = n.cross(u); o = pa[0]
                    ov, cx, cy = 0.0, 0.0, 0.0
                    for ta in ftris[fi]:
                        A = _tri2(ta, u, w, o)
                        if _area2(A) < 0: A = A[::-1]
                        for tb in ftris[fj]:
                            Bq = _tri2(tb, u, w, o)
                            if _area2(Bq) < 0: Bq = Bq[::-1]
                            poly = _clip(A, Bq)
                            if len(poly) > 2:
                                a = abs(_area2(poly)); ov += a
                                cx += a * sum(q[0] for q in poly) / len(poly); cy += a * sum(q[1] for q in poly) / len(poly)
                    if ov < ZF_AREA: continue
                    if not m.seen(o + u * (cx / ov) + w * (cy / ov), n): continue        # hidden: under a roof, inside, facing down
                    pa_, pb_ = Fa[7], Fb[7]
                    pk = (min(pa_, pb_), max(pa_, pb_), Fa[6], Fb[6])
                    old = pairs.get(pk)
                    if not old or old[0] < ov:
                        pairs[pk] = (ov, m.parts[pa_]['name'], m.parts[pb_]['name'], o + u * (cx / ov) + w * (cy / ov),
                                     'faces of %s and %s lie %.4f apart and overlap %.3f cells², facing %s' % (Fa[6], Fb[6], abs(d2 - d), ov, fmt(Fa[3])))
    return list(pairs.values())

def check_clip(m):
    if not m.tris: return []
    allbvh = BVHTree.FromPolygons([p for t in m.tris for p in t], [(3 * i, 3 * i + 1, 3 * i + 2) for i in range(len(m.tris))], epsilon=0.0)
    hits = collections.defaultdict(list)
    for i, j in allbvh.overlap(allbvh):
        a, b = m.faces[m.tri_face[i]][7], m.faces[m.tri_face[j]][7]
        if a < b: hits[(a, b)].append(i)
    partners = collections.defaultdict(set)
    for a, b in hits: partners[a].add(b); partners[b].add(a)
    out = []
    for (a, b), tris in hits.items():
        if m.parts[a]['clip_ok'] or m.parts[b]['clip_ok']: continue
        at = sum((sum(m.tris[t], Vector()) / 3 for t in tris), Vector()) / len(tris)
        for x, y in ((a, b), (b, a)):
            if m.size(x) > m.size(y) or m.thin(x) < FLAT: continue    # only a smaller, solid part can pass through: a wall running through a
            poke = through(m, x, y, partners[x], allbvh)                 # locker set into it is fine, so is a stripe under a box
            if poke > CLIP_TOL:
                out.append((poke, m.parts[x]['name'], m.parts[y]['name'], at, '%s passes through %s and shows %.2f cells on its far side' % (m.parts[x]['name'], m.parts[y]['name'], poke)))
    return out

def through(m, x, y, partners, sky):
    """How far part x shows on the far side of part y (0 if it does not pass through): x's visible vertices (inside no solid partner)
    split into pieces by y's surface; the poke is the smaller piece's distance from y."""
    P = m.parts[x]
    solids = [q for q in partners if m.parts[q]['closed']]
    vis = set(v for v in P['verts'] if not any(m.inside(q, m.V[v]) for q in solids))
    if len(vis) < 2: return 0
    by = m.bvh(y)
    root = {v: v for v in vis}
    def find(a):
        while root[a] != a: root[a] = root[root[a]]; a = root[a]
        return a
    for (a, b) in P['edges']:
        if a not in vis or b not in vis: continue
        d = m.V[b] - m.V[a]; L = d.length
        if L < EPS: continue
        hit = by.ray_cast(m.V[a], d / L, L)
        if hit[0] is not None and EPS < hit[3] < L - EPS: continue       # this edge crosses y
        ra, rb = find(a), find(b)
        if ra != rb: root[ra] = rb
    groups = collections.defaultdict(list)
    for v in vis: groups[find(v)].append(v)
    if len(groups) < 2: return 0
    gs = sorted(groups.values(), key=lambda g: max(by.find_nearest(m.V[v])[3] for v in g))
    far = gs[-2]                                                         # the smaller piece: what shows on the far side
    if not any(sky.ray_cast(m.V[v] + d * 1e-3, d)[0] is None for v in far for d in (UP, CAM)): return 0    # under a roof or a deck: never seen
    return max(by.find_nearest(m.V[v])[3] for v in far)


# ------------------------------------------------------------------ planted faults: each category must find its own
def _aogrid():
    """Fixed cosine-weighted directions about +Z (a golden spiral: the same on every run)."""
    out = []
    for i in range(AOG_RAYS):
        r_ = math.sqrt((i + .5) / AOG_RAYS); a = i * 2.399963
        out.append(Vector((r_ * math.cos(a), r_ * math.sin(a), math.sqrt(1 - r_ * r_))))
    return out

def check_aograd(m):
    """Big up-facing faces whose AO (estimated with rays up to light.json ao.distance) differs across their corners: the bake is per vertex.
    Outside models only: a floor (<ship>_floor_<n>) is a room with furniture on it, which shades its tiles on purpose."""
    if '_floor_' in m.mid or (m.mid and m.mid not in AOG_MODELS and not m.mid.startswith(AOG_PREFIX) and not ALL_AOG): return []
    ao = kit.light('ao'); lo, power, dist = ao['min'], ao['power'], ao['distance']
    grid = _aogrid(); out = []; worst = {}
    for oi, pi, vids, n, area, c, mname, pid in m.faces:
        if area < AOG_AREA or n.z < .5 or len(vids) > 8: continue
        fa = m.obs[oi].data.attributes.get('flat')
        if fa and fa.data[pi].value: continue                               # one AO value per face already
        t = n.cross(Vector((1, 0, 0)) if abs(n.x) < .9 else Vector((0, 1, 0))).normalized(); u = n.cross(t)
        shade = []
        for v in vids:
            p = m.V[v] + n * .003; hit = 0
            for g in grid:
                d = t * g.x + u * g.y + n * g.z
                if m.sky.ray_cast(p, d, dist)[0] is not None: hit += 1
            shade.append((lo + (1 - lo) * (1 - hit / len(grid))) ** power)
        spread = max(shade) - min(shade)
        if spread > AOG_SPREAD and spread > worst.get(pid, (0,))[0]:
            worst[pid] = (spread, c, area)
    for pid, (spread, c, area) in worst.items():
        out.append((spread, m.parts[pid]['name'], '-', c, 'a face of %.1f cells² facing up fades by %.0f%% of its shade across (baked AO is per vertex): draw it in flat() or cut it up' % (area, spread * 100)))
    return out

def wide(mid, roots):
    """check_zfight as the player sees it: art/zfight.py on the model put together as in the game."""
    stdout, extra = sys.stdout, []
    try:
        with open(os.devnull, 'w') as sys.stdout: groups, extra = zfight.assemble(mid, roots)
        sys.stdout = stdout
        return [f for f in zfight.check(mid, groups, Model) if VIEWER or not f[4].startswith('viewer:')]
    finally:
        sys.stdout = stdout
        for r in extra:
            for o in [r] + list(r.children_recursive): bpy.data.objects.remove(o)

CHECKS = {'zfight': check_zfight, 'normals': check_normals, 'aograd': check_aograd, 'clip': check_clip, 'degenerate': check_degenerate, 'loose': check_loose, 'materials': check_materials}

def _raw(name, verts, faces, mat='metal'):
    """A mesh object straight from points and faces, without the kit's clean-up (so a fault stays in)."""
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.update()
    me.materials.append(kit.MATS[mat])
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    return o

CUBE_V = [(x, y, z) for z in (0, 1) for y in (0, 1) for x in (0, 1)]
CUBE_F = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]     # wound outward

def fixture(cat):
    if cat == 'zfight':                                       # a decal lying exactly on a roof, in another colour
        b = kit.B(); b.gap = 0; b.box(0, 0, 0, 2, 2, 1, 'metal'); b.face([b.vert(p) for p in ((-.5, -.5, 1), (.5, -.5, 1), (.5, .5, 1), (-.5, .5, 1))], 'paint_2')
        return [b.build('fx_zfight')]
    if cat == 'clip':                                         # a bar through a thin wall, out on both sides
        b = kit.B(); b.box(0, 0, 0, .2, 3, 2, 'metal'); b.box(0, 0, .5, 2, .4, .4, 'paint_2')
        return [b.build('fx_clip')]
    if cat == 'aograd':                                       # a big slab one corner pair of which stands against a tall wall
        b = kit.B(); b.box(0, 0, 0, 4, 4, .2, 'metal'); b.box(0, 2.2, 0, 4, .4, 2, 'metal')
        return [b.build('fx_aograd')]
    if cat == 'normals':                                      # a box wound inside out
        return [_raw('fx_normals', CUBE_V, [f[::-1] for f in CUBE_F])]
    if cat == 'degenerate':                                   # a box and a face of three points on one line
        return [_raw('fx_degenerate', CUBE_V + [(2, 0, 0), (3, 0, 0), (4, 0, 0)], CUBE_F + [(8, 9, 10)])]
    if cat == 'loose':                                        # a box and a point of nothing
        return [_raw('fx_loose', CUBE_V + [(3, 3, 3)], CUBE_F)]
    if cat == 'materials':                                    # a box in a colour the palette does not have
        o = _raw('fx_materials', CUBE_V, CUBE_F)
        o.data.materials[0] = kit.mat('fx_off', '#%02x%02x%02x' % (250, 3, 250))
        return [o]

def selftest():
    blind = []
    for cat in CATS:
        roots = fixture(cat)
        if not CHECKS[cat](Model(roots)): blind.append(cat)
        for r in roots:
            for o in [r] + list(r.children_recursive): bpy.data.objects.remove(o)
    if WIDE: blind += ['zfight-wide: ' + w for w in zfight.selftest(Model)]
    print('SELFTEST %s' % ('OK: every category finds its planted fault' if not blind else 'BLIND: ' + ', '.join(blind)))
    return not blind

# ------------------------------------------------------------------ run
def main():
    kit.scene()
    ok = selftest() if SELF else True
    ids = targets()
    many = len(ids) > 3
    stdout = sys.stdout
    findings, summary, failing = [], {c: [0, 0] for c in CATS}, []
    for mid in ids:
        sys.stdout = open(os.devnull, 'w')                                  # the builders' own prints (TRIS, PLAN...) stay out
        try: roots = build(mid)
        finally: sys.stdout.close(); sys.stdout = stdout
        m = Model(roots); m.mid = mid
        res = {c: CHECKS[c](m) for c in CATS if not (WIDE and c == 'zfight')}
        if WIDE: res['zfight'] = wide(mid, roots)
        fails = [c for c in CATS if res[c]]
        for c in CATS:
            if res[c]: summary[c][0] += 1; summary[c][1] += len(res[c])
            for sev, a, b, at, why in res[c]: findings.append((CATS.index(c), -sev, mid, c, a, b, at, why))
        if not many or FULL:
            for c in CATS: print('%-22s %-10s %s' % (mid, c, ('FAIL %d' % len(res[c])) if res[c] else 'PASS'))
        elif fails:
            failing.append('%-22s FAIL %s' % (mid, ', '.join('%s %d' % (c, len(res[c])) for c in fails)))
        for r in roots:
            for o in [r] + list(r.children_recursive): bpy.data.objects.remove(o)
    for l in failing[:LIMIT]: print(l)
    if len(failing) > LIMIT: print('... %d more failing models (--limit N)' % (len(failing) - LIMIT))
    print('SUMMARY %d models: %s' % (len(ids), '  '.join('%s %d/%d' % (c, summary[c][0], summary[c][1]) for c in CATS)) + '   (models failing/findings)')
    findings.sort()
    key = lambda f: '%s\t%s\t%s ~ %s' % (f[2], f[3], f[4], f[5])
    same = collections.Counter(key(f) for f in findings)                   # copies of one part: one line, counted
    shown, seen = [], set()
    for f in findings:
        if key(f) not in seen: seen.add(key(f)); shown.append(f)
    if BASE:                                                               # only what is not known yet is shown
        known = set(l.rstrip('\n') for l in open(BASE) if l.strip() and not l.startswith('#')) if os.path.exists(BASE) else set()
        stale = sorted(known - seen)
        shown = [f for f in shown if key(f) not in known]
        print('BASELINE %d known, %d new, %d gone (remove those lines: the file may only shrink)' % (len(known), len(shown), len(stale)))
        for l in stale[:LIMIT]: print('  gone: ' + l.replace('\t', '  '))
        ok = ok and not shown and not stale
    for i, (_, sev, mid, c, a, b, at, why) in enumerate(shown[:LIMIT]):
        n = same[key((0, 0, mid, c, a, b))]
        print('%2d %-10s %-16s %s ~ %s at %s%s%s' % (i + 1, c, mid, a, b, fmt(at), (' x%d' % n) if n > 1 else '', ('  -- ' + why) if WHY else ''))
    if len(shown) > LIMIT: print('... %d more (--limit N)' % (len(shown) - LIMIT))
    if WRITE:
        with open(WRITE, 'w') as fh:
            fh.write('# Known findings of art/check_model.py (model, category, the two parts), accepted for now: the list may only shrink.\n')
            fh.write('# Written by: blender -b --factory-startup -P art/check_model.py -- all --write-baseline art/check_baseline.txt\n')
            for k in sorted(seen): fh.write(k + '\n')
        print('WROTE', WRITE, len(seen))
    print('CHECK_MODEL ' + ('OK' if ok else 'FAIL'))

main()
