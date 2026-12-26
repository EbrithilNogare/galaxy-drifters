# Modelling kit: materials and a small mesh builder for flat-coloured low poly parts.
# Axes: +Y = nose, +Z = up, 1 unit = 1 grid cell.
import bpy, bmesh, math, random, os, json, subprocess
import numpy as np
from contextlib import contextmanager
from mathutils import Vector, Matrix
import edges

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

def light(key=None):
    """The default entry of data/light.json (one home for the lighting numbers); light('ao') = its baked-AO block."""
    if 'light' not in _cache:
        with open(os.path.join(_HERE, '..', 'data', 'light.json')) as f:
            _cache['light'] = next(e for e in json.load(f) if e['id'] == 'default')
    return _cache['light'] if key is None else _cache['light'][key]

AO_NAME = 'ao'        # the colour attribute that holds the baked AO; exported as glTF COLOR_0 (GLTF: export_vertex_color='ACTIVE')

# Two AO modes, one switch: the environment variable GD_AO=dev|final (docs/design/06-art-style.md -> Check a model: iterate in dev, export final).
# final: Cycles bakes with data/light.json ao.samples, and every bake is kept in out/ao-cache/ (not committed), keyed by the group's geometry.
# dev (the default of check pictures): no bake at all; a group whose geometry a final bake has seen gets that AO back, any other is white.
# export() always bakes final and refuses dev when it writes into the game's folder (the game never gets dev AO).
AO_MODE = os.environ.get('GD_AO', 'dev')
if AO_MODE not in ('dev', 'final'): raise SystemExit('GD_AO must be dev or final, not %r' % AO_MODE)
_AO_CACHE = os.path.normpath(os.path.join(_HERE, '..', 'out', 'ao-cache'))

def _ao_key(grp):
    """The group's objects in a fixed order and one key for their geometry: vertices (relative to the group's middle, so a deck moved aside
    for a picture is the same deck), faces, material names, the ao numbers. Same key = same bake."""
    import hashlib, numpy as np
    mid = sum((o.matrix_world.translation for o in grp), Vector()) / len(grp)
    sigs = []
    for o in grp:
        me = o.data; co = np.zeros(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co)
        lv = np.zeros(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', lv)
        mi = np.zeros(len(me.polygons), np.int32); me.polygons.foreach_get('material_index', mi)
        tot = np.zeros(len(me.polygons), np.int32); me.polygons.foreach_get('loop_total', tot)
        M = o.matrix_world.copy(); M.translation -= mid
        h = hashlib.sha1(np.round(co, 4).tobytes() + lv.tobytes() + mi.tobytes() + tot.tobytes())
        h.update(repr([round(x, 4) for r in M for x in r]).encode()); h.update(repr([m.name if m else '' for m in me.materials]).encode())
        sigs.append((h.hexdigest(), o))
    sigs.sort(key=lambda x: x[0])
    k = hashlib.sha1(('|'.join(h for h, _ in sigs) + json.dumps([light('ao'), light('finishes')], sort_keys=True)).encode()).hexdigest()
    return k, [o for _, o in sigs]

def _ao_cached(key, objs):
    """Put a final bake from the cache on these objects; False when there is none."""
    import numpy as np
    path = os.path.join(_AO_CACHE, key + '.npy')
    if not os.path.exists(path): return False
    buf = np.load(path).astype(np.float32); at = 0
    for o in objs:
        n = len(o.data.loops) * 4
        o.data.color_attributes[AO_NAME].data.foreach_set('color', buf[at:at + n]); o.data.update(); at += n
    return True

def _ao_keep(key, objs):
    import numpy as np
    os.makedirs(_AO_CACHE, exist_ok=True)
    parts = []
    for o in objs:
        b = np.zeros(len(o.data.loops) * 4, np.float32); o.data.color_attributes[AO_NAME].data.foreach_get('color', b); parts.append(b)
    np.save(os.path.join(_AO_CACHE, key + '.npy'), np.concatenate(parts).astype(np.float16))

def bake_ao(groups, flat=False, shared=False, final=None):
    """Bake ambient occlusion into a vertex-colour attribute (greyscale, white = open) of every mesh in each group of objects. A group
    sees only itself: a ship's hull, each of its floors and every library part are baked alone, because the game never shows them
    together. Cycles on the CPU, bake type AO to vertex colours; numbers: data/light.json -> default.ao {distance (cells), min (the
    darkest value kept), samples}. Glow materials (data/light.json finishes with a glow) and see-through ones (clouds) stay white, and
    see-through faces cast no occlusion. flat=True writes plain white (backdrops: a planet's land plates would show as dirt). shared=True: a
    mesh used by other objects keeps being shared (a library part baked once for all its copies, see ready()). final: the mode (None = AO_MODE,
    see above); dev bakes nothing and takes the cached final bake or white. Returns the number of corners baked (or cached)."""
    final = AO_MODE == 'final' if final is None else final
    ao = light('ao'); lo = ao['min']; sc = bpy.context.scene
    glow = {m for f in light('finishes') if f.get('glow') for m in f['materials']}
    w0 = sc.world
    keep = (sc.render.engine, sc.cycles.samples, sc.cycles.device, sc.cycles.use_denoising, w0, w0 and (w0.light_settings.distance, w0.light_settings.ao_factor), sc.cycles.use_adaptive_sampling)
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = ao['samples']; sc.cycles.use_denoising = False
    sc.cycles.use_adaptive_sampling = False                     # every corner gets all the samples (adaptive sampling stopped early: the count did nothing above ~100)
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
            if not grp: continue
            work, temps = [], []
            for o in grp:
                if o.data.users > 1 and not shared: o.data = o.data.copy()       # one mesh, one attribute: a mesh shared by two objects gets its own copy
                with_attr(o)
            key, order = _ao_key(grp) if not flat else (None, grp)
            if not flat and not final:                             # dev: the cached final bake, else white
                if _ao_cached(key, order): n += sum(len(o.data.loops) for o in grp); continue
                flat_now = True
            else: flat_now = flat
            for o in grp:
                clear = clear_faces(o)
                if flat_now: pass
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
                    fa = me.attributes.get('flat')                  # flat() panels: one AO value per face, or a big face fades across (card shading-normals)
                    for tp, op in zip(t.data.polygons, kept):
                        P = me.polygons[op]
                        v = [1.0 if P.material_index in lit else lo + (1 - lo) * min(1.0, max(0.0, tb[(tp.loop_start + k) * 4])) for k in range(P.loop_total)]
                        if fa and fa.data[op].value: v = [sum(v) / len(v)] * len(v)
                        for k in range(P.loop_total): buf[(P.loop_start + k) * 4: (P.loop_start + k) * 4 + 3] = [v[k]] * 3
                me.color_attributes[AO_NAME].data.foreach_set('color', buf); me.update()
                n += cnt
            for t in temps:
                me = t.data; bpy.data.objects.remove(t); bpy.data.meshes.remove(me)
            if final and not flat: _ao_keep(key, order)
    finally:
        for o, h in hid.items():
            if o.name in bpy.data.objects: o.hide_render = h
        made = sc.world if keep[4] is None else None            # the bake's own world goes again, the scene's own gets its numbers back
        sc.render.engine = keep[0]; sc.cycles.samples = keep[1]; sc.cycles.device = keep[2]; sc.cycles.use_denoising = keep[3]; sc.world = keep[4]; sc.cycles.use_adaptive_sampling = keep[6]
        if keep[4] is not None: keep[4].light_settings.distance, keep[4].light_settings.ao_factor = keep[5]
        if made is not None: bpy.data.worlds.remove(made)
    return n

def export(objs, path, groups=None, flat=False):
    """Write these objects as one .glb with the shared glTF settings, after baking their AO (bake_ao: groups = lists of objects that
    see each other, default all of objs together; flat = white, no bake), and mark its sharp edges (edges.py)."""
    objs = list(objs)
    game = os.path.normcase(os.path.realpath(os.path.join(_HERE, '..', 'game')))
    dev = os.environ.get('GD_AO') == 'dev'   # export bakes final unless dev is asked for explicitly (AO_MODE's default dev is for pictures)
    if dev and os.path.normcase(os.path.realpath(path)).startswith(game + os.sep):
        raise SystemExit('export: GD_AO=dev may not write into the game (%s): the game gets final AO only' % path)
    bake_ao(groups or [objs], flat, final=not dev)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=os.path.abspath(path), **GLTF)
    edges.mark(path)                        # the sharp edges, in the colour channels the AO leaves free
    print('EXPORTED', path, os.path.getsize(path) // 1024, 'KB')

# ---------------------------------------------------------------- the Unity look: every check picture is drawn the way the game draws it
# docs/design/06-art-style.md -> Check a model. The game paints every opaque model with one shader, GD/Model (game/Assets/_Game/Art/Shaders:
# GDModel.shader and GDPaint.hlsl), set up by WorldLook.cs and PaintLook.cs from data/light.json. Here the same: EEVEE with shadows, ray tracing,
# AO, bloom and volumes off and no lamps, and every material switched to the node group GD_Model, a copy of that shader under a white star: calm
# lightness, the brush (the same picture, made by the same arithmetic), chipped and light edges, four soft steps of light from the deep of the
# baked AO to the key, the rim, the shine, glass, the air round a planet, the glow. The output goes through GD_Grade, URP's grade (exposure,
# saturation, the soft shoulder), and leaves Blender untouched (view transform Standard = the screen's sRGB). The game's soft glow and its dark
# corners belong to the screen and are left out. See-through materials get the same light here; the pattern materials GD/Mat/* show their plain
# colour. Only the AO bake (bake_ao) uses Cycles. All numbers come from data/light.json; none is copied here.
LUMA = (0.2126729, 0.7151522, 0.0721750)                     # URP's Luminance()
LUT = 32                                                     # the URP asset's grading LUT size (Settings/Mobile_RPAsset: m_ColorGradingLutSize)
EDGE_NAME = 'edge'    # the corner attribute of the check pictures that says how far the sharp edges are (mark_edges)

CELL_NAME = 'cell'    # the corner attribute that says where on its panel a solar cell lies (edges.panels), as the UVs of a .glb do
SIDES = 'sides'       # how far the panel's four sides are, as the UVs of a .glb hold them

def to_lin(x):
    """Unity's Mathf.GammaToLinearSpace (a colour set on a material or a light is gamma; the GPU gets this)."""
    return x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 if x < 1 else x ** 2.2

def to_gamma(x):
    """Unity's Mathf.LinearToGammaSpace."""
    return 0 if x <= 0 else x * 12.92 if x <= .0031308 else 1.055 * x ** (1 / 2.4) - .055 if x < 1 else x ** (1 / 2.2)

def raw(c):
    """A '#rrggbb' as Unity's ColorUtility reads it: 0..1 per channel, not linearised."""
    c = c.lstrip('#')
    return [int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]

def _shoulder():
    """The master curve of WorldLook.Shoulder at the points of URP's grading LUT, which is read with straight lines between them: the picture as it
    is up to the data's shoulder, then softly toward white. The LUT only reaches 1, so the exposure darkens first and the curve is that much steeper."""
    t = light(); reach, knee = 2 ** -t['exposure'], t['shoulder']; room = 1 - knee
    if t['tonemap'] != 'none' or t['contrast']: raise SystemExit('kit: data/light.json has a tone mapping or a contrast: the grade here has neither')
    return [x if x < knee else knee + room * (1 - math.exp((knee - x) / room)) for x in (reach * i / (LUT - 1) for i in range(LUT))]

def grade(rgb):
    """URP's grade of one linear colour (what the GD_Grade node group does)."""
    t = light(); sat = 1 + t['saturation'] / 100; P = _shoulder()
    v = [min(1.0, max(0.0, x * 2 ** t['exposure'])) for x in rgb]
    l = sum(x * w for x, w in zip(v, LUMA))
    def lut(x):
        f = min(1.0, max(0.0, x)) * (LUT - 1); i = min(int(f), LUT - 2); return P[i] + (P[i + 1] - P[i]) * (f - i)
    return [lut(l + sat * (x - l)) for x in v]

def look():
    """The game's light in Blender's frame (+x right, +y nose = north, +z up; the data gives right, up, north): the ways to the key and the rim
    light, the steps of the light and its other colours, linear with their strength, as PaintLook.cs hands them to the shader, and the background."""
    if 'look' in _cache: return _cache['look']
    p = light('paint')
    way = lambda w: tuple(Vector((w[0], w[2], w[1])).normalized())
    col = lambda k, gain=1: tuple(to_lin(x) * gain for x in raw(p[k]))
    _cache['look'] = dict(key_dir=way(p['from']), rim_dir=way(p['rimFrom']), key=col('key', p['keyGain']), middle=col('middle'), shadow=col('shadow'), deep=col('deep'),
                          rim=col('rim', p['rimGain']), edge=col('edge'), shine=col('shine'), air=col('air', p['airGain']), space=grade([to_lin(c) for c in raw(SPACE)]))
    return _cache['look']

def _finish(name):
    t = light()
    f = next((f for f in t['finishes'] if name in f['materials']), None)
    get = lambda k, d: f[k] if f and k in f else d
    return dict(metal=get('metal', t['metal']), glow=get('glow', 1.0), shade=get('shade', 1.0))

class _Nodes:
    """A node group built from code: m() is a Math node, v() a Vector Math node; arguments are sockets or numbers / triples."""
    def __init__(s, nt): s.nt = nt
    def _in(s, sock, val):
        if hasattr(val, 'is_output'): s.nt.links.new(val, sock)
        elif val is not None: sock.default_value = val if not isinstance(val, (int, float)) or sock.type == 'VALUE' else (val, val, val)
    def m(s, op, a, b=None, c=None, clamp=False):
        n = s.nt.nodes.new('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
        for i, x in enumerate((a, b, c)): s._in(n.inputs[i], x)
        return n.outputs[0]
    def v(s, op, a, b=None, c=None, scale=None):
        n = s.nt.nodes.new('ShaderNodeVectorMath'); n.operation = op
        for i, x in enumerate((a, b, c)): s._in(n.inputs[i], x)
        if scale is not None: s._in(n.inputs[3], scale)
        return n.outputs[1] if op in ('DOT_PRODUCT', 'LENGTH', 'DISTANCE') else n.outputs[0]
    def lerp(s, a, b, t): return s.m('MULTIPLY_ADD', s.m('SUBTRACT', b, a), t, a)
    def mix(s, a, b, t): return s.v('ADD', a, s.v('SCALE', s.v('SUBTRACT', b, a), scale=t))
    def smooth(s, lo, hi, x):
        t = s.m('DIVIDE', s.m('SUBTRACT', x, lo), s.m('SUBTRACT', hi, lo), clamp=True)
        return s.m('MULTIPLY', s.m('MULTIPLY', t, t), s.m('MULTIPLY_ADD', t, -2.0, 3.0))
    def sat(s, x): return s.m('ADD', x, 0.0, clamp=True)
    def clamp01(s, x): return s.v('MINIMUM', s.v('MAXIMUM', x, 0.0), 1.0)

def _group(name, inputs, outputs):
    g = bpy.data.node_groups.get(name)
    if g: bpy.data.node_groups.remove(g)
    g = bpy.data.node_groups.new(name, 'ShaderNodeTree')
    for n, kind in inputs: g.interface.new_socket(n, in_out='INPUT', socket_type=kind)
    for n, kind in outputs: g.interface.new_socket(n, in_out='OUTPUT', socket_type=kind)
    return g, g.nodes.new('NodeGroupInput').outputs, g.nodes.new('NodeGroupOutput').inputs, _Nodes(g)

def _grade_group():
    """GD_Grade: URP's grade as nodes (grade() is the same in Python)."""
    t = light(); sat = 1 + t['saturation'] / 100
    g, I, O, N = _group('GD_Grade', [('Color', 'NodeSocketColor')], [('Color', 'NodeSocketColor')])
    x = N.clamp01(N.v('SCALE', I['Color'], scale=2 ** t['exposure']))
    luma = N.v('DOT_PRODUCT', x, LUMA)
    x = N.clamp01(N.v('ADD', N.v('SCALE', x, scale=sat), N.v('SCALE', (1.0, 1.0, 1.0), scale=N.m('MULTIPLY', luma, 1 - sat))))
    cv = g.nodes.new('ShaderNodeRGBCurve'); cm = cv.mapping; cc = cm.curves[3]            # straight lines between the LUT's points
    P = _shoulder()
    while len(cc.points) < LUT: cc.points.new(0.5, 0.5)
    for i, pt in enumerate(cc.points): pt.location = (i / (LUT - 1), P[i]); pt.handle_type = 'VECTOR'
    cm.use_clip = False; cm.update()
    g.links.new(x, cv.inputs['Color']); cv.inputs['Fac'].default_value = 1.0
    g.links.new(cv.outputs['Color'], O['Color'])
    return g

def _brush():
    """The brush of PaintLook.cs, made by the same arithmetic: r broad patches, g strokes, b warm to cool drift, a fine grain."""
    im = bpy.data.images.get('GD_Brush')
    if im: return im
    size = 256
    def noise(across, up, seed):
        def cell(i, j):
            h = (i.astype(np.int64) * 374761393 + j.astype(np.int64) * 668265263 + seed * 2147483629) & 0xffffffff
            h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
            return ((h ^ (h >> 16)) & 0xffffff) / 16777215
        at = (np.arange(size) + .5) / size
        x, y = np.meshgrid(at * across, at * up); i, j = x.astype(int), y.astype(int); fx, fy = x - i, y - j
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); r, a = (i + 1) % across, (j + 1) % up
        low, high = cell(i, j) * (1 - fx) + cell(r, j) * fx, cell(i, a) * (1 - fx) + cell(r, a) * fx
        return low * (1 - fy) + high * fy
    px = np.stack([noise(9, 9, 1) * .65 + noise(25, 25, 2) * .35, noise(13, 60, 3), noise(3, 3, 4), noise(44, 44, 5) * .7 + noise(104, 104, 6) * .3], axis=-1)
    im = bpy.data.images.new('GD_Brush', size, size, alpha=True, is_data=True); im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(px.astype(np.float32).ravel()); im.update()
    return im

PICTURES = os.path.join(_HERE, '..', 'game', 'Assets', '_Game', 'Core', 'View', 'Resources', 'MaterialPictures.bytes')      # a JPEG, painted by matpics.py

def _picture(name):
    """The shared picture of that material (data/light.json -> paint.pictures) as (its numbers, a node group that lays it on by position as GDPictureAt does), or None."""
    all = light('paint')['pictures']; k = next((k for k, p in enumerate(all) if name in p['materials']), None)
    if k is None: return None
    f = all[k]; group = 'GD_Pic_' + f['id']
    if group in bpy.data.node_groups: return f, bpy.data.node_groups[group]
    im = bpy.data.images.get(group)
    if im is None:
        whole = bpy.data.images.load(PICTURES); w, h = whole.size; px = np.empty(w * h * 4, np.float32); whole.pixels.foreach_get(px); bpy.data.images.remove(whole)
        im = bpy.data.images.new(group, w, w, alpha=False, is_data=True); im.pixels.foreach_set(px.reshape(h, w, 4)[k * w:(k + 1) * w].ravel()); im.update()
    g, _, O, N = _group(group, [], [('Pic', 'NodeSocketFloat')]); new = g.nodes.new
    tc = new('ShaderNodeTexCoord')
    if 'cells' in f:                                         # solar cells lie where mark_edges put them, along each panel's edges
        at = new('ShaderNodeAttribute'); at.attribute_name = CELL_NAME; tex = new('ShaderNodeTexImage'); tex.image = im; tex.extension = 'REPEAT'
        g.links.new(N.v('SCALE', at.outputs['Vector'], scale=1 / f['cells']), tex.inputs[0]); sep = new('ShaderNodeSeparateXYZ'); g.links.new(tex.outputs['Color'], sep.inputs[0]); g.links.new(sep.outputs[0], O['Pic'])
        return f, g
    grow = new('ShaderNodeVectorTransform'); grow.vector_type = 'VECTOR'; grow.convert_from = 'OBJECT'; grow.convert_to = 'WORLD'; grow.inputs[0].default_value = (1, 0, 0)
    def split(v): n = new('ShaderNodeSeparateXYZ'); g.links.new(v, n.inputs[0]); return n.outputs
    x, y, z = split(N.v('SCALE', N.v('SCALE', tc.outputs['Object'], scale=N.v('LENGTH', grow.outputs[0])), scale=1 / f['tile'])); ax, ay, az = split(N.v('ABSOLUTE', tc.outputs['Normal']))
    top, side = N.m('GREATER_THAN', az, .5), N.m('GREATER_THAN', ax, ay)
    uv = new('ShaderNodeCombineXYZ'); g.links.new(N.lerp(N.lerp(x, z, side), x, top), uv.inputs[0]); g.links.new(N.lerp(N.lerp(z, y, side), y, top), uv.inputs[1])
    tex = new('ShaderNodeTexImage'); tex.image = im; tex.extension = 'REPEAT'; g.links.new(uv.outputs[0], tex.inputs[0]); g.links.new(split(tex.outputs['Color'])[0], O['Pic'])
    return f, g

def _model_group():
    """GD_Model: GDPaint.hlsl as nodes, step by step in its order. Inputs per material (unity_materials sets them): base, glow and shine as the
    game's material holds them; Glows 1 when it glows; Stone, Glass and Planet 1 for that kind; calm, chips, alpha. The size of a pixel comes from
    the value node 'GD pixel' (render sets it for the camera)."""
    L = look(); P = light('paint')
    g, I, O, N = _group('GD_Model', [('Base', 'NodeSocketColor'), ('Glow', 'NodeSocketColor'), ('Shine', 'NodeSocketColor')]
                        + [(k, 'NodeSocketFloat') for k in ('Glows', 'Stone', 'Glass', 'Planet', 'Calm', 'Chips', 'Alpha', 'Pic', 'PicOn', 'PicGain', 'PicShine', 'Panel')], [('Shader', 'NodeSocketShader')])
    new = g.nodes.new
    geo = new('ShaderNodeNewGeometry'); nrm, view = geo.outputs['Normal'], geo.outputs['Incoming']
    def attribute(name):
        n = new('ShaderNodeAttribute'); n.attribute_type = 'GEOMETRY'; n.attribute_name = name
        return n.outputs['Color']
    def split(v):
        n = new('ShaderNodeSeparateXYZ'); g.links.new(v, n.inputs[0]); return n.outputs
    calm, stone, glass, planet = I['Calm'], I['Stone'], I['Glass'], I['Planet']
    soft = N.m('SUBTRACT', 1.0, stone)

    # the brush, on the plane the face looks at, in the model's own frame (GDBrushAt; the game's model has x and z the other way round)
    tc = new('ShaderNodeTexCoord')
    grow = new('ShaderNodeVectorTransform'); grow.vector_type = 'VECTOR'; grow.convert_from = 'OBJECT'; grow.convert_to = 'WORLD'; grow.inputs[0].default_value = (1, 0, 0)
    scale = N.v('LENGTH', grow.outputs[0])
    bx, by, bz = split(N.v('SCALE', tc.outputs['Object'], scale=scale)); ax, ay, az = split(N.v('ABSOLUTE', tc.outputs['Normal']))
    x, y, z = N.m('MULTIPLY', bx, -1.0), bz, N.m('MULTIPLY', by, -1.0)
    top, side = N.m('GREATER_THAN', az, .5), N.m('GREATER_THAN', ax, ay)
    u = N.lerp(N.lerp(x, z, side), x, top); w = N.lerp(y, z, top)
    uv = new('ShaderNodeCombineXYZ')
    g.links.new(N.m('MULTIPLY', N.m('MULTIPLY_ADD', u, .966, N.m('MULTIPLY', w, -.259)), .125), uv.inputs[0]); g.links.new(N.m('MULTIPLY', N.m('MULTIPLY_ADD', u, .259, N.m('MULTIPLY', w, .966)), .125), uv.inputs[1])
    tex = new('ShaderNodeTexImage'); tex.image = _brush(); tex.extension = 'REPEAT'; g.links.new(uv.outputs[0], tex.inputs[0])
    patch, strokes, drift = split(tex.outputs['Color']); grain = tex.outputs['Alpha']
    stroke = N.lerp(strokes, grain, stone)
    depth = new('ShaderNodeCameraData').outputs['View Z Depth']; per = new('ShaderNodeValue'); per.name = 'GD pixel'; flat = new('ShaderNodeValue'); flat.name = 'GD pixel flat'
    px = N.m('MULTIPLY_ADD', depth, per.outputs[0], flat.outputs[0])
    e1, e2, e3 = split(attribute(EDGE_NAME)); edge = N.m('MULTIPLY', N.m('MINIMUM', e1, N.m('MINIMUM', e2, e3)), scale)
    width = N.m('MAXIMUM', N.m('MULTIPLY', px, 1.1), P['edgeWidth'])

    # the colour as painted (GDCoat)
    bright = N.m('MAXIMUM', N.v('DOT_PRODUCT', I['Base'], (.2126, .7152, .0722)), 1e-4)
    quiet = N.lerp(N.m('SQRT', bright), .4, calm)
    base = N.v('SCALE', I['Base'], scale=N.m('MINIMUM', N.m('DIVIDE', N.m('MULTIPLY', quiet, quiet), bright), 6.0))
    k = N.m('ADD', N.m('MULTIPLY_ADD', N.m('SUBTRACT', patch, .5), P['brush'] * 1.5, 1.0), N.lerp(N.m('MULTIPLY', N.m('SUBTRACT', stroke, .5), P['brush']), N.m('MULTIPLY', N.m('SUBTRACT', I['Pic'], .5), I['PicGain']), I['PicOn']))
    d = P['drift']
    albedo = N.v('MULTIPLY', N.v('SCALE', base, scale=k), N.mix((1 - d * .7, 1.0, 1 + d), (1 + d, 1.0, 1 - d), N.smooth(.3, .7, drift)))
    up = (0.0, 0.0, 1.0)
    height = N.m('SUBTRACT', N.v('DOT_PRODUCT', geo.outputs['Position'], up), N.v('DOT_PRODUCT', new('ShaderNodeObjectInfo').outputs['Location'], up))
    lift = N.lerp(N.m('MINIMUM', N.m('MAXIMUM', N.m('MULTIPLY', height, .45), -.6), 1.0), -.6, planet)
    albedo = N.v('SCALE', albedo, scale=N.m('MULTIPLY_ADD', N.m('SUBTRACT', lift, .35), P['height'], 1.0))
    edge = N.lerp(edge, 1000.0, I['Panel'])                 # a solar panel has a frame and no light or chipped edge
    high = N.m('MULTIPLY', N.m('SUBTRACT', 1.0, N.smooth(N.m('MULTIPLY', width, .35), width, edge)), N.m('MULTIPLY', N.m('SUBTRACT', 1.0, glass), N.lerp(1.0, .4, stone)))
    chip = N.m('MULTIPLY', N.m('MULTIPLY', N.smooth(.56, .68, grain), N.m('SUBTRACT', 1.0, N.smooth(0.0, N.m('MULTIPLY', width, 3.0), edge))), N.m('MULTIPLY', I['Chips'], P['chips'] * .85))
    albedo = N.mix(albedo, (.62, .54, .42), chip)
    albedo = N.mix(albedo, N.v('ADD', N.v('SCALE', albedo, scale=1.6), tuple(c * .11 for c in L['edge'])), N.m('MULTIPLY', high, P['edgeGain']))

    f = next(q for q in P['pictures'] if 'cells' in q); metal = [to_lin(c) for c in raw(f['frameColour'])]     # the clean metal round a solar panel (GDPaint)
    at = new('ShaderNodeAttribute'); at.attribute_type = 'GEOMETRY'; at.attribute_name = SIDES; s1, s2, s3 = split(at.outputs['Color'])
    side = N.m('MINIMUM', N.m('MINIMUM', s1, s2), N.m('MINIMUM', s3, at.outputs['Alpha'])); wide = N.m('MAXIMUM', N.m('MULTIPLY', px, 1.1), f['frame'])
    seen = N.m('MULTIPLY', N.m('MINIMUM', N.m('DIVIDE', f['frame'] * 1.5, N.m('MAXIMUM', px, 1e-5)), 1.0), I['Panel'])       # thinner than a pixel: fainter, not wider
    frame = N.m('MULTIPLY', N.m('SUBTRACT', 1.0, N.smooth(wide, N.m('ADD', wide, px), side)), seen)
    albedo = N.v('SCALE', albedo, scale=N.lerp(1.0, N.lerp(.55, 1.0, N.smooth(wide, N.m('MULTIPLY_ADD', wide, 1.5, px), side)), seen))
    albedo = N.mix(albedo, N.v('SCALE', tuple(metal), scale=N.m('MULTIPLY_ADD', N.m('SUBTRACT', patch, .5), P['brush'], 1.0)), frame)
    gloss = N.mix(I['Shine'], tuple(P['shineMetal'] * min(1.0, c * P['shineOwn']) for c in metal), frame)

    # the light on it (GDLight)
    turned = N.m('POWER', N.m('MULTIPLY_ADD', N.v('DOT_PRODUCT', nrm, L['key_dir']), .5, .5, clamp=True), 1.7)
    lit = N.mix(L['shadow'], L['middle'], N.smooth(0.0, N.m('MULTIPLY_ADD', calm, .2, .34), turned))
    lit = N.mix(lit, L['key'], N.smooth(N.m('MULTIPLY_ADD', calm, -.2, .3), N.m('MULTIPLY_ADD', calm, .1, .9), N.m('MULTIPLY_ADD', N.m('SUBTRACT', patch, .5), .12, turned)))
    shade = N.v('DOT_PRODUCT', attribute(AO_NAME), (1.0, 0.0, 0.0))
    free = N.lerp(N.smooth(.12, 1.0, shade), 1.0, N.m('MULTIPLY', calm, .5))
    color = N.v('MULTIPLY', albedo, N.mix(L['deep'], lit, free))
    grazing = N.m('SUBTRACT', 1.0, N.sat(N.v('DOT_PRODUCT', nrm, view)))
    rim = N.m('MULTIPLY', N.m('MULTIPLY', N.smooth(.2, .9, N.m('ADD', grazing, .2)), N.sat(N.v('DOT_PRODUCT', nrm, L['rim_dir']))), N.m('MULTIPLY', free, N.lerp(.7, .25, stone)))
    color = N.v('ADD', color, N.v('SCALE', L['rim'], scale=rim))
    shine = N.sat(N.v('DOT_PRODUCT', nrm, N.v('NORMALIZE', N.v('ADD', view, L['key_dir']))))
    worn = N.m('MAXIMUM', 0.0, N.m('MULTIPLY_ADD', N.m('MULTIPLY', N.m('SUBTRACT', I['Pic'], .5), I['PicShine']), I['PicOn'], 1.0))
    color = N.v('ADD', color, N.v('SCALE', N.v('MULTIPLY', L['shine'], gloss), scale=N.m('MULTIPLY', N.m('MULTIPLY', N.m('POWER', shine, 28.0), free), worn)))
    sky = N.sat(N.m('ADD', N.v('DOT_PRODUCT', nrm, (.4, .9, 0.0)), N.m('MULTIPLY_ADD', N.m('SUBTRACT', stroke, .5), .2, .55)))
    pane = N.v('ADD', N.mix((.004, .012, .034), (.11, .5, .66), N.smooth(.25, .9, sky)), N.v('SCALE', (.9, .9, .9), scale=N.m('MULTIPLY', N.smooth(.9, .96, shine), N.m('SUBTRACT', 1.0, calm))))
    color = N.mix(color, pane, glass)
    color = N.v('ADD', color, N.v('SCALE', L['air'], scale=N.m('MULTIPLY', N.m('POWER', grazing, 2.5), planet)))
    color = N.mix(color, N.v('ADD', I['Glow'], N.v('SCALE', albedo, scale=.3)), I['Glows'])

    gr = new('ShaderNodeGroup'); gr.node_tree = bpy.data.node_groups.get('GD_Grade') or _grade_group()
    g.links.new(color, gr.inputs[0])
    em = new('ShaderNodeEmission'); em.inputs['Strength'].default_value = 1.0; g.links.new(gr.outputs[0], em.inputs['Color'])
    see = new('ShaderNodeBsdfTransparent'); mix = new('ShaderNodeMixShader')
    g.links.new(I['Alpha'], mix.inputs[0]); g.links.new(see.outputs[0], mix.inputs[1]); g.links.new(em.outputs[0], mix.inputs[2])
    g.links.new(mix.outputs[0], O['Shader'])
    return g

def unity_materials():
    """Switch every model material to GD_Model with the values the game's material holds (WorldLook.FinishInto: metal from the finish or the
    default, base x shade in gamma (a plain colour property: Unity converts it), glow x glow as it is (an HDR property stays linear), the kind by
    the data's paint.kinds). A material marked gd_tint (vein(): the game sets its colours itself) keeps its colours. The Principled node stays for
    the glTF export, on an output only Cycles reads. Run by render()."""
    grp = bpy.data.node_groups.get('GD_Model') or _model_group()
    p = light('paint')
    for m in bpy.data.materials:
        nt = m.node_tree
        b = nt and nt.nodes.get('Principled BSDF')
        if b is None or not b.outputs[0].links: continue          # a material of its own (a label: an emission) stays as it is
        f = _finish(m.name)
        kind = next((k for k, names in p['kinds'].items() if m.name in names), 'painted')
        base = list(b.inputs['Base Color'].default_value[:3])
        glow = [c * b.inputs['Emission Strength'].default_value for c in b.inputs['Emission Color'].default_value[:3]]
        top = max(1.0, *glow); glow = [c / top for c in glow]                          # a .glb holds a glow up to 1; the strength above it is an extension the game does not read
        if not m.get('gd_tint'):
            base = [to_lin(to_gamma(c) * f['shade']) for c in base]
            glow = [c * f['glow'] for c in glow]                                       # an HDR colour: Unity keeps it linear
        shine = [0.0] * 3 if kind in ('rock', 'planet') else [p['shineMetal'] * min(1.0, c * p['shineOwn']) for c in base] if f['metal'] > .5 else [p['shinePaint']] * 3
        keep = 1.0 if kind == 'vein' else p['glow']
        g = nt.nodes.get('GD') or nt.nodes.new('ShaderNodeGroup'); g.name = 'GD'; g.node_tree = grp
        vals = dict(Base=(*base, 1), Glow=(*[c * keep for c in glow], 1), Shine=(*shine, 1), Glows=float(sum(glow) > 0), Stone=float(kind in ('rock', 'planet')), Glass=float(kind == 'glass'),
                    Planet=float(kind == 'planet'), Calm=0.0 if kind in ('planet', 'vein') else p['calm'], Chips=float(kind == 'painted'), Alpha=b.inputs['Alpha'].default_value)
        for k, v in vals.items(): g.inputs[k].default_value = v
        pic = _picture(m.name)
        if pic and 'GD pic' not in nt.nodes:
            lay = nt.nodes.new('ShaderNodeGroup'); lay.name = 'GD pic'; lay.node_tree = pic[1]; nt.links.new(lay.outputs[0], g.inputs['Pic'])
            g.inputs['PicOn'].default_value = 1.0; g.inputs['PicGain'].default_value = pic[0]['gain']; g.inputs['PicShine'].default_value = pic[0]['shine']; g.inputs['Panel'].default_value = float('cells' in pic[0])
        out = nt.nodes.get('GD out') or nt.nodes.new('ShaderNodeOutputMaterial'); out.name = 'GD out'; out.target = 'EEVEE'
        for o in nt.nodes:
            if o.type == 'OUTPUT_MATERIAL' and o.name != out.name: o.target = 'CYCLES'
        if not out.inputs[0].links: nt.links.new(g.outputs[0], out.inputs[0])
        out.is_active_output = True

def vein(color):
    """The vein materials as the game tints them for a mineral (Features/Mining/View/RockView.Veins at full glow): glow = the mineral's colour,
    the surface a dim copy; vein_hot a little whiter, vein_dark dimmer. colour = the mineral's '#rrggbb' from the game data (not a palette colour)."""
    c = raw(color); hot = [x + (1 - x) * .12 for x in c]
    for name, glow, surf in (('vein', c, [x * .06 for x in c]), ('vein_hot', hot, [x * .06 for x in hot]), ('vein_dark', [x * .35 for x in c], [x * .1 for x in c])):
        m = MATS.get(name)
        if m is None: continue
        b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = (*[to_lin(x) for x in surf], 1)
        b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = 1.0     # the game's HDR glow takes the hex as linear
        m['gd_tint'] = True

def studio(res=(480, 360)):
    """The set-up every check picture shares (the game's look, see above): EEVEE without shadows, ray tracing, AO, bloom or volumes, no lamp, a
    world of the space black (graded); view transform Standard. Then render() for each picture."""
    sc = bpy.context.scene; L = look()
    sc.render.engine = 'BLENDER_EEVEE'
    ee = sc.eevee
    for k, v in dict(use_shadows=False, use_raytracing=False, use_gtao=False, use_bloom=False, use_ssr=False, use_fast_gi=False,
                     use_volumetric_shadows=False, use_soft_shadows=False, taa_render_samples=16).items():
        if hasattr(ee, k): setattr(ee, k, v)
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.filter_size = 1.0
    vs = sc.view_settings
    vs.view_transform = 'Standard'; vs.look = 'None'; vs.exposure = 0; vs.gamma = 1
    w = bpy.data.worlds.new('w'); sc.world = w
    try: w.use_nodes = True
    except Exception: pass
    nt = w.node_tree; nt.nodes.clear()
    black = nt.nodes.new('ShaderNodeBackground'); black.inputs[0].default_value = (*L['space'], 1)
    nt.links.new(black.outputs[0], nt.nodes.new('ShaderNodeOutputWorld').inputs[0])
    unity_materials()

def mark_edges(me):
    """What edges.mark writes into a .glb, for the check pictures: the mesh cut into triangles, and at every corner how far (in units) the three
    sides of its triangle are, far away for a side that is no sharp edge. The game gets the same distance from its marks and the screen."""
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    n = len(me.polygons); at = np.empty(n * 3, np.int32); me.loops.foreach_get('vertex_index', at)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co)
    pos = co.reshape(-1, 3)[at]; tri = pos.reshape(n, 3, 3).astype(np.float64)
    out = np.full((n, 3, 4), 1e3, np.float32)
    area = np.linalg.norm(np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]), axis=1)
    on = edges.sharp(pos)
    for k in range(3):
        far = area / np.maximum(np.linalg.norm(tri[:, (k + 1) % 3] - tri[:, (k + 2) % 3], axis=1), 1e-9)
        out[on[:, k], :, k] = 0.0; out[on[:, k], k, k] = far[on[:, k]]
    names = [m.name.split('.')[0] if m else '' for m in me.materials]; slot = np.empty(n, np.int32); me.polygons.foreach_get('material_index', slot)
    cell, sides = np.zeros((n * 3, 3), np.float32), np.full((n * 3, 4), 99, np.float32)
    for k, name in enumerate(names):
        mine = np.repeat(slot == k, 3)
        if name in edges.CELLS and mine.any(): uv = edges.panels(pos[mine], edges.CELLS[name]); cell[mine, :2], sides[mine] = uv[:, :2], uv[:, 2:]
    if cell.any():
        me.attributes.new(CELL_NAME, 'FLOAT_VECTOR', 'CORNER').data.foreach_set('vector', cell.ravel())
        me.color_attributes.new(SIDES, 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', sides.ravel())
    kept = me.color_attributes.active_color_name
    me.color_attributes.new(EDGE_NAME, 'FLOAT_COLOR', 'CORNER').data.foreach_set('color', out.ravel())
    me.color_attributes.active_color_name = kept            # the baked AO stays the one a glTF export takes

def ready():
    """Give every mesh that will be drawn the game's baked AO, as kit.export bakes it: a library part once, alone (all its copies share it), a
    backdrop (a root marked ao_flat) plain white, the rest of what is shown as one group. Meshes that have the attribute already are left."""
    sc = bpy.context.scene
    todo = [o for o in sc.objects if o.type == 'MESH' and not o.hide_render and len(o.data.polygons) and AO_NAME not in o.data.color_attributes]
    if not todo: return
    lib = {me.name for me in MESHES.values()}
    def flat(o):
        while o is not None:
            if o.get('ao_flat'): return True
            o = o.parent
        return False
    parts, plain, rest = {}, [], []
    for o in todo:
        if flat(o): plain.append(o)
        elif o.data.name in lib: parts.setdefault(o.data.name, o)
        else: rest.append(o)
    if plain: bake_ao([plain], flat=True)
    if parts: bake_ao([[o] for o in parts.values()], shared=True)
    if rest: bake_ao([rest])

def render(path=None):
    """One check picture in the game's look: the AO baked where it is missing (ready), the sharp edges marked, the materials synced to GD_Model
    (unity_materials: a material changed since, such as a test paint, is picked up), then EEVEE. path: where to write it (else the scene's file path)."""
    sc = bpy.context.scene
    if path: sc.render.filepath = path
    ready()
    for me in {o.data for o in sc.objects if o.type == 'MESH' and not o.hide_render and len(o.data.polygons)}:
        if EDGE_NAME not in me.color_attributes: mark_edges(me)
    unity_materials()
    cam = sc.camera.data; frame = cam.view_frame(scene=sc)                              # how much a pixel covers: at depth 1, or everywhere (no perspective)
    size = max(v.y for v in frame) - min(v.y for v in frame); tall = sc.render.resolution_y * sc.render.resolution_percentage / 100
    per, flat = (0.0, size / tall) if cam.type == 'ORTHO' else (size / -frame[0].z / tall, 0.0)
    nodes = bpy.data.node_groups['GD_Model'].nodes
    nodes['GD pixel'].outputs[0].default_value, nodes['GD pixel flat'].outputs[0].default_value = per, flat
    bpy.ops.render.render(write_still=True)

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
    for i in range(n):   # an edge shorter than the inset (a narrow nose) turns round and folds the face: close it to a point
        j = (i + 1) % n
        e = Vector(pts[j]) - Vector(pts[i])
        if d > 0 and e.dot(Vector(out[j]) - Vector(out[i])) < 0:
            mid, e = (Vector(out[i]) + Vector(out[j])) / 2, e.normalized() * .002
            out[i], out[j] = tuple(mid - e), tuple(mid + e)
    return uncross(out) if d > 0 else out

def uncross(pts):
    """Where the two edges beside a short one cross each other (a narrow nose), its ends go to the crossing; the point count stays."""
    out, n = list(pts), len(pts)
    for i in range(n if n > 4 else 0):
        a, p, q, c = (Vector(out[(i + k) % n]) for k in (-1, 0, 1, 2))
        r, t = p - a, c - q
        den = r.x * t.y - r.y * t.x
        if abs(den) < 1e-9: continue
        u, v = ((q - a).x * t.y - (q - a).y * t.x) / den, ((q - a).x * r.y - (q - a).y * r.x) / den
        if 0 < u < 1 and 0 < v < 1:
            x, e = a + r * u, (q - p).normalized() * .002
            out[i], out[(i + 1) % n] = tuple(x + e), tuple(x - e)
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

def separate(bm, gap):
    """Faces that lie over each other in (almost) one plane flicker in the game: every one that overlaps another facing the same way is
    lifted until it stands `gap` clear of what is under it. The order stays: the outer one, in one plane the one drawn later. A face moves
    with its whole flat (the coplanar faces it shares edges with); its side walls stretch along. Pieces that share corners stay."""
    import numpy as np, zfight
    bm.faces.ensure_lookup_table(); bm.verts.index_update(); bm.normal_update()
    faces = [f for f in bm.faces if f.calc_area() > 1e-7]
    if len(faces) < 2 or not gap: return 0
    near = gap * 5                                                         # what is this near may be reached by a lifted face, so it is lifted on too
    N = np.array([tuple(f.normal) for f in faces], np.float32)
    P = [np.array([tuple(v.co) for v in f.verts]) for f in faces]
    lo, hi = np.array([p.min(0) for p in P]) - near, np.array([p.max(0) for p in P]) + near
    C = np.array([p.mean(0) for p in P])
    pairs = []
    for a in range(0, len(faces), 1000):
        i, j = np.nonzero(N[a:a + 1000] @ N.T > .9998); i += a
        k = i < j; i, j = i[k], j[k]
        k = np.all((lo[i] <= hi[j]) & (lo[j] <= hi[i]), 1); i, j = i[k], j[k]
        k = np.abs(np.einsum('ij,ij->i', C[j] - C[i], N[i])) < near * 1.5; pairs += zip(i[k].tolist(), j[k].tolist())
    if not pairs: return 0
    flat, at = {}, {f.index: k for k, f in enumerate(faces)}                  # face -> its flat's number
    for k, f in enumerate(faces):
        if k in flat: continue
        flat[k] = k; todo = [f]
        while todo:
            g = todo.pop()
            for e in g.edges:
                for h in e.link_faces:
                    q = at.get(h.index)
                    if q is not None and q not in flat and h.normal.dot(f.normal) > .99995: flat[q] = k; todo.append(h)
    tris = {}
    def cut(k):
        if k not in tris:
            from mathutils.geometry import tessellate_polygon
            vs = [v.co.copy() for v in faces[k].verts]
            tris[k] = [tuple(vs[q] for q in t) for t in tessellate_polygon([vs])]
        return tris[k]
    under = {}                                                             # flat -> {flat it overlaps: how far that one is over it}
    for i, j in pairs:
        a, b = flat[i], flat[j]
        if a == b or b in under.get(a, ()) or set(faces[i].verts) & set(faces[j].verts): continue
        n, found = faces[i].normal, None
        for ta in cut(i):
            for tb in cut(j):
                hit = zfight.overlap(ta, n, tb, near)
                if hit and hit[0] > 1e-6: found = hit[2]; break
            if found is not None: break
        if found is not None: under.setdefault(a, {})[b] = found; under.setdefault(b, {})[a] = -found
    lift, done = {}, set()
    def over(a, b):                                                        # is a over b?
        d = under[b][a]
        return d > 1e-6 or (abs(d) <= 1e-6 and faces[a].index > faces[b].index)
    def settle(a, path):
        if a in done: return lift.get(a, 0.0)
        up = 0.0
        for b, d in under[a].items():
            if b in path or not over(a, b): continue
            up = max(up, settle(b, path | {a}) + gap + d)                      # d: how far b is over a (negative: under it)
        done.add(a); lift[a] = up
        return up
    for a in sorted(under, key=lambda a: faces[a].index): settle(a, frozenset())
    move = {}
    for k, a in flat.items():
        up = lift.get(a, 0.0)
        if up > 1e-6:
            for v in faces[k].verts: move.setdefault(v, {})[a] = faces[a].normal * up     # once per flat; a corner of two lifted flats moves with both
    for v, by in move.items():
        for d in by.values(): v.co += d
    return sum(u > 1e-6 for u in lift.values())

class B:
    def __init__(s):
        s.v, s.f, s.m = [], [], []
        s.gap = .004     # cells: how far mesh() lifts a face over the one it lies on (separate()): the flight camera at full zoom needs .0029, a room .0011; 0 = leave them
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
        s.panels = None  # cells²: every face facing up at least this big is drawn as in flat(), without wrapping the code (big stations: art/stations.py); None = only flat() blocks
        s.flat_ok = []   # (first, end) face ranges drawn inside flat(): hull panels, every edge of theirs hard whatever its angle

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
    def flat(s):
        """Faces drawn in this block are flat panels (a lofted hull, plates): every edge of theirs is hard, so a panel meeting its neighbour at less
        than SMOOTH degrees never shades smooth into it and shows two colours (card shading-normals). Tanks and domes stay outside it."""
        a = len(s.f)
        try: yield
        finally: s.flat_ok.append((a, len(s.f)))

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
        separate(bm, s.gap)
        flat = bm.faces.layers.int.new('flat') if s.flat_ok or s.panels else None
        for a, e in s.flat_ok:
            for i in range(a, e): bm.faces[i][flat] = 1
        if s.panels:
            for f in bm.faces:
                if f.normal.z > .45 and f.calc_area() >= s.panels: f[flat] = 1
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)   # welded, so smooth faces share their normals
        loose = [v for v in bm.verts if not v.link_faces]           # points of faces left out (a ball's far side)
        if loose: bmesh.ops.delete(bm, geom=loose, context='VERTS')
        bm.to_mesh(me); bm.free()
        shade(me, s.smooth)
        fa = me.attributes.get('flat')
        if fa:                                                       # flat() panels: their edges hard (after shade, which sets the rest by angle)
            sharp = me.attributes.get('sharp_edge') or me.attributes.new('sharp_edge', 'BOOLEAN', 'EDGE')
            for p in me.polygons:
                if fa.data[p.index].value:
                    for l in p.loop_indices: sharp.data[me.loops[l].edge_index].value = True
            # 'flat' stays on the mesh: bake_ao gives those faces one AO value each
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
