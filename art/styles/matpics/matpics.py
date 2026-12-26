# Shared material pictures (docs/design/06-art-style.md -> Planned: Material pictures): five tileable greyscale pictures painted by code, and
# sheets that show real game models without and with each one. A proposal: nothing here goes into the game.
# blender -b --factory-startup -P art/styles/matpics/matpics.py -- paint            -> <family>.png here (tone .5 = leaves the colour as it is)
# blender -b --factory-startup -P art/styles/matpics/matpics.py -- show <family>    -> sheets/<family>.webp (left without, right with)
# The preview changes GD_Model at run time only (hook): the picture takes the place of the brush's strokes, one sample, laid on by position.
import sys, os, math, inspect
import bpy
import numpy as np
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.normpath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, ART)
SHEETS, TMP = os.path.join(HERE, 'sheets'), os.path.join(ART, '..', 'out', 'matpics')
SIZE, WORK = 512, 1024          # pixels of a picture, and of the canvas it is painted on

# family: units (cells) one tile covers, how strongly it changes the colour and the shine, the materials that would carry it
FAMILIES = dict(
    paint=dict(tile=4.8, gain=1.3, shine=1.5, mats=['paint_*', 'crew_*', 'station_white', 'station_grey', 'station_hull']),
    metal=dict(tile=2.8, gain=1.2, shine=3.0, mats=['metal', 'metal_*']),
    rock=dict(tile=3.6, gain=1.45, shine=0.0, mats=['rock', 'rock_*']),
    deck=dict(tile=6.0, gain=1.4, shine=1.5, mats=['runway', 'station_dark', 'deck', 'deck_plate', 'tile']),
    solar=dict(tile=6.0, gain=1.8, shine=2.0, mats=['solar', 'solar_dark']),
)

# ---------------------------------------------------------------- the painter: everything wraps round the canvas, so a picture has no seam
class Canvas:
    def __init__(s, seed, tone=.5):
        s.r = np.random.default_rng(seed); s.a = np.full((WORK, WORK), tone, np.float32)
        y, x = np.mgrid[0:WORK, 0:WORK]; s.x, s.y = (x + .5) / WORK, (y + .5) / WORK          # 0..1, y up

    def dab(s, cx, cy, length, width, angle, tone, alpha=.85, ragged=.25, dry=.35):
        """One brush stroke: angle 0 runs up the picture; its ends are ragged and the paint runs dry toward the far end."""
        r = s.r; rad = int(math.hypot(length, width) * .62 * WORK) + 3
        ix, iy = int(cx * WORK), int(cy * WORK); at = np.arange(-rad, rad + 1)
        X, Y = np.meshgrid(at, at); c, n = math.cos(angle), math.sin(angle)
        u, v = (X * c + Y * n) / WORK / width, (-X * n + Y * c) / WORK / length               # across, along: -.5 .. .5
        hairs = max(4, int(width * WORK / 5)); h = r.random((3, hairs + 2)); f = np.clip((u + .5) * hairs, 0, hairs); i = f.astype(int); f = f - i
        hair = lambda k: h[k][i] * (1 - f) + h[k][i + 1] * f
        px = 1.5 / WORK
        side = np.clip((.5 - np.abs(u) - .06 * hair(0)) * width / px, 0, 1)
        start = np.clip((v + .5 - ragged * .4 * hair(1)) * length / px, 0, 1); end = np.clip((.5 - ragged * hair(2) - v) * length / (px * 2), 0, 1)
        m = side * start * end * alpha * (1 - dry * np.clip(v + .5, 0, 1) * hair(0))
        yy, xx = np.ix_((iy + at) % WORK, (ix + at) % WORK)
        s.a[yy, xx] += (tone - s.a[yy, xx]) * m

    def over(s, guide, n, length, width, angle, jitter, spread=.02, **kw):
        """Paint a guide picture with n dabs, each in the guide's tone under its middle. angle: a number or a picture of angles."""
        for _ in range(n):
            x, y = s.r.random(2); j, i = int(y * WORK), int(x * WORK); a = angle[j, i] if hasattr(angle, 'shape') else angle
            s.dab(x, y, length * s.r.uniform(.6, 1.3), width * s.r.uniform(.6, 1.3), a + s.r.normal(0, jitter), guide[j, i] + s.r.normal(0, spread), **kw)

    def line(s, pts, width, tone, alpha=1.0, taper=True):
        """A thin drawn line through points (0..1, they may leave the picture)."""
        for (x0, y0), (x1, y1), k in zip(pts, pts[1:], range(len(pts))):
            n = max(2, int(math.hypot(x1 - x0, y1 - y0) * WORK / 2))
            for t in np.linspace(0, 1, n, endpoint=False):
                p = (k + t) / (len(pts) - 1); w = width * (math.sin(math.pi * min(1, max(.02, p))) if taper else 1)
                s.dot(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, w / 2, tone, alpha)

    def dot(s, x, y, rad, tone, alpha=1.0, soft=1.2):
        R = int(rad * WORK + soft) + 2; ix, iy = int(math.floor(x * WORK)), int(math.floor(y * WORK)); at = np.arange(-R, R + 1); X, Y = np.meshgrid(at + ix + .5 - x * WORK, at + iy + .5 - y * WORK)
        m = np.clip((rad * WORK - np.hypot(X, Y)) / soft + .5, 0, 1) * alpha; yy, xx = np.ix_((iy + at) % WORK, (ix + at) % WORK)
        s.a[yy, xx] += (tone - s.a[yy, xx]) * m

    def cloud(s, n, seed):
        """Soft tiling noise, n lumps across, 0..1."""
        g = np.random.default_rng(seed).random((n, n)); x, y = s.x * n, s.y * n; i, j = x.astype(int), y.astype(int); f, h = x - i, y - j
        f, h = f * f * (3 - 2 * f), h * h * (3 - 2 * h); p = lambda a, b: g[(j + b) % n, (i + a) % n]
        return (p(0, 0) * (1 - f) + p(1, 0) * f) * (1 - h) + (p(0, 1) * (1 - f) + p(1, 1) * f) * h

    def out(s, contrast):
        """Half size, the middle tone exactly .5 and the spread as asked: the picture never makes a model lighter or darker as a whole."""
        a = s.a.reshape(SIZE, WORK // SIZE, SIZE, WORK // SIZE).mean((1, 3)); a = (a - a.mean()) / a.std() * contrast
        a = np.tanh(a / .34) * .34                                                             # no white or black specks
        return np.clip(a - a.mean() + .5, 0, 1)

def paint_paint():
    """Hull paint: broad overlapping coats laid along the hull, rubbed thin in a few places, a few drips of dirt and small dark chips."""
    c = Canvas(11); guide = .5 + (c.cloud(3, 1) - .5) * .10 + (c.cloud(6, 2) - .5) * .10
    for x, y, w, h, t in ((.12, .20, .26, .17, .07), (.58, .62, .20, .28, -.05), (.70, .10, .16, .12, .05)): guide[((c.x - x) % 1 < w) & ((c.y - y) % 1 < h)] += t      # plates painted again in a coat of their own
    c.over(guide, 420, .28, .11, 0, .06, .024); c.over(guide, 90, .16, .06, math.pi / 2, .08, .02, alpha=.5); c.over(guide, 420, .12, .045, 0, .10, .02, alpha=.75)
    for _ in range(7): c.dab(*c.r.random(2), c.r.uniform(.12, .26), c.r.uniform(.03, .06), c.r.normal(0, .08), .66, alpha=.55, ragged=.6, dry=.9)       # rubbed thin
    for _ in range(7): c.dab(*c.r.random(2), c.r.uniform(.12, .30), c.r.uniform(.006, .014), c.r.normal(0, .03), .34, alpha=.5, ragged=.6, dry=.7)      # dirt drawn out by the wind
    for _ in range(5):
        x, y = c.r.random(2)
        for _ in range(c.r.integers(2, 5)): c.dab(x + c.r.normal(0, .02), y + c.r.normal(0, .025), c.r.uniform(.010, .026), c.r.uniform(.006, .012), c.r.uniform(-.6, .6), .36, alpha=.8, ragged=.5, dry=.1)
    return c.out(.085)

def paint_metal():
    """Bare metal: long rolled streaks along the part, wide bands where it was hot, a few stains and scratches."""
    c = Canvas(23); guide = .5 + (c.cloud(4, 3) - .5) * .25
    c.over(guide, 420, .5, .07, 0, .02, .022, ragged=.4); c.over(np.maximum(guide, .5), 70, .4, .014, 0, .015, .05, alpha=.5, ragged=.6)
    for y, w, t in ((.24, .09, .43), (.66, .07, .57)):                       # heat bands across
        for _ in range(26): c.dab(c.r.random(), y + c.r.normal(0, w * .2), .16, w, math.pi / 2 + c.r.normal(0, .04), t, alpha=.35, ragged=.6)
    for _ in range(10): c.dab(*c.r.random(2), c.r.uniform(.05, .11), c.r.uniform(.03, .06), c.r.uniform(0, 3), .38, alpha=.35, ragged=.6)
    for _ in range(7):
        x, y = c.r.random(2); a = c.r.normal(0, .5); l = c.r.uniform(.06, .16); c.line([(x, y), (x + math.sin(a) * l, y + math.cos(a) * l)], .004, .74, .7)
    return c.out(.08)

def cells(c, n, seed):
    """Tiling Voronoi cells: which cell, the way from its middle (x, y), and the distance to its border."""
    r = np.random.default_rng(seed); k = int(math.sqrt(n)); P = np.array([((i + r.uniform(.1, .9)) / k, (j + r.uniform(.1, .9)) / k) for j in range(k) for i in range(k)])
    d1 = np.full((WORK, WORK), 9.0); d2 = d1.copy(); who = np.zeros((WORK, WORK), int); dx, dy = d1 * 0, d1 * 0
    for i, (px, py) in enumerate(P):
        X = (c.x - px + .5) % 1 - .5; Y = (c.y - py + .5) % 1 - .5; d = np.hypot(X, Y); near = d < d1
        d2 = np.where(near, d1, np.minimum(d2, d)); who[near] = i; dx[near], dy[near] = X[near], Y[near]; d1 = np.where(near, d, d1)
    return len(P), who, dx, dy, (d2 - d1) / 2, P

def paint_rock():
    """Rock: chiselled planes, each one tone that runs lighter to one side, laid down with a wide flat brush; a few cracks."""
    c = Canvas(37); r = np.random.default_rng(5)
    n, who, dx, dy, edge, P = cells(c, 16, 12); tone, way = np.clip(r.normal(0, .07, n), -.10, .10), r.uniform(0, math.tau, n)
    guide = .5 + tone[who] + (dx * np.cos(way[who]) + dy * np.sin(way[who])) * .8
    m, w2, _, _, _, _ = cells(c, 64, 9); guide = guide + r.normal(0, .035, m)[w2]
    c.over(guide, 700, .13, .06, way[who], .25, .015, ragged=.15, dry=.15); c.over(guide, 900, .07, .03, way[who], .3, .02, ragged=.2, dry=.2)
    lip = np.clip(1 - edge / .008, 0, 1); side = np.sign(dx + dy); keep = np.clip((c.cloud(6, 4) - .45) * 6, 0, 1)      # broken lit edges between planes
    c.a += (lip * keep * np.where(side < 0, .14, -.12)).astype(np.float32)
    for _ in range(4):
        x, y = r.random(2); a = r.uniform(0, math.tau); pts = [(x, y)]
        for _ in range(6): a += r.normal(0, .35); l = r.uniform(.03, .07); x += math.cos(a) * l; y += math.sin(a) * l; pts.append((x, y))
        c.line([(x + .004, y - .004) for x, y in pts], .007, .66, .6); c.line(pts, .008, .22, .85)
    return c.out(.105)

def paint_deck():
    """Deck: big plates with thin joints, each plate its own tone, two with a tread, soft tracks where carts roll."""
    c = Canvas(41); r = np.random.default_rng(6); guide = np.full((WORK, WORK), .5); rows = [0, .25, .5, .75, 1.0]; plates = []
    for k in range(4):
        cuts = sorted(r.choice([.0, .125, .25, .375], 1)) ; x0 = cuts[0]; parts = [(.5, .5), (.375, .625), (.625, .375), (.5, .5)][k]
        for w in parts: plates.append((x0, rows[k], w, .25)); x0 += w
    inside = []
    for x, y, w, h in plates:
        X, Y = (c.x - x) % 1, (c.y - y) % 1; m = (X < w) & (Y < h); inside.append(m); guide[m] = .5 + np.clip(r.normal(0, .05), -.06, .06)
    guide += (c.cloud(4, 6) - .5) * .12
    c.over(guide, 900, .13, .05, math.pi / 2, .08, .02, ragged=.2); c.over(guide, 500, .09, .03, 0, .1, .02, alpha=.5)
    for y, t in ((.36, .60), (.44, .60), (.86, .42)):
        for _ in range(22): c.dab(c.r.random(), y + c.r.normal(0, .004), .18, .022, math.pi / 2 + c.r.normal(0, .02), t, alpha=.4, ragged=.6)
    for i in (2, 5):                                                                          # a tread: short slanted bars
        x, y, w, h = plates[i]; nx, ny = int(w / .042), int(h / .042)
        for a in range(nx):
            for b in range(ny):
                px, py = x + (a + .5) * w / nx, y + (b + .5) * h / ny; s = .011 if (a + b) % 2 else -.011
                c.line([(px - .011, py - s), (px + .011, py + s)], .006, .62, .8, taper=False)
    for x, y, w, h in plates:                                                                 # joints: dark, with a lit lip toward the light
        for (a, b), (d, e) in (((x, y), (x + w, y)), ((x, y), (x, y + h))):
            c.line([(a + .004, b + .004), (d + .004, e + .004)], .005, .66, .7, taper=False); c.line([(a, b), (d, e)], .008, .20, .95, taper=False)
        for px in (x + .022, x + w - .022):
            for py in (y + .022, y + h - .022): c.dot(px, py, .006, .28); c.dot(px - .001, py + .001, .0035, .62)
    return c.out(.105)

def paint_solar():
    """Solar: a field of 6 x 6 cells with cut corners between fine pale lines, each cell its own tone, a soft slant of sky over all."""
    c = Canvas(53); r = np.random.default_rng(7); N = 6; X, Y = c.x * N, c.y * N; i, j = X.astype(int), Y.astype(int); fx, fy = X - i - .5, Y - j - .5
    guide = .47 + r.normal(0, .028, (N, N))[j, i] + (fy - fx) * .08 + (np.sin((c.x + c.y) * math.tau * 2) * .05)
    c.over(guide, 2600, .05, .025, -math.pi / 4, .08, .008, ragged=.15, dry=.15)
    grid = np.maximum(np.abs(fx), np.abs(fy)); cut = np.abs(fx) + np.abs(fy)
    m = np.clip((np.maximum(grid - .472, (cut - .87) * .7)) * WORK / N / 1.5, 0, 1); c.a += ((.78 - c.a) * m * .95).astype(np.float32)
    bus = np.clip((.010 - np.abs(np.abs(fx) - .17)) * WORK / N / 1.5 + .5, 0, 1); c.a += ((.68 - c.a) * bus * .55).astype(np.float32)
    return c.out(.10)

def save(a, path, quality=None):
    h, w = a.shape[:2]; px = np.ones((h, w, 4), np.float32); px[..., :3] = a[..., None] if a.ndim == 2 else a[..., :3]
    im = bpy.data.images.new('out', w, h, alpha=False); im.pixels.foreach_set(px.ravel()); im.filepath_raw = path; im.file_format = 'WEBP' if quality else 'PNG'
    if quality: im.save(filepath=path, quality=quality)
    else: im.save()
    bpy.data.images.remove(im)

def load(path):
    im = bpy.data.images.load(path, check_existing=False); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    return a.reshape(h, w, 4)[..., :3]

def paint_all(names):
    for n in names:
        a = globals()['paint_' + n](); save(a, os.path.join(HERE, n + '.png'))
        steps = [np.abs(a - np.roll(a, -1, axis=k)).mean(axis=1 - k) for k in (0, 1)]; seam = max(v[-1] / v[:-1].max() for v in steps)       # rows, columns; the last one goes over the edge
        print('PICTURE %-6s mean %.3f spread %.3f range %.2f-%.2f  step over the edge / steepest step inside %.2f %s' % (n, a.mean(), a.std(), a.min(), a.max(), seam, 'SEAMLESS' if seam <= 1 else 'SEAM'))

# ---------------------------------------------------------------- the preview: GD_Model with one more picture, only in this run
def hook(kit):
    """GD_Model built from kit's own code with two lines changed: the picture (Pic) takes the place of the brush's strokes by PicOn, and moves the shine."""
    src = inspect.getsource(kit._model_group)
    def swap(a, b):
        nonlocal src
        if src.count(a) != 1: raise SystemExit('matpics: kit._model_group changed, cannot hook: ' + a)
        src = src.replace(a, b)
    swap("'Calm', 'Chips', 'Alpha')]", "'Calm', 'Chips', 'Alpha', 'Pic', 'PicOn', 'PicGain', 'PicShine')]")
    swap("N.m('MULTIPLY', N.m('SUBTRACT', stroke, .5), P['brush']))\n", "N.lerp(N.m('MULTIPLY', N.m('SUBTRACT', stroke, .5), P['brush']), N.m('MULTIPLY', N.m('SUBTRACT', I['Pic'], .5), I['PicGain']), I['PicOn']))\n")
    swap("N.v('MULTIPLY', L['shine'], I['Shine'])", "N.v('SCALE', N.v('MULTIPLY', L['shine'], I['Shine']), scale=N.m('MAXIMUM', 0.0, N.m('MULTIPLY_ADD', N.m('MULTIPLY', N.m('SUBTRACT', I['Pic'], .5), I['PicShine']), I['PicOn'], 1.0)))")
    exec(compile(src, 'matpics-hook', 'exec'), kit.__dict__)

def picture_group(kit, name):
    """The picture laid on by position, box projection like the brush's (GDBrushAt): the plane the face looks at, in the model's own frame and size."""
    f = FAMILIES[name]; g, _, O, N = kit._group('GD_Pic_' + name, [], [('Pic', 'NodeSocketFloat')]); new = g.nodes.new
    tc = new('ShaderNodeTexCoord'); grow = new('ShaderNodeVectorTransform'); grow.vector_type = 'VECTOR'; grow.convert_from = 'OBJECT'; grow.convert_to = 'WORLD'; grow.inputs[0].default_value = (1, 0, 0)
    def split(v): n = new('ShaderNodeSeparateXYZ'); g.links.new(v, n.inputs[0]); return n.outputs
    x, y, z = split(N.v('SCALE', N.v('SCALE', tc.outputs['Object'], scale=N.v('LENGTH', grow.outputs[0])), scale=1 / f['tile'])); ax, ay, az = split(N.v('ABSOLUTE', tc.outputs['Normal']))
    top, side = N.m('GREATER_THAN', az, .5), N.m('GREATER_THAN', ax, ay)
    uv = new('ShaderNodeCombineXYZ'); g.links.new(N.lerp(N.lerp(x, z, side), x, top), uv.inputs[0]); g.links.new(N.lerp(N.lerp(z, y, side), y, top), uv.inputs[1])
    tex = new('ShaderNodeTexImage'); tex.extension = 'REPEAT'; tex.image = bpy.data.images.load(os.path.join(HERE, name + '.png')); tex.image.colorspace_settings.name = 'Non-Color'
    g.links.new(uv.outputs[0], tex.inputs[0]); g.links.new(split(tex.outputs['Color'])[0], O['Pic'])
    return g

def carry(kit, name):
    """Give the family's materials its picture; returns a switch (0 without, 1 with)."""
    f = FAMILIES[name]; grp = picture_group(kit, name); nodes = []
    for m in bpy.data.materials:
        if m.node_tree is None or not any(m.name == p or p.endswith('*') and m.name.startswith(p[:-1]) for p in f['mats']): continue
        gd = m.node_tree.nodes.get('GD')
        if gd is None: continue
        pic = m.node_tree.nodes.new('ShaderNodeGroup'); pic.node_tree = grp; m.node_tree.links.new(pic.outputs[0], gd.inputs['Pic'])
        gd.inputs['PicGain'].default_value = f['gain']; gd.inputs['PicShine'].default_value = f['shine']; nodes.append(gd)
    def switch(on):
        for gd in nodes: gd.inputs['PicOn'].default_value = float(on)
    return switch

W, CLOSE, FLIGHT, GAP = 800, 520, 300, 4
# family: what stands in the sheet: (model, where it stands in flight); the close view: (model, point, cells across, way to the camera)
Q = (-.55, -.75, .8)
SHOW = dict(
    paint=dict(close=('micro', (0, .3, .6), 5.6, (-.25, -.6, .9)), flight=[('micro', -13, 0), ('mili', 0, 0), ('mids', 13, 0)], what='Hull paint on the Micro'),
    metal=dict(close=('maxf', (0, -4.4, 1.6), 7.5, (-.35, -.65, .8)), flight=[('mili', -11, 0), ('maxf', 7, 0)], what='Bare metal on the Max Fighter (engines, struts, vents, guns)'),
    rock=dict(close=('ore_nodes_4', (0, 0, .3), 5.6, Q), flight=[('ore_nodes_4', -12, 1), ('ore_nodes_3', -5, -2), ('ore_nodes_2', 0, 3), ('stone_a', 5, -1), ('ore_cubic_4', 12, 1)], what='Rock with ore'),
    deck=dict(close=('station_mast', (0, 0, -1.5), 26, (-.2, -.45, .9)), flight=[('station_mast', 0, 0)], what="Riddle Station's landing deck"),
    solar=dict(close=('station_mast', (16, 50, -2.4), 30, (-.2, -.45, .9)), flight=[('station_mast', 0, -45)], also=('On a round station it lies askew: Rime Station', [('station_sunflower', 22, 22)]), what="Riddle Station's solar wings"),
)

def show(name):
    import kit, catalog, fleet
    kit.AO_MODE = 'final'; sc = kit.scene(); kit.light('ao')['samples'] = 64; hook(kit)          # the AO the game has, with fewer rays: a preview
    kit.studio((W, CLOSE)); res = {r['id']: r['color'] for r in kit.gdd('resources')}; kit.vein(res['cobalt']); switch = carry(kit, name); os.makedirs(TMP, exist_ok=True)
    s = SHOW[name]; built = {}
    def tree(mid):
        if mid not in built:
            roots = fleet.build(mid) if mid in fleet.DESIGNS else [catalog.build(mid, picture=True)]; built[mid] = roots
        return built[mid]
    def only(places):
        for o in sc.objects:
            if o.type in ('MESH', 'EMPTY'): o.hide_render = True
        for mid, x, y in places:
            for r in tree(mid):
                r.hide_render = False
                for o in r.children_recursive: o.hide_render = False
                if 'home' not in r: r['home'] = tuple(r.location)
                r.location = Vector(r['home']) + Vector((x, y, 0))
        bpy.context.view_layer.update()
    for mid in {s['close'][0], *(p[0] for p in s['flight'])}: tree(mid)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.sensor_fit = 'VERTICAL'
    def look(at, way, dist, fov):
        d = Vector(way).normalized(); cam.location = Vector(at) + d * dist; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
        cam.data.angle_y = fov; cam.data.clip_start = dist * .02; cam.data.clip_end = dist * 10
    c = kit.gdd('art.camera'); tan = math.tan(math.radians(c['fov']) / 2); far = math.hypot(c['height'], c['back'])
    def shots():
        mid, at, across, way = s['close']; sc.render.resolution_y = CLOSE; only([(mid, 0, 0)]); f = math.radians(30)
        look(at, way, across * CLOSE / W / 2 / math.tan(f / 2), f); yield 'close', CLOSE
        sc.render.resolution_y = FLIGHT; only(s['flight']); at = s.get('flight_at', (0, 0, 0))
        look(at, (0, -c['back'], c['height']), far, 2 * math.atan(tan * FLIGHT / 1080)); yield 'flight', FLIGHT     # a cut of the Full HD screen, pixel for pixel
        if 'also' in s: only(s['also'][1]); yield 'also', FLIGHT
    parts = {}
    for key, tall in shots():
        for on in (0, 1):
            switch(on); path = os.path.join(TMP, '%s_%s_%d.png' % (name, key, on)); kit.render(path); parts[key, on] = load(path)
    rows = [('tile', 256, 'The picture itself, repeated: one tile covers %g cells' % FAMILIES[name]['tile'], '')]                  # from the bottom up
    if 'also' in s: rows.append(('also', FLIGHT, s['also'][0], ''))
    rows += [('flight', FLIGHT, 'In flight, real size on a Full HD screen', ''), ('close', CLOSE, 'WITHOUT: ' + s['what'], 'WITH the picture')]
    sheet = np.full((sum(r[1] for r in rows) + GAP * (len(rows) - 1), W * 2 + GAP, 3), .25, np.float32); y = 0
    for key, tall, left, right in rows:
        if key == 'tile': sheet[:tall] = np.tile(load(os.path.join(HERE, name + '.png'))[::2, ::2], (1, 7, 1))[:, :W * 2 + GAP]
        else:
            for on in (0, 1): sheet[y:y + tall, on * (W + GAP):on * (W + GAP) + W] = parts[key, on]
        for text, x in ((left, 14), (right, W + GAP + 14)):
            if text: write(sheet, text, x, y + tall - 34)
        y += tall + GAP
    out = os.path.join(SHEETS, name + '.webp')
    for q in (88, 82, 76, 70, 62, 54):
        save(sheet, out, q)
        if os.path.getsize(out) <= 150000: break
    print('SHEET', out, os.path.getsize(out), 'bytes, quality', q)

def write(sheet, text, x, y, size=22):
    """A caption on a dark strip, drawn by Blender's own font."""
    import blf, imbuf
    im = imbuf.new((900, 32)); blf.size(0, size); w = int(blf.dimensions(0, text)[0]) + 16
    with blf.bind_imbuf(0, im): blf.position(0, 8, 9, 0); blf.color(0, 1, 1, 1, 1); blf.draw_buffer(0, text)
    p = os.path.join(TMP, 'text.png'); imbuf.write(im, filepath=p); a = load(p)[:, :w, 0:1]
    sheet[y - 4:y + 28, x - 8:x - 8 + w] = sheet[y - 4:y + 28, x - 8:x - 8 + w] * .25 * (1 - a) + a * .92

if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]
    if args[0] == 'paint': paint_all(args[1:] or list(FAMILIES))
    else:
        for n in args[1:] or list(FAMILIES): show(n)
