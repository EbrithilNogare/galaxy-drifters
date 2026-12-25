# Edge marks: where a model's sharp edges are, written into the three vertex colour channels the baked AO leaves free
# (docs/design/06-art-style.md). kit.export runs it on every .glb it writes; by hand, on files already exported:
# python3 art/edges.py [--sizes] <file.glb ...>     needs numpy (Blender has it)
# A sharp edge that sticks out takes one channel (green, blue or alpha) of its triangle: 0 along the edge, 1 at the corner
# opposite. The shader divides the channel by its screen derivative and has the distance to the edge in pixels.
# Red (the AO), positions, normals, materials and the order of the triangles stay exactly as they are; corners whose marks
# differ get their own vertex. See-through materials keep their colours: glTFast's own shader draws them and tints by all four
# channels. Running it twice gives the same file.
import json, math, os, struct, sys
import numpy as np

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
        if p.get('mode', 4) != 4 or set(at) != {'POSITION', 'NORMAL', 'COLOR_0'} or 'targets' in p or 'indices' not in p:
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
        for p, (pp, pn, pr) in zip(mesh['primitives'], parts):
            n = len(pp)
            col = np.empty((n, 4), np.uint16)
            col[:] = pr if pr.dtype == np.uint16 else pr.astype(np.uint16) * 257
            if j['materials'][p['material']].get('alphaMode') != 'BLEND': col[:, 1:] = marks[at:at + n].astype(np.uint16) * 257
            at += n
            row = np.concatenate([np.ascontiguousarray(x).view(np.uint8).reshape(n, -1) for x in (pp, pn, col)], axis=1)
            _, first, back = np.unique(np.ascontiguousarray(row).view(f'V{row.shape[1]}')[:, 0], return_index=True, return_inverse=True)
            order = np.argsort(first)                    # vertices in the order the triangles meet them
            rank = np.empty(len(order), np.int64); rank[order] = np.arange(len(order))
            keep, idx = first[order], rank[back.reshape(-1)]
            wide = len(keep) > 65535
            p['attributes'] = dict(
                POSITION=put(pp[keep], 'VEC3', 5126, 34962, min=pp[keep].min(0).tolist(), max=pp[keep].max(0).tolist()),
                NORMAL=put(pn[keep], 'VEC3', 5126, 34962),
                COLOR_0=put(col[keep], 'VEC4', 5123, 34962, normalized=True))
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
