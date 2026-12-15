# Modelling kit: materials and a small mesh builder for flat-coloured low poly parts.
# Axes: +Y = nose, +Z = up, 1 unit = 1 grid cell.
import bpy, bmesh, math, random, os, json, subprocess
from contextlib import contextmanager
from mathutils import Vector, Matrix

MATS = {}

# Smooth by angle (docs/design/06-art-style.md -> Rules): an edge whose faces meet at more than SMOOTH degrees stays a hard edge, flatter
# edges are shaded smooth, so boxes, hexagons, chamfers and plates stay faceted while tanks, domes, curved hulls and planets lose their facets.
# The one default for every model; a model sets b.smooth (0 = flat) only where it must differ. The normals go into the .glb (export.py).
SMOOTH = 40

def shade(me, angle=None):
    """Shade a mesh smooth by angle (degrees; None = SMOOTH, 0 = flat faces)."""
    a = SMOOTH if angle is None else angle
    if a <= 0:
        me.shade_flat()
        return
    me.shade_smooth()
    me.set_sharp_from_angle(angle=math.radians(a))

def lin(c):
    c = c.lstrip('#')
    rgb = [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in rgb]

def mat(name, color, emit=0.0, metal=0.0, rough=0.7, alpha=1.0):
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
    if alpha < 1:      # see-through (clouds): exported as glTF alphaMode BLEND
        b.inputs['Alpha'].default_value = alpha
        m.diffuse_color = (*col, alpha)
        m.use_backface_culling = True      # single-sided: the far side of a shell is not drawn through the near side
        if hasattr(m, 'surface_render_method'): m.surface_render_method = 'BLENDED'
        elif hasattr(m, 'blend_method'): m.blend_method = 'BLEND'
    MATS[name] = m

# ---------------------------------------------------------------- the shared base: every script in art/ starts here
# Units: 1 Blender unit = 1 grid cell (7.27 m, gdd-data.js -> art.scale.cell); +Y nose, +Z up, glTF exported +Y up.
# Colours: only the 32 of the palette (gdd-data.js -> art.palette, docs/design/06-art-style.md -> Palette). A model script names a
# material (art.materials), never a colour; species and races name theirs in species[].art; lab gas colours (game data) are drawn
# in their nearest palette colour (snap_apart). tools/check/data.js fails on a colour literal in a model script.
SPACE = '#07080b'      # the game's space black behind every picture (a render background, not a model colour)
DARK_TO = '#20242e'    # a paint's _dark shade is 30% toward this (the game works it out the same way)
GLTF = dict(export_format='GLB', use_selection=True, export_apply=True, export_yup=True, export_normals=True, export_extras=False,
            export_vertex_color='ACTIVE')       # the baked AO (kit.bake_ao) goes out as COLOR_0
_HERE = os.path.dirname(os.path.abspath(__file__))
_GDD = os.path.normpath(os.path.join(_HERE, '..', 'design', 'gdd-data.js')).replace(os.sep, '/')
_cache = {}

def gdd(path):
    """A value of design/gdd-data.js, e.g. gdd('art.scale')."""
    if path not in _cache:
        js = "globalThis.window=globalThis;require('%s');console.log(JSON.stringify(GDD.%s))" % (_GDD, path)
        _cache[path] = json.loads(subprocess.run(['node', '-e', js], capture_output=True, text=True, check=True).stdout)
    return _cache[path]

PALETTE = {}           # name -> '#rrggbb', filled by materials()

def _lab(c):
    r, g, b = lin(c)
    X = (r * .4124 + g * .3576 + b * .1805) / .95047; Y = r * .2126 + g * .7152 + b * .0722; Z = (r * .0193 + g * .1192 + b * .9505) / 1.08883
    f = lambda t: t ** (1 / 3) if t > .008856 else 7.787 * t + 16 / 116
    return (116 * f(Y) - 16, 500 * (f(X) - f(Y)), 200 * (f(Y) - f(Z)))

def snap(c, avoid=()):
    """The palette name nearest to a colour from game data (CIELAB distance), leaving out the names in avoid."""
    if not PALETTE: PALETTE.update(gdd('art.palette'))
    lc = _lab(c)
    return min((n for n in PALETTE if n not in avoid), key=lambda n: math.dist(lc, _lab(PALETTE[n])))

def snap_apart(cols):
    """Distinct palette names for colours that must stay apart (the lab's gases): the closest pairs are matched first."""
    out, used = {}, set()
    for c in sorted(cols, key=lambda c: math.dist(_lab(c), _lab(PALETTE[snap(c)]))):
        out[c] = snap(c, used); used.add(out[c])
    return out

def darken(c, k=.3, to=DARK_TO):
    """A colour k of the way toward `to` (a paint's _dark shade)."""
    a = [int(c[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(to[i:i + 2], 16) for i in (1, 3, 5)]
    return '#' + ''.join('%02x' % round(x * (1 - k) + y * k) for x, y in zip(a, b))

def materials():
    """Every material a model may use: art.materials (palette names), four per alien species and race (species[].art: three hull
    colours and the glow, palette names), the module level lamps level_1..4 and one glowing gas colour per lab collector (gas_<id>,
    the gas colour of the game data snapped to the palette, each its own)."""
    PALETTE.clear(); PALETTE.update(gdd('art.palette'))
    for group in gdd('art.materials').values():
        for name, v in group.items():
            if name == 'note': continue
            v = list(v) + [0, 0, .7, 1][len(v) - 1:]
            mat(name, PALETTE[v[0]], emit=v[1], metal=v[2], rough=v[3], alpha=v[4])
    for sp in gdd('species') + gdd('races'):
        if sp['id'] == 'hush': continue                     # the Hush has its own materials (hush_*)
        for i, n in enumerate(sp['art'][:3]): mat('%s_%d' % (sp['id'], i + 1), PALETTE[n])     # species[].art: palette names, dark to light
        mat(sp['id'] + '_glow', PALETTE[sp['art'][3]], emit=2.2)
    for k in range(1, 5): mat('level_%d' % k, PALETTE['green'], emit=2)      # module level lamps: the game lights the first <level>
    gas = gdd('lab.collectors'); near = snap_apart([g['color'] for g in gas])
    for g in gas: mat('gas_' + g['gas'], PALETTE[near[g['color']]], emit=.9)   # a collector's tank glows in its gas colour, each its own

def scene():
    """A new empty scene in cells (1 unit = 1 cell, metric) with every material made: the first call of every script."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0
    materials()
    return sc

def studio(engine='CYCLES', res=(480, 360), samples=24, lights=(3.2, .9, .5)):
    """The check-picture set-up every render shares: space black behind, the warm key light from the upper left, a cool fill and a
    weak ambient sun, Standard colour. engine: CYCLES (seconds on the CPU) or EEVEE. Returns (key, fill, amb)."""
    sc = bpy.context.scene
    if engine == 'EEVEE':
        eng = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items]
        sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in eng else 'BLENDER_EEVEE'
    else:
        sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples; sc.cycles.use_denoising = True
        sc.cycles.max_bounces = 2; sc.cycles.diffuse_bounces = 1; sc.cycles.glossy_bounces = 1
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); sc.world = w
    try: w.use_nodes = True
    except Exception: pass
    w.node_tree.nodes['Background'].inputs[0].default_value = (*lin(SPACE), 1)
    def sun(name, energy, rot, color=(1, 1, 1)):
        l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'SUN')); sc.collection.objects.link(l)
        l.data.energy = energy; l.data.color = color; l.rotation_euler = [math.radians(a) for a in rot]
        return l
    return (sun('key', lights[0], (35, -25, 35), (1, .96, .9)), sun('fill', lights[1], (70, 30, 200), (.7, .8, 1)), sun('amb', lights[2], (0, 0, 0)))

def light(key=None):
    """The default entry of data/light.json (one home for the lighting numbers); light('ao') = its baked-AO block."""
    if 'light' not in _cache:
        with open(os.path.join(_HERE, '..', 'data', 'light.json')) as f:
            _cache['light'] = next(e for e in json.load(f) if e['id'] == 'default')
    return _cache['light'] if key is None else _cache['light'][key]

AO_NAME = 'ao'        # the colour attribute that holds the baked AO; exported as glTF COLOR_0 (GLTF: export_vertex_color='ACTIVE')

def bake_ao(groups, flat=False):
    """Bake ambient occlusion into a vertex-colour attribute (greyscale, white = open) of every mesh in each group of objects. A group
    sees only itself: a ship's hull, each of its floors and every library part are baked alone, because the game never shows them
    together. Cycles on the CPU, bake type AO to vertex colours; numbers: data/light.json -> default.ao {distance (cells), min (the
    darkest value kept), samples}. Glow materials (data/light.json finishes with a glow) and see-through ones (clouds) stay white, and
    see-through faces cast no occlusion. flat=True writes plain white (backdrops: a planet's land plates would show as dirt). Returns the
    number of corners baked."""
    ao = light('ao'); lo = ao['min']; sc = bpy.context.scene
    glow = {m for f in light('finishes') if f.get('glow') for m in f['materials']}
    w0 = sc.world
    keep = (sc.render.engine, sc.cycles.samples, sc.cycles.device, sc.cycles.use_denoising, w0, w0 and (w0.light_settings.distance, w0.light_settings.ao_factor))
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = ao['samples']; sc.cycles.use_denoising = False
    if sc.world is None: sc.world = bpy.data.worlds.new('ao_world')
    sc.world.light_settings.distance = ao['distance']; sc.world.light_settings.ao_factor = 1.0
    allmesh = [o for o in sc.objects if o.type == 'MESH']
    hid = {o: o.hide_render for o in allmesh}
    n = 0

    def clear_faces(o):
        return [m is not None and m.diffuse_color[3] < 1 for m in o.data.materials]

    def with_attr(o):
        me = o.data
        while AO_NAME in me.color_attributes: me.color_attributes.remove(me.color_attributes[AO_NAME])
        me.color_attributes.new(AO_NAME, 'FLOAT_COLOR', 'CORNER')
        me.color_attributes.active_color = me.color_attributes[AO_NAME]
        me.color_attributes.render_color_index = list(me.color_attributes.keys()).index(AO_NAME)

    def solid_only(o, clear):
        """A temporary object without the see-through faces (they would shade what lies under them) and the original index of each
        face kept, in order."""
        t = o.copy(); t.data = o.data.copy(); sc.collection.objects.link(t)
        bm = bmesh.new(); bm.from_mesh(t.data); bm.faces.ensure_lookup_table()
        kept = [f.index for f in bm.faces if not clear[f.material_index]]
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if clear[f.material_index]], context='FACES')
        bm.to_mesh(t.data); bm.free()
        with_attr(t)
        return t, kept

    try:
        for grp in groups:
            grp = [o for o in grp if o.type == 'MESH' and len(o.data.polygons)]
            work, temps = [], []
            for o in grp:
                if o.data.users > 1: o.data = o.data.copy()       # one mesh, one attribute: a mesh shared by two objects gets its own copy
                with_attr(o)
                clear = clear_faces(o)
                if flat: pass
                elif not any(clear): work.append((o, o, None))
                elif not all(clear):
                    t, kept = solid_only(o, clear); temps.append(t); work.append((o, t, kept))
            for o in allmesh: o.hide_render = True
            bpy.ops.object.select_all(action='DESELECT')
            for _, t, _ in work: t.hide_render = False; t.select_set(True)
            if work:
                bpy.context.view_layer.objects.active = work[0][1]
                bpy.ops.object.bake(type='AO', target='VERTEX_COLORS', use_clear=True)
            for o in grp:                                          # white everywhere, then the baked values
                me = o.data; cnt = len(me.loops)
                buf = [1.0] * (cnt * 4)
                src = next(((t, kept) for oo, t, kept in work if oo is o), None)
                if src:
                    t, kept = src
                    tb = [0.0] * (len(t.data.loops) * 4); t.data.color_attributes[AO_NAME].data.foreach_get('color', tb)
                    lit = {i for i, m in enumerate(me.materials) if m is not None and m.name in glow}
                    if kept is None: kept = range(len(me.polygons))
                    for tp, op in zip(t.data.polygons, kept):
                        P = me.polygons[op]
                        v = [1.0 if P.material_index in lit else lo + (1 - lo) * min(1.0, max(0.0, tb[(tp.loop_start + k) * 4])) for k in range(P.loop_total)]
                        for k in range(P.loop_total): buf[(P.loop_start + k) * 4: (P.loop_start + k) * 4 + 3] = [v[k]] * 3
                me.color_attributes[AO_NAME].data.foreach_set('color', buf); me.update()
                n += cnt
            for t in temps:
                me = t.data; bpy.data.objects.remove(t); bpy.data.meshes.remove(me)
    finally:
        for o, h in hid.items():
            if o.name in bpy.data.objects: o.hide_render = h
        made = sc.world if keep[4] is None else None            # the bake's own world goes again, the scene's own gets its numbers back
        sc.render.engine = keep[0]; sc.cycles.samples = keep[1]; sc.cycles.device = keep[2]; sc.cycles.use_denoising = keep[3]; sc.world = keep[4]
        if keep[4] is not None: keep[4].light_settings.distance, keep[4].light_settings.ao_factor = keep[5]
        if made is not None: bpy.data.worlds.remove(made)
    return n

def export(objs, path, groups=None, flat=False):
    """Write these objects as one .glb with the shared glTF settings, after baking their AO (bake_ao: groups = lists of objects that
    see each other, default all of objs together; flat = white, no bake)."""
    objs = list(objs)
    bake_ao(groups or [objs], flat)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=os.path.abspath(path), **GLTF)
    print('EXPORTED', path, os.path.getsize(path) // 1024, 'KB')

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

def outward_solids(bm):
    """recalc_face_normals guesses outside by one face and can turn a thin closed piece (a blade, a sliver) inside out:
    every closed piece whose volume comes out negative is turned round."""
    seen = set()
    for f in bm.faces:
        if f.index in seen: continue
        region, stack = [], [f]; seen.add(f.index)
        while stack:
            g = stack.pop(); region.append(g)
            for e in g.edges:
                for h in e.link_faces:
                    if h.index not in seen: seen.add(h.index); stack.append(h)
        if any(len(e.link_faces) != 2 for g in region for e in g.edges): continue
        vol = sum(g.verts[0].co.dot(g.verts[k].co.cross(g.verts[k + 1].co)) for g in region for k in range(1, len(g.verts) - 1))
        if vol < 0:
            for g in region: g.normal_flip()

class B:
    def __init__(s):
        s.v, s.f, s.m = [], [], []
        s.T = Matrix.Identity(4)
        s.anchors = []   # (kind, Vector, scale)
        s.mask = None    # (polygon, zmin): see part()
        s.depth = 0
        s.interior = False
        s.decals = []    # (face index, normal): single faces that must face one way
        s.instances = [] # (part name, Matrix): copies of a library part, see place()
        s.radial = None  # a centre (x, y, z): every normal points away from it (a ball: planets, suns), instead of smooth by angle
        s.smooth = None  # smooth-by-angle in degrees for this mesh; None = SMOOTH (the kit's one default), 0 = flat (see shade)
        s.clip_ok = []   # (first, end) face ranges drawn inside allow_clip(): sunk in on purpose, the checker lets them cut other parts

    def vert(s, p):
        s.v.append(tuple(s.T @ Vector(p)))
        return len(s.v) - 1

    def face(s, idx, m):
        s.f.append(tuple(idx)); s.m.append(m)

    def decal(s, pts, m, normal):
        """One flat face (2 triangles for a quad) lying on a surface, facing `normal`: windows, slot rings, seams."""
        s.face([s.vert(p) for p in pts], m)
        s.decals.append((len(s.f) - 1, s.T.to_3x3() @ Vector(normal)))

    def outward(s, start=0, centre=(0, 0, 0)):
        """Make every face from index `start` on face away from `centre` (open shells such as a ball seen from one side,
        where the normal fix of mesh() cannot tell out from in)."""
        c = Vector(centre)
        for i in range(start, len(s.f)):
            pts = [Vector(s.v[k]) for k in s.f[i]]
            s.decals.append((i, sum(pts, Vector()) / len(pts) - c))

    def place(s, name, loc=(0, 0, 0), rz=0.0, scale=(1, 1, 1)):
        """Put a copy of the library part `name` here (see part_def). Every copy shares one mesh."""
        s.instances.append((name, s.T @ Matrix.Translation(loc) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Diagonal((*scale, 1))))

    @contextmanager
    def allow_clip(s):
        """Parts drawn in this block are meant to cut into others (a greeble sunk into a hull, a pipe through a wall):
        art/check_model.py does not report them as clipping. Stored as the face attribute allow_clip (not exported)."""
        a = len(s.f)
        try: yield
        finally: s.clip_ok.append((a, len(s.f)))

    def anchor(s, kind, p, scale=1.0):
        """A named point (an empty in the model). scale: the size of what the game puts there (the lab is scaled in a narrow ship)."""
        s.anchors.append((kind, s.T @ Vector(p), scale))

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
                # patchwork: some plates were replaced with darker ones
                m2 = {'paint_main': 'paint_main_dark', 'station_white': 'station_grey', 'paint_accent': 'paint_accent_dark'}.get(m)
                mm = m2 if m2 and (c * 7 + r * 13 + int(abs(x0) * 10) + int(abs(y0) * 10)) % 4 == 0 else m
                s.box(x0 + w * (c + .5), y0 + hh * (r + .5), z, w - gap, hh - gap, h, mm, bevel=min(.02, h * .5))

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
        ob = bpy.data.objects.new(name, s.mesh(name))
        bpy.context.scene.collection.objects.link(ob)
        s._anchors(ob, name)
        for i, (part, M) in enumerate(s.instances):
            o = bpy.data.objects.new('%s#%d_%s' % (part, i, name), lib_mesh(part))
            bpy.context.scene.collection.objects.link(o)
            o.parent = ob
            o.matrix_basis = M
            o['part'] = part
            if part in CLIP_OK: o['allow_clip'] = True
        return ob

    def mesh(s, name):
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
        outward_solids(bm)
        bm.faces.ensure_lookup_table()
        if s.clip_ok:
            ok = bm.faces.layers.int.new('allow_clip')
            for a, e in s.clip_ok:
                for i in range(a, e): bm.faces[i][ok] = 1
        for i, n in s.decals:
            if bm.faces[i].normal.dot(n) < 0: bm.faces[i].normal_flip()
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)   # welded, so smooth faces share their normals
        loose = [v for v in bm.verts if not v.link_faces]           # points of faces left out (a ball's far side)
        if loose: bmesh.ops.delete(bm, geom=loose, context='VERTS')
        bm.to_mesh(me); bm.free()
        shade(me, s.smooth)
        if s.radial is not None:
            c = Vector(s.radial)
            me.normals_split_custom_set_from_vertices([(Vector(v.co) - c).normalized() for v in me.vertices])
        return me

    def _anchors(s, ob, name):
        # anchors -> empties named <kind>_<i>_<object>, numbered by kind in order, sorted front to back, left to right
        kinds = {}
        for kind, p, sc in s.anchors:
            kinds.setdefault(kind, []).append((p, sc))
        for kind, ps in kinds.items():
            ps.sort(key=lambda t: (-round(t[0].y, 2), round(t[0].x, 2), -t[0].z))
            for i, (p, sc) in enumerate(ps):
                e = bpy.data.objects.new('%s_%d_%s' % (kind, i, name), None)
                e.empty_display_size = .15
                bpy.context.scene.collection.objects.link(e)
                e.parent = ob
                e.location = p
                e.scale = (sc, sc, sc)


# ---------------------------------------------------------------- the part library: repeating pieces built once, placed many times
LIBRARY = {}     # name -> draw function f(b) that draws the part at the origin
MESHES = {}      # name -> its mesh, built the first time it is placed
CLIP_OK = set()  # parts that are placed sunk into others on purpose (see B.allow_clip)

def part_def(name, fn, allow_clip=False):
    """Register a library part. Names that already exist keep their first definition (a part is the same everywhere).
    Long names are shortened with a hash (Blender keeps names under 64 characters). allow_clip: every copy may cut into other parts."""
    if len(name) > 40:
        import hashlib
        name = name[:30] + '~' + hashlib.md5(name.encode()).hexdigest()[:8]
    LIBRARY.setdefault(name, fn)
    if allow_clip: CLIP_OK.add(name)
    return name

def lib_mesh(name):
    if name not in MESHES:
        b = B(); LIBRARY[name](b)
        if b.instances or b.anchors: print('WARNING part %s: anchors and nested parts are ignored' % name)
        MESHES[name] = b.mesh('part_' + name)
    return MESHES[name]

def tri_count(ob, drawn=True):
    """Triangles of a model with its placed parts: drawn = every copy counted; else each mesh once."""
    obs = [ob] + [c for c in ob.children if c.type == 'MESH']
    meshes = [o.data for o in obs] if drawn else list({o.data.name: o.data for o in obs}.values())
    return sum(len(p.vertices) - 2 for me in meshes for p in me.polygons)
