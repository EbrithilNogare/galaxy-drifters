/* Check topic: names. data/ points into the game by name, and a name the game does not know only switches a rule off, without any error. So:
   - every Sim event named in data/ (achievement counters, jump, sounds, experience, missions...) is one the C# emits, and every command is one the C# declares;
   - every rock look of data/resources.json has its model in the three sizes in MiningModels.asset (Features/Mining/View/MiningView.cs asks for ore_<look>_<cells>).
   An event is what the first argument of `new Event(...)` says outside the tests: a `const string`, or a `FooOf(id)` that builds "prefix:" + id. A string that only appears in the code is none. */
const fs = require('node:fs'), path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

const GAME = path.join(root, 'game/Assets/_Game');
const STRINGS_OR_COMMENTS = /("(?:\\.|[^"\\\n])*")|\/\/.*|\/\*[\s\S]*?\*\//g;
const NAME = /^[a-z]+\.[a-z]+(:.*)?$/;

/* Where the id behind a built event ("lair.beaten:oru") comes from. A new FooOf(id) event needs its line here; "achievement:all-" is a whole kind (AchievementsFeature.All). */
const IDS = { 'achievement:': ['achievements', 'id'], 'achievement:all-': ['achkinds', 'id'], 'boss.killed:': ['foes', 'id', 'boss'], 'books.found:': ['books', 'id'], 'books.whole:': ['books', 'id'], 'enemy.killed:': ['foes', 'id'], 'lair.beaten:': ['lairs', 'id'], 'mission.done:': ['missions', 'id'], 'mission.gave:': ['missions', 'gives'], 'ore.sold:': ['resources', 'id'], 'thread.done:': ['missions', 'thread'] };

/* The text from `from` up to the first comma or unmatched bracket: one argument of a call. */
function argument(text, from) {
  let depth = 0, i = from;
  for (; i < text.length; i++) {
    if (text[i] === '(') depth++;
    else if (text[i] === ')') { if (!depth--) break; }
    else if (text[i] === ',' && !depth) break;
  }
  return text.slice(from, i).trim();
}

/* The class (or struct) a position of the code is in: the innermost one whose braces hold it. */
function classesOf(code) {
  const blank = code.replace(/"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])'/g, s => ' '.repeat(s.length)), found = [];
  for (const m of blank.matchAll(/\b(?:class|struct)\s+([A-Z]\w*)/g)) {
    const open = blank.indexOf('{', m.index);
    let depth = 0, end = open;
    for (; end < blank.length; end++) if (blank[end] === '{') depth++; else if (blank[end] === '}' && !--depth) break;
    found.push([m[1], open, end]);
  }
  return at => found.filter(([, a, b]) => at > a && at < b).pop()?.[0];
}

/* The names the code knows: { events, built (prefixes of the FooOf events), commands (declared names nothing emits), problems }. sources: [[path, text]]. */
function namesOf(sources) {
  const consts = new Map(), builders = new Map(), emits = [], problems = [];
  for (const [file, text] of sources) {
    const code = text.replace(STRINGS_OR_COMMENTS, (all, string) => string || ''), at = classesOf(code);
    for (const m of code.matchAll(/\bconst\s+string\s+([^;]+);/g))
      for (const d of m[1].matchAll(/(\w+)\s*=\s*"([^"]*)"/g)) consts.set(`${at(m.index)}.${d[1]}`, d[2]);
    for (const m of code.matchAll(/\bstatic\s+string\s+(\w+)\s*\([^)]*\)\s*=>\s*("[^"]*"|\w+\s*\+\s*":")\s*\+/g))
      builders.set(`${at(m.index)}.${m[1]}`, { head: m[2], of: at(m.index) });
    for (const m of code.matchAll(/\bnew\s+(?:[\w.]+\.)?Event\s*\(/g)) emits.push({ file, of: at(m.index), expr: argument(code, m.index + m[0].length) });
    for (const m of code.matchAll(/\bsim\.Emit\s*\((?!\s*new\s+(?:[\w.]+\.)?Event\s*\()/g))
      problems.push(`${file}: an Emit without "new Event(...)": tools/check/names.js cannot read its name (${argument(code, m.index + m[0].length)})`);
  }
  const events = new Set(), built = new Set();
  for (const { file, of, expr } of emits) {
    const branches = expr.includes('?') ? expr.slice(expr.indexOf('?') + 1).split(':') : [expr];
    for (const branch of branches) {
      const call = branch.trim().match(/^([\w.]+)\s*(\()?/), parts = call ? call[1].split('.') : [];
      const key = parts.length > 1 ? parts.slice(-2).join('.') : `${of}.${parts[0]}`;
      if (call && !call[2] && consts.has(key)) events.add(consts.get(key));
      else if (call && call[2] && builders.has(key)) {
        const b = builders.get(key), head = b.head.startsWith('"') ? b.head.slice(1, -1) : consts.get(`${b.of}.${b.head.split('+')[0].trim()}`) + ':';
        built.add(head);
      } else problems.push(`${file}: tools/check/names.js cannot tell which event "new Event(${expr}, ...)" is: declare it as a const string, or a FooOf(id) => Name + ":" + id`);
    }
  }
  for (const head of built) if (!IDS[head]) problems.push(`tools/check/names.js: the event "${head}<id>" has no line in IDS, so the ids data/ writes after it cannot be checked`);
  const commands = new Set([...consts.values()].filter(v => NAME.test(v) && !events.has(v)));
  return { events, built, commands, problems };
}

/* Every [value, kind] of a data file that must be a name of the code: by its key, and any other string shaped like one. */
function namedIn(file, json, spaces) {
  const found = [];
  const walk = (value, key) => {
    if (Array.isArray(value)) for (const v of value) walk(v, key);
    else if (value && typeof value === 'object') for (const [k, v] of Object.entries(value)) walk(v, k);
    else if (typeof value !== 'string' || value === '') return;
    else if (key === 'command') found.push([value, 'command']);
    else if (/events?$/i.test(key) || (file === 'sounds.json' && (key === 'on' || key === 'off')) || (file === 'paints.json' && value.startsWith('achievement:'))) found.push([value, 'event']);
    else if (NAME.test(value) && spaces.has(value.split('.')[0])) found.push([value, 'name']);
  };
  walk(json, '');
  return found;
}

/* The problems of data/ against the code's names. data: { file name: its text }. */
function nameProblems(names, data) {
  const json = Object.fromEntries(Object.entries(data).map(([f, t]) => [f, JSON.parse(t)]));
  const ids = (file, key, only) => new Set((json[file + '.json'] || []).filter(e => !only || e[only]).map(e => e[key]));   // only: the entries that have this key set (a boss)
  const spaces = new Set([...names.events, ...names.commands, ...names.built].map(n => n.split('.')[0]));
  const isEvent = v => names.events.has(v) || [...names.built, ...(names.built.has('achievement:') ? ['achievement:all-'] : [])].some(h => v.startsWith(h) && IDS[h] && ids(...IDS[h]).has(v.slice(h.length)));
  const isCommand = v => [...names.commands].some(c => v === c || v.startsWith(c + ':'))
    && (!v.startsWith('fit.place:') || !v.split(':')[1] || ids('modules', 'id').has(v.split(':')[1]));
  const problems = [];
  for (const [file, value] of Object.entries(json))
    for (const [name, kind] of namedIn(file, value, spaces)) {
      if (kind === 'event' ? isEvent(name) : kind === 'command' ? isCommand(name) : isEvent(name) || isCommand(name)) continue;
      const line = data[file].split('\n').findIndex(l => l.includes(JSON.stringify(name))) + 1;
      problems.push(`data/${file}:${line}: "${name}" is no ${kind === 'name' ? 'event or command' : kind} of the game (game/Assets/_Game/), so the rule that waits for it never happens`);
    }
  return problems;
}

/* The problems of the rock looks. models: { guid: the model's file name without .glb }, asset: MiningModels.asset. */
function oreProblems(resources, asset, models) {
  const set = new Map([...asset.matchAll(/- id: (\S+)\s+model: \{fileID: -?\d+(?:, guid: (\w+))?/g)].map(m => [m[1], m[2]]));
  const problems = [];
  for (const r of resources) {
    if (r.src !== 'asteroid') continue;
    if (!r.look) { problems.push(`data/resources.json: ${r.id} is a mineral without a "look", so its rocks have no model`); continue; }
    for (let cells = 2; cells <= 4; cells++) {
      const id = `ore_${r.look}_${cells}`, is = !set.has(id) ? 'is not in' : models[set.get(id)] !== id ? `has no model ${id}.glb in` : null;
      if (is) problems.push(`data/resources.json: ${r.id} has look "${r.look}", but ${id} ${is} Features/Mining/View/Resources/MiningModels.asset (ProjectSetup.Run writes it)`);
    }
  }
  return problems;
}

/* Planted faults. The code: one declaration of each kind, and a string that is only a string. */
const CODE = [['Toy.cs', `class Combat { public const string Shot = "laser.shot", Hull = "laser.hull"; public const string Fire = "combat.fire"; // const string Old = "laser.old";
  void Tick() { sim.Emit(new Event(Shot, id)); sim.Emit(new Event(a > 0f ? Combat.Hull : Combat.Shot, id)); Log("laser.typo"); } }
class Lairs { public static string BeatenOf(string lair) => "lair.beaten:" + lair; void Tick() => sim.Emit(new GD.Core.Sim.Event(Lairs.BeatenOf(x), 0)); }`]];
const NAME_CASES = [ // [data file, its text, is it reported?]
  ['achcounts.json', '[{"events": ["laser.shot", "laser.hull"]}]', 0], ['achcounts.json', '[{"events": ["laser.shoot"]}]', 1], ['jump.json', '[{"hitEvents": ["lasershot"]}]', 1],
  ['xp.json', '[{"event": "laser.old"}]', 1], ['daily.json', '[{"unlockEvent": "laser.typo"}]', 1], ['daily.json', '[{"unlockEvent": ""}]', 0], ['sounds.json', '[{"on": ["laser.shot"], "off": ["laser.rest"]}]', 1],
  ['xp.json', '[{"event": "combat.fire"}]', 1], ['new.json', '[{"when": "laser.shots"}]', 1], ['new.json', '[{"file": "title.png"}]', 0],
  ['skilltuning.json', '[{"event": "lair.beaten:oru"}]', 0], ['skilltuning.json', '[{"event": "lair.beaten:ora"}]', 1], ['skilltuning.json', '[{"event": "lair.beaten"}]', 1],
  ['missions.json', '[{"command": "combat.fire"}]', 0], ['missions.json', '[{"command": "combat.fir"}]', 1],
];
const ORES = [{ id: 'iron', src: 'asteroid', look: 'cubic' }, { id: 'scrap', src: 'salvage' }];
const entry = (n, guid = `g${n}`) => `  - id: ore_cubic_${n}\n    model: {fileID: 1, guid: ${guid}, type: 3}\n`;
const MODELS = { g2: 'ore_cubic_2', g3: 'ore_cubic_3', g4: 'ore_cubic_4' };
const ORE_CASES = [ // [resources, asset, is it reported?]
  [ORES, entry(2) + entry(3) + entry(4), 0], [ORES, entry(2) + entry(4), 1], [ORES, entry(2) + entry(3) + entry(4, 'g3'), 1], [ORES, entry(2) + entry(3) + entry(4, 'gone'), 1],
  [ORES, entry(2) + entry(3) + '  - id: ore_cubic_4\n    model: {fileID: 0}\n', 1], [[{ id: 'iron', src: 'asteroid' }], '', 1],
];

module.exports = () => {
  const toy = namesOf(CODE), lairs = '[{"id": "oru"}]';
  if (toy.problems.length) bad.push('tools/check/names.js: the planted code is not read: ' + toy.problems.join('; '));
  NAME_CASES.forEach(([file, text, reported], i) => {
    if (!!nameProblems(toy, { [file]: text, 'lairs.json': lairs }).length !== !!reported) bad.push(`tools/check/names.js: name case ${i + 1} (${text}) should ${reported ? '' : 'not '}be reported`);
  });
  ORE_CASES.forEach(([resources, asset, reported], i) => {
    if (!!oreProblems(resources, asset, MODELS).length !== !!reported) bad.push(`tools/check/names.js: ore case ${i + 1} should ${reported ? '' : 'not '}be reported`);
  });

  const data = path.join(root, 'data'), dataFiles = Object.fromEntries(files(data, /\.json$/).map(f => [path.relative(data, f).replaceAll('\\', '/'), read(f)]));
  const sources = files(GAME, /\.cs$/).filter(f => !/[\\/](Tests~?|PlayTests|Editor)[\\/]/.test(f)).map(f => [short(f), read(f)]);
  const names = namesOf(sources);
  const models = {};
  for (const f of files(path.join(GAME, 'Art/Models'), /\.glb\.meta$/)) models[read(f).match(/^guid: (\w+)/m)[1]] = path.basename(f, '.glb.meta');
  bad.push(...names.problems, ...nameProblems(names, dataFiles),
    ...oreProblems(JSON.parse(dataFiles['resources.json']), read(path.join(GAME, 'Features/Mining/View/Resources/MiningModels.asset')), models));
};
Object.assign(module.exports, { namesOf, nameProblems, oreProblems });
