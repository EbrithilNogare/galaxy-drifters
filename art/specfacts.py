# Writes art/specs/<id>.md for every model (docs/design/06-art-style.md -> Model spec).
# blender -b --factory-startup -P art/specfacts.py -- [id ...]      (nothing = every catalog model and every human ship)
# A spec that does not exist yet is written: front matter, the prose seeded from docs/design/11-models.md, and the Measured block.
# A spec that exists keeps its words; only its Measured block (between the two markers) is rewritten from the built model.
import sys, os, re, collections
import bpy
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kit, catalog, fleet, ships, shipkit

SPECS = os.path.join(HERE, 'specs')
A, Z = '<!-- measured:start (made by art/specfacts.py, do not edit) -->', '<!-- measured:end -->'

# ---------------------------------------------------------------- prose, seeded once from docs/design/11-models.md
MOD = {
    'shield': 'a hexagonal emitter dish facing up in a gunmetal frame, a blue core (`shield_glow`)',
    'generator': 'an upright hexagonal reactor drum with radiator fins, an amber core (`mod_power_glow`)',
    'cargo': 'a stack of containers held by a gantry, no glow',
    'repair': 'a docking cradle with a folded robot arm and a small drone on top, one violet lamp',
    'pickup': 'a ring of tractor coils round an upward funnel, a violet core',
}
ROCK = {
    'round': 'a roundish faceted stone', 'long': 'a long faceted stone', 'split': 'a stone split in two halves',
    'cluster': 'a cluster of small stones', 'cubic': 'intergrown blocks, every third one ore (the chosen "Cubic" look)'}
SPECIES = {
    'krett': 'triangles and blades of pale crystal: a dark core hull in arrowhead shapes wrapped by pale crystal blades swept backward; the accent glows only in the thin seams between blades',
    'wenna': 'threads and webs spun between rocks: small rocks bound by thin threads, flat web membranes between them, glowing knots where threads meet',
    'oolm': 'soft jellies that pulse and split: faceted hexagonal bells with a skirt and trailing strips, a dim accent core inside',
    'tesk': 'squares inside squares turned on a corner: diamonds stepped up like a pyramid, perfectly symmetric, a grid of small square accent windows'}
ROLE = {
    'scout': ('4 cells long', {'krett': 'one arrowhead and two blades', 'wenna': 'one rock under a kite of web', 'oolm': 'one small bell', 'tesk': 'one diamond, two steps'}),
    'worker': ('7 cells long', {'krett': 'a broad wedge with crystal mandibles for ore', 'wenna': 'two rocks with a net hanging between them', 'oolm': 'a bell with a long net of strips', 'tesk': 'a diamond with cargo cubes at its corners'}),
    'warship': ('12 cells long', {'krett': 'stacked chevrons, a forest of blades', 'wenna': 'three rocks and web sails', 'oolm': 'three bells fused', 'tesk': 'a diamond with a gun diamond at each corner'}),
    'carrier': ('16 cells long', {'krett': 'a long keel with racks of little arrowheads', 'wenna': 'a web wheel between five rocks with egg sacs (its scouts)', 'oolm': 'a big bell with buds on its skirt', 'tesk': 'a 3 x 3 lattice of diamonds'}),
    'boss': ('22 cells long', {'krett': 'a crown of huge blades round a glowing seam', 'wenna': 'a web cathedral round a big rock', 'oolm': 'a colony of many bells', 'tesk': 'a five-step diamond inside a ring of diamonds'})}
ASTATION = {'krett': 'a spire field', 'wenna': 'a web between asteroids', 'oolm': 'a bell colony', 'tesk': 'a stepped market'}
HUSH = {'scout': 'the Drone: one chunk, growth and three claws', 'worker': 'two chunks round a growth sac', 'warship': 'four chunks, claws to the front',
        'carrier': 'a growth shell with drones stuck on it', 'boss': 'the Hive: a ball of a dozen chunks round a growth core with a glowing mouth'}
STATION = {
    'wheel': 'a ring of hab blocks on four truss spokes round a hub; the dock is the hub',
    'disc': 'a flat stepped platform like an oil rig deck; the dock is its roof (Earth Station)',
    'rings': 'two rings side by side, joined by a long dock in the middle (Twin Ring)',
    'piers': 'a long spine with piers to both sides, berths between them, cranes over the berths; the dock is the spine middle (Open Docks)'}
PLANET = {
    'rocky': 'a faceted ball, grey or red-brown, a few crater dents', 'terran': 'ocean with land patches, ice caps and a cloud band',
    'gas': 'bands round a faceted ball', 'moon': 'small and grey', 'ringed': 'a gas giant with a ring of flat plates'}

def seed(mid, group, fam):
    """(job, look, never) for a model: one honest sentence each, from the model sheet."""
    k = mid.split('_')
    if group == 'lab': return ('The lab room seen on its own on the Lab screen.', 'See the spec file: the same machines as on every ship, with a low rim wall on three sides.', 'Walls on the front side, textures.')
    if group == 'module':
        return ('Seen only on the fit screen, inside the ship.', 'A %s on a square base plate of its cells; the machine wears its category colour (`mod_<category>`), the frame is gunmetal; 4 small lamps at the front edge show the level (`level_1`..`level_4`). Machine: %s. A bigger mark is the same machine with more of it, not scaled up.' % (k[1], MOD[k[1]]), 'More than 0.69 cell tall (it must fit under the deck above).')
    if group == 'gun':
        return ('A gun on a ship slot, seen all the time.', {'laser': 'The twin cannon of the ship recipe on a hexagonal mount that turns 360 degrees.', 'heavy': 'The same housing, taller, one thick barrel with cooling rings, a radiator box at the back.'}[k[1]], 'Reaching further than 1.2 cells from its origin (the ship swing check).')
    if group == 'thruster': return ('The engine nozzle on a ship slot.', "The recipe's hexagonal nozzle; the game draws the fire.", 'Its own flame (the game draws it).')
    if group == 'bolt': return ('A shot in flight.', 'A long thin hexagonal prism of pure glow (`laser_glow`, the game sets the side colour); %s.' % ('1 cell long' if k[1] == 'laser' else '1.6 cells long and thicker'), 'Any other colour than `laser_glow`.')
    if group == 'rock':
        kind = k[1] if k[0] == 'rock' else 'cubic'
        return ('The thing you hunt for most of the year: it must say "pick me" from far away; the ore reads by colour.', 'A faceted stone body with its ore built in, glowing (`vein`, `vein_hot`, `vein_dark`: the game sets the mineral colour): %s. Size %s of 3 (2 / 3 / 4 cells for richness x1 / x1.5 / x2).' % (ROCK[kind], k[-1]), 'Straight edges everywhere, symmetry, textures.')
    if group == 'stone': return ('The field round the ore rocks and the Belt.', 'A plain rock without ore, 1 to 6 cells, very few triangles (variant %s).' % k[1], 'Glow, symmetry.')
    if group == 'piece': return ('What flies to the ship when a rock breaks.', 'A single crystal shard, 0.3 cell, in the `vein` colour.', 'Anything bigger than 0.4 cell.')
    if group == 'wreck': return ('What a destroyed ship leaves.', 'Made by code from the ship it was: the hull cut by planes into 3 to 5 chunks drifting a little apart; paint turned to burnt `wreck`; the cut faces glow `wreck_burn` (fresh) or are dark (old).' if k[1] == 'fresh' else 'The same wreck, old: the cut faces are dark, no glow.', 'Any chunk that is not from a real ship model.')
    if group == 'salvage': return ('Salvage you pick up.', 'A sealed hexagonal canister, 0.4 cell, a band in the tier colour (`vein`) and a gold ring (`salvage_glow`).', 'Human lights other than the gold ring.')
    if group == 'drop': return ('What an alien leaves behind.', {'teeth': 'A curved crystal fang', 'silk': 'A wound cocoon', 'gel': 'A blob in a membrane', 'glyphs': 'A tablet of nested squares'}[k[1]] + ', 0.4 cell, in the species accent glow.', 'Human parts.')
    if group == 'station': return ('The harbour: safety, trade, repair, respawn. From above it reads as "land here" first.', '150 cells across, under the play plane (top at z = -1.5): %s. Concrete grey (`station_*`), rust trim, dark runways; towers, hab blocks, cranes, tanks, radiators, solar wings made from one set of station parts.' % STATION[k[1]], 'A glowing hull, anything above the keels of ships flying over it (more than about 0.5 cell).')
    if group == 'base': return ('The Sunlighter base: a system too perfect to be natural.', 'The only perfect geometry: nested hexagonal rings and long flat monolith slabs, aligned, floating apart with exact gaps, a dark well in a dais in the middle. Pale weathered stone (`sl_stone*`), one cold white line of light (`sl_glow`) through it. 200 cells.', 'Windows, doors, anything at human size, any imperfection.')
    if group in ('sun',): return ('Background: where you are. Dull and simple, so ships and rocks stand out.', 'A faceted ball with patches of three shades (`sun`, `sun_hot`, `sun_dark`, tinted by the star colour); the glow round it is the game.', 'Detail that competes with ships.')
    if group in ('planet', 'ringed'): return ('Background: where you are. Dull and simple, so ships and rocks stand out.', 'A faceted ball with flat colour patches, no textures: %s.' % PLANET[k[1]], 'Detail that competes with ships, glow.')
    if group == 'hole': return ('The black hole in the play plane, 30 cells across.', 'A black faceted ball with a flat disc of three glowing rings round it (hot white inside to dull orange outside), tilted a little toward the camera, and one thin bright ring tight round the ball.', 'Anything bright outside the disc.')
    if group == 'astation': return ('The station of one species: sell, buy, save, respawn.', "The species' shape rule at station size (150 cells) with a dock in the middle: %s, %s." % (ASTATION[k[1]], SPECIES[k[1]]), 'Human parts: no windows, no hazard stripes, no hexagon sockets.')
    if group == 'alien':
        if k[0] == 'hush': return ('The Hush: other ships stuck together.', 'Chunks of human and alien hulls fused by dark violet growth (`hush_body`), thin pink glow (`hush_glow`) where the pieces join. %s. No engines, no windows of its own.' % HUSH[k[1]], 'Straight lines of its own, lit windows.')
        size, how = ROLE[k[1]]
        return ('A %s %s, hostile.' % (k[0].capitalize(), k[1]), '%s %s, %s: %s. Guns are part of the hull; `laser_` anchors are where bolts leave, `engine_` anchors where the accent fire is. Shape rule of the species: %s.' % (k[0].capitalize(), k[1], size, how[k[0]], SPECIES[k[0]]), 'Human parts: no windows, no hazard stripes, no hexagon sockets. Light other than the species accent.')
    raise KeyError(mid)

def ship_story(sid):
    """What the code's own comments say about this ship: the header line of ships.py, or the comment block under it in fleet.py."""
    S = next(s for s in shipkit.gdd('ships') if s['id'] == sid)
    if sid in fleet.DESIGNS:
        t = open(os.path.join(HERE, 'fleet.py')).read()
        m = re.search(r'# =+ ' + re.escape(S['name'].upper()) + r'\n((?:#.*\n)+)', t)
        return ' '.join(l.lstrip('# ').strip() for l in m.group(1).splitlines()) if m else ''
    t = open(os.path.join(HERE, 'ships.py')).read()
    m = re.search(r'# -+ ' + re.escape(S['size'] + ' ' + S['role']) + r': ([^\n]*)', t)
    return m.group(1).capitalize() + '.' if m else ''

def ship_seed(sid):
    S = next(s for s in shipkit.gdd('ships') if s['id'] == sid)
    return ('The %s %s you fly: %s class.' % (S['size'], S['role'], S['name']),
            ship_story(sid) + ' Human ship, dark paint and gunmetal, plates on frames, hexagon sockets, a few warm window dashes, cyan engines. Inner grid %d x %d for modules, %d floor(s), %d engine slot(s) below it, %d laser slot(s) outside. Built by the ship recipe (`06-art-style.md`).' % (S['w'], S['h'], S['floors'], S['engines'], S['outer']),
            'Textures, round caps, smooth shading, a glowing hull.')

# ---------------------------------------------------------------- facts from the built model
def tree(o): return [o] + list(o.children_recursive)

def facts(objs, mid=''):
    bpy.context.view_layer.update()
    allo = [x for o in objs for x in tree(o)]
    pts = [x.matrix_world @ Vector(c) for x in allo if x.type == 'MESH' for c in x.bound_box]
    lo = [min(p[i] for p in pts) for i in range(3)]; hi = [max(p[i] for p in pts) for i in range(3)]
    area, n = collections.Counter(), 0
    for x in allo:
        if x.type != 'MESH': continue
        me = x.data; M = x.matrix_world.to_3x3()
        sc = abs(M.determinant()) ** (1 / 3)
        for p in me.polygons:
            n += len(p.vertices) - 2
            name = me.materials[p.material_index].name if p.material_index < len(me.materials) and me.materials[p.material_index] else '?'
            area[name] += p.area * sc * sc
    tot = sum(area.values()) or 1
    anchors = collections.Counter(re.sub(r'_\d+$', '', re.sub(r'_?' + re.escape(mid) + r'$', '', x.name.split('.')[0])) for x in allo if x.type == 'EMPTY' and not x.name.startswith('part:'))
    parts = collections.Counter(x.name.split('.')[0] for x in allo if x.type == 'MESH' and x.data and x.parent is not None and x.name.startswith('part'))
    lay = layout(allo, lo, hi, mid)
    return dict(layout=lay, size=[round(hi[i] - lo[i], 2) for i in range(3)], low=round(lo[2], 2), high=round(hi[2], 2), tris=n,
                mats=[(m, round(100 * a / tot)) for m, a in area.most_common(8) if a / tot >= .005], anchors=dict(anchors), parts=parts)


def emissive(m):
    try:
        b = m.node_tree.nodes.get('Principled BSDF')
        return b is not None and b.inputs['Emission Strength'].default_value > 0
    except Exception: return False

LETTERS = 'abcdefghijklmnopqrstuvwxyz'

def layout(allo, lo, hi, mid):
    """The model as text: a height map and a paint map seen from above (front = top row), lights, anchors and parts with places."""
    sx, sy = hi[0] - lo[0], hi[1] - lo[1]
    cell = max(max(sx, sy) / 12, .05)
    nx, ny = max(1, round(sx / cell)), max(1, round(sy / cell))
    cx, cy = sx / nx, sy / ny
    H = [[None] * nx for _ in range(ny)]; Mt = [[collections.Counter() for _ in range(nx)] for _ in range(ny)]
    lights = collections.defaultdict(list); order = collections.Counter()
    def at(p): return min(nx - 1, int((p[0] - lo[0]) / cx)), min(ny - 1, int((p[1] - lo[1]) / cy))
    for x in allo:
        if x.type != 'MESH': continue
        me, W = x.data, x.matrix_world
        vs = [W @ v.co for v in me.vertices]
        for v in vs:
            i, j = at(v)
            if H[j][i] is None or v.z > H[j][i]: H[j][i] = v.z
        Rn = W.to_3x3()
        for p in me.polygons:
            m = me.materials[p.material_index] if p.material_index < len(me.materials) else None
            name = m.name if m else '?'
            c = W @ p.center
            if emissive(m): lights[name].append(c)
            if (Rn @ p.normal).z > .5:
                i, j = at(c); a = p.area * abs(Rn.determinant()) ** (2 / 3); Mt[j][i][name] += a; order[name] += a
    names = [n for n, _ in order.most_common(len(LETTERS))]; key = {n: LETTERS[k] for k, n in enumerate(names)}
    zlo, zhi = lo[2], hi[2]; step = max((zhi - zlo) / 9, 1e-6)
    hm, mm = [], []
    for j in range(ny - 1, -1, -1):
        hm.append(''.join('.' if H[j][i] is None else str(min(9, int((H[j][i] - zlo) / step))) for i in range(nx)))
        mm.append(''.join(key[Mt[j][i].most_common(1)[0][0]] if Mt[j][i] else '.' for i in range(nx)))
    anchors = sorted((x.name.split('.')[0], x.matrix_world.translation) for x in allo if x.type == 'EMPTY' and not x.name.startswith('part:'))
    parts = collections.defaultdict(list)
    for x in allo:
        if x.type == 'MESH' and x.parent is not None and x.name.startswith('part'): parts[x.name.split('.')[0]].append(x.matrix_world.translation)
    return dict(cell=(round(cx, 2), round(cy, 2)), hm=hm, mm=mm, key=key, zlo=zlo, step=step, anchors=anchors, parts=dict(parts),
                lights={k: v for k, v in lights.items()}, origin=(lo[0], hi[1]))

def pts(vs, k=10):
    vs = sorted(vs, key=lambda v: (-round(v.y, 1), v.x))[:k]
    return ' '.join('(%.1f,%.1f)' % (v.x, v.y) for v in vs) + (' ...' if len(vs) == k else '')

def layout_text(l, mid):
    L = ['', '### Top view (front = top row, one character = %g x %g cells, left = -x)' % l['cell'],
         'Height map: `.` empty, `0`..`9` = highest point from z %.2f up in steps of %.2f.' % (l['zlo'], l['step']), '```'] + l['hm'] + ['```',
         'Paint map of what is seen from above:', '```'] + l['mm'] + ['```',
         'Key: ' + ', '.join('`%s` = `%s`' % (v, k) for k, v in l['key'].items() if any(v in r for r in l['mm'])) + '.']
    if l['anchors']:
        L += ['', '### Anchors (x, y, z in cells)'] + ['- `%s` at (%.2f, %.2f, %.2f)' % (re.sub(r'_?' + re.escape(mid) + r'$', '', n), p.x, p.y, p.z) for n, p in l['anchors'][:40]]
        if len(l['anchors']) > 40: L.append('- ... and %d more' % (len(l['anchors']) - 40))
    if l['lights']:
        L += ['', '### Lit faces (the only glow)'] + ['- `%s`: %d faces, e.g. %s' % (k, len(v), pts(v)) for k, v in sorted(l['lights'].items(), key=lambda kv: -len(kv[1]))]
    if l['parts']:
        L += ['', '### Library parts placed (x, y)'] + ['- `%s` x%d: %s' % (k.replace('part:', ''), len(v), pts(v)) for k, v in sorted(l['parts'].items(), key=lambda kv: -len(kv[1]))[:14]]
    return '\n'.join(L)

def block(f, budget=None, mid=''):
    L = [A, '## Measured', '', '- Size: %g x %g x %g cells (across x along x height); lowest z %g, highest z %g.' % (*f['size'], f['low'], f['high']),
         '- Triangles: %d%s.' % (f['tris'], ' of %d allowed' % budget if budget else '')]
    L.append('- Materials by surface area: ' + ', '.join('`%s` %d%%' % m for m in f['mats']) + '.')
    L.append('- Anchors: ' + (', '.join('%s x%d' % kv for kv in sorted(f['anchors'].items())) if f['anchors'] else 'none') + '.')
    if f['parts']: L.append('- Library parts placed: ' + ', '.join('%s x%d' % kv for kv in f['parts'].most_common(8)) + '.')
    return '\n'.join(L) + layout_text(f['layout'], mid) + '\n' + Z

def write(mid, name, fam, code, source, seedv, f, budget=None):
    path = os.path.join(SPECS, mid + '.md')
    m = block(f, budget, mid)
    if os.path.exists(path):
        t = open(path).read()
        t = (re.sub(re.escape(A) + r'[\s\S]*?' + re.escape(Z), lambda _: m, t) if A in t else t.rstrip() + '\n\n' + m + '\n')
    else:
        job, look, never = seedv
        t = '---\nid: %s\nname: %s\nfamily: %s\ncode: %s\n%s---\n## Job\n%s\n\n## Look\n%s\n\n## Never\n%s\n\n%s\n' % (mid, name, fam, code, ('source: %s\n' % source) if source else '', job, look, never, m)
    open(path, 'w').write(t)

def human(mid):
    if mid.startswith('astation_'): return mid.split('_')[1].title() + ' Station'
    return mid.replace('_', ' ').title()

def main():
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    os.makedirs(SPECS, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    catalog.materials()
    ids = args or catalog.ids('all') + [s['id'] for s in shipkit.gdd('ships')]
    shipids = {s['id'] for s in shipkit.gdd('ships')}
    for mid in ids:
        if mid in shipids:
            obs = fleet.build(mid) if mid in fleet.DESIGNS else [ships.build('ship_' + mid)]
            S = next(s for s in shipkit.gdd('ships') if s['id'] == mid)
            f = facts(obs[:1] + obs[2:] if len(obs) > 2 else obs, mid)
            write(mid, S['name'], 'ships', 'art/fleet.py' if mid in fleet.DESIGNS else 'art/ships.py', 'design/ship-sprites.js', ship_seed(mid), f)
        else:
            ob = catalog.build(mid)
            group, fam, _, _ = catalog.MODELS[mid]
            f = facts([ob], mid)
            write(mid, human(mid), fam, 'art/%s.py' % fam, 'design/station-sprites.js' if group in ('station',) else '', seed(mid, group, fam) if not os.path.exists(os.path.join(SPECS, mid + '.md')) else None, f)
        for o in list(bpy.data.objects):
            bpy.data.objects.remove(o, do_unlink=True)
        print('SPEC', mid)

main()
