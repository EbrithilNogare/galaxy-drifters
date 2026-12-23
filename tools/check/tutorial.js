/* Check topic: tutorial. A mission text that tells the player what to use names a button the game really has: in data/missions.json ("ask" and the
   steps' "do" and "say"), a name after "open", "press", "tap"…, after "in" or "under", or before "screen", "tab", "button"… is a label of the HUD's
   menu (Features/Hud/View/MenuPanel.cs), a tab of a screen or a key's own text (Kit.Button), or else a place or thing that data/ names.
   So a text never says "open Orders" when the button says Missions. It does not know lower-case names ("open orders"). */
const path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

const VIEW = 'game/Assets/_Game';
const MENU = `${VIEW}/Features/Hud/View/MenuPanel.cs`;
const THINGS = ['systems', 'galaxies', 'resources', 'modules', 'ships']; // data/<file>.json: their names are no buttons

/* The labels of one C# file: the menu's titles, a screen's tab names, and the strings written into a Kit.Button or Kit.HexButton call. */
function labelsOf(code) {
  const found = [...code.matchAll(/new MenuEntry\("[^"]*",\s*"([^"]+)"/g)].map(m => m[1]);
  for (const m of code.matchAll(/\b(?:TabNames|string\[\] names)\s*=\s*\{([^}]*)\}/g)) found.push(...[...m[1].matchAll(/"([^"]+)"/g)].map(s => s[1]));
  for (const m of code.matchAll(/\bKit\.(?:Hex)?Button\(/g)) {
    let i = m.index + m[0].length;
    for (let depth = 1; i < code.length && depth; i++) { if (code[i] === '(') depth++; else if (code[i] === ')') depth--; }
    found.push(...[...code.slice(m.index, i).matchAll(/"([A-Z][^"]*)"/g)].map(s => s[1]));
  }
  return found.map(l => l.trim());
}

const WORD = "([A-Z][A-Za-z]*)";
const USES = [ // where a text names something to use
  new RegExp(`\\b(?:[Oo]pen|[Pp]ress|[Tt]ap|[Cc]lick|[Cc]hoose|[Ss]elect|[Hh]it)\\s+(?:on\\s+)?(?:(?:the|your)\\s+)?${WORD}`, 'g'),
  new RegExp(`\\b(?:[Ii]n|[Uu]nder)\\s+${WORD}`, 'g'),
  new RegExp(`\\b${WORD}\\s+(?:screen|tab|button|menu|window|key)\\b`, 'g'),
];
const FILLER = new Set(['The', 'A', 'An', 'This', 'That', 'Its', 'Your', 'Each', 'Every', 'No', 'One']);

/* The problems of the mission texts. missions: the text of data/missions.json; labels: the game's buttons; things: names that are no buttons. */
function tutorialProblems(missions, labels, things) {
  const known = new Set([...labels, ...things].flatMap(n => [n, ...n.split(/[^A-Za-z]+/)])), problems = [], lines = missions.split('\n');
  for (const mission of JSON.parse(missions)) {
    const texts = [mission.ask, ...(mission.steps || []).flatMap(s => [s.do, s.say])].filter(Boolean);
    for (const text of texts) {
      const unknown = new Set(USES.flatMap(re => [...text.matchAll(re)].map(m => m[1])).filter(n => !FILLER.has(n) && !known.has(n)));
      const line = lines.findIndex(l => l.includes(JSON.stringify(text))) + 1;
      for (const name of unknown) problems.push(`data/missions.json:${line}: mission ${mission.id} says "${name}", but no button, tab, place or thing of the game has that name ` +
        `(the menu: ${MENU}; if the game does have it, teach tools/check/tutorial.js where its label is)`);
    }
  }
  return problems;
}

/* Planted faults. The code: one label of each kind, and a string that is none. */
const CODE = `new MenuEntry("Missions", "Missions", "Missions and contracts"); public static readonly string[] TabNames = { "Sell", "Buy" };
  Kit.Button(root, x, Wide("x"), "Sell all", () => Send(), z); Kit.HexButton(a, 0, "Jump", press); log("Orders");`;
const CASES = [ // [a step's "do", is it reported?]
  ['Take the order in Missions', 0], ['Take the order in Orders', 1], ['Open Orders', 1], ['open the Orders screen', 1], ['Press the Orders button', 1],
  ['Look in the Orders tab', 1], ['Tap Sell all, then Jump', 0], ['Tap Buy', 0], ['Mine 40 Iron in Sol', 0], ['Open the Sieve', 0], ['Buy a Shield in the belt', 0],
];

module.exports = () => {
  const toy = labelsOf(CODE);
  CASES.forEach(([text, reported]) => {
    const missions = JSON.stringify([{ id: 'toy', steps: [{ do: text }] }]);
    if (!!tutorialProblems(missions, toy, ['Sol', 'The Sieve', 'Iron']).length !== !!reported) bad.push(`tools/check/tutorial.js: "${text}" should ${reported ? '' : 'not '}be reported`);
  });

  if (!labelsOf(read(path.join(root, MENU))).length) bad.push(`tools/check/tutorial.js cannot read the menu's labels from ${MENU}`);
  const labels = files(path.join(root, VIEW), /\.cs$/).filter(f => /\/View\//.test(short(f)) && !/\/(Tests~?|PlayTests|Editor)\//.test(short(f))).flatMap(f => labelsOf(read(f)));
  const things = [];
  const walk = v => { if (v && typeof v === 'object') for (const [k, x] of Object.entries(v)) { if ((k === 'name' || k === 'where') && typeof x === 'string') things.push(x); else walk(x); } };
  for (const file of [...THINGS, 'missions']) walk(JSON.parse(read(path.join(root, 'data', `${file}.json`))));
  bad.push(...tutorialProblems(read(path.join(root, 'data/missions.json')), labels, things));
};
Object.assign(module.exports, { labelsOf, tutorialProblems });
