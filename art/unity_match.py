# The Blender side of the look check (docs/design/06-art-style.md -> Check a model): the models of the Unity editor's pictures
# (game/Assets/_Game/Editor/BlenderMatchShot.cs -> out/unity/match-<name>.png and match.json) drawn by kit's Unity look from the same cameras,
# with the final AO the game has, then one sheet: Unity left, Blender right, a row per model.
# blender -b --factory-startup -P art/unity_match.py -- <out.webp>
import sys, os, json, math
import bpy
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kit, fleet, catalog

out = sys.argv[sys.argv.index('--') + 1]
UNITY = os.path.join(HERE, '..', 'out', 'unity')
shots = json.load(open(os.path.join(UNITY, 'match.json')))
kit.AO_MODE = 'final'                            # the game's AO, not the dev loop's
sc = kit.scene()
kit.studio((shots[0]['size'][0], shots[0]['size'][1]))
res = {r['id']: r['color'] for r in kit.gdd('resources')}
kit.vein(res['cobalt'])                       # ore_nodule is Cobalt's rock
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
B = lambda v: Vector((v[0], v[2], v[1]))         # Unity (model turned to face north) -> Blender
made = []
for s in shots:
    for o in made: o.hide_render = True
    obs = fleet.build(s['id'])[:2] if s['id'] in fleet.DESIGNS else [catalog.build(s['id'])]   # a ship: hull and detail (no guns: the game mounts them)
    tree = [x for o in obs for x in [o] + list(o.children_recursive)]
    for o in bpy.data.objects:                   # what the build made besides (a ship's guns and thrusters) stays out
        if o.type in ('MESH', 'EMPTY') and o not in tree and o not in made: o.hide_render = True
    made += tree
    cam.data.sensor_fit = 'VERTICAL'; cam.data.angle_y = math.radians(s['fov']); cam.data.clip_start = .05; cam.data.clip_end = 5000
    cam.location = B(s['camera'])
    cam.data.clip_start = max(.05, (B(s['target']) - cam.location).length * .01)     # EEVEE's depth is coarser than Unity's: a near plane this close makes flat decals flicker
    cam.rotation_euler = (B(s['target']) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    kit.render(os.path.join(UNITY, 'blender-%s.png' % s['name']))
    for o in tree: o.hide_render = True
    made = [o for o in made if o not in tree] + tree

import numpy as np
W, H = shots[0]['size']
sheet = np.zeros((H * len(shots), W * 2, 4), np.float32)
for r, s in enumerate(shots):
    for c, name in enumerate(('match-%s.png', 'blender-%s.png')):
        im = bpy.data.images.load(os.path.join(UNITY, name % s['name']))
        px = np.array(im.pixels[:], np.float32).reshape(H, W, 4)
        row = len(shots) - 1 - r
        sheet[row * H:(row + 1) * H, c * W:(c + 1) * W] = px
        bpy.data.images.remove(im)
sheet[:, W - 1:W + 1, :3] = .3
pic = bpy.data.images.new('sheet', W * 2, H * len(shots), alpha=False)
pic.pixels = sheet.ravel()
pic.filepath_raw = os.path.abspath(out); pic.file_format = 'WEBP' if out.endswith('.webp') else 'PNG'
if out.endswith('.webp'): bpy.context.scene.render.image_settings.quality = 90
pic.save()
print('MATCH', out)
