/* Check topic: ui-order. A UiRoot drawn above the HUD's menu screens covers an open screen and takes its presses, so every UiRoot.Create in game/Assets/_Game (not Tests, Tests~, Editor) must have an order at or
   under the screens' own, read from the code, or stand on the allow-list below with its reason. An order may be a number, a const or static readonly int (of the same class or `Class.Name`), a sum or difference
   of those, or a constructor's parameter (then every `new Class(...)` is read); anything else fails. It reads only UiRoot.Create: a canvas order set by hand afterwards is not seen. */
const path = require('node:path');
const { root, bad, read, files } = require('./ctx');

const GAME = path.join(root, 'game/Assets/_Game');
const SCREENS = 'Hud screens';   // the root name of the HUD's menu screens: their order is the limit
const OUTSIDE = /(^|\/)(Tests~?|Editor)\//;

/* "file: root name" → why it really belongs over an open screen. */
const ALLOWED = {
  'Features/Settings/View/KeepSize.cs: Keep this size': 'the question after a new UI scale: it must be answered first, and goes back by itself after 10 seconds',
  'DebugMenu/LoadTest.cs: Load test': 'the debug menu\'s load test card: its figures and Stop key must stay in reach over an open screen',
  'Features/Achievements/View/AchievementsView.cs: Achievement popup': 'a toast of a few seconds in a corner, shown when the achievement is earned, also with a screen open',
  'Features/Levels/View/LevelsView.cs: Level up': 'a toast of a few seconds, shown at a level up, also with a screen open',
  'Features/Flight/View/NoEngineLine.cs: Flight HUD': 'the one line that says why a tap did nothing: it stands in an open screen\'s header',
  'Features/Intro/View/IntroView.cs: Intro': 'the intro film plays over everything; a tap ends it',
  'Features/Jump/View/JumpView.cs: Jump flash': 'covers the whole screen and takes every press while the next system is built',
  'Features/Jump/View/Looks/JumpLookHost.cs: Jump look': 'the picture of a jump, over the whole screen while the next system is built',
};

/* Comments blanked, and in `bare` also the insides of strings and chars; both keep every position of the text. */
function mask(text) {
  const blank = s => s.replace(/[^\n]/g, ' ');
  let code = '', bare = '', last = 0;
  for (const m of text.matchAll(/\/\/[^\n]*|\/\*[\s\S]*?\*\/|@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])+'/g)) {
    const between = text.slice(last, m.index), s = m[0], comment = s.startsWith('/');
    code += between + (comment ? blank(s) : s);
    bare += between + (comment ? blank(s) : s[0] + blank(s.slice(1, -1)) + s.at(-1));
    last = m.index + s.length;
  }
  return { code: code + text.slice(last), bare: bare + text.slice(last) };
}

/* The position of the bracket that closes the one at `open`. */
function closing(bare, open) {
  for (let i = open, depth = 0; i < bare.length; i++) {
    if ('([{'.includes(bare[i])) depth++;
    else if (')]}'.includes(bare[i]) && !--depth) return i;
  }
  return bare.length;
}

/* The arguments (or parameters) between the parentheses at `open`, split at the top-level commas. */
function args(src, open) {
  const end = closing(src.bare, open), out = [];
  for (let i = open + 1, from = i, depth = 0; i <= end; i++) {
    if ('([{<'.includes(src.bare[i])) depth++;
    else if (i < end && ')]}>'.includes(src.bare[i])) depth--;
    if (i === end || (src.bare[i] === ',' && !depth)) { out.push(src.code.slice(from, i).trim()); from = i + 1; }
  }
  return out;
}

function parse(rel, text) {
  const src = { rel, ...mask(text), types: [] };
  for (const m of src.bare.matchAll(/\b(?:class|struct|record)\s+(\w+)[^{};]*\{/g)) {
    const open = m.index + m[0].length - 1;
    src.types.push({ name: m[1], open, end: closing(src.bare, open) });
  }
  return src;
}
const typeAt = (src, at) => src.types.filter(t => t.open < at && at < t.end).at(-1);

/* The values an order expression can have at position `at` of a file, or null when it cannot be worked out. */
function values(all, src, at, expr, seen = new Set()) {
  const terms = expr.replace(/\s+/g, '').match(/^-?[\w.]+([+-][\w.]+)*$/) && expr.replace(/\s+/g, '').match(/[+-]?[\w.]+/g);
  if (!terms) return null;
  let sums = [0];
  for (const term of terms) {
    const sign = term[0] === '-' ? -1 : 1, word = term.replace(/^[+-]/, '');
    const found = /^\d+$/.test(word) ? [Number(word)] : named(all, src, at, word, seen);
    if (!found) return null;
    sums = sums.flatMap(a => found.map(b => a + sign * b));
  }
  return sums;
}

function named(all, src, at, word, seen) {
  const dot = word.lastIndexOf('.'), name = word.slice(dot + 1), own = typeAt(src, at);
  if (dot < 0 && own) {
    /* A parameter or local of the member around the call hides a const of the same name. */
    for (const m of src.bare.slice(own.open, at).matchAll(/\b(\w+)\s*\(([^()]*)\)\s*(?::\s*(?:base|this)\s*\([^{}]*\)\s*)?\{/g)) {
      const head = own.open + m.index, open = head + m[0].length - 1;
      if (/^(if|for|foreach|while|switch|using|lock|catch)$/.test(m[1]) || closing(src.bare, open) < at) continue;
      const params = args(src, src.bare.indexOf('(', head)).map(p => p.split('=')[0].trim().split(/\s+/).at(-1));
      if (params.includes(name)) return m[1] === own.name ? passed(all, own.name, params.indexOf(name), name, seen) : null;
      if (new RegExp(`\\b(var|int)\\s+${name}\\b`).test(src.bare.slice(open, at))) return null;
    }
  }
  const type = dot < 0 ? own?.name : word.slice(0, dot).split('.').at(-1);
  for (const file of dot < 0 ? [src] : all) {
    for (const m of file.bare.matchAll(/\b(?:const|static\s+readonly)\s+int\s+([^;{}]+);/g)) {
      if (typeAt(file, m.index)?.name !== type) continue;
      const part = m[1].split(',').map(p => p.split('=').map(s => s.trim())).find(p => p[0] === name && p.length === 2);
      const key = `${type}.${name}`;
      if (part && !seen.has(key)) return values(all, file, m.index, part[1], new Set(seen).add(key));
    }
  }
  return null;
}

/* What every `new Type(...)` passes as the constructor parameter number `index`. */
function passed(all, type, index, name, seen) {
  const key = `new ${type}.${name}`, out = [];
  if (seen.has(key)) return null;
  for (const src of all) {
    for (const m of src.bare.matchAll(new RegExp(`\\bnew\\s+(?:[\\w.]+\\.)?${type}\\s*\\(`, 'g'))) {
      const list = args(src, m.index + m[0].length - 1);
      const given = list.find(a => new RegExp(`^${name}\\s*:`).test(a))?.replace(/^\w+\s*:/, '') ?? list[index];
      const found = given && values(all, src, m.index, given, new Set(seen).add(key));
      if (!found) return null;
      out.push(...found);
    }
  }
  return out.length ? out : null;
}

/* Every UiRoot.Create of the sources ({path from _Game: text}): file, root name, the order as written and its value (the highest; null when unreadable). */
function roots(sources) {
  const all = Object.entries(sources).filter(([rel]) => !OUTSIDE.test(rel)).map(([rel, text]) => parse(rel, text));
  return all.flatMap(src => [...src.bare.matchAll(/\bUiRoot\s*\.\s*Create\s*\(/g)].map(m => {
    const list = args(src, m.index + m[0].length - 1);
    const expr = (list.find(a => /^sortingOrder\s*:/.test(a)) ?? list[1] ?? '').replace(/^sortingOrder\s*:\s*/, '');
    const found = values(all, src, m.index, expr);
    return { rel: src.rel, name: (list[0] ?? '').replace(/^"|"$/g, ''), expr, order: found && Math.max(...found) };
  }));
}

function problems(sources, allowed) {
  const found = roots(sources), out = [], used = new Set();
  const screens = found.filter(r => r.name === SCREENS);
  const limit = screens.length === 1 ? screens[0].order : null;
  if (limit === null) return [`tools/check/ui-order.js: cannot read the order of the "${SCREENS}" UiRoot (expected exactly one UiRoot.Create with that name and a readable order)`];
  for (const r of found) {
    const key = `${r.rel}: ${r.name}`;
    if (r.order === null) out.push(`${r.rel}: cannot work out the order "${r.expr}" of the UiRoot "${r.name}": write a number or a const int (tools/check/ui-order.js)`);
    else if (r.order > limit) {
      if (allowed[key]) used.add(key);
      else out.push(`${r.rel}: the UiRoot "${r.name}" has order ${r.order}, above the menu screens (${limit}): it would cover an open screen and take its presses; go under them, or add it to the allow-list in tools/check/ui-order.js with its reason`);
    }
  }
  for (const key of Object.keys(allowed)) if (!used.has(key)) out.push(`tools/check/ui-order.js: "${key}" is on the allow-list but no such UiRoot is above the menu screens (delete the line)`);
  return out;
}

/* The check itself, on a few made-up files. */
function selfTest() {
  const screens = { 'Features/Hud/View/ScreenFrame.cs': 'class ScreenFrame { void A() { UiRoot.Create("Hud screens", 50, p); } }' };
  const run = (text, allowed = {}, more = {}) => problems({ ...screens, ...more, 'Features/X/View/X.cs': text }, allowed).join('\n');
  const panel = order => `class X { void A() { UiRoot.Create("Panel", ${order}, transform); } }`;
  const expect = (ok, what) => { if (!ok) bad.push(`tools/check/ui-order.js: ${what}`); };
  expect(/has order 62/.test(run(panel(62))), 'a panel above the screens is not caught');
  expect(/has order 62/.test(run('class X { const int Order = 62; void A() { UiRoot.Create("Panel", Order); } }')), 'a const of the same class is not read');
  expect(/has order 51/.test(run(panel('Y.Top + 1'), {}, { 'Core/View/Y.cs': 'class Y { public const int Top = 50; }' })), 'a const of another class is not read');
  expect(/has order 62/.test(run('class X { public X(int order) { UiRoot.Create("Panel", order); } static X M() => new X(62); }')), 'a constructor\'s parameter is not followed');
  expect(/cannot work out/.test(run('class X { const int order = 1; void A(int order) { UiRoot.Create("Panel", order); } }')), 'an unreadable order passes');
  expect(/allow-list/.test(run(panel(5), { 'Features/X/View/X.cs: Panel': 'no' })), 'a stale allow-list entry passes');
  expect(!run(panel(50)) && !run(panel(62), { 'Features/X/View/X.cs: Panel': 'yes' }) && !run(`// ${panel(62)}`), 'a good file is reported');
}

module.exports = () => {
  const sources = {};
  for (const f of files(GAME, /\.cs$/)) sources[path.relative(GAME, f).replaceAll('\\', '/')] = read(f);
  bad.push(...problems(sources, ALLOWED));
  selfTest();
};
Object.assign(module.exports, { roots, problems, ALLOWED });
