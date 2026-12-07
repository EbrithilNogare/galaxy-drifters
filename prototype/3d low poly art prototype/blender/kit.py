# Modelling kit: materials and a small mesh builder for flat-coloured low poly parts.
# Axes: +Y = nose, +Z = up, 1 unit = 1 grid cell.
import bpy, bmesh, math, random
from contextlib import contextmanager
from mathutils import Vector, Matrix

MATS = {}

def lin(c):
    c = c.lstrip('#')
    rgb = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in rgb]

def mat(name, color, emit=0.0, metal=0.0, rough=0.7):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    try:
        m.use_nodes = True
    except Exception:
        pass
    nt = m.node_tree
    b = nt.nodes.get('Principled BSDF')
    if b is None:
        b = nt.nodes.new('ShaderNodeBsdfPrincipled')
        out = nt.nodes.get('Material Output') or nt.nodes.new('ShaderNodeOutputMaterial')
        nt.links.new(b.outputs[0], out.inputs[0])
    col = lin(color)
    b.inputs['Base Color'].default_value = (*col, 1)
    b.inputs['Metallic'].default_value = metal
    b.inputs['Roughness'].default_value = rough
    if emit:
        b.inputs['Emission Color'].default_value = (*col, 1)
        b.inputs['Emission Strength'].default_value = emit
    m.diffuse_color = (*col, 1)
    MATS[name] = m

def materials():
    # paint: swapped per look / faction in the game (derived shades are computed there too)
    mat('paint_main', '#8b94a0'); mat('paint_main_dark', '#5f6873')
    mat('paint_accent', '#b9c0c9'); mat('paint_accent_light', '#dde1e6'); mat('paint_accent_dark', '#7d858f')
    # metal
    mat('metal', '#a3abb8'); mat('metal_light', '#cfd5de'); mat('metal_mid', '#6f7784')
    mat('metal_dark', '#3a404c'); mat('metal_black', '#1a1d24')
    mat('hazard', '#f2c230')
    mat('glass', '#4fc3f0', emit=0.5, rough=0.15); mat('glass_dark', '#1f5f8f', emit=0.2, rough=0.15)
    mat('engine_glow', '#61dcff', emit=3.0)
    mat('lamp_y', '#ffd24a', emit=2.5); mat('lamp_r', '#ff4a3d', emit=2.5); mat('lamp_g', '#59f07a', emit=2.5); mat('lamp_b', '#7fe3ff', emit=2.5)
    mat('core_glow', '#61dcff', emit=2.0)
    mat('screen', '#3fd6e8', emit=1.6)
    # modules (category colours from gdd-data.js -> categories); lamp and laser_glow are recoloured in the game
    mat('mod_defense', '#5fb8ff'); mat('mod_power', '#ffd24a'); mat('mod_power_glow', '#ffd24a', emit=2.5)
    mat('mod_cargo', '#8fcf6a'); mat('mod_boost', '#c78bff'); mat('mod_boost_glow', '#c78bff', emit=2.2)
    mat('mod_laser', '#ff6a5f'); mat('mod_engine', '#4fd1c5'); mat('shield_glow', '#8fd6ff', emit=1.6, rough=.2)
    mat('lamp', '#59f07a', emit=2.0); mat('laser_glow', '#ff6a5f', emit=4.0)
    # the Hush, wrecks, rocks, planets
    mat('hush_body', '#4a3560'); mat('hush_dark', '#2b1f38'); mat('hush_light', '#6c4f8a'); mat('hush_glow', '#ff4fd8', emit=3.0)
    mat('wreck', '#3a3530'); mat('wreck_burn', '#ff7a2a', emit=2.2); mat('salvage_glow', '#ffd36b', emit=2.5)
    mat('rock', '#5d5763'); mat('rock_dark', '#3f3a45'); mat('rock_light', '#77717e'); mat('vein', '#ffffff', emit=2.5)
    mat('rock_plain', '#77737b'); mat('rock_plain_dark', '#58545d')
    mat('station_white', '#e9ecf0'); mat('station_grey', '#a8afb9'); mat('station_dark', '#565d6b'); mat('solar', '#2f4f93', metal=.4, rough=.35)
    mat('trim_orange', '#e39a3c'); mat('runway', '#2c313c')
    for n, c in [('sand_1', '#d9b07a'), ('sand_2', '#c4935e'), ('sand_3', '#a8774a'), ('sand_4', '#e8c896'), ('ring_1', '#c9a676'), ('ring_2', '#8f7254'), ('ring_3', '#e0c79e'),
                 ('ocean', '#2c6fc4'), ('ocean_deep', '#1f529a'), ('ocean_shallow', '#3f8fd6'), ('land', '#4f9e55'), ('land_dark', '#3c7f45'), ('land_dry', '#a99a5c'), ('ice', '#eef3f7'), ('cloud', '#f4f7fa'),
                 ('moon_1', '#8a8a92'), ('moon_2', '#6c6c75'), ('moon_3', '#a3a3ab'), ('mars_1', '#c2552f'), ('mars_2', '#9b3f22'), ('mars_3', '#d98a5a')]:
        mat(n, c)
    mat('sun', '#ffd27a', emit=4.0); mat('sun_hot', '#fff1c0', emit=5.0); mat('sun_dark', '#ffab4a', emit=3.5)
    # inside the ship
    mat('deck', '#232833'); mat('tile', '#55637a'); mat('tile_edge', '#7c8aa3'); mat('tile_engine', '#24485a')
    # old names still used by props
    mat('hull_light', '#d4d8de'); mat('hull_mid', '#7d8590'); mat('hull_dark', '#454b57')
    mat('light_orange', '#ffad3b', emit=2.5); mat('light_blue', '#7fe3ff', emit=2.5); mat('light_red', '#ff4a3d', emit=2.5)

# ---------------------------------------------------------------- geometry helpers
def poly_area(pts):
    return sum(pts[i][0] * pts[(i + 1) % len(pts)][1] - pts[(i + 1) % len(pts)][0] * pts[i][1] for i in range(len(pts))) / 2

def offset_poly(pts, d):
    """Move every edge of a polygon inward by d (negative = outward)."""
    n = len(pts)
    ccw = poly_area(pts) > 0
    out = []
    for i in range(n):
        p0, p1, p2 = Vector(pts[i - 1]), Vector(pts[i]), Vector(pts[(i + 1) % n])
        e1 = (p1 - p0).normalized(); e2 = (p2 - p1).normalized()
        n1 = Vector((-e1.y, e1.x)) if ccw else Vector((e1.y, -e1.x))
        n2 = Vector((-e2.y, e2.x)) if ccw else Vector((e2.y, -e2.x))
        bis = (n1 + n2)
        if bis.length < 1e-6: bis = n1
        bis.normalize()
        k = max(0.35, bis.dot(n1))
        q = p1 + bis * (d / k)
        out.append((q.x, q.y))
    return out

def mirror_x(right):
    """Right half outline from the nose (x>=0, going clockwise) -> closed outline."""
    left = [(-x, y) for x, y in right[::-1] if abs(x) > 1e-6]
    return right + left

def chamfer_rect(cx, cy, sx, sy, c):
    x, y = sx / 2, sy / 2
    if c <= 0:
        return [(cx - x, cy - y), (cx + x, cy - y), (cx + x, cy + y), (cx - x, cy + y)]
    return [(cx - x + c, cy - y), (cx + x - c, cy - y), (cx + x, cy - y + c), (cx + x, cy + y - c),
            (cx + x - c, cy + y), (cx - x + c, cy + y), (cx - x, cy + y - c), (cx - x, cy - y + c)]

def inside(poly, x, y):
    c = False
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]; x2, y2 = poly[(i + 1) % n]
        if (y1 > y) != (y2 > y) and x < x1 + (y - y1) * (x2 - x1) / (y2 - y1):
            c = not c
    return c

def half_width(poly, y):
    xs = []
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]; x2, y2 = poly[(i + 1) % n]
        if (y1 > y) != (y2 > y):
            xs.append(x1 + (y - y1) * (x2 - x1) / (y2 - y1))
    return max(xs) if xs else 0

def part(fn):
    """Primitive wrapper: with a mask set, a whole part is dropped when its centre lies inside the mask polygon above zmin."""
    def wrap(s, *a, **k):
        if s.mask is None or s.depth:
            s.depth += 1
            try: return fn(s, *a, **k)
            finally: s.depth -= 1
        nv, nf, na = len(s.v), len(s.f), len(s.anchors)
        s.depth += 1
        try: fn(s, *a, **k)
        finally: s.depth -= 1
        vs = s.v[nv:]
        if not vs: return
        cx = sum(v[0] for v in vs) / len(vs); cy = sum(v[1] for v in vs) / len(vs)
        if min(v[2] for v in vs) >= s.mask[1] and inside(s.mask[0], cx, cy):
            del s.v[nv:]; del s.f[nf:]; del s.m[nf:]; del s.anchors[na:]
    return wrap

class B:
    def __init__(s):
        s.v, s.f, s.m = [], [], []
        s.T = Matrix.Identity(4)
        s.anchors = []   # (kind, Vector)
        s.mask = None    # (polygon, zmin): see part()
        s.depth = 0
        s.interior = False

    def vert(s, p):
        s.v.append(tuple(s.T @ Vector(p)))
        return len(s.v) - 1

    def face(s, idx, m):
        s.f.append(tuple(idx)); s.m.append(m)

    def anchor(s, kind, p):
        s.anchors.append((kind, s.T @ Vector(p)))

    @contextmanager
    def at(s, loc=(0, 0, 0), rz=0.0, rx=0.0, ry=0.0, scale=1.0):
        old = s.T
        sc = Matrix.Diagonal((*scale, 1)) if isinstance(scale, tuple) else Matrix.Scale(scale, 4)
        s.T = old @ Matrix.Translation(loc) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Rotation(ry, 4, 'Y') @ Matrix.Rotation(rx, 4, 'X') @ sc
        try:
            yield
        finally:
            s.T = old

    def sym(s, fn):
        """Draw fn() as written and mirrored in X (draw the right half, x > 0)."""
        fn()
        old = s.T
        s.T = old @ Matrix.Diagonal((-1, 1, 1, 1))
        fn()
        s.T = old

    # ---- solids
    @part
    def prism(s, pts, z0, z1, m, top=None, bottom=None, bevel=0.0, bev=None, inset=0.0):
        """Extruded polygon. bevel: chamfer on the top edge. inset: top smaller than bottom (sloped walls)."""
        top = top or m
        rings = [[(x, y, z0) for x, y in pts]]
        if bevel > 0 and bevel < (z1 - z0):
            mid = offset_poly(pts, inset) if inset else pts
            rings.append([(x, y, z1 - bevel) for x, y in mid])
            rings.append([(x, y, z1) for x, y in offset_poly(pts, inset + bevel)])
            mats = [m, bev or top]
        else:
            rings.append([(x, y, z1) for x, y in (offset_poly(pts, inset) if inset else pts)])
            mats = [m]
        idx = [[s.vert(p) for p in r] for r in rings]
        n = len(pts)
        s.face(idx[0][::-1], bottom or m)
        s.face(idx[-1], top)
        for k in range(len(idx) - 1):
            a, b2 = idx[k], idx[k + 1]
            for i in range(n):
                j = (i + 1) % n
                s.face((a[i], a[j], b2[j], b2[i]), mats[k])

    @part
    def stack(s, pts, layers):
        """Rounded hull from stacked layers: [(z0, z1, inset_bottom, inset_top, mat)], one closed solid each."""
        for z0, z1, i0, i1, m in layers:
            b0 = offset_poly(pts, i0) if i0 else pts
            b1 = offset_poly(pts, i1) if i1 else pts
            r0 = [s.vert((x, y, z0)) for x, y in b0]
            r1 = [s.vert((x, y, z1)) for x, y in b1]
            s.face(r0[::-1], m); s.face(r1, m)
            n = len(pts)
            for i in range(n):
                j = (i + 1) % n
                s.face((r0[i], r0[j], r1[j], r1[i]), m)

    @part
    def ring(s, outer, inner, z0, z1, m, top=None):
        """Wall between two outlines with the same number of points."""
        n = len(outer)
        ob = [s.vert((x, y, z0)) for x, y in outer]; ot = [s.vert((x, y, z1)) for x, y in outer]
        ib = [s.vert((x, y, z0)) for x, y in inner]; it = [s.vert((x, y, z1)) for x, y in inner]
        for i in range(n):
            j = (i + 1) % n
            s.face((ob[i], ob[j], ot[j], ot[i]), m)
            s.face((ib[j], ib[i], it[i], it[j]), m)
            s.face((ot[i], ot[j], it[j], it[i]), top or m)
            s.face((ib[i], ib[j], ob[j], ob[i]), m)

    @part
    def box(s, cx, cy, z0, sx, sy, sz, m, top=None, bevel=0.0, chamfer=0.0, bev=None, inset=0.0):
        s.prism(chamfer_rect(cx, cy, sx, sy, chamfer), z0, z0 + sz, m, top=top, bevel=bevel, bev=bev, inset=inset)

    @part
    def lathe(s, p0, p1, prof, segs, mats, phase=0.0, cap0=None, cap1=None):
        """Solid of revolution along p0->p1. prof: [(t, r)], t in 0..1. mats: one per band (or a single name)."""
        p0, p1 = Vector(p0), Vector(p1)
        ax = (p1 - p0)
        L = ax.length; ax.normalize()
        u = ax.orthogonal().normalized(); w = ax.cross(u)
        if isinstance(mats, str): mats = [mats] * (len(prof) - 1)
        rings = []
        for t, r in prof:
            c = p0 + ax * (t * L)
            if r <= 1e-5:
                rings.append([s.vert(c)])
            else:
                rings.append([s.vert(c + (u * math.cos(phase + 2 * math.pi * i / segs) + w * math.sin(phase + 2 * math.pi * i / segs)) * r) for i in range(segs)])
        for k in range(len(rings) - 1):
            a, b2 = rings[k], rings[k + 1]
            mk = mats[min(k, len(mats) - 1)]
            if len(a) == 1 and len(b2) == 1: continue
            if len(a) == 1:
                for i in range(segs): s.face((a[0], b2[(i + 1) % segs], b2[i]), mk)
            elif len(b2) == 1:
                for i in range(segs): s.face((a[i], a[(i + 1) % segs], b2[0]), mk)
            else:
                for i in range(segs):
                    j = (i + 1) % segs
                    s.face((a[i], a[j], b2[j], b2[i]), mk)
        if len(rings[0]) > 1: s.face(rings[0][::-1], cap0 or mats[0])
        if len(rings[-1]) > 1: s.face(rings[-1], cap1 or mats[-1])

    @part
    def cyl(s, p0, p1, r0, r1, segs, m, cap0=None, cap1=None, phase=0.0):
        s.lathe(p0, p1, [(0, r0), (1, r1)], segs, m, phase=phase, cap0=cap0, cap1=cap1)

    @part
    def ico(s, sub, r, matf, jitter=0.0, scale=(1, 1, 1), seed=1, center=(0, 0, 0)):
        rnd = random.Random(seed)
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=r)
        for v in bm.verts:
            k = 1 + rnd.uniform(-jitter, jitter)
            v.co = Vector((v.co.x * k * scale[0], v.co.y * k * scale[1], v.co.z * k * scale[2]))
        base = len(s.v)
        for v in bm.verts:
            s.vert(Vector(center) + v.co)
        bm.verts.index_update()
        for i, f in enumerate(bm.faces):
            m = matf(f.calc_center_median(), f.normal, i)
            if m: s.face([base + v.index for v in f.verts], m)
        bm.free()

    # ---- details
    @part
    def tank(s, x, y0, y1, z, r, m, band='metal_dark', segs=12, bands=(0.18, 0.82), ends=None):
        """Capsule tank along Y with dark bands; ends: material of the rounded caps."""
        e = ends or m
        prof = [(0, r * .3), (.03, r * .72), (.08, r * .95), (.1, r)]
        mats = [e, e, e]
        for bt in bands:
            prof += [(bt - .03, r), (bt - .03, r * 1.07), (bt + .03, r * 1.07), (bt + .03, r)]
            mats += [m, band, band, band]
        prof += [(.9, r), (.92, r * .95), (.97, r * .72), (1, r * .3)]
        mats += [m, e, e, e]
        s.lathe((x, y0, z), (x, y1, z), prof, segs, mats, cap0=e, cap1=e)

    @part
    def engine(s, x, y, z, r, length=0.6, housing='metal_dark', bell='metal', segs=10):
        """Nozzle opening backwards (-Y) from y. Anchor at the exit."""
        y1 = y - length
        s.lathe((x, y, z), (x, y1, z),
                [(0, r * 1.05), (.35, r * 1.05), (.4, r * .9), (.55, r * .85), (1, r * 1.12)],
                segs, [housing, housing, bell, bell], cap1='engine_glow')
        s.lathe((x, y1 + .02, z), (x, y1 - .02, z), [(0, r * 1.18), (1, r * 1.18)], segs, 'metal_light')
        s.anchor('engine', (x, y1 - .03, z))

    @part
    def socket(s, x, y, z, r=0.26):
        """Empty laser slot (the turret sits on it in the game)."""
        s.lathe((x, y, z - .02), (x, y, z + .06), [(0, r * 1.15), (.6, r * 1.15), (1, r)], 8, 'metal_dark', cap1='metal_black', phase=math.pi / 8)
        s.lathe((x, y, z + .06), (x, y, z + .1), [(0, r * .4), (1, r * .3)], 8, 'metal')
        s.anchor('socket', (x, y, z + .06))

    @part
    def vents(s, cx, cy, z, sx, sy, n, frame='metal_dark', slat='metal', axis='x'):
        s.box(cx, cy, z, sx, sy, .04, frame)
        for i in range(n):
            if axis == 'x':
                yy = cy - sy / 2 + sy * (i + .5) / n
                s.box(cx, yy, z + .04, sx * .86, sy / n * .45, .035, slat)
            else:
                xx = cx - sx / 2 + sx * (i + .5) / n
                s.box(xx, cy, z + .04, sx / n * .45, sy * .86, .035, slat)

    @part
    def plates(s, x0, y0, x1, y1, z, cols, rows, m, gap=.05, h=.04, skip=(), base='paint_main_dark'):
        w = (x1 - x0) / cols; hh = (y1 - y0) / rows
        if base: s.box((x0 + x1) / 2, (y0 + y1) / 2, z - .01, x1 - x0, y1 - y0, .02, base)
        for c in range(cols):
            for r in range(rows):
                if (c, r) in skip: continue
                s.box(x0 + w * (c + .5), y0 + hh * (r + .5), z, w - gap, hh - gap, h, m, bevel=min(.02, h * .5))

    @part
    def hazard(s, cx, cy, z, sx, sy, n=4):
        s.box(cx, cy, z, sx, sy, .03, 'metal_black')
        w = sx / n
        for i in range(n):
            x = cx - sx / 2 + w * (i + .25)
            k = sy * .45
            s.prism([(x - k * .5, cy - sy * .42), (x + w * .5 - k * .5, cy - sy * .42), (x + w * .5 + k * .5, cy + sy * .42), (x + k * .5, cy + sy * .42)], z + .03, z + .05, 'hazard')

    @part
    def pipe(s, pts, r, m='metal', segs=6, joint='metal_dark'):
        for i in range(1, len(pts)):
            s.cyl(pts[i - 1], pts[i], r, r, segs, m)
        for p in pts[1:-1]:
            s.lathe((p[0], p[1], p[2] - r * 1.4), (p[0], p[1], p[2] + r * 1.4), [(0, r * 1.4), (1, r * 1.4)], segs, joint)

    @part
    def lamp(s, x, y, z, m='lamp_y', size=.08):
        s.box(x, y, z, size * 1.6, size * 1.6, .03, 'metal_dark')
        s.box(x, y, z + .03, size, size, size * .6, m)

    @part
    def rivets(s, pts, z, m='metal_light', size=.05):
        for x, y in pts:
            s.box(x, y, z, size, size, .025, m)

    def build(s, name):
        me = bpy.data.meshes.new(name)
        me.from_pydata(s.v, [], s.f)
        names = list(dict.fromkeys(s.m))
        for n in names:
            me.materials.append(MATS[n])
        idx = {n: i for i, n in enumerate(names)}
        me.polygons.foreach_set('material_index', [idx[n] for n in s.m])
        me.update()
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)   # flat shading in the game: welding is free
        bm.to_mesh(me); bm.free()
        for p in me.polygons:
            p.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        # anchors -> empties named <kind>_<i>_<object>, numbered by kind in order, sorted front to back, left to right
        kinds = {}
        for kind, p in s.anchors:
            kinds.setdefault(kind, []).append(p)
        for kind, ps in kinds.items():
            ps.sort(key=lambda p: (-round(p.y, 2), round(p.x, 2), -p.z))
            for i, p in enumerate(ps):
                e = bpy.data.objects.new('%s_%d_%s' % (kind, i, name), None)
                e.empty_display_size = .15
                bpy.context.scene.collection.objects.link(e)
                e.parent = ob
                e.location = p
        return ob
