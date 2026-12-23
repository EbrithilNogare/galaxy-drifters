/* Check topic: docs. every file they name exists, design/design.gen.js is the current copy of docs/design/*.md, and docs/ and design/ use no word
   of the retired web stack (docs/decisions.md excepted: it may tell what was replaced). A small "capacitor" is the electronic part and passes. */
const fs = require('node:fs'), path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

const RETIRED = [/\bvite\b/i, /\bpixi(\.?js)?\b/i, /\bfrontend\//i, /@capacitor\b|\bcapacitor\.config\b|\bCapacitor\b(?!\s+(?:banks?|cells?|pylons?))/, /\bfeatures\.config\b/i];

/* The retired words of one file, one problem per line that has one. */
function retired(file, text) {
  if (file === 'docs/decisions.md') return [];
  return text.split('\n').flatMap((line, i) => {
    const word = RETIRED.map(re => line.match(re)).find(Boolean);
    return word ? [`${file}:${i + 1}: "${word[0]}" belongs to the retired web stack (the game is Unity in game/): say what is true now`] : [];
  });
}
const RETIRED_CASES = [ // [file, line, is it reported?]
  ['docs/testing.md', 'Vite serves the game.', 1], ['docs/testing.md', 'see vite.config.ts', 1], ['design/gdd.html', '<p>Drawn by PixiJS</p>', 1], ['design/board.html', 'import x from "pixi.js"', 1],
  ['docs/architecture.md', 'in frontend/src', 1], ['docs/operations.md', 'Capacitor wraps it', 1], ['docs/operations.md', 'npm i @capacitor/core', 1], ['design/gdd-data.js', "file: 'features.config.ts'", 1],
  ['docs/decisions.md', 'Unity replaced Vite and PixiJS.', 0], ['docs/design/11-models.md', 'three capacitor pylons and a capacitor bank', 0], ['docs/design/11-models.md', 'Capacitor banks on the wall', 0],
  ['docs/dependencies.md', 'Chosen over Vitest.', 0], ['docs/design/07-ui-controls.md', 'an invite to the frontend of the ship', 0],
];

module.exports = () => {
  for (const [file, line, reported] of RETIRED_CASES)
    if (!!retired(file, line).length !== !!reported) bad.push(`tools/check/docs.js: "${line}" in ${file} should ${reported ? '' : 'not '}be reported as a retired word`);
  for (const f of [...files(path.join(root, 'docs'), /\.(md|html|js|json)$/), ...files(path.join(root, 'design'), /\.(md|html|js|json)$/)]) bad.push(...retired(short(f), read(f)));
  if (!require('../docs').fresh()) bad.push('design/design.gen.js is out of date with docs/design/*.md: run node tools/docs.js');
  for (const f of [path.join(root, 'CLAUDE.md'), path.join(root, 'README.md'), ...files(path.join(root, 'docs'), /\.md$/), ...files(path.join(root, '.claude/skills'), /\.md$/)]) {
    if (short(f) === 'docs/decisions.md') continue; // history may name old files
    for (const [, name] of read(f).matchAll(/`((?:design|docs|tools|\.claude)\/[\w./-]+\.(?:js|md|html)|art\/[\w./-]+\.(?:js|py))(?![\w.])/g))
      if (![root, path.join(root, 'docs')].some(d => fs.existsSync(path.join(d, name)))) bad.push(`${short(f)} names ${name}, which does not exist`);
  }
};
