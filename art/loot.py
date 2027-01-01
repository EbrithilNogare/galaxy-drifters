# Loot: wrecks (cut by code from any model), salvage, alien drops (docs/design/11-models.md -> Loot). 1 unit = 1 grid cell.
import math, random
import bpy, bmesh
from mathutils import Vector, Matrix
import kit
from shipkit import hexagon
from catalog import draw, register

DEAD = {'window': 'metal_black', 'window_cool': 'metal_black', 'glass': 'glass_dark', 'screen': 'metal_black',
        'engine_glow': 'metal_black', 'laser_glow': 'metal_black', 'lamp': 'metal_black', 'lamp_y': 'metal_black',
        'lamp_r': 'metal_black', 'lamp_g': 'metal_black', 'lamp_b': 'metal_black'}

def burnt(name):
    """What a material becomes on a wreck: paint burns to `wreck`, lights die, metal stays."""
    if name.startswith('paint_') or name.startswith('hush_') or name[:-2] in ('krett', 'wenna', 'oolm', 'tesk'): return 'wreck'
    if name.endswith('_glow'): return 'metal_black'
    return DEAD.get(name, name)

def merged(objs):
    """One bmesh of everything drawn in objs (library-part copies included), in world space, materials as names."""
    bm, names = bmesh.new(), []
    bpy.context.view_layer.update()
    for root in objs:
        for o in [root] + list(root.children_recursive):
            if o.type != 'MESH': continue
            me = o.data.copy(); me.transform(o.matrix_world)
            base = len(names); names += [m.name for m in me.materials]
            for p in me.polygons: p.material_index += base
            bm.from_mesh(me); bpy.data.meshes.remove(me)
    return bm, names

def pieces(objs, cuts, seed):
    """Cut objs by `cuts` vertical planes through the middle (random angles): up to 2^cuts chunks.
    -> [(bmesh, material names, cut face indices, centre)]"""
    rnd = random.Random(seed)
    bm, names = merged(objs)
    ctr = sum((v.co for v in bm.verts), Vector()) / max(1, len(bm.verts))
    planes = []
    for k in range(cuts):
        a = rnd.uniform(0, math.pi) + k * math.pi / cuts
        planes.append((ctr + Vector((rnd.uniform(-.15, .15), rnd.uniform(-.15, .15), 0)) * 3, Vector((math.cos(a), math.sin(a), rnd.uniform(-.25, .25)))))
    out = []
    for sides in range(2 ** cuts):
        p = bm.copy(); cutf = set()
        for k, (co, no) in enumerate(planes):
            n = no if (sides >> k) & 1 else -no
            r = bmesh.ops.bisect_plane(p, geom=p.verts[:] + p.edges[:] + p.faces[:], plane_co=co, plane_no=n, clear_inner=True)
            edges = [e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge) and e.is_valid]
            if edges:
                try: cutf |= {f for f in bmesh.ops.triangle_fill(p, use_beauty=True, use_dissolve=False, edges=edges)['geom'] if isinstance(f, bmesh.types.BMFace)}
                except Exception: pass
        bmesh.ops.dissolve_degenerate(p, dist=1e-5, edges=p.edges[:])       # slivers of the cap fill
        bmesh.ops.delete(p, geom=[f for f in p.faces if f.calc_area() < 2e-5], context='FACES')   # and the slivers that stay (the Hush shrinks chunks to a third)
        bmesh.ops.delete(p, geom=[v for v in p.verts if not v.link_faces], context='VERTS')      # points the cut left behind
        cutf = {f for f in cutf if f.is_valid}
        bmesh.ops.recalc_face_normals(p, faces=p.faces[:])                  # the cap faces wound like their neighbours,
        kit.outward_solids(p)                                                # every closed piece facing out
        if len(p.faces) < 8: p.free(); continue
        c = sum((v.co for v in p.verts), Vector()) / len(p.verts)
        out.append((p, names, cutf, c))
    bm.free()
    return out, ctr

def unfold(bm):
    """The cut's caps leave folded skins: two faces that share corners and cover each other in one plane. The smaller goes (the game draws both sides of a face)."""
    import numpy as np, zfight
    from mathutils.geometry import tessellate_polygon
    bm.normal_update(); gone = set()
    tris = lambda f: [tuple(f.verts[k].co.copy() for k in t) for t in tessellate_polygon([[v.co for v in f.verts]])]
    faces = [f for f in bm.faces if f.calc_area() > 1e-7]
    N = np.array([tuple(f.normal) for f in faces]); d = np.array([f.verts[0].co.dot(f.normal) for f in faces]); size = [(f.calc_area(), f.index) for f in faces]
    for i, f in enumerate(faces):
        turn = N @ N[i]
        for j in np.nonzero((np.abs(turn) > .9998) & (np.abs(np.where(turn > 0, d, -d) - d[i]) < .01))[0]:
            g = faces[j]
            if size[j] <= size[i] or g in gone: continue
            shared = set(f.verts) & set(g.verts)
            if not shared and turn[j] > 0: continue                        # one piece on another: kit.separate lifts it
            hits = [zfight.overlap(a, f.normal, b, 1e-4) for a in tris(f) for b in tris(g)]
            if sum(h[0] for h in hits if h) > (.02 if shared else .15) * size[i][0]: gone.add(f); break
    bmesh.ops.delete(bm, geom=list(gone), context='FACES')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:]); kit.outward_solids(bm)
    bmesh.ops.split_edges(bm, edges=[e for e in bm.edges if len(e.link_faces) > 1 and not e.is_contiguous])     # what is left on both sides of a fold is two pieces

def chunk_object(p, names, cutf, c, recolour, cut_mat, name, scale=1.0):
    """A chunk (bmesh from pieces) as an object with its origin at its centre c: materials through recolour, cut faces in cut_mat.
    scale: how big it is drawn later, so its faces still stand clear of each other then."""
    mats = list(dict.fromkeys([recolour(n) for n in names] + [cut_mat]))
    for f in p.faces:
        f.material_index = mats.index(cut_mat if f in cutf else recolour(names[f.material_index]))
    for v in p.verts: v.co -= c
    unfold(p); kit.separate(p, .004 / min(1.0, scale))
    me = bpy.data.meshes.new(name); p.to_mesh(me); p.free()
    for m in mats: me.materials.append(kit.MATS[m])
    kit.shade(me)
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    return o

def wreck(objs, name, seed=1, fresh=True, cuts=2, drift=.12):
    """A wreck of the model objs: its chunks drifting a little apart, burnt paint, dead lights; the cut faces glow when fresh."""
    rnd = random.Random(seed)
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    chunks, ctr = pieces(objs, cuts, seed)
    size = max(max(v.co.x for p, *_ in chunks for v in p.verts) - min(v.co.x for p, *_ in chunks for v in p.verts), 1)
    for i, (p, names, cutf, c) in enumerate(chunks):
        o = chunk_object(p, names, cutf, c, burnt, 'wreck_burn' if fresh else 'metal_black', '%s_%d' % (name, i))
        o.parent = root; o['allow_clip'] = True                            # a cut piece of a hull keeps the hull's own sunk-in parts
        away = (c - ctr); away.z = 0
        o.location = c - ctr + away.normalized() * size * drift * rnd.uniform(.6, 1.2) if away.length else c - ctr
        o.rotation_euler = (rnd.uniform(-.2, .2), rnd.uniform(-.2, .2), rnd.uniform(-.35, .35))
    for o in objs:
        for x in [o] + list(o.children_recursive): bpy.data.objects.remove(x)
    return root

def ship_wreck(fresh, seed):
    def fn(name):
        import fleet
        objs = fleet.build('maxf')
        bpy.data.objects.remove(objs[1])            # the detail layer is the player's ship only
        return wreck([objs[0], objs[2]], name, seed, fresh)
    return fn

def salvage(b):
    """A sealed canister: two gold rings and a band in the tier's colour (`vein`)."""
    b.lathe((-.2, 0, 0), (.2, 0, 0), [(0, .08), (.08, .14), (.25, .15), (.4, .14), (.6, .14), (.75, .15), (.92, .14), (1, .08)], 6,
            ['metal_mid', 'salvage_glow', 'metal_mid', 'vein', 'metal_mid', 'salvage_glow', 'metal_mid'], phase=math.pi / 6)

def teeth(b):
    pts = [(-.12, -.18, 0), (-.06, -.02, .04), (.02, .12, .06), (.14, .2, .05)]
    rs = [.07, .06, .04, 0]
    for (p0, r0), (p1, r1) in zip(zip(pts, rs), zip(pts[1:], rs[1:])):
        b.lathe(p0, p1, [(0, r0), (1, max(r1, .001))], 4, 'krett_3')
    b.lathe((-.14, -.21, 0), (-.1, -.15, .02), [(0, .08), (1, .08)], 4, 'krett_glow')

def silk(b):
    b.lathe((0, -.2, 0), (0, .2, 0), [(0, 0), (.25, .11), (.5, .13), (.75, .11), (1, 0)], 6, 'wenna_3')
    for t in (-.07, .07): b.lathe((0, t - .012, 0), (0, t + .012, 0), [(0, .135), (1, .135)], 6, 'wenna_glow')

def gel(b):
    b.ico(1, .16, lambda c, n, i: 'oolm_3' if n.z > -.3 else 'oolm_2', jitter=.15, scale=(1, 1, .7), seed=4)
    b.ico(1, .07, lambda c, n, i: 'oolm_glow', jitter=.1, center=(.03, .02, .09), seed=5)

def glyphs(b):
    for k, (r, z, m) in enumerate(((.2, .05, 'tesk_1'), (.14, .08, 'tesk_2'), (.08, .11, 'tesk_3'))):
        b.prism([(r, 0), (0, r), (-r, 0), (0, -r)], -.05 if k == 0 else z - .03, z, m)
    b.prism([(.03, 0), (0, .03), (-.03, 0), (0, -.03)], .11, .12, 'tesk_glow')

register('wreck_fresh', 'wreck', ship_wreck(True, 3))
register('wreck_old', 'wreck', ship_wreck(False, 8))
draw('salvage_crate', 'salvage', salvage)
for n, f in (('teeth', teeth), ('silk', silk), ('gel', gel), ('glyphs', glyphs)):
    draw('drop_' + n, 'drop', f)

def mine(b):
    """A raider's mine (spec art/specs/mine_raider.md): an upright drum, six welded contact spikes, a red lamp on the lid."""
    with b.flat():
        b.prism(hexagon(.34), -.42, .30, 'metal_dark')                                    # the drum
        for z in (-.30, .10): b.prism(hexagon(.355), z, z + .09, 'hazard')                  # two worn bands
        b.prism(hexagon(.28), .30, .40, 'metal_mid', top='metal_black')                     # the lid
        b.prism(hexagon(.28), -.52, -.42, 'metal_black')
    b.ring(hexagon(.27), hexagon(.19), .40, .46, 'hazard')                                  # clamp ring
    b.cyl((0, 0, .40), (0, 0, .54), .15, .11, 10, 'lamp_r')                              # the eye
    for k, (bend, reach) in enumerate(((0, .78), (.09, .70), (-.05, .82), (.04, .74), (-.10, .80), (.06, .72))):
        a = math.pi / 6 + k * math.pi / 3 + bend; c, s = math.cos(a), math.sin(a); z = -.08 + (.07 if k % 2 else -.05)
        b.box(.33 * c, .33 * s, z - .10, .16, .16, .20, 'metal_black')                       # the weld plate
        b.cyl((.30 * c, .30 * s, z), (reach * c, reach * s, z + .04), .075, .055, 6, 'metal_mid')
        b.cyl((reach * c, reach * s, z + .04), ((reach + .13) * c, (reach + .13) * s, z + .045), .10, .07, 6, 'metal_light')
        if k in (1, 4): b.cyl((.36 * c, .36 * s, z + .16), (.60 * c, .60 * s, z + .05), .03, .03, 5, 'metal_black')   # a stay wire's rod on two of them

def build_mine(name='mine_raider'):
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    b = kit.B(); mine(b)
    body = bpy.data.objects.new('mine_body', b.mesh('mine_body')); bpy.context.scene.collection.objects.link(body); body.parent = root
    e = bpy.data.objects.new('light_red_0', None); e.empty_display_size = .03; bpy.context.scene.collection.objects.link(e); e.parent = root; e.location = (0, 0, .75)
    return root

register('mine_raider', 'mine', build_mine)

def fuel_cell(b):
    """The caged star (the user's pick of 2027-01-01): a ball of `core_glow` that the game draws with a moving shader, held by six ribs between two heavy caps."""
    TAU = 2 * math.pi
    def turned(prof, m, segs, c0=None, c1=None):
        z0, L = prof[0][0], prof[-1][0] - prof[0][0]
        b.lathe((0, 0, z0), (0, 0, prof[-1][0]), [((h - z0) / L, r) for h, r in prof], segs, m, phase=math.pi / segs, cap0=c0, cap1=c1)
    ph = math.pi / 6
    b.prism(hexagon(.44, 0, 0, ph), 0, .15, 'metal_mid', top='metal_dark', bevel=.05)              # the foot
    b.ring(hexagon(.36, 0, 0, ph), hexagon(.24, 0, 0, ph), .15, .2, 'metal_black', top='light_blue')   # light runs up out of it
    turned([(.25 + .33 * (1 - math.cos(math.pi * k / 8)), max(.02, .33 * math.sin(math.pi * k / 8))) for k in range(9)], 'core_glow', 14)
    rib = [(.33, .12), (.43, .12), (.52, .42), (.52, .76), (.36, 1.03), (.27, 1.03), (.43, .73), (.43, .45)]                     # seen from the side: out from the star, up
    for k in range(6):
        a = TAU * k / 6 + math.pi / 6
        with b.at((0, 0, 0), rz=a), b.at((0, .045, 0), rx=math.pi / 2): b.prism(rib, 0, .09, 'metal_light')
        with b.at((.475 * math.cos(a), .475 * math.sin(a), .59), rz=a), b.allow_clip(): b.box(0, 0, -.08, .13, .14, .16, 'mod_power')   # a worn clamp on each rib
    with b.allow_clip():                                        # the lid is an open ring: the star shows through it from above
        b.ring(hexagon(.40, 0, 0, math.pi / 6), hexagon(.25, 0, 0, math.pi / 6), .99, 1.11, 'metal_dark', top='metal_mid')
        b.ring(hexagon(.33, 0, 0, math.pi / 6), hexagon(.25, 0, 0, math.pi / 6), 1.11, 1.16, 'mod_power')

draw('fuel_cell', 'fuel', fuel_cell)
