"""Style lab: the G-buffer reader and the drawing tools the looks share (noise, blur, lines, lighting, effects).

Colours are written in sRGB hex, lit in linear light and returned in linear light; finish() encodes them."""
import json
import numpy as np
import OpenEXR

SLOTS = ('none hull hull2 accent dark metal glass glow lamp hazard container ehull eaccent station sdark solar rock ore '
         'planet decal gold window eglow').split()
ID = {n: i for i, n in enumerate(SLOTS)}
F = np.float32


# ---------------------------------------------------------------- colour
def lin(h):
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], F)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4).astype(F)


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055).astype(F)


def lum(c):
    return c[..., 0] * 0.2126 + c[..., 1] * 0.7152 + c[..., 2] * 0.0722


def mix(a, b, t):
    t = np.asarray(t, F)
    if t.ndim == 2:
        t = t[..., None]
    return a + (b - a) * t


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0 + 1e-9), 0, 1)
    return t * t * (3 - 2 * t)


def ramp(x, stops):
    """A gradient: stops are (position, '#hex') in rising order."""
    xs = [p for p, _ in stops]
    cs = np.array([lin(c) for _, c in stops])
    return np.stack([np.interp(x, xs, cs[:, i]) for i in range(3)], -1).astype(F)


def tone(c):
    """Soft shoulder, like the neutral tone mapping in the game."""
    knee = 0.72
    return np.where(c < knee, c, knee + (1 - knee) * (1 - np.exp(-(c - knee) / (1 - knee))))


def sat(c, s):
    g = lum(c)[..., None]
    return np.clip(g + (c - g) * s, 0, None)


# ---------------------------------------------------------------- noise
def _hash(ix, iy, iz, seed):
    n = ix * 374761393 + iy * 668265263 + iz * 1274126177 + seed * 982451653
    n = (n ^ (n >> 13)) * 1274126177
    return ((n ^ (n >> 16)) & 0xFFFF).astype(F) / 65535.0


def noise3(x, y, z, seed=0):
    ix, iy, iz = np.floor(x).astype(np.int64), np.floor(y).astype(np.int64), np.floor(z).astype(np.int64)
    fx, fy, fz = (x - ix).astype(F), (y - iy).astype(F), (z - iz).astype(F)
    fx, fy, fz = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy), fz * fz * (3 - 2 * fz)

    def h(dx, dy, dz):
        return _hash(ix + dx, iy + dy, iz + dz, seed)
    a = h(0, 0, 0) + (h(1, 0, 0) - h(0, 0, 0)) * fx
    b = h(0, 1, 0) + (h(1, 1, 0) - h(0, 1, 0)) * fx
    c = h(0, 0, 1) + (h(1, 0, 1) - h(0, 0, 1)) * fx
    d = h(0, 1, 1) + (h(1, 1, 1) - h(0, 1, 1)) * fx
    e = a + (b - a) * fy
    g = c + (d - c) * fy
    return e + (g - e) * fz


def fbm(x, y, z=None, octaves=4, seed=0, gain=0.5):
    z = np.zeros_like(x) if z is None else z
    total, amp, norm = 0, 1.0, 0
    for o in range(octaves):
        k = 2.0 ** o
        total = total + amp * noise3(x * k, y * k, z * k, seed + o * 17)
        norm += amp
        amp *= gain
    return (total / norm).astype(F)


def grid(h, w):
    y, x = np.mgrid[0:h, 0:w]
    return x.astype(F), y.astype(F)


# ---------------------------------------------------------------- blur, edges
def _box(a, r, axis):
    if r < 1:
        return a
    pad = [(0, 0)] * a.ndim
    pad[axis] = (r + 1, r)
    c = np.cumsum(np.pad(a, pad, mode='edge').astype(np.float64), axis=axis)
    n = 2 * r + 1
    hi = [slice(None)] * a.ndim
    lo = [slice(None)] * a.ndim
    hi[axis] = slice(n, None)
    lo[axis] = slice(None, -n)
    return ((c[tuple(hi)] - c[tuple(lo)]) / n).astype(F)


def blur(a, sigma):
    r = max(0, int(round(sigma)))
    if r == 0:
        return a
    for _ in range(3):
        a = _box(_box(a, r, 0), r, 1)
    return a


def shift(a, dx, dy):
    """The picture moved right by dx and down by dy, edges repeated."""
    h, w = a.shape[:2]
    ys = np.clip(np.arange(h) - int(round(dy)), 0, h - 1)
    xs = np.clip(np.arange(w) - int(round(dx)), 0, w - 1)
    return a[ys][:, xs]


def dilate(m, r):
    out = m.copy()
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dx * dx + dy * dy <= r * r + 0.5 and (dx or dy):
                out = np.maximum(out, shift(m, dx, dy))
    return out


def bloom(glow, strength=1.0, sizes=(5, 16, 44), weights=(0.55, 0.3, 0.22)):
    small = glow[::2, ::2]
    total = sum(blur(small, s / 2) * w for s, w in zip(sizes, weights))
    total = np.repeat(np.repeat(total, 2, 0), 2, 1)[:glow.shape[0], :glow.shape[1]]
    return total * strength


def vignette(c, amount=0.35):
    h, w = c.shape[:2]
    x, y = grid(h, w)
    d = ((x / w - 0.5) ** 2 + (y / h - 0.5) ** 2) * 2
    return c * (1 - amount * smooth(0.12, 0.9, d))[..., None]


# ---------------------------------------------------------------- G-buffer
class G:
    def __init__(self, folder, name):
        with OpenEXR.File(f'{folder}/{name}.exr') as f:
            ch = {k.split('.', 1)[1]: np.array(c.pixels) for p in f.parts for k, c in p.channels.items()}
        with OpenEXR.File(f'{folder}/{name}_sun.exr') as f:
            sun = {k.split('.', 1)[1]: np.array(c.pixels) for p in f.parts for k, c in p.channels.items()}
        self.a = json.load(open(f'{folder}/{name}.json'))
        one = ch['one.X']
        self.alpha = np.clip(ch['Combined'][..., 3], 0, 1).astype(F)
        solid = one > 0
        n = np.maximum(one, 1)
        self.mat = np.where(solid, np.rint(ch['Material Index.X']), 0).astype(np.int16)
        self.obj = np.where(solid, np.rint(ch['Object Index.X']), 0).astype(np.int16)
        self.solid = solid & (self.mat > 0)
        self.ao = np.clip(ch['ao.X'] / n, 0, 1).astype(F)
        self.cav = np.clip(ch['cav.X'] / n, 0, 1).astype(F)
        self.edge = np.clip(ch['edge.X'] / n, 0, 1).astype(F)
        nrm = ch['nrm'][..., :3] / n[..., None]
        self.n = (nrm / np.maximum(np.linalg.norm(nrm, axis=-1, keepdims=True), 1e-6)).astype(F)
        self.opos = (ch['opos'][..., :3] / n[..., None]).astype(F)
        self.pos = np.stack([ch['Position.X'], ch['Position.Y'], ch['Position.Z']], -1).astype(F)
        self.depth = np.where(solid, ch['Depth.Z'], 1000.0).astype(F)
        self.h, self.w = self.mat.shape
        self.L = np.array(self.a['key'], F)
        v = np.array(self.a['campos'], F) - self.pos
        self.v = (v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-6)).astype(F)
        self.ndl = np.einsum('ijk,k->ij', self.n, self.L).astype(F)
        sl = lum(np.array(sun['Combined'][..., :3])) / np.maximum(self.alpha, 1e-3)
        vis = np.where(self.ndl > 0.12, np.clip(sl / np.maximum(self.ndl, 0.12) * 1.08, 0, 1), 1.0)
        self.shadow = np.where(solid, vis, 1.0).astype(F)
        self.px = self.w / (2400 if name.endswith('wide') else 1800)
        self.view = name.split('_')[1]
        # pixels per world unit at the plane of play
        self.unit = (self.w * 55 / 36) / (52.0 if self.view == 'wide' else 23.0)

    def m(self, *names):
        out = np.zeros(self.mat.shape, bool)
        for n in names:
            out |= self.mat == ID[n]
        return out

    def table(self, values, default):
        """One value per pixel from a {slot name: value} table."""
        first = np.array(lin(default) if isinstance(default, str) else default, F)
        t = np.zeros((len(SLOTS),) + first.shape, F)
        t[:] = first
        for k, v in values.items():
            t[ID[k]] = lin(v) if isinstance(v, str) else v
        return t[self.mat]

    def screen(self, p):
        return np.array([p[0] * self.w, p[1] * self.h], F)

    def pts(self, name):
        return [self.screen(p) for p in self.a.get(name, [])]

    def outline(self, depth=0.55, normal=0.55, ids=True, width=1):
        """1 where two things meet: silhouettes, creases, changes of material."""
        out = np.zeros((self.h, self.w), bool)
        for dx, dy in ((1, 0), (0, 1), (1, 1), (-1, 1)):
            if depth:
                d2 = shift(self.depth, dx, dy)
                d0 = shift(self.depth, -dx, -dy)
                out |= (np.abs(d2 + d0 - 2 * self.depth) > depth) & (self.depth <= np.minimum(d2, d0) + 0.02)
                out |= (np.maximum(np.abs(d2 - self.depth), np.abs(d0 - self.depth)) > depth * 2.6) & (self.depth < np.maximum(d2, d0))
            if normal:
                n2 = shift(self.n, dx, dy)
                out |= (((self.n * n2).sum(-1) < 1 - normal) & self.solid & shift(self.solid, dx, dy))
            if ids:
                m2 = shift(self.mat, dx, dy)
                out |= (m2 != self.mat) & self.solid & (m2 > 0) & (self.mat != ID['decal'])
        o = out.astype(F)
        return dilate(o, width - 1) if width > 1 else o

    def panels(self, size=0.72, width=0.022, seed=3):
        """Plate seams painted in ship space: (line mask, one random value per plate)."""
        x, y = self.opos[..., 0] / size, self.opos[..., 1] / (size * 0.7)
        row = np.floor(y)
        off = _hash(row.astype(np.int64), row.astype(np.int64) * 7, row.astype(np.int64) * 0 + 5, seed)
        xs = x * 0.62 + off * 5
        cell = np.floor(xs)
        w = width / size
        # not every seam is cut: plates of one, two or three cells, so it never reads as brickwork
        bx, by = np.round(xs).astype(np.int64), np.round(y).astype(np.int64)
        keep_v = _hash(bx, row.astype(np.int64), bx * 0 + 2, seed + 1) > 0.38
        keep_h = _hash(np.floor(xs * 0.5).astype(np.int64), by, by * 0 + 3, seed + 2) > 0.34
        line = ((np.abs(xs - np.round(xs)) < w * 0.62) & keep_v) | ((np.abs(y - np.round(y)) < w / 0.7) & keep_h)
        rnd = _hash(cell.astype(np.int64), row.astype(np.int64), cell.astype(np.int64) * 0 + 1, seed + 9)
        top = (self.n[..., 2] > 0.75) & self.m('hull', 'hull2', 'accent', 'ehull', 'eaccent', 'station', 'sdark')
        return (line & top).astype(F), np.where(top, rnd, 0.5).astype(F)

    def noise(self, scale, octaves=4, seed=0):
        """Noise stuck to the surfaces (ship space), so it turns with the ship."""
        p = self.opos * scale
        return fbm(p[..., 0], p[..., 1], p[..., 2], octaves, seed)

    def stripes(self, period=0.32):
        return (np.mod((self.opos[..., 0] + self.opos[..., 1]) / period, 1.0) > 0.5)


# ---------------------------------------------------------------- lighting (what the Unity shader would do)
def ggx(n, v, l, rough, f0):
    h = l + v
    h = h / np.maximum(np.linalg.norm(h, axis=-1, keepdims=True), 1e-6)
    nh = np.clip((n * h).sum(-1), 0, 1)
    nv = np.clip((n * v).sum(-1), 0.05, 1)
    nl = np.clip((n * l).sum(-1), 0, 1)
    a2 = np.maximum(rough * rough, 0.002) ** 2
    d = a2 / (np.pi * (nh * nh * (a2 - 1) + 1) ** 2)
    k = (rough + 1) ** 2 / 8
    vis = 1 / (4 * (nv * (1 - k) + k) * (nl * (1 - k) + k))
    fr = f0 + (1 - f0) * ((1 - np.clip((v * h).sum(-1), 0, 1)) ** 5)[..., None]
    return fr * (d * vis * nl * np.pi)[..., None]


def refl(g):
    nv = (g.n * g.v).sum(-1, keepdims=True)
    r = 2 * nv * g.n - g.v
    return r.astype(F)


def lobes(r, rough, boxes, sky, side, ground):
    """A studio the metal mirrors: sky gradient plus soft lamps, blurred by roughness. In the game: a small cube map."""
    z = r[..., 2]
    base = mix(mix(lin(ground), lin(side), smooth(-0.6, 0.15, z)), lin(sky), smooth(0.15, 0.95, z))
    for d, col, size, power in boxes:
        d = np.array(d, F)
        d /= np.linalg.norm(d)
        s = size + rough * 0.45
        k = np.exp(((r * d).sum(-1) - 1) / (s * s))
        base = base + lin(col) * (k * power * (size / s))[..., None]
    return base.astype(F)


def pbr(g, albedo, metal, rough, sun=('#fff2e0', 2.6), sky=('#8fa8c8', '#2a2430', 0.75), env=None, rim=None,
        ao_power=1.0):
    n, v = g.n, g.v
    L = np.broadcast_to(g.L, n.shape)
    ndl = np.clip(g.ndl, 0, 1) * g.shadow
    ao = np.power(g.ao, ao_power) * (0.55 + 0.45 * g.cav)
    suncol = lin(sun[0]) * sun[1]
    amb = mix(lin(sky[1]), lin(sky[0]), n[..., 2] * 0.5 + 0.5) * sky[2]
    f0 = mix(np.full(albedo.shape, 0.04, F), albedo, metal)
    diff = albedo * (1 - metal)[..., None]
    out = diff * (suncol * ndl[..., None] + amb * ao[..., None])
    out += ggx(n, v, L, rough, f0) * suncol * g.shadow[..., None] * 0.6
    if env:
        nv = np.clip((n * v).sum(-1), 0, 1)
        fr = f0 + (np.maximum(1 - rough, 0)[..., None] - f0).clip(0) * ((1 - nv) ** 5)[..., None]
        out += lobes(refl(g), rough, **env) * fr * (ao * (0.4 + 0.6 * (1 - rough * 0.6)))[..., None]
    if rim:
        for d, col, power, k in rim:
            d = np.array(d, F)
            d /= np.linalg.norm(d)
            fr = (1 - np.clip((n * v).sum(-1), 0, 1) * 0.92) ** power
            w = np.clip((n * d).sum(-1), 0, 1)
            out += lin(col) * (w * (0.025 + fr * 1.5) * k * g.ao)[..., None]
    return out.astype(F)


# ---------------------------------------------------------------- effects drawn on top (additive sprites in the game)
def segdist(x, y, a, b):
    ab = b - a
    l2 = max(float(ab @ ab), 1e-6)
    t = np.clip(((x - a[0]) * ab[0] + (y - a[1]) * ab[1]) / l2, 0, 1)
    return np.hypot(x - a[0] - ab[0] * t, y - a[1] - ab[1] * t).astype(F), t.astype(F)


def stamp(layer, x0, y0, x1, y1, pad, fn):
    """Run fn(x, y) only on the box round a shape and add the result to the layer."""
    h, w = layer.shape[:2]
    xa, xb = int(max(0, min(x0, x1) - pad)), int(min(w, max(x0, x1) + pad))
    ya, yb = int(max(0, min(y0, y1) - pad)), int(min(h, max(y0, y1) + pad))
    if xb <= xa or yb <= ya:
        return
    y, x = np.mgrid[ya:yb, xa:xb].astype(F)
    layer[ya:yb, xa:xb] += fn(x, y)


def beam(layer, a, b, width, color, core='#ffffff', power=1.0):
    def fn(x, y):
        d, t = segdist(x, y, a, b)
        wob = 1 + 0.25 * np.sin(t * 60)
        glow = np.exp(-(d / (width * 3.2 * wob)) ** 2) * 0.35 + np.exp(-(d / width) ** 2) * 0.9
        c = np.exp(-(d / (width * 0.42)) ** 2)
        return (lin(color) * glow[..., None] + lin(core) * c[..., None]) * power
    stamp(layer, a[0], a[1], b[0], b[1], width * 12, fn)


def flame(layer, a, b, width, outer, inner, length=1.0, power=1.0, hard=False, seed=1):
    """An engine plume from nozzle a toward b."""
    d = (b - a) * length
    e = a + d
    ln = max(float(np.hypot(*d)), 1.0)
    u = d / ln
    nrm = np.array([-u[1], u[0]], F)

    def fn(x, y):
        t = ((x - a[0]) * u[0] + (y - a[1]) * u[1]) / ln
        s = (x - a[0]) * nrm[0] + (y - a[1]) * nrm[1]
        tc = np.clip(t, 0, 1)
        wob = fbm(x / width * 0.55, y / width * 0.55, octaves=3, seed=seed)
        half = width * (0.55 + 0.6 * np.sin(np.clip(t * 1.9 + 0.35, 0, np.pi / 2 * 1.6))) * (1 - tc) ** 0.55
        half = half * (0.8 + 0.45 * wob) + 0.5
        k = np.abs(s) / half
        body = (t > -0.04) & (t < 1.0)
        if hard:
            a1 = smooth(1.0, 0.86, k) * body
            a2 = smooth(0.55, 0.42, k) * body * (t < 0.62)
            return lin(outer) * (a1 * (1 - a2))[..., None] * power + lin(inner) * a2[..., None] * power
        glow = np.exp(-k ** 2 * 1.6) * body * (1 - tc) ** 0.8
        core = np.exp(-(k / 0.42) ** 2) * body * (1 - tc) ** 1.7
        diamonds = 1 + 0.55 * np.maximum(0, np.sin(t * 21)) ** 6 * (1 - tc)
        return (lin(outer) * (glow * diamonds)[..., None] + lin(inner) * (core * 1.5)[..., None]) * power
    stamp(layer, a[0], a[1], e[0], e[1], width * 3, fn)


def halo(layer, p, r, color, power=1.0):
    def fn(x, y):
        d = np.hypot(x - p[0], y - p[1])
        return lin(color) * (np.exp(-(d / r) ** 2) * power)[..., None]
    stamp(layer, p[0], p[1], p[0], p[1], r * 3, fn)


def diamond(layer, p, r, color, power=1.0, hard=True):
    def fn(x, y):
        d = np.abs(x - p[0]) * 1.3 + np.abs(y - p[1])
        a = smooth(r, r - 1.6, d) if hard else np.exp(-(d / r) ** 2)
        return lin(color) * (a * power)[..., None]
    stamp(layer, p[0], p[1], p[0], p[1], r * 2, fn)


def sparks(layer, p, n, spread, color, width, seed=4, power=1.0):
    rnd = np.random.default_rng(seed)
    for _ in range(n):
        a = rnd.uniform(0, 2 * np.pi)
        d = np.array([np.cos(a), np.sin(a)], F)
        r0, r1 = rnd.uniform(0.15, 0.5) * spread, rnd.uniform(0.55, 1.15) * spread
        beam(layer, p + d * r0, p + d * r1, width * rnd.uniform(0.5, 1.0), color, color, power * rnd.uniform(0.5, 1))


def effects(g, fx=None):
    """All the moving light of the scene, drawn once; each look picks colours and how hard the shapes are."""
    fx = dict(dict(engine=('#2f8dff', '#d8f6ff'), enemy=('#ff5a2a', '#ffe2b0'), beam='#39ffc0', bolt='#ff3d4f',
                   lamp='#ff5040', ore='#ffb637', power=1.0, hard=False, length=1.0, sparks='#ffd27a',
                   pickups=True), **(fx or {}))
    u = g.unit
    lay = np.zeros((g.h, g.w, 3), F)
    hide = (g.obj == 1) | (g.obj == 2)
    fire = np.zeros_like(lay)
    for i, (a, b) in enumerate(zip(g.pts('engine'), g.pts('engine_dir'))):
        flame(fire, a, b, u * 0.55, *fx['engine'], length=3.6 * fx['length'], power=fx['power'], hard=fx['hard'], seed=i)
    for i, (a, b) in enumerate(zip(g.pts('eengine'), g.pts('eengine_dir'))):
        flame(fire, a, b, u * 0.32, *fx['enemy'], length=2.6 * fx['length'], power=fx['power'], hard=fx['hard'], seed=9 + i)
    lay += fire * np.where(hide, 0.12, 1.0)[..., None]
    muzzle, hit = g.pts('muzzle')[0], g.pts('hit')[0]
    beam(lay, muzzle, hit, u * 0.09, fx['beam'], power=fx['power'])
    halo(lay, muzzle, u * 0.3, fx['beam'], 0.8 * fx['power'])
    halo(lay, hit, u * 0.62, fx['beam'], 0.9 * fx['power'])
    halo(lay, hit, u * 0.2, '#ffffff', 1.0)
    sparks(lay, hit, 16, u * 1.7, fx['sparks'], u * 0.035, power=fx['power'])
    target = g.pts('collector')[0]
    me = (g.pts('engine')[0] + g.pts('engine')[1] + target) / 3
    for i, p in enumerate(g.pts('egun')):
        d = me - p
        for k, (s, e) in enumerate(((0.06 + i * 0.07, 0.14 + i * 0.07), (0.30 + i * 0.1, 0.37 + i * 0.1))):
            beam(lay, p + d * s, p + d * e, u * 0.075, fx['bolt'], power=fx['power'])
    if fx['pickups']:
        rnd = np.random.default_rng(8)
        start = g.pts('ore')[1]
        nose = target
        for i in range(11):
            t = (i + 0.5) / 11
            bend = np.array([(nose - start)[1], -(nose - start)[0]], F) * -0.16
            p = start + (nose - start) * t + bend * np.sin(np.pi * t) + rnd.normal(0, u * 0.16, 2).astype(F)
            r = u * rnd.uniform(0.09, 0.19)
            diamond(lay, p, r, fx['ore'], 1.0)
            halo(lay, p, r * 1.6, fx['ore'], 0.25)
    for p in g.pts('lamp'):
        halo(lay, p, u * 0.16, fx['lamp'], 0.9)
        halo(lay, p, u * 0.05, '#ffffff', 0.8)
    return lay


# ---------------------------------------------------------------- backgrounds (a baked sky texture in the game)
def stars(h, w, density=0.0011, seed=2, tint=('#9fc4ff', '#ffe3bd'), glints=10, size=1.0):
    rnd = np.random.default_rng(seed)
    out = np.zeros((h, w, 3), F)
    n = int(h * w * density)
    xs, ys = rnd.integers(0, w - 1, n), rnd.integers(0, h - 1, n)
    b = rnd.random(n) ** 5 * 0.9 + 0.02
    warm = rnd.random(n)[:, None]
    cols = lin(tint[0]) * (1 - warm) + lin(tint[1]) * warm
    out[ys, xs] = cols * b[:, None]
    big = b > 0.35
    for dx, dy in ((1, 0), (0, 1), (1, 1)):
        out[ys[big] + dy, xs[big] + dx] = cols[big] * b[big][:, None] * 0.6
    for _ in range(glints):
        p = np.array([rnd.uniform(0, w), rnd.uniform(0, h)], F)
        ln = rnd.uniform(5, 13) * size
        for d in (np.array([ln, 0], F), np.array([0, ln], F)):
            beam(out, p - d, p + d, 0.9 * size, tint[0], '#ffffff', 0.35)
        halo(out, p, 5 * size, tint[0], 0.35)
    return out


def nebula(h, w, base, clouds, seed=5, scale=1.0, dust=0.75):
    """Domain-warped noise painted into colour clouds; clouds = [(colour, x, y, radius, strength)] in screen fractions."""
    sh, sw = h // 2, w // 2
    x, y = grid(sh, sw)
    u, v = x / sh * 3.0 / scale, y / sh * 3.0 / scale
    wx = fbm(u + 3.1, v + 1.7, octaves=5, seed=seed) - 0.5
    wy = fbm(u + 8.3, v + 2.8, octaves=5, seed=seed + 1) - 0.5
    f = fbm(u + wx * 2.6, v + wy * 2.6, octaves=6, seed=seed + 2, gain=0.56)
    ridge = 1 - np.abs(fbm(u * 1.7 + wy * 3, v * 1.7 + wx * 3, octaves=5, seed=seed + 3) * 2 - 1)
    out = np.zeros((sh, sw, 3), F) + lin(base)
    for i, (col, cx, cy, r, k) in enumerate(clouds):
        d = np.hypot((x / sw - cx) * sw / sh, y / sh - cy)
        mask = np.exp(-(d / r) ** 2)
        g2 = fbm(u * 1.3 + i * 5 + wx, v * 1.3 - i * 3 + wy, octaves=5, seed=seed + 10 + i)
        shape = smooth(0.34, 0.82, f * 0.6 + g2 * 0.5) * mask
        fil = np.power(ridge, 6) * mask * smooth(0.35, 0.7, g2)
        out += lin(col) * (shape * k + fil * k * 0.45)[..., None]
    lanes = smooth(0.5, 0.74, fbm(u * 2.1 + wx * 2, v * 2.1 + wy * 2, octaves=5, seed=seed + 20))
    out = out * (1 - lanes * dust)[..., None] + lin(base) * (lanes * dust)[..., None]
    return np.repeat(np.repeat(out, 2, 0), 2, 1).astype(F)


def gradient(h, w, top, bottom, mid=None):
    x, y = grid(h, w)
    t = y / h
    stops = [(0, top), (0.5, mid), (1, bottom)] if mid else [(0, top), (1, bottom)]
    return ramp(t, stops)


def paper(h, w, seed=3, strength=1.0):
    x, y = grid(h, w)
    n = fbm(x / 2.2, y / 2.2, octaves=3, seed=seed) - 0.5
    m = fbm(x / 70, y / 70, octaves=4, seed=seed + 1) - 0.5
    fib = fbm(x / 14, y / 1.6, octaves=2, seed=seed + 2) - 0.5
    return 1 + (n * 0.16 + m * 0.14 + fib * 0.05) * strength


def grain(c, amount, seed=11):
    rnd = np.random.default_rng(seed)
    return np.clip(c + rnd.normal(0, amount, c.shape[:2]).astype(F)[..., None], 0, 1)


def over(g, fg, bg):
    """The solid things laid over the sky (fg, bg linear)."""
    a = np.where(g.solid, g.alpha, 0.0)[..., None]
    return fg * a + bg * (1 - a)
