# Rocks: plain stones, ore pieces, and the lump every rock starts from (docs/design/11-models.md -> Rocks and ore). 1 unit = 1 grid cell.
# The ore rocks themselves: ores.py.
# The camera is about 24 degrees off straight down, so the lumps are domes cut flat a little under their middle: the budget goes on top.
import math, random
import bmesh
from mathutils import Vector
from catalog import draw

def lump(b, c, r, scale, seed, mats=('rock', 'rock_dark', 'rock_light')):
    """A faceted plain stone at c, radius r. mats: body, underside, a few light faces (aliens.py paints Wenna rocks with it)."""
    rnd = random.Random(seed * 7 + 1)
    b.smooth = 0                      # nature is faceted (11-models.md): a lump keeps its flat faces, smooth by angle would make it a blob
    b.ico(2, r, lambda ctr, n, i: mats[1] if n.z < -.2 else (mats[2] if rnd.random() < .12 else mats[0]), jitter=.18, scale=scale, seed=seed, center=c)

# ---- shared: a bmesh lump into the builder
def add_bm(b, p, matf):
    """Every face of bmesh p into builder b; matf(centre, normal, i) -> material, None drops the face. Frees p."""
    p.normal_update(); p.verts.index_update(); base = len(b.v)
    for v in p.verts: b.vert(v.co)
    for i, f in enumerate(p.faces):
        m = matf(f.calc_center_median(), f.normal, i)
        if m: b.face([base + v.index for v in f.verts], m)
    p.free()

def split4(p):
    """Every triangle into four by its edge midpoints (flat facets stay flat). Frees p, returns the new bmesh."""
    q = bmesh.new(); vs = [q.verts.new(v.co) for v in p.verts]; mid = {}
    p.verts.index_update()
    def m(a, b):
        k = (min(a.index, b.index), max(a.index, b.index))
        if k not in mid: mid[k] = q.verts.new((a.co + b.co) / 2)
        return mid[k]
    for f in p.faces:
        a, b, c = f.verts; ab, bc, ca = m(a, b), m(b, c), m(c, a); A, B, C = vs[a.index], vs[b.index], vs[c.index]
        for t in ((A, ab, ca), (ab, B, bc), (ca, bc, C), (ab, bc, ca)): q.faces.new(t)
    p.free(); return q

def dome(rad, sc, jit, seed, sub=2, fine=2, cut=-.05):
    """A jittered icosphere lump (Blender's subdivisions: 1 = the 20-face icosahedron), its faces split in four `fine` times (flat facets stay flat), cut flat at cut x its height and closed."""
    rnd = random.Random(seed); p = bmesh.new()
    bmesh.ops.create_icosphere(p, subdivisions=sub, radius=rad)
    for v in p.verts:
        k = 1 + rnd.uniform(-jit, jit); v.co = Vector((v.co.x * k * sc[0], v.co.y * k * sc[1], v.co.z * k * sc[2]))
    for _ in range(fine): p = split4(p)
    bmesh.ops.bisect_plane(p, geom=p.verts[:] + p.edges[:] + p.faces[:], dist=1e-5, plane_co=(0, 0, cut * rad * sc[2]), plane_no=(0, 0, 1), clear_inner=True)
    bmesh.ops.holes_fill(p, edges=[e for e in p.edges if e.is_boundary], sides=0)
    return p

def stone(size, seed, scale):
    return lambda b: lump(b, (0, 0, 0), size / 2, scale, seed)

def piece(b):
    b.lathe((0, 0, -.12), (0, 0, .16), [(0, 0), (.4, .15), (1, 0)], 4, 'vein')

for kind, size, sc, seed in (('a', 1.2, (1, .8, .7), 3), ('b', 3, (1.2, .8, .55), 5), ('c', 5.5, (1, .9, .5), 9)):
    draw('stone_' + kind, 'stone', stone(size, seed, sc))
draw('piece_ore', 'piece', piece)
