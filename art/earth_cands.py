# Earth Station candidates (2026-12-20): five looks to choose from, each drawn from its own answer to "what is this station for?".
# Not in catalog.FAMILIES and not exported: the chosen one gets a spec (art/specs/station_<id>.md) and moves into stations.py, the rest is deleted.
# Pictures: Blender -b --factory-startup -P <a wrapper that adds 'earth_cands' to catalog.FAMILIES and runs render_views.py> -- station_e1
# Shared rules (docs/design/11-models.md -> Human stations): 1 unit = 1 cell, nothing above TOP, the landing deck's middle is the origin (anchor `dock`).
import math, random
from kit import chamfer_rect
from shipkit import hexagon
from catalog import draw
from stations import dock, TOP

T = TOP

# ---------------------------------------------------------------- small helpers
def beam(b, x0, y0, x1, y1, z, w, h, m, top=None):
    """A bar from one point to another, its top at z."""
    L = math.hypot(x1 - x0, y1 - y0)
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z - h), rz=math.atan2(y1 - y0, x1 - x0)): b.box(0, 0, 0, L, w, h, m, top=top)

def lattice(b, x0, y0, x1, y1, z, w=1.4, m='station_grey', d='station_dark'):
    """An open truss: two rails, ties and diagonals, so the dark shows through."""
    L = math.hypot(x1 - x0, y1 - y0); n = max(2, int(L / (w * 1.3)))
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z), rz=math.atan2(y1 - y0, x1 - x0)):
        for s in (-1, 1): b.box(0, s * w / 2, -.26, L, .24, .26, m)
        for k in range(n + 1): b.box((-L / 2 + L * k / n) * .998, 0, -.2, .16, w - .26, .12, d)
        for k in range(n):
            xa = -L / 2 + L * (k + .5) / n; s = 1 if k % 2 else -1
            with b.at((xa, 0, -.17), rz=s * math.atan2(w - .3, L / n)): b.box(0, 0, 0, math.hypot(L / n, w - .3) - .3, .12, .08, d)

def tube(b, p0, p1, r, m='hull_light', band='trim_orange', every=5.0, segs=10):
    """A pressurised or covered tube with a band every few cells."""
    L = math.dist(p0, p1); n = int(L / every); prof, mats = [(0, r)], []
    for k in range(1, n + 1):
        t = k / (n + 1); e = .22 / L
        prof += [(t - e, r), (t - e, r * 1.09), (t + e, r * 1.09), (t + e, r)]; mats += [m, band, band, band]
    prof.append((1, r)); mats.append(m)
    b.lathe(p0, p1, prof, segs, mats)

def dashes(b, x0, y0, x1, y1, z, n, wid=.3, m='window', fill=.55):
    """A row of flat marks on a roof or deck: skylights, lane marks."""
    L = math.hypot(x1 - x0, y1 - y0); s = L / n
    with b.at(((x0 + x1) / 2, (y0 + y1) / 2, z + .012), rz=math.atan2(y1 - y0, x1 - x0)):
        for k in range(n):
            c = -L / 2 + (k + .5) * s; h = s * fill / 2
            b.decal([(c - h, -wid / 2, 0), (c + h, -wid / 2, 0), (c + h, wid / 2, 0), (c - h, wid / 2, 0)], m, (0, 0, 1))

def seams(b, x0, y0, x1, y1, z, nx, ny, m='station_grey', w=.09):
    """Plate seams on a big deck, so it reads as built from plates, not as one flat shape."""
    for k in range(1, nx):
        x = x0 + (x1 - x0) * k / nx
        b.decal([(x - w / 2, y0, z + .008), (x + w / 2, y0, z + .008), (x + w / 2, y1, z + .008), (x - w / 2, y1, z + .008)], m, (0, 0, 1))
    for k in range(1, ny):
        y = y0 + (y1 - y0) * k / ny
        b.decal([(x0, y - w / 2, z + .008), (x1, y - w / 2, z + .008), (x1, y + w / 2, z + .008), (x0, y + w / 2, z + .008)], m, (0, 0, 1))

def lamp(b, x, y, z, m='lamp_y', s=.3): b.box(x, y, z, s, s, .08, m)

def hexmark(b, x, y, z, r, m='hazard', w=.3):
    o, i = hexagon(r, x, y, math.pi / 6), hexagon(r - w, x, y, math.pi / 6)
    for k in range(6): b.decal([(*o[k], z + .012), (*o[(k + 1) % 6], z + .012), (*i[(k + 1) % 6], z + .012), (*i[k], z + .012)], m, (0, 0, 1))

def heap(b, x, y, z, sx, sy, h, seed):
    """A heap of ore in a bin."""
    rnd = random.Random(seed)
    with b.allow_clip():
        b.ico(1, 1, lambda c, n, i: None if n.z < -.1 else ('rock_light' if rnd.random() < .18 else ('rock_dark' if rnd.random() < .3 else 'rock')), jitter=.22, scale=(sx, sy, h), seed=seed, center=(x, y, z))

# ================================================================ 1. FOUNDRY
# Job: the player's first loop is "dig iron, sell it here". So the station is the place where rock becomes steel for Earth, and it shows
#   that loop as a line you can read from above: ore in at one end, heat in the middle, cold steel out the other end.
# Look: a long pier, south to north. South: three open ore bins with heaps of rock under a yellow unloading bridge, two hauler berths.
#   A covered conveyor runs north past the landing deck (the middle, with the control tower and the Exchange office) into the furnace
#   hall: three crucibles with a slit of fire, a rolling mill, and steel slabs that leave it hot and cool to grey on a roller table,
#   ending in a launch rail that throws them down to Earth. The heat leaves through two great combs of radiator sheets beside the hall.
#   Crew tubes hang on an arm to the east, away from the heat.
# Never: a ring, symmetry north to south, a glow bigger than the furnace slits and the hot slabs.
def foundry(b):
    b.box(0, 1, T - 3.4, 9, 110, 1.2, 'station_dark')                                             # the keel girder everything hangs on
    for y in range(-52, 56, 6): b.box(0, y, T - 3.5, 11, .8, 1.1, 'station_grey')
    # --- the landing deck
    dock(b, chamfer_rect(0, 0, 28, 26, 3), z=T - .4, lamps=2.6)
    b.prism(chamfer_rect(0, 0, 30, 28, 3.6), T - 2.2, T - 1.5, 'station_grey')
    for sx in (-1, 1):                                                                            # approach chevrons from east and west
        for k in range(3):
            x = sx * (10.5 - k * 1.6)
            b.decal([(x, -1.6, T - .388), (x - sx * 1.2, 0, T - .388), (x, 1.6, T - .388), (x - sx * .5, 1.6, T - .388), (x - sx * 1.7, 0, T - .388), (x - sx * .5, -1.6, T - .388)][::sx], 'station_white', (0, 0, 1))
    # control tower and the Exchange office on the deck's north-east corner
    b.prism(hexagon(2.4, 17.5, 9), T - 2.6, T - .7, 'station_grey', top='station_white', inset=.15)
    b.prism(hexagon(2.6, 17.5, 9), T - .7, T - .2, 'glass_dark', top='station_white')
    b.prism(hexagon(1.2, 17.5, 9), T - .2, T - .05, 'metal_mid', top='metal_light')
    lamp(b, 17.5, 9, T - .05, 'lamp_r')
    b.box(18, -6.5, T - 2.4, 6, 11, 1.7, 'station_white', top='station_grey', bevel=.15)
    dashes(b, 16.6, -11, 16.6, -2, T - .7, 7, .5); dashes(b, 19.4, -11, 19.4, -2, T - .7, 7, .5)
    b.box(18, -.6, T - .7, 5.4, .5, .12, 'trim_orange')
    # --- crew arm to the east
    lattice(b, 21, 2, 34, 2, T - 1.0, 1.6)
    for k, x in enumerate((25.5, 29.2, 32.9)):
        tube(b, (x, -5.5, T - 1.5), (x, 9.5, T - 1.5), 1.45, every=7)
        dashes(b, x, -4.5, x, 8.5, T - .06, 9, .35)
    b.box(29.2, 2, T - 2.9, 10.5, 2.2, .5, 'station_grey')
    lamp(b, 35, 2, T - .9, 'lamp_g')
    # --- south: ore in
    b.box(0, -38, T - 2.2, 32, 28, 1.0, 'station_grey', top='station_dark', chamfer=2)
    for k, x in enumerate((-9.5, 0, 9.5)):
        b.ring(chamfer_rect(x, -39, 8, 15, 1.2), chamfer_rect(x, -39, 6.8, 13.8, .9), T - 1.2, T - .25, 'metal_dark', top='trim_orange')
        b.box(x, -39, T - 1.2, 6.8, 13.8, .1, 'metal_black')
        heap(b, x, -39 + (k - 1) * 1.5, T - 1.15, 2.9 - k * .5, 5.6 - k * 1.2, .85 - k * .12, 11 + k)
    for y in (-47.6, -30.4): beam(b, -15.5, y, 15.5, y, T - .12, .5, .5, 'metal_dark', top='metal_mid')     # the bridge crane's rails
    beam(b, 3.2, -48, 3.2, -30, T, 1.4, .35, 'furn_yellow', top='hazard')
    b.box(3.2, -41.5, T - .5, 2.2, 2.2, .5, 'metal_dark', top='furn_yellow')
    for sx in (-1, 1):                                                                            # hauler berths
        b.box(sx * 22, -45, T - 1.9, 10, 10, .9, 'station_grey', top='runway', chamfer=1.2)
        hexmark(b, sx * 22, -45, T - 1.0, 3.2)
        for dx in (-4, 4):
            for dy in (-4, 4): lamp(b, sx * 22 + dx, -45 + dy, T - 1.0, 'lamp_b', .28)
        b.anchor('berth', (sx * 22, -45, T - 1.0))
    lamp(b, 0, -53.5, T - 1.1, 'lamp_r', .4)
    # the covered conveyor: bins -> past the deck -> furnace hall
    for p0, p1 in (((-9.5, -31, T - 1.0), (-18.5, -25, T - 1.0)), ((-18.5, -25, T - 1.0), (-18.5, 19, T - 1.0)), ((-18.5, 19, T - 1.0), (-9, 24.5, T - 1.0))):
        tube(b, p0, p1, .95, 'hull_mid', every=4.4, segs=8)
    seams(b, -4, -24, 4, -14, T - 2.2, 2, 4, 'station_grey'); b.pipe([(2.6, -24, T - 2.0), (2.6, -13.5, T - 2.0)], .3, 'metal'); b.pipe([(-2.6, -24, T - 2.0), (-2.6, -13.5, T - 2.0)], .22, 'trim_orange')
    for y in range(-22, 19, 8): b.box(-18.5, y, T - 3.2, 1.2, 1.2, 1.4, 'station_dark')
    beam(b, -18.5, 0, -15, 0, T - 2.2, 1, .6, 'station_dark')
    # --- north: the furnace hall
    b.box(0, 28, T - 2.2, 24, 26, 1.2, 'station_grey', top='station_dark', chamfer=1.5)
    seams(b, -11, 16.5, 11, 29, T - 1.0, 5, 3); seams(b, -14.5, -51, 14.5, -25, T - 1.2, 1, 1)
    for x in (-7, 0, 7):
        b.lathe((x, 23, T - 1.0), (x, 23, T - .1), [(0, 3.0), (.3, 3.0), (.3, 3.2), (.5, 3.2), (.5, 3.0), (.85, 3.0), (1, 2.4)], 12,
                ['metal_dark', 'trim_orange', 'trim_orange', 'trim_orange', 'metal_dark', 'metal_mid'], cap1='metal_black')
        b.prism(hexagon(1.7, x, 23), T - .12, T - .07, 'light_orange')                                  # the melt, half under its lid
        b.prism([(x - 2.3, 22.6), (x + 2.3, 22.6), (x + 1.6, 24.9), (x - 1.6, 24.9)], T - .1, T - .03, 'metal_dark', top='metal_mid')
        b.pipe([(x, 26, T - .7), (x, 29.5, T - .7)], .35, 'metal')
    b.box(0, 33.5, T - 1.0, 21, 8, .8, 'station_white', top='station_grey', bevel=.15)                # the rolling mill
    for x in (-7, 0, 7): b.vents(x, 33.5, T - .2, 4, 5, 5)
    # steel out: slabs on the roller table, hot to cold
    b.box(0, 46, T - 1.6, 5, 17, .5, 'station_dark', top='metal_dark')
    for k in range(13): b.box(0, 38.6 + k * 1.25, T - 1.1, 4.4, .3, .1, 'metal_mid')
    for k, m in enumerate(('light_orange', 'trim_orange', 'mod_laser', 'metal_dark', 'metal_mid')):
        b.box(0, 39.4 + k * 3.1, T - 1.0, 3.2, 2.2, .35, m)
    for sx in (-1, 1):                                                                            # the cold slab yard
        b.box(sx * 9.5, 46.5, T - 1.9, 11, 12, .7, 'station_grey', top='station_dark', chamfer=1)
        for i in range(3):
            for j in range(4):
                h = .35 * (1 + (i * 2 + j + (sx > 0)) % 3)
                b.box(sx * (6.3 + i * 3.2), 42 + j * 3.0, T - 1.2, 2.7, 2.2, h, 'metal' if (i + j) % 3 else 'metal_mid', top='metal_mid' if (i * j) % 2 else None)
    # the launch rail to Earth
    for sx in (-1, 1): beam(b, sx * 1.3, 54.5, sx * 1.3, 62, T - .9, .5, .6, 'metal_dark', top='metal_mid')
    for k in range(5): b.box(0, 55.5 + k * 1.5, T - 1.6, 3.4, .5, .4, 'furn_yellow' if k % 2 else 'metal_black')
    b.box(0, 57, T - 1.2, 1.9, 2.6, .5, 'metal_light', top='hazard')
    lamp(b, 0, 62.2, T - 1.2, 'lamp_g', .4)
    # --- the radiator combs: where the furnace's heat goes
    for sx in (-1, 1):
        b.pipe([(sx * 12, 17, T - 1.3), (sx * 13.5, 17, T - 1.3), (sx * 13.5, 40, T - 1.3)], .5, 'trim_orange', joint='metal_dark')
        for k in range(8):
            y = 18.4 + k * 2.95
            b.box(sx * 22.5, y, T - 1.42, 17, 2.2, .1, 'metal_dark', top='station_grey' if k % 2 else 'metal_dark')
            b.box(sx * 22.5, y, T - 1.32, 17, .22, .1, 'trim_orange' if k < 3 else 'metal_dark')
            b.box(sx * 31.2, y, T - 1.5, .4, 2.5, .3, 'station_dark')
        beam(b, sx * 31.2, 17, sx * 31.2, 40.5, T - 1.5, .5, .4, 'station_dark')
        lamp(b, sx * 31.6, 40.6, T - 1.4, 'lamp_r' if sx < 0 else 'lamp_g', .35)

draw('station_e1', 'station', foundry)

# ================================================================ 2. THE SLIP
# Job: this is where the player's ships live: the Garage, repairs, a new class bought, the free Nano after a loss. So the station is a
#   shipyard, and a harbour in the oldest sense: a sheltered basin you fly into. The shape itself says "come in": an open bracket whose
#   mouth faces west, where the player starts, with red and green harbour lights on its two tips and a line of approach lights in between.
# Look: a square bracket open to the west. The back wall (east) is the yard hall under a saw-tooth roof with skylights. The north arm is
#   the building slips: three hulls in rust-red primer at three stages (bare ribs, half plated, nearly done) under a yellow travelling
#   gantry. The south arm is the garage: a long hangar under a solar roof with numbered bay aprons, two parking spots, a fuel farm at
#   its tip. The landing deck floats in the basin on three bridges; an approach boom with a lamp crossbar runs out through the mouth.
# Never: a closed outline, a ring, anything standing in the mouth.
def _hull(b, x, y, L, W, stage):
    """A ship on the slip, nose to -x: keel and ribs; stage 1 adds primer plating aft, stage 2 plates all but the nose."""
    def hw(t): return W * min(1, (t * 2.4) ** .7) * (1 if t < .85 else 1 - (t - .85) * 1.6)
    n = 9
    b.box(x, y, T - 1.0, L, .5, .35, 'metal_dark')
    for k in range(n + 1):
        t = k / n; w = hw(max(t, .04))
        b.box(x - L / 2 + L * t, y, T - .9, .28, 2 * w, .5, 'metal_dark' if stage < 2 else 'metal_mid')
    t0 = (1, .5, .16)[stage]
    if stage:
        ts = [t0 + (1 - t0) * k / 6 for k in range(7)]
        pts = [(x - L / 2 + L * t, y + hw(t) * .94) for t in ts] + [(x - L / 2 + L * t, y - hw(t) * .94) for t in ts[::-1]]
        b.prism(pts[::-1], T - .85, T - .3, 'mod_laser', top='mod_laser', inset=.25)
        for t in ts[1:-1]: b.box(x - L / 2 + L * t, y, T - .3, .12, 2 * hw(t) * .8, .03, 'trim_orange')
        if stage == 2:
            b.box(x + L * .12, y, T - .3, L * .22, W * .8, .14, 'metal_dark', top='window_glass')
            b.box(x + L * .4, y, T - .3, L * .1, W * 1.2, .1, 'metal_mid')
    for s in (-1, 1): b.box(x, y + s * (W + .9), T - 1.0, L * .9, .35, .5, 'furn_yellow' if stage else 'station_grey')     # staging beside the hull

def slip(b):
    # --- the yard hall (the back wall) under a saw-tooth roof
    b.box(40, 0, T - 2.8, 16, 96, 1.6, 'station_grey', chamfer=1.5)
    for k in range(14):
        y = -42.2 + k * 6.5
        b.prism([(32.6, y - 3.0), (47.4, y - 3.0), (47.4, y + 3.0), (32.6, y + 3.0)], T - 1.2, T - .15 - (k % 3) * .12, 'station_white', top='station_grey' if k % 4 == 1 else 'station_white', inset=.5)
        if k % 3 != 1: dashes(b, 34, y + .9, 46, y + .9, T - .15 - (k % 3) * .12, 8, .5)
    b.prism(hexagon(3.2, 31, 0), T - 2.8, T - .7, 'station_grey', top='station_white', inset=.2)             # the harbour master, looking down the basin
    b.prism(hexagon(3.4, 31, 0), T - .7, T - .2, 'glass_dark', top='station_white')
    b.lathe((31, 0, T - .2), (31, 0, T - .02), [(0, .5), (1, 1.5)], 8, 'metal_mid', cap1='metal_dark')
    lamp(b, 31, 0, T - .02, 'lamp_r', .35)
    # --- the two arms
    for s in (-1, 1):
        b.box(-8, s * 41, T - 2.6, 82, 13, 1.3, 'station_grey', top='station_dark', chamfer=1.5)
        seams(b, -47, s * 41 - 5.5, 31, s * 41 + 5.5, T - 1.3, 13, 1)
        b.prism(hexagon(2.0, -50.5, s * 41), T - 1.3, T - .3, 'station_white', top='metal_dark')                # harbour light on the tip
        lamp(b, -50.5, s * 41, T - .3, 'lamp_r' if s > 0 else 'lamp_g', .5)
        for k in range(20): lamp(b, -46 + k * 4, s * 35.2, T - 1.3, 'lamp_y', .25)
    # north arm: three slips, a hull at a different stage on each, the travelling gantry
    for k, x in enumerate((-36, -10, 16)):
        b.box(x, 41.5, T - 1.3, 22, 9.6, .25, 'station_dark', top='runway')
        _hull(b, x, 41.5, 17 - (k == 1) * 3, 2.6 if k != 1 else 2.0, k)
    for y in (35.6, 47.4): beam(b, -47, y, 31, y, T - .7, .45, .6, 'metal_dark', top='metal_mid')
    beam(b, 3.5, 35, 3.5, 48, T, 1.6, .4, 'furn_yellow', top='hazard')
    b.box(3.5, 44, T - .55, 2.4, 2.4, .5, 'metal_dark', top='furn_yellow')
    for y in (35.6, 47.4): b.box(3.5, y, T - .7, 2.6, 1.0, .3, 'furn_yellow')
    # south arm: the garage under a solar roof, bay aprons, two parking spots, the fuel farm
    b.box(4, -44, T - 1.3, 50, 6.4, 1.0, 'station_white', top='station_dark', bevel=.12)
    for k in range(10): b.box(-18.5 + k * 5, -44, T - .3, 4.5, 5.6, .1, 'station_dark', top='solar')
    for k in range(10):
        x = -18.5 + k * 5
        for dx in (-2.1, 2.1): b.decal([(x + dx - .12, -40.6, T - 1.288), (x + dx + .12, -40.6, T - 1.288), (x + dx + .12, -37.2, T - 1.288), (x + dx - .12, -37.2, T - 1.288)], 'hazard', (0, 0, 1))
        lamp(b, x, -40.5, T - 1.3, 'lamp_b', .3)
    for x in (-27, -36):
        hexmark(b, x, -41, T - 1.3, 3.4)
        b.anchor('berth', (x, -41, T - 1.3))
    for k in range(3):
        b.lathe((-44, -44.5 + k * 3.5, T - 1.3), (-44, -44.5 + k * 3.5, T - .2), [(0, 1.5), (.75, 1.5), (1, .9)], 10, ['mod_power', 'trim_orange'], cap1='metal_dark')
    b.pipe([(-41.8, -45, T - 1.1), (-41.8, -37, T - 1.1), (-30, -37, T - 1.1)], .2, 'metal')
    # --- the landing deck in the basin, its bridges, the approach boom
    dock(b, chamfer_rect(0, 0, 30, 30, 8.5), z=T - .4, lamps=2.4)
    b.prism(chamfer_rect(0, 0, 32, 32, 9.2), T - 2.4, T - 1.6, 'station_grey')
    lattice(b, 15, 0, 32, 0, T - 1.0, 2.2)
    tube(b, (15.5, 2.6, T - 1.5), (28.5, 2.6, T - 1.5), .9, every=4)
    for s in (-1, 1): lattice(b, 9, s * 15, 9, s * 34.8, T - 1.2, 1.8)
    lattice(b, -15, 0, -56, 0, T - 1.0, 1.4)
    for k in range(10): lamp(b, -18 - k * 4, 0, T - .98, 'lamp_y', .45)
    beam(b, -42, -6, -42, 6, T - 1.05, .5, .3, 'station_dark')
    for k in range(7): lamp(b, -42, -5.4 + k * 1.8, T - 1.03, 'lamp_y', .4)
    lamp(b, -56, 0, T - .98, 'lamp_b', .6)

draw('station_e2', 'station', slip)

# ================================================================ 3. LONGSPAR
# Job: it is the player's home, the one place that is always safe, and it is Earth's oldest thing in orbit. A home that old was never
#   designed: it grew, one launch at a time, and nobody paid to replace it. So it should look like every space station people have
#   really built: one long spar, wings of solar blankets that tell "human" from any distance and on the map, and a knot of crew tubes
#   of different ages with lit windows in the middle.
# Look: one truss east to west, 112 cells. Four pairs of long solar blankets near its ends (one blanket has a dead segment, one a
#   grey patch), accordion radiators further in. The hexagonal landing deck sits on the middle of the spar. North of it the living
#   chain: a big white tube, a node, an older grey tube with a khaki capsule still docked at its end, a greenhouse with green rows
#   under ribs, a dark cupola. South of it the working chain: the Exchange tube, a cargo boom hung with containers, a workshop with
#   a dish, two round fuel tanks. A yellow cart rides the spar; two small parking decks hang under it.
# Never: symmetry between the chains, a ring, heavy blocks: this one is thin and light.
ZC = T - 2.3      # the axis of every crew tube

def _node(b, x, y, r=2.3):
    b.prism(hexagon(r, x, y, math.pi / 6), ZC - 1.9, ZC + 1.9, 'station_white', top='hull_mid', bevel=.4)

def _wing(b, x, s, dead=None, patch=None):
    """A solar blanket from the spar outward (s = +1 north, -1 south): a mast and eight segments in two strips."""
    b.cyl((x, s * 1.6, T - 1.0), (x, s * 28.5, T - 1.0), .22, .22, 6, 'metal')
    b.box(x, s * 2.6, T - 1.5, 3.4, 1.6, .8, 'station_dark', top='metal_mid')
    for k in range(8):
        y = s * (5.2 + k * 3.1)
        for e in (-1, 1):
            if dead == (k, e): continue
            b.box(x + e * 2.5, y, T - 1.12, 4.3, 2.8, .07, 'station_dark', top='station_grey' if patch == (k, e) else 'solar')
        b.box(x, y + s * 1.55, T - 1.16, 9.6, .16, .1, 'metal_dark')
    b.box(x, s * 28.6, T - 1.2, 9.6, .3, .2, 'station_grey')

def longspar(b):
    # --- the spar
    for s in (-1, 1): lattice(b, s * 11, 0, s * 57.5, 0, T - .8, 3.0)
    b.box(0, 0, T - 1.9, 24, 3.2, .9, 'station_dark')
    for s in (-1, 1):
        for x in (24, 32.5, 45):
            b.box(s * x, 0, T - 1.3, 2.2, 2.0, .45, 'station_white' if x != 45 else 'hull_dark', top='station_grey')
        b.pipe([(s * 12, 1.0, T - 1.1), (s * 56, 1.0, T - 1.1)], .12, 'trim_orange' if s > 0 else 'metal')
        lamp(b, s * 57.8, 0, T - .9, 'lamp_g' if s > 0 else 'lamp_r', .45)
    b.box(-14.5, 0, T - .78, 2.6, 3.6, .3, 'furn_yellow', top='hazard')                                 # the cart that rides the spar
    b.box(-14.5, 2.4, T - .9, .5, 2.6, .25, 'furn_yellow')
    # solar blankets and radiators
    _wing(b, 39, 1); _wing(b, 51, 1, patch=(5, 1)); _wing(b, 39, -1, dead=(6, -1)); _wing(b, 51, -1)
    _wing(b, -39, 1, dead=(7, 1)); _wing(b, -51, 1); _wing(b, -39, -1); _wing(b, -51, -1, patch=(2, -1))
    for sx in (-1, 1):
        for s in (-1, 1):
            b.cyl((sx * 19.5, s * 1.6, T - 1.0), (sx * 19.5, s * 15, T - 1.0), .16, .16, 6, 'trim_orange')
            for k in range(4):
                b.box(sx * 19.5, s * (4.2 + k * 3.2), T - 1.3 + (k % 2) * .12, 4.6, 2.9, .08, 'metal_dark', top='hull_mid' if k % 2 else 'station_white')
    # the landing deck on the middle of the spar, its control cab
    dock(b, hexagon(12.6), z=T - .4, lamps=2.2)
    b.prism(hexagon(13.6), T - 2.4, T - 1.6, 'station_grey')
    b.prism(hexagon(2.0, 9.6, 9.2), T - 1.9, T - .7, 'station_white', inset=.1)
    b.prism(hexagon(2.2, 9.6, 9.2), T - .7, T - .25, 'glass_dark', top='station_white')
    lamp(b, 9.6, 9.2, T - .25, 'lamp_r')
    # --- the living chain, north
    _node(b, 0, 14.2)
    tube(b, (0, 16, ZC), (0, 30.5, ZC), 2.0, every=5); dashes(b, .9, 17, .9, 29.5, ZC + 1.85, 8, .4); dashes(b, -.9, 17, -.9, 29.5, ZC + 1.85, 8, .4)
    _node(b, 0, 32.6)
    tube(b, (-2, 32.6, ZC), (-17, 32.6, ZC), 1.55, 'hull_mid', every=6); dashes(b, -3, 32.6, -16, 32.6, ZC + 1.5, 7, .4)
    b.lathe((-17, 32.6, ZC), (-22.5, 32.6, ZC), [(0, 1.2), (.12, 1.5), (.55, 1.5), (1, .6)], 10, ['metal_dark', 'crew_1', 'crew_1'], cap1='metal_black')    # the old capsule
    b.box(-19.3, 32.6, ZC + 1.42, .5, 1.2, .1, 'crew_2')
    b.box(10.5, 32.6, ZC - 1.6, 16.5, 4.6, 1.5, 'station_grey', top='metal_black', bevel=.2)             # the greenhouse
    for k in range(3): b.box(10.5, 31.3 + k * 1.3, ZC - .1, 15.5, .8, .3, 'lab_leaf')
    for k in range(8): b.box(3.2 + k * 2.1, 32.6, ZC - .1, .22, 4.4, .75, 'station_white')
    b.box(10.5, 32.6, ZC + .62, 16.3, .22, .1, 'station_white')
    b.lathe((0, 36.6, ZC - 1.2), (0, 36.6, ZC + 1.6), [(0, 2.3), (.4, 2.3), (.4, 2.1), (.75, 1.7), (1, .9)], 10, ['station_white', 'station_white', 'glass_dark', 'glass_dark'], cap1='station_white')   # the cupola
    # --- the working chain, south
    _node(b, 0, -14.2)
    tube(b, (0, -16, ZC), (0, -27.5, ZC), 1.8, 'hull_mid', every=4); dashes(b, 0, -17, 0, -26.5, ZC + 1.72, 5, .5, 'window_cool')
    _node(b, 0, -29.6)
    lattice(b, 2, -29.6, 23, -29.6, ZC + .9, 1.6)
    cols = ['furn_yellow', 'mod_cargo', 'station_grey', 'trim_orange', 'mod_defense', 'station_white', 'mod_laser']
    for k in range(6):
        for s in (-1, 1):
            if (k, s) in ((2, 1), (5, -1)): continue
            b.box(5 + k * 3.2, -29.6 + s * 2.4, ZC - .6, 2.8, 2.6, 1.2 if (k + s) % 3 else 1.6, cols[(k * 2 + (s > 0)) % 7], top='metal_mid' if (k + s) % 2 else None)
    b.box(-9, -29.6, ZC - 1.5, 12.5, 5.6, 2.6, 'station_white', top='station_grey', bevel=.2)            # the workshop
    b.vents(-11.5, -29.6, ZC + 1.1, 4, 3.4, 5); b.box(-5.6, -29.6, ZC + 1.1, 2.6, 3.6, .25, 'hull_dark', top='metal_dark')
    b.lathe((-18.5, -29.6, ZC), (-18.5, -29.6, ZC + 1.9), [(0, .4), (.45, .5), (1, 2.3)], 10, ['metal_dark', 'metal_light'], cap1='metal_mid')
    b.cyl((-15.3, -29.6, ZC), (-18.5, -29.6, ZC), .3, .3, 6, 'metal_dark')
    for sx in (-1, 1):
        b.lathe((sx * 2.4, -34.6, ZC - 2.0), (sx * 2.4, -34.6, ZC + 2.0), [(0, 0), (.1, 1.2), (.3, 1.85), (.46, 2.0), (.46, 2.1), (.54, 2.1), (.54, 2.0), (.7, 1.85), (.9, 1.2), (1, 0)], 10,
                ['mod_power'] * 3 + ['trim_orange'] * 3 + ['mod_power'] * 3)
    b.box(0, -32.4, ZC - .5, 6, .6, .5, 'station_grey')
    # --- two parking decks under the spar
    for sx in (-1, 1):
        b.box(sx * 28.6, -6.4, T - 1.8, 8.5, 8.5, .6, 'station_grey', top='runway', chamfer=1.2)
        hexmark(b, sx * 28.6, -6.4, T - 1.2, 2.8)
        for dx in (-3.4, 3.4): lamp(b, sx * 28.6 + dx, -9.8, T - 1.2, 'lamp_b', .28)
        b.anchor('berth', (sx * 28.6, -6.4, T - 1.2))

draw('station_e3', 'station', longspar)

# ================================================================ 4. FIRST ROCK
# Job: Earth Station belongs to a mining company, and a mining company's cheapest wall is rock. This is the first asteroid ever towed
#   home: dug hollow, lived in, and never let go. It tells the player what the whole game is about before a word is said (rock is
#   worth something), and it is the safest-looking thing in the sky: a harbour behind metres of stone.
# Look: a faceted grey rock about 100 cells long with a smaller rock lashed to its west end by two steel straps. Its crown is sawn
#   flat: the pale cut face carries the landing deck, the control tower and sheds. North-east an open pit, hexagonal benches stepping
#   down to a lit floor with a yellow digger; a conveyor climbs out of it to a crusher and on to a steel loading pier that sticks out
#   south past the rock, with two hauler berths. West, in a hollow: three white domes with a lit street. On the east end the three
#   dark engine bells that brought it here, cold. A solar field on a boom to the north; red reef lights on posts round the outline.
# Never: a clean round rock, steel covering more than a fifth of it, glowing ore veins, a lit engine.
RK = (4.0, 2.0, T - 8.6, 44.0, 36.0, 7.2)          # the main rock: centre x, y, z and its three radii
RW = (-39.0, -11.0, T - 9.4, 21.0, 17.0, 5.6)      # the rock lashed to its west end
PIT = (27.0, 13.0)

def _surf(x, y, R=RK):
    q = 1 - ((x - R[0]) / R[3]) ** 2 - ((y - R[1]) / R[4]) ** 2
    return R[2] + R[5] * math.sqrt(q) if q > 0 else -99

def _blob(x, y, r, n, seed, k=.16):
    rnd = random.Random(seed)
    return [(x + r * (1 + rnd.uniform(-k, k)) * math.cos(2 * math.pi * i / n), y + r * (1 + rnd.uniform(-k, k)) * math.sin(2 * math.pi * i / n)) for i in range(n)]

def _terrace(b, x, y, r, n, seed, top='rock_light', lift=.8):
    """A bench cut flat into the rock; returns its height."""
    z = _surf(x, y) + lift
    with b.allow_clip(): b.prism(_blob(x, y, r, n, seed), z - 4, z, 'rock_dark', top=top, inset=.5)
    return z

def _strap(b, pts, w=2.2, m='station_dark'):
    for (x0, y0, z0), (x1, y1, z1) in zip(pts, pts[1:]):
        d = math.hypot(x1 - x0, y1 - y0); L = math.hypot(d, z1 - z0)
        with b.at(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), rz=math.atan2(y1 - y0, x1 - x0), ry=-math.atan2(z1 - z0, d)), b.allow_clip():
            b.box(0, 0, -.15, L + .2, w, .3, m, top='station_grey')

def firstrock(b):
    rnd = random.Random(7)
    def stone(hole=None):
        def f(c, n, i):
            if hole and n.z > 0 and math.hypot(c.x - hole[0], c.y - hole[1]) < hole[2]: return None
            if n.z < .25: return 'rock_dark'
            return 'rock_light' if rnd.random() < .1 else ('rock_dark' if rnd.random() < .16 else 'rock')
        return f
    b.ico(4, 1, stone((PIT[0] - RK[0], PIT[1] - RK[1], 9.6)), jitter=.05, scale=RK[3:], seed=5, center=RK[:3])
    with b.allow_clip(): b.ico(3, 1, stone(), jitter=.09, scale=RW[3:], seed=9, center=RW[:3])
    # --- the sawn crown: landing deck, tower, sheds
    with b.allow_clip():
        b.prism(_blob(0, 0, 19, 11, 3, .1), T - 4, T - .5, 'rock_dark', top='rock_light', inset=.4)
        dock(b, hexagon(11.5, phase=math.pi / 6), z=T - .42, lamps=2.2)
    b.prism(hexagon(1.9, 11.5, 11.5), T - .5, T - .2, 'station_white', top='glass_dark')
    b.prism(hexagon(1.0, 11.5, 11.5), T - .2, T - .08, 'station_white'); lamp(b, 11.5, 11.5, T - .08, 'lamp_r')
    for k in range(3): b.box(-13.2 + k * .4, -7.5 + k * 3.4, T - .5, 2.6, 2.8, .3, 'station_white' if k != 1 else 'trim_orange', top='station_grey')
    dashes(b, -15.5, -9.5, -14.3, 1.5, T - .5, 6, .3)
    # --- the open pit, its digger, the conveyor out
    zr = _surf(*PIT) + 1.0
    hx = lambda r: hexagon(r, PIT[0], PIT[1], .2)
    with b.allow_clip():
        b.ring(hx(13.2), hx(10.4), zr - 6, zr, 'rock_dark', top='rock_light')
        for k, (r0, r1) in enumerate(((10.4, 8.2), (8.2, 6.0), (6.0, 3.8))):
            b.ring(hx(r0), hx(r1), zr - 6, zr - .9 * (k + 1), 'rock_dark', top='rock' if k % 2 else 'rock_dark')
        b.prism(hx(3.8), zr - 6, zr - 3.6, 'rock_dark', top='metal_black')
    for k in range(6):
        a = .2 + k * math.pi / 3 + math.pi / 6
        lamp(b, PIT[0] + 6.6 * math.cos(a), PIT[1] + 6.6 * math.sin(a), zr - 1.8, 'lamp_y', .35)
    b.box(PIT[0] + .6, PIT[1] + .4, zr - 3.6, 2.2, 1.5, .7, 'furn_yellow', top='hazard'); b.box(PIT[0] - 1.2, PIT[1] + .4, zr - 3.5, 1.8, .4, .3, 'furn_yellow')
    zc = _terrace(b, 19, -11, 6.5, 7, 21, 'rock')
    with b.allow_clip():
        tube(b, (PIT[0] - 1, PIT[1] - 2, zr - 3.2), (24.5, 2.5, zr + .2), .7, 'hull_mid', every=3, segs=8)
        tube(b, (24.5, 2.5, zr + .2), (20, -8.5, zc + .9), .7, 'hull_mid', every=3, segs=8)
    b.box(19, -11.5, zc, 6, 5.5, 1.0, 'station_grey', top='station_dark', bevel=.15)                    # the crusher
    b.ring(chamfer_rect(19, -11.5, 3.6, 3.2, .5), chamfer_rect(19, -11.5, 2.8, 2.4, .3), zc + 1.0, zc + 1.5, 'metal_dark', top='trim_orange')
    heap(b, 19, -11.5, zc + 1.0, 1.2, 1.0, .5, 31)
    heap(b, 24.5, -14, zc - .4, 2.6, 2.0, .9, 32)
    # --- the loading pier, out past the rock to the south
    zp = T - 3.0
    b.box(17, -41, zp - .9, 9.5, 27, .9, 'station_grey', top='station_dark', chamfer=1.2)
    seams(b, 12.4, -54, 21.6, -29, zp, 1, 6)
    with b.allow_clip(): tube(b, (18.5, -14, zc + .6), (13.6, -34, zp + .8), .7, 'hull_mid', every=3, segs=8)
    tube(b, (13.6, -34, zp + .8), (13.6, -50, zp + .8), .7, 'hull_mid', every=3, segs=8)
    for y in (-38.5, -48):
        b.box(19, y, zp, 5.6, 6.4, .06, 'runway'); hexmark(b, 19, y, zp + .06, 2.5)
        b.box(15.4, y, zp, 3.2, .7, 1.0, 'furn_yellow', top='hazard')
        for dy in (-2.8, 2.8): lamp(b, 21.4, y + dy, zp + .06, 'lamp_b', .28)
        b.anchor('berth', (19, y, zp + .06))
    lamp(b, 17, -54.2, zp, 'lamp_g', .45)
    # --- the hollow with the domes, west
    zh = _terrace(b, -20, 11, 9.5, 9, 41, 'rock', lift=.5)
    for x, y, r in ((-23.5, 13.5, 3.4), (-17.5, 15, 2.6), (-18.5, 8, 2.9)):
        b.lathe((x, y, zh), (x, y, zh + r * .62), [(0, r), (.2, r), (.2, r * .97), (.45, r * .86), (.8, r * .55), (1, r * .2)], 12, ['station_white', 'glass_dark', 'glass_dark', 'hull_light', 'hull_light'], cap1='station_white')
    dashes(b, -26, 7.2, -14.5, 11.6, zh, 9, .35)
    b.pipe([(-23.5, 13.5, zh + .4), (-17.5, 15, zh + .4), (-18.5, 8, zh + .4)], .45, 'hull_mid')
    # --- the straps that hold the two rocks together
    for y in (-4.5, -16.5):
        pts = [(x, y + (x + 36) * .1, max(_surf(x, y), _surf(x, y, RW)) + .45) for x in range(-55, -9, 4)]
        _strap(b, [p for p in pts if p[2] > -50])
        for p in (pts[0], pts[-1]): b.box(p[0], p[1], p[2] - .5, 2.6, 2.6, .7, 'trim_orange', top='metal_dark')
    zd = _surf(-40, -10, RW) + .5                                                                   # dishes on the small rock
    with b.allow_clip(): b.prism(_blob(-40, -10, 5.5, 7, 51), zd - 3, zd, 'rock_dark', top='rock')
    for x, y, r in ((-41.5, -8.5, 2.2), (-38, -12, 1.5)):
        b.lathe((x, y, zd), (x, y, zd + r * .7), [(0, r * .2), (.4, r * .3), (1, r)], 10, ['metal_dark', 'metal_light'], cap1='metal_mid')
    # --- the engines that brought it here, cold
    with b.allow_clip(): b.box(47.5, 2, T - 7.2, 7, 25, 4.2, 'station_dark', top='station_grey', bevel=.3)
    seams(b, 44.2, -10.3, 50.8, 14.3, T - 3.0, 1, 5, 'station_dark')
    for y in (-6.5, 2, 10.5):
        b.lathe((50.5, y, T - 5.0), (58.5, y, T - 5.0), [(0, 1.6), (.25, 1.8), (.3, 2.3), (.65, 3.0), (1, 3.4)], 12, ['metal_dark', 'metal_dark', 'metal_mid', 'metal_dark'], cap1='metal_black')
        b.pipe([(44.5, y, T - 2.9), (50, y, T - 2.9)], .28, 'trim_orange')
    # --- the solar field on its boom, north
    lattice(b, -6, 33, -6, 43, T - 3.2, 1.6)
    for i in range(3):
        for j in range(2): b.box(-13.5 + i * 7.5, 45 + j * 5, T - 3.3, 7, 4.5, .1, 'station_dark', top='solar')
    b.box(-6, 47.4, T - 3.5, 23, .4, .2, 'station_grey')
    # --- reef lights round the outline
    for k in range(10):
        a = k * math.pi / 5 + .3
        x, y = RK[0] + (RK[3] + .4) * math.cos(a), RK[1] + (RK[4] + .4) * math.sin(a)
        if x < -32: continue
        with b.allow_clip(): b.box(x, y, RK[2] - .5, .7, .7, 1.6, 'station_dark')
        lamp(b, x, y, RK[2] + 1.1, 'lamp_r', .45)

draw('station_e4', 'station', firstrock)

# ================================================================ 5. THE EXCHANGE
# Job: what the player does here most is trade: sell the hold, buy modules, take a contract. Earth is one big company and everything
#   it owns is a tool, so its harbour is a marketplace laid out by an accountant: equal lots on a grid, let to whoever pays, with
#   streets between them. A town is also the warmest thing you can meet in the dark: many small lights, a place people are.
# Look: a diamond (a square grid of 5 x 5 lots turned 45 degrees), streets of open frame between the lots so the dark shows through,
#   a warm lamp every few cells along every street. The middle lot is the landing square. Round it: the Exchange hall and a bazaar
#   under striped orange and white awnings, the control tower, a parking lot. Further out: container yards, blocks of flats with lit
#   skylights, tank farms, one company garden, a power lot with radiators. Two lots stand empty, a bare frame with one forgotten
#   container. The four points of the diamond: dishes (north), solar fields (east, west), the hauler gate (south).
# Never: a lot bigger than its neighbours (but the square), a wall round the town, towers: it is low, wide and lit.
PL = 15.0        # from one lot's middle to the next; a lot is 12 x 12, a street 3 wide
ZD = T - 1.8     # a lot's deck
COLS = ['furn_yellow', 'mod_cargo', 'station_grey', 'trim_orange', 'mod_defense', 'station_white', 'mod_laser', 'hull_dark']

def _deck5(b, top='station_dark'):
    b.box(0, 0, ZD - .8, 12, 12, .8, 'station_grey', top=top, chamfer=.8)

def _yard5(b, seed):
    rnd = random.Random(seed); _deck5(b)
    for i in range(3):
        for j in range(5):
            if rnd.random() < .22: continue
            h = rnd.choice((.55, .55, 1.1, 1.1, 1.65))
            b.box(-3.7 + i * 3.7, -4.4 + j * 2.2, ZD, 3.3, 1.8, h, rnd.choice(COLS), top='metal_mid' if rnd.random() < .3 else None)
    beam(b, -5.6, 5.6, 5.6, 5.6, ZD + .3, .4, .3, 'furn_yellow')

def _flats5(b, seed):
    rnd = random.Random(seed); _deck5(b)
    for sx in (-1, 1):
        for sy in (-1, 1):
            h = rnd.choice((1.2, 1.45, 1.7)); w = rnd.choice((4.4, 4.9))
            b.box(sx * 2.9, sy * 2.9, ZD, w, w, h, 'station_white', top='station_grey' if rnd.random() < .3 else 'station_white', bevel=.12)
            for k in (-1, 1): dashes(b, sx * 2.9 - 1.6, sy * 2.9 + k * .9, sx * 2.9 + 1.6, sy * 2.9 + k * .9, ZD + h, 3, .45, 'window' if rnd.random() < .8 else 'window_cool')
    b.box(0, 0, ZD, 1.2, 1.2, .5, 'trim_orange')

def _tanks5(b, m):
    _deck5(b)
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.lathe((sx * 2.9, sy * 2.9, ZD), (sx * 2.9, sy * 2.9, ZD + 1.6), [(0, 2.4), (.45, 2.4), (.45, 2.5), (.6, 2.5), (.6, 2.4), (.8, 2.4), (1, 1.5)], 12,
                    [m, 'trim_orange', 'trim_orange', 'trim_orange', m, m], cap1='station_grey' if sx * sy > 0 else 'metal_mid')
    b.pipe([(-2.9, -2.9, ZD + .3), (2.9, -2.9, ZD + .3), (2.9, 2.9, ZD + .3), (-2.9, 2.9, ZD + .3)], .25, 'metal')

def _garden5(b):
    _deck5(b, 'metal_black')
    for k in range(5): b.box(0, -4.2 + k * 2.1, ZD, 10, 1.3, .35, 'lab_leaf')
    b.box(-2.5, 0, ZD, 1.6, 10.6, .12, 'station_grey')
    for k in range(6): b.box(-5 + k * 2, 0, ZD + .2, .2, 11, .7, 'station_white')
    b.box(0, 0, ZD + .9, 11, .25, .12, 'station_white')

def _hall5(b):
    _deck5(b)
    b.box(0, 0, ZD, 10.6, 10.6, 1.2, 'station_white', top='station_grey', bevel=.12)
    for k in range(7): b.box(-4.2 + k * 1.4, -1.6, ZD + 1.2, 1.3, 6.6, .1 + (k % 2) * .02, 'trim_orange' if k % 2 else 'station_white')     # the awning
    dashes(b, -4.6, 3.6, 4.6, 3.6, ZD + 1.2, 8, .6)
    b.box(0, 5.5, ZD, 3, .8, .5, 'furn_yellow')

def _bazaar5(b, seed):
    rnd = random.Random(seed); _deck5(b)
    for i in range(3):
        for j in range(3):
            if (i, j) == (1, 1): continue
            c = rnd.choice(('trim_orange', 'mod_cargo', 'mod_defense', 'furn_yellow', 'mod_laser'))
            x, y = -3.8 + i * 3.8, -3.8 + j * 3.8
            for k in range(4): b.box(x - 1.05 + k * .7, y, ZD + .7 + (k % 2) * .02, .68, 2.6, .08, c if k % 2 else 'station_white')
            b.box(x, y, ZD, 2.2, 2.0, .7, 'station_dark')
            if rnd.random() < .6: b.box(x + 1.7, y - 1.2, ZD, .8, .8, .45, rnd.choice(COLS))
    b.lathe((0, 0, ZD), (0, 0, ZD + .5), [(0, 1.2), (1, 1.0)], 8, 'station_grey', cap1='lab_leaf')

def _tower5(b):
    _deck5(b)
    b.prism(hexagon(3.0, -2, 1.5), ZD, ZD + 1.1, 'station_grey', top='station_white', inset=.2)
    b.prism(hexagon(3.1, -2, 1.5), ZD + 1.1, ZD + 1.6, 'glass_dark', top='station_white')
    b.prism(hexagon(1.3, -2, 1.5), ZD + 1.6, ZD + 1.75, 'metal_mid'); lamp(b, -2, 1.5, ZD + 1.75, 'lamp_r', .35)
    b.box(3.2, -1, ZD, 4.4, 9, .9, 'station_white', top='station_grey', bevel=.1)
    dashes(b, 3.2, -4.8, 3.2, 2.8, ZD + .9, 6, .8, 'window_cool')
    b.lathe((-3, -4, ZD), (-3, -4, ZD + 1.2), [(0, .3), (.4, .4), (1, 1.6)], 8, ['metal_dark', 'metal_light'], cap1='metal_mid')

def _parking5(b):
    _deck5(b, 'runway')
    hexmark(b, 0, 0, ZD, 3.6)
    for sx in (-1, 1):
        for sy in (-1, 1): lamp(b, sx * 4.8, sy * 4.8, ZD, 'lamp_b', .3)
    b.box(-4.6, 0, ZD, .8, 2.6, .5, 'furn_yellow', top='hazard')
    b.anchor('berth', (0, 0, ZD))

def _empty5(b, seed):
    b.ring(chamfer_rect(0, 0, 12, 12, .8), chamfer_rect(0, 0, 11, 11, .5), ZD - .8, ZD - .3, 'station_grey')
    for s in (-1, 1): beam(b, -5.6, s * 5.6, 5.6, -s * 5.6, ZD - .45, .3, .25, 'station_dark')
    b.box(2.5 if seed else -3, -3 if seed else 2.2, ZD - .3, 3.3, 1.8, .55, COLS[seed * 3])
    for sx in (-1, 1):
        for sy in (-1, 1): lamp(b, sx * 5.3, sy * 5.3, ZD - .3, 'lamp_y', .25)

def _power5(b):
    _deck5(b)
    b.lathe((0, 0, ZD), (0, 0, ZD + 1.3), [(0, 2.6), (.7, 2.6), (1, 1.8)], 12, ['metal_dark', 'metal_mid'], cap1='metal_dark')
    lamp(b, 0, 0, ZD + 1.3, 'lamp_b', .5)
    for s in (-1, 1):
        for k in range(4): b.box(s * 4.4, -3.9 + k * 2.6, ZD + .3, 2.6, 2.1, .1, 'metal_dark', top='station_grey' if k % 2 else 'hull_mid')
        b.pipe([(s * 2.4, 0, ZD + .2), (s * 4.4, 0, ZD + .2)], .3, 'trim_orange')

def _solar5(b, out):
    """A solar lot on a point of the diamond; `out` = the direction out of town (lot coordinates), where its wing reaches."""
    _deck5(b)
    for i in range(2):
        for j in range(3): b.box(-2.85 + i * 5.7, -3.8 + j * 3.8, ZD + .25, 5.3, 3.4, .08, 'station_dark', top='solar')
    ox, oy = out
    lattice(b, ox * 6, oy * 6, ox * 13.5, oy * 13.5, ZD, 1.2)
    with b.at((ox * 11, oy * 11, 0), rz=math.atan2(oy, ox)):
        for s in (-1, 1):
            for k in range(2): b.box(-1.9 + k * 3.8, s * 3.6, ZD + .1, 3.5, 5.4, .08, 'station_dark', top='solar')

def _dishes5(b):
    _deck5(b)
    for x, y, r in ((-2.4, -2.4, 2.6), (2.8, 1.2, 1.9), (-1.6, 3.4, 1.4)):
        b.lathe((x, y, ZD), (x, y, ZD + r * .6), [(0, r * .2), (.4, r * .25), (1, r)], 10, ['metal_dark', 'metal_light'], cap1='metal_mid')
    b.box(3.6, -3.6, ZD, 1.4, 1.4, 1.5, 'station_grey', top='metal_dark'); lamp(b, 3.6, -3.6, ZD + 1.5, 'lamp_r', .4)

def _gate5(b):
    _deck5(b, 'runway')
    for x, y in ((-2.8, 2.8), (2.8, -2.8)):
        hexmark(b, x, y, ZD, 2.5); b.anchor('berth', (x, y, ZD))
    for k in range(4): lamp(b, -5.2, -5.2 + k * .9, ZD, 'lamp_g' if k < 2 else 'lamp_r', .35)
    b.box(3.4, 3.4, ZD, 3.4, 3.4, .8, 'station_white', top='trim_orange', bevel=.1)

def exchange(b):
    lots = {(1, 0): _hall5, (-1, 0): lambda b: _bazaar5(b, 4), (0, 1): lambda b: _yard5(b, 12), (0, -1): lambda b: _flats5(b, 2),
            (1, 1): _tower5, (-1, -1): _parking5, (1, -1): lambda b: _yard5(b, 3), (-1, 1): lambda b: _yard5(b, 5),
            (2, 0): lambda b: _tanks5(b, 'mod_power'), (-2, 0): lambda b: _yard5(b, 6), (0, 2): _garden5, (0, -2): lambda b: _tanks5(b, 'station_white'),
            (2, 1): lambda b: _flats5(b, 7), (1, 2): lambda b: _empty5(b, 0), (-2, -1): lambda b: _empty5(b, 1), (-1, -2): _power5,
            (2, -1): lambda b: _yard5(b, 8), (-2, 1): lambda b: _flats5(b, 9), (-1, 2): lambda b: _yard5(b, 10), (1, -2): lambda b: _bazaar5(b, 11),
            (2, 2): _dishes5, (-2, -2): _gate5, (2, -2): lambda b: _solar5(b, (.707, -.707)), (-2, 2): lambda b: _solar5(b, (-.707, .707))}
    with b.at(rz=math.pi / 4):
        for (i, j), f in lots.items():
            if abs(i) + abs(j) == 1:                                   # the four lots on the square are narrower: the square takes the room
                with b.at((i * 17.1, j * 17.1, 0), scale=(.7, 1, 1) if i else (1, .7, 1)): f(b)
            else:
                with b.at((i * PL, j * PL, 0)): f(b)
        # the streets: an open frame walk between the lots, a warm lamp every few cells
        for g in (-37.5, -22.5, -7.5, 7.5, 22.5, 37.5):
            for a in (0, 1):
                for u0, u1 in (((-38.6, -12.8), (12.8, 38.6)) if abs(g) < 13 else ((-38.6, 38.6),)):
                    p0, p1 = ((u0, g), (u1, g)) if a == 0 else ((g, u0), (g, u1))
                    for s in (-.55, .55):
                        q0 = (p0[0], p0[1] + s) if a == 0 else (p0[0] + s, p0[1]); q1 = (p1[0], p1[1] + s) if a == 0 else (p1[0] + s, p1[1])
                        beam(b, *q0, *q1, ZD - .5 - a * .02, .22, .3, 'station_grey')
                    n = int((u1 - u0) / 2.5)
                    for k in range(n + 1):
                        u = u0 + (u1 - u0) * k / n
                        x, y = (u, g) if a == 0 else (g, u)
                        if a == 0: b.box(x, y, ZD - .76 , .16, 1.2, .14, 'station_dark')
                        if k % 2 == 0 and not (a == 1 and any(abs(u - gg) < 1.3 for gg in (-37.5, -22.5, -7.5, 7.5, 22.5, 37.5))): lamp(b, x, y, ZD - .5, 'window', .3)
        # the landing square in the middle
        dock(b, chamfer_rect(0, 0, 24, 24, 5), z=T - .4, lamps=2.4)
        b.prism(chamfer_rect(0, 0, 25.2, 25.2, 5.4), T - 2.6, T - 1.6, 'station_grey')

draw('station_e5', 'station', exchange)
