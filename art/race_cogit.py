# Cogit: machine minds that outlived their makers, so every ship is meshed gears (docs/design/13-races.md). 1 unit = 1 grid cell.
# Materials cogit_1.._3 and cogit_glow (the only light) come from races[]. Anchors: laser_, engine_.
import math
from catalog import draw

def gear(b, cx, cy, R, teeth, z=0.0, th=.25, spokes=4, phase=0.0, hub=.3):
    """A toothed wheel: a rim ring with teeth (outer radius R+tooth), spokes, a hub with a glowing disc. R = the pitch radius."""
    tooth = R * .1
    pts = []
    for k in range(teeth):
        a = phase + k * 2 * math.pi / teeth
        w = math.pi / teeth
        for da, rr in ((-.45 * w, R), (-.3 * w, R + tooth), (.3 * w, R + tooth), (.45 * w, R)):
            pts.append((cx + rr * math.cos(a + da), cy + rr * math.sin(a + da)))
    inner = [(cx + (R * .82) * math.cos(phase + i * 2 * math.pi / len(pts)), cy + (R * .82) * math.sin(phase + i * 2 * math.pi / len(pts))) for i in range(len(pts))]
    b.ring(pts, inner, z, z + th, 'cogit_2', top='cogit_3')
    for k in range(spokes):
        a = phase + k * 2 * math.pi / spokes
        c, s = math.cos(a), math.sin(a)
        w = .09 * R
        b.prism([(cx + c * hub - s * w, cy + s * hub + c * w), (cx + c * R * .84 - s * w, cy + s * R * .84 + c * w), (cx + c * R * .84 + s * w, cy + s * R * .84 - c * w), (cx + c * hub + s * w, cy + s * hub - c * w)], z + th * .15, z + th * .85, 'cogit_1', top='cogit_2')
    b.lathe((cx, cy, z), (cx, cy, z + th * 1.3), [(0, hub), (1, hub)], 8, 'cogit_1', cap1='cogit_2')
    b.lathe((cx, cy, z + th * 1.3), (cx, cy, z + th * 1.4), [(0, hub * .6), (1, hub * .6)], 8, 'cogit_glow')

def scout(b):
    gear(b, 0, -.2, 1.3, 12, spokes=4)
    gear(b, 1.95 * math.cos(math.radians(45)) * 0.97, -.2 + 1.95 * math.sin(math.radians(45)) * .97, .7, 7, spokes=2, phase=math.pi / 7, hub=.2)
    b.anchor('laser', (1.4, 1.2, .3)); b.anchor('engine', (0, -1.5, .2))

def worker(b):
    gear(b, 0, -1.6, 2.2, 15, spokes=4, hub=.5)
    b.lathe((0, -1.6, .3), (0, -1.6, 1.2), [(0, 1.1), (1, 1.1)], 10, 'cogit_1', cap1='cogit_2')
    for z in (.5, .95): b.lathe((0, -1.6, z), (0, -1.6, z + .12), [(0, 1.14), (1, 1.14)], 10, 'cogit_3')
    gear(b, 0, 1.55, 1.5, 12, spokes=4, phase=math.pi / 12)
    gear(b, 1.55 + .9, 1.55, .9, 7, spokes=3, phase=0, hub=.22)
    b.anchor('laser', (2.4, 1.55, .3)); b.anchor('engine', (0, -3.9, .2))

def warship(b):
    gear(b, 0, 4.2, 2.2, 16, spokes=5, hub=.5)
    gear(b, 0, 4.2 - 2.2 - 2.6 - .1, 2.6, 19, spokes=5, phase=math.pi / 19, hub=.5)
    gear(b, 0, 4.2 - 2.2 - 2.6 * 2 - 2.0 - .2, 3.0, 22, spokes=6, hub=.6)
    ring = lambda R: [(R * math.cos(k * math.pi / 8), 4.2 + R * math.sin(k * math.pi / 8)) for k in range(16)]
    b.ring(ring(1.5), ring(1.2), .45, .75, 'cogit_1', top='cogit_3')
    for i, a in enumerate((-60, -30, 0, 30, 60)):
        t = math.radians(a)
        p0 = (1.3 * math.sin(t), 4.2 + 1.3 * math.cos(t), .6); p1 = (2.9 * math.sin(t), 4.2 + 2.9 * math.cos(t), .6)
        b.cyl(p0, p1, .2, .2, 6, 'cogit_2', cap1='cogit_glow')
        if abs(a) <= 30: b.anchor('laser', p1)
    b.anchor('engine', (0, -5.4, .2))

for role, f in (('scout', scout), ('worker', worker), ('warship', warship)):
    draw('cogit_' + role, 'alien', f, role)
