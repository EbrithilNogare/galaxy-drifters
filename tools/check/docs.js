/* Check topic: docs. every file they name exists, and design/design.gen.js is the current copy of docs/design/*.md. */
const fs = require('node:fs'), path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

module.exports = () => {
  if (!require('../docs').fresh()) bad.push('design/design.gen.js is out of date with docs/design/*.md: run node tools/docs.js');
  for (const f of [path.join(root, 'CLAUDE.md'), path.join(root, 'README.md'), ...files(path.join(root, 'docs'), /\.md$/), ...files(path.join(root, '.claude/skills'), /\.md$/)]) {
    if (short(f) === 'docs/decisions.md') continue; // history may name old files
    for (const [, name] of read(f).matchAll(/`((?:design|docs|tools|\.claude)\/[\w./-]+\.(?:js|md|html)|art\/[\w./-]+\.(?:js|py))(?![\w.])/g))
      if (![root, path.join(root, 'docs')].some(d => fs.existsSync(path.join(d, name)))) bad.push(`${short(f)} names ${name}, which does not exist`);
  }
};
