/* All automatic checks of the project: node tools/check.js  (what they mean: docs/quality.md, docs/architecture.md) */
const fs = require('node:fs'), path = require('node:path'), { spawnSync } = require('node:child_process');
const root = path.join(__dirname, '..'), SRC = path.join(root, 'frontend/src'), bad = [];
const read = f => fs.readFileSync(f, 'utf8'), lines = f => read(f).trimEnd().split('\n').length;
const files = (dir, end) => !fs.existsSync(dir) ? [] : fs.readdirSync(dir, { recursive: true }).map(f => path.join(dir, f)).filter(f => end.test(f));
const short = f => path.relative(root, f).replaceAll('\\', '/');

/* 1. Data: no double ids, no links to things that do not exist. */
globalThis.window = globalThis; require('../design/gdd-data.js'); require('../design/story-data.js');
const D = GDD, ids = list => new Set(list.map(x => x.id));
for (const [name, list] of Object.entries({ ...D, features: D.tech.features, galaxies: D.universe.galaxies }))
  if (Array.isArray(list) && list[0]?.id && ids(list).size !== list.length) bad.push(`gdd-data.js: two entries in ${name} have the same id`);
const link = (from, list, id) => ids(list).has(id) || bad.push(`gdd-data.js: ${from} points to "${id}", which does not exist`);
for (const m of D.modules) { link(m.id, D.categories, m.cat); for (const n of Object.values(m.needs)) for (const r in n) link(m.id, D.resources, r); }
for (const f of D.factions) { link(f.id, D.zones, f.zone); for (const s of f.ships) { link(f.id, D.ships, s.like || s.id); for (const r in s.loot) link(f.id + ' ' + s.id, D.resources, r); } }
for (const g of D.universe.galaxies) for (const z of g.zones) link(g.id, D.zones, z);
for (const f of D.tech.features) { link(f.id, D.roadmap, f.milestone); for (const d of f.deps) link(f.id, D.tech.features, d); }
for (const p of D.balance.path) { link('balance.path', D.ships, p.ship); link('balance.path', D.universe.galaxies, p.place); }
for (const s of D.ships) if (!D.balance.path.some(p => p.ship === s.id)) bad.push(`gdd-data.js: ${s.id} is missing in balance.path, so nobody checks its price`);

const PIC = { ship: D.ships, module: D.modules, resource: D.resources }, KIND = ['collect', 'deliver', 'hunt', 'find'];
const T = D.story.threads;
for (const m of D.story.missions) { link('story', T, m.thread); link(m.name, D.universe.galaxies, m.at); link(m.name, D.universe.systems, m.place); if (!m.goal) bad.push('story-data.js: ' + m.name + ' has no goal'); if (m.art && !fs.existsSync(path.join(root, 'assets/sprites', m.art + '.png'))) bad.push('story-data.js: ' + m.name + ' has no picture ' + m.art); if (!KIND.includes(m.kind)) bad.push(`story-data.js: unknown kind "${m.kind}"`); }
for (const c of D.story.contracts) if (!KIND.includes(c.kind)) bad.push(`story-data.js: unknown kind "${c.kind}"`);
for (const s of [...D.story.missions.flatMap(m => [m.ask, m.learn]), ...D.story.contracts.map(c => c.line)]) if (/!/.test(s)) bad.push('story-data.js: no exclamation marks, see 09-world.md: ' + s);
for (const th of T) { if (D.story.missions.filter(m => m.thread === th.id).length < 4) bad.push(`story-data.js: ${th.name} needs at least 4 missions`); if (th.paint) link(th.id, D.looks, th.paint); }
for (const l of D.looks.slice(1)) if (!l.price && !T.some(th => th.paint === l.id)) bad.push(`gdd-data.js: paint ${l.name} can be neither bought nor earned`);
if (ids(D.story.achievements).size !== D.story.achievements.length) bad.push('story-data.js: two achievements have the same id');
for (const a of D.story.achievements) { link(a.id, PIC[a.pic[0]], a.pic[1]); link(a.id, D.story.kinds, a.kind); }
for (const k of D.story.kinds) if (D.story.achievements.filter(a => a.kind === k.id).length > 6) bad.push(`story-data.js: ${k.name} has more than 6 achievements, its side of the honeycomb is full`);

for (const sp of D.species) link(sp.id, D.resources, sp.drop);
for (const b of D.bosses) { link(b.id, [...D.factions, ...D.species], b.of); link(b.id, D.universe.systems, b.at); }
const SYS = D.universe.systems, NEXT = [[1, 0], [1, -1], [0, -1], [-1, 0], [-1, 1], [0, 1]];
for (const g of D.universe.galaxies) { // each galaxy: one black hole, no two systems on one hexagon, all joined by edges
  const mine = SYS.filter(x => x.galaxy === g.id), at = new Map(mine.map(x => [x.hex.join(), x]));
  if (mine.filter(x => x.hole).length !== 1) bad.push(`gdd-data.js: ${g.name} needs exactly one black-hole system`);
  if (at.size !== mine.length) bad.push(`gdd-data.js: two systems of ${g.name} share a hexagon`);
  const seen = new Set([mine[0]?.hex.join()]), todo = [mine[0]];
  while (todo.length) { const [q, r] = todo.pop().hex; for (const [dq, dr] of NEXT) { const k = [q + dq, r + dr].join(); if (at.has(k) && !seen.has(k)) { seen.add(k); todo.push(at.get(k)); } } }
  if (seen.size !== mine.length) bad.push(`gdd-data.js: not every system of ${g.name} can be reached by edge jumps`);
}
for (const x of SYS) { link(x.id, D.universe.galaxies, x.galaxy); link(x.id, D.zones, x.zone); }
for (const x of SYS) if (x.ores?.length !== 2 || new Set(x.ores).size !== 2 || x.ores.some(r => D.resources.find(q => q.id === r)?.src !== 'asteroid') || ![1, 1.5, 2].includes(x.rich))
  bad.push(`gdd-data.js: system ${x.id} needs two different asteroid ores and rich 1, 1.5 or 2`);
for (const r of D.resources) if (r.src === 'asteroid' && !SYS.some(x => x.ores?.includes(r.id))) bad.push(`gdd-data.js: ${r.id} lies in no system`);
for (const q of D.openQuestions) if (q.options?.filter(o => o.rec).length !== 1) bad.push(`gdd-data.js: open question ${q.id} needs exactly one recommended option`);

/* 2. Docs: short, and every file they name exists. */
if (lines(path.join(root, 'CLAUDE.md')) > 100) bad.push('CLAUDE.md is longer than 100 lines');
for (const f of [path.join(root, 'CLAUDE.md'), path.join(root, 'README.md'), ...files(path.join(root, 'docs'), /\.md$/), ...files(path.join(root, '.claude/skills'), /\.md$/)]) {
  if (short(f) === 'docs/decisions.md') continue; // history may name old files
  if (lines(f) > 150) bad.push(`${short(f)} is longer than 150 lines`);
  for (const [, name] of read(f).matchAll(/`((?:design|docs|tools|\.claude)\/[\w./-]+\.(?:js|md|html))(?![\w.])/g))
    if (![root, path.join(root, 'docs')].some(d => fs.existsSync(path.join(d, name)))) bad.push(`${short(f)} names ${name}, which does not exist`);
}

/* 3. Game code: layers, features, size. */
const MAY = { core: ['core'], data: ['data'], ui: ['core', 'ui'], render: ['core', 'data', 'render'], features: ['core', 'data', 'ui', 'render'] };
for (const f of files(SRC, /\.ts$/)) {
  const at = path.relative(SRC, f).replaceAll('\\', '/'), [layer, feature] = at.split('/'), text = read(f), test = /\.test\.ts$/.test(f), no = why => bad.push(`frontend/src/${at}: ${why}`);
  if (lines(f) > 300) no('longer than 300 lines, split it');
  if (!test && /Math\.random\(/.test(text)) no('uses Math.random(), use core/random');
  if (!at.includes('/')) continue;
  if (!MAY[layer]) { no('unknown folder, see docs/architecture.md'); continue; }
  const logic = layer === 'core' || layer === 'data' || layer === 'features' && !/\/(view|index)\.ts$/.test(at);
  if (logic && !test && /\bdocument\./.test(text)) no('logic must not touch the page, move it to view.ts');
  for (const [, to] of text.matchAll(/(?:from|import)\s*\(?\s*['"]([^'"]+)['"]/g)) {
    if (/^(react|react-dom)(\/|$)/.test(to)) no('no React');
    if (/^pixi\.js(\/|$)/.test(to) && layer !== 'render') no('only frontend/src/render may import pixi.js');
    if (!to.startsWith('.')) continue;
    const [l, x] = path.posix.join(path.posix.dirname(at), to).split('/');
    if (layer === 'features' && l === 'features') { if (x !== feature) no(`imports the feature "${x}", use the event bus`); }
    else if (!MAY[layer].includes(l)) no(`${layer} must not import ${l}`);
    else if (logic && layer === 'features' && !test && (l === 'ui' || l === 'render')) no(`logic must not import ${l}, move it to view.ts`);
  }
}
const FEATURES = path.join(SRC, 'features');
for (const name of fs.existsSync(FEATURES) ? fs.readdirSync(FEATURES) : []) {
  const has = files(path.join(FEATURES, name), /\.ts$/);
  if (!has.some(f => path.basename(f) === 'index.ts')) bad.push(`feature ${name} has no index.ts`);
  if (!has.some(f => /\.test\.ts$/.test(f))) bad.push(`feature ${name} has no test`);
  if (!ids(D.tech.features).has(name)) bad.push(`feature ${name} is missing in gdd-data.js → tech.features`);
}

/* 4. Ship rules and the pace of the year. */
for (const script of ['design/ship-rules.test.js', 'tools/balance.js']) {
  const run = spawnSync(process.execPath, [path.join(root, script)], { encoding: 'utf8' });
  if (run.status) bad.push(`${script} failed:\n${(run.stdout + run.stderr).trim().split('\n').slice(-12).join('\n')}`);
}

/* 5. Security (docs/security.md): the guard passes, and on a computer (not GitHub) the pre-commit hook is switched on. */
for (const f of files(path.join(root, '.github/workflows'), /\.ya?ml$/)) for (const [, use] of read(f).matchAll(/uses:\s*([^\s#]+)/g))
  if (!use.startsWith('./') && !/@[0-9a-f]{40}$/.test(use)) bad.push(`${short(f)}: pin ${use} to a full commit hash (docs/security.md)`);
/* The AI team (docs/agents.md): every agent keeps its git hook and its memory, spawns no agents; memories stay short. */
for (const f of files(path.join(root, '.claude/agents'), /\.md$/)) {
  const name = path.basename(f, '.md'), head = read(f).split('\n---')[0], no = why => bad.push(`${short(f)}: ${why}`);
  if (!new RegExp(`^name: ${name}$`, 'm').test(head)) no(`name must be ${name}`);
  if (!/^model: (sonnet|opus|haiku|fable)$/m.test(head)) no('needs a model');
  if (!/^disallowedTools:.*\bAgent\b/m.test(head)) no('must not spawn agents (disallowedTools: Agent)');
  if (!/matcher: Bash\|PowerShell\n\s+hooks:\n\s+- type: command\n\s+command: node "\$CLAUDE_PROJECT_DIR\/tools\/agent-guard\.js" shell/.test(head.replace(/\r/g, ''))) no('lost its shell hook (matcher Bash|PowerShell → tools/agent-guard.js shell)');
  for (const [, script] of head.matchAll(/command: node "\$CLAUDE_PROJECT_DIR\/([^"]+)"/g)) if (!fs.existsSync(path.join(root, script))) no(`its hook runs ${script}, which does not exist (a missing hook lets every call through)`);
  if (/^tools:/m.test(head) && !/^tools:.*\b(Edit|Write)\b/m.test(head) && !head.includes(`agent-guard.js" memory ${name}`)) no('read-only agent must keep its memory-only write hook');
  if (!fs.existsSync(path.join(root, '.claude/agent-memory', name, 'MEMORY.md'))) no(`has no .claude/agent-memory/${name}/MEMORY.md`);
}
for (const f of files(path.join(root, '.claude/agent-memory'), /MEMORY\.md$/)) if (lines(f) > 60) bad.push(`${short(f)} is longer than 60 lines: merge or prune lessons`);
const { verdict } = require('./agent-guard.js');
const SHELL_CASES = { // command → must it be blocked? Every bypass found in a review becomes a line here.
  'git status': 0, 'git diff HEAD': 0, 'git log --oneline -5': 0, 'git -C game status': 0, 'git show HEAD:CLAUDE.md': 0, 'git grep TOKEN': 0,
  'gh run list --limit 5': 0, 'gh run view 1 --log-failed': 0, 'npx wrangler dev': 0, 'node tools/unity.js test': 0, 'cat .env.example': 0, 'rg TOKEN': 0,
  'git commit -m x': 1, 'git push': 1, 'git -c user.name=x commit': 1, 'git --no-pager commit': 1, 'git.exe commit': 1, 'bash -c "git commit"': 1,
  'git pull': 1, 'git add -A': 1, 'git rm x': 1, 'git config core.hooksPath ""': 1, 'git stash': 1, 'git reset --hard': 1,
  'gh api -X PUT repos/x/contents/y': 1, 'gh workflow run deploy.yml': 1, 'gh auth token': 1, 'npx wrangler deploy': 1, 'wrangler d1 execute db --remote --command x': 1,
  'cat .env': 1, 'cat ./.env*': 1, 'Get-Content server/.dev.vars': 1, 'grep -r TOKEN .': 1, 'grep -rn x .': 1,
};
for (const [cmd, blocked] of Object.entries(SHELL_CASES))
  if (!!verdict({ tool_input: { command: cmd } }, 'shell') !== !!blocked) bad.push(`tools/agent-guard.js: "${cmd}" should be ${blocked ? 'blocked' : 'allowed'}`);
const crash = spawnSync(process.execPath, [path.join(root, 'tools/agent-guard.js'), 'shell'], { input: 'not json', encoding: 'utf8' });
if (crash.status !== 2) bad.push('tools/agent-guard.js must block (exit 2) when its input is broken');

const guard = spawnSync(process.execPath, [path.join(root, 'tools/guard.js')], { encoding: 'utf8' });
if (guard.status) bad.push(guard.stderr.trim());
if (!process.env.CI && spawnSync('git', ['config', 'core.hooksPath'], { cwd: root, encoding: 'utf8' }).stdout.trim() !== '.githooks')
  bad.push('the security hook is off: run  git config core.hooksPath .githooks');
console.log(bad.length ? `${bad.length} problem(s):\n- ${bad.join('\n- ')}` : 'All checks passed.');
process.exitCode = bad.length ? 1 : 0;
