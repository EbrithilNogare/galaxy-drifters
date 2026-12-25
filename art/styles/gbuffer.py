"""Style lab, step 1: one new test scene (ships, station, rocks, planet) rendered into G-buffers.

blender -b --factory-startup -P art/styles/gbuffer.py -- <out_dir> [set:view ...]

Sets: hard (full detail), soft (rounded, lumpy), low (faceted), flat (squashed, seen straight down). Views: wide, close.
Each pair writes <set>_<view>.exr (material, AO, edges, object position, normal, depth), <set>_<view>_sun.exr (the key
light with cast shadows) and <set>_<view>.json (screen anchors for effects). art/styles/looks.py shades them."""
import bpy, bmesh, json, math, random, sys
from mathutils import Vector, Matrix, Euler, noise
from bpy_extras.object_utils import world_to_camera_view

SLOTS = ('none hull hull2 accent dark metal glass glow lamp hazard container ehull eaccent station sdark solar rock ore '
         'planet decal gold window eglow').split()
GROUPS = dict(hero=1, enemy=2, station=3, rock=4, pebble=5, planet=6)
KEY = Vector((-0.55, 0.50, 0.66)).normalized()

mats = {}
SET = 'hard'
GROUP = 1
root = None
anchors = {}


# ---------------------------------------------------------------- G-buffer materials
def gmat(slot):
    if slot in mats:
        return mats[slot]
    m = bpy.data.materials.new(slot)
    m.use_nodes = True
    m.pass_index = SLOTS.index(slot)
    nt = m.node_tree
    nt.nodes.clear()
    N = nt.nodes.new
    L = nt.links.new

    def aov(name, src=None, value=None):
        a = N('ShaderNodeOutputAOV')
        a.aov_name = name
        sock = 'Value' if name in ('one', 'ao', 'cav', 'edge') else 'Color'
        if src is not None:
            L(src, a.inputs[sock])
        else:
            a.inputs[sock].default_value = value

    aov('one', value=1.0)
    ao = N('ShaderNodeAmbientOcclusion')
    ao.samples = 24
    ao.inputs['Distance'].default_value = 1.6
    aov('ao', ao.outputs['AO'])
    cav = N('ShaderNodeAmbientOcclusion')
    cav.samples = 12
    cav.inputs['Distance'].default_value = 0.28
    aov('cav', cav.outputs['AO'])
    bev = N('ShaderNodeBevel')
    bev.samples = 8
    bev.inputs['Radius'].default_value = 0.11
    geo = N('ShaderNodeNewGeometry')
    aov('nrm', bev.outputs['Normal'])
    dot = N('ShaderNodeVectorMath')
    dot.operation = 'DOT_PRODUCT'
    L(bev.outputs['Normal'], dot.inputs[0])
    L(geo.outputs['Normal'], dot.inputs[1])
    sub = N('ShaderNodeMath')
    sub.operation = 'SUBTRACT'
    sub.inputs[0].default_value = 1.0
    L(dot.outputs['Value'], sub.inputs[1])
    mul = N('ShaderNodeMath')
    mul.operation = 'MULTIPLY'
    mul.inputs[1].default_value = 9.0
    mul.use_clamp = True
    L(sub.outputs[0], mul.inputs[0])
    aov('edge', mul.outputs[0])
    tc = N('ShaderNodeTexCoord')
    # position in the frame of the group (ship space), so painted detail turns with the ship
    mp = N('ShaderNodeTexCoord')
    mp.object = root
    aov('opos', mp.outputs['Object'])
    # a black surface: a closure that is there (so the index passes are written) and adds no light
    em = N('ShaderNodeBsdfDiffuse')
    em.inputs['Color'].default_value = (0, 0, 0, 1)
    out = N('ShaderNodeOutputMaterial')
    L(em.outputs[0], out.inputs['Surface'])
    mats[slot] = m
    return m


def new_group(name, loc=(0, 0, 0), angle=0.0, group=None):
    """An empty that owns the next objects; painted detail is measured in its space."""
    global root, GROUP, mats
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    root.location = loc
    root.rotation_euler = (0, 0, angle)
    GROUP = GROUPS[group or name]
    mats = {}
    return root


def finish(ob, slot, bevel=0.0, seg=2, smooth=True):
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = root
    ob.pass_index = GROUP
    ob.data.materials.clear()
    ob.data.materials.append(gmat(slot))
    if SET == 'low':
        bevel, smooth = 0.0, False
    elif SET == 'soft':
        bevel, seg = max(bevel * 3.2, 0.14), 4
    elif SET == 'flat':
        bevel, smooth = 0.0, False
    for p in ob.data.polygons:
        p.use_smooth = smooth
    if smooth and SET != 'soft':
        ob.data.set_sharp_from_angle(angle=math.radians(34))
    if bevel > 0:
        md = ob.modifiers.new('bevel', 'BEVEL')
        md.width = bevel
        md.segments = seg
        md.limit_method = 'ANGLE'
        md.angle_limit = math.radians(34)
        md.use_clamp_overlap = True
    if SET == 'soft' and GROUP != 6:
        rm = ob.modifiers.new('remesh', 'REMESH')
        rm.mode = 'VOXEL'
        rm.voxel_size = 0.055 if max(ob.dimensions.x, ob.dimensions.y) < 6 else 0.1
        rm.use_smooth_shade = True
        sm = ob.modifiers.new('smooth', 'SMOOTH')
        sm.factor, sm.iterations = 0.6, 4
        tex = bpy.data.textures.get('lumps') or bpy.data.textures.new('lumps', 'CLOUDS')
        tex.noise_scale = 0.55
        d = ob.modifiers.new('lumps', 'DISPLACE')
        d.texture = tex
        d.strength = 0.055
        d.mid_level = 0.5
        d.texture_coords = 'GLOBAL'
    return ob


def mesh(name, verts, faces):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.validate()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    me.update()
    return me


def slab(pts, z0, z1, slot, top=1.0, bevel=0.07, shift=(0, 0), seg=2):
    """A plate: a top-view outline from z0 to z1, the top drawn in by `top`."""
    n = len(pts)
    cx = sum(p[0] for p in pts) / n
    cy = sum(p[1] for p in pts) / n
    v = [(x, y, z0) for x, y in pts]
    if isinstance(top, (tuple, list)):
        tx, ty = top
    else:
        tx = ty = top
    v += [(cx + (x - cx) * tx + shift[0], cy + (y - cy) * ty + shift[1], z1) for x, y in pts]
    f = [list(range(n))[::-1], list(range(n, 2 * n))]
    f += [[i, (i + 1) % n, (i + 1) % n + n, i + n] for i in range(n)]
    ob = bpy.data.objects.new('slab', mesh('slab', v, f))
    return finish(ob, slot, bevel, seg)


def mir(half):
    """Outline from its upper half (nose to tail), mirrored over the x axis."""
    return list(half) + [(x, -y) for x, y in reversed(half)]


def box(x, y, z, sx, sy, sz, slot, bevel=0.05, rz=0.0, top=1.0):
    c, s = math.cos(rz), math.sin(rz)
    pts = [(x + c * dx - s * dy, y + s * dx + c * dy) for dx, dy in
           ((-sx / 2, -sy / 2), (sx / 2, -sy / 2), (sx / 2, sy / 2), (-sx / 2, sy / 2))]
    return slab(pts, z, z + sz, slot, top=top, bevel=bevel)


def cyl(p0, p1, r, slot, n=16, r1=None, bevel=0.035, caps=True):
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    q = d.normalized().to_track_quat('Z', 'Y')
    r1 = r if r1 is None else r1
    n = max(6, n // 2) if SET == 'low' else n
    v = []
    for i in range(n):
        a = 2 * math.pi * i / n
        v.append(p0 + q @ Vector((math.cos(a) * r, math.sin(a) * r, 0)))
    for i in range(n):
        a = 2 * math.pi * i / n
        v.append(p1 + q @ Vector((math.cos(a) * r1, math.sin(a) * r1, 0)))
    f = [[i, (i + 1) % n, (i + 1) % n + n, i + n] for i in range(n)]
    if caps:
        f += [list(range(n))[::-1], list(range(n, 2 * n))]
    ob = bpy.data.objects.new('cyl', mesh('cyl', v, f))
    return finish(ob, slot, bevel)


def ring(center, r, tube, slot, axis=(0, 0, 1), n=32, m=8):
    q = Vector(axis).normalized().to_track_quat('Z', 'Y')
    if SET == 'low':
        n, m = 10, 4
    v, f = [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        for j in range(m):
            b = 2 * math.pi * j / m
            rr = r + tube * math.cos(b)
            v.append(Vector(center) + q @ Vector((rr * math.cos(a), rr * math.sin(a), tube * math.sin(b))))
    for i in range(n):
        for j in range(m):
            f.append([i * m + j, ((i + 1) % n) * m + j, ((i + 1) % n) * m + (j + 1) % m, i * m + (j + 1) % m])
    ob = bpy.data.objects.new('ring', mesh('ring', v, f))
    return finish(ob, slot, 0.0)


def ball(center, scale, slot, sub=4, smooth=True):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2 if SET == 'low' else sub, radius=1.0)
    bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    me = bpy.data.meshes.new('ball')
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new('ball', me)
    return finish(ob, slot, 0.0, smooth=smooth)


def text(s, x, y, z, size, slot='decal', rz=0.0):
    if SET in ('soft', 'low'):
        return
    cu = bpy.data.curves.new('t', 'FONT')
    cu.body = s
    cu.size = size
    cu.align_x = 'CENTER'
    cu.align_y = 'CENTER'
    cu.extrude = 0.012
    cu.offset = size * 0.018
    ob = bpy.data.objects.new('text', cu)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = (x, y, z)
    ob.rotation_euler = (0, 0, rz)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    me.transform(Matrix.Translation((x, y, z)) @ Matrix.Rotation(rz, 4, 'Z'))
    bpy.data.objects.remove(ob)
    finish(bpy.data.objects.new('decal', me), slot, 0.0, smooth=False)


def vents(x, y, z, count, length, slot='dark', step=0.2):
    for i in range(count):
        box(x - i * step, y, z, step * 0.55, length, 0.07, slot, bevel=0.015)


def plates(rects, z, slot, h=0.055):
    """Thin raised plates with gaps between them: the gaps read as panel lines."""
    for x0, y0, x1, y1 in rects:
        slab([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], z - 0.01, z + h, slot, top=0.97, bevel=0.018, seg=1)


def anchor(name, p):
    anchors.setdefault(name, []).append(root.matrix_basis @ Vector(p))


# ---------------------------------------------------------------- the things
def hero():
    new_group('hero', (-3.6, -0.9, 0), math.radians(24))
    fine = SET in ('hard', 'flat')
    lower = mir([(4.7, 0.55), (3.7, 1.25), (1.4, 1.55), (-1.4, 1.9), (-3.6, 1.62), (-4.5, 0.95)])
    slab(lower, -0.35, 0.15, 'dark', top=1.06, bevel=0.1)
    slab(lower, 0.15, 0.78, 'hull', top=0.86, bevel=0.13)
    deck = mir([(3.0, 0.62), (1.9, 1.02), (-0.2, 1.12), (-2.9, 1.22), (-3.7, 0.72)])
    slab(deck, 0.74, 1.28, 'hull2', top=0.87, bevel=0.1)
    # cockpit: collar, glass, frames
    slab(mir([(4.35, 0.36), (3.55, 0.82), (2.0, 0.72), (1.75, 0.35)]), 0.72, 1.02, 'accent', top=0.92, bevel=0.07)
    ball((2.95, 0, 1.0), (0.95, 0.55, 0.55), 'glass')
    ring((2.95, 0, 1.03), 0.6, 0.05, 'metal', axis=(0.08, 0, 1))
    for dx in (-0.25, 0.3):
        ring((2.95 + dx, 0, 1.0), 0.53 - abs(dx) * 0.18, 0.035, 'metal', axis=(1, 0, 0), n=24, m=6)
    # mining jaws
    for s in (-1, 1):
        slab([(3.4, s * 0.95), (5.9, s * 1.05), (6.75, s * 0.62), (6.55, s * 1.42), (5.6, s * 1.68), (3.2, s * 1.55)],
             -0.05, 0.45, 'accent', top=0.9, bevel=0.09)
        box(4.7, s * 1.33, 0.45, 1.5, 0.3, 0.13, 'hull2')
        cyl((5.75, s * 0.98, 0.2), (5.75, s * 0.5, 0.2), 0.13, 'metal', n=10)
        ball((6.55, s * 0.98, 0.42), (0.09, 0.09, 0.09), 'lamp', sub=2)
        anchor('lamp', (6.55, s * 0.98, 0.5))
    for i in range(3):
        ring((4.95 + i * 0.3, 0, 0.3), 0.36 - i * 0.05, 0.07, 'gold', axis=(1, 0, 0))
    cyl((4.4, 0, 0.3), (5.75, 0, 0.3), 0.15, 'dark', n=12)
    ball((5.8, 0, 0.3), (0.19, 0.19, 0.19), 'glow', sub=3)
    anchor('collector', (5.85, 0, 0.3))
    # engines
    for s in (-1, 1):
        y = s * 3.15
        pod = [(1.15, y - 0.32), (1.15, y + 0.32), (0.35, y + 0.8), (-3.5, y + 0.84), (-4.4, y + 0.58),
               (-4.4, y - 0.58), (-3.5, y - 0.84), (0.35, y - 0.8)]
        slab(pod, -0.3, 0.2, 'dark', top=1.05, bevel=0.1)
        slab(pod, 0.2, 0.72, 'accent', top=0.8, bevel=0.14)
        slab([(0.2, y - 0.42), (0.2, y + 0.42), (-2.0, y + 0.46), (-2.0, y - 0.46)], 0.7, 0.92, 'hull', top=0.9)
        cyl((0.9, y, 0.22), (1.3, y, 0.22), 0.36, 'metal')
        cyl((1.22, y, 0.22), (1.31, y, 0.22), 0.25, 'dark')
        cyl((-4.3, y, 0.15), (-5.15, y, 0.15), 0.52, 'dark', r1=0.64)
        ring((-4.55, y, 0.15), 0.58, 0.085, 'metal', axis=(1, 0, 0))
        ring((-5.12, y, 0.15), 0.62, 0.05, 'gold', axis=(1, 0, 0))
        cyl((-5.14, y, 0.15), (-5.17, y, 0.15), 0.48, 'glow', bevel=0)
        anchor('engine', (-5.25, y, 0.15))
        anchor('engine_dir', (-6.25, y, 0.15))
        vents(-2.35, y, 0.71, 5, 0.85, 'dark', 0.26)
        for k in range(2):
            cyl((0.02 - k * 2.0, y, 0.9), (0.02 - k * 2.0, y, 0.99), 0.17, 'metal', n=14)
        box(-3.85, y, 0.66, 0.5, 0.7, 0.16, 'dark')
        ball((0.35, y + s * 0.62, 0.72), (0.08, 0.08, 0.08), 'lamp', sub=2)
        anchor('lamp', (0.35, y + s * 0.62, 0.8))
        # wing strut with a hazard edge
        wing = [(-0.4, s * 1.55), (-1.6, s * 2.55), (-3.3, s * 2.55), (-2.9, s * 1.55)]
        slab(wing, 0.0, 0.36, 'hull', top=0.94, bevel=0.07)
        slab([(-0.55, s * 1.7), (-1.55, s * 2.42), (-1.88, s * 2.42), (-0.88, s * 1.7)], 0.35, 0.4, 'hazard', bevel=0.008)
        cyl((-2.5, s * 1.4, 0.45), (-2.5, s * 2.6, 0.45), 0.09, 'metal', n=8)
        cyl((-2.9, s * 1.4, 0.4), (-2.9, s * 2.6, 0.4), 0.06, 'dark', n=8)
        # side pipes and RCS blocks
        cyl((1.3, s * 1.66, 0.12), (-2.7, s * 1.9, 0.12), 0.11, 'metal', n=10)
        for k in range(3):
            box(0.55 - k * 1.1, s * (1.7 + 0.07 * k), -0.02, 0.28, 0.3, 0.34, 'dark')
        if fine:
            plates([(-0.05, s * 0.98 - 0.22, 1.05, s * 0.98 + 0.22) , (1.15, s * 0.95 - 0.18, 2.05, s * 0.95 + 0.18)],
                   0.79, 'hull')
    # spine: cargo containers
    for i, x in enumerate((-0.75, -1.78, -2.81)):
        for s in (-1, 1):
            slot = 'container' if (i + (s > 0)) % 3 else 'accent'
            box(x, s * 0.45, 1.27, 0.9, 0.72, 0.46, slot, bevel=0.05)
            for k in range(4):
                box(x - 0.3 + k * 0.2, s * 0.45, 1.72, 0.07, 0.62, 0.035, slot, bevel=0.008)
        box(x, 0, 1.27, 0.14, 1.72, 0.56, 'dark', bevel=0.03)
    # turret
    cyl((0.62, 0, 1.25), (0.62, 0, 1.46), 0.62, 'dark', n=8)
    ring((0.62, 0, 1.46), 0.48, 0.06, 'metal')
    a = math.radians(-38)
    c, s_ = math.cos(a), math.sin(a)

    def tr(x, y, z):
        return (0.62 + c * x - s_ * y, s_ * x + c * y, z)
    slab([tr(x, y, 0)[:2] for x, y in ((0.5, -0.24), (0.5, 0.24), (-0.3, 0.38), (-0.5, 0.2), (-0.5, -0.2), (-0.3, -0.38))],
         1.45, 1.87, 'hull', top=0.78, bevel=0.07)
    for s in (-1, 1):
        cyl(tr(0.3, s * 0.15, 1.65), tr(1.55, s * 0.15, 1.65), 0.075, 'metal', n=10)
        cyl(tr(1.4, s * 0.15, 1.65), tr(1.68, s * 0.15, 1.65), 0.105, 'dark', n=10)
    anchor('muzzle', tr(1.72, 0.0, 1.65))
    # tail: radiators, mast, dish
    for k in range(5):
        box(-3.85 - k * 0.19, 0, 0.6, 0.07, 1.6 - k * 0.08, 0.5, 'metal', bevel=0.012)
    box(-4.2, 0, 0.55, 1.0, 1.75, 0.1, 'dark')
    cyl((-3.3, 0.55, 1.2), (-3.5, 0.75, 2.1), 0.035, 'metal', n=6)
    cyl((-3.35, -0.62, 1.2), (-3.35, -0.62, 1.55), 0.06, 'metal', n=8)
    cyl((-3.35, -0.62, 1.55), (-3.24, -0.66, 1.66), 0.1, 'gold', r1=0.46, n=20)
    anchor('lamp', (-3.5, 0.75, 2.15))
    ball((-3.5, 0.75, 2.12), (0.07, 0.07, 0.07), 'lamp', sub=2)
    if fine:
        plates([(1.25, -0.5, 1.75, 0.5), (-0.28, -0.98, 0.0, 0.98)], 1.27, 'hull')
        plates([(1.85, -0.34, 2.15, 0.34)], 1.28, 'dark')
        text('07', 1.52, 0.0, 1.335, 0.5, 'dark', math.radians(-90))
        text('DRIFTER', -1.0, 3.15, 0.93, 0.36, 'dark')
        text('DRIFTER', -1.0, -3.15, 0.93, 0.36, 'dark')
        for s in (-1, 1):
            for k in range(3):
                slab([(2.55 - k * 0.28, s * 1.08), (2.42 - k * 0.28, s * 1.08), (2.22 - k * 0.28, s * 1.3),
                      (2.35 - k * 0.28, s * 1.3)], 0.76, 0.805, 'hazard', bevel=0)


def enemy():
    new_group('enemy', (8.9, 5.6, 0), math.radians(212))
    body = mir([(4.2, 0.12), (1.6, 0.75), (-0.6, 0.95), (-2.2, 0.7), (-2.5, 0.35)])
    slab(body, -0.2, 0.25, 'dark', top=1.05, bevel=0.08)
    slab(body, 0.25, 0.78, 'ehull', top=0.7, bevel=0.1)
    slab(mir([(2.4, 0.16), (0.4, 0.42), (-1.5, 0.38)]), 0.74, 1.08, 'eaccent', top=0.6, bevel=0.06)
    ball((0.9, 0, 0.9), (0.7, 0.22, 0.22), 'glass')
    for s in (-1, 1):
        blade = [(-0.3, s * 0.8), (1.2, s * 2.0), (3.6, s * 2.45), (1.0, s * 2.75), (-1.7, s * 2.45), (-2.3, s * 0.7)]
        slab(blade, -0.02, 0.3, 'ehull', top=0.9, bevel=0.07)
        slab([(1.3, s * 2.15), (3.1, s * 2.43), (0.9, s * 2.55), (-1.0, s * 2.35)], 0.29, 0.36, 'eaccent', bevel=0.015)
        slab([(-0.4, s * 1.15), (0.6, s * 1.85), (-1.3, s * 1.95), (-1.6, s * 1.05)], 0.3, 0.48, 'dark', top=0.85)
        cyl((-0.2, s * 2.5, 0.24), (2.1, s * 2.5, 0.24), 0.1, 'metal', n=8)
        anchor('egun', (2.25, s * 2.5, 0.24))
        cyl((-1.8, s * 0.55, 0.22), (-2.9, s * 0.55, 0.22), 0.3, 'dark', r1=0.36)
        cyl((-2.9, s * 0.55, 0.22), (-2.93, s * 0.55, 0.22), 0.27, 'eglow', bevel=0)
        anchor('eengine', (-3.0, s * 0.55, 0.22))
        anchor('eengine_dir', (-4.0, s * 0.55, 0.22))
        vents(-0.6, s * 0.55, 0.62, 4, 0.34, 'dark', 0.22)
        box(1.5, s * 0.38, 0.62, 0.7, 0.1, 0.1, 'eglow', bevel=0.02)
    text('X-13', -1.2, 0, 1.1, 0.34, 'decal', math.radians(90))


def station():
    new_group('station', (-13.6, 7.4, -1.2), math.radians(8))
    hexa = [(math.cos(math.pi / 3 * i) * 3.7, math.sin(math.pi / 3 * i) * 3.7) for i in range(6)]
    slab(hexa, -1.2, 0.0, 'sdark', top=1.04, bevel=0.16)
    slab(hexa, 0.0, 0.75, 'station', top=0.88, bevel=0.14)
    slab([(x * 0.55, y * 0.55) for x, y in hexa], 0.7, 1.35, 'sdark', top=0.9, bevel=0.1)
    slab([(x * 0.34, y * 0.34) for x, y in hexa], 1.3, 1.8, 'accent', top=0.85, bevel=0.08)
    ball((0, 0, 1.8), (0.75, 0.75, 0.42), 'glass')
    ring((0, 0, 1.82), 0.78, 0.07, 'metal')
    for i in range(6):
        a = math.pi / 3 * i + math.pi / 6
        for k in (-0.62, 0.0, 0.62):
            x, y = math.cos(a) * 2.55 - math.sin(a) * k, math.sin(a) * 2.55 + math.cos(a) * k
            box(x, y, 0.73, 0.2, 0.36, 0.06, 'window', bevel=0.01, rz=a)
        box(math.cos(a) * 1.65, math.sin(a) * 1.65, 0.75, 0.9, 0.55, 0.28, 'station', rz=a)
    # docking arm
    for s in (-1, 1):
        cyl((3.0, s * 0.45, 0.2), (7.6, s * 0.45, 0.2), 0.14, 'metal', n=8)
    for k in range(6):
        cyl((3.5 + k * 0.75, -0.45, 0.2), (3.5 + k * 0.75 + 0.55, 0.45, 0.2), 0.06, 'metal', n=6)
    box(7.9, 0, -0.1, 1.1, 1.7, 0.6, 'station', bevel=0.12)
    box(7.9, 0, 0.5, 0.7, 1.2, 0.1, 'hazard', bevel=0.02)
    anchor('lamp', (8.45, 0.8, 0.6))
    anchor('lamp', (8.45, -0.8, 0.6))
    for s in (-1, 1):
        cyl((0, s * 3.0, 0.2), (0, s * 7.2, 0.2), 0.16, 'metal', n=8)
        for k in range(3):
            y = s * (3.9 + k * 1.18)
            for sx in (-1, 1):
                box(sx * 1.55, y, 0.12, 2.6, 1.0, 0.1, 'metal', bevel=0.02)
                for c in range(5):
                    box(sx * (0.55 + c * 0.5), y, 0.2, 0.44, 0.86, 0.05, 'solar', bevel=0.008)


def rock(pos, r, seed, sub, group='rock', ore=0):
    new_group('rock', pos, seed * 0.7, group)
    rnd = random.Random(seed)
    bm = bmesh.new()
    s = {'low': max(2, sub - 3), 'flat': max(2, sub - 3)}.get(SET, sub)
    bmesh.ops.create_icosphere(bm, subdivisions=s, radius=1.0)
    off = Vector((seed * 7.3, seed * 1.9, seed * 4.1))
    craters = [(Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(0.1, 1))).normalized(),
                rnd.uniform(0.22, 0.5)) for _ in range(5)]
    cuts = [(Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized(), rnd.uniform(0.66, 0.92))
            for _ in range(9)]

    def shape(d):
        k = 1.0 + 0.28 * noise.noise(d * 1.3 + off) + 0.12 * noise.noise(d * 3.1 + off) + 0.05 * noise.noise(d * 7.7 + off)
        for n_, h in cuts:
            dp = d.dot(n_)
            if dp > 0:
                k = min(k, h * 1.12 / max(dp, 1e-3))
        for c, cr in craters:
            t = (d - c).length / cr
            if t < 1.25:
                k += -0.11 * max(0, 1 - t * t) + 0.045 * math.exp(-((t - 1.0) / 0.13) ** 2)
        return k
    for v in bm.verts:
        d = v.co.normalized()
        v.co = d * shape(d) * r
        v.co.z *= 0.82
    me = bpy.data.meshes.new('rock')
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new('rock', me)
    finish(ob, 'rock', 0.0, smooth=(SET == 'soft'))
    if SET == 'hard':
        ob.data.set_sharp_from_angle(angle=math.radians(24))
        for p in ob.data.polygons:
            p.use_smooth = True
    for i in range(ore):
        d = Vector((rnd.uniform(-1, 0.5), rnd.uniform(-0.6, 0.9), rnd.uniform(0.35, 1))).normalized()
        base = d * shape(d) * r * 0.9
        base.z *= 0.82
        for k in range(4):
            ax = (d + Vector((rnd.uniform(-.6, .6), rnd.uniform(-.6, .6), rnd.uniform(-.3, .5)))).normalized()
            L_ = r * rnd.uniform(0.18, 0.36) * (1 if k else 1.35)
            w = r * rnd.uniform(0.045, 0.085)
            st = base + Vector((rnd.uniform(-.25, .25), rnd.uniform(-.25, .25), 0))
            cyl(st, st + ax * L_, w, 'ore', n=6, bevel=0.02)
            cyl(st + ax * L_, st + ax * (L_ + w * 1.7), w, 'ore', n=6, r1=0.004, bevel=0)
        anchor('ore', base + d * r * 0.3)
    return ob


def planet():
    new_group('planet', (-22.0, -18.5, -27.0) if SET == 'flat' else (-15.5, -15.0, -27.0), math.radians(20))
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=5 if SET == 'low' else 7, radius=15.5)
    me = bpy.data.meshes.new('planet')
    bm.to_mesh(me)
    bm.free()
    finish(bpy.data.objects.new('planet', me), 'planet', 0.0, smooth=(SET != 'low'))


def things():
    hero()
    enemy()
    station()
    rock((9.6, -3.9, -0.4), 3.6, 3, 6, ore=4)
    anchor('hit', (1.95, 2.05, 1.5))
    for pos, r, seed in (((3.2, -8.3, -1.0), 0.95, 11), ((15.2, 0.6, -2.5), 1.3, 5), ((13.4, -8.2, 0.0), 0.7, 8),
                         ((0.6, 7.9, -4.0), 1.1, 13), ((5.4, -5.6, 0.2), 0.42, 17), ((5.0, -2.1, 0.4), 0.25, 19),
                         ((-12.8, -3.2, -5.0), 1.6, 23), ((17.0, 8.6, -6.0), 2.2, 29), ((4.3, -4.4, 0.6), 0.16, 31)):
        rock(pos, r, seed, 4, 'pebble')
    planet()


# ---------------------------------------------------------------- camera, light, passes
def setup(view):
    sc = bpy.context.scene
    cam = bpy.data.cameras.new('cam')
    cam.lens = 55
    cam.sensor_width = 36
    co = bpy.data.objects.new('cam', cam)
    sc.collection.objects.link(co)
    sc.camera = co
    tilt = math.radians(0 if SET == 'flat' else 25)
    target = Vector((0.3, 0.35 if SET == 'flat' else -0.2, 0)) if view == 'wide' else Vector((-2.9, -0.55, 0.3))
    dist = 52.0 if view == 'wide' else 23.0
    co.location = target + Vector((0, -math.sin(tilt), math.cos(tilt))) * dist
    co.rotation_euler = (tilt, 0, 0)
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.use_denoising = False
    sc.cycles.use_adaptive_sampling = False
    sc.cycles.max_bounces = 0
    sc.cycles.filter_width = 0.6
    sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y = (2400, 1350) if view == 'wide' else (1800, 1350)
    sc.render.use_persistent_data = False
    w = bpy.data.worlds.new('w')
    w.use_nodes = True
    w.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.0
    sc.world = w
    vl = sc.view_layers[0]
    vl.use_pass_z = True
    vl.use_pass_normal = True
    vl.use_pass_position = True
    vl.use_pass_object_index = True
    vl.use_pass_material_index = True
    for name, kind in (('ao', 'VALUE'), ('cav', 'VALUE'), ('edge', 'VALUE'), ('opos', 'COLOR'),
                       ('one', 'VALUE'), ('nrm', 'COLOR')):
        a = vl.aovs.add()
        a.name, a.type = name, kind
    im = sc.render.image_settings
    if hasattr(im, 'media_type'):
        im.media_type = 'MULTI_LAYER_IMAGE'
    im.file_format = 'OPEN_EXR_MULTILAYER'
    im.color_depth = '32'
    im.exr_codec = 'ZIP'


def render(out, name, view):
    sc = bpy.context.scene
    vl = sc.view_layers[0]
    sc.cycles.samples = 1
    sc.cycles.filter_width = 0.01
    sc.render.filepath = f'{out}/{name}.exr'
    bpy.ops.render.render(write_still=True)
    # the key light with cast shadows: what a shadow map gives the game
    m = bpy.data.materials.new('white')
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    d = nt.nodes.new('ShaderNodeBsdfDiffuse')
    d.inputs['Color'].default_value = (1, 1, 1, 1)
    o = nt.nodes.new('ShaderNodeOutputMaterial')
    nt.links.new(d.outputs[0], o.inputs['Surface'])
    vl.material_override = m
    sun = bpy.data.lights.new('sun', 'SUN')
    sun.energy = math.pi
    sun.angle = math.radians(2.5)
    so = bpy.data.objects.new('sun', sun)
    sc.collection.objects.link(so)
    so.rotation_euler = KEY.to_track_quat('Z', 'Y').to_euler()
    for a in list(vl.aovs):
        vl.aovs.remove(a)
    sc.cycles.samples = 9
    sc.cycles.filter_width = 0.9
    sc.render.filepath = f'{out}/{name}_sun.exr'
    bpy.ops.render.render(write_still=True)


def dump(out, name):
    sc = bpy.context.scene
    bpy.context.view_layer.update()
    data = {}
    for k, pts in anchors.items():
        data[k] = []
        for p in pts:
            c = world_to_camera_view(sc, sc.camera, p)
            data[k].append([c.x, 1 - c.y, c.z])
    cam = sc.camera
    data['campos'] = list(cam.location)
    data['key'] = list(KEY)
    json.dump(data, open(f'{out}/{name}.json', 'w'))


def main():
    global SET
    args = sys.argv[sys.argv.index('--') + 1:]
    out = args[0]
    jobs = args[1:] or [f'{s}:{v}' for s in ('hard', 'soft', 'low', 'flat') for v in ('wide', 'close')]
    for job in jobs:
        SET, view = job.split(':')
        bpy.ops.wm.read_factory_settings(use_empty=True)
        anchors.clear()
        things()
        bpy.context.view_layer.update()
        setup(view)
        dump(out, f'{SET}_{view}')
        render(out, f'{SET}_{view}', view)
        print('DONE', job, flush=True)


main()
