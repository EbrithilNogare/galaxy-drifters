# The seven bigger ship classes in the new style (docs/design/06-art-style.md -> Ship model recipe): Mid Speed, Mid Transporter, Big Speed,
# Big Transporter, Max, Max Speed, Max Transporter. They are built like the Max Fighter (fleet.py): a two-tier lofted hull (lower hull to the plan,
# a narrower upper hull for the upper floors), pods on struts or welded to the flanks, guns on barbettes, engines on the stern. The shared
# pieces are here (hull rings, plates, pods, stern, detail regions, the generic deck); a ship only adds its numbers and its own rooms.
# Detail on top is light on purpose (user, 2026-12-11): the big classes carry half the roof machinery of the Max Fighter per area.
import math
import bpy
import kit
from kit import B, part_def
import shipkit
import rooms
from shipkit import (Ship, deck_core, Loft, mirror, flip, span, lerp_table, barbette, engine_mount, blade, decal_rect, bridge, portholes,
                     greeble, person, lab_room)
from fleet import POD_MATS, BODY_MATS

LEDGE = .74

# the plan has a nose and a hull as separate parts for these two: one outline (right half, nose to stern) of both
shipkit.BODY['midt'] = [(1.125, 5.8125), (2.0, 5.1875), (2.4375, 4.125), (2.4375, 3.75), (2.375, 3.5), (2.375, -4.0), (1.75, -4.6875)]
shipkit.BODY['maxt'] = [(1.875, 8.1875), (3.0, 7.5), (3.5, 6.25), (3.5, 5.5), (3.625, 5.375), (3.875, 5.125), (3.875, -5.375), (3.125, -6.1875)]

# ---------------------------------------------------------------- the two-tier hull from a few rows
def stations(S, rows, sh):
    """rows [(y, keel z, chine z, roof z)] nose to stern (the first and last y are the plan's ends) -> [(y, (keel, chine, upper half width, roof))].
    The upper hull is the plan less a shoulder `sh`, but wide enough to hold the grid and a walkway (hx + 0.42) beside it."""
    hx, hy = S.gw / 2, S.gh / 2
    ymax = max(y for _, y in S.body[0]); ymin = min(y for _, y in S.body[0])
    rows = [(ymax - .002 if i == 0 else ymin + .002 if i == len(rows) - 1 else r[0], *r[1:]) for i, r in enumerate(rows)]
    ys = [r[0] for r in rows]
    lo, hi = ys[-1], ys[0]
    for e in (hy + .1, hy + 1.0, -hy - .1, -hy - 1.0):
        if lo < e < hi and all(abs(e - y) > .05 for y in ys): ys.append(e)
    ys.sort(reverse=True)
    zt = [(r[0], r[1:]) for r in rows]
    out = []
    for y in ys:
        zb, za, zr = lerp_table(zt, y)
        w = span(S.body[0], y)[1]
        g = hx + .42 - max(0, abs(y) - (hy + .1)) * .5
        out.append((y, (zb, za, max(.1, min(max(w - sh, g), w - .1)), zr)))
    return out

def hull_ring(tbl, y, w, zwmin):
    zb, za, wu, zr = lerp_table(tbl, y)
    wb = .42 * w
    zw = max(LEDGE + .05, min(max(zwmin, zr - .32), zr - .06))
    ri = min(.35, wu * .35)
    right = [(wb, zb), (w, za), (w - min(.06, (w - wu) * .3), LEDGE * .84), (max(wu, w - .15), LEDGE), (wu, LEDGE + .02), (wu, zw), (wu - ri, zr)]
    return [(-wb, zb)] + right + [(-x, z) for x, z in right[::-1][:-1]]

def tier_hull(b, S, tbl, zwmin=.85):
    with b.flat():    # hull panels: one AO value each, or the ledge and roof fade from dark to light like smoke (check_model aograd)
        H = Loft(b, S.body[0], [y for y, _ in tbl], lambda y, x0, w: hull_ring(tbl, y, w, zwmin), BODY_MATS)
    ledge_door(b, S, AIRLOCK[S.id])
    return H

def upper_outline(tbl):
    """The outline of the upper hull (floors 2 and up) for deck_core."""
    return mirror([(v[2], y) for y, v in tbl])

def flat(tbl, y):
    """Half width of the flat roof at y."""
    wu, zr = lerp_table(tbl, y)[2:]
    return wu - min(.35, wu * .35)

# ---------------------------------------------------------------- hull pieces
def roof_plate(b, H, x0, x1, y0, y1, m1='paint_1_dark', m2='paint_1', c=.06):
    """An armour plate lying on a flat roof, following its height."""
    poly = [(x0 + c, y0), (x1 - c, y0), (x1, y0 - c), (x1, y1 + c), (x1 - c, y1), (x0 + c, y1), (x0, y1 + c), (x0, y0 - c)]
    with b.flat():    # one panel: one AO value, or its roof fades from dark to light beside a taller block (check_model aograd)
        Loft(b, poly, [y0 - .001, y0 - c, y1 + c, y1 + .001],
             lambda y, a, cc: [(a, H.roof(y) - .02), (cc, H.roof(y) - .02), (cc - .08, H.roof(y) + .07), (a + .04, H.roof(y) + .07)], ['metal_dark', m1, m2, m1])

def spine(b, H, y0, y1, w, h):
    """A ridge down the roof: a dark base, base-paint sides."""
    poly = mirror([(w * .5, y0 + .001), (w, y0 - .5), (w, y1 + .5), (w * .8, y1 - .001)])
    with b.flat():
        Loft(b, poly, [y0, y0 - .5, y1 + .5, y1], lambda y, a, c: [(-c, H.roof(y) - .04), (c, H.roof(y) - .04), (c * .6, H.roof(y) + h), (-c * .6, H.roof(y) + h)],
             ['metal_dark', 'paint_base_dark', 'paint_base', 'paint_base_dark'])

def sensor(b, x, y, z, r=.3, h=.35):
    b.lathe((x, y, z), (x, y, z + h), [(0, r), (.4, r * .93), (1, r * .35)], 6, ['metal_mid', 'metal_light'], cap1='lamp_b')

# where each ship's airlock is (y of the chamber's middle, right side): between pods, struts and rooms, so its outer door opens into space
AIRLOCK = {'mids': -.4, 'midt': .4, 'bigs': 4.15, 'bigt': 0, 'max': .3, 'maxs': -.1, 'maxt': .25}

def ledge_door(b, S, y):
    """The airlock's outer door seen from above: a hazard frame and a dark door on the outer rim of the ledge, a red lamp."""
    x = span(S.body[0], y)[1] - S.u(1.3)
    decal_rect(b, (x, y, LEDGE + .024), (S.u(1.9), S.u(2.8)), (0, 0, 1), 'hazard')
    decal_rect(b, (x + S.u(.2), y, LEDGE + .030), (S.u(1.5), S.u(1.9)), (0, 0, 1), 'metal_black')      # layers .006 apart: still apart in a Hush chunk
    decal_rect(b, (x - S.u(.75), y, LEDGE + .036), (.05, .05), (0, 0, 1), 'lamp_r')

def stern(b, S, H, tbl, y0, hw):
    """The stern: a raised radiator block over the engine rooms (colour 1), the engine frame on the stern face and an empty socket for every thruster."""
    ye = S.end
    hw = min(hw, flat(tbl, y0) - .05, flat(tbl, ye + .3) - .05)
    zr = H.roof(y0)
    with b.flat():
        b.prism([(-hw, y0), (hw, y0), (hw + .12, y0 - .12), (hw + .12, ye + .55), (hw, ye + .4), (-hw, ye + .4), (-hw - .12, ye + .55), (-hw - .12, y0 - .12)],
                zr - .05, zr + .1, 'paint_1_dark', top='paint_1', inset=.04)
    for k in range(3):
        decal_rect(b, (0, y0 - .4 - k * .3, zr + .106), (hw * 1.4, .12), (0, 0, 1), 'metal_black')
    fw = min(S.per + .5, 2 * (span(S.body[0], ye + .01)[1] - .08))
    zt = min(S.top + .2, H.roof(ye + .1) - .05)
    b.box(0, ye + .1, S.u(-.5), fw, .2, zt - S.u(-.5), 'paint_1_dark', top='paint_1')
    for x, z in S.engine_slots():
        engine_mount(b, x, z, ye - .002, .36)

def struts(b, S, z, xshift=0):
    """Hexagonal struts as wide as the plan's bars, a lamp strip on top."""
    for bar in S.bars:
        yc = (bar['y0'] + bar['y1']) / 2; r = (bar['y1'] - bar['y0']) / 2
        with b.flat(): b.lathe((bar['x0'] + xshift, yc, z), (bar['x1'] + xshift, yc, z), [(0, r), (1, r)], 6, 'metal_mid')
        decal_rect(b, ((bar['x0'] + bar['x1']) / 2 + xshift, yc, z + r * .87 + .004), (.06, r), (0, 0, 1), 'lamp_y')

def pod_loft(b, poly, top, inset=.28, keel=-.2, strip=True, mats=POD_MATS):
    """A pod lofted over its plan polygon: a keel, vertical flanks to a shoulder, a roof. Returns the Loft."""
    ys = sorted({y for _, y in poly}, reverse=True)
    ys = [ys[0] - .001] + ys[1:-1] + [ys[-1] + .001]
    def section(y, x0, x1):
        w = min(inset, (x1 - x0) / 2 - .005)          # a nose narrower than the two chamfers: they meet, never cross (a crossed face shows a hole)
        return [((x0 + x1) / 2 - (x1 - x0) / 4, keel), ((x0 + x1) / 2 + (x1 - x0) / 4, keel), (x1, .12), (x1, top - .3),
                (x1 - w, top), (x0 + w, top), (x0, top - .3), (x0, .12)]
    with b.flat(): P = Loft(b, poly, ys, section, mats)
    if strip:
        cx = sum(x for x, _ in poly) / len(poly)
        decal_rect(b, (cx + .05, (ys[0] + ys[-1]) / 2, top + .006), (.05, abs(ys[0] - ys[-1]) - .9), (0, 0, 1), 'paint_2')
    return P

def mounts(b, pts, z, h):
    """Laser slots: a barbette at every (x, y) on a roof at height z. Returns the slots."""
    for x, y in pts: barbette(b, x, y, z, h)
    return [(x, y, z + h) for x, y in pts]

def nav_lights(b, x, ys, z):
    for sx, m in ((1, 'lamp_g'), (-1, 'lamp_r')):
        for y in ys: decal_rect(b, (sx * x, y, z + .006), (.1, .1), (0, 0, 1), m)

def seams(b, H, tbl, ys, w=.03):
    """The joints of the roof's plates: thin dark lines across at the frames (y)."""
    for y in ys: decal_rect(b, (0, y, H.roof(y) + .010), (2 * flat(tbl, y) - .05, w), (0, 0, 1), 'metal_black')

def intake(b, x, y0, y1, w, z, h, m='paint_1'):
    """An air and coolant scoop lying on a roof at z: a dark mouth ahead (y1) under a lip, a back that sinks into the hull at y0."""
    with b.flat(), b.allow_clip():                                                         # sunk into the roof on purpose
        for sx in (-1, 1): b.box(x + sx * (w / 2 - .035), y1 - .16, z - .02, .07, .32, h + .02, 'metal_mid')
        b.box(x, y1 - .16, z + h - .07, w - .14, .32, .07, 'metal_mid')
        b.prism([(x - w / 2, y1 - .32), (x - w / 2, y0 + .3), (x - w / 4, y0), (x + w / 4, y0), (x + w / 2, y0 + .3), (x + w / 2, y1 - .32)], z - .02, z + h * .93, m + '_dark', top=m, inset=min(.09, w * .2))
        decal_rect(b, (x, y1 - .314, z + h * .45), (w - .15, h * .8), (0, 1, 0), 'metal_black')
        for k in range(2): decal_rect(b, (x, y1 - .7 - .24 * k, z + h * .93 + .006), (w * .5, .08), (0, 0, 1), 'metal_black')

def rcs(b, x, y, z, s=1.0):
    """A block of attitude jets: a dark cube with four short nozzles."""
    b.box(x, y, z - .01, .15 * s, .2 * s, .1 * s, 'metal_dark', top='metal_mid')
    for dy in (-.05, .05): decal_rect(b, (x, y + dy * s, z + .09 * s + .006), (.08 * s, .05 * s), (0, 0, 1), 'metal_black')

def panel(b, pts, z, h=.071, m='paint_1', inset=.03):
    """A flat armour panel of any outline on a flat roof."""
    with b.flat(): b.prism(pts, z - .02, z + h, m + '_dark', top=m, inset=inset)

def flaps(b, x0, x1, y0, y1, d, z, n=2, h=.05):
    """Steering flaps along a wing's rear edge, from (x0, y0) to (x1, y1), d deep, a gap between two of them."""
    with b.flat():
        for k in range(n):
            a, c = x0 + (x1 - x0) * (k + .04) / n, x0 + (x1 - x0) * (k + .96) / n
            ya, yc = (y0 + (y1 - y0) * (t - x0) / (x1 - x0) for t in (a, c))
            b.prism([(a, ya), (c, yc), (c, yc + d), (a, ya + d)], z - .02, z + h, 'metal_dark', top='metal_mid', inset=.02)

def hatches(b, H, tbl, x0, bands, edge):
    """What makes the roof's plates cargo hatches: a joint where the two leaves meet, hinges on the outer edge, a yellow corner mark."""
    for y0, y1 in bands:
        x1 = min(flat(tbl, y0), flat(tbl, y1)) - edge; ym = (y0 + y1) / 2; z = H.roof(ym) + .07
        for sx in (-1, 1):
            decal_rect(b, (sx * (x0 + x1) / 2, ym, z + .008), (x1 - x0 - .12, .035), (0, 0, 1), 'metal_black')
            decal_rect(b, (sx * (x0 + .2), y0 - .16, z + .008), (.2, .05), (0, 0, 1), 'hazard')
            for y in (ym - (y0 - y1) * .27, ym + (y0 - y1) * .27): b.box(sx * (x1 + .005), y, z - .1, .1, .22, .14, 'metal_dark', top='metal_mid')

def crane(b, H, x, y0, y1, yc, xt):
    """The ship's own cargo crane: a rail along each side of the roof (x) and a gantry over the hatches at yc, its trolley at xt."""
    z = H.roof(yc)
    with b.flat():
        for sx in (-1, 1):
            Loft(b, [(sx * x - .035, y0), (sx * x + .035, y0), (sx * x + .035, y1), (sx * x - .035, y1)], [y0 - .001, y1 + .001],
                 lambda y, a, c: [(a, H.roof(y) - .03), (c, H.roof(y) - .03), (c, H.roof(y) + .07), (a, H.roof(y) + .07)], ['metal_dark', 'metal_mid', 'metal_light', 'metal_mid'])
            b.box(sx * x, yc, z + .074, .16, .5, .14, 'metal_dark', top='hazard')
            b.box(sx * x, yc, z + .21, .11, .26, .12, 'metal_mid')
        b.box(0, yc, z + .32, 2 * x + .16, .2, .1, 'paint_2_dark', top='paint_2')
        b.box(xt, yc, z + .2, .34, .36, .26, 'metal_dark', top='metal_light')
        for dx in (-.09, .09): decal_rect(b, (xt + dx, yc, z + .468), (.05, .26), (0, 0, 1), 'metal_black')

def tower(b, H, y0, y1, w, h):
    """A command tower on the roof, y1 its front: a sloped block with a band of dark glass ahead and at its sides, a mast platform behind."""
    z = H.roof((y0 + y1) / 2)
    with b.flat():
        b.prism([(-w, y0), (w, y0), (w, y1 - .22), (w * .6, y1), (-w * .6, y1), (-w, y1 - .22)], z - .06, z + h, 'paint_2_dark', top='paint_2', inset=.07)
        b.prism([(-w * .6, y0 + .1), (w * .6, y0 + .1), (w * .6, y0 + .42), (-w * .6, y0 + .42)], z + h - .02, z + h + .09, 'metal_dark', top='metal_mid', inset=.03)
    zt = z + h * .72; k = .07 * (zt - z + .06) / (h + .06)                                 # the panes lie on the sloped front, just outside of it
    b.decal([(-w * .5, y1 - k + .024, zt - .07), (w * .5, y1 - k + .024, zt - .07), (w * .5, y1 - k + .004, zt + .05), (-w * .5, y1 - k + .004, zt + .05)], 'window_glass', (0, 1, .4))
    for sx in (-1, 1): decal_rect(b, (sx * w * .3, y1 - .3, z + h + .008), (w * .3, .12), (0, 0, 1), 'window_glass')

def lifeboats(b, S, ys, m=2.3):
    """Lifeboats in the ledge, m metres in from its edge: a hatch ring and the boat's blunt nose, both sides."""
    for y in ys:
        for sx in (-1, 1):
            x = sx * (span(S.body[0], y)[1] - S.u(m))
            b.lathe((x, y, LEDGE - .02), (x, y, LEDGE + .14), [(.1, .2), (.35, .2), (1, .1)], 6, ['hazard', 'metal_light'], cap1='metal_dark')

def radiators(b, H, x0, x1, y0, y1, n=6):
    """Heat radiators on both sides of the roof: rows of thin bright fins over a dark tray."""
    d = (y0 - y1) / n
    for sx in (-1, 1):
        xm = sx * (x0 + x1) / 2
        with b.flat():
            decal_rect(b, (xm, (y0 + y1) / 2, max(H.roof(y0), H.roof(y1)) + .010), (x1 - x0, y0 - y1), (0, 0, 1), 'metal_black')
            for k in range(n):
                y = y0 - (k + .5) * d
                b.box(xm, y, H.roof(y) - .02, x1 - x0 - .06, d * .55, .09, 'metal_dark', top='metal_mid')

# ---------------------------------------------------------------- the detail layer: a few regions, light on purpose
def detail(b, S, regions, avoid, seed, scale=1.0, antenna=None, dish=None, cables=1, strut_z=.5):
    """regions (x0, y0, x1, y1, z, height m, density[, paint]): both sides mirrored. antenna (x, y, z), dish (x, y, z), cables: runs per strut."""
    k = 0
    for r in regions:
        x0, y0, x1, y1, z, h, dens = r[:7]; paint = r[7] if len(r) > 7 else .15
        for sx in (-1, 1):
            lo, hi = sorted((sx * x0, sx * x1))
            k += 1
            greeble(b, S, lo, y0, hi, y1, z, S.u(h), seed=seed + k, avoid=avoid, density=dens * scale, paint=paint)
    for sx in (-1, 1):
        for bar in S.bars:
            yc = (bar['y0'] + bar['y1']) / 2; rr = (bar['y1'] - bar['y0']) / 2
            for dy in ((-.12, .12) if cables > 1 else (0,)):
                b.box(sx * (bar['x0'] + bar['x1']) / 2, yc + dy, strut_z + rr * .8, bar['x1'] - bar['x0'] - .02, S.u(.6), S.u(.6), 'metal')
    if antenna:
        x, y, z = antenna
        b.box(x, y, z, S.u(.3), S.u(.3), S.u(6), 'metal'); b.box(x, y, z + S.u(6), S.u(.6), S.u(.6), S.u(.4), 'lamp_r')
    if dish:
        x, y, z = dish
        b.lathe((x, y, z), (x, y, z + S.u(2.2)), [(0, S.u(.6)), (.5, S.u(.6)), (.55, S.u(2.6)), (1, S.u(2.9))], 6, ['metal', 'metal', 'metal_light'], cap1='metal_mid')

# ---------------------------------------------------------------- the generic deck
def segs(ya, yb, cuts, gap=.3):
    """[ya, yb] cut at every y in cuts (leaving `gap` each side): the runs of a wall between its doors."""
    out, a = [], ya
    for c in sorted(cuts):
        if c - gap > a + .35: out.append((a, c - gap))
        a = c + gap
    if yb > a + .35: out.append((a, yb))
    return out

def wx(K, y):
    """The inner wall's x at y, held inside the deck's length."""
    ys = [p[1] for p in K.body]
    return K.wall(min(max(y, min(ys) + .01), max(ys) - .01))

def clear(keep, y0, y1, gap=.24):
    """The run y0 > y1 of a wall without what must stay free (the doors and ladders at the heights `keep`)."""
    keep = [c for c in keep if y1 - gap < c < y0 + gap]
    if not keep: return [(y0, y1)]
    return [(c, a) for a, c in segs(y1, y0, keep, gap)]

def rb(P, K, y0, y1, kind, d, h):
    """Equipment along the right inner wall (and its twin on the left), between y0 and y1, on a straight stretch of the wall."""
    x = min(wx(K, y0), wx(K, y1))
    for a, c in clear(K.keep[1], y0, y1): P.bank(x, a, x, c, d, h, kind, side=-1)

def lb(P, K, y0, y1, kind, d, h):
    x = min(wx(K, y0), wx(K, y1))
    for a, c in clear(K.keep[-1], y0, y1): P.bank(-x, a, -x, c, d, h, kind, side=1)

def bunks(P, K, y0, y1, sides=(1, -1)):
    """Double bunks lying along the wall, head to foot, so the corridor beside them stays open."""
    for e in sides:
        for a, c in clear(K.keep[e], y0, y1):
            n = max(1, int((a - c) / P.u(2.6)))
            for k in range(n):
                y = c + (k + .5) * (a - c) / n
                P.bunk(e * (min(wx(K, y - P.u(1.1)), wx(K, y + P.u(1.1))) - P.u(.62)), y, 0 if e > 0 else 180)

def both(P, K, y0, y1, kind, d, h):
    rb(P, K, y0, y1, kind, d, h); lb(P, K, y0, y1, kind, d, h)

def pod_room(K, S, poly, kind, sgn, f, guns=(), cuts=()):
    """The inside of one pod seen from above: a walkway down the middle, banks of machinery along the walls (dark, no crew). sgn: +1 right pod, -1 left.
    kind: power | fuel | guns | mag | cargo | crew."""
    P, u = K.P, K.u
    xs = [x for x, _ in poly]; ys = [y for _, y in poly]
    x0, x1 = min(xs) + S.wall, max(xs) - S.wall
    ya, yb = min(ys) + .45, max(ys) - .45
    xc = (x0 + x1) / 2
    wide = x1 - x0 > .9
    def hit(x, y):
        """Is (x, y) inside the pod's outline (it may have a notch, so not just its span)."""
        n, c = len(poly), False
        for i in range(n):
            (xa, ya_), (xb, yb_) = poly[i], poly[(i + 1) % n]
            if (ya_ > y) != (yb_ > y) and x < xa + (y - ya_) * (xb - xa) / (yb_ - ya_): c = not c
        return c
    def inside(xr, y, pad=0, reach=0):
        m = S.wall - .02 + pad
        return hit(xr - m, y) and hit(xr + m, y) and hit(xr, y) and hit(xr + reach, y)
    def fit(xr, a, bb, pad=0, reach=0):
        """[a, bb] with both ends pulled in until x = xr stands inside the pod's outline (the nose and tail taper); None if nothing is left."""
        while a < bb and not (inside(xr, a + .05, pad, reach) and inside(xr, a - .3, pad, reach)): a += .05
        while bb > a and not (inside(xr, bb - .05, pad, reach) and inside(xr, bb + .3, pad, reach)): bb -= .05
        return (a, bb) if bb - a > .3 else None
    def bk(xr, a, bb, kd, d, h, inner):
        r = fit(xr, a, bb, 0, inner * u(d))
        if r: P.bank(sgn * xr, r[0], sgn * xr, r[1], d, h, kd, side=sgn * inner)
    wa, wb = ya - .25, yb + .25
    for e in (-.1, .1):
        r = fit(xc + e, wa, wb)
        wa, wb = r if r else (wa, wa)
    if wb > wa: P.walk(min(sgn * xc - .1, sgn * xc + .1), wa, max(sgn * xc - .1, sgn * xc + .1), wb)
    for sy in cuts:
        if min(ys) < sy < max(ys): P.walk(min(sgn * x0, sgn * xc), sy - .2, max(sgn * x0, sgn * xc), sy + .2)
    cut = [c for c in cuts if min(ys) < c < max(ys)]
    sg = segs(ya, yb, cut)
    tank_at = lambda xr, a, bb, r: fit(xr, a, bb, u(r))
    if kind == 'power':
        for a, bb in sg:
            bk(x1, a, bb, 'cells', 1.0, 3.2, -1); bk(x0, a, bb, 'pipes' if bb - a > .6 else 'servers', .84, 3.0, 1)
    elif kind == 'fuel':
        for a, bb in sg:
            rt = 1.2 if wide else .9
            ta = tank_at(x1 - u(2.4), a, bb, rt)
            n = max(1, int((ta[1] - ta[0]) / 1.0)) if ta else 0
            for k in range(n):
                P.tank(sgn * (x1 - u(2.4)), ta[0] + (k + .5) * (ta[1] - ta[0]) / n, r=rt, h=3.2, glow='engine_glow')
            bk(x0, a, bb, 'pipes', .8, 3.0, 1)
    elif kind == 'guns':
        for a, bb in sg:
            bk(x1, a, bb, 'cells', 1.4 if wide else 1.0, 3.4, -1); bk(x0, a, bb, 'pipes', 1.0, 3.2, 1)
            ta = tank_at(xc + u(1.4), a, bb, 1.2)
            n = max(1, int((ta[1] - ta[0]) / 1.7)) if ta else 0
            for k in range(n):
                yy = ta[0] + (k + .5) * (ta[1] - ta[0]) / n
                P.tank(sgn * (xc + u(1.4)), yy, r=1.2, h=3.4, m='furn_mid', glow='trim_glow')
                if k < n - 1: P.pump(sgn * (xc + u(1.4)), yy + (ta[1] - ta[0]) / n / 2, 90)
    elif kind == 'mag':
        for a, bb in sg:
            bk(x1, a, bb, 'charges', 1.4, 2.4, -1); bk(x0, a, bb, 'charges', 1.4, 2.4, 1)
        for gx, gy in guns:
            if gx * sgn > 0 and min(ys) < gy < max(ys):
                P.hoist(gx, gy)
    elif kind == 'cargo':
        for a, bb in sg:
            bk(x1, a, bb, 'racks', .8, 1.8, -1)
            ta = fit(xc + u(1.9), a, bb - .35, u(.6))                                      # the end of the walkway stays free for the ladder
            n = max(1, int((ta[1] - ta[0]) / .95)) if ta else 0
            for k in range(n):
                P.crates(sgn * (xc + u(1.9)), ta[0] + (k + .5) * (ta[1] - ta[0]) / n, 0, n=2 if wide else 1)
    elif kind == 'crew':
        for a, bb in sg:
            bk(x1, a, bb, 'capsules', 2.1, 2.4, -1); bk(x0, a, bb, 'lockers', .6, 2.0, 1)

def engine_room(K, S, kind='cool'):
    """Behind the grid: machinery either side of the engine slot tiles, conduits, screens on the stern wall."""
    P, u, b = K.P, K.u, K.b
    ey0, ey1 = K.ey0, K.ey1
    mid = (ey0 + ey1) / 2
    hw = S.per / 2 + .12
    gap = wx(K, mid) - hw
    P.walk(-hw - .01, -K.hy - .31, hw + .01, -K.hy - .1)
    if gap > u(2.6):
        xm = hw + gap / 2
        P.machine(xm, mid - .15, min(3.6, gap * S.m - .8), 5.0, 2.6, glow='mod_power_glow')
        P.machine(-xm, mid - .15, min(3.6, gap * S.m - .8), 5.0, 2.6, glow='mod_power_glow') if S.per > 1 else None
        P.tank(xm, ey1 + .35, r=.9, h=3.0, m='mod_engine', glow='engine_glow')
        P.tank(-xm, ey1 + .35, r=.9, h=3.0, m='mod_engine', glow='engine_glow')
    else:
        room = (min(wx(K, ey0 - .3), wx(K, ey1 + .3)) - hw) * S.m                    # depth between the wall and the engine tiles: no machinery on the tiles
        if room >= .35: both(P, K, ey0 - .3, ey1 + .3, 'cells', min(.8, room), 2.0)
    P.bank(-S.per / 2, S.end + .15, S.per / 2, S.end + .15, .6, 1.3, 'screens', side=1)
    P.lamps(-hw - .3, ey0, hw + .3, -K.hy - .15, 'teal' if kind == 'cool' else 'warm', 8)

def strut_corridors(K, S, b, w=.2):
    """Through every strut at floor 1: a walkway from the body wall to the pod wall, low walls beside it, a door at each end."""
    P, u, z = K.P, K.u, K.z
    for sx in (-1, 1):
        for bar in S.bars:
            sy = (bar['y0'] + bar['y1']) / 2
            hw = min(w, (bar['y1'] - bar['y0']) / 2 - .06)
            pods = [p for p in S.pods if min(y for _, y in p) < sy < max(y for _, y in p)]
            if not pods: continue
            sp = span(pods[0], sy)
            xa, xb = K.wall(sy), sp[0] + S.wall
            b.box(sx * (xa + xb) / 2, sy, z - .04, abs(xb - xa), 2 * hw + .1, .04, 'deck_plate')
            P.walk(min(sx * (K.hx + .45), sx * xa), sy - hw, max(sx * (K.hx + .45), sx * xa), sy + hw)
            P.walk(min(sx * (xa + .14), sx * xb), sy - hw, max(sx * (xa + .14), sx * xb), sy + hw)
            for e in (-1, 1): K.low_wall(sx * (xa + .14), sy + e * (hw + .06), sx * xb, sy + e * (hw + .06), .3)
            P.door(sx * (xa - u(.3)), sy, 90 * sx, w=2.4)
            P.door(sx * (sp[0] + u(.3)), sy, 90 * sx, w=2.4)

def lab_front_props(K, S):
    """The lab's door side: screens and two seats outside its back wall."""
    P, b = K.P, K.b
    K.lab_walls()
    wy = K.lab_y - K.D / 2 - K.t
    for e in (-1, 1):
        P.bank(e * .55, wy, e * .9, wy, .5, 1.1, 'screens', side=-1)
        P.seat(e * .72, wy - .12, 0, m='furn_yellow' if e < 0 else None)

def pod_end(S, poly, x):
    """The highest y on the pod's middle line where a person still stands inside it."""
    y = max(p[1] for p in poly) - .45
    inner = kit.offset_poly(poly, S.wall)
    while y > 0 or True:
        a, c = span(inner, y)
        if a is not None and a < x - .12 and c > x + .12: return y
        y -= .05

def deck(b, S, f, cfg):
    """One deck of a two-tier ship. cfg: tbl, podf (floors the pods have), pods (polygons for the deck, default the plan's), kinds {f: [(right, left) per pod]} (a kind of pod_room or rooms.pod(...)),
    ribs (ys), cross (front walkway y range or None), extra(K, f) for the ship's own rooms, guns (for magazines)."""
    pods = cfg.get('pods', S.pods) if f < cfg.get('podf', 1) else []
    if f >= 1 and 'pods_up' in cfg: pods = cfg['pods_up']
    K = deck_core(b, S, f, body=None if f == 0 else upper_outline(cfg['tbl']), pods=pods, lab_front=cfg.get('lab_front') if f == 0 else None,
                  doors=cfg['doors'] if f == 0 and 'doors' in cfg else None)
    K.b, K.f, K.guns = b, f, cfg.get('guns', ())
    ways = cfg.get('doors', K.struts) if f == 0 else []
    climb = cfg.get('climb', -.9)                                                          # the ladder between the decks: left wall, the same place on each
    K.keep = K.P.keep = {1: list(ways), -1: list(ways) + [climb + .4 * k for k in range(S.floors - 1)]}
    z, u, P, wall, hx, hy = K.z, K.u, K.P, K.wall, K.hx, K.hy
    sw = hx + .3
    if f == 0 and K.L.walk:
        P.walk(-sw, K.L.walk[0], sw, K.L.walk[1])
    else:
        P.walk(-sw, hy + .12, sw, hy + .42)
    P.walk(-sw, -hy - .31, sw, -hy - .1)
    P.walk(hx + .13, -hy - .1, sw, hy + .12); P.walk(-sw, -hy - .1, -(hx + .13), hy + .12)           # beside the grid
    for y in cfg['ribs']:
        for e in (-1, 1):
            b.box(e * (wall(y) - u(.2)), y, z, u(.4), u(.4), K.cut + .01, 'metal_dark')
    kinds = cfg.get('kinds', {}).get(f, [])
    for i, poly in enumerate(pods):
        kr, kl = kinds[i] if i < len(kinds) else ('power', 'fuel')
        for e, kind in ((1, kr), (-1, kl)):
            if callable(kind): kind(K, S, poly, e, ways)                                    # planned rooms (rooms.py)
            else: pod_room(K, S, poly, kind, e, f, [(e * gx, gy) for gx, gy in cfg.get('guns', ())], ways)
    for k in {f - 1, f} & set(range(S.floors - 1)):                                        # up to the next deck, and the hatch of the one below
        y = climb + .4 * k
        P.ladder(u(.45) - min(wall(y), span(kit.offset_poly(upper_outline(cfg['tbl']), S.wall), y)[1]), y, 90, up=k == f)
    for poly in cfg.get('pods_up') or (S.pods if cfg.get('podf', 1) > 1 else []):          # and one in every pod that has two decks
        if f > 1: continue
        lo, hi = min(y for _, y in poly), max(y for _, y in poly)
        x = cfg.get('pod_ladder') or (min(x for x, _ in poly) + max(x for x, _ in poly)) / 2
        for e in (-1, 1): P.ladder(e * x, pod_end(S, poly, x) - u(.5), 0, up=f == 0)
    if f == 0 and 'doors' in cfg:                                                          # pods right at the hull: a door in the one wall between them
        for y in ways:
            for e in (-1, 1):
                P.door(e * (wall(y) - u(.3)), y, 90 * e, w=2.4)
                P.walk(min(e * sw, e * wall(y)), y - .16, max(e * sw, e * wall(y)), y + .16)
    if f == 0 and S.bars: strut_corridors(K, S, b)
    if f == 0:
        y = AIRLOCK[S.id]; xo = min(wall(y - .2), wall(y + .2))
        P.airlock_room(max(sw + u(.2) if y < hy + .42 else 0, xo - u(3.0)), xo, y - .19, y + .19)
    (rooms.engine_hall if cfg.get('engine_hall') else engine_room)(K, S, 'cool' if f == 0 else 'warm')
    if f == 0: lab_front_props(K, S)
    cfg['extra'](K, f)
    return K

def crowd(b, S, f, spots):
    z = f * S.F
    for x, y in spots.get(f, []): person(b, S, x, y, z)

_TBL = {}
def TBL(S, rows, sh):
    if S.id not in _TBL: _TBL[S.id] = stations(S, rows, sh)
    return _TBL[S.id]

def plates(b, H, tbl, x0, bands, m=('paint_1_dark', 'paint_1'), edge=.05):
    """Armour plates on both sides of the roof: bands [(y0, y1)] from x0 out to `edge` from the flat roof's edge."""
    for y0, y1 in bands:
        x1 = min(flat(tbl, y0), flat(tbl, y1)) - edge
        if x1 - x0 < .2: continue
        b.sym(lambda: roof_plate(b, H, x0, x1, y0, y1, *m))

def crate_rows(P, xs, ys, rot=90, n=2, m=None):
    for x in xs:
        for y in ys:
            if not any(abs(y - c) < .34 for c in P.keep[1 if x > 0 else -1]): P.crates(x, y, rot, n=n, m=m)

# ================================================================= MID SPEED
# The courier-interceptor: a narrow needle body holding the 2 x 5 grid, a long gun nacelle either side on two struts with a swept fin on its
# outer flank, four guns (two on each nacelle), four engines (two on each floor). Single-deck nacelles. A cockpit's cool windows in the nose.
MIDS_ROWS = [(0, .08, .26, .95), (4.9, -.02, .2, 1.05), (3.5, -.3, .06, 1.35), (2.7, -.42, 0, 1.6), (-3.1, -.42, 0, 1.6), (0, -.25, .05, 1.78)]
MIDS_TOP = .9
MIDS_GUNS = [(sx * 3.0, y) for sx in (-1, 1) for y in (1.5, -1.3)]

def mids_hull(b, S):
    tbl = TBL(S, MIDS_ROWS, .45)
    H = tier_hull(b, S, tbl)
    spine(b, H, 3.3, -2.2, .28, .12)
    sensor(b, 0, 4.1, H.roof(4.1) - .02, .26, .3)
    for i, j in ((6, 7), (8, 9)):
        bridge(b, H, i, j, 4.6, 3.4, 3, .35, .6)
        portholes(b, H, i, j, 2.0, -1.2, 3, .35, .6)
    plates(b, H, tbl, .45, [(2.6, .5), (.3, -1.5)])
    stern(b, S, H, tbl, -2.8, .85)
    def side():
        struts(b, S, .45)
        for poly in S.pods: pod_loft(b, poly, MIDS_TOP, inset=.22)
        for f in S.fins: blade(b, f, .3, .62, .95, 'paint_2_dark', 'paint_2')
    b.sym(side)
    nav_lights(b, 3.55, (.5,), MIDS_TOP)
    return H, mounts(b, MIDS_GUNS, MIDS_TOP, .25)

def mids_detail(b, S):
    detail(b, S, [(.35, -2.9, 1.0, -1.7, 1.52, 1.0, .8), (2.55, -3.2, 3.55, 2.2, MIDS_TOP, 1.0, .8, .1), (.2, 3.0, .6, 3.4, 1.3, .6, .5)],
           [(x, y, .5) for x, y in MIDS_GUNS], 100, antenna=(.2, -1.7, 1.52), strut_z=.45)

def mids_extra(K, f):
    """Beside the grid there is only room for a corridor with things on the wall: the crew lives and works in the nacelles, flies from deck 2's nose."""
    P, u = K.P, K.u
    if f == 0:
        rb(P, K, 2.0, 1.1, 'servers', .6, 2.0); rb(P, K, .8, -.2, 'suits', 1.0, 2.2); rb(P, K, -.6, -1.7, 'tools', .7, 1.8)
        lb(P, K, 2.0, 1.1, 'screens', .6, 1.2); lb(P, K, .8, -.2, 'lockers', .6, 2.0); lb(P, K, -.6, -1.8, 'racks', .7, 1.8)
        P.lamps(-1.2, -2.4, 1.2, 2.9, 'cool', 8)
    else:
        yb = 3.02                                                                          # the bridge in the nose, behind a wall with a door
        P.wall_x(yb, -K.wall(yb), K.wall(yb), h=rooms.ROOM_H, gaps=[(0, 2.0)]); P.door(0, yb, 0, w=2.0)
        P.holo_table(0, 3.42, .8)
        P.console(0, 4.22, 0); P.seat(0, 4.06, 0)                                          # the pilot in front, the captain (yellow) and the navigator behind
        for e in (-1, 1): P.console(e * .42, 3.86, 0); P.seat(e * .42, 3.7, 0, m='furn_yellow' if e < 0 else None)
        P.lamps(-.6, 3.1, .6, 4.5, 'cool', 8); P.lamps(-1.2, -2.4, 1.2, 2.9, 'warm', 8)

MIDS_CFG = dict(podf=1, kinds={0: [(
                    rooms.pod([('mess', .3, 1.2, .5), ('lounge', -.45, .3, -.1), ('cabin', -1.55, -.45, -1.2), ('captain', -2.4, -1.55, -2.1), ('bath', -3.2, -2.4, -2.8)], tip='gunnery'),
                    rooms.pod([('store', 0, 1.2, .3), ('workshop', -1.15, 0, -.4), ('power', -2.0, -1.15, -1.45), ('fuel', -3.2, -2.0, -2.4)], tip='gunnery'))]},
                ribs=(1.8, .6, -.6, -1.8), extra=mids_extra,
                spots={0: [(3.05, .55), (3.05, -.9), (-3.0, -.6), (-3.0, 1.5), (1.25, 1.5)], 1: [(.05, 3.85)]})
def mids_floor(b, S, f):
    MIDS_CFG['tbl'] = TBL(S, MIDS_ROWS, .45); MIDS_CFG['guns'] = MIDS_GUNS
    deck(b, S, f, MIDS_CFG)
def mids_people(b, S, f): crowd(b, S, f, MIDS_CFG['spots'])

# ================================================================= MID TRANSPORTER
# The hauler: a boxy hold holding the 3 x 6 grid under cargo hatches, a cab in front, two cargo pods either side on short struts (two decks high),
# a gun on each pod (four), two engines per floor. The roof is hatches: plates in colour 1 in two columns with a dark seam down the middle.
MIDT_ROWS = [(0, .1, .3, 1.1), (5.19, 0, .2, 1.35), (4.4, -.35, .05, 1.55), (3.7, -.45, 0, 1.62), (-4.0, -.45, 0, 1.62), (0, -.25, .05, 1.75)]
MIDT_TOP = 1.42
MIDT_GUNS = [(sx * 3.55, y) for sx in (-1, 1) for y in (2.3, -2.25)]

def midt_hull(b, S):
    tbl = TBL(S, MIDT_ROWS, .55)
    H = tier_hull(b, S, tbl)
    sensor(b, 0, 4.9, H.roof(4.9) - .02, .3, .35)
    for i, j in ((6, 7), (8, 9)):
        bridge(b, H, i, j, 5.0, 3.7, 3, .35, .6)
    plates(b, H, tbl, .15, [(3.0, 1.0), (.8, -1.2), (-1.4, -3.0)])
    with b.flat(): decal_rect(b, (0, 0, H.roof(0) + .005), (.1, 6.0), (0, 0, 1), 'metal_black')
    stern(b, S, H, tbl, -3.3, 1.0)
    def side():
        struts(b, S, .55)
        for poly in S.pods: pod_loft(b, poly, MIDT_TOP, inset=.24)
    b.sym(side)
    nav_lights(b, 4.0, (3.4, -4.0), MIDT_TOP)
    return H, mounts(b, MIDT_GUNS, MIDT_TOP, .25)

def midt_detail(b, S):
    detail(b, S, [(2.95, 1.1, 3.95, 3.3, MIDT_TOP, 1.0, .7, .1), (2.95, -3.9, 3.95, -.6, MIDT_TOP, 1.0, .7, .1), (.2, -3.9, 1.1, -3.1, 1.6, 1.0, .6)],
           [(x, y, .5) for x, y in MIDT_GUNS], 120, antenna=(1.3, 4.6, 1.5), strut_z=.55)

def midt_extra(K, f):
    """The grid is the hold; along it on both decks stands what the crew loads by hand. People live in the right pods, the ship's own things are in the left ones, the bridge is deck 2's nose."""
    P, u = K.P, K.u
    ys = (2.6, 1.6, .6, -.4, -1.4, -2.4)
    if f == 0:
        crate_rows(P, (2.0,), [y for y in ys if y != .6]); crate_rows(P, (-2.0,), ys, m='mod_cargo')
        rb(P, K, 4.2, 3.6, 'suits', 1.0, 2.2); lb(P, K, 4.2, 3.6, 'lockers', .6, 2.0)
        P.lamps(-1.8, -2.9, 1.8, 3.1, 'cool', 8)
    else:
        rb(P, K, 2.4, .9, 'racks', .45, 1.8); rb(P, K, -.6, -2.4, 'tools', .45, 1.8); lb(P, K, 2.4, .9, 'lockers', .45, 2.0); lb(P, K, -1.3, -2.6, 'racks', .45, 1.8)   # beside the grid is only a walkway here
        yb = 3.66                                                                          # the bridge behind a wall with a door
        P.wall_x(yb, -K.wall(yb), K.wall(yb), h=rooms.ROOM_H, gaps=[(0, 2.0)]); P.door(0, yb, 0, w=2.0)
        rb(P, K, 4.4, 3.8, 'screens', .6, 1.2); lb(P, K, 4.4, 3.8, 'servers', .6, 2.0)
        P.holo_table(0, 4.12, 1.0)
        P.console(0, 5.0, 0); P.seat(0, 4.84, 0)                                           # the pilot in front, the captain (yellow) and the loadmaster behind
        for e in (-1, 1): P.console(e * .62, 4.62, 0); P.seat(e * .62, 4.46, 0, m='furn_yellow' if e < 0 else None)
        P.lamps(-.9, 3.7, .9, 5.1, 'cool', 8); P.lamps(-1.8, -2.9, 1.8, 3.1, 'warm', 8)

MIDT_CFG = dict(podf=2, kinds={
                    0: [(rooms.pod([('mess', 2.08, 2.9, 2.5), ('lounge', 1.06, 2.08, 1.5)], tip='stairs'), rooms.pod([('store', 2.08, 2.9, 2.5), ('workshop', 1.06, 2.08, 1.5)], tip='stairs')),
                        (rooms.pod([('store', -2.25, -.85, -1.5), ('store', -3.9, -2.25, -3.1)], tip='stairs'), rooms.pod([('power', -2.0, -.85, -1.4), ('fuel', -3.9, -2.0, -3.0)], tip='stairs'))],
                    1: [(rooms.pod([('captain', 1.95, 2.9, 2.4), ('bath', 1.06, 1.95, 1.5)], tip='stairs'), rooms.pod([('gunroom', 2.08, 2.9, 2.5), ('store', 1.06, 2.08, 1.5)], tip='stairs')),
                        (rooms.pod([('cabin', -1.95, -.85, -1.4), ('cabin', -3.05, -1.95, -2.5), ('bath', -3.9, -3.05, -3.5)], tip='stairs'), rooms.pod([('gunroom', -2.0, -.85, -1.4), ('fuel', -3.9, -2.0, -3.0)], tip='stairs'))]},
                ribs=(3.5, 1.8, 0, -1.8, -3.4), extra=midt_extra,
                spots={0: [(1.7, 3.2), (-1.7, 1.0), (.5, -2.65), (3.6, 2.6), (3.6, 1.4)], 1: [(0, 3.85), (-1.5, -.5), (3.7, -1.2)]})
def midt_floor(b, S, f):
    MIDT_CFG['tbl'] = TBL(S, MIDT_ROWS, .55); MIDT_CFG['guns'] = MIDT_GUNS
    deck(b, S, f, MIDT_CFG)
def midt_people(b, S, f): crowd(b, S, f, MIDT_CFG['spots'])


def clamp_pods(S, pods):
    """Pods that overlap the body: their inner edge lies inside the body's wall (which may slant), so the deck shows one wall, not two."""
    inner = kit.offset_poly(S.body[0], S.wall)
    out = []
    for poly in pods:
        new = []
        for i, (x, y) in enumerate(poly):
            hull = span(inner, y)[1]
            new.append((max(x, hull + S.wall / 2), y))
            x2, y2 = poly[(i + 1) % len(poly)]
            if x < hull and x2 < span(inner, y2)[1]:                                       # its inner side: round the hull's corners with it
                lo, hi = sorted((y, y2))
                new += [(cx + S.wall / 2, cy) for cx, cy in sorted((p for p in inner if p[0] > 0 and lo + .05 < p[1] < hi - .05), key=lambda p: p[1], reverse=y2 < y)]
        out.append(kit.uncross(new))              # the clamp can push a nose point past the outer edge
    return out

# ================================================================= BIG SPEED
# The delta: a long dagger body holding the 3 x 7 grid, a swept wing either side (one deck) with a gun nacelle on it (two decks) and a fin on its
# outer edge. Six guns: two on each nacelle, two in a row on the nose spine. Six engines: three on each floor.
BIGS_ROWS = [(0, .08, .26, .95), (6.75, 0, .22, 1.05), (4.875, -.2, .12, 1.25), (3.7, -.4, 0, 1.6), (-4.125, -.4, 0, 1.6), (0, -.25, .05, 1.78)]
BIGS_WING, BIGS_NAC = .8, 1.42
BIGS_GUNS = [(sx * 3.6, y) for sx in (-1, 1) for y in (-.7, -3.4)] + [(0, 4.9), (0, -3.3)]

def bigs_hull(b, S):
    tbl = TBL(S, BIGS_ROWS, .5)
    H = tier_hull(b, S, tbl)
    sensor(b, 0, 6.0, H.roof(6.0) - .02, .28, .32)
    for i, j in ((6, 7), (8, 9)):
        bridge(b, H, i, j, 6.3, 5.2, 3, .35, .6)
        portholes(b, H, i, j, 3.0, .5, 3, .35, .6)
    plates(b, H, tbl, .45, [(3.2, .8), (.4, -1.8)])
    spine(b, H, 3.3, -1.9, .3, .12)
    seams(b, H, tbl, (4.3, 3.45, .6, -2.05))
    roof_plate(b, H, -.26, .26, 4.2, 3.56, 'paint_2_dark', 'paint_2')
    stern(b, S, H, tbl, -3.7, 1.05)
    wing, nac = S.pods
    wing = [(max(x, 2.05), y) for x, y in wing]                                   # the part of the wing inside the body is not built
    wmats = POD_MATS[:4] + ['paint_base'] + POD_MATS[5:]
    def side():
        with b.allow_clip(): pod_loft(b, wing, BIGS_WING, inset=.4, strip=False, mats=wmats)      # its root lies inside the body
        pod_loft(b, nac, BIGS_NAC, inset=.28)
        for f in S.fins: blade(b, f, .3, .55, .95, 'paint_2_dark', 'paint_2')
        intake(b, 2.52, .75, 2.25, .5, BIGS_WING, .34)                             # the engines breathe at the wing's root
        panel(b, [(2.86, 1.85), (3.62, .92), (3.62, .55), (2.86, .55)], BIGS_WING)
        panel(b, [(4.12, .5), (4.12, .72), (4.78, .98), (4.78, -.95), (4.58, -.95), (4.58, -.02)], BIGS_WING)
        panel(b, [(4.58, -1.1), (4.78, -1.1), (4.78, -2.9), (4.58, -2.9)], BIGS_WING)
        flaps(b, 4.5, 4.84, -3.62, -3.6, .5, BIGS_WING, n=1)
        rcs(b, 3.6, -4.2, BIGS_NAC); rcs(b, .42, 5.9, H.roof(5.9) - .02, .8)
    b.sym(side)
    nav_lights(b, 5.0, (1.2,), BIGS_WING)
    slots = mounts(b, [g for g in BIGS_GUNS if g[0]], BIGS_NAC, .25) + [(x, y, H.roof(y) + .4) for x, y in BIGS_GUNS if not x]
    for x, y in BIGS_GUNS:
        if not x: barbette(b, x, y, H.roof(y), .4)
    return H, slots

def bigs_detail(b, S):
    detail(b, S, [(.35, -3.2, 1.2, -1.9, 1.6, 1.0, .7), (2.8, -4.0, 4.4, 0.2, BIGS_NAC, .8, .6, .1), (.3, 4.0, .8, 4.5, 1.4, .6, .4)],
           [(x, y, .5) for x, y in BIGS_GUNS], 140, antenna=(.9, -1.0, 1.6))

def bigs_extra(K, f):
    """Beside the grid there is only room for a corridor with things on the wall: people live in the right wing, the ship's own things are in the left, the bridge is deck 2's nose."""
    P, u, S = K.P, K.u, K.P.S
    if f == 0:
        rb(P, K, 3.2, 1.9, 'suits', .9, 2.2); rb(P, K, 1.6, 0, 'lockers', .6, 2.0); rb(P, K, -1.1, -3.1, 'tools', .7, 1.8)
        lb(P, K, 2.6, 1.9, 'pipes', .7, 2.4); lb(P, K, 1.6, .3, 'racks', .7, 1.8); lb(P, K, -1.1, -2.6, 'servers', .6, 2.0)
        P.machine(0, 5.45, 4.2, 4.6, 2.4, glow='trim_glow'); P.tank(0, 6.05, r=.8, h=2.6, m='mod_engine', glow='trim_glow')      # the sensors' bay in the nose, shut
        P.lamps(-1.6, -3.3, 1.6, 3.6, 'cool', 13)
    else:
        for y0, y1, r, l in ((3.2, 1.7, 'racks', 'lockers'), (1.4, -.4, 'tools', 'servers'), (-.8, -2.8, 'racks', 'lockers')):
            rb(P, K, y0, y1, r, .46, 1.8); lb(P, K, y0, y1, l, .46, 2.0)
        rooms.bridge(K, S, 3.98, 5.3, crew=4)
        P.lamps(-1.6, -3.3, 1.6, 3.6, 'warm', 13)

def bigs_wing(outer, inner, front):
    """A wing: rooms either side of a corridor under the nacelle, and one more in the tip beside the body, reached through the first inner room."""
    main = rooms.hall(outer, inner, xc=3.5, w=.36)
    def draw(K, S, poly, e, ways):
        main(K, S, poly, e, ways)
        cut = kit.offset_poly(poly, S.wall)
        rooms.column(K, S, e, 1, rooms.first(cut, 1.3)[0], lambda y: rooms.first(cut, y)[1], [(front, 1.2, 2.35, 'rear')], wall=False)
    return draw

BIGS_HOME = bigs_wing([('lounge', 0, 1.0, .5), ('gym', -.95, 0, -.6), ('cabin', -1.95, -.95, -1.4), ('briefing', -2.95, -1.95, -2.4), ('bath', -3.7, -2.95, -3.3)],
                      [('mess', -.38, 1.2, .3, 'pass'), ('captain', -1.7, -.82, -1.2), ('med', -2.6, -1.7, -2.1), ('garden', -3.7, -2.6, -3.1)], 'store')
BIGS_WORK = bigs_wing([('workshop', 0, 1.0, .5), ('power', -1.3, 0, -.7), ('fuel', -2.6, -1.3, -1.9), ('air', -3.7, -2.6, -3.1)],
                      [('hold', -.38, 1.2, .3, 'pass'), ('servers', -1.7, -.82, -1.2), ('store', -2.7, -1.7, -2.2), ('fuel', -3.7, -2.7, -3.2)], 'store')
BIGS_NACELLE = rooms.hall([('magazine', -1.3, -.36, -.85), ('gunnery', -2.05, -1.3, -1.6), ('guns', -2.8, -2.05, -2.4), ('magazine', -4.25, -2.8, -3.9)], xc=3.02, landing=-.36)

BIGS_CFG = dict(podf=1, ribs=(2.8, 1.4, 0, -1.4, -2.8), extra=bigs_extra, doors=[-.6], climb=-3.1, guns=[g for g in BIGS_GUNS if g[0]],
                kinds={0: [(BIGS_HOME, BIGS_WORK)], 1: [(BIGS_NACELLE, BIGS_NACELLE)]},
                spots={0: [(3.4, -1.6), (-3.45, -2.2), (0, -3.95), (2.75, .35), (-2.9, .2), (4.0, .3)], 1: [(.3, 4.3), (-1.7, 2.0), (1.7, -1.5), (3.02, -2.0)]})
def bigs_floor(b, S, f):
    BIGS_CFG['tbl'] = TBL(S, BIGS_ROWS, .5)
    wing, nac = S.pods
    BIGS_CFG['pods'] = clamp_pods(S, [wing]); BIGS_CFG['pods_up'] = [nac]
    deck(b, S, f, BIGS_CFG)
def bigs_people(b, S, f): crowd(b, S, f, BIGS_CFG['spots'])

# ================================================================= BIG TRANSPORTER
# The freighter: a wide hold holding the 4 x 8 grid under three rows of cargo hatches, a cab in front, two sponsons either side (cargo, one deck)
# with the guns: two on the front sponson, one on the rear. Four engines: two on each floor.
BIGT_ROWS = [(0, .1, .3, 1.1), (6.25, 0, .2, 1.3), (4.7, -.3, .05, 1.6), (4.2, -.42, 0, 1.62), (-4.75, -.42, 0, 1.62), (0, -.25, .05, 1.78)]
BIGT_TOP = 1.0
BIGT_GUNS = [(sx * 4.1, y) for sx in (-1, 1) for y in (3.0, 1.1, -2.4)]

def bigt_hull(b, S):
    tbl = TBL(S, BIGT_ROWS, .7)
    H = tier_hull(b, S, tbl)
    sensor(b, 0, 5.6, H.roof(5.6) - .02, .3, .35)
    for i, j in ((6, 7), (8, 9)):
        bridge(b, H, i, j, 6.0, 4.6, 3, .35, .6)
    bands = [(3.8, 2.05), (1.55, -.35), (-.55, -2.45), (-2.65, -3.65)]
    plates(b, H, tbl, .15, bands, edge=.24); hatches(b, H, tbl, .15, bands[:3], .24)
    with b.flat(): decal_rect(b, (0, .1, H.roof(0) + .005), (.1, 7.6), (0, 0, 1), 'metal_black')
    seams(b, H, tbl, (4.35,))
    crane(b, H, flat(tbl, 0) - .1, 4.1, -3.7, 1.8, .9)
    stern(b, S, H, tbl, -3.9, 1.0)
    def side():
        for poly in S.pods: pod_loft(b, [(max(x, 3.3), y) for x, y in poly], BIGT_TOP, inset=.22)
        panel(b, [(3.62, 2.55), (4.45, 2.55), (4.45, 1.55), (3.62, 1.55)], BIGT_TOP); panel(b, [(3.62, -.75), (4.4, -.75), (4.45, -1.8), (3.62, -1.8)], BIGT_TOP); panel(b, [(3.62, -3.0), (4.45, -3.0), (4.45, -3.95), (3.62, -3.95)], BIGT_TOP)
        for y in (3.72, .62, -4.25): rcs(b, 4.3, y, BIGT_TOP)
    b.sym(side)
    nav_lights(b, 4.4, (3.5, -4.0), BIGT_TOP)
    return H, mounts(b, BIGT_GUNS, BIGT_TOP, .3)

def bigt_detail(b, S):
    detail(b, S, [(3.65, 0.6, 4.55, 3.6, BIGT_TOP, .8, .9, .1), (3.65, -4.0, 4.55, -.6, BIGT_TOP, .8, .9, .1), (.2, -4.4, 1.0, -3.5, 1.65, 1.0, .9), (2.6, 4.6, 3.1, 5.8, 1.5, .8, .9)],
           [(x, y, .5) for x, y in BIGT_GUNS], 160, antenna=(1.4, 5.2, 1.5))

def bigt_extra(K, f):
    """The grid is the hold; round it on deck 1 are rooms: the crew's on the right, freight and stores on the left. Deck 2 has only a walkway beside the grid, the bridge is its nose."""
    P, u, S = K.P, K.u, K.P.S
    if f == 0:
        rooms.column(K, S, 1, 1, K.hx + .3, K.wall, [('lounge', 3.2, 4.06, 3.6), ('mess', 2.4, 3.2, 2.7)]); rooms.column(K, S, 1, 1, K.hx + .3, K.wall, [('med', 1.1, 2.0, 1.5), ('suits', .22, 1.1, .6)])
        rooms.column(K, S, 1, 1, K.hx + .3, K.wall, [('store', -1.2, -.22, -.7), ('store', -2.2, -1.2, -1.7)]); rooms.column(K, S, 1, 1, K.hx + .3, K.wall, [('hold', -4.0, -2.6, -3.3)])
        rooms.column(K, S, -1, 1, K.hx + .3, K.wall, [('hold', 2.4, 4.06, 3.2)]); rooms.column(K, S, -1, 1, K.hx + .3, K.wall, [('store', .7, 2.0, 1.4), ('store', -.6, .7, 0)])
        rooms.column(K, S, -1, 1, K.hx + .3, K.wall, [('hold', -2.2, -1.2, -1.7)]); rooms.column(K, S, -1, 1, K.hx + .3, K.wall, [('hold', -4.0, -2.6, -3.3)])
        for e, kind in ((1, 'servers'), (-1, 'air')): rooms.column(K, S, e, 1, K.W / 2 + K.t, K.wall, [(kind, 4.44, 5.7, 'rear')], wall=False)
        P.machine(0, 6.25, 6.0, 3.2, 2.4, glow='trim_glow')                                                              # the sensors' bay in the nose, shut
        for e in (-1, 1): P.tank(e * u(6.5), 6.2, r=1.1, h=2.8, m='mod_engine', glow='trim_glow'); P.walk(min(e * 2.3, e * 3.3), 4.12, max(e * 2.3, e * 3.3), 4.42)
        P.lamps(-1.9, -3.9, 1.9, 4.2, 'cool', 13)
    else:
        for y0, y1, r, l in ((3.9, 2.2, 'racks', 'lockers'), (1.9, .2, 'tools', 'racks'), (-.1, -.6, 'servers', 'servers'), (-1.3, -2.6, 'racks', 'racks'), (-2.9, -4.0, 'lockers', 'tools')):
            rb(P, K, y0, y1, r, .8, 2.0); lb(P, K, y0, y1, l, .8, 2.0)
        for e, kind in ((1, 'briefing'), (-1, 'office')): rooms.column(K, S, e, 1, .16, K.wall, [(kind, 4.46, 5.34, 4.9)])
        P.walk(-.16, 4.42, .16, 5.38)
        rooms.bridge(K, S, 5.38, 6.42, crew=4)
        P.lamps(-2.2, -3.9, 2.2, 4.2, 'cool', 13)

BIGT_CFG = dict(podf=1, engine_hall=True, ribs=(4.0, 1.0, -1.0, -4.0), extra=bigt_extra, doors=[2.2, -2.4],
                kinds={0: [(rooms.hall([('cabin', 2.6, 3.8, 3.3), ('cabin', 1.4, 2.6, 1.85), ('bath', .55, 1.4, 1.0)], xc=3.6), rooms.hall([('workshop', 2.6, 3.8, 3.3), ('power', 1.4, 2.6, 1.85), ('air', .55, 1.4, 1.0)], xc=3.6)),
                           (rooms.hall([('captain', -1.5, -.55, -1.0), ('office', -2.3, -1.5, -1.9), ('gym', -3.3, -2.3, -2.9), ('garden', -4.3, -3.3, -3.8)], xc=3.6),
                            rooms.hall([('fuel', -2.0, -.55, -1.2), ('fuel', -4.08, -2.0, -3.0)], xc=3.6))]},
                spots={0: [(2.2, 4.2), (-2.2, 1.0), (1.0, -3.95), (2.6, 2.8), (-2.55, 3.3), (4.0, -1.2), (3.6, .9)], 1: [(.3, 5.7), (-2.2, -1.0), (1.2, 4.9)]})
def bigt_floor(b, S, f):
    BIGT_CFG['tbl'] = TBL(S, BIGT_ROWS, .7); BIGT_CFG['guns'] = BIGT_GUNS
    BIGT_CFG['pods'] = clamp_pods(S, S.pods)
    deck(b, S, f, BIGT_CFG)
def bigt_people(b, S, f): crowd(b, S, f, BIGT_CFG['spots'])

# ================================================================= MAX
# The line ship: a long body holding the 5 x 8 grid, a big gun pod either side on two struts (two decks, four guns in a column), two more guns on the
# nose shoulders: ten. Four engines. Airlocks on the ledges at the waist.
MAX_ROWS = [(0, .1, .3, 1.0), (6.75, 0, .22, 1.2), (5.5, -.2, .1, 1.45), (4.6, -.42, 0, 1.65), (-4.625, -.42, 0, 1.65), (0, -.25, .05, 1.85)]
MAX_TOP = 1.42
MAX_GUNS = [(sx * 5.375, y) for sx in (-1, 1) for y in (3.2, 1.2, -.8, -2.8)] + [(-1.15, 5.3), (1.15, 5.3)]

def max_hull(b, S):
    tbl = TBL(S, MAX_ROWS, .7)
    H = tier_hull(b, S, tbl)
    spine(b, H, 2.95, -2.9, .35, .13)
    tower(b, H, 2.98, 3.95, .52, .3)
    seams(b, H, tbl, (4.35, 1.3, -1.3))
    lifeboats(b, S, (3.3, 1.1, -.6, -1.4, -3.3))
    sensor(b, 0, 6.3, H.roof(6.3) - .02, .3, .35)
    for i, j in ((6, 7), (8, 9)):
        bridge(b, H, i, j, 6.6, 5.7, 2, .35, .6)
        portholes(b, H, i, j, 3.5, -2.0, 4, .35, .6)
    plates(b, H, tbl, .6, [(3.7, 1.42), (1.18, -1.18), (-1.42, -2.9)])
    stern(b, S, H, tbl, -3.5, 1.2)
    def side():
        struts(b, S, .55)
        for poly in S.pods: pod_loft(b, poly, MAX_TOP, inset=.3)
        for y0, y1 in ((2.55, 1.85), (.55, -.15), (-1.45, -2.15)):                     # armour between the guns, a joint down its middle
            for x0, x1 in ((4.62, 5.28), (5.5, 6.14)): panel(b, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], MAX_TOP)
        for y in (4.12, -3.6): rcs(b, 5.8, y, MAX_TOP)
    b.sym(side)
    nav_lights(b, 6.2, (4.0, -3.5), MAX_TOP)
    return H, mounts(b, MAX_GUNS[:8], MAX_TOP, .25) + mounts(b, MAX_GUNS[8:], H.roof(5.3), .4)

def max_detail(b, S):
    detail(b, S, [(.45, -4.2, 1.5, -3.0, 1.65, 1.0, .7), (4.4, -3.8, 6.4, 4.2, MAX_TOP, .8, .5, .1), (1.8, 4.3, 2.8, 5.4, 1.4, .8, .5), (.5, 2.4, .6, 2.9, 1.65, .6, .0)],
           [(x, y, .5) for x, y in MAX_GUNS], 180, antenna=(.3, -2.9, 1.65), dish=(-1.5, -4.0, 1.8))

def max_extra(K, f):
    """Deck 1: rooms on both sides of the grid between it and the hull. Deck 2 has only a walkway there; the bridge is its nose."""
    P, u, S = K.P, K.u, K.P.S
    side = lambda e, *rows: rooms.column(K, S, e, 1, K.hx + .3, K.wall, rows)
    if f == 0:
        side(1, ('servers', 2.19, 4.06, 3.0)); side(1, ('suits', .52, 1.69, 1.1)); side(1, ('store', -2.06, .08, -1.0)); side(1, ('hold', -4.0, -2.56, -3.2))
        side(-1, ('hold', 2.19, 4.06, 3.0)); side(-1, ('store', -.6, 1.69, .6)); side(-1, ('air', -2.06, -1.22, -1.7)); side(-1, ('hold', -4.0, -2.56, -3.2))
        for e in (-1, 1):
            rooms.column(K, S, e, 1, K.W / 2 + K.t, K.wall, [('gunnery', 4.44, 5.6, 'rear')], wall=False)                 # under the two guns on the nose
            P.walk(min(e * 2.8, e * 3.5), 4.12, max(e * 2.8, e * 3.5), 4.42); P.tank(e * u(6.0), 6.35, r=1.1, h=2.8, m='mod_engine', glow='trim_glow')
        P.machine(0, 6.35, 6.0, 3.2, 2.4, glow='trim_glow')                                                              # the sensors' bay, shut
        P.lamps(-2.4, -3.9, 2.4, 4.2, 'cool', 13)
    else:
        for y0, y1, r, l in ((3.8, 2.0, 'racks', 'lockers'), (1.7, .2, 'suits', 'tools'), (-.1, -.6, 'servers', 'servers'), (-1.3, -3.6, 'lockers', 'racks')):
            rb(P, K, y0, y1, r, .45, 2.0); lb(P, K, y0, y1, l, .45, 2.0)
        for e, kind in ((1, 'briefing'), (-1, 'office')): rooms.column(K, S, e, 1, .16, K.wall, [(kind, 4.46, 5.4, 4.95)])
        P.walk(-.16, 4.42, .16, 5.44)
        rooms.bridge(K, S, 5.44, 6.5, crew=4)
        P.lamps(-2.4, -3.9, 2.4, 4.2, 'cool', 13)

MAX_ARMS = rooms.hall([('magazine', 2.5, 3.6, 2.7), ('gunnery', 1.85, 2.5, 2.1), ('magazine', .55, 1.85, 1.65), ('guns', -.2, .55, .1), ('magazine', -1.5, -.2, -.4), ('gunnery', -2.15, -1.5, -1.9), ('magazine', -3.65, -2.15, -3.3)],
                      xc=4.53, landing=3.6)
MAX_CFG = dict(podf=2, engine_hall=True, ribs=(3.8, -3.0), extra=max_extra,
               kinds={0: [(rooms.hall([('cabin', 2.6, 3.7, 3.0), ('cabin', 1.5, 2.6, 2.2), ('bath', .6, 1.5, 1.2), ('gym', -.6, .6, 0), ('garden', -1.6, -.6, -1.2), ('captain', -2.7, -1.6, -2.0), ('servers', -3.65, -2.7, -3.2)],
                                      [('lounge', 2.12, 3.7, 2.8), ('mess', .0, 1.76, .9), ('med', -1.0, .0, -.4), ('cabin', -2.13, -1.0, -1.7), ('hold', -3.65, -2.49, -3.0)], y=(-3.65, 3.95)),
                           rooms.hall([('store', 2.4, 3.7, 2.9), ('power', 1.0, 2.4, 1.5), ('fuel', -2.2, 1.0, -.4), ('air', -3.65, -2.2, -2.8)],
                                      [('hold', 2.12, 3.7, 2.8), ('workshop', .5, 1.76, 1.1), ('guns', -2.13, .5, -.8), ('store', -3.65, -2.49, -3.0)], y=(-3.65, 3.95)))],
                      1: [(MAX_ARMS, MAX_ARMS)]},
               spots={0: [(2.65, 1.2), (-2.65, 3.0), (0, -4.2), (5.0, 1.0), (5.38, -.8), (-5.38, 1.2), (3.2, 3.2)], 1: [(.3, 5.8), (-2.65, 1.0), (1.4, 4.85)]})
def max_floor(b, S, f):
    MAX_CFG['tbl'] = TBL(S, MAX_ROWS, .7); MAX_CFG['guns'] = MAX_GUNS[:8]
    deck(b, S, f, MAX_CFG)
def max_people(b, S, f): crowd(b, S, f, MAX_CFG['spots'])

# ================================================================= MAX SPEED
# The long dart: a needle body holding the 4 x 6 grid, a swept pod (one deck) with a fin on its outer flank either side, four guns on each pod,
# eight engines: four on each floor. The widest stern of the fleet.
MAXS_ROWS = [(0, .12, .28, .95), (6.62, .02, .2, 1.1), (4.5, -.25, .1, 1.4), (3.3, -.42, 0, 1.6), (-3.6, -.42, 0, 1.6), (0, -.25, .05, 1.8)]
MAXS_TOP = .95
MAXS_GUNS = [(sx * x, y) for sx in (-1, 1) for x, y in ((4.8, 4.2), (4.4, 2.0), (4.4, -.2), (4.4, -2.4))]

def maxs_hull(b, S):
    tbl = TBL(S, MAXS_ROWS, .4)
    H = tier_hull(b, S, tbl)
    spine(b, H, 3.2, -2.9, .3, .12)
    sensor(b, 0, 5.2, H.roof(5.2) - .02, .28, .32)
    for i, j in ((6, 7), (8, 9)):
        bridge(b, H, i, j, 6.0, 4.8, 3, .35, .6)
        portholes(b, H, i, j, 2.8, -1.8, 3, .35, .6)
    plates(b, H, tbl, .5, [(1.25, -.35)])
    b.sym(lambda: intake(b, 1.12, 1.4, 3.05, 1.05, H.roof(2.0), .2))                          # eight engines breathe through two wide scoops
    radiators(b, H, .5, flat(tbl, -1) - .05, -.5, -2.75, 7)
    roof_plate(b, H, -.24, .24, 4.3, 3.6, 'paint_2_dark', 'paint_2')
    seams(b, H, tbl, (4.45, 3.35, -.42))
    stern(b, S, H, tbl, -3.1, 1.6)
    def side():
        struts(b, S, .45)
        for poly in S.pods: pod_loft(b, poly, MAXS_TOP, inset=.24, strip=False)
        for y0, y1 in ((3.65, 2.55), (1.45, .35), (-.75, -1.85), (-2.95, -3.55)): panel(b, [(4.02 if y0 < 2 else 4.5, y0), (4.86, y0), (4.9, y1), (3.85 if y0 < 2 else 4.2, y1)], MAXS_TOP)
        for y in (5.2, -3.75): rcs(b, 4.9 if y > 0 else 4.35, y, MAXS_TOP, .8)
        for f in S.fins: blade(b, f, .3, .6, .95, 'paint_2_dark', 'paint_2')
    b.sym(side)
    nav_lights(b, 5.0, (3.0,), MAXS_TOP)
    return H, mounts(b, MAXS_GUNS, MAXS_TOP, .25)

def maxs_detail(b, S):
    detail(b, S, [(.4, -3.4, 1.5, -2.2, 1.6, 1.0, .7), (3.7, -3.6, 5.0, 3.2, MAXS_TOP, .8, .5, .1), (.45, 3.6, .9, 4.0, 1.4, .6, .4)],
           [(x, y, .5) for x, y in MAXS_GUNS], 200, antenna=(.25, -2.5, 1.6), strut_z=.45)

def maxs_extra(K, f):
    """Beside the grid there is only a corridor with things on the wall: people live in the right pod, the ship's own things are in the left, the bridge is deck 2's nose."""
    P, u = K.P, K.u
    if f == 0:
        rb(P, K, 2.6, 1.8, 'suits', .9, 2.2); rb(P, K, 1.1, .25, 'lockers', .6, 2.0); rb(P, K, -.5, -1.6, 'tools', .7, 1.8); rb(P, K, -2.35, -3.0, 'pipes', .7, 2.4)
        lb(P, K, 2.6, 1.8, 'racks', .7, 1.8); lb(P, K, 1.1, -.5, 'servers', .6, 2.0); lb(P, K, -1.2, -1.65, 'racks', .7, 1.8); lb(P, K, -2.35, -3.0, 'pipes', .7, 2.4)
        P.machine(0, 5.1, 6.0, 4.0, 2.4, glow='trim_glow'); P.tank(0, 5.8, r=1.0, h=2.8, m='mod_engine', glow='trim_glow')                       # the sensors' bay, shut
        P.lamps(-2.0, -3.2, 2.0, 3.2, 'cool', 13)
    else:
        for y0, y1, r, l in ((2.7, 1.3, 'racks', 'lockers'), (1.0, -.4, 'tools', 'servers'), (-1.3, -2.8, 'lockers', 'racks')):
            rb(P, K, y0, y1, r, .46, 2.0); lb(P, K, y0, y1, l, .46, 2.0)
        rooms.bridge(K, P.S, 3.5, 4.95, crew=6)
        P.lamps(-2.0, -3.2, 2.0, 3.2, 'warm', 13)

def maxs_pod(outer, inner):
    """A swept pod: rooms either side of its corridor, and the forward guns' crew in its nose, through a door at the corridor's end."""
    main = rooms.hall(outer, inner, xc=4.41, y=(-3.6, 3.2))
    def draw(K, S, poly, e, ways):
        main(K, S, poly, e, ways)
        cut = kit.offset_poly(poly, S.wall)
        rooms.column(K, S, e, -1, span(cut, 4.4)[1], lambda y: span(cut, y)[0], [('gunnery', 3.24, 4.4, ('rear', 4.6))], wall=False)
    return draw

MAXS_CFG = dict(podf=1, ribs=(2.4, 1.2, -.4, -1.2, -3.2), extra=maxs_extra,
                kinds={0: [(maxs_pod([('lounge', 2.1, 3.2, 2.7), ('mess', .9, 2.1, 1.6), ('cabin', -.2, .9, .35), ('cabin', -1.3, -.2, -.85), ('gym', -2.4, -1.3, -1.8), ('garden', -3.45, -2.4, -2.9)],
                                     [('store', 1.62, 2.2, 1.9), ('captain', .35, 1.26, .8), ('med', -.75, .35, -.2), ('bath', -1.82, -.75, -1.3), ('office', -3.45, -2.18, -2.9)]),
                            maxs_pod([('hold', 2.1, 3.2, 2.7), ('workshop', .9, 2.1, 1.6), ('power', -.6, .9, .1), ('fuel', -2.2, -.6, -1.3), ('fuel', -3.45, -2.2, -2.9)],
                                     [('servers', 1.62, 2.2, 1.9), ('store', .1, 1.26, .7), ('guns', -1.82, .1, -.8), ('air', -3.45, -2.18, -2.9)]))]},
                spots={0: [(2.15, 2.4), (-2.15, -.8), (0, -3.95), (4.4, .5), (4.9, 1.2), (-4.4, -1.0)], 1: [(.3, 4.0), (-2.1, 1.5), (2.1, -1.5)]})
def maxs_floor(b, S, f):
    MAXS_CFG['tbl'] = TBL(S, MAXS_ROWS, .4); MAXS_CFG['guns'] = MAXS_GUNS
    deck(b, S, f, MAXS_CFG)
def maxs_people(b, S, f): crowd(b, S, f, MAXS_CFG['spots'])

# ================================================================= MAX TRANSPORTER
# The liner of the freight lanes: a great hold three decks high holding the 5 x 9 grid, a long cab in front, two cargo pods either side on four
# struts (two decks), four guns on each side, six engines: two on each floor. Roof of hatches.
MAXT_ROWS = [(0, .1, .3, 1.15), (7.5, 0, .2, 1.5), (6.25, -.3, .1, 1.95), (5.5, -.45, 0, 2.3), (-5.375, -.45, 0, 2.3), (0, -.25, .05, 2.42)]
MAXT_TOP = 1.42
MAXT_GUNS = [(sx * 5.9, y) for sx in (-1, 1) for y in (3.7, 1.6, -1.4, -3.9)]

def maxt_hull(b, S):
    tbl = TBL(S, MAXT_ROWS, .7)
    H = tier_hull(b, S, tbl, zwmin=1.95)
    sensor(b, 0, 7.2, H.roof(7.2) - .02, .32, .38)
    for i, j in ((6, 7), (8, 9)):
        bridge(b, H, i, j, 7.4, 6.0, 3, .35, .6)
    bands = [(4.95, 2.6), (1.95, -.4), (-.6, -2.95), (-3.15, -4.45)]
    plates(b, H, tbl, .15, bands, edge=.24); hatches(b, H, tbl, .15, bands[:3], .24)
    with b.flat(): decal_rect(b, (0, .2, H.roof(0) + .005), (.1, 9.4), (0, 0, 1), 'metal_black')
    seams(b, H, tbl, (5.5,))
    crane(b, H, flat(tbl, 0) - .1, 5.1, -4.5, 2.28, -1.1)
    lifeboats(b, S, (4.6, 2.5, -.7, -2.9))
    stern(b, S, H, tbl, -4.7, 1.2)
    def side():
        struts(b, S, .55)
        for poly in S.pods: pod_loft(b, poly, MAXT_TOP, inset=.24)
        for y0, y1 in ((3.05, 2.25), (-2.05, -3.2)):
            for x0, x1 in ((5.2, 5.82), (6.0, 6.56)): panel(b, [(x0, y0), (x1, y0), (x1, y1), (x0, y1)], MAXT_TOP)
        for y in (4.55, .8, -.4, -5.35): rcs(b, 6.2, y, MAXT_TOP)
    b.sym(side)
    nav_lights(b, 6.5, (4.2, -4.8), MAXT_TOP)
    return H, mounts(b, MAXT_GUNS, MAXT_TOP, .25)

def maxt_detail(b, S):
    detail(b, S, [(5.15, 0.9, 6.45, 4.4, MAXT_TOP, .8, .9, .1), (5.15, -5.0, 6.45, -.4, MAXT_TOP, .8, .9, .1), (.4, -5.4, 1.5, -4.3, 2.3, 1.0, .9), (2.7, 6.0, 3.3, 7.2, 1.9, .8, .9)],
           [(x, y, .5) for x, y in MAXT_GUNS], 220, antenna=(1.7, 7.0, 1.6), dish=(-1.6, -5.0, 2.3), strut_z=.55)

def maxt_extra(K, f):
    """Three decks. Deck 1: holds and stores between the grid and the hull, mess and lounge beside the lab. Deck 2: the officers in the nose. Deck 3: the bridge."""
    P, u, S = K.P, K.u, K.P.S
    side = lambda e, *rows: rooms.column(K, S, e, 1, K.hx + .3, K.wall, rows)
    if f == 0:
        side(1, ('store', 3.68, 4.56, 4.1)); side(1, ('hold', 1.68, 3.32, 2.4)); side(1, ('suits', .46, 1.32, .8)); side(1, ('hold', -1.7, .04, -.8)); side(1, ('hold', -3.7, -2.06, -2.9))
        side(-1, ('store', 3.68, 4.56, 4.1)); side(-1, ('hold', 1.68, 3.32, 2.4)); side(-1, ('store', -.6, 1.32, .5)); side(-1, ('hold', -3.7, -2.06, -2.9))
        for e, kind in ((1, 'mess'), (-1, 'lounge')):
            rooms.column(K, S, e, 1, K.W / 2 + K.t, K.wall, [(kind, 4.96, 6.2, 'rear')], wall=False); P.walk(min(e * 2.8, e * 3.6), 4.62, max(e * 2.8, e * 3.6), 4.92)
        P.machine(0, 7.2, 11.0, 3.6, 2.4, glow='trim_glow')                                                               # the sensors' bay, shut
        P.lamps(-2.4, -4.4, 2.4, 4.7, 'cool', 13)
        return
    for y0, y1, r, l in ((4.3, 2.6, 'racks', 'lockers'), (2.3, .3, 'tools', 'racks'), (-1.3, -3.0, 'racks', 'servers'), (-3.3, -4.5, 'lockers', 'tools')):
        rb(P, K, y0, y1, r, .6, 2.0); lb(P, K, y0, y1, l, .6, 2.0)
    P.lamps(-2.4, -4.4, 2.4, 4.7, 'cool', 13)
    if f == 1:
        rooms.column(K, S, 1, 1, .16, K.wall, [('captain', 6.8, 7.75, 7.2), ('med', 5.9, 6.8, 6.4), ('garden', 4.96, 5.9, 5.4)])
        rooms.column(K, S, -1, 1, .16, K.wall, [('office', 6.8, 7.75, 7.2), ('servers', 5.9, 6.8, 6.4), ('air', 4.96, 5.9, 5.4)])
        P.walk(-.16, 4.92, .16, 7.75)
    else:
        for e, kind in ((1, 'briefing'), (-1, 'office')): rooms.column(K, S, e, 1, .16, K.wall, [(kind, 4.96, 5.9, 5.45)])
        P.walk(-.16, 4.92, .16, 5.94)
        rooms.bridge(K, S, 5.94, 7.3, crew=5)

MAXT_CFG = dict(podf=2, engine_hall=True, ribs=(4.45, -4.6), extra=maxt_extra, kinds={
                    0: [(rooms.hall([('cabin', 3.1, 4.15, 3.55), ('cabin', 2.0, 3.1, 2.5), ('bath', .8, 2.0, 1.25)], [('hold', 1.68, 3.32, 2.5), ('store', .8, 1.32, 1.05)], y=(.8, 4.3)),
                         rooms.hall([('workshop', 2.6, 4.15, 3.1), ('power', .8, 2.6, 1.9)], [('servers', 1.68, 3.32, 2.5), ('hold', .8, 1.32, 1.05)], y=(.8, 4.3))),
                        (rooms.hall([('cabin', -1.8, -.75, -1.3), ('bath', -2.7, -1.8, -2.3), ('hold', -5.05, -2.7, -3.3)],
                                    [('hold', -1.7, -.75, -1.3), ('gym', -3.7, -2.06, -3.0), ('store', -5.05, -4.06, -4.6)], y=(-5.05, -.57)),
                         rooms.hall([('fuel', -2.6, -.75, -1.5), ('fuel', -5.05, -2.6, -3.2)], [('air', -1.7, -.75, -1.3), ('guns', -3.7, -2.06, -3.0), ('store', -5.05, -4.06, -4.6)], y=(-5.05, -.57)))],
                    1: [(rooms.hall([('magazine', 2.9, 3.98, 3.2), ('gunnery', 2.1, 2.9, 2.5), ('magazine', .8, 2.1, 1.2)], xc=5.17, landing=3.98),) * 2,
                        (rooms.hall([('magazine', -2.0, -.88, -1.7), ('hold', -3.2, -2.0, -2.6), ('magazine', -4.35, -3.2, -3.5), ('guns', -5.05, -4.35, -4.7)], xc=5.17, landing=-.88),) * 2]},
                spots={0: [(2.95, 4.7), (-2.65, 1.0), (0, -5.1), (2.0, 5.5), (5.88, 2.6), (-5.88, -3.0)], 1: [(0, 6.5), (-2.65, -1.0), (1.3, 7.1)], 2: [(.4, 6.5), (2.65, 2.0)]})
def maxt_floor(b, S, f):
    MAXT_CFG['tbl'] = TBL(S, MAXT_ROWS, .7); MAXT_CFG['guns'] = MAXT_GUNS
    deck(b, S, f, MAXT_CFG)
def maxt_people(b, S, f): crowd(b, S, f, MAXT_CFG['spots'])

DESIGNS = {'mids': (mids_hull, mids_detail, mids_floor, mids_people), 'midt': (midt_hull, midt_detail, midt_floor, midt_people),
           'bigs': (bigs_hull, bigs_detail, bigs_floor, bigs_people), 'bigt': (bigt_hull, bigt_detail, bigt_floor, bigt_people),
           'max': (max_hull, max_detail, max_floor, max_people), 'maxs': (maxs_hull, maxs_detail, maxs_floor, maxs_people),
           'maxt': (maxt_hull, maxt_detail, maxt_floor, maxt_people)}
