# Check pictures of one ship built by the recipe (docs/design/06-art-style.md -> Check it). Then compose them with sheet.py.
# blender -b --factory-startup -P check.py -- <ship> <out dir> [outside|inside|all] [view,view...]
# outside: game camera with and without the detail layer, 3/4 in two paints, the stern without thrusters.
# inside: every deck from above and close up, with people, lit as the game lights it (kit.studio: the key light and the sky, no lamps).
import sys, os, math, json
import bpy
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view as w2c
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit, fleet, shipkit

args = sys.argv[sys.argv.index('--') + 1:]
sid, OUT = args[0], args[1]
what = args[2] if len(args) > 2 else 'all'
only = args[3].split(',') if len(args) > 3 else None
os.makedirs(OUT, exist_ok=True)
sc = kit.scene()
S = shipkit.Ship(sid)

def paint(look):
    """A look from gdd-data.js: colour -> channel 1, accent -> channel 2; the base stays dark (a look is the game's tint, not a model colour)."""
    for n, c in (('paint_1', look['color']), ('paint_2', look['accent'])):
        kit.mat(n, c); kit.mat(n + '_dark', kit.darken(c))
LOOKS = {l['id']: l for l in shipkit.gdd('paints')}
kit.studio((720, 540))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
meta = {}

def tree(o): return [o] + [c for c in o.children_recursive]
def shot(name, show, d, zoom, look=None, fit=False):          # fit: ignore zoom, back the camera off until the whole shown bounding box is in the frame
    if only and name not in only: return
    vis = {x for o in show for x in tree(o)}
    for o in sc.objects:
        if o.type in ('MESH', 'EMPTY'): o.hide_render = o not in vis
    pts = [o.matrix_world @ Vector(c) for o in show for c in o.bound_box]
    lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
    ctr = (lo + hi) / 2 if look is None else Vector(look); rad = (hi - lo).length / 2
    d = Vector(d).normalized(); cam.data.lens = 50
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    cam.location = ctr + d * (rad * 3.1 * zoom if zoom > 0 else -zoom)       # zoom < 0: a distance in cells
    if fit:
        corners = [o.matrix_world @ Vector(c) for o in show for c in o.bound_box]
        dist = rad
        while dist < rad * 12:
            cam.location = ctr + d * dist; bpy.context.view_layer.update()
            uv = [w2c(sc, cam, p) for p in corners]
            if all(.05 < v.x < .95 and .05 < v.y < .95 for v in uv): break
            dist *= 1.03
    kit.render(os.path.join(OUT, name + '.png'))
    if name == 'top':                      # where 100 m lies on the picture, for the scale bar
        pw = 2 * max(x for q in S.p['parts'] if 'pts' in q for x, _ in q['pts']) * S.m
        bar = 100 if pw >= 60 else 25                       # metres: a bar as wide as the ship, not wider than the picture
        half = bar / 2 / S.m; y = S.end - .4; meta['bar_m'] = bar
        a, b = w2c(sc, cam, Vector((-half, y, 0))), w2c(sc, cam, Vector((half, y, 0)))
        meta['bar'] = [a.x * 720, (1 - a.y) * 540, b.x * 720, (1 - b.y) * 540]

if what in ('outside', 'all'):
    ship, det, guns, thr = fleet.build(sid)
    A, Q, R = (0, -.42, .91), (-.62, .55, .55), (.55, -.75, .42)
    paint(LOOKS['steel'])
    shot('top', [ship, det, guns, thr], A, 1.19)
    shot('top_plain', [ship, guns, thr], A, 1.19)
    shot('q_steel', [ship, det, guns, thr], Q, 1.0)
    shot('rear_empty', [ship, det], R, .8)
    paint(LOOKS['blue']); shot('q_ocean', [ship, det, guns, thr], Q, 1.0); paint(LOOKS['steel'])
    for o in [ship, det, guns, thr]:
        for x in tree(o): x.hide_render = True
        o.location.z -= 200

if what in ('inside', 'all'):
    floors = [fleet.build('%s_floor_%d' % (sid, f), people=True) for f in range(S.floors)]
    for f, objs in enumerate(floors):
        for o in objs: o.location.x += 30 + f * 20
    bpy.context.view_layer.update()
    pod = S.pods[0]
    pc = Vector((sum(x for x, _ in pod) / len(pod), sum(y for _, y in pod) / len(pod), 0))
    front = Vector((0, max(y for q in S.body for _, y in q) - 2.0, 0))
    edge = Vector((-(S.gw / 2 + .4), -1.0, 0))
    for f, objs in enumerate(floors):
        o = objs[0].location + Vector((0, 0, f * S.F))
        shot('deck%d' % (f + 1), objs, (0, -.42, .91), 0, fit=True)
        shot('deck%d_front' % (f + 1), objs, (.25, -.7, .75), .26, o + front)
        pw, pl = max(x for x, _ in pod) - min(x for x, _ in pod), max(y for _, y in pod) - min(y for _, y in pod)
        shot('deck%d_pod' % (f + 1), objs, (-.35, -.65, .75), .24 if pw > 1.5 else -1.6 * pl, o + pc)       # a narrow pod: stand back by its length
        shot('deck%d_side' % (f + 1), objs, (.4, -.6, .75), .24, o + edge)
        lab = next((x for r in objs for x in tree(r) if x.type == 'EMPTY' and x.name.split('_')[0] == 'lab'), None)
        if lab:                                                              # the lab with a person of true size in its aisle: its furniture is scaled down on small ships
            at = lab.matrix_world.translation; k = lab.matrix_world.to_scale().x
            b = kit.B(); shipkit.person(b, S, 0, 0, 0)
            who = bpy.data.objects.new('lab_person', b.mesh('lab_person')); sc.collection.objects.link(who)
            who.location = at + Vector((S.u(3.5) * k, S.u(-.6) * k, 0))
            bpy.context.view_layer.update()
            shot('lab', objs + [who], (.15, -.75, .75), -2.1 * S.lab[0] * k, at)

json.dump(meta, open(os.path.join(OUT, 'meta.json'), 'w'))
print('CHECK_DONE', OUT)
