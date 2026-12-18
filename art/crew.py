# Earth Mining: the human NPC ships outside the player's company (decisions 2026-12-13; art/specs/crew_*.md).
# The ship recipe's language (lofted hull, plates, hexagon mounts and sockets, dark glass windows), the company's own livery: crew_1 khaki
# and crew_2 hazard yellow where the player's ships wear paint_1 and paint_2, and silhouettes the player's classes never have.
# No floors, no detail layer: anchors laser_ (mounts) and engine_ (stern sockets) only. 1 unit = 1 grid cell, nose +Y.
import math
from kit import mirror_x, chamfer_rect
from shipkit import Loft, barbette, engine_mount, blade, decal_rect, bridge, portholes, gdd
from catalog import draw

ROLES = next(e for e in gdd('art.models') if e['id'] == 'crew')['roles']
# one material per edge of a hull section: keel, lower right, right flank, right slope, roof, left slope, left flank, lower left
HULL = ['metal_dark', 'metal_dark', 'paint_base_dark', 'crew_1_dark', 'paint_base', 'crew_1_dark', 'paint_base_dark', 'metal_dark']

def hull(b, right, keel, chine, shoulder, roof, inset):
    """A hull lofted over the plan (right half from the nose, clockwise), its stations at the plan's corners. Returns the Loft."""
    poly = mirror_x(right)
    ys = sorted({y for _, y in poly}, reverse=True)
    ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
    def sec(y, x0, x1):
        i = min(inset, (x1 - x0) * .4)                                   # a pointed nose: the roof narrows with it, never crosses
        return [((x0 + x1) / 2 - (x1 - x0) / 4, keel), ((x0 + x1) / 2 + (x1 - x0) / 4, keel), (x1, chine),
                (x1, shoulder), (x1 - i, roof), (x0 + i, roof), (x0, shoulder), (x0, chine)]
    with b.flat():                                                       # panels: roof, slopes and flanks never shade into each other (card shading-normals)
        return Loft(b, poly, ys, sec, HULL)

def cab(b, cx, cy, sx, sy, z0, z1, glass_sides=(1, 1)):
    """A raised cab: a chamfered block with a khaki roof; dark glass across its front, down the flanks named in glass_sides (-1 left,
    1 right) and as a skylight band along the roof's front edge, the part the game camera (above and behind) sees."""
    with b.flat(): b.box(cx, cy, z0, sx, sy, z1 - z0, 'crew_1_dark', top='crew_1', chamfer=min(sx, sy) * .12, bevel=.04)
    decal_rect(b, (cx, cy + sy / 2 - .26, z1 + .01), (sx * .62, .26), (0, 0, 1), 'window_glass')
    zg = z0 + (z1 - z0) * .62
    decal_rect(b, (cx, cy + sy / 2 + .01, zg), (sx * .7, .2), (0, 1, 0), 'window_glass')
    for s in glass_sides:
        decal_rect(b, (cx + s * (sx / 2 + .01), cy + sy * .2, zg), (sy * .45, .2), (s, 0, 0), 'window_glass')

def nav(b, x, y, z):
    """Navigation lamps: green on the right, red on the left."""
    b.lamp(x, y, z, 'lamp_g'); b.lamp(-x, y, z, 'lamp_r')

def miner(b):
    H = hull(b, [(0, 4.2), (1.3, 4.2), (2.1, 3.4), (2.1, -3.6), (1.6, -4.4), (0, -4.4)], -.25, .1, .55, .8, .35)
    for i, j in ((3, 4), (5, 6)): portholes(b, H, i, j, 1.8, -3.0, 4, .3, .6)
    # the ore head: a drill drum across the nose, a grab jaw from each front corner
    b.lathe((-1.5, 4.7, .3), (1.5, 4.7, .3), [(0, .45), (1, .45)], 8, 'metal', phase=math.pi / 8)
    for x in (-1.0, 0.0, 1.0): b.lathe((x - .08, 4.7, .3), (x + .08, 4.7, .3), [(0, .5), (1, .5)], 8, 'crew_2', phase=math.pi / 8)
    for x in (-1.62, 1.62): b.box(x, 4.45, .0, .24, .7, .55, 'metal_dark')                         # the drum's bearings
    for s in (-1, 1):
        blade(b, [(s * 2.35, 5.9), (s * 2.35, 5.9), (s * 1.95, 3.6), (s * 2.75, 3.6)], -.05, .05, .7, 'metal_mid', 'crew_2')
    cab(b, -1.0, 2.9, 1.5, 1.4, .79, 1.35, glass_sides=(1,))
    barbette(b, -1.0, 2.6, 1.35, .25, r=.3)
    # three open ore bins on the back
    for y in (1.1, -.7, -2.5):
        o, i = chamfer_rect(0, y, 2.6, 1.5, .18), chamfer_rect(0, y, 2.36, 1.26, .12)
        with b.flat(): b.ring(o, i, .79, 1.15, 'crew_1_dark', top='crew_1')
        decal_rect(b, (0, y, .81), (2.3, 1.2), (0, 0, 1), 'metal_black')                        # ore in the bin
    b.pipe([(1.35, 4.3, .5), (1.35, 3.2, .9), (1.0, 2.1, 1.05)], .1, 'metal', joint='metal_dark')  # conveyor to the first bin
    decal_rect(b, (0, 3.9, .81), (2.6, .18), (0, 0, 1), 'crew_2')                                 # the company's band behind the head
    for s in (-1, 1): b.prism([(0, -3.55), (s * .9, -3.9), (s * .9, -4.05), (0, -3.7)][::s], .8, .815, 'crew_2')   # chevron on the stern roof
    nav(b, 1.35, 3.7, .8)
    for x in (-.9, .9): engine_mount(b, x, .3, -4.4, .36)

def hauler(b):
    hull(b, [(0, 3.4), (.9, 3.4), (1.3, 2.8), (1.3, -3.2), (1.0, -3.5), (0, -3.5)], -.2, .1, .45, .65, .3)
    cab(b, 0, 2.55, 2.0, 1.5, .64, 1.15)
    b.box(0, 1.85, .64, 2.0, .12, .52, 'crew_2')                                                  # yellow band round the cab's back
    with b.flat():
        for y in (.6, -1.6): b.box(0, y, .64, 1.6, 1.8, .04, 'crew_1_dark', top='crew_1', bevel=.02)    # two hatch plates on the spine
    for s in (-1, 1):
        b.box(s * 1.55, -.5, .05, .22, 4.2, .15, 'metal_dark')                                    # the rack beam
        for y in (1.25, -2.25): b.box(s * 1.42, y, .07, .5, .14, .1, 'metal_dark')                # ties into the spine
        for k, y in enumerate((1.0, -.4, -1.8)):
            c = 'crew_1' if (k + (s > 0)) % 2 else 'metal_light'
            with b.flat(): b.box(s * 1.55, y, .2, 1.0, 1.25, .8, c, chamfer=.04)
            decal_rect(b, (s * 1.55, y, 1.01), (.9, .05), (0, 0, 1), 'metal_dark')               # the seam of its lid
            decal_rect(b, (s * 2.06, y, .6), (1.25, .16), (s, 0, 0), 'crew_2')                    # a stripe on its outer end
    nav(b, .85, 3.15, 1.15)
    b.lamp(0, 2.3, 1.15, 'lamp_y')
    engine_mount(b, 0, .25, -3.5, .45)

def patrol(b):
    H = hull(b, [(0, 4.6), (.5, 3.8), (1.1, 1.0), (1.1, -3.0), (.8, -3.4), (0, -3.4)], -.2, .1, .5, .75, .3)
    for i, j in ((3, 4), (5, 6)): bridge(b, H, i, j, 3.2, 1.6, 2, .3, .62)
    b.box(0, 1.2, .74, 1.2, .14, .08, 'metal_dark')                                               # the light bar
    with b.flat():
        for y in (-.3, -2.1): b.box(0, y, .74, 1.4, 1.5, .04, 'crew_1_dark', top='crew_1', bevel=.02)   # armour plates on the back
    for x in (-.4, 0, .4): b.box(x, 1.2, .82, .16, .1, .05, 'lamp_y')
    for s in (-1, 1): b.prism([(0, 3.6), (s * .32, 3.0), (s * .32, 2.82), (0, 3.42)][::-s], .75, .765, 'crew_2')   # chevron on the nose
    for s in (-1, 1):
        x = s * 2.1
        with b.flat(): b.box(x, -.7, -.1, 1.0, 3.4, .75, 'crew_1_dark', top='crew_1', chamfer=.18, bevel=.05)
        decal_rect(b, (x + s * .32, -.9, .66), (.12, 2.4), (0, 0, 1), 'crew_2')                  # a stripe along the sponson
        for y in (.4, -1.6): b.box(s * 1.35, y, .15, .9, .3, .3, 'metal_mid')                    # struts to the hull
        blade(b, [(s * 2.68, .8), (s * 2.68, .8), (s * 2.6, -2.2), (s * 2.75, -2.2)], .1, .2, .7, 'metal_mid', 'crew_2')
        barbette(b, x, .2, .65, .25, r=.3)
    nav(b, 2.1, .75, .65)
    for x in (-.5, .5): engine_mount(b, x, .3, -3.4, .3)

for role, f in (('miner', miner), ('hauler', hauler), ('patrol', patrol)):
    draw('crew_' + role, 'crew', f, role)
