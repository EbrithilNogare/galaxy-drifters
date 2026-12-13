# The lab as its own model (docs/design/10-lab.md, 06-art-style.md rule 11, spec art/specs/lab.md).
# The machines are the ones of the ships' `lab` part (shipkit.lab_machine: one source), but here every machine is its own named object
# so the game's Lab screen can draw it and put a live plate over it:
#   lab_floor, lab_shell (three low rim walls: far, left, right; only in this model, never in the ship), lab_collector_<gas> x4,
#   lab_collector_<gas>_strip x4 (the tanks' level strips, origin at the foot), lab_crafter, lab_desk, lab_store, lab_rack, lab_specimen; anchors plate_<name> at the top centre of each machine, light_lab.
# 1 unit = 1 grid cell like every model: the room is 16 x 9 m = 2.2 x 1.24 cells, the same size as the `lab` part at scale 1.
import os, sys
import bpy
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, shipkit
from shipkit import decal_rect
from catalog import register

RIM = 1.1      # height of the rim walls, metres
T = .4         # their thickness (the ship's wall)

def _empty(name, parent, loc):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = .05
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent
    e.location = loc
    return e

def _shell(b, S):
    W, D = S.lab; u = S.u; t, h = u(T), u(RIM)
    b.box(0, D / 2 + t / 2, 0, W + 2 * t, t, h, 'furn_dark', top='furn_mid')
    for e in (-1, 1): b.box(e * (W / 2 + t / 2), 0, 0, t, D, h, 'furn_dark', top='furn_mid')
    decal_rect(b, (0, D / 2, h * .62), (W * .9, u(.12)), (0, -1, 0), 'trim_glow')           # a light strip along the far wall
    for x in (-W * .46, -W * .16, W * .16, W * .46): b.box(x, D / 2 - u(.1), 0, u(.5), u(.2), h, 'furn_mid')    # pilasters
    for x in (-W * .3, W * .3): decal_rect(b, (x, D / 2, h * .25), (u(1.6), u(.18)), (0, -1, 0), 'furn_yellow')

def build(name='lab'):
    shipkit.lab_materials()
    S = shipkit.lab_ctx(); u = S.u
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    def mesh(oname, fn, loc=(0, 0, 0)):
        b = kit.B(); fn(b)
        ob = bpy.data.objects.new(oname, shipkit.strip_undersides(b.mesh(oname)))
        bpy.context.scene.collection.objects.link(ob)
        ob.parent = root; ob.location = loc
        return ob
    mesh('lab_floor', lambda b: shipkit.lab_floor(b, S))
    mesh('lab_shell', lambda b: _shell(b, S))
    for n in shipkit.LAB_NAMES:
        x, y = shipkit.LAB_AT[n]
        ob = mesh('lab_' + n, lambda b, n=n: shipkit.lab_machine(n, b, S), (u(x), u(y), 0))
        top = max(v.co.z for v in ob.data.vertices)
        _empty('plate_' + n, root, (u(x), u(y), top))
        if n.startswith('collector_'): mesh('lab_%s_strip' % n, lambda b: shipkit.lab_strip(b, S), shipkit.lab_strip_at(n, S))   # its level strip, own object
    _empty('light_lab', root, (0, 0, u(3.5)))
    return root

register('lab', 'lab', build)

def main():
    """blender -b --factory-startup -P art/lab.py -- <out dir>     the two check pictures: lab_top.png (straight down) and lab_oblique.png
    (35 degrees from straight down, from the front, like the Lab screen), with the triangle count."""
    import os, sys, math
    out = sys.argv[sys.argv.index('--') + 1]
    os.makedirs(out, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    import catalog
    catalog.materials()
    root = build()
    bpy.context.view_layer.update()
    print('LAB TRIS', catalog.tris(root), 'of', catalog.spec('lab')[1]['lab'])
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = 48; sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 3; sc.cycles.diffuse_bounces = 2
    sc.render.resolution_x, sc.render.resolution_y = 1280, 800
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (*kit.lin('#07080b'), 1)
    def sun(name, energy, rot, color):
        l = bpy.data.objects.new(name, bpy.data.lights.new(name, 'SUN')); sc.collection.objects.link(l)
        l.data.energy = energy; l.data.color = color; l.rotation_euler = [math.radians(a) for a in rot]
    sun('key', 3.2, (35, -25, 35), (1, .96, .9)); sun('fill', .9, (70, 30, 200), (.7, .8, 1)); sun('amb', .5, (0, 0, 0), (1, 1, 1))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 50; cam.data.clip_end = 100
    for key, tilt, dist in (('lab_top', 0.0, 3.7), ('lab_oblique', 35.0, 4.0)):
        t = math.radians(tilt)
        ctr = Vector((0, 0, .5))
        d = Vector((0, -math.sin(t), math.cos(t)))
        cam.location = ctr + d * dist
        cam.rotation_euler = (t, 0, 0)
        sc.render.filepath = os.path.join(out, key + '.png')
        bpy.ops.render.render(write_still=True)
    print('LAB_VIEWS', out)

if __name__ == '__main__':
    main()
