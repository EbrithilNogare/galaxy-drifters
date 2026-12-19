/* The gate of the work loop (it replaced the guard agent, 2026-12-10): every machine check on the working tree, before the reviewer.
   node tools/gate.js --snapshot <file>                         before the build: remembers what is already changed (path + content hash)
   node tools/gate.js --may "<glob>,<glob>" [--before <file>]   after the build
   --may     the brief's "May change" (required; "-" = no limit, say why in the commit). A changed file outside it fails.
             Globs: * within a folder, ** across folders, a trailing / = everything below.
   --before  the snapshot: files changed before the task and not touched since are left out (touched again → counted).
   Runs: tools/check.js, tools/guard.js; Unity compile when game/ or data/ changed (skipped where Unity is not installed;
   --full adds Unity's editmode and playmode tests, which GitHub's Unity check runs after every push); tools/balance.js when design/gdd-data.js, tools/ship-rules.js or data/ changed.
   LOOK lists protected files, scenes and prefabs that changed: read their diff yourself; a loosened check needs the
   user's yes (docs/agents.md → Guardrails). Exit 0 = PASS, 3 = LOOK, 1 = FAIL. Judgment is the reviewer's. */
const { execFileSync, spawnSync } = require('node:child_process'), crypto = require('node:crypto'), fs = require('node:fs'), path = require('node:path');
const root = path.join(__dirname, '..');
const PROTECTED = /^(tools\/(check\.js|check\/|guard\.js|agent-guard\.js|gate\.js|ci\.js)|\.githooks\/|\.github\/workflows\/|\.claude\/(settings\.json|agents\/|skills\/)|CLAUDE\.md$|docs\/(agents|quality|security)\.md$)|\.(unity|prefab)$/;

/* `git status --porcelain -z`: "XY path\0"; a rename or copy adds "\0old path" after it. */
function parseStatus(z) {
  const parts = z.split('\0'), out = [];
  for (let i = 0; i < parts.length; i++) {
    if (parts[i].length < 4) continue;
    out.push(parts[i].slice(3));
    if (/^[RC]/.test(parts[i])) i++;
  }
  return out;
}
function glob(g) {
  g = g.trim();
  const body = g.replace(/[.+^${}()|[\]\\]/g, '\\$&').replace(/\*\*\//g, '\u0001').replace(/\*\*/g, '\u0002').replace(/\*/g, '[^/]*')
    .replace(/\u0001/g, '(?:.*/)?').replace(/\u0002/g, '.*');
  return new RegExp('^' + body + (g.endsWith('/') ? '.*' : '') + '$');
}
const hash = f => { const p = path.join(root, f); return fs.existsSync(p) && fs.statSync(p).isFile() ? crypto.createHash('sha1').update(fs.readFileSync(p)).digest('hex') : 'gone'; };
const changedNow = () => parseStatus(execFileSync('git', ['status', '--porcelain', '-z', '-uall'], { cwd: root, encoding: 'utf8' }));

function main() {
  const arg = n => { const i = process.argv.indexOf(n); return i > 0 ? process.argv[i + 1] : undefined; };
  if (arg('--snapshot')) {
    const now = changedNow();
    fs.writeFileSync(arg('--snapshot'), JSON.stringify(Object.fromEntries(now.map(f => [f, hash(f)]))));
    return console.log(`snapshot: ${now.length} file(s) already changed`);
  }
  const mayArg = arg('--may');
  if (!mayArg || !mayArg.trim()) { console.log('Verdict: FAIL\n- --may is required: the brief\'s "May change" globs, or "-" for no limit.'); return process.exitCode = 1; }
  const before = arg('--before') ? JSON.parse(fs.readFileSync(arg('--before'), 'utf8')) : {};
  const all = changedNow(), changed = all.filter(f => before[f] !== hash(f));
  const may = mayArg.trim() === '-' ? null : mayArg.split(',').filter(s => s.trim()).map(glob);
  const fails = [], look = [], ran = [];
  for (const f of changed) {
    if (/(^|\/)\.claude\/agent-memory\//.test(f)) continue;
    if (may && !may.some(r => r.test(f))) fails.push(`${f} — outside the brief's "May change"`);
    if (PROTECTED.test(f)) look.push(f);
  }
  const run = (name, args) => {
    const r = spawnSync(process.execPath, args, { cwd: root, encoding: 'utf8', maxBuffer: 1 << 28 });
    ran.push(`${r.status === 0 ? 'ok  ' : 'FAIL'} ${name}`);
    if (r.status !== 0) fails.push(`${name}:\n    ${`${r.stdout || ''}${r.stderr || ''}`.trim().split('\n').slice(-12).join('\n    ')}`);
    return r.status === 0;
  };
  run('check.js', ['tools/check.js']);
  run('guard.js', ['tools/guard.js']);
  if (changed.some(f => /^(game|data)\//.test(f))) {
    let unity = true;
    try { require('./unity').editor(); } catch { unity = false; }
    if (unity) { if (run('unity compile', ['tools/unity.js', 'compile']) && process.argv.includes('--full')) { run('unity test', ['tools/unity.js', 'test']); run('unity playmode', ['tools/unity.js', 'test', 'playmode']); } } // without --full GitHub's Unity check runs them after the push (decision 2026-12-19)
    else ran.push('skip unity (not installed here: GitHub\'s Unity check proves it after the push)');
  }
  if (changed.some(f => /^(design\/gdd-data\.js$|tools\/ship-rules\.js$|data\/)/.test(f))) run('balance.js', ['tools/balance.js']);

  console.log(ran.join('\n'));
  console.log(`changed: ${changed.length} file(s)${all.length > changed.length ? `, ${all.length - changed.length} left out (changed before the task, untouched)` : ''}`);
  if (look.length) console.log(`LOOK: protected files, scenes or prefabs changed, read the diff (a loosened check needs the user's yes):\n  ${look.join('\n  ')}`);
  if (fails.length) { console.log(`Verdict: FAIL\n- ${fails.join('\n- ')}`); return process.exitCode = 1; }
  console.log(`Verdict: ${look.length ? 'LOOK' : 'PASS'}`);
  process.exitCode = look.length ? 3 : 0;
}
module.exports = { glob, parseStatus };
if (require.main === module) main();
