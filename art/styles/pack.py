"""Style study: the game's own models, packed into scenes for the WebGL viewer (design/two-looks.html).

python3 art/styles/pack.py <out_dir>      writes scene_<name>.js (one per scene) and stars.js: what the page needs beside it
python3 art/styles/pack.py --sizes        prints what the extra line data would cost over every model (JSON)

A model is read straight from its .glb, its "part:" nodes filled from the part libraries as the game does, and every
triangle corner gets a mark for each sharp edge of its triangle, in the colour channels the baked AO leaves free: what
the painted look needs for its edge highlights and paint chips. needs numpy."""
import base64, gzip, json, math, struct, sys, glob, os
import numpy as np

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
MODELS = os.path.join(ROOT, 'game/Assets/_Game/Art/Models')
CREASE = math.cos(math.radians(30))


def data(name):
    return json.load(open(os.path.join(ROOT, 'data', name)))


def hexlin(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]


# ---------------------------------------------------------------- glTF
TYPES = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDTH = dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4, MAT4=16)


class Glb:
    cache = {}

    def __init__(self, path):
        b = open(path, 'rb').read()
        n = struct.unpack_from('<I', b, 12)[0]
        self.j = json.loads(b[20:20 + n])
        self.bin = b[28 + n:]
        self.nodes = self.j.get('nodes', [])
        self.byname = {x.get('name'): i for i, x in enumerate(self.nodes)}
        kids = {c for x in self.nodes for c in x.get('children', [])}
        self.roots = [i for i in range(len(self.nodes)) if i not in kids]

    @classmethod
    def load(cls, rel):
        if rel not in cls.cache:
            cls.cache[rel] = cls(os.path.join(MODELS, rel + '.glb'))
        return cls.cache[rel]

    def accessor(self, i):
        a = self.j['accessors'][i]
        v = self.j['bufferViews'][a['bufferView']]
        t, w = TYPES[a['componentType']], WIDTH[a['type']]
        off = v.get('byteOffset', 0) + a.get('byteOffset', 0)
        stride = v.get('byteStride', 0) or w * t().itemsize
        raw = np.frombuffer(self.bin, np.uint8, count=stride * (a['count'] - 1) + w * t().itemsize, offset=off)
        idx = (np.arange(a['count'])[:, None] * stride + np.arange(w * t().itemsize)[None, :])
        out = raw[idx].tobytes()
        arr = np.frombuffer(out, t).reshape(a['count'], w)
        if a.get('normalized'):
            arr = arr.astype(np.float32) / np.iinfo(t).max
        return arr


def matrix(node):
    if 'matrix' in node:
        return np.array(node['matrix'], float).reshape(4, 4).T
    x, y, z, w = node.get('rotation', (0, 0, 0, 1))
    r = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                  [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                  [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    m = np.eye(4)
    m[:3, :3] = r * np.array(node.get('scale', (1, 1, 1)))
    m[:3, 3] = node.get('translation', (0, 0, 0))
    return m


def T(x=0, y=0, z=0, yaw=0.0, s=1.0, pitch=0.0):
    c, n = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    m = np.array([[c, 0, n, 0], [0, 1, 0, 0], [-n, 0, c, 0], [0, 0, 0, 1]], float)
    cp, sp = math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
    m = m @ np.array([[1, 0, 0, 0], [0, cp, -sp, 0], [0, sp, cp, 0], [0, 0, 0, 1]], float)
    m[:3, :3] *= s
    m[:3, 3] = (x, y, z)
    return m


# ---------------------------------------------------------------- materials
class Materials:
    """One table for all scenes: base, metal, glow, roughness by the game's finishes (data/light.json)."""
    SLOT = dict(paint_1=1, paint_1_dark=2, paint_2=3, paint_2_dark=4, vein=5, vein_hot=6, vein_dark=7)

    def __init__(self):
        self.light = data('light.json')[0]
        self.rows, self.names, self.index = [], [], {}

    def of(self, m):
        name = m['name']
        if name in self.index:
            return self.index[name]
        f = next((f for f in self.light['finishes'] if name in f['materials']), {})
        pbr = m.get('pbrMetallicRoughness', {})
        base = pbr.get('baseColorFactor', [1, 1, 1, 1])
        shade = f.get('shade', 1.0)
        e = m.get('emissiveFactor', [0, 0, 0])
        k = m.get('extensions', {}).get('KHR_materials_emissive_strength', {}).get('emissiveStrength', 1.0) * f.get('glow', 1.0)
        self.index[name] = len(self.rows)
        self.names.append(name)
        self.rows.append(dict(name=name, base=[base[0] * shade, base[1] * shade, base[2] * shade], alpha=base[3],
                              metal=f.get('metal', self.light['metal']), rough=1 - f.get('smooth', self.light['smooth']),
                              emit=[e[0] * k, e[1] * k, e[2] * k],
                              slot=5 if name in ('ore_ice', 'ore_comb', 'ore_void', 'ore_core', 'ore_glass') else self.SLOT.get(name, 0)))
        return self.index[name]


MATS = Materials()


# ---------------------------------------------------------------- one mesh
def mesh_arrays(glb, mesh_index):
    """All primitives of a mesh as loose triangles: position, normal, baked shade, material."""
    pos, nrm, ao, mat = [], [], [], []
    for pr in glb.j['meshes'][mesh_index]['primitives']:
        a = pr['attributes']
        idx = glb.accessor(pr['indices'])[:, 0].astype(np.int64) if 'indices' in pr else np.arange(len(glb.accessor(a['POSITION'])))
        m = glb.j['materials'][pr['material']] if 'material' in pr else dict(name='metal')
        if m['name'] == 'cloud':
            continue
        p = glb.accessor(a['POSITION'])[idx].astype(np.float32)
        pos.append(p)
        nrm.append(glb.accessor(a['NORMAL'])[idx].astype(np.float32))
        c = glb.accessor(a['COLOR_0'])[idx][:, 0].astype(np.float32) if 'COLOR_0' in a else np.ones(len(idx), np.float32)
        ao.append(c)
        mat.append(np.full(len(idx), MATS.of(m), np.int32))
    if not pos:
        return None
    return [np.concatenate(x) for x in (pos, nrm, ao, mat)]


def sharp(pos):
    """For every triangle: whether the edge opposite each of its corners is a sharp one that sticks out (folds inward are
    left out: the baked AO already darkens them)."""
    n = len(pos) // 3
    tri = pos.reshape(n, 3, 3).astype(np.float64)
    _, weld = np.unique(np.round(pos, 3), axis=0, return_inverse=True)
    weld = weld.reshape(n, 3)
    fn = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
    fn /= np.maximum(np.linalg.norm(fn, axis=1), 1e-12)[:, None]
    book = {}
    for t in range(n):
        for k in range(3):
            a, b = weld[t, (k + 1) % 3], weld[t, (k + 2) % 3]
            book.setdefault((min(a, b), max(a, b)), []).append((t, k))
    out = np.zeros((n, 3), bool)
    for t in range(n):
        for k in range(3):
            i = (k + 1) % 3
            a, b = weld[t, i], weld[t, (k + 2) % 3]
            others = [o for o in book[(min(a, b), max(a, b))] if o[0] != t]
            if others:
                u = max(others, key=lambda o: -float(fn[t] @ fn[o[0]]))
                out[t, k] = float(fn[t] @ fn[u[0]]) < CREASE and float(fn[t] @ (tri[u[0], u[1]] - tri[t, i])) < 0
    return out


def edge_marks(pos, nrm, ao, mat):
    """The three spare colour channels of every corner: a sharp edge takes one channel of its triangle, 0 along the edge
    and 255 at the corner opposite; the shader turns that into a distance in pixels. Which channel an edge takes is chosen
    so that as few vertices as possible have to be doubled."""
    corners = np.zeros(len(pos), np.dtype([('p', '<f4', 3), ('n', '<f4', 3), ('a', '<f4'), ('m', '<i4')]))
    corners['p'], corners['n'], corners['a'], corners['m'] = pos, nrm, ao, mat
    _, vertex = np.unique(corners.view(f'V{corners.dtype.itemsize}'), return_inverse=True)
    vertex = vertex.reshape(-1, 3).tolist()
    edge = sharp(pos).tolist()
    seen, out = set(), np.full((len(vertex), 3, 3), 255, np.uint8)
    orders = [(0, 1, 2), (0, 2, 1), (1, 0, 2), (1, 2, 0), (2, 0, 1), (2, 1, 0)]
    for t, (ids, on) in enumerate(zip(vertex, edge)):
        best = None
        for order in orders if any(on) else orders[:1]:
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


# ---------------------------------------------------------------- a scene
class Scene:
    def __init__(self):
        self.meshes, self.index, self.draws, self.anchors, self.lamps = [], {}, [], [], []

    def mesh(self, glb, mi):
        key = (id(glb), mi)
        if key not in self.index:
            arr = mesh_arrays(glb, mi)
            if arr is None:
                self.index[key] = None
            else:
                pos, nrm, ao, mat = arr
                self.index[key] = len(self.meshes)
                self.meshes.append(dict(pos=pos, nrm=nrm, ao=ao, mat=mat, marks=edge_marks(pos, nrm, ao, mat)))
        return self.index[key]

    def walk(self, glb, i, m, libs, opt, depth=0):
        """A node and everything under it, parts filled in from the libraries."""
        node = glb.nodes[i]
        name = node.get('name', '')
        if opt.get('skip') and opt['skip'](name):
            return
        if name.startswith(('engine_', 'laser_', 'ore', 'pickup_')) and name.split('_')[1:2] and name.split('_')[1].isdigit():
            self.anchors.append(dict(kind=name.split('_')[0], pos=(m[:3, 3]).tolist(), m=m.tolist(), tag=opt.get('tag', '')))
        if name.startswith('light_'):
            self.lamps.append(dict(kind=name.split('_')[1], pos=m[:3, 3].tolist()))
        if name.startswith('part:') and '#' in name:
            base = name[:name.index('#')]
            lib = next((lib for lib in libs if base in lib.byname), None)
            if lib is not None:
                part = lib.nodes[lib.byname[base]]
                if 'mesh' in part:
                    self.add(lib, part['mesh'], m, opt)
                for c in part.get('children', []):
                    self.walk(lib, c, m @ matrix(lib.nodes[c]), libs, opt, depth + 1)
        if 'mesh' in node:
            self.add(glb, node['mesh'], m, opt)
        for c in node.get('children', []):
            self.walk(glb, c, m @ matrix(glb.nodes[c]), libs, opt, depth + 1)

    def add(self, glb, mi, m, opt):
        k = self.mesh(glb, mi)
        if k is not None:
            self.draws.append(dict(mesh=k, m=m, p1=opt.get('p1'), p2=opt.get('p2'), vein=opt.get('vein'),
                                   group=opt.get('group', 1), tag=opt.get('tag', '')))

    def model(self, rel, m, **opt):
        glb = Glb.load(rel)
        libs = [Glb.load('parts')]
        if rel.startswith('Lab') or os.path.exists(os.path.join(MODELS, 'Lab/lab_parts.glb')):
            libs.append(Glb.load('Lab/lab_parts'))
        libs.append(glb)
        for r in glb.roots:
            self.walk(glb, r, m @ matrix(glb.nodes[r]), libs, opt)

    def mount(self, part, anchors, **opt):
        """A gun or thruster on anchors found so far."""
        for a in anchors:
            m = np.array(a['m'])
            m2 = np.eye(4)
            m2[:3, 3] = m[:3, 3]
            scale = np.linalg.norm(m[:3, 0])
            yaw = opt.get('yaw', math.degrees(math.atan2(m[0, 2], m[2, 2])))
            glb = Glb.load(part)
            libs = [Glb.load('parts'), glb]
            at = T(*m2[:3, 3], yaw=yaw, s=scale)
            for r in glb.roots:
                self.walk(glb, r, at @ matrix(glb.nodes[r]), libs, {k: v for k, v in opt.items() if k != 'yaw'})

    def find(self, kind, tag):
        return [a for a in self.anchors if a['kind'] == kind and a['tag'] == tag]


def ship(scene, rel, at, paint, tag, detail=False, guns=True, group=1):
    skip = lambda n: '_floor_' in n or (n.endswith('_detail') and not detail)
    scene.model(rel, at, p1=paint[0], p2=paint[1], tag=tag, skip=skip, group=group)
    scene.mount('Gear/thruster', scene.find('engine', tag), tag=tag + '-gear', group=group, p1=paint[0], p2=paint[1])


def guns(scene, tag, target, gun='Gear/gun_laser', group=1):
    for a in scene.find('laser', tag):
        d = np.array(target) - np.array(a['pos'])
        yaw = math.degrees(math.atan2(-d[0], -d[2]))
        scene.mount(gun, [a], tag=tag + '-gun', yaw=yaw, group=group)


def paint(pid):
    p = next(p for p in data('paints.json') if p['id'] == pid)
    return hexlin(p['color']), hexlin(p['accent'])


def vein(rid):
    r = next(r for r in data('resources.json') if r['id'] == rid)
    return hexlin(r['color']), r['look']


def rock_model(look, size):
    folder = 'Rocks' if look in ('cubic', 'nodes') else 'Ores'
    return f'{folder}/ore_{look}_{size}'


# ---------------------------------------------------------------- the three scenes
def battle():
    s = Scene()
    steel, red = paint('steel'), paint('red')
    ship(s, 'Ships/mids', T(-5.5, 0, 2.5, yaw=-62), steel, 'me', detail=True)
    ship(s, 'Ships/mili', T(12.5, 0, -6.5, yaw=122), red, 'foe', group=2)
    ship(s, 'Crew/crew_hauler', T(-4.0, 0, -12.5, yaw=-88), steel, 'crew', group=2)
    ship(s, 'Ships/nano', T(19.5, 0, 7.5, yaw=28), paint('blue'), 'ally', group=2)
    iron, look = vein('iron')
    s.model(rock_model(look, 4), T(9.0, 0, 5.0, yaw=25, s=1.7), vein=iron, group=3, tag='rock')
    for rid, size, x, z, yaw, k in (('titanium', 3, 18.5, -0.5, 80, 1.3), ('copper', 3, 2.0, 11.0, 10, 1.1),
                                    ('quartz', 2, -13.0, 10.5, 40, 1.2)):
        col, look = vein(rid)
        s.model(rock_model(look, size), T(x, 0, z, yaw=yaw, s=k), vein=col, group=3, tag='rock2')
    for i, (x, z, k) in enumerate(((3.5, -9.0, 1.6), (15.0, 10.5, 1.2), (-17.0, -4.0, 2.2), (6.5, -1.5, 0.7),
                                   (22.0, -10.0, 1.8), (-9.0, -7.0, 0.8), (1.0, 7.5, 0.55), (13.0, 1.0, 0.45))):
        s.model(f'Rocks/stone_{"abc"[i % 3]}', T(x, -0.4 * (i % 3), z, yaw=i * 67, s=k * (1.0, 0.55, 0.32)[i % 3]), group=3, tag='stone')
    for i in range(7):
        t = (i + 1) / 8
        p = np.array([7.6, 0.6, 4.6]) * (1 - t) + np.array([-1.5, 0.6, 0.4]) * t
        s.model('Rocks/piece_ore', T(p[0], p[1] + math.sin(t * 3.1) * 0.6, p[2] - math.sin(t * 3.1) * 1.6, yaw=i * 50, s=1.5),
                vein=iron, group=3, tag='piece')
    s.model('Stations/station_disc', T(-47.0, -1.0, -34.0, yaw=18), group=4, tag='station')
    s.model('Space/planet_terran', T(-52.0, -70.0, 6.0, s=7.0), group=5, tag='planet')
    hit = [7.7, 1.2, 4.3]
    guns(s, 'me', hit)
    guns(s, 'foe', [-5.5, 0.5, 2.5], group=2)
    fx = dict(flames=[], beams=[], hit=hit)
    for tag, col, ln in (('me', 'engine', 2.6), ('foe', 'enemy', 2.0), ('crew', 'engine', 2.2), ('ally', 'engine', 1.6)):
        for a in s.find('engine', tag):
            m = np.array(a['m'])
            back = m[:3, 2] / np.linalg.norm(m[:3, 2])
            p = m[:3, 3] + back * 0.55
            fx['flames'].append(dict(a=p.tolist(), b=(p + back * ln).tolist(), w=0.34, c=col))
    for a in s.find('laser', 'me')[1:2]:
        d = np.array(hit) - a['pos']
        fx['beams'].append(dict(a=(np.array(a['pos']) + d / np.linalg.norm(d) * 1.4).tolist(), b=hit, c='mine', w=0.14))
    me = np.array([-5.5, 0.9, 2.5])
    for i, a in enumerate(s.find('laser', 'foe')):
        d = me - np.array(a['pos'])
        for f0 in (0.16 + i * 0.09, 0.46 + i * 0.09):
            fx['beams'].append(dict(a=(a['pos'] + d * f0).tolist(), b=(a['pos'] + d * (f0 + 0.07)).tolist(), c='bolt', w=0.11))
    cam = dict(target=[1.0, 0, 0.3], dist=43.0, tilt=23.8, fov=40)
    return s, cam, fx


def inside():
    s = Scene()
    steel = paint('steel')
    skip = lambda n: not (n == 'maxf' or '_floor_0' in n or n.startswith(('part:', 'engine_', 'laser_', 'light_', 'lab_')))
    glb = Glb.load('Ships/maxf')
    libs = [Glb.load('parts'), Glb.load('Lab/lab_parts'), glb]
    for r in glb.roots:
        name = glb.nodes[r].get('name', '')
        if name.endswith('_floor_0') or name.startswith('lab_'):
            s.walk(glb, r, matrix(glb.nodes[r]), libs, dict(p1=steel[0], p2=steel[1], tag='deck'))
    w, h = 4, 7
    for mod, x, y, mw, mh in (('module_shield_2x2', 0, 4, 2, 2), ('module_generator_1x2', 2, 1, 1, 2),
                              ('module_cargo_2x2', 2, 4, 2, 2), ('module_repair_1x1', 0, 1, 1, 1),
                              ('module_cargo_1x1', 3, 1, 1, 1), ('module_pickup_1x1', 0, 2, 1, 1),
                              ('module_generator_1x1', 1, 3, 1, 1)):
        s.model('Gear/' + mod, T(x + mw / 2 - w / 2, 0.06, y + mh / 2 - h / 2), tag='module', group=2)
    # nose to the left, as the Fit screen shows it
    turn = T(yaw=90)
    for d in s.draws:
        d['m'] = turn @ d['m']
    for lamp in s.lamps:
        lamp['pos'] = (turn @ np.array(lamp['pos'] + [1]))[:3].tolist()
    cam = dict(target=[-0.2, 0, 0], dist=24.0, tilt=12.0, fov=40)
    return s, cam, dict(flames=[], beams=[])


def yard():
    s = Scene()
    steel = paint('steel')
    x = -26.6
    for name, w in (('nano', 4.0), ('micro', 5.0), ('mili', 7.8), ('mids', 8.3), ('midt', 9.5), ('maxf', 13.8)):
        x += w / 2
        ship(s, f'Ships/{name}', T(x, 0, -9.0), steel, name, detail=True)
        guns(s, name, [x, 1, -60])
        x += w / 2 + 0.9
    x = -23.0
    for name in ('wenna_warship', 'oolm_warship', 'krett_warship', 'tesk_warship', 'umbra_warship'):
        glb = Glb.load('Aliens/' + name)
        lo, hi = np.full(3, 1e9), np.full(3, -1e9)
        for m in glb.j['meshes']:
            for pr in m['primitives']:
                a = glb.j['accessors'][pr['attributes']['POSITION']]
                lo, hi = np.minimum(lo, a['min']), np.maximum(hi, a['max'])
        k = min(1.0, 8.6 / max(hi[0] - lo[0], hi[2] - lo[2]))
        s.model('Aliens/' + name, T(x + 4.3, 0, 2.2, s=k), tag=name, group=2)
        x += 9.6
    for i, rid in enumerate(('iron', 'cobalt', 'copper', 'quartz', 'titanium', 'aurelite', 'cryonite', 'pyrax', 'voidglass',
                             'nexium')):
        col, look = vein(rid)
        s.model(rock_model(look, 3), T(-21.6 + i * 4.8, 0, 11.3, yaw=i * 31, s=1.25), vein=col, group=3, tag='ore')
    fx = dict(flames=[], beams=[])
    for a in [a for a in s.anchors if a['kind'] == 'engine']:
        m = np.array(a['m'])
        back = m[:3, 2] / np.linalg.norm(m[:3, 2])
        p = m[:3, 3] + back * 0.55
        fx['flames'].append(dict(a=p.tolist(), b=(p + back * 1.6).tolist(), w=0.3, c='engine'))
    cam = dict(target=[0.0, 0, 1.0], dist=46.0, tilt=16.0, fov=40)
    return s, cam, fx


# ---------------------------------------------------------------- out
VERTEX = np.dtype([('pos', '<f4', 3), ('nrm', 'i1', 4), ('mat', 'u1', 4), ('colour', 'u1', 4)])   # 24 bytes; colour: AO, three edge marks


def pack(scene, cam, fx, name, out):
    blob, meshes, offset = [], [], 0
    for m in scene.meshes:
        v = np.zeros(len(m['pos']), VERTEX)
        v['pos'] = m['pos']
        v['nrm'][:, :3] = np.clip(np.rint(m['nrm'] * 127), -127, 127)
        v['mat'][:, 0] = m['mat']
        v['colour'][:, 0] = np.clip(np.rint(m['ao'] * 255), 0, 255)
        v['colour'][:, 1:] = m['marks']
        blob.append(v.tobytes())
        meshes.append([offset, len(v)])
        offset += len(v)
    draws = [dict(mesh=d['mesh'], m=np.round(d['m'].T.flatten(), 5).tolist(), p1=d['p1'], p2=d['p2'], vein=d['vein'],
                  group=d['group']) for d in scene.draws]
    tris = sum(meshes[d['mesh']][1] // 3 for d in draws)
    head = dict(meshes=meshes, draws=draws, mats=MATS.rows, cam=cam, fx=fx, lamps=scene.lamps[:64], tris=tris)
    z = gzip.compress(b''.join(blob), 9, mtime=0)
    os.makedirs(out, exist_ok=True)
    with open(f'{out}/scene_{name}.js', 'w') as f:
        f.write(f'(window.SCENES=window.SCENES||{{}})["{name}"]={{head:{json.dumps(head, separators=(",", ":"))},'
                f'data:"{base64.b64encode(z).decode()}"}};\n')
    print(name, 'meshes', len(meshes), 'draws', len(draws), 'triangles', tris, 'vertices stored', offset,
          'gzip kB', len(z) // 1024, 'lamps', len(scene.lamps))


def stars(out):
    """Every star system and the one colour its light can take: the glow round its (first) star, data/sun.json; a system
    round a black hole takes the colour of the hole's inner disc, read from its model."""
    suns = {x['id']: x for x in data('sun.json')}
    g = Glb(f'{MODELS}/Space/hole_black.glb')
    disc = next(m for m in g.j['materials'] if m['name'] == 'hole_disc_1')['emissiveFactor']
    hole = '#' + ''.join(f'{round(255 * (12.92 * c if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055)):02x}' for c in disc)
    rows = []
    for system in data('systems.json'):
        sun = next((suns[b['sun']] for b in system['backdrop'] if 'sun' in b), None)
        rows.append([system['id'], system['name'], system['star'], sun['corona'] if sun else hole])
    os.makedirs(out, exist_ok=True)
    with open(f'{out}/stars.js', 'w') as f:
        f.write(f'window.STARS={json.dumps(rows, separators=(",", ":"))};\n')
    print('stars', len(rows), 'colours', len({r[3] for r in rows}))


def sizes():
    """What the painted look costs over every model of the game, measured on the real vertex data: the vertices today
    (position, normal, baked AO in a colour) and painted (the same layout, the edge marks in the colour's spare channels,
    some vertices doubled). Sizes are vertex and index buffers, raw (memory) and gzip (about what a build downloads)."""
    fields = [('p', '<f4', 3), ('n', '<f4', 3), ('c', 'u1', 4)]
    total = dict(files=0, tris=0)
    raw = dict(now=b'', painted=b'')
    verts = dict(now=0, painted=0)
    for path in sorted(glob.glob(MODELS + '/**/*.glb', recursive=True)):
        g = Glb(path)
        total['files'] += 1
        for mi in range(len(g.j.get('meshes', []))):
            arr = mesh_arrays(g, mi)
            if arr is None:
                continue
            pos, nrm, ao, mat = arr
            total['tris'] += len(pos) // 3
            marks = edge_marks(pos, nrm, ao, mat)
            for key in raw:
                v = np.zeros(len(pos), np.dtype(fields + [('m', '<i4')]))
                v['p'], v['n'], v['c'][:, 0], v['m'] = pos, nrm, np.rint(ao * 255), mat
                if key == 'painted':
                    v['c'][:, 1:] = marks
                u, inv = np.unique(v.view(f'V{v.dtype.itemsize}'), return_inverse=True)
                index = inv.astype('<u2' if len(u) < 65536 else '<u4')
                # the material is a submesh in Unity, not a value on the vertex: it is not stored with each one
                full = u.view(v.dtype)
                body = np.zeros(len(u), np.dtype(fields))
                for name in body.dtype.names:
                    body[name] = full[name]
                verts[key] += len(u)
                raw[key] += body.tobytes() + index.tobytes()
    for key in raw:
        total[key] = dict(vertices=verts[key], raw=len(raw[key]), gzip=len(gzip.compress(raw[key], 9, mtime=0)))
    print(json.dumps(total))


if __name__ == '__main__':
    if sys.argv[1] == '--sizes':
        sizes()
    else:
        stars(sys.argv[1])
        for name, fn in (('battle', battle), ('inside', inside), ('yard', yard)):
            pack(*fn(), name, sys.argv[1])
