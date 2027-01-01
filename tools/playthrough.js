/* The playthrough (docs/testing.md → The playthrough): an AI player plays the built game on the Sim, with no engine and no UI, for N game hours, and this tool compares when it reached each
   milestone with the year plan (design/gdd-data.js → balance.year.steps and balance.path).
     npm run playthrough -- --hours 3 [--skill 0.8] [--seed 1] [--write-baseline]
   The bot is game/Assets/_Game/DevTools/Bot, started through the Sim runner (tools/dotnet.js run playthrough). Output in out/playthrough/: plan.json (what the bot is told of the plan),
   milestones.json (what it did first and when), report.md (the table, also printed). Exit 1 only when the bot crashed or got stuck (30 game minutes with no XP, lode or milestone);
   a slow or fast step is a report, not a failure. A step is "ok" within 25 % of its planned time, "not built" when it has no `check` in the plan (nothing to look for yet).
   tools/playthrough-baseline.json keeps the headline numbers of one run (seed 1, the default options); every run says what differs from it, so a change of the balance shows as a diff. --write-baseline writes it anew.
   The report also counts how often a player meets somebody (DevTools/Scenarios/Runner~/Encounters.cs). */
const fs = require('node:fs'), path = require('node:path'), { spawnSync } = require('node:child_process');
const root = path.join(__dirname, '..'), out = path.join(root, 'out/playthrough'), baseline = path.join(__dirname, 'playthrough-baseline.json');
const TOLERANCE = 0.25, TICKS_PER_HOUR = 30 * 3600;

function options(argv) {
  const o = { hours: 3, skill: 0.8, seed: 1 };
  let write = false;
  for (let i = 0; i < argv.length; i++) {
    if (argv[i] === '--write-baseline') { write = true; continue; }
    const key = argv[i].replace(/^--/, '');
    if (!argv[i].startsWith('--') || !(key in o) || i + 1 >= argv.length || !(Number(argv[i + 1]) > 0)) return { error: `usage: npm run playthrough -- --hours N [--skill 0.8] [--seed 1] [--write-baseline]  (bad: ${argv[i]} ${argv[i + 1] ?? ''})` };
    o[key] = Number(argv[++i]);
  }
  if (o.skill > 1 || o.hours > 400) return { error: '--skill must be above 0 and at most 1, --hours at most 400' };
  return write ? { ...o, write } : o;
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
    const m = ms.get(`kill:${check.kill}`);   // a ship class of data/foes.json
    return { m, note: m ? m.note : ms.has(`fight:${check.kill}`) ? 'fought: ' + ms.get(`fight:${check.kill}`).note : 'no fight started: the ship was never strong enough' };
  }
  if (check.level) return { m: check.level <= 1 ? { tick: 0, note: '' } : ms.get(`level:${check.level}`) };
  return { m: undefined, unknown: true, note: 'check not understood by tools/playthrough.js' };
}

/* The table of the plan's steps; `reached` (when given) gets the time of each step the bot reached, for the baseline. */
function table(GDD, doc, ctx, reached = {}) {
  const ms = new Map(doc.milestones.map(m => [m.key, m])), rows = [];
  const add = (name, plan, found, note, hasCheck, unknown) => {
    const bot = found ? found.tick / TICKS_PER_HOUR : null;
    if (bot !== null) reached[name] = hms(bot);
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

/* How often the player meets somebody (one meeting: a pilot or foe comes onto the screen). */
function encounters(doc) {
  if (!doc.encounters?.length) return [];
  const head = ['System', 'Where', 'Meetings a minute', 'of them foes', 'Ships on screen', 'Minutes watched'];
  const rows = doc.encounters.map(e => [e.system, e.where, e.ships.toFixed(2), e.foes.toFixed(2), e.onScreen.toFixed(1), e.minutes.toFixed(0)]);
  return ['## Meetings', '', ...[head, head.map(() => '---'), ...rows].map(c => `| ${c.join(' | ')} |`), ''];
}

/* The numbers a run is compared by: the plan's steps reached, the first jumps, Mark 2 modules and studies, and where the bot ended. */
function headline(o, doc, reached) {
  const all = { ...reached };
  for (const m of doc.milestones) if (/^(jump|research):|^module:[^:]+:2$/.test(m.key)) all[m.key] = hms(m.tick / TICKS_PER_HOUR);
  const e = doc.end, hours = doc.ticks / TICKS_PER_HOUR;
  return { hours: o.hours, skill: o.skill, seed: o.seed, reached: all, pace: { lode: Math.round(paidIn(e.time) / hours), rocks: Math.round(e.time.rocks / hours) },   // an hour; tools/balance.js --jobs compares with it
    end: { level: e.level, ship: e.ship, owned: e.owned.join(' '), lode: e.lode, contracts: e.contractsDone, fights: e.fights, shipsLost: e.shipsLost } };
}

const seconds = t => t.split(':').reduce((n, part) => n * 60 + Number(part), 0);

/* What differs between the baseline and this run, one line each. Both are the same game up to the shorter run, so only that much is compared (the end numbers only when both ran as long). */
function diff(base, now) {
  if (base.skill !== now.skill || base.seed !== now.seed) return [`Not compared: the baseline is skill ${base.skill}, seed ${base.seed}.`];
  const limit = Math.min(base.hours, now.hours) * 3600, lines = [];
  const within = (run, key) => key in run.reached && seconds(run.reached[key]) <= limit ? run.reached[key] : 'not reached';
  for (const key of new Set([...Object.keys(base.reached), ...Object.keys(now.reached)])) {
    const was = within(base, key), is = within(now, key);
    if (was !== is) lines.push(`- ${key}: ${was} -> ${is}`);
  }
  if (base.hours === now.hours) for (const key of Object.keys(now.end)) if (base.end[key] !== now.end[key]) lines.push(`- at the end, ${key}: ${base.end[key]} -> ${now.end[key]}`);
  return lines.length ? lines : [`The same as the baseline over the first ${limit / 3600} game hours.`];
}

const paidIn = t => t.market + t.contracts + t.missions + t.wrecks;
/* Where the hours went, and the numbers the plan only guesses (tools/balance.js → jobs): seconds a rock, pieces and Lode an hour. */
function timeSpent(doc) {
  const t = doc.end.time;
  if (!t) return [];
  const hours = doc.ticks / TICKS_PER_HOUR, all = Object.values(t.ticks).reduce((a, b) => a + b, 0) || 1, paid = paidIn(t);
  const share = Object.entries(t.ticks).filter(([, n]) => n > 0).sort((a, b) => b[1] - a[1]).map(([k, n]) => `${k} ${Math.round(n / all * 100)} %`).join(', ');
  return ['## Where the time went', '', `${share}.`, '',
    `Ore: ${t.rocks} rocks, ${t.pieces} pieces, ${Math.round(t.pieces / hours)} pieces an hour, ${(t.ticks.mining / 30 / Math.max(1, t.rocks)).toFixed(1)} s of mining a rock, ${t.gap.toFixed(0)} cells to the next one.`,
    `Lode: ${Math.round(paid / hours)} an hour (market ${Math.round(t.market)}, contracts ${Math.round(t.contracts)}, missions ${Math.round(t.missions)}, wrecks ${Math.round(t.wrecks)}).`, ''];
}

function report(o, doc, tableText) {
  const e = doc.end, minutes = t => (t / TICKS_PER_HOUR * 60).toFixed(0);
  const lines = [`# Playthrough: ${o.hours} game hours, skill ${o.skill}, seed ${o.seed}`, '',
    'The bot clicks without reading or hesitating: its times are a floor, not a human\'s.', '',
    `Played ${(doc.ticks / TICKS_PER_HOUR).toFixed(2)} game hours in ${doc.wallSeconds.toFixed(1)} s of computer time.${doc.stuck ? ' **STUCK: ' + doc.stuckNote + '**' : ''}`,
    `At the end: level ${e.level} (${e.xp} XP), flying the ${e.ship}, owning ${e.owned.join(', ')}, ${e.lode} lode, ${e.contractsDone} contracts done, ${e.fights} fight(s), ${e.shipsLost} ship(s) lost.`, '', tableText, '',
    ...timeSpent(doc), ...encounters(doc), '## Everything that happened first', ''];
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
  const ctx = { gases: read('labgases.json') };
  const reached = {};
  let text = report(o, doc, table(GDD, doc, ctx, reached));
  const now = headline(o, doc, reached);
  if (o.write && !doc.stuck) fs.writeFileSync(baseline, JSON.stringify(now, null, 2) + '\n');
  const against = o.write ? [doc.stuck ? 'Not written: the bot got stuck.' : 'Written anew from this run.'] : fs.existsSync(baseline) ? diff(JSON.parse(fs.readFileSync(baseline, 'utf8')), now) : ['No baseline yet: run with --write-baseline.'];
  text += `\n## Against the baseline (tools/playthrough-baseline.json)\n\n${against.join('\n')}\n`;
  fs.writeFileSync(path.join(out, 'report.md'), text);
  process.stdout.write('\n' + text);
  return doc.stuck || run.status ? 1 : 0;
}

module.exports = { options, planFor, table, headline, diff, hm };
if (require.main === module) process.exitCode = main();
