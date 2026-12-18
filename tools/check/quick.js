/* Check topic: quick. The checks fast enough for the pre-commit hook (node tools/check.js --fast): mistakes reviewers kept
   finding by hand. Agent memories stay under 60 lines, CLAUDE.md under 100, every other doc and skill under 150; a doc never copies a number that lives in data/ (it names the key). */
const fs = require('node:fs'), path = require('node:path');
const { root, bad, read, lines, files, short } = require('./ctx');

module.exports = () => {
  for (const f of files(path.join(root, '.claude/agent-memory'), /MEMORY\.md$/)) if (lines(f) > 60) bad.push(`${short(f)} is longer than 60 lines: merge or prune lessons`);
  if (lines(path.join(root, 'CLAUDE.md')) > 100) bad.push('CLAUDE.md is longer than 100 lines');
  for (const f of [path.join(root, 'README.md'), ...files(path.join(root, 'docs'), /\.md$/), ...files(path.join(root, '.claude/skills'), /\.md$/)])
    if (short(f) !== 'docs/decisions.md' && lines(f) > 150) bad.push(`${short(f)} is longer than 150 lines`);

  /* Every camelCase key of data/*.json that holds a number (zoomMax, wheelStep…). Plain words (level, tier) are too common in prose to judge. */
  const keys = new Set();
  const walk = v => { if (v && typeof v === 'object') for (const [k, x] of Object.entries(v)) { if (typeof x === 'number' && /[a-z][A-Z]/.test(k) && !Array.isArray(v)) keys.add(k); walk(x); } };
  for (const f of files(path.join(root, 'data'), /\.json$/)) walk(JSON.parse(read(f)));
  if (!keys.size) return;
  const copy = new RegExp(`\\b(${[...keys].join('|')})\\b[\`*"]*\\s*(?:[:=]\\s*)?(-?\\d+(?:\\.\\d+)?)`, 'g');
  for (const f of [path.join(root, 'CLAUDE.md'), ...files(path.join(root, 'docs'), /\.md$/)])
    for (const m of read(f).matchAll(copy)) bad.push(`${short(f)} copies ${m[1]} ${m[2]} from data/: name the key and its file instead, the number goes stale`);
};
