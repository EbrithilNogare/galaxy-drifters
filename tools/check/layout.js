/* Check topic: layout (nothing dead, nothing unknown: docs/quality.md → Not allowed). Every top-level entry is in the CLAUDE.md Files table,
   every npm script is named, Unity's .meta files match their files, no build output in game/, to-do marks with a task id. */
const fs = require('node:fs'), path = require('node:path');
const { root, bad, read, repoFiles } = require('./ctx');

module.exports = () => {
  const all = repoFiles(), claude = read(path.join(root, 'CLAUDE.md'));

  /* 1. The Files table names every top-level entry. Deeper structure has one home: docs/architecture.md. */
  const table = claude.slice(claude.indexOf('\n## Files'), claude.indexOf('\n## Rules'));
  const named = new Set([...table.matchAll(/`([^`]+)`/g)].map(m => m[1].replace(/^\.\//, '').split('/')[0]));
  for (const top of new Set(all.map(f => f.split('/')[0])))
    if (!named.has(top)) bad.push(`${top} is at the top of the repository but not in the CLAUDE.md Files table (name it there, or move it)`);

  for (const row of table.split('\n').filter(l => l.startsWith('| `')))   // and every path the first column names is still there
    for (const [, p] of row.split('|')[1].matchAll(/`([^`*<]+)`/g))
      if (!fs.existsSync(path.join(root, p))) bad.push(`CLAUDE.md Files table names ${p}, which does not exist (delete the row or fix the path)`);

  /* 2. Line endings are fixed for every computer (the Windows PC and the Linux cloud agree). */
  if (!/^\* text=auto eol=lf$/m.test(read(path.join(root, '.gitattributes')))) bad.push('.gitattributes must contain the line "* text=auto eol=lf"');
  // No Git LFS, ever (decisions 2026-12-10): plain git only.
  if (/filter=lfs/.test(read(path.join(root, '.gitattributes')))) bad.push('.gitattributes uses Git LFS (filter=lfs): this project uses plain git only, never LFS');
  if (fs.existsSync(path.join(root, '.lfsconfig'))) bad.push('.lfsconfig exists: this project uses plain git only, never LFS');

  /* 3. Every npm script is named in CLAUDE.md as `npm run <name>`, or run by another script. */
  const scripts = ['package.json', 'server/package.json'].flatMap(p => Object.entries(JSON.parse(read(path.join(root, p))).scripts || {}).map(([name, cmd]) => ({ p, name, cmd })));
  for (const { p, name } of scripts)
    if (!claude.includes(`npm run ${name}`) && !scripts.some(s => s.cmd.includes(`npm run ${name} `) || s.cmd === `npm run ${name}`))
      bad.push(`${p}: script "${name}" is not named in CLAUDE.md (as \`npm run ${name}\`)`);

  /* 4. Unity: no build output in game/; every file and folder under Assets has a .meta, and no .meta is left without its file. */
  for (const f of all.filter(f => f.startsWith('game/')))
    if (f.split('/').some(s => /^(bin|obj)$/i.test(s))) bad.push(`${f}: build output does not belong in game/`);
  const assets = all.filter(f => f.startsWith('game/Assets/')), have = new Set(assets), items = new Set();
  const hidden = p => p.split('/').some(s => s.startsWith('.') || s.endsWith('~'));   // Unity ignores these: no .meta
  for (const f of assets) {
    if (f.endsWith('.meta')) { if (!fs.existsSync(path.join(root, f.slice(0, -5)))) bad.push(`${f}: no file or folder next to this .meta (delete it, or restore the file)`); continue; }
    for (let p = f; p.startsWith('game/Assets/') && p !== 'game/Assets'; p = path.posix.dirname(p)) if (!hidden(p)) items.add(p);
  }
  for (const p of items) if (!have.has(p + '.meta')) bad.push(`${p}: no .meta next to it (Unity writes it: node tools/unity.js compile)`);

  /* 5. A to-do mark in code needs a board task id in brackets. The task itself cannot be checked offline, only the form. */
  const todo = new RegExp('\\bTO' + 'DO\\b(?!\\([a-z0-9][a-z0-9-]*\\))'), code = /\.(js|mjs|cjs|ts|cs|py|jslib|ya?ml|jsonc?|html|css|asmdef|sh)$/;
  for (const f of all.filter(f => code.test(f) && !f.startsWith('game/Packages/') && f !== 'package-lock.json' && !f.endsWith('.meta'))) {
    const buf = fs.readFileSync(path.join(root, f));
    if (buf.length > 4 << 20) continue;
    read(path.join(root, f)).split('\n').forEach((line, i) => { if (todo.test(line)) bad.push(`${f}:${i + 1}: write TO` + 'DO(<board-task-id>), not a bare TO' + 'DO'); });
  }
};
