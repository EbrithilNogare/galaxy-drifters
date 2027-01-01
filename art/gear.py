# Gear: modules, guns, the thruster (docs/design/11-models.md -> Gear). 1 unit = 1 grid cell.
# A module is machine units (library parts, one per kind) on a base plate of its cells; a bigger mark has more units.
# Level lamps use the materials level_1..level_4: the game lights the first <level> of them.
import math
from kit import part_def
from shipkit import hexagon, blade, _gun, gdd, NOZZLES
from catalog import draw

H = .65   # the tallest a module may be: the 5 m floor height, less a gap
Z = .04   # the top of the skid: every machine stands on it

def _rect(b, cx, cy, z, sx, sy, m):
    """A flat mark on a surface: a rib, a seam, a lamp, a painted line."""
    b.decal([(cx - sx / 2, cy - sy / 2, z), (cx + sx / 2, cy - sy / 2, z), (cx + sx / 2, cy + sy / 2, z), (cx - sx / 2, cy + sy / 2, z)], m, (0, 0, 1))

def _skid(b, w, d):
    """What every module shares: the skid it is bolted to, a hexagonal lock in each corner (it locks into the grid), and the
    control desk at the front-left corner (the side nearest the camera) with the four level lamps."""
    with b.flat(): b.box(0, 0, 0, w - .06, d - .06, Z, 'metal_dark', top='deck_plate', chamfer=.05)   # one AO value per face (check_model aograd)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * (w / 2 - .1), sy * (d / 2 - .1)
            if (sx, sy) == (-1, -1): continue                      # the desk stands on this corner
            b.decal([(px, py, Z + .006) for px, py in hexagon(.05, x, y)], 'metal_black', (0, 0, 1))
            b.decal([(px, py, Z + .012) for px, py in hexagon(.022, x, y)], 'metal_light', (0, 0, 1))
    x, y = -w / 2 + .2, -d / 2 + .1
    b.box(x, y, Z, .3, .1, .09, 'metal_mid', top='metal_black', inset=.012)
    for k in range(4): _rect(b, x - .09 + k * .06, y, Z + .096, .04, .045, 'level_%d' % (k + 1))

# ---- Generator: a hexagonal reactor, its amber core seen from above, and the batteries it charges
def _drum(b):
    b.prism(hexagon(.31), Z, .12, 'metal_dark', inset=.02)
    b.prism(hexagon(.26), .12, .3, 'metal_mid')
    b.prism(hexagon(.29), .3, .4, 'mod_power')
    b.ring(hexagon(.27), hexagon(.17), .4, .52, 'metal_mid', top='metal')
    b.prism(hexagon(.165), .4, .44, 'metal_dark', top='mod_power_glow')
    for y in (-.055, .055): b.box(0, y, .47, .36, .025, .03, 'metal_dark')

def _cell(b):
    """One battery cell: a block with a yellow terminal cap."""
    b.box(0, 0, 0, .11, .2, .2, 'metal_mid', top='metal_dark')
    b.box(0, .06, .2, .07, .05, .025, 'mod_power')
    for y in (-.06, -.01): _rect(b, 0, y, .206, .08, .02, 'metal')

def _cells(b, x, y, nx, ny, z=Z):
    cell = part_def('mod_cell', _cell)
    for i in range(nx):
        for j in range(ny): b.place(cell, (x + i * .13, y + j * .22, z))

def _generator_1x1(b):
    b.place(part_def('mod_drum', _drum), (-.02, .13, 0))
    _cells(b, .0, -.33, 4, 1)
    b.box(.195, -.2, Z, .51, .035, .12, 'metal_light')            # the bus bar behind the cells
    b.box(.3, -.1, Z, .06, .17, .07, 'metal_light')              # and its feed from the drum

def _generator_1x2(b):
    b.place(part_def('mod_drum', _drum), (0, .56, 0))
    b.vents(.06, .02, Z, .62, .4, 5, slat='metal_light')         # the cooler between drum and bank
    _cells(b, -.08, -.62, 4, 2)
    b.box(.115, -.51, Z, .51, .03, .12, 'metal_light')
    b.box(-.38, -.05, Z, .07, 1.0, .1, 'metal_light', top='hazard')   # the thick bus along the left side

def _ring(b, r, z0, z1, tube, housing):
    """The ring reactor: six coil housings on the corners of a hexagon, a tube between each two."""
    pts = hexagon(r)
    for k in range(6):
        (x0, y0), (x1, y1) = pts[k], pts[(k + 1) % 6]
        ux, uy = (x1 - x0) / r, (y1 - y0) / r
        zc = (z0 + z1) / 2
        b.cyl((x0 + ux * .07, y0 + uy * .07, zc), (x1 - ux * .07, y1 - uy * .07, zc), tube, tube, 8, 'metal_mid')
        with b.at((x0, y0, 0), rz=k * math.pi / 3): housing(b)

def _generator_2x2(b):
    with b.at((0, .1, 0)):
        _ring(b, .62, .1, .34, .1, lambda b: b.box(0, 0, Z, .22, .26, .38, 'metal_dark', top='mod_power', bevel=.03, bev='metal_mid'))
        b.prism(hexagon(.34), Z, .14, 'metal_dark', inset=.03)
        b.prism(hexagon(.27), .14, .16, 'mod_power_glow')
        b.prism(hexagon(.09), .16, .3, 'metal_mid', top='metal_light', inset=.02)
    _cells(b, .5, -.84, 3, 1); _cells(b, .5, -.84, 3, 1, Z + .225)
    b.box(.63, -.71, Z, .4, .03, .3, 'metal_light')
    b.vents(-.72, .78, Z, .34, .26, 4, slat='metal_light'); b.vents(.72, .78, Z, .34, .26, 4, slat='metal_light')
    for k, h in enumerate((.08, .16, .24)): b.box(0, -.86 + k * .09, Z, .2, .09, h, 'metal', top='hazard' if k == 0 else 'metal_light')   # steps up to the ring

def _generator_m4(b):
    with b.at((0, .1, 0)):
        _ring(b, .64, .1, .36, .11, lambda b: b.box(0, 0, Z, .26, .3, .44, 'metal_dark', top='metal_mid', bevel=.07, bev='mod_power'))
        b.prism(hexagon(.46), Z, .1, 'metal_dark', top='mod_power_glow', inset=.03)     # the light shows only in the gap between the rings
        b.ring(hexagon(.36), hexagon(.22), .1, .3, 'metal_mid', top='metal')
        b.prism(hexagon(.215), .1, .2, 'metal_dark', top='mod_power')
        b.prism(hexagon(.08), .2, .38, 'metal_mid', top='metal_light', inset=.02)
    _cells(b, .5, -.84, 3, 1); _cells(b, .5, -.84, 3, 1, Z + .225)
    b.box(.63, -.71, Z, .4, .03, .3, 'metal_light')
    b.vents(-.72, .8, Z, .36, .24, 3, slat='metal_light'); b.vents(.72, .8, Z, .36, .24, 3, slat='metal_light')
    for k, h in enumerate((.1, .22)): b.box(0, -.84 + k * .1, Z, .2, .1, h, 'metal', top='hazard' if k == 0 else 'metal_light')

# ---- Shield: an emitter dome held by three capacitor pylons
def _dome(b, r, z0, h, segs=9, band=None, collar=0):
    if collar:      # a stepped foot, one solid
        b.lathe((0, 0, Z), (0, 0, z0 - .012), [(0, collar), (.45, collar), (.45, r * 1.16), (1, r * 1.16)], segs, ['metal_dark', 'metal_mid', 'metal_dark'])
    else: b.cyl((0, 0, Z), (0, 0, z0 - .012), r * 1.16, r * 1.16, segs, 'metal_dark')
    b.cyl((0, 0, z0 - .012), (0, 0, z0), r * 1.06, r * 1.06, segs, 'shield_glow')     # the seam of light round the dome's foot
    if band:                                                                        # M4: a second stage floats over a ring of light
        b.lathe((0, 0, z0), (0, 0, z0 + h * .45), [(0, r), (1, r * .8)], segs, 'mod_defense', cap1='shield_glow')
        b.lathe((0, 0, z0 + h * .45), (0, 0, z0 + h), [(0, r * .73), (.55, r * .55), (.9, r * .2)], segs, ['mod_defense', 'metal_light'], cap1='shield_glow')
    else:
        b.lathe((0, 0, z0), (0, 0, z0 + h), [(0, r), (.4, r * .88), (.75, r * .55), (.93, r * .2)], segs, ['mod_defense', 'mod_defense', 'metal_light'], cap1='shield_glow')

def _pylon(b, ang, R, r_in, h, za, k=1.0, fins=False):
    """A capacitor pylon and its arm to the dome. k: how much thicker than the 1x1's."""
    with b.at(rz=ang):
        b.box(R, 0, Z, .12 * k, .1 * k, h, 'metal_mid', top='mod_defense')
        b.box((r_in + R - .06 * k + .01) / 2, 0, za, R - .06 * k + .01 - r_in, .05 * k, .05 * k, 'metal_dark')
        if fins:
            for s in (-1, 1): b.box(R, s * (.05 * k + .03), Z, .12 * k, .025, h * .7, 'metal_light')

def _cap(b):
    """One capacitor: a ribbed can with a blue cap."""
    b.lathe((0, 0, 0), (0, 0, .48), [(0, .11), (.55, .11), (.55, .125), (.7, .125), (.7, .11), (.92, .11), (1, .07)], 8,
            ['metal_mid', 'metal_dark', 'metal_dark', 'metal_dark', 'metal_mid', 'metal_light'], cap1='mod_defense')

THREE = [math.pi / 2 + k * 2 * math.pi / 3 for k in range(3)]

def _shield_1x1(b):
    _dome(b, .29, .1, .34)
    for a in THREE: _pylon(b, a, .38, .17, .46, .3)

def _shield_1x2(b):
    with b.at((0, .5, 0)):
        _dome(b, .29, .1, .34)
        for a in THREE: _pylon(b, a, .38, .17, .46, .3)
    b.box(0, -.42, Z, .84, .34, .06, 'metal_dark')
    cap = part_def('mod_cap', _cap)
    for x in (-.27, 0, .27): b.place(cap, (x, -.42, Z + .055))
    b.pipe([(0, -.3, .16), (0, .2, .16)], .04, 'metal_light')    # the waveguide to the dome

def _shield_2x2(b):
    with b.at((0, .02, 0)):
        _dome(b, .6, .17, .46, 12, collar=.8)
        for a in THREE: _pylon(b, a, .8, .4, .56, .36, 1.7, fins=True)
    cap = part_def('mod_cap', _cap)
    for x in (-.78, .78): b.place(cap, (x, .78, Z))
    b.box(.2, -.87, Z, 1.0, .13, .05, 'metal_mid', top='metal')            # the service walkway and its handrail
    b.box(.2, -.925, .2, 1.0, .02, .02, 'hazard')
    for x in (-.28, .2, .68): b.box(x, -.925, .09, .02, .02, .11, 'metal_dark')

def _shield_m4(b):
    with b.at((0, .02, 0)):
        _dome(b, .62, .17, .46, 12, band=True, collar=.8)
        for a in THREE:
            for da in (-.2, .2): _pylon(b, a + da, .82, .45, .58, .36, 1.3)
    cap = part_def('mod_cap', _cap)
    for x in (-.78, .78): b.place(cap, (x, .8, Z))
    b.box(.2, -.87, Z, 1.0, .13, .05, 'metal_mid', top='metal')
    b.box(.2, -.925, .2, 1.0, .02, .02, 'hazard')
    for x in (-.28, .2, .68): b.box(x, -.925, .09, .02, .02, .11, 'metal_dark')

# ---- Cargo: containers in a rack, one bay always empty
def _container(L, m='mod_cargo'):
    def f(b):
        b.box(0, 0, 0, .19, L, .2, m)
        n = round(L / .1)
        for k in range(n): _rect(b, 0, (k - (n - 1) / 2) * L / n, .206, .15, .022, 'metal_dark')
    return f

def _bays(b, x0, y, row, pitch=.22):
    """One row of bays from x0: per bay a string, l = a long container, s = a short one at the front, S = at the back,
    doubled letter = two high, - = the empty bay with its floor clamps."""
    long, short = part_def('mod_box_l', _container(.62)), part_def('mod_box_s', _container(.3))
    glong, gshort = part_def('mod_box_lg', _container(.62, 'metal')), part_def('mod_box_sg', _container(.3, 'metal'))
    for i, bay in enumerate(row):
        x = x0 + i * pitch
        if bay == '-':
            _rect(b, x, y, Z + .006, .17, .6, 'metal_black')
            for yy in (-.22, .22): b.box(x, y + yy, Z, .13, .04, .03, 'hazard')
        n = {}
        for ch in bay:
            if ch == '-': continue
            k = n.get(ch, 0); n[ch] = k + 1
            grey = (i * 3 + k * 2 + len(row)) % 5 == 0                       # now and then another company's box
            b.place((glong if grey else long) if ch == 'l' else (gshort if grey else short), (x, y + {'l': 0, 's': -.16, 'S': .16}[ch], Z + k * .2))

def _rack(b, cx, cy, sx, sy, h=.3):
    for s in (-1, 1):
        b.box(cx, cy + s * (sy / 2 + .02), Z, sx, .04, .08, 'metal_dark')
        for t in (-1, 1): b.box(cx + t * (sx / 2 - .02), cy + s * (sy / 2 + .02), Z + .08, .04, .04, h, 'hazard')

def _cargo_1x1(b):
    _bays(b, -.33, .1, ['l', 'sSS', '-', 'll'])
    _rack(b, 0, .1, .9, .62)
    b.hazard(.15, -.37, Z, .5, .1, 4)

def _crane(b, x0, x1, y0, y1, z, at, trolley):
    """A bridge crane: two rails on posts along y, the bridge across at `at`, its hook trolley at x = trolley."""
    for x in (x0, x1):
        b.box(x, (y0 + y1) / 2, z, .04, y1 - y0, .04, 'metal_mid')
        for y in (y0 + .02, y1 - .02): b.box(x, y, Z, .04, .04, z - Z, 'metal_dark')
    b.box((x0 + x1) / 2, at, z + .04, x1 - x0 + .08, .08, .05, 'hazard')
    b.box(trolley, at, z + .09, .12, .14, .05, 'metal_dark', top='metal_light')
    b.box(trolley, at, z - .1, .025, .025, .14, 'metal_light')

def _cargo_1x2(b):
    _bays(b, -.22, .52, ['l', 'ss', 'll'])
    _bays(b, -.22, -.26, ['sS', '-', 'lS'])
    _rack(b, 0, .13, .68, 1.44, h=.2)
    _crane(b, -.41, .41, -.6, .88, .5, .08, .1)
    b.hazard(.15, -.86, Z, .5, .1, 4)

def _cargo_2x2(b):
    _bays(b, -.66, .5, ['l', 'll', 'sS', 'ss', 'l', 'SS', 'll'])
    _bays(b, -.66, -.24, ['ss', 'l', '-', 'll', 'S', 'l', 'sS'])
    _rack(b, 0, .13, 1.56, 1.4, h=.2)
    _crane(b, -.88, .88, -.58, .86, .5, -.02, -.22)
    b.hazard(.25, -.84, Z, 1.2, .12, 5)

def _cargo_m4(b):
    """The automated store: two closed racks of small boxes, a stacker crane in the aisle between them."""
    small = part_def('mod_box_s', _container(.3))
    for s in (-1, 1):
        x = s * .52
        b.box(x, .12, Z, .74, 1.5, .34, 'metal_dark', top='metal_black')
        for i in range(3):
            for j in range(4):
                if (i + 2 * j + (s > 0)) % 5 == 0: continue                 # a free shelf
                b.place(small, (x + (i - 1) * .23, .12 + (j - 1.5) * .36, Z + .2 if (i * 3 + j) % 4 else Z + .26))
    _rect(b, 0, .12, Z + .006, .2, 1.5, 'metal_black')
    for x in (-.06, .06): b.box(x, .12, Z, .02, 1.5, .02, 'metal_light')     # the stacker's rails
    b.box(0, .3, Z + .02, .16, .16, .04, 'metal_dark')
    b.box(0, .3, Z + .06, .06, .06, .52, 'hazard')
    b.box(0, .18, .3, .2, .1, .03, 'metal_light')                            # its fork, a box on it
    b.hazard(.25, -.84, Z, 1.2, .12, 5)

# ---- Repair Bot: a drone on its pad, a welding arm, a rack of spare plates
def _repair(b):
    with b.at((.17, .14, 0)):
        b.prism(hexagon(.27), Z, .08, 'metal_dark', top='metal_mid', inset=.02)
        b.decal([(x, y, .086) for x, y in hexagon(.2)], 'metal_black', (0, 0, 1))
        with b.at(rz=.4):                                                      # the drone, parked a little askew
            b.prism(hexagon(.11), .1, .2, 'mod_boost', top='metal_dark', bevel=.03, bev='mod_boost')
            b.decal([(x, y, .206) for x, y in hexagon(.04)], 'mod_boost_glow', (0, 0, 1))
            for k in range(4):
                with b.at(rz=math.pi / 4 + k * math.pi / 2):
                    b.box(.15, 0, .12, .12, .04, .04, 'metal_light')
                    b.box(.22, 0, .08, .08, .08, .1, 'metal_dark', top='mod_boost')
    with b.at((-.27, .2, 0)):                                                  # the welding arm, folded
        b.cyl((0, 0, Z), (0, 0, .15), .11, .11, 8, 'metal_dark', cap1='metal_mid')
        with b.at(rz=-.9):
            b.box(.13, 0, .14, .34, .08, .08, 'mod_boost', top='metal_mid', bevel=.02, bev='mod_boost')
        with b.at((.186, -.235, 0)):
            b.cyl((0, 0, .14), (0, 0, .26), .055, .055, 6, 'metal_dark', cap1='metal_light')
            with b.at(rz=1.8):
                b.box(.15, 0, .2, .28, .05, .05, 'metal_light')
                b.box(.31, 0, .19, .06, .07, .07, 'metal_dark', top='mod_boost_glow')
    b.box(.2, -.37, Z, .46, .13, .08, 'metal_dark')                              # spare hull plates in their rack
    for k, m in enumerate(('metal_light', 'mod_boost', 'metal', 'metal_light', 'metal')): b.box(.03 + k * .085, -.37, Z + .08, .03, .11, .1 + .03 * (k % 2), m)

# ---- Pickup Booster: a square hopper that swallows what the four tractor coils pull in
def _coil(b):
    b.lathe((0, 0, 0), (0, 0, .46), [(0, .09), (.3, .09), (.3, .105), (.62, .105), (.62, .09), (1, .09)], 4,
            ['metal_dark', 'mod_boost', 'mod_boost', 'mod_boost', 'metal_dark'], cap1='mod_boost')

def _sq(h, cx=0, cy=0): return [(cx - h, cy - h), (cx + h, cy - h), (cx + h, cy + h), (cx - h, cy + h)]

def _pickup(b):
    with b.at((.03, .06, 0)):
        b.ring(_sq(.235), _sq(.185), Z, .36, 'metal_dark', top='metal')
        b.ring(_sq(.185), _sq(.125), Z, .25, 'metal_dark', top='metal_mid')
        b.ring(_sq(.125), _sq(.07), Z, .14, 'metal_dark', top='metal_black')
        b.box(0, 0, Z, .138, .138, .03, 'mod_boost_glow')
        coil = part_def('mod_coil', _coil)
        for sx in (-1, 1):
            for sy in (-1, 1): b.place(coil, (sx * .31, sy * .31, Z))
        b.box(0, -.37, Z, .2, .26, .1, 'metal_mid', top='metal_black')        # the chute out to the hold
        for k in range(3): _rect(b, 0, -.3 - k * .07, .146, .16, .025, 'metal_light')

# ---- Cloak: an eye that is shut, six blades over a violet pupil, and the xenon flask it burns
def _ngon(n, r, turn=0.0): return [(r * math.cos(turn + k * 2 * math.pi / n), r * math.sin(turn + k * 2 * math.pi / n)) for k in range(n)]

def _iris(b, r0, r1, z):
    """Six blades: each starts at a side of the pupil (radius r0) and runs along the side before it out to the collar (r1)."""
    p = hexagon(r0)
    def out(k):                                                     # where the pupil's side k-1 .. k, drawn on, meets the collar
        (ax, ay), (bx, by) = p[(k - 1) % 6], p[k % 6]
        dx, dy = (bx - ax) / r0, (by - ay) / r0
        t = -(bx * dx + by * dy) + math.sqrt((bx * dx + by * dy) ** 2 - r0 * r0 + r1 * r1)
        return bx + dx * t, by + dy * t
    for k in range(6):
        q0, q1 = out(k), out(k + 1)
        a = math.atan2(q0[1], q0[0]); mid = (r1 * math.cos(a + math.pi / 6), r1 * math.sin(a + math.pi / 6))
        top = z + .018 * (k % 2)
        b.prism([p[k], q0, mid, q1, p[(k + 1) % 6]], z - .05, top, 'metal_mid' if k % 2 else 'metal_dark')
        n = (q1[0] - p[(k + 1) % 6][0], q1[1] - p[(k + 1) % 6][1]); l = math.hypot(*n); w = (n[1] / l * .014, -n[0] / l * .014)
        e0, e1 = p[(k + 1) % 6], (p[(k + 1) % 6][0] + n[0] * .96, p[(k + 1) % 6][1] + n[1] * .96)
        quad = [e0, e1, (e1[0] - w[0], e1[1] - w[1]), (e0[0] - w[0], e0[1] - w[1])]
        b.decal([(x, y, z + .022) for x, y in quad], 'metal_light', (0, 0, 1))   # the ground edge of the blade

def _cloak(b):
    with b.at((-.08, .06, 0)):
        with b.flat():
            b.ring(_ngon(12, .33), _ngon(12, .285), Z, .24, 'metal_dark', top='metal_dark')
            b.ring(_ngon(12, .345), _ngon(12, .3), .24, .262, 'mod_boost')
            b.ring(_ngon(12, .33), _ngon(12, .285), .262, .32, 'metal_mid', top='metal')
            b.prism(hexagon(.07), Z, .19, 'metal_black', top='mod_boost_glow')
            _iris(b, .05, .285, .26)
    b.lathe((.355, -.3, .13), (.355, .3, .13), [(0, .05), (.08, .085), (.44, .085), (.44, .09), (.56, .09), (.56, .085), (.92, .085), (1, .05)], 8,
            ['metal_light', 'metal_light', 'mod_boost', 'mod_boost', 'mod_boost', 'metal_light', 'metal_light'], phase=math.pi / 8, cap0='metal_dark', cap1='metal_dark')
    for y in (-.17, .17): b.box(.355, y, Z, .2, .05, .2, 'metal_dark')
    b.box(.27, .06, Z, .1, .06, .07, 'metal_mid')                   # the feed into the collar

# ---- Mining Robot: a crab with three claws; it flies (robot_miner) and sits in its bay inside the ship (module_robot_1x1). Front = +y
def _quad(p, q, w0, w1):
    """A bar from p to q, w0 wide at p and w1 at q, counter-clockwise from above."""
    dx, dy = q[0] - p[0], q[1] - p[1]; l = math.hypot(dx, dy); nx, ny = -dy / l, dx / l
    return [(p[0] - nx * w0, p[1] - ny * w0), (q[0] - nx * w1, q[1] - ny * w1), (q[0] + nx * w1, q[1] + ny * w1), (p[0] + nx * w0, p[1] + ny * w0)]

def _crab(b):
    hull = [(.2, -.44), (.37, -.14), (.31, .2), (.14, .32), (-.14, .32), (-.31, .2), (-.37, -.14), (-.2, -.44)]
    def small(k, dy=0.0): return [(x * k, y * k + dy) for x, y in hull]
    with b.flat():
        b.prism(hull, .08, .24, 'metal_dark', inset=.03)
        b.prism(small(.8, -.02), .24, .33, 'hazard', inset=.05)
        b.box(0, -.12, .33, .1, .34, .03, 'metal_dark')
        b.box(0, .185, .33, .2, .07, .035, 'metal_black', top='mod_boost_glow')              # the eye
        for s in (-1, 1):
            elbow, tip = (.6 * s, .42), (.2 * s, .86)
            b.prism(_quad((.3 * s, .1), elbow, .075, .065), .11, .21, 'metal_mid')
            b.prism(_quad((elbow[0] + .02 * s, elbow[1] - .03), tip, .085, .025), .1, .23, 'metal_dark')
            b.prism(_quad((elbow[0] + (tip[0] - elbow[0]) * .72, elbow[1] + (tip[1] - elbow[1]) * .72), (tip[0], tip[1]), .055, .036), .09, .245, 'metal_light')
        b.prism(_quad((0, .28), (0, .62), .06, .03), .1, .19, 'metal_mid')
        b.prism(_quad((0, .54), (0, .68), .045, .018), .09, .2, 'metal_light')
    for s in (-1, 1): b.lathe((.13 * s, -.38, .17), (.13 * s, -.56, .17), [(0, .065), (1, .085)], 8, 'metal_mid', cap1='mod_boost_glow')

def _robot(b):
    with b.at((.05, .02, Z + .05), scale=.5): _crab(b)
    with b.flat():
        for s in (-1, 1):
            b.box(.05 + .36 * s, .06, Z, .05, .62, .2, 'metal_dark')
            b.box(.05 + .36 * s, .06, Z + .2, .03, .56, .015, 'mod_boost')
            b.box(.05 + .1 * s, .0, Z, .05, .4, .09, 'metal_mid')                             # the rails it rests on
        b.box(.05, -.3, Z, .3, .05, .1, 'metal_dark')                                        # the stop behind its nozzles

# ---- Prism Plate (Krett): a fan of crystal mirrors over an L of three cells; the cell at the front right (+x, +y) stays empty
def _facet(b, angle, r0, r1, w, z, h, dark=False):
    """A crystal blade out of the elbow along angle: narrow at the root, widest at a third, sharp at the tip; its two facets meet in a ridge that falls to the tip."""
    c, s = math.cos(angle), math.sin(angle)
    def at(r, side): return (c * r - s * side, s * r + c * side)
    mid = r0 + (r1 - r0) * .38
    a, l, t, r = at(r0, 0), at(mid, w / 2), at(r1, 0), at(mid, -w / 2)
    m = c * mid, s * mid
    lo, hi = ('krett_1', 'krett_2') if dark else ('krett_2', 'krett_3')
    top = [(*a, z + h * .55), (*l, z + .05), (*t, z + .04), (*r, z + .05), (*m, z + h)]
    base = [(*a, z), (*l, z), (*t, z), (*r, z)]
    v = [b.vert(p) for p in base + top]
    for f, k in (((4, 8, 5), hi), ((8, 6, 5), hi), ((4, 7, 8), lo), ((8, 7, 6), lo),
                 ((0, 4, 5, 1), 'krett_1'), ((1, 5, 6, 2), 'krett_1'), ((2, 6, 7, 3), 'krett_1'), ((3, 7, 4, 0), 'krett_1'), ((0, 1, 2, 3), 'krett_1')): b.face([v[i] for i in f], k)

def _prism_skid(b):
    """The shared skid, cut to the L."""
    e, g = .97, .03
    with b.flat(): b.prism([(-e, -e), (e, -e), (e, -g), (-g, -g), (-g, e), (-e, e)], 0, Z, 'metal_dark', top='deck_plate')
    for x, y in ((.9, -.9), (.9, -.1), (-.1, .9), (-.9, .9)):
        b.decal([(px, py, Z + .006) for px, py in hexagon(.05, x, y)], 'metal_black', (0, 0, 1))
        b.decal([(px, py, Z + .012) for px, py in hexagon(.022, x, y)], 'metal_light', (0, 0, 1))
    b.box(-.8, -.9, Z, .3, .1, .09, 'metal_mid', top='metal_black', inset=.012)
    for k in range(4): _rect(b, -.89 + k * .06, -.9, Z + .096, .04, .045, 'level_%d' % (k + 1))

def _prism(b):
    ox, oy = -.26, -.26                                                        # the elbow the fan grows from
    with b.flat():                                                             # a dark tray with a lit seam: the fan lies in it like a jewel
        e, g = .9, -.1
        b.prism([(-.82, -.68), (e, -.68), (e, g - .06), (g - .06, g - .06), (g - .06, e), (-.82, e)], Z, .075, 'krett_1', inset=.02)
    for x, y, sx, sy in ((.38, -.16, .92, .022), (-.16, .38, .022, .92)): _rect(b, x, y - .035 if sx > sy else y, .082, sx, sy, 'krett_glow') if sx > sy else _rect(b, x - .035, y, .082, sx, sy, 'krett_glow')
    with b.at((ox, oy, 0)), b.allow_clip():
        for deg, r1, w, h, dark in ((93, 1.13, .34, .3, 0), (117, 1.02, .36, .36, 1), (150, .62, .34, .3, 0), (186, .54, .32, .34, 1), (225, .56, .34, .3, 0), (264, .42, .3, .34, 1), (300, .5, .32, .3, 0), (333, .98, .36, .36, 1), (357, 1.13, .34, .3, 0)):
            _facet(b, math.radians(deg), .1, r1, w, .07, h, dark)
        for deg, r1, w in ((105, .62, .2), (168, .42, .18), (225, .46, .2), (282, .36, .18), (345, .62, .2)):   # the inner crown, standing on the outer blades
            _facet(b, math.radians(deg), .06, r1, w, .2, .32, 0)
    b.prism(hexagon(.17, ox, oy), Z, .46, 'metal_dark', top='metal_mid', inset=.03)
    b.prism(hexagon(.1, ox, oy), .46, .52, 'krett_1', top='krett_glow', inset=.02)
    b.box(.72, -.76, Z, .16, .2, .13, 'metal_mid', top='metal_light', inset=.02)      # the clamps that hold an alien thing on a human plate
    b.box(-.86, .72, Z, .12, .16, .13, 'metal_mid', top='metal_light', inset=.02)

def _spinner_skid(b):
    """The shared skid, a bar of three cells with the machine in the middle one."""
    with b.flat(): b.box(1, 0, 0, 2.94, .94, Z, 'metal_dark', top='deck_plate')
    for x in (-.4, 2.4):
        for y in (-.4, .4):
            b.decal([(px, py, Z + .006) for px, py in hexagon(.05, x, y)], 'metal_black', (0, 0, 1))
            b.decal([(px, py, Z + .012) for px, py in hexagon(.022, x, y)], 'metal_light', (0, 0, 1))
    b.box(-.27, -.4, Z, .3, .1, .09, 'metal_mid', top='metal_black', inset=.012)
    for k in range(4): _rect(b, -.36 + k * .06, -.4, Z + .096, .04, .045, 'level_%d' % (k + 1))

def _thread(b, p, q, w=.03, m='wenna_3'):
    """A flat ribbon seen from above."""
    dx, dy = q[0] - p[0], q[1] - p[1]; k = w / 2 / max(1e-6, math.hypot(dx, dy)); nx, ny = -dy * k, dx * k
    b.face([b.vert(v) for v in ((p[0] - nx, p[1] - ny, p[2]), (q[0] - nx, q[1] - ny, q[2]), (q[0] + nx, q[1] + ny, q[2]), (p[0] + nx, p[1] + ny, p[2]))], m)

def _spinner(b):
    """Web Spinner (Wenna): a cocoon held between two rock hooks, threads drawn from it over both outer cells to knots that glow."""
    with b.flat(): b.box(1, .04, Z, 2.7, .74, .04, 'wenna_1', top='wenna_1', inset=.02)
    thread = lambda *a: _thread(b, *a)
    with b.allow_clip():
        b.lathe((.52, .04, .34), (1.48, .04, .34), [(0, .05), (.16, .18), (.4, .27), (.6, .27), (.84, .18), (1, .05)], 8, ['wenna_2', 'wenna_3', 'wenna_2', 'wenna_3', 'wenna_2'])   # the cocoon
        for t in (.3, .5, .7):                                                                    # windings that shine through
            x = .52 + .96 * t; r = .28 if t == .5 else .257
            b.lathe((x - .018, .04, .34), (x + .018, .04, .34), [(0, r), (1, r)], 8, 'wenna_glow')
        for s in (-1, 1):
            cx = 1 + s                                                                            # the outer cell: a post of grown rock, a small net on it
            b.lathe((cx, .04, Z), (cx, .04, .4), [(0, .2), (.45, .11), (.8, .15), (1, .06)], 6, 'wenna_2', cap1='wenna_3')
            b.lathe((cx, .04, .4), (cx, .04, .5), [(0, .05), (.5, .075), (1, .02)], 6, 'wenna_glow')
            knots = [(cx + .36 * math.cos(a), .04 + .31 * math.sin(a)) for a in [math.radians(d) for d in (20, 80, 140, 200, 260, 320)]]
            for i, (x, y) in enumerate(knots):
                b.lathe((x, y, Z), (x, y, .18), [(0, .055), (1, .026)], 4, 'wenna_2', cap1='wenna_glow')
                n = knots[(i + 1) % 6]
                for z, f in ((.17, 1), (.31, .58)):                                               # two rings of thread
                    p, q = [(cx + (px - cx) * f, .04 + (py - .04) * f) for px, py in ((x, y), n)]
                    e = [(p[k] + (q[k] - p[k]) * .06, q[k] + (p[k] - q[k]) * .06) for k in (0, 1)]        # stops short of the corner: no two in one plane
                    thread((e[0][0], e[1][0], z), (e[0][1], e[1][1], z), .02, 'wenna_glow')
                thread((x, y, .17), (cx + (x - cx) * .2, .04 + (y - .04) * .2, .354), .02, 'wenna_glow')
            for y0 in (-.12, .2):                                                                 # the threads it is drawn from
                thread((1 + s * .42, .04, .37), (cx, y0, .3), .045, 'wenna_glow')
        for s in (-1, 1):                                                                         # the rock hooks people did not make, and the clamps they did
            b.lathe((1 + s * .3, .4, Z), (1 + s * .16, .2, .52), [(0, .09), (.6, .06), (1, .015)], 5, 'wenna_2')
            b.lathe((1 + s * .3, -.32, Z), (1 + s * .16, -.12, .52), [(0, .09), (.6, .06), (1, .015)], 5, 'wenna_2')
            b.box(1 + s * .44, .4, Z, .12, .1, .12, 'metal_mid', top='metal_light', inset=.015)

def _silk_skid(b):
    """The shared skid, cut to the T: a bar of three cells at the front, one cell behind its middle."""
    e, s, g = 1.47, .47, .03
    with b.flat(): b.prism([(-s, -.97), (s, -.97), (s, g), (e, g), (e, .97), (-e, .97), (-e, g), (-s, g)], 0, Z, 'metal_dark', top='deck_plate')
    for x, y in ((-1.4, .9), (1.4, .9), (-1.4, .1), (1.4, .1), (.4, -.9)):
        b.decal([(px, py, Z + .006) for px, py in hexagon(.05, x, y)], 'metal_black', (0, 0, 1))
        b.decal([(px, py, Z + .012) for px, py in hexagon(.022, x, y)], 'metal_light', (0, 0, 1))
    b.box(-.3, -.9, Z, .3, .1, .09, 'metal_mid', top='metal_black', inset=.012)
    for k in range(4): _rect(b, -.39 + k * .06, -.9, Z + .096, .04, .045, 'level_%d' % (k + 1))

def _silk(b):
    """Silk Cargo (Wenna): three silk bales wrung shut in the bar, threads of light in their folds; behind them an open one with our containers in it."""
    def bale(x, y, r, h, turn, twist):
        """A round bale of silk, wrung shut: folds and threads wind up to the knot."""
        prof = [(0, .84), (.3, 1), (.62, .88), (.86, .5), (1, .16)]
        n = 10; rings = []
        for i, (p, q) in enumerate(prof):
            a0 = turn + twist * p
            rings.append([b.vert((x + r * q * (1 if k % 2 else .86) * math.cos(a0 + 2 * math.pi * k / n), y + r * q * (1 if k % 2 else .86) * math.sin(a0 + 2 * math.pi * k / n), Z + (h - Z) * p)) for k in range(n)])
        for lo, hi in zip(rings, rings[1:]):
            for k in range(n): b.face([lo[k], lo[(k + 1) % n], hi[(k + 1) % n], hi[k]], 'wenna_3' if k % 2 else 'wenna_2')     # a light and a dark side to each fold
        b.lathe((x, y, h - .03), (x, y, h + .08), [(0, .075), (.4, .05), (1, .13)], 5, ['wenna_glow', 'wenna_3'], cap1='wenna_2', phase=turn)     # tied, then the loose end
        for k in range(1, n, 4):                                                                  # threads along some of the folds
            pts = []
            for p, q in prof[1:]:
                a = turn + twist * p + 2 * math.pi * k / n
                pts.append((x + (r * q + .014) * math.cos(a), y + (r * q + .014) * math.sin(a), Z + (h - Z) * p + .014))
            for p, q in zip(pts, pts[1:]): _thread(b, p, q, .03, 'wenna_glow')
    with b.allow_clip():
        bale(-1.0, .5, .44, .44, .2, 1.1); bale(-.02, .52, .47, .56, .6, 1.3); bale(1.0, .47, .42, .5, .9, 1.0)
        for x in (-.5, .5):                                                                        # rock the Wenna grew between them, and the rope they hang on
            b.lathe((x, .86, Z), (x, .8, .42), [(0, .09), (.6, .055), (1, .015)], 5, 'wenna_2')
            b.lathe((x, .14, Z), (x, .2, .42), [(0, .09), (.6, .055), (1, .015)], 5, 'wenna_2')
        n = 9; ring = lambda r, z: [(.0 + r * math.cos(2 * math.pi * k / n), -.42 + r * math.sin(2 * math.pi * k / n), z) for k in range(n)]
        levels = [ring(.36, Z), ring(.43, .2), ring(.4, .32), ring(.35, .36), ring(.325, .35), ring(.3, .16)]       # the open sack: out, up over its rolled rim and in again
        v = [[b.vert(p) for p in l] for l in levels]
        for (lo, hi), m in zip(zip(v, v[1:]), ('wenna_2', 'wenna_3', 'wenna_2', 'wenna_glow', 'wenna_1')):
            for k in range(n): b.face([lo[k], lo[(k + 1) % n], hi[(k + 1) % n], hi[k]], m)
        b.face(v[-1], 'wenna_1')
        for (x, y, z, sx, sy), m in (((-.1, -.36, .16, .3, .16), 'mod_cargo'), ((.12, -.52, .16, .16, .24), 'metal'), ((-.12, -.55, .16, .18, .12), 'mod_cargo')):
            b.box(x, y, z, sx, sy, .24, m, inset=.012)

def _bell(b, x, y, r, h, z=Z, segs=8, core='oolm_glow', turn=0.0, ribs=4):
    """An Oolm bell on the skid, dark as their ships: a black skirt, a moss dome, a black crown round a dim core (none: `core` None), a few thin pale ribs."""
    prof = [(0, 1.0), (.14, 1.05), (.52, .83), (.84, .46), (1, .26)]
    b.lathe((x, y, z - .012), (x, y, z + h), [(t, r * q) for t, q in prof], segs, ['oolm_1', 'oolm_2', 'oolm_1', 'oolm_1'], cap1='oolm_1', phase=turn)
    for k in range(ribs):
        a = turn + math.pi / segs + 2 * math.pi * k / ribs; f = math.cos(math.pi / segs)            # along the middle of a flat side
        pts = [(x + (r * q * f + .012) * math.cos(a), y + (r * q * f + .012) * math.sin(a), z + h * t + .012) for t, q in prof[1:4]]
        w = .05 * r + .008; v = [(b.vert((px + w * math.sin(a), py - w * math.cos(a), pz)), b.vert((px - w * math.sin(a), py + w * math.cos(a), pz))) for px, py, pz in pts]
        for (p0, p1), (q0, q1) in zip(v, v[1:]): b.face([p0, p1, q1, q0], 'oolm_3')
    if core: b.lathe((x, y, z + h - .01), (x, y, z + h + r * .1), [(0, r * .17), (1, r * .09)], 5, core)

def _cord(b, pts, w=.09, m='oolm_2', beads=()):
    """A fleshy cord along points, thinner to its end; a bead of light at the points `beads`."""
    n = len(pts)
    for i, (p, q) in enumerate(zip(pts, pts[1:])):
        b.lathe((*p, Z + w * 1.03), (*q, Z + w * 1.03 * (1 - .3 / n)), [(0, w * (1 - .5 * i / n)), (1, w * (1 - .5 * (i + 1) / n))], 4, m if i % 2 else 'oolm_1')
    for i in beads: b.lathe((*pts[i], Z + w * 1.2), (*pts[i], Z + w * 2.1), [(0, w * .55), (1, w * .25)], 4, 'oolm_glow')

def _odd_skid(b, pts, bolts, desk):
    """The shared skid cut to an odd shape: its outline, its locks and the desk with the four level lamps."""
    with b.flat(): b.prism(pts, 0, Z, 'metal_dark', top='deck_plate')
    for x, y in bolts:
        b.decal([(px, py, Z + .006) for px, py in hexagon(.05, x, y)], 'metal_black', (0, 0, 1))
        b.decal([(px, py, Z + .012) for px, py in hexagon(.022, x, y)], 'metal_light', (0, 0, 1))
    x, y = desk
    b.box(x, y, Z, .3, .1, .09, 'metal_mid', top='metal_black', inset=.012)
    for k in range(4): _rect(b, x - .09 + k * .06, y, Z + .096, .04, .045, 'level_%d' % (k + 1))

def _lightless_skid(b):
    """A Z: cells 1 and 2 of the front row, 2 and 3 of the back row."""
    e, m, o, g = 1.47, .47, .97, .03
    _odd_skid(b, [(-m, -o), (e, -o), (e, -g), (m, -g), (m, o), (-e, o), (-e, g), (-m, g)], ((-1.4, .9), (-1.4, .1), (1.4, -.9), (1.4, -.1), (.4, .9), (-.4, -.9)), (-1.22, .12))

def _lightless(b):
    """Lightless Drive (Oolm): a great bell over the two middle cells, dark petals folded shut over its own light so that only slits of it show; a small bell on each arm drinks the ship's light through a cord."""
    with b.allow_clip():
        _bell(b, 0, 0, .47, .4, segs=8, core=None, ribs=0)
        b.lathe((0, 0, .44), (0, 0, .5), [(0, .25), (1, .2)], 8, 'oolm_glow')                      # the light it keeps in
        n = 7
        for k in range(n):                                                                        # the hood: petals that lean in and overlap
            a = 2 * math.pi * k / n; c, s = math.cos(a), math.sin(a); u = (-s, c)
            P = [(.45, .15, .3), (.36, .145, .5), (.17, .07, .6), (.04, .012, .585)]
            v = [[b.vert((c * (r + e) - u[0] * (w * f - .05), s * (r + e) - u[1] * (w * f - .05), z + e)) for f, e in ((1, .035 * min(1, r * 4)), (-1, 0))] for r, w, z in P]     # one edge lies on the next petal
            for i, (p, q) in enumerate(zip(v, v[1:])): b.face([p[0], p[1], q[1], q[0]], ('oolm_2', 'oolm_1', 'oolm_1')[i])
            low = [[b.vert((c * (r + e - .02) - u[0] * (w * f - .05), s * (r + e - .02) - u[1] * (w * f - .05), z + e - .02)) for f, e in ((1, .035 * min(1, r * 4)), (-1, 0))] for r, w, z in P[:3]]     # its inner side
            for p, q in zip(low, low[1:]): b.face([q[0], q[1], p[1], p[0]], 'oolm_1')
        for s in (-1, 1):
            x, y = s, -s * .5                                                                      # the arms: front left, back right
            _bell(b, x, y, .31, .26, turn=.2 * s)
            _cord(b, [(x - s * .26, y + s * .06), (x - s * .42, y - s * .1), (x - s * .56, y + s * .1), (x - s * .68, y + s * .16)], .075, beads=(1, 2))
            for k in (-1, 1):                                                                      # frills that trail off the arm
                _cord(b, [(x + s * .1, y + k * .27), (x + s * .24, y + k * .34), (x + s * .4, y + k * .3)], .045, 'oolm_3')
        for s in (-1, 1): _cord(b, [(0, s * .44), (s * .07, s * .62), (-s * .03, s * .78), (s * .05, s * .92)], .075)   # two tails along the middle cells

def _budding_skid(b):
    """An L: a column of three cells and one cell at the right of its foot."""
    e, g, o = .97, .03, 1.47
    _odd_skid(b, [(-e, -o), (e, -o), (e, -.53), (-g, -.53), (-g, o), (-e, o)], ((-.9, 1.4), (-.1, 1.4), (-.9, -1.4), (.9, -1.4), (.9, -.6)), (-.28, 1.1))

def _budding(b):
    """Budding Bot (Oolm): a mother bell at the corner; buds swell on her cord up the column, each smaller; to the right one has just come loose, with feelers of its own: the next repair bot."""
    with b.allow_clip():
        _bell(b, -.5, -1.0, .44, .42)
        _cord(b, [(-.5, -.62), (-.42, -.36), (-.5, -.1), (-.42, .22), (-.55, .5), (-.46, .78), (-.62, 1.02)], .11, beads=(1, 3, 5))
        for x, y, r, h, t in ((-.5, -.14, .31, .3, .1), (-.55, .5, .225, .22, .3), (-.68, 1.05, .15, .15, 0)): _bell(b, x, y, r, h, segs=6, turn=t, ribs=3)
        for x, y, r in ((-.2, .2, .1), (-.8, .24, .085), (-.83, -.48, .09)): b.lathe((x, y, Z - .012), (x, y, Z + r), [(0, r), (.55, r * .85), (1, r * .3)], 5, ['oolm_1', 'oolm_2'], cap1='oolm_3')   # not yet a bud
        _bell(b, .52, -1.0, .3, .28, z=Z + .1, segs=6, turn=.15, ribs=3)                                           # the loose one stands on its feelers
        for k in range(4):
            a = 2 * math.pi * k / 4 + .75; c, s = math.cos(a), math.sin(a)
            b.lathe((.52 + .22 * c, -1 + .22 * s, Z + .14), (.52 + .4 * c, -1 + .38 * s, Z), [(0, .05), (1, .022)], 4, 'oolm_3')
        b.lathe((-.08, -1.0, Z + .13), (.22, -1.0, Z + .17), [(0, .13), (.5, .045), (1, .09)], 6, ['oolm_2', 'oolm_glow'])   # the neck between mother and child, nearly through

def _sq(h, x=0.0, y=0.0, turn=False): return [(x, y - h), (x + h, y), (x, y + h), (x - h, y)] if turn else [(x - h, y - h), (x + h, y - h), (x + h, y + h), (x - h, y + h)]

def _vault_skid(b):
    """A plus: one cell in the middle and one on each side of it."""
    e, m = 1.47, .47
    _odd_skid(b, [(-m, -e), (m, -e), (m, -m), (e, -m), (e, m), (m, m), (m, e), (-m, e), (-m, m), (-e, m), (-e, -m), (-m, -m)],
              ((-.4, 1.4), (.4, 1.4), (-1.4, .4), (1.4, .4), (-1.4, -.4), (1.4, -.4)), (0, -1.4))

def _vault(b):
    """Vault Cargo (Tesk): a sealed stepped vault, squares inside squares, and a strongbox on each arm, held to it by two bolts; one square of light on top says it is locked."""
    with b.flat():
        b.prism(_sq(.46), Z, .2, 'tesk_1', top='tesk_2', inset=.02)
        b.prism(_sq(.41), .2, .34, 'tesk_1', bevel=.025, bev='tesk_3')
        b.prism(_sq(.4, turn=True), .34, .43, 'tesk_1', top='tesk_2')                     # the door: turned on its corner
        b.prism(_sq(.185), .43, .51, 'tesk_1', top='tesk_3')
        b.prism(_sq(.13, turn=True), .51, .55, 'tesk_1', top='tesk_glow')
        for x in (-.3, .3):
            for y in (-.3, .3): b.prism(_sq(.055, x, y), .34, .4, 'metal_dark', top='metal_light')      # the bolts of the door
        for k in range(4):
            with b.at(rz=k * math.pi / 2):
                far = .92 if k != 2 else .87                                              # the arm toward you leaves room for the desk
                b.prism(_sq(.33 if k != 2 else .28, 0, far), Z, .27, 'tesk_1', top='tesk_2', inset=.015)
                b.prism(_sq(.25 if k != 2 else .21, 0, far), .27, .33, 'tesk_1', bevel=.02, bev='tesk_3')
                b.prism(_sq(.17 if k != 2 else .14, 0, far, True), .33, .37, 'tesk_1', top='tesk_3')
                for x in (-.2, .2): b.box(x, .53, .13, .09, .3, .09, 'metal_mid', top='metal_light')     # two bolts slide into the vault

def _ledger_skid(b):
    """A U: three cells in the near row and one beyond each end of it."""
    e, m, o, g = 1.47, .53, .97, -.03
    _odd_skid(b, [(-e, -o), (e, -o), (e, o), (m, o), (m, g), (-m, g), (-m, o), (-e, o)], ((-1.4, .9), (-.6, .9), (.6, .9), (1.4, .9), (-1.4, -.9), (1.4, -.9)), (0, -.88))

def _ledger(b):
    """Ledger (Tesk): what you have and what you owe, two stacks of square tablets, every second one turned; between them the board of accounts, small squares lit or dark, and over it the beam that weighs one against the other."""
    with b.flat():
        for s, n in ((-1, 6), (1, 3)):
            x, y = s, .42
            b.prism(_sq(.42, x, y), Z, .1, 'tesk_1', top='tesk_2')
            for i in range(n):
                z = .1 + i * .066
                b.prism(_sq(.4 if i % 2 else .3, x, y, turn=bool(i % 2)), z, z + .05, 'tesk_1', top=('tesk_3', 'tesk_2')[i % 2])
            z = .1 + n * .066
            b.prism(_sq(.13, x, y), z, z + .04, 'tesk_1', top='tesk_glow')
            b.prism(_sq(.3, s * 1.0, -.36), Z, .22, 'tesk_1', top='tesk_2', inset=.02)      # the foot the beam stands on
            b.prism(_sq(.2, s * 1.0, -.36, True), .22, .3, 'tesk_1', top='tesk_3')
        b.box(0, -.44, Z, 1.2, .62, .07, 'tesk_1', top='tesk_1', bevel=.02, bev='tesk_3')
        for i in range(7):
            for j in range(3):
                lit = (i * 3 + j * 5) % 7 < 3 if i < 5 else False                          # a page that is not full yet
                b.prism(_sq(.052, -.48 + i * .16, -.28 - j * .16), Z + .07, Z + .085, 'tesk_1', top='tesk_glow' if lit else 'tesk_2')
        b.box(0, -.36, .3, 2.1, .05, .05, 'metal_mid', top='metal_light')          # between two rows, so it hides none
        b.prism(_sq(.1, .4, -.36, True), .29, .4, 'tesk_1', top='tesk_3')                  # the weight, nearer to what you owe

def _echo_skid(b):
    """A long T: the whole front row and the middle cells of the two rows behind it."""
    e, m, g = 1.47, .47, .53
    _odd_skid(b, [(-m, -e), (m, -e), (m, g), (e, g), (e, e), (-e, e), (-e, g), (-m, g)], ((-1.4, 1.4), (1.4, 1.4), (-1.4, .6), (1.4, .6), (.4, -1.4), (-.4, -1.4)), (0, -1.4))

def _echo(b):
    """Echo Dish (Umbra): a cupped ear over the front row, its ribs rising from the root to a scalloped rim; arcs of light on the skin are the sound that comes in, a horn behind the root leads it to the cocoon that hears."""
    x0, y0, z0, n = 0, .4, Z + .1, 9
    def rib(k, t):                                                                                # t: 0 at the root, 1 at the rim; the middle ribs rise highest
        a = math.radians(9 + 162 * k / (n - 1)); up = .16 + .2 * math.sin(a)
        return (x0 + 1.38 * t * math.cos(a), y0 + 1.03 * t * math.sin(a), z0 + up * t * t)
    with b.allow_clip():
        steps, skin = (.1, .5, .78, 1.0), ('umbra_1', 'umbra_1', 'umbra_2')
        row = [[b.vert(rib(k / 2, t * (.93 if k % 2 and t == 1 else 1))) for t in steps] for k in range(2 * n - 1)]     # the skin: between two ribs its edge draws in
        for v, w in zip(row, row[1:]):
            for i in range(3): b.face([v[i], v[i + 1], w[i + 1], w[i]], skin[i])
        low = [[b.vert((x, y, z - .055)) for x, y, z in (rib(k, t) for t in (.1, .62, .95))] for k in range(0, n, 2)]          # its underside, which only the shop's pedestal shows
        for v, w in zip(low, low[1:]):
            for i in range(2): b.face([w[i], w[i + 1], v[i + 1], v[i]], 'umbra_1')
        for k in range(n):                                                                        # the ribs, each with a claw that reaches past the skin
            p, q = rib(k, .08), rib(k, 1.02)
            m = rib(k, .6)
            b.cyl((p[0], p[1], p[2] + .012), (m[0], m[1], m[2] + .012), .036, .028, 4, 'umbra_3')
            b.cyl((m[0], m[1], m[2] + .012), (q[0], q[1], q[2] + .016), .028, .012, 4, 'umbra_3')
        for t, k0, k1 in ((.36, 3, 5), (.62, 2, 6), (.88, 1, 7)):                                 # the sound: three arcs over the ribs, each longer
            for k in range(k0, k1):
                p, q = rib(k, t), rib(k + 1, t)
                b.cyl((p[0], p[1], p[2] + .035), (q[0], q[1], q[2] + .035), .016, .016, 3, 'umbra_glow')
        b.cyl((0, y0, z0 + .06), (0, .74, .5), .03, .018, 4, 'umbra_3')                           # the arm and the bead it listens with
        b.lathe((0, .76, .45), (0, .76, .59), [(0, .025), (.3, .06), (.7, .06), (1, .025)], 6, 'umbra_glow')
        b.lathe((0, .56, Z + .17), (0, -.68, Z + .16), [(0, .17), (.16, .11), (.5, .085), (1, .1)], 6, ['umbra_3', 'umbra_2', 'umbra_1'])     # the horn down the stem
        b.lathe((0, -.6, Z + .19), (0, -1.28, Z + .19), [(0, .09), (.25, .2), (.6, .215), (.85, .14), (1, .04)], 8, ['umbra_2', 'umbra_1', 'umbra_2', 'umbra_3'])   # the cocoon that hears
        b.lathe((0, -.87, Z + .19), (0, -.91, Z + .19), [(0, .222), (1, .222)], 8, 'umbra_glow')
        for s in (-1, 1):
            b.lathe((s * .08, .1, Z + .13), (s * .34, -.38, Z + .15), [(0, .03), (.55, .05), (1, .12)], 6, ['umbra_2', 'umbra_3'], cap1='umbra_1')

def _drift_skid(b):
    """A block of four cells and a fifth at the left of the row behind it."""
    e, g, o = .97, .03, 1.47
    _odd_skid(b, [(-e, -o), (-g, -o), (-g, -.47), (e, -.47), (e, o), (-e, o)], ((-.9, 1.4), (.9, 1.4), (.9, -.4), (-.9, -1.4), (-.1, -1.4)), (-.5, -1.4))

def _drift(b):
    """Drift Sac (Oolm): a pleated sac swollen with gas over the block, tied down by three cords, a slow light under its crown; on the fifth cell a small bell lies asleep on its side."""
    cx, cy, n = .03, .5, 9
    with b.allow_clip():
        rings = ((.6, Z), (.83, Z + .13), (.86, .25), (.7, .42), (.4, .53), (.2, .56))
        rows = []
        for r, z in rings:                                                                        # every second line is a seam that draws in
            rows.append([b.vert((cx + r * (1 if k % 2 else .86) * math.cos(math.pi * k / n), cy + r * 1.04 * (1 if k % 2 else .86) * math.sin(math.pi * k / n), z - (.0 if k % 2 else .025))) for k in range(2 * n)])
        for i, (p, q) in enumerate(zip(rows, rows[1:])):
            for k in range(2 * n):
                j = (k + 1) % (2 * n)
                b.face([p[k], p[j], q[j], q[k]], ('oolm_1', 'oolm_1', 'oolm_1', 'oolm_2', 'oolm_1')[i])
        b.lathe((cx, cy, .5), (cx, cy, .6), [(0, .2), (.5, .17), (1, .06)], 9, ['oolm_glow', 'oolm_3'], cap1='oolm_3')      # the crown: light only in the slit under its lid
        for k in range(n):                                                                        # pale seams
            a = math.pi * 2 * k / n
            pts = [(cx + r * .87 * math.cos(a), cy + r * .905 * math.sin(a), z - .012) for r, z in rings[1:5]]
            for p, q in zip(pts, pts[1:]): b.cyl(p, q, .026, .02, 3, 'oolm_3')
        for a in (.3, 2.75, 5.3):                                                                # the cords that hold it down
            c, s = math.cos(a), math.sin(a)
            _cord(b, [(cx + .7 * c, cy + .72 * s), (cx + .9 * c, cy + .92 * s)], .085, 'oolm_2', beads=(1,))
        _cord(b, [(-.42, -.24), (-.62, -.44), (-.78, -.66)], .1, beads=(1,))                      # to the sleeper
        at = lambda t, u=0.0: (-.84 + .5 * t + .13 * u, -.82 - .13 * t + .5 * u)                  # along the bell that lies on its side, its mouth to the right
        b.lathe((*at(0), Z + .17), (*at(1), Z + .2), [(0, .07), (.2, .17), (.55, .215), (.9, .235), (1, .2)], 8, ['oolm_3', 'oolm_2', 'oolm_1', 'oolm_3'], cap1='oolm_1')
        for u, l in ((-.24, .36), (.02, .27), (.22, .33)):                                        # its feelers hang out of the mouth
            p, q, r = at(.96, u), at(1.0 + l, u * 1.25), at(1.02 + 1.55 * l, u * 1.1 - .12)
            b.cyl((*p, Z + .16), (*q, Z + .05), .035, .028, 3, 'oolm_3'); b.cyl((*q, Z + .05), (*r, Z + .03), .028, .012, 3, 'oolm_2')

def _throat(b, rows, high=1.18, n=5):
    """An Umbra throat that lies on the plate: half rings across the way it runs, [(x, y, angle, radius, material up to the next)]; high: its height as a share of the radius."""
    row = []
    for x, y, a, r, _ in rows:
        nx, ny = -math.sin(a), math.cos(a)
        row.append([b.vert((x + nx * r * math.cos(math.pi * k / n), y + ny * r * math.cos(math.pi * k / n), Z + .012 + high * r * math.sin(math.pi * k / n))) for k in range(n + 1)])
    for q, v, w in zip(rows, row, row[1:]):
        for k in range(n): b.face([v[k], v[k + 1], w[k + 1], w[k]], q[4])

def _muffler_skid(b):
    """A stair: two cells down the left, two in the middle, one more to the right."""
    e, m, g = 1.47, .47, .53
    _odd_skid(b, [(-m, -e), (e, -e), (e, -g), (m, -g), (m, m), (-g, m), (-g, e), (-e, e), (-e, -m), (-m, -m)],
              ((-1.4, 1.4), (-.6, 1.4), (-1.4, -.4), (.4, .4), (-.4, -1.4), (1.4, -.6)), (1, -1.4))

def _muffler(b):
    """Muffler (Umbra): a horn takes the sound in, one thick throat winds down the stair through three chambers wrapped in pale folds, and the light between them gets thinner until the shut tail has none."""
    def bend(cx, cy, a0, turn, r, folds, neck0, neck1):
        """A chamber round one bend: a quarter circle about (cx, cy), swollen in its middle, with folds that stand proud of it."""
        out, m = [], folds * 3 + 1
        for i in range(m + 1):
            t = i / m; a = a0 + turn * math.pi / 2 * t
            w = (neck0 + (neck1 - neck0) * t) + (r - max(neck0, neck1)) * math.sin(math.pi * t) ** .8
            fold = i % 3 == 2
            out.append((cx + .45 * math.cos(a), cy + .45 * math.sin(a), a + turn * math.pi / 2, w * (1.13 if fold else 1), 'umbra_3' if i % 3 in (1, 2) else ('umbra_1', 'umbra_2')[0 < i < m - 1]))
        return out
    def light(x, y, a, r, g):
        """A ring of light round the throat, g long."""
        dx, dy = math.cos(a) * g / 2, math.sin(a) * g / 2
        return [(x - dx, y - dy, a, r, 'umbra_1'), (x - dx, y - dy, a, r + .03, 'umbra_glow'), (x + dx, y + dy, a, r + .03, 'umbra_1'), (x + dx, y + dy, a, r, 'umbra_1')]
    down, right = -math.pi / 2, 0
    with b.allow_clip():
        rows = [(-1, .82, down, .22, 'umbra_1')] + light(-1, .5, down, .21, .06)
        rows += bend(-.55, .45, math.pi, 1, .4, 3, .21, .19) + light(-.5, 0, right, .19, .04)
        rows += bend(-.45, -.45, math.pi / 2, -1, .35, 3, .19, .17) + light(0, -.5, down, .17, .02)
        rows += bend(.45, -.55, math.pi, 1, .31, 3, .17, .18)
        for x, r in ((.46, .23), (.72, .19), (.96, .145)):                                          # the tail: lid over lid, shut
            rows += [(x, -1, right, r, 'umbra_3'), (x + .07, -1, right, r * .98, 'umbra_2'), (x + .25, -1, right, r * .62, 'umbra_1')]
        rows.append((1.3, -1, right, .02, 'umbra_1'))
        _throat(b, rows)
        x, y, m = -1, 1.0, 12                                                                       # the horn: a scalloped cup that opens upward, light in its throat
        cup = []
        for r, z, mat in ((.2, Z + .012, 'umbra_1'), (.24, .2, 'umbra_2'), (.44, .5, 'umbra_3'), (.38, .5, 'umbra_2'), (.25, .32, 'umbra_glow'), (.19, .27, 'umbra_1')):
            k = [r * (1 if i % 2 or r < .3 else .9) for i in range(m)]
            cup.append(([b.vert((x + k[i] * math.cos(2 * math.pi * i / m), y + k[i] * math.sin(2 * math.pi * i / m) * .98, z + (.05 if r > .4 and i % 2 else 0))) for i in range(m)], mat))
        for (p, mat), (q, _) in zip(cup, cup[1:]):
            for i in range(m): b.face([p[i], p[(i + 1) % m], q[(i + 1) % m], q[i]], mat)
        b.face(cup[-1][0], 'umbra_1')

def _bell_skid(b):
    """A corner: three cells down the left and two more along the front."""
    e, g = 1.47, .53
    _odd_skid(b, [(-e, -e), (e, -e), (e, -g), (-g, -g), (-g, e), (-e, e)], ((-1.4, 1.4), (-.6, 1.4), (-1.4, -1.4), (1.4, -.6), (1.4, -1.4)), (.2, -1.4))

def _umbra_bell(b):
    """Bell (Umbra): a pleated bell in the corner, an arm with its hammer drawn back to strike it, and on the other side the horn the sound runs out of, three arcs of light on it, each longer."""
    x, y, m = -1, -1, 16
    with b.allow_clip():
        rows = []
        for r, z, dip in ((.46, Z + .012, .93), (.45, .12, .93), (.35, .24, .9), (.27, .4, .9), (.23, .49, .94), (.215, .515, .96), (.13, .6, 1)):       # every second line is a pleat that draws in
            rows.append([b.vert((x + r * (1 if k % 2 else dip) * math.cos(2 * math.pi * k / m), y + r * (1 if k % 2 else dip) * math.sin(2 * math.pi * k / m), z)) for k in range(m)])
        for i, (p, q) in enumerate(zip(rows, rows[1:])):
            for k in range(m): b.face([p[k], p[(k + 1) % m], q[(k + 1) % m], q[k]], ('umbra_3', 'umbra_2', 'umbra_1', 'umbra_2', 'umbra_glow', 'umbra_3')[i])
        b.face(rows[-1], 'umbra_3')
        for k in range(0, m, 2):                                                                 # pale seams on the pleats
            a = 2 * math.pi * (k + 1) / m
            pts = [(x + r * math.cos(a), y + r * math.sin(a), z + .01) for r, z in ((.45, .12), (.35, .24), (.225, .49))]
            for p, q in zip(pts, pts[1:]): b.cyl(p, q, .02, .015, 3, 'umbra_3')
        down = -math.pi / 2
        arm = [(-1, 1.36, down, .1, 'umbra_1')]                                                   # the arm: its coiled root, folded like a spring
        for i in range(3):
            t = 1.28 - i * .17; w = (.33, .36, .31)[i]
            arm += [(-1, t, down, w * .84, 'umbra_3'), (-1, t - .05, down, w, 'umbra_3'), (-1, t - .1, down, w * .84, 'umbra_1')]
        arm += [(-1, .72, down, .2, 'umbra_2'), (-1, .42, down, .13, 'umbra_1')]
        _throat(b, arm)
        b.lathe((-1, .5, .17), (-1, .3, .24), [(0, .1), (.5, .15), (1, .1)], 6, 'umbra_3')         # the joint
        b.cyl((-1, .34, .24), (-1, -.12, .36), .085, .055, 5, 'umbra_2')
        b.lathe((-1, -.02, .33), (-1, -.36, .42), [(0, .06), (.2, .16), (.65, .19), (1, .1)], 8, ['umbra_1', 'umbra_3', 'umbra_3'], cap1='umbra_glow')     # the hammer, the spot that strikes is lit
        out = [(-.62, -1, 0, .16, 'umbra_2')]                                                     # the sound that runs out
        for i in range(3):
            t = -.3 + i * .58; w = .2 + i * .085
            out += [(t, -1, 0, w, 'umbra_1'), (t, -1, 0, w + .03, 'umbra_glow'), (t + .05, -1, 0, w + .032, 'umbra_1'), (t + .05, -1, 0, w + .005, 'umbra_2' if i < 2 else 'umbra_3')]
        out += [(1.12, -1, 0, .41, 'umbra_3'), (1.3, -1, 0, .44, 'umbra_1'), (1.24, -1, 0, .34, 'umbra_1'), (.9, -1, 0, .05, 'umbra_1')]
        _throat(b, out, .62)

MODULES = {'generator': {(1, 1): _generator_1x1, (1, 2): _generator_1x2, (2, 2): _generator_2x2, 'm4': _generator_m4},
           'shield': {(1, 1): _shield_1x1, (1, 2): _shield_1x2, (2, 2): _shield_2x2, 'm4': _shield_m4},
           'cargo': {(1, 1): _cargo_1x1, (1, 2): _cargo_1x2, (2, 2): _cargo_2x2, 'm4': _cargo_m4},
           'repair': {(1, 1): _repair}, 'pickup': {(1, 1): _pickup}, 'cloak': {(1, 1): _cloak},
           'robot': {(1, 1): _robot}, 'prism': {(2, 2): _prism}, 'spinner': {(3, 1): _spinner}, 'silkcargo': {(3, 2): _silk},
           'lightless': {(3, 2): _lightless}, 'budding': {(2, 3): _budding},
           'vault': {(3, 3): _vault}, 'ledger': {(3, 2): _ledger},
           'echo': {(3, 3): _echo}, 'drift': {(2, 3): _drift},
           'muffler': {(3, 3): _muffler}, 'bell': {(3, 3): _umbra_bell}}

def module(kind, w, d, m4=False):
    def f(b):
        if kind == 'prism': _prism_skid(b)
        elif kind == 'silkcargo': _silk_skid(b)
        elif kind == 'lightless': _lightless_skid(b)
        elif kind == 'budding': _budding_skid(b)
        elif kind == 'vault': _vault_skid(b)
        elif kind == 'ledger': _ledger_skid(b)
        elif kind == 'echo': _echo_skid(b)
        elif kind == 'drift': _drift_skid(b)
        elif kind == 'muffler': _muffler_skid(b)
        elif kind == 'bell': _bell_skid(b)
        elif kind == 'spinner':
            with b.at((-1, 0, 0)): _spinner_skid(b); _spinner(b)     # drawn from its first cell, stands on the middle one
            return
        else: _skid(b, w, d)
        MODULES[kind]['m4' if m4 else (w, d)](b)
    return f

def _heavy(g):
    """Heavy laser: the pulse gun's mount, a taller housing, one thick barrel with cooling rings, a radiator at the back."""
    g.prism(hexagon(.3), 0, .3, 'metal_dark', top='metal_mid', inset=.06)
    g.box(0, -.22, .08, .3, .16, .16, 'metal_mid', top='metal_light')
    for k in range(4): g.box(-.12 + .08 * k, -.22, .24, .03, .16, .03, 'metal_light')
    g.lathe((0, .2, .18), (0, 1.18, .18), [(0, .1), (.15, .09), (1, .065)], 6, 'metal_mid', cap1='laser_glow')
    for t in (.4, .62, .84):
        g.lathe((0, t, .18), (0, t + .06, .18), [(0, .12), (1, .12)], 6, 'metal_dark')

def _shard(g):
    """Shard Laser (Krett): the human mount, two broad crystal blades that part like a tongue, a mint seam between them."""
    g.prism(hexagon(.3), 0, .16, 'metal_dark', top='metal_mid', inset=.05)
    g.box(0, -.23, .1, .36, .12, .15, 'metal_mid', top='metal_light', inset=.01)
    def ridge(pts, z0, z1, lo, hi):
        """A crystal blade from its outline [root, outer edge, tip, inner edge]; the ridge runs from the root to the tip."""
        r, o, p, n = pts
        m = (r[0] * .45 + p[0] * .15 + (o[0] + n[0]) * .2, r[1] * .45 + p[1] * .15 + (o[1] + n[1]) * .2)
        v = [g.vert((x, y, z0)) for x, y in pts] + [g.vert((x, y, z0 + .05)) for x, y in pts] + [g.vert((*m, z1))]
        flip = (o[0] - r[0]) * (p[1] - r[1]) - (o[1] - r[1]) * (p[0] - r[0]) < 0
        for f, k in (((4, 5, 8), lo), ((5, 6, 8), lo), ((6, 7, 8), hi), ((7, 4, 8), hi), ((0, 1, 5, 4), 'krett_1'), ((1, 2, 6, 5), 'krett_1'), ((2, 3, 7, 6), 'krett_1'), ((3, 0, 4, 7), 'krett_1'), ((3, 2, 1, 0), 'krett_1')):
            g.face([v[i] for i in (f[::-1] if flip else f)], k)
    with g.allow_clip():
        for s in (-1, 1):
            ridge([(s * .05, -.12), (s * .3, .28), (s * .24, 1.15), (s * .045, .5)], .12, .36, 'krett_2', 'krett_3')     # the fork
            ridge([(s * .12, .06), (s * .4, .02), (s * .47, -.42), (s * .2, -.16)], .1, .28, 'krett_1', 'krett_2')      # the splinter swept back
            ridge([(s * .2, .2), (s * .36, .3), (s * .42, .72), (s * .26, .46)], .1, .22, 'krett_2', 'krett_3')         # a small one grown beside the fork
        g.box(0, .2, .14, .06, .62, .1, 'krett_1', top='krett_glow')
        g.prism(hexagon(.09, 0, -.05), .16, .37, 'metal_dark', top='krett_glow', inset=.02)

# ---- Thrusters, the inside: a machine of its own per mark, drawn in Fit on the engine tile. The stern wall is at y = -.79 from the
# tile's middle (the same in every ship) and each machine reaches it: no gap. The nozzle outside is a library part (shipkit NOZZLES).
AX = .3   # the height of an engine's axis: the middle of the floor, where the nozzle outside sits
WALL = -.8

def _along(b, x, z, y0, y1, prof, m, segs=8, **kw):
    b.lathe((x, y0, z), (x, y1, z), prof, segs, m, phase=math.pi / segs, **kw)

def _engine_base(b, mark, w=.8):
    """The cradle every engine stands on, the flange on the stern wall and the four level lamps."""
    with b.flat():
        b.box(0, -.04, 0, w, .94, Z, 'metal_dark', top='deck_plate', chamfer=.05)
        b.box(0, WALL + .08, 0, w - .14, .14, .09, 'metal_mid', top='metal_dark')
    b.box(-w / 2 + .1, .38, Z, .06, .2, .05, 'metal_mid', top='metal_black')
    for k in range(4): _rect(b, -w / 2 + .1, .31 + k * .047, Z + .056, .04, .033, 'level_%d' % (k + 1))

def _flange(b, x, r):
    """Where an engine goes through the hull: a collar flat on the wall."""
    _along(b, x, AX, WALL + .09, WALL, [(0, r), (1, r)], 'metal_light', cap0='metal_light')

def _engine_1(b):
    """M1, the rocket: a fuel tank and an oxidiser tank, the pump with its blue port, two feed pipes, a copper bell wound with cooling pipes."""
    _engine_base(b, 1)
    for x, m in ((-.2, 'metal'), (.2, 'lab_copper')):
        _along(b, x, .27, .46, .1, [(0, .05), (.2, .15), (.5, .18), (.8, .15), (1, .05)], m, cap0=m, cap1=m)
        b.lathe((x * .8, .18, .4), (x * .15, -.02, .42), [(0, .032), (1, .032)], 4, 'metal_light')
    _along(b, 0, AX, .08, -.14, [(0, .11), (1, .11)], 'metal_mid', cap0='metal_dark')
    b.prism(hexagon(.075, 0, -.02), AX + .09, AX + .16, 'metal_light', top='engine_glow', inset=.012)
    for x in (-.27, .27): b.box(x, -.12, Z, .04, .4, .2, 'mod_engine', top='mod_engine')
    _along(b, 0, AX, -.14, -.26, [(0, .1), (1, .09)], 'lab_copper')
    _along(b, 0, AX, -.26, -.72, [(0, .095), (.45, .17), (1, .27)], 'lab_copper')
    for t, r in ((-.34, .13), (-.45, .175), (-.56, .215), (-.67, .26)):
        _along(b, 0, AX, t, t - .03, [(0, r), (1, r + .012)], 'metal_mid')
    _along(b, 0, AX, -.72, WALL, [(0, .29), (1, .29)], 'metal_dark', cap0='metal_dark')

def _turbine(b, x, r):
    """One jet engine along the axis: intake dome, three compressor rings, the hot combustion band with a sight glass, the pipe to the wall."""
    nose, L = .47, .61   # dome, black collar and body are one solid from the intake to the combustion band
    t = lambda y: (nose - y) / L
    _along(b, x, AX, nose, -.14, [(0, r * .45), (t(.38), r * .95), (t(.375), r * 1.08), (t(.3), r * 1.08), (t(.295), r * .82), (1, r * .82)],
           ['metal_light', 'metal_black', 'metal_black', 'metal_black', 'metal_mid'], cap0='metal_light', cap1='metal_mid')
    for y in (.24, .11, -.02): _along(b, x, AX, y, y - .07, [(0, r), (1, r)], 'mod_engine')
    _along(b, x, AX, -.14, -.3, [(0, r * 1.04), (1, r * .98)], 'lab_copper')
    b.box(x, -.22, AX + r * .9, r * .5, .12, .035, 'metal_dark', top='engine_glow')
    _along(b, x, AX, -.3, -.55, [(0, r * .9), (1, r * .66)], 'metal')
    _along(b, x, AX, -.55, -.72, [(0, r * .66), (1, r * .66)], 'metal_dark')
    for y in (.16, -.42): b.box(x, y, Z, r * 1.5, .07, AX - Z - r * .6, 'metal_mid', top='metal_dark')

def _engine_2(b):
    """M2: one turbine, wide."""
    _engine_base(b, 2)
    _turbine(b, 0, .23)
    b.box(0, -.02, AX + .2, .09, .5, .06, 'mod_power', top='mod_power')
    b.box(0, -.73, Z, .54, .13, AX + .09 - Z, 'metal_mid', top='metal_light', inset=.012)

def _engine_3(b):
    """M3: two turbines side by side with a yellow spine between, blowing into one flat duct."""
    _engine_base(b, 3, .84)
    for x in (-.2, .2): _turbine(b, x, .17)
    b.box(0, .04, AX + .06, .07, .62, .14, 'mod_power', top='mod_power')
    b.box(0, -.35, AX + .06, .06, .16, .12, 'lab_copper', top='lab_copper')
    b.box(0, -.73, Z, .72, .13, AX + .07 - Z, 'metal_mid', top='metal_light', inset=.012)
    for x in (-.24, 0, .24): b.box(x, -.6, AX + .11, .06, .2, .03, 'metal_light')

def _engine_4(b):
    """M4, the ring drive: a lying ring of eight copper coils round a glowing core, its duct to the wall."""
    _engine_base(b, 4, .84)
    cy = .06
    b.ring(hexagon(.36, 0, cy), hexagon(.23, 0, cy), Z, .2, 'metal_dark', top='metal_mid')
    for i in range(8):
        a = i * math.pi / 4 + math.pi / 8
        with b.at((.33 * math.cos(a), cy + .33 * math.sin(a), 0), rz=a):
            b.box(0, 0, .14, .13, .15, .16, 'lab_copper', top='lab_copper', inset=.015)
    b.ring(hexagon(.19, 0, cy), hexagon(.13, 0, cy), Z, .24, 'metal_dark', top='engine_glow')
    b.prism(hexagon(.085, 0, cy), Z, .34, 'metal_mid', top='metal_light', inset=.045)
    b.prism(hexagon(.04, 0, cy), .34, .39, 'engine_glow', inset=.01)
    b.box(0, -.55, Z, .2, .42, .16, 'metal_mid', top='mod_engine')
    for x in (-.14, .14): _along(b, x, .12, -.3, WALL, [(0, .045), (1, .045)], 'metal_light', 6)
    for x in (-.29, .29): b.box(x, -.62, Z, .15, .16, .13, 'mod_power', top='mod_power', inset=.015)

for kind in MODULES:
    grows = next(m for m in gdd('modules') if m['id'] == kind).get('grows')
    for w, d in (dict.fromkeys(tuple(m['size']) for m in gdd('marks')) if grows else MODULES[kind]):
        draw('module_%s_%dx%d' % (kind, w, d), 'module', module(kind, w, d))
    if grows: draw('module_%s_2x2_m4' % kind, 'module', module(kind, 2, 2, True))     # the top mark has its own machine
draw('gun_laser', 'gun', lambda b: b.place(part_def('gun', _gun)))
draw('gun_heavy', 'gun', lambda b: b.place(part_def('gun_heavy', _heavy)))
draw('gun_shard', 'gun', lambda b: b.place(part_def('gun_shard', _shard)))
draw('robot_miner', 'miner', _crab)
for k, fn in enumerate((_engine_1, _engine_2, _engine_3, _engine_4)):
    draw('thruster' if not k else 'thruster_m%d' % (k + 1), 'thruster', fn)

def _nozzles(b):
    """Every mark's nozzle once, so parts.glb holds them all (the game mounts them on the ships' engine_ anchors)."""
    for k, (name, fn) in enumerate(NOZZLES): b.place(part_def(name, fn), ((k - 1.5) * .9, 0, .4))
draw('nozzles', 'nozzle', _nozzles)
