/* The playthrough (docs/testing.md → The playthrough): an AI player plays the built game on the Sim, with no engine and no UI, for N game hours, and this tool compares when it reached each
   milestone with the year plan (design/gdd-data.js → balance.year.steps and balance.path).
     npm run playthrough -- --hours 3 [--skill 0.8] [--seed 1]
   The bot is game/Assets/_Game/DevTools/Bot, started through the Sim runner (tools/dotnet.js run playthrough). Output in out/playthrough/: plan.json (what the bot is told of the plan),
   milestones.json (what it did first and when), report.md (the table, also printed). Exit 1 only when the bot crashed or got stuck (30 game minutes with no XP, lode or milestone);
   a slow or fast step is a report, not a failure. A step is "ok" within 25 % of its planned time, "not built" when it has no `check` in the plan (nothing to look for yet). */
const fs = require('node:fs'), path = require('node:path'), { spawnSync } = require('node:child_process');
const root = path.join(__dirname, '..'), out = path.join(root, 'out/playthrough');
const TOLERANCE = 0.25, TICKS_PER_HOUR = 30 * 3600;

function options(argv) {
  const o = { hours: 3, skill: 0.8, seed: 1 };
  for (let i = 0; i < argv.length; i++) {
    const key = argv[i].replace(/^--/, '');
    if (!argv[i].startsWith('--') || !(key in o) || i + 1 >= argv.length || !(Number(argv[i + 1]) > 0)) return { error: `usage: npm run playthrough -- --hours N [--skill 0.8] [--seed 1]  (bad: ${argv[i]} ${argv[i + 1] ?? ''})` };
    o[key] = Number(argv[++i]);
  }
  if (o.skill > 1 || o.hours > 400) return { error: '--skill must be above 0 and at most 1, --hours at most 400' };
  return o;
}

const hm = h => { const m = Math.round(h * 60); return `${Math.floor(m / 60)}:${String(m % 60).padStart(2, '0')}`; };
const hms = h => { const s = Math.round(h * 3600); return `${Math.floor(s / 3600)}:${String(Math.floor(s / 60) % 60).padStart(2, '0')}:${String(s % 60).padStart(2, '0')}`; };

/* What the bot is told: the ships in the order of the path and the lab's collector steps, each by its planned hour (the ships first on a tie), and the cargo amounts the plan looks for. */
function planFor(GDD) {
  const wants = [], seen = new Set();
  for (const p of GDD.balance.path) if (p.by > 0 && !seen.has(p.ship)) { seen.add(p.ship); wants.push({ kind: 'ship', ship: p.ship, by: p.by }); }
  const steps = GDD.balance.year.steps;
  for (const s of steps) if (s.check?.lab === 'collectors') wants.push({ kind: 'collectors', level: s.check.level, by: s.h });
  wants.sort((a, b) => a.by - b.by);
  const watch = steps.filter(s => s.check?.has).map(s => ({ res: s.check.has, n: s.check.n ?? 1 }));
  return { wants, watch };
}

/* Which milestone(s) a step's check looks for: { key, note } of the one reached, or null. */
function find(ms, keys) {
  const hits = keys.map(k => ms.get(k)).filter(Boolean);
  return hits.length ? hits.reduce((a, b) => (a.tick <= b.tick ? a : b)) : undefined;
}

function evaluate(check, ms, ctx) {
  if (check.has) return { m: ms.get(`has:${check.has}:${check.n ?? 1}`) };
  if (check.sold) return { m: ms.get(`sold:${check.sold}`) };
  if (check.bought) return { m: check.bought === 'any' ? ms.get('module:any') : find(ms, [...ms.keys()].filter(k => k.startsWith(`module:${check.bought}:`))) };
  if (check.lab === 'job') return { m: ms.get('lab:job') };
  if (check.lab === 'collectors') {
    const per = ctx.gases.map(g => { const m = ms.get(`lab:${g.id}:${check.level}`); return `${g.symbol} ${m ? hm(m.tick / TICKS_PER_HOUR) : g.opens > 1 && !ms.has(`level:${g.opens}`) ? `closed (opens at level ${g.opens})` : 'not yet'}`; });
    if (!check.gases) return { m: ms.get(`lab:collectors:${check.level}`), note: per.join(', ') };
    const got = check.gases.map(g => ms.get(`lab:${g}:${check.level}`));   // only these gases: the step is done when the last of them reaches the level
    return { m: got.every(Boolean) ? got.reduce((a, b) => (b.tick > a.tick ? b : a)) : undefined, note: per.join(', ') };
  }
  if (check.mission) return { m: ms.get(`mission:${check.mission}`) };
  if (check.contracts) return { m: ms.get(`contracts:${check.contracts}`) };
  if (check.kill) {
    const kinds = check.kill === 'crew' ? ctx.crews : [check.kill];   // "crew" is the Mining crew: the crew ships that are not friendly (data/crews.json)
    const m = find(ms, kinds.map(k => `kill:${k}`));
    return { m, note: m ? m.note : ms.has('fight:first') ? 'fought: ' + ms.get('fight:first').note : 'no fight started: the ship was never strong enough' };
  }
  if (check.level) return { m: check.level <= 1 ? { tick: 0, note: '' } : ms.get(`level:${check.level}`) };
  return { m: undefined, unknown: true, note: 'check not understood by tools/playthrough.js' };
}

function table(GDD, doc, ctx) {
  const ms = new Map(doc.milestones.map(m => [m.key, m])), rows = [];
  const add = (name, plan, found, note, hasCheck, unknown) => {
    const bot = found ? found.tick / TICKS_PER_HOUR : null;
    let verdict, ratio = '';
    if (!hasCheck) verdict = 'not built';
    else if (unknown) verdict = 'check not understood';
    else if (bot === null) verdict = 'missed in the hours run';
    else if (plan <= 0) verdict = 'ok';
    else { const r = bot / plan; ratio = r.toFixed(2); verdict = r > 1 + TOLERANCE ? 'slow' : r < 1 - TOLERANCE ? 'fast' : 'ok'; }
    rows.push({ plan, cells: [name, hm(plan), bot === null ? '-' : hms(bot), ratio || '-', verdict, note || ''] });
  };
  const seen = new Set();
  for (const p of GDD.balance.path) {
    if (p.by <= 0 || p.by > doc.hours || seen.has(p.ship)) continue;
    seen.add(p.ship);
    add(`Ship: ${p.ship}`, p.by, ms.get(`ship:${p.ship}`), '', true);
  }
  for (const s of GDD.balance.year.steps) {
    if (s.h > doc.hours) continue;
    const r = s.check ? evaluate(s.check, ms, ctx) : {};
    add(s.name, s.h, r.m, r.note, !!s.check, r.unknown);
  }
  rows.sort((a, b) => a.plan - b.plan);
  const head = ['Step', 'Plan', 'Bot', 'Bot ÷ plan', 'Verdict', 'Note'];
  return [head, head.map(() => '---'), ...rows.map(r => r.cells)].map(c => `| ${c.join(' | ')} |`).join('\n');
}

function report(o, doc, tableText) {
  const e = doc.end, minutes = t => (t / TICKS_PER_HOUR * 60).toFixed(0);
  const lines = [`# Playthrough: ${o.hours} game hours, skill ${o.skill}, seed ${o.seed}`, '',
    'The bot clicks without reading or hesitating: its times are a floor, not a human\'s.', '',
    `Played ${(doc.ticks / TICKS_PER_HOUR).toFixed(2)} game hours in ${doc.wallSeconds.toFixed(1)} s of computer time.${doc.stuck ? ' **STUCK: ' + doc.stuckNote + '**' : ''}`,
    `At the end: level ${e.level} (${e.xp} XP), flying the ${e.ship}, owning ${e.owned.join(', ')}, ${e.lode} lode, ${e.contractsDone} contracts done, ${e.fights} fight(s), ${e.shipsLost} ship(s) lost.`, '', tableText, '',
    '## Everything that happened first', ''];
  const shown = doc.milestones.filter(m => !/^contracts:/.test(m.key) || [1, 10, 25, 50, 100, 200].includes(+m.key.split(':')[1]));
  for (const m of shown) lines.push(`- ${hms(m.tick / TICKS_PER_HOUR)} (${minutes(m.tick)} min) \`${m.key}\` ${m.note}`);
  return lines.join('\n') + '\n';
}

function main() {
  const o = options(process.argv.slice(2));
  if (o.error) { console.error(o.error); return 2; }
  globalThis.window = globalThis;
  require('../design/gdd-data.js');
  fs.mkdirSync(out, { recursive: true });
  fs.rmSync(path.join(out, 'milestones.json'), { force: true });
  fs.writeFileSync(path.join(out, 'plan.json'), JSON.stringify(planFor(GDD)) + '\n');
  const run = spawnSync(process.execPath, [path.join(__dirname, 'dotnet.js'), 'run', 'playthrough', '--hours', String(o.hours), '--skill', String(o.skill), '--seed', String(o.seed),
    '--plan', 'out/playthrough/plan.json', '--out', 'out/playthrough'], { cwd: root, stdio: 'inherit' });
  if (!fs.existsSync(path.join(out, 'milestones.json'))) { console.error('the playthrough crashed: no milestones.json was written'); return run.status || 1; }
  const doc = JSON.parse(fs.readFileSync(path.join(out, 'milestones.json'), 'utf8'));
  const read = f => JSON.parse(fs.readFileSync(path.join(root, 'data', f), 'utf8'));
  const ctx = { gases: read('labgases.json'), crews: read('crews.json').filter(c => !c.friendly).map(c => c.id) };
  const text = report(o, doc, table(GDD, doc, ctx));
  fs.writeFileSync(path.join(out, 'report.md'), text);
  process.stdout.write('\n' + text);
  return doc.stuck || run.status ? 1 : 0;
}

module.exports = { options, planFor, table, hm };
if (require.main === module) process.exitCode = main();
