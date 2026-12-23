/* Check topic: unused (docs/quality.md → Not allowed): no model, texture or data file that nothing uses.
   A model or texture is used when a scene, prefab, material or .asset file refers to it by its GUID; the lists written from the whole Models folder
   (the Debug menu's catalogs, WorldFinishes) do not count. A file of the web template is used when another file of the template names it.
   A data/ file is used when some C# declares a topic of its name, or code outside tests names <name>.json. */
const path = require('node:path');
const { root, bad, read, repoFiles } = require('./ctx');
const { declared } = require('./topics');

const PICTURE = /\.(glb|png|jpg|jpeg|tga|exr|psd|webp|svg|bmp|tif)$/;
const WHOLE_FOLDER = /DebugMenu\/(Model|Material)Catalog\.asset$|\/WorldFinishes\.asset$/;
const UNUSED = {};   // path under game/Assets/ or data/ → why it is kept although nothing uses it
const keep = (reason, ...names) => { for (const n of names) UNUSED['game/Assets/_Game/Art/Models/' + n + '.glb'] = reason; };
keep('a race of a later galaxy: no system has it yet', 'Aliens/astation_oolm', 'Aliens/astation_tesk', 'Aliens/oolm_boss', 'Aliens/oolm_carrier', 'Aliens/oolm_worker',
  'Aliens/tesk_boss', 'Aliens/tesk_carrier', 'Aliens/tesk_scout', 'Aliens/tesk_warship', 'Aliens/tesk_worker');
keep('a Hush class no crew flies yet', 'Hush/hush_carrier', 'Hush/hush_warship', 'Hush/hush_worker');
keep('a loot model no View draws yet', 'Loot/drop_gel', 'Loot/drop_glyphs', 'Loot/drop_silk', 'Loot/drop_teeth', 'Loot/wreck_old');
keep('a look study of the Max, only in the model viewer', 'Ships/max_fable_medium', 'Ships/max_fighter_fable_high');
keep('a station or body no system places yet', 'Space/sun_star', 'Stations/station_disc', 'Stations/station_piers', 'Stations/station_rings');

/* The unused files of the repository (paths with "/" from the root); textOf reads one. */
function unused(all, textOf) {
  const refs = all.filter(f => /^game\/(Assets|ProjectSettings)\/.*\.(asset|unity|prefab|mat)$/.test(f) && !WHOLE_FOLDER.test(f)).flatMap(f => [...textOf(f).matchAll(/guid: ([0-9a-f]{32})/g)].map(m => m[1]));
  const used = new Set(refs), found = [];
  const web = all.filter(f => f.startsWith('game/Assets/WebGLTemplates/') && /\.(html|js|css|json|webmanifest)$/.test(f)).map(textOf).join('\n');
  for (const f of all.filter(f => f.startsWith('game/Assets/') && PICTURE.test(f))) {
    if (f.startsWith('game/Assets/WebGLTemplates/')) { if (!web.includes(path.posix.basename(f))) found.push(f); }
    else if (!used.has(all.includes(f + '.meta') ? /guid: (\w+)/.exec(textOf(f + '.meta'))?.[1] : null)) found.push(f);
  }
  const code = all.filter(f => /\.(cs|js|cjs|mjs|ts)$/.test(f) && !/Tests?~?\/|\.test\.|\.gen\./.test(f));
  const topics = declared(code.filter(f => f.endsWith('.cs')).map(f => [f, textOf(f)]));
  const named = code.map(f => textOf(f).replace(/\/\*[\s\S]*?\*\/|(^|\s)\/\/.*$/gm, '')).join('\n');
  for (const f of all.filter(f => /^data\/.*\.json$/.test(f))) {
    const name = path.posix.basename(f, '.json');
    if (!topics.has(name) && !new RegExp(`(?<![\\w-])${name}\\.json`).test(named)) found.push(f);
  }
  return found;
}

module.exports = () => {
  const all = repoFiles(), texts = new Map();
  const found = unused(all, f => texts.get(f) ?? texts.set(f, read(path.join(root, f))).get(f));
  for (const f of found) if (!UNUSED[f]) bad.push(`${f}: nothing uses it (delete it, or give its reason in tools/check/unused.js)`);
  for (const f of Object.keys(UNUSED)) if (!found.includes(f)) bad.push(`tools/check/unused.js: ${f} is on the list but is used or gone (delete it from the list)`);
  const fake = { 'game/Assets/a.glb.meta': 'guid: ' + 'a'.repeat(32), 'game/Assets/b.glb.meta': 'guid: ' + 'b'.repeat(32), 'game/Assets/S.asset': 'guid: ' + 'a'.repeat(32),
    'game/Assets/WorldFinishes.asset': 'guid: ' + 'b'.repeat(32), 'game/A.cs': 'new Topic<A>("ships", f => null)', 'game/Assets/a.glb': '', 'game/Assets/b.glb': '', 'data/ships.json': '', 'data/gone.json': '' };
  if (unused(Object.keys(fake), f => fake[f]).join() !== 'game/Assets/b.glb,data/gone.json') bad.push('tools/check/unused.js: its own example is judged wrong');
};
