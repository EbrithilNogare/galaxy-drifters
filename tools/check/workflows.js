/* Check topic: GitHub workflows. Every one starts with a comment saying why it exists and when it runs;
   every action is pinned to a full commit hash (docs/security.md). */
const path = require('node:path');
const { root, bad, read, files, short } = require('./ctx');

module.exports = () => {
  for (const f of files(path.join(root, '.github/workflows'), /\.ya?ml$/)) {
    const text = read(f);
    if (!/^#\s*\S.{20,}/.test(text)) bad.push(`${short(f)}: the first line must be a comment saying why this workflow exists and when it runs`);
    for (const [, use] of text.matchAll(/uses:\s*([^\s#]+)/g))
      if (!use.startsWith('./') && !/@[0-9a-f]{40}$/.test(use)) bad.push(`${short(f)}: pin ${use} to a full commit hash (docs/security.md)`);
  }
};
