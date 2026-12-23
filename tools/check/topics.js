/* Check topic: topics (docs/architecture.md → Data). A data topic of Core (declared under Core/Sim) may link only to Core's topics: a link to a feature's
   topic would break the game when that feature is removed. Links are the (topic, id) pairs a record's Links() returns; the topic is a string or a Name constant. */
const path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

const CORE = path.join(root, 'game/Assets/_Game/Core/Sim');
const code = text => text.replace(/\/\*[\s\S]*?\*\//g, '').replace(/\/\/.*$/gm, '');

/* The block of braces (or the => expression) that follows position "from". */
function body(text, from) {
  const open = text.slice(from).search(/\{|=>/) + from;
  if (text[open] !== '{') return text.slice(open, text.indexOf(';', open));
  let depth = 0;
  for (let i = open; i < text.length; i++) { if (text[i] === '{') depth++; else if (text[i] === '}' && !--depth) return text.slice(open, i + 1); }
  return text.slice(open);
}

/* The topics declared in these sources, and what their Name constants say: sources are [name, text without comments]. */
function declared(sources) {
  const names = {}, topics = new Set();
  const classes = sources.flatMap(([, text]) => text.split(/(?=\bclass \w)/).map(part => ({ part, type: /^class (\w+)/.exec(part)?.[1], consts: Object.fromEntries([...part.matchAll(/\bconst string (\w+) = "(\w+)"/g)].map(m => [m[1], m[2]])) })));
  for (const c of classes) for (const [name, v] of Object.entries(c.consts)) names[c.type + '.' + name] = v;
  const value = expr => expr.startsWith('"') ? expr.slice(1, -1) : names[expr];
  for (const c of classes) for (const [, expr] of c.part.matchAll(/new Topic<\w+>\(\s*("\w+"|[\w.]+)/g)) topics.add(c.consts[expr] ?? value(expr));
  return { topics, value };
}

/* The problems of Core's files ([name, text]): Core's own topics and Name constants are read from the same files. */
function problems(sources) {
  const all = sources.map(([file, text]) => [file, code(text)]), found = [];
  const { topics: core, value } = declared(all);
  for (const [file, text] of all) for (const m of text.matchAll(/\bLinks\(\)(?=\s*(\{|=>))/g)) {
    const links = [...body(text, m.index).matchAll(/(?<![\w>\])])\(\s*("\w+"|[A-Za-z_][\w.]*)\s*,/g)];
    if (!links.length) found.push(`${file}: Links() has no (topic, id) pair this check can read (tools/check/topics.js)`);
    for (const [, expr] of links)
      if (value(expr) === undefined) found.push(`${file}: Links() names the topic ${expr}, which this check cannot read: write a string or a Name constant`);
      else if (!core.has(value(expr))) found.push(`${file}: a Core topic links to "${value(expr)}", which is not a Core topic: Core may link to Core topics only`);
  }
  return found;
}

module.exports = () => {
  const sources = files(CORE, /\.cs$/).map(f => [short(f), read(f)]).filter(([f]) => !f.includes('/Tests~/'));
  bad.push(...problems(sources));
  const own = 'class Ships { public const string Name = "ships"; static object T() => new Topic<ShipClass>(Name, f => null); }';
  const link = what => [['a.cs', own], ['b.cs', `class Kit { static object T() => new Topic<Kit>("start", f => null); IEnumerable Links() { yield return (${what}, Id); } }`]];
  if (problems(link('Ships.Name')).length || problems(link('"start"')).length) bad.push('tools/check/topics.js: a link between Core topics is reported');
  if (!problems(link('"foes"')).length) bad.push('tools/check/topics.js: a link to a feature\'s topic is not caught');
};
module.exports.declared = sources => declared(sources.map(([file, text]) => [file, code(text)])).topics;
