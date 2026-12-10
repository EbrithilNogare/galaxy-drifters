# Gear: modules, guns, the thruster, bolts (docs/design/11-models.md -> Gear). 1 unit = 1 grid cell.
# A module is machine units (library parts, one per kind) on a base plate of its cells; a bigger mark has more units.
# Level lamps use the materials level_1..level_4: the game lights the first <level> of them.
import math
from kit import part_def
from shipkit import hexagon, _gun, _thruster, gdd
from catalog import draw

H = .65   # the tallest a module may be: the 5 m floor height, less a gap

def _shield(b):
    b.prism(hexagon(.4, phase=math.pi / 6), 0, .12, 'metal_dark', top='mod_defense', inset=.03)
    b.prism(hexagon(.3, phase=math.pi / 6), .12, .2, 'mod_defense', top='metal_mid', inset=.04)
    b.lathe((0, 0, .2), (0, 0, .42), [(0, .1), (1, .3)], 6, 'metal_light', cap1='metal_dark', phase=math.pi / 6)
    b.prism(hexagon(.09), .2, .5, 'shield_glow')
    for k in range(3):
        a = k * 2 * math.pi / 3 + math.pi / 2
        b.cyl((.34 * math.cos(a), .34 * math.sin(a), .12), (.14 * math.cos(a), .14 * math.sin(a), .58), .03, .02, 4, 'metal')

def _generator(b):
    b.box(0, 0, 0, .8, .8, .08, 'metal_dark', chamfer=.08)
    b.prism(hexagon(.28), .08, .58, 'mod_power', top='metal_mid', bevel=.04)
    for z in (.2, .44): b.prism(hexagon(.3), z, z + .05, 'metal_dark')
    b.prism(hexagon(.12), .58, .62, 'mod_power_glow')
    for sx in (-1, 1):
        for k in range(2): b.box(sx * .36, -.12 + .24 * k, .08, .08, .12, .4, 'metal_light' if k else 'metal_mid')

def _cargo(b):
    for x in (-.38, .38):
        for y in (-.38, .38): b.box(x, y, 0, .05, .05, .62, 'metal')
    b.box(0, -.38, .58, .8, .05, .05, 'metal'); b.box(0, .38, .58, .8, .05, .05, 'metal')
    for x, y, z, c in ((-.17, -.17, 0, 'mod_cargo'), (.17, -.17, 0, 'metal_mid'), (-.17, .17, 0, 'metal_mid'), (.17, .17, 0, 'mod_cargo'), (-.17, 0, .27, 'mod_cargo')):
        b.box(x, y, z + .02, .32, .3 if z == 0 else .62, .25, c, top='metal_light' if c == 'metal_mid' else None)
    b.box(-.17, 0, .41, .33, .64, .03, 'metal_dark')

def _repair(b):
    b.box(0, 0, 0, .78, .78, .14, 'metal_dark', top='mod_boost', chamfer=.1)
    b.box(-.2, -.15, .14, .16, .16, .12, 'metal_mid')
    b.cyl((-.2, -.15, .26), (.05, .15, .5), .05, .04, 4, 'mod_boost')
    b.cyl((.05, .15, .5), (.25, -.05, .38), .04, .03, 4, 'metal_light')
    b.prism(hexagon(.14, .18, .18), .14, .22, 'metal_mid', top='metal_light')
    b.prism(hexagon(.05, .18, .18), .22, .25, 'mod_boost_glow')
    b.box(.28, -.3, .14, .12, .06, .03, 'mod_boost_glow')

def _pickup(b):
    b.prism(hexagon(.4, phase=math.pi / 6), 0, .1, 'metal_dark', top='metal_mid')
    b.lathe((0, 0, .1), (0, 0, .5), [(0, .1), (.6, .2), (1, .32)], 6, 'metal_mid', cap1='metal_black', phase=math.pi / 6)
    for k in range(6):
        a = k * math.pi / 3
        b.box(.32 * math.cos(a), .32 * math.sin(a), .1, .1, .1, .42, 'mod_boost', top='metal_light')
    b.prism(hexagon(.1), .1, .54, 'mod_boost_glow')

UNITS = {'shield': _shield, 'generator': _generator, 'cargo': _cargo, 'repair': _repair, 'pickup': _pickup}

def module(kind, w, d):
    def f(b):
        b.box(0, 0, 0, w - .06, d - .06, .05, 'metal_dark', top='deck_plate', chamfer=.04)
        unit = part_def('mod_' + kind, UNITS[kind])
        for i in range(w):
            for j in range(d):
                b.place(unit, (i - (w - 1) / 2, j - (d - 1) / 2, .05), 0, (.92, .92, 1))
        if w * d > 1:     # the units share a power bus
            b.box(0, 0, .05, max(w - 1, .1) + .1, max(d - 1, .1) + .1, .04, 'metal_mid')
        for k in range(4):
            b.box(-w / 2 + .1 + k * .08, -d / 2 + .05, .05, .05, .03, .03, 'level_%d' % (k + 1))
    return f

def _heavy(g):
    """Heavy laser: the pulse gun's mount, a taller housing, one thick barrel with cooling rings, a radiator at the back."""
    g.prism(hexagon(.3), 0, .3, 'metal_dark', top='metal_mid', inset=.06)
    g.box(0, -.22, .08, .3, .16, .16, 'metal_mid', top='metal_light')
    for k in range(4): g.box(-.12 + .08 * k, -.22, .24, .03, .16, .03, 'metal_light')
    g.lathe((0, .2, .18), (0, 1.18, .18), [(0, .1), (.15, .09), (1, .065)], 6, 'metal_mid', cap1='laser_glow')
    for t in (.4, .62, .84):
        g.lathe((0, t, .18), (0, t + .06, .18), [(0, .12), (1, .12)], 6, 'metal_dark')

def _bolt(r, L):
    def f(b):
        b.lathe((0, -L / 2, 0), (0, L / 2, 0), [(0, 0), (.15, r), (.8, r), (1, 0)], 6, 'laser_glow')
    return f

for kind in UNITS:
    grows = next(m for m in gdd('modules') if m['id'] == kind).get('grows')
    for w, d in (dict.fromkeys(tuple(m['size']) for m in gdd('marks')) if grows else [(1, 1)]):
        draw('module_%s_%dx%d' % (kind, w, d), 'module', module(kind, w, d))
draw('gun_laser', 'gun', lambda b: b.place(part_def('gun', _gun)))
draw('gun_heavy', 'gun', lambda b: b.place(part_def('gun_heavy', _heavy)))
draw('thruster', 'thruster', lambda b: b.place(part_def('thruster', _thruster)))
draw('bolt_laser', 'bolt', _bolt(.05, 1.0))
draw('bolt_heavy', 'bolt', _bolt(.09, 1.6))
