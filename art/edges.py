# Edge marks: where a model's sharp edges are, written into the three vertex colour channels the baked AO leaves free
# (docs/design/06-art-style.md). kit.export runs it on every .glb it writes; by hand, on files already exported:
# python3 art/edges.py [--sizes] <file.glb ...>     needs numpy (Blender has it)
# A sharp edge that sticks out takes one channel (green, blue or alpha) of its triangle: 0 along the edge, 1 at the corner
# opposite. The shader divides the channel by its screen derivative and has the distance to the edge in pixels.
# Red (the AO), positions, normals, materials and the order of the triangles stay exactly as they are; corners whose marks
# differ get their own vertex. See-through materials keep their colours: glTFast's own shader draws them and tints by all four
# channels. Running it twice gives the same file.
# It also makes the UV maps for the material pictures of data/light.json (lay): the one place that decides how a picture lies on a face.
#   A picture of grain (paint, metal, rock) goes on every face: faces that bend gently into each other are unfolded into one flat chart, never
#   stretched, and the strokes run along the part. UVs are in units, so the size of a tile stays a number of light.json.
#   A picture with lines ("lines": deck plates) goes only where plates could be laid: a flat rectangle of four plates or more, cut clean at its edges, or a big
#   floor whose edges stand square to each other. Round hubs, wedges, strips and small patches carry none (NONE) and keep the plain brush.
#   Solar cells ("cells") need a true rectangle: whole cells inside a metal frame. Anything else stops the export: a solar panel is a rectangle.
import json, math, os, struct, sys
import numpy as np

with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'data', 'light.json')) as _f:
    PICTURES = {m: p for p in next(e for e in json.load(_f) if e['id'] == 'default')['paint']['pictures'] for m in p['materials']}
NONE = -1000.0            # the UV of a face that carries no picture (GDPaint.hlsl)
FOLD = math.cos(math.radians(46))       # faces that bend less than this into each other are one chart
SQUARE = math.radians(3)                # how far an edge may be off and still count as square to the others
CREASE = math.cos(math.radians(30))
TYPES = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDTH = dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4, MAT4=16)
ORDERS = [(0, 1, 2), (0, 2, 1), (1, 0, 2), (1, 2, 0), (2, 0, 1), (2, 1, 0)]


def sharp(pos):
    """For every triangle: whether the edge opposite each of its corners is a sharp one that sticks out (folds inward are
    left out: the baked AO already darkens them)."""
    n = len(pos) // 3
    tri = pos.reshape(n, 3, 3).astype(np.float64)
    _, weld = np.unique(np.round(pos, 3), axis=0, return_inverse=True)
    weld = weld.reshape(n, 3).tolist()
    fn = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
    fn = np.round(fn / np.maximum(np.linalg.norm(fn, axis=1), 1e-12)[:, None], 6).tolist()
    tri = tri.tolist()
    dot = lambda a, b: round(a[0] * b[0] + a[1] * b[1] + a[2] * b[2], 5)     # rounded: two faces that tie must tie on every run
    book = {}
    for t in range(n):
        for k in range(3):
            a, b = weld[t][(k + 1) % 3], weld[t][(k + 2) % 3]
            book.setdefault((min(a, b), max(a, b)), []).append((t, k))
    out = np.zeros((n, 3), bool)
    for sides in book.values():
        for t, k in sides:
            others = [(dot(fn[t], fn[u]), u, c) for u, c in sides if u != t]
            if others:
                bend, u, c = min(others)
                far, near = tri[u][c], tri[t][(k + 1) % 3]
                out[t, k] = bend < CREASE and dot(fn[t], [far[x] - near[x] for x in range(3)]) < 0
    return out


def edge_marks(pos, nrm, ao, mat):
    """The marks of every corner, 0 or 255 in three channels. Which channel an edge takes is chosen so that as few vertices
    as possible have to be doubled."""
    corners = np.zeros(len(pos), np.dtype([('p', '<f4', 3), ('n', '<f4', 3), ('a', '<f4'), ('m', '<i4')]))
    corners['p'], corners['n'], corners['a'], corners['m'] = pos, nrm, ao, mat
    _, vertex = np.unique(corners.view(f'V{corners.dtype.itemsize}'), return_inverse=True)
    seen, out = set(), np.full((len(pos) // 3, 3, 3), 255, np.uint8)
    for t, (ids, on) in enumerate(zip(vertex.reshape(-1, 3).tolist(), sharp(pos).tolist())):
        best = None
        for order in ORDERS if any(on) else ORDERS[:1]:
            values = [[255, 255, 255] for _ in range(3)]
            for k in range(3):
                if on[k]:
                    values[(k + 1) % 3][order[k]] = values[(k + 2) % 3][order[k]] = 0
            keys = [(ids[c], tuple(values[c])) for c in range(3)]
            new = sum(key not in seen for key in keys)
            if best is None or new < best[0]:
                best = (new, keys, values)
        seen.update(best[1])
        out[t] = best[2]
    return out.reshape(-1, 3)


def charts(pos):
    """The triangles in charts, each unfolded flat: (which triangles, the place of their corners in the plane, whether it was flat all along)."""
    n = len(pos) // 3
    tri = np.asarray(pos, np.float64).reshape(n, 3, 3)
    cross = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); size = np.linalg.norm(cross, axis=1)
    way = cross / np.maximum(size, 1e-12)[:, None]
    _, weld = np.unique(np.round(pos, 3), axis=0, return_inverse=True); weld = weld.reshape(n, 3)
    sides = {}
    for t in range(n):
        for k in range(3): sides.setdefault((min(weld[t][k], weld[t][k - 2]), max(weld[t][k], weld[t][k - 2])), []).append((t, k))
    beside = [[] for _ in range(n)]
    for both in sides.values():
        for t, k in both:
            near = [(way[t] @ way[u], -u, m) for u, m in both if u != t]
            if near:
                bend, u, m = max(near)
                if bend >= FOLD: beside[t].append((bend, -u, k, m)); beside[-u].append((bend, t, m, k))
    at, done, out = np.zeros((n, 3, 2)), np.zeros(n, bool), []
    for first in np.argsort(-np.round(size, 4), kind='stable'):
        if done[first]: continue
        a, b, c = tri[first]; x = (b - a) / max(np.linalg.norm(b - a), 1e-12); y = np.cross(way[first], x)
        at[first] = [[(p - a) @ x, (p - a) @ y] for p in (a, b, c)]
        done[first] = True; mine, line = [first], [first]
        while line:
            t = line.pop(0)
            for bend, u, k, m in sorted(beside[t], key=lambda e: (-round(e[0], 4), e[1])):
                if done[u]: continue
                p, q, r = tri[u][m], tri[u][(m + 1) % 3], tri[u][(m + 2) % 3]                # the shared side p-q, the corner r is new
                P, Q = (at[t][k], at[t][(k + 1) % 3]) if weld[u][m] == weld[t][k] else (at[t][(k + 1) % 3], at[t][k])
                other = at[t][(k + 2) % 3]; long = np.linalg.norm(q - p)
                if long < 1e-9: continue
                e, f = (q - p) / long, (Q - P) / max(np.linalg.norm(Q - P), 1e-12); g = np.array([-f[1], f[0]])
                along = (r - p) @ e; far = np.linalg.norm((r - p) - along * e)
                if (other - P) @ g > 0: g = -g
                at[u][m], at[u][(m + 1) % 3], at[u][(m + 2) % 3] = P, Q, P + f * along + g * far
                done[u] = True; mine.append(u); line.append(u)
        mine = np.array(sorted(mine)); out.append((mine, at[mine], bool((way[mine] @ way[first]).min() > .9998)))
    return out


def lay(pos, picture):
    """The UVs of one material's triangles, corner by corner: the place in the picture, in units. A picture of solar cells has four more numbers: how far the panel's sides are."""
    n = len(pos) // 3
    cells, lines = 'cells' in picture, 'lines' in picture
    uv = np.full((n * 3, 6 if cells else 2), 99 if cells else NONE, np.float64); uv[:, :2] = NONE
    tile = picture['tile']; step = tile / picture['cells'] if cells else tile / picture['lines'] if lines else 0
    tri = np.asarray(pos, np.float64).reshape(n, 3, 3)
    for mine, flat2, flat in charts(pos):
        corners = (mine[:, None] * 3 + np.arange(3)).ravel(); at = flat2.reshape(-1, 2)
        spot = np.round(at, 3); rim = {}
        for t in flat2:
            for k in range(3):
                a, b = np.round(t[k], 2), np.round(t[(k + 1) % 3], 2)
                rim.setdefault(tuple(sorted((tuple(a + 0.0), tuple(b + 0.0)))), []).append(t[(k + 1) % 3] - t[k])
        rim = np.array([v[0] for v in rim.values() if len(v) == 1]).reshape(-1, 2); long = np.linalg.norm(rim, axis=1); rim, long = rim[long > 1e-6], long[long > 1e-6]
        turn = np.arctan2(rim[:, 1], rim[:, 0]); pull = (long * np.exp(4j * turn)).sum() if len(rim) else 0
        if len(rim) and abs(pull) > .2 * long.sum(): turned = np.angle(pull) / 4                                      # the way most of its edges run, or square to them
        else:                                                                                                          # round or many-sided: the way of the model itself
            a, b, c = tri[mine[0]]; x = b - a; x = x / max(np.linalg.norm(x), 1e-12); nose = np.array([0, 0, 1.0]); y = np.cross(np.cross(b - a, c - a), x); y = y / max(np.linalg.norm(y), 1e-12)
            f = flat2[0][1] - flat2[0][0]; f = f / max(np.linalg.norm(f), 1e-12); s = nose @ x * f + nose @ y * np.array([-f[1], f[0]]); turned = math.atan2(s[1], s[0]) if s @ s > .01 else 0.0
        c, s = math.cos(turned), math.sin(turned); at = at @ np.array([[c, -s], [s, c]]); lo, wide = at.min(0), np.ptp(at, axis=0)
        if wide[1] > wide[0] * 1.0001: at = np.stack([at[:, 1], -at[:, 0]], 1); lo, wide = at.min(0), np.ptp(at, axis=0)          # the first number runs along the part
        area = np.abs(np.cross(flat2[:, 1] - flat2[:, 0], flat2[:, 2] - flat2[:, 0])).sum() / 2
        off = np.abs(np.angle(np.exp(4j * (turn - turned)))) / 4 if len(rim) else np.zeros(0)
        square = long[off < SQUARE].sum() / max(long.sum(), 1e-9); box = flat and area > .985 * wide[0] * wide[1] and square > .985
        middle = np.round(tri[mine].reshape(-1, 3).mean(0) * 7.3); pick = [int(abs(middle @ (3, 5, 11)) + k * 2) for k in (0, 1)]
        if cells:
            if not box: raise SystemExit('edges: a solar panel %.1f x %.1f units that is no rectangle at %s' % (*wide, np.round(tri[mine].reshape(-1, 3).mean(0), 1)))
            d = at - lo; uv[corners, 2:6] = np.stack([d[:, 0], wide[0] - d[:, 0], d[:, 1], wide[1] - d[:, 1]], 1)
            frame = picture['frame']; inner = wide - 2 * frame
            if inner.min() < .5 * step: continue                                                                      # its thin sides: all frame
            count = np.maximum(1, np.round(inner / step)); uv[corners, :2] = ((d - frame) / inner * count + np.array(pick) % picture['cells']) * step
        elif lines:
            count = np.maximum(1, np.round(wide / step)); grow = count * step / np.maximum(wide, 1e-9)
            if box and count.prod() >= 4 and .8 <= grow.min() and grow.max() <= 1.25: uv[corners, :2] = (at - lo) * grow + (np.array([pick[0] % 2 * 2, pick[1] % picture['lines']])) * step
            elif flat and square > .75 and area > 5 * step * step and wide.min() > 2 * step: uv[corners, :2] = at - lo
        else: uv[corners, :2] = np.stack([at[:, 1], at[:, 0]], 1) - lo[::-1] + np.array(pick) % 7 * tile / 7                     # strokes run up the picture
    return np.round(uv, 3)


def read(path):
    b = open(path, 'rb').read()
    n = struct.unpack_from('<I', b, 12)[0]
    return json.loads(b[20:20 + n]), b[28 + n:]


def accessor(j, data, i):
    a = j['accessors'][i]
    v = j['bufferViews'][a['bufferView']]
    t, w = np.dtype(TYPES[a['componentType']]), WIDTH[a['type']]
    if v.get('byteStride', t.itemsize * w) != t.itemsize * w:
        raise SystemExit('edges: interleaved vertices are not supported')
    return np.frombuffer(data, t, a['count'] * w, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, w)


def soup(j, data, mesh):
    """A mesh's triangles, corner by corner, one entry per primitive: position, normal, colour."""
    out = []
    for p in mesh['primitives']:
        at = p['attributes']
        if p.get('mode', 4) != 4 or {k for k in at if not k.startswith('TEXCOORD')} != {'POSITION', 'NORMAL', 'COLOR_0'} or 'targets' in p or 'indices' not in p:
            raise SystemExit('edges: a primitive that is not indexed triangles with position, normal and colour: %s' % mesh.get('name'))
        i = accessor(j, data, p['indices'])[:, 0]
        out.append((accessor(j, data, at['POSITION'])[i], accessor(j, data, at['NORMAL'])[i], accessor(j, data, at['COLOR_0'])[i]))
    return out


def mark(path):
    """Writes the marks into the .glb at path."""
    j, data = read(path)
    if not j.get('meshes'):
        return
    if any(k in j for k in ('images', 'animations', 'skins')):
        raise SystemExit('edges: %s holds more than meshes' % path)
    acc, views, blob = [], [], bytearray()

    def put(arr, kind, component, target, **more):
        while len(blob) % 4: blob.append(0)
        raw = arr.tobytes()
        views.append(dict(buffer=0, byteLength=len(raw), byteOffset=len(blob), target=target))
        blob.extend(raw)
        acc.append(dict(bufferView=len(views) - 1, componentType=component, count=len(arr), type=kind, **more))
        return len(acc) - 1

    for mesh in j['meshes']:
        parts = soup(j, data, mesh)
        top = float(np.iinfo(parts[0][2].dtype).max)
        pos, nrm, red = (np.concatenate([p[k] for p in parts]) for k in range(3))
        kind = np.concatenate([np.full(len(p[0]), m, np.int32) for m, p in enumerate(parts)])
        marks = edge_marks(pos, nrm, red[:, 0] / top, kind)
        at = 0
        mapped = any(j['materials'][p['material']]['name'] in PICTURES for p in mesh['primitives'])       # all of a mesh or none: Unity's importer splits a mesh whose parts hold different data (only solar panels hold more)
        for p, (pp, pn, pr) in zip(mesh['primitives'], parts):
            n = len(pp)
            col = np.empty((n, 4), np.uint16)
            col[:] = pr if pr.dtype == np.uint16 else pr.astype(np.uint16) * 257
            if j['materials'][p['material']].get('alphaMode') != 'BLEND': col[:, 1:] = marks[at:at + n].astype(np.uint16) * 257
            at += n
            picture = PICTURES.get(j['materials'][p['material']]['name'])
            uv = lay(pp, picture).astype(np.float32) if picture else np.full((n, 2), NONE, np.float32) if mapped else None
            if uv is not None: uv[:, 1::2] = 1 - uv[:, 1::2]           # glTF counts the second number of a pair from the top: Unity's importer turns it round
            row = np.concatenate([np.ascontiguousarray(x).view(np.uint8).reshape(n, -1) for x in (pp, pn, col, uv) if x is not None], axis=1)
            _, first, back = np.unique(np.ascontiguousarray(row).view(f'V{row.shape[1]}')[:, 0], return_index=True, return_inverse=True)
            order = np.argsort(first)                    # vertices in the order the triangles meet them
            rank = np.empty(len(order), np.int64); rank[order] = np.arange(len(order))
            keep, idx = first[order], rank[back.reshape(-1)]
            wide = len(keep) > 65535
            p['attributes'] = dict(
                POSITION=put(pp[keep], 'VEC3', 5126, 34962, min=pp[keep].min(0).tolist(), max=pp[keep].max(0).tolist()),
                NORMAL=put(pn[keep], 'VEC3', 5126, 34962),
                COLOR_0=put(col[keep], 'VEC4', 5123, 34962, normalized=True))
            if uv is not None: p['attributes'].update(('TEXCOORD_%d' % k, put(uv[keep, 2 * k:2 * k + 2], 'VEC2', 5126, 34962)) for k in range(uv.shape[1] // 2))
            p['indices'] = put(idx.astype(np.uint32 if wide else np.uint16), 'SCALAR', 5125 if wide else 5123, 34963)
    while len(blob) % 4: blob.append(0)
    j.update(accessors=acc, bufferViews=views, buffers=[dict(byteLength=len(blob))])
    text = json.dumps(j, separators=(',', ':'), ensure_ascii=False).encode()
    text += b' ' * (-len(text) % 4)
    with open(path, 'wb') as f:
        f.write(struct.pack('<4sII', b'glTF', 2, 28 + len(text) + len(blob)) + struct.pack('<I4s', len(text), b'JSON') + text
                + struct.pack('<I4s', len(blob), b'BIN\0') + blob)


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    files = [a for a in sys.argv[1:] if not a.startswith('--')]
    before = sum(map(os.path.getsize, files))
    with ProcessPoolExecutor(max(1, (os.cpu_count() or 2) // 2)) as pool:
        list(pool.map(mark, files))
    print('MARKED %d models, %.1f MB, was %.1f MB' % (len(files), sum(map(os.path.getsize, files)) / 1e6, before / 1e6))
