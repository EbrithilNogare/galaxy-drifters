/* Check topic: game data (data/ via design/data.gen.js, design/gdd-data.js, story-data.js): the copy for the pages is fresh, no double ids, no links to things that do not exist. */
const fs = require('node:fs'), path = require('node:path');
const { root, bad } = require('./ctx');

module.exports = () => {
  if (!require('../data').fresh()) bad.push('design/data.gen.js is out of date with data/: run node tools/data.js');
  globalThis.window = globalThis; require('../../design/gdd-data.js'); require('../../design/story-data.js');
  const D = GDD, ids = list => new Set(list.map(x => x.id));
  for (const [name, list] of Object.entries({ ...D, features: D.tech.features, galaxies: D.universe.galaxies }))
    if (Array.isArray(list) && list[0]?.id && ids(list).size !== list.length) bad.push(`gdd-data.js: two entries in ${name} have the same id`);
  const link = (from, list, id) => ids(list).has(id) || bad.push(`gdd-data.js: ${from} points to "${id}", which does not exist`);
  for (const m of D.modules) { link(m.id, D.categories, m.cat); for (const n of Object.values(m.needs)) for (const r in n) link(m.id, D.resources, r); }
  for (const f of D.factions) { link(f.id, D.zones, f.zone); for (const s of f.ships) { link(f.id, D.ships, s.like || s.id); for (const r in s.loot) link(f.id + ' ' + s.id, D.resources, r); } }
  for (const g of D.universe.galaxies) for (const z of g.zones) link(g.id, D.zones, z);
  for (const f of D.tech.features) { link(f.id, D.roadmap, f.milestone); for (const d of f.deps) link(f.id, D.tech.features, d); }
  const featureDir = path.join(root, 'game/Assets/_Game/Features'); // every feature folder has its line in tech.features, the one list of features with what each does
  if (fs.existsSync(featureDir)) for (const d of fs.readdirSync(featureDir, { withFileTypes: true })) if (d.isDirectory()) link('game/Assets/_Game/Features/' + d.name, D.tech.features, d.name.toLowerCase());
  for (const p of D.balance.path) { link('balance.path', D.ships, p.ship); link('balance.path', D.universe.galaxies, p.place); }
  for (const s of D.ships) if (!D.balance.path.some(p => p.ship === s.id)) bad.push(`gdd-data.js: ${s.id} is missing in balance.path, so nobody checks its price`);
  
  const KIND = ['collect', 'deliver', 'hunt', 'find'];
  const T = D.story.threads;
  for (const m of D.story.missions) { link('story', T, m.thread); link(m.name, D.universe.galaxies, m.at); link(m.name, D.universe.systems, m.place); if (!m.goal) bad.push('story-data.js: ' + m.name + ' has no goal'); if (!KIND.includes(m.kind)) bad.push(`story-data.js: unknown kind "${m.kind}"`); }
  for (const c of D.story.contracts) if (!KIND.includes(c.kind)) bad.push(`story-data.js: unknown kind "${c.kind}"`);
  for (const s of [...D.story.missions.flatMap(m => [m.ask, m.learn]), ...D.story.contracts.map(c => c.line)]) if (/!/.test(s)) bad.push('story-data.js: no exclamation marks, see 09-world.md: ' + s);
  for (const th of T) { if (D.story.missions.filter(m => m.thread === th.id).length < (th.side ? 3 : 4)) bad.push(`story-data.js: ${th.name} needs at least ${th.side ? 3 : 4} missions`); if (th.paint) link(th.id, D.paints, th.paint); }
  for (const l of D.paints) { // data/paints.json: the game's loader checks the shape; here what only the design data knows (the threads)
    if (l.from.startsWith('achievement:all-')) link(l.id, D.achkinds, l.from.slice(16)); else if (l.from.startsWith('achievement:')) link(l.id, D.achievements, l.from.slice(12));   // all-<kind>: every achievement of a kind
    else if (l.from) { link(l.id, T, l.from); if (T.find(th => th.id === l.from)?.paint !== l.id) bad.push(`paints.json: ${l.name} comes from ${l.from}, whose last mission gives another paint`); }
    if (l.id !== 'steel' && !l.price && !l.from) bad.push(`paints.json: paint ${l.name} can be neither bought nor earned`);
    if (l.price && l.from) bad.push(`paints.json: paint ${l.name} is both bought and earned`);
  }
  if (ids(D.story.achievements).size !== D.story.achievements.length) bad.push('story-data.js: two achievements have the same id');
  const ICONS = require('node:fs').readFileSync(require('node:path').join(__dirname, '../../game/Assets/_Game/UI/Icons.cs'), 'utf8').match(/Ids = \{([^}]*)\}/)[1];   // the icon on an achievement's tag
  for (const a of D.story.achievements) { link(a.id, D.story.kinds, a.kind); if (!ICONS.includes(`"${a.icon}"`)) bad.push(`achievements.json: ${a.id} wants the icon "${a.icon}", UI/Icons.cs has none`); }
  
  for (const sp of D.species) link(sp.id, D.resources, sp.drop);
  for (const b of D.bosses) { link(b.id, [...D.factions, ...D.species], b.of); link(b.id, D.universe.systems, b.at); for (const r of Object.keys(b.fight?.loot || {})) link(b.id, D.resources, r); }
  const SYS = D.universe.systems, NEXT = [[1, 0], [1, -1], [0, -1], [-1, 0], [-1, 1], [0, 1]];
  for (const g of D.universe.galaxies) { // each galaxy: one black hole, no two systems on one hexagon, all joined by edges
    const mine = SYS.filter(x => x.galaxy === g.id), at = new Map(mine.map(x => [x.hex.join(), x]));
    if (mine.filter(x => x.hole).length !== 1) bad.push(`gdd-data.js: ${g.name} needs exactly one black-hole system`);
    if (at.size !== mine.length) bad.push(`gdd-data.js: two systems of ${g.name} share a hexagon`);
    const seen = new Set([mine[0]?.hex.join()]), todo = [mine[0]];
    while (todo.length) { const [q, r] = todo.pop().hex; for (const [dq, dr] of NEXT) { const k = [q + dq, r + dr].join(); if (at.has(k) && !seen.has(k)) { seen.add(k); todo.push(at.get(k)); } } }
    if (seen.size !== mine.length) bad.push(`gdd-data.js: not every system of ${g.name} can be reached by edge jumps`);
  }
  for (const x of SYS) { link(x.id, D.universe.galaxies, x.galaxy); link(x.id, D.zones, x.zone); }
  for (const x of SYS) if (x.ores?.length !== 2 || new Set(x.ores).size !== 2 || x.ores.some(r => D.resources.find(q => q.id === r)?.src !== 'asteroid') || ![1, 1.5, 2].includes(x.rich))
    bad.push(`gdd-data.js: system ${x.id} needs two different asteroid ores and rich 1, 1.5 or 2`);
  for (const r of D.resources) if (r.src === 'asteroid' && !SYS.some(x => x.ores?.includes(r.id))) bad.push(`gdd-data.js: ${r.id} lies in no system`);
  // A question (kind "q") has 2-5 options and exactly one recommended; variants (kind "v", pick any) 2-20 options and at least one recommended.
  const qIds = new Set();
  for (const q of D.openQuestions) {
    const n = q.options?.length || 0, recs = (q.options || []).filter(o => o.rec).length, v = q.kind === 'v';
    if (qIds.has(q.id)) bad.push(`gdd-data.js: open question ${q.id} twice`); qIds.add(q.id);
    if (!['q', 'v'].includes(q.kind) || !q.topic || !q.q) bad.push(`gdd-data.js: open question ${q.id} needs kind "q" or "v", a topic and q`);
    if (v ? n < 2 || n > 20 : n < 2 || n > 5) bad.push(`gdd-data.js: open question ${q.id} needs ${v ? '2-20' : '2-5'} options, has ${n}`);
    if (v ? recs < 1 : recs !== 1) bad.push(`gdd-data.js: open question ${q.id} needs ${v ? 'at least one' : 'exactly one'} recommended option`);
  }

  /* The 3D models' palette (docs/design/06-art-style.md -> Palette): exactly 32 colours, every material names one of them, and no model
     script in art/ writes a colour of its own (only the shared base art/kit.py holds the background and shade colours). */
  const pal = D.art.palette || {};
  const lamp = JSON.parse(fs.readFileSync(path.join(root, 'data/lights.json'), 'utf8'))[0];   // the lamps' cell size is a copy the game needs: it must match the one source
  if (lamp.cellMetres !== D.art.scale.cell) bad.push(`data/lights.json: cellMetres ${lamp.cellMetres} differs from gdd-data.js art.scale.cell ${D.art.scale.cell}`);
  if (Object.keys(pal).length !== 32) bad.push(`gdd-data.js: art.palette has ${Object.keys(pal).length} colours, it must have exactly 32`);
  for (const [n, c] of Object.entries(pal)) if (!/^#[0-9a-f]{6}$/.test(c)) bad.push(`gdd-data.js: art.palette ${n} is not a #rrggbb colour`);
  for (const g of Object.values(D.art.materials)) for (const [n, v] of Object.entries(g))
    if (n !== 'note' && !(v[0] in pal)) bad.push(`gdd-data.js: art.materials ${n} uses "${v[0]}", which is not a colour of art.palette`);
  for (const s of [...D.species, ...D.races]) if (s.id !== 'hush' && (s.art?.length !== 4 || s.art.some(n => !(n in pal))))
    bad.push(`gdd-data.js: ${s.id}.art must be four colours of art.palette (hull dark to light, glow)`);
  const art = path.join(root, 'art');
  for (const f of fs.readdirSync(art).filter(f => f.endsWith('.py') && f !== 'kit.py'))
    fs.readFileSync(path.join(art, f), 'utf8').split('\n').forEach((l, i) => {
      if (/['"]#[0-9a-fA-F]{6}['"]/.test(l.replace(/#.*$/, m => /['"]/.test(m) ? m : ''))) bad.push(`art/${f}:${i + 1}: a colour literal in a model script: use a material (art.materials) or kit.PALETTE`);
    });
  /* Missions must not depend on Levels: a mission's and a contract's "xp" are plain data that has to equal data/xp.json. */
  const xp = Object.fromEntries(JSON.parse(fs.readFileSync(path.join(root, 'data/xp.json'), 'utf8')).map(e => [e.id, e.xp]));
  for (const [file, kind, list] of [['missions', 'mission', JSON.parse(fs.readFileSync(path.join(root, 'data/missions.json'), 'utf8'))], ['contracts', 'contract', JSON.parse(fs.readFileSync(path.join(root, 'data/contracts.json'), 'utf8'))]])
    for (const e of list) if (e.xp !== xp[kind]) bad.push(`data/${file}.json: ${e.id} has xp ${e.xp}, data/xp.json pays ${xp[kind]} for a ${kind}`);
};
