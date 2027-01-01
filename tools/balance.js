/* Plays the whole game with numbers only and checks the pace. Explained in docs/design/08-progress.md.
 *   node tools/balance.js            the year step by step, then pass or fail
 *   node tools/balance.js --enemies  also who wins against whom
 *   node tools/balance.js --jobs     also what an hour of each kind of work gives at every step, and the Micro in Sol against the AI player
 *   node tools/balance.js --hunt     also what every Hunt contract pays an hour
 *   node tools/balance.js --suggest  also ship prices that would hit the goals
 * Goals and guesses: design/gdd-data.js → balance. */
globalThis.window = globalThis;
require('../design/gdd-data.js'); require('./ship-rules.js');
const D = GDD, S = SHIPS, R = D.shipRules, B = D.balance, A = B.guess;
const value = tier => R.resourceValue[tier], sum = (list, f) => list.reduce((a, x) => a + f(x), 0);
const PLACE = Object.fromEntries(D.universe.galaxies.map(g => [g.id, g]));

/** A ship filled with the biggest modules up to a level, taking the kinds in turn. share = how much of it is filled. */
function fill(id, mark, kinds = ['cargo', 'shield', 'generator'], share = 1) {
  const s = S.SHIP[id], set = S.emptySetup(id), room = s.floors * s.w * s.h * share; let n = 0, used = 0;
  for (let m = mark; m; m--) for (let f = 0; f < s.floors; f++) for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) for (const rot of [false, true]) {
    const part = { id: kinds[n % kinds.length], m, f, x, y, rot };
    if (used < room && S.fits(set, id, part)) { set.inner.push(part); used += S.cellsOf(part).length; n++; }
  }
  set.outer = set.outer.map((_, i) => i < s.outer * share ? { id: 'laser', m: mark } : null);
  set.engine = set.engine.map(() => ({ id: 'thruster', m: mark }));
  return set;
}

/** A built lair as one enemy (data/lairs.json, foes.json): its boss, and its helpers at half their damage, because they die first. */
function lairFight(lair) {
  const foe = id => D.foes.find(f => f.id === id), points = f => (f.hull || S.SHIP[f.class || f.id].hull) + f.shield, boss = foe(lair.boss.foe), ring = lair.spires?.openSeconds ? lair.spires : null, helper = foe(lair.escort?.foe ?? lair.drones?.ship.foe ?? ring?.ship.foe), many = lair.escort?.count ?? lair.drones?.alive ?? ring?.count ?? 0;
  return { name: boss.name, hp: points(boss) + (many && points(helper) * many), dps: boss.dps + (many && helper.dps * many / 2), worth: 0 };
}
/** The bosses of the plan's factions: a built one with its real numbers, another as a ship of its class filled by a guess. */
function bossesIn(place) {
  return D.factions.filter(f => f.stance !== 'pilot' && place.zones.includes(f.zone)).flatMap(f => f.ships.filter(e => e.boss).map(e => {
    const lair = D.lairs.find(l => l.boss.foe === e.id); if (lair) return { ...lairFight(lair), boss: true };
    const id = e.like || e.id, t = S.stats(id, fill(id, 1, ['shield', 'generator'], A.bossFill));
    return { name: f.name + ' ' + e.id, boss: true, hp: (t.hull + t.shield) * place.enemies, dps: t.dps * t.low * A.enemyAim * place.enemies, worth: 0 };
  }));
}
const points = f => (f.hull || S.SHIP[f.class || f.id].hull) + (f.shield || 0) + (f.silk || 0) + (f.gel || 0);
/** What an enemy really does to an ordinary pilot, who steps out of a share (guess.dodge) of its heavy shots (data/foes.json lance, salvo). */
const hurts = f => { const heavy = f.lance || f.salvo; return f.dps * (heavy ? 1 - (1 - heavy.steady) * A.dodge : 1); };
/** The Lode in the wreck of an enemy (data/combat.json lodeBase and lodePerPoint, or the foe's own number). */
const lodeIn = f => f.lode ?? D.combat[0].lodeBase + points(f) * D.combat[0].lodePerPoint;
/** What a kill's salvage is worth: it cannot be sold, it saves the same pieces when modules are bought. */
const worthOf = id => sum(D.loot.find(l => l.id === id)?.drops || [], d => (d.min + d.max) / 2 * value(S.RES[d.resource].tier));
/** The star systems of a galaxy a pilot has reached by an hour of the year plan (its steps of kind "system"); the first one is there from the start. */
const reachedAt = Object.fromEntries(B.year.steps.filter(s => s.kind === 'system').map(s => [s.at, s.h]));
const systemsOf = (place, hour) => { const all = D.universe.systems.filter(q => q.galaxy === place && !q.hole), open = all.filter(q => (reachedAt[q.id] ?? 0) <= hour);
  return open.length ? open : [all.reduce((a, b) => (reachedAt[b.id] ?? 0) < (reachedAt[a.id] ?? 0) ? b : a)]; };
/** The ordinary enemies of one system with how many of each there are (its cast and its lone ones). */
function crewOf(q) {
  const s = D.systems.find(x => x.id === q.id), many = {};
  for (const c of s?.cast || []) if (c.kind === 'crew') many[c.foe || c.class] = (many[c.foe || c.class] || 0) + 1;
  for (const e of s?.encounters || []) many[e.foe || e.class] = (many[e.foe || e.class] || 0) + e.count;
  const groups = new Set((s?.cast || []).filter(c => c.kind === 'crew').map(c => c.home)).size + sum(s?.encounters || [], e => e.count), search = groups / Math.max(1, sum(Object.values(many), n => n));   // one search finds a whole group
  return D.foes.filter(f => many[f.id] && !f.boss).map(f => ({ search, name: f.name, id: f.id, many: many[f.id], antimatter: f.antimatter || 0, hp: points(f), dps: hurts(f), worth: worthOf(f.id), lode: lodeIn(f) }));
}
/** The crews of the systems open by that hour; a galaxy that is not built yet has those of the one before it. */
function crewsIn(place, hour) {
  const found = systemsOf(place, hour).map(crewOf).filter(c => c.length), before = D.universe.galaxies[D.universe.galaxies.findIndex(g => g.id === place) - 1];
  return found.length || !before ? found : crewsIn(before.id, Infinity);
}
/** The enemies Hunt contracts are about. */
const PREY = new Set(D.contracts[0].hunt.prey.flatMap(p => p.foes.map(f => f.foe)));
/** The kills Hunt contracts pay for in an hour: every new table of offers taken. */
const PAID = D.contracts[0].hunt.offers * 60 / D.contracts[0].refreshMinutes * sum(D.contracts[0].hunt.counts, n => n) / D.contracts[0].hunt.counts.length;
/** What an hour of hunting a system's crew gives in the value f of each enemy: the mix that flies there, as often as each kind is there, without those the ship loses to. */
const anHour = (me, crew, hour, f) => { const prey = crew.map(e => fight(me, e)).filter(e => e.win); return prey.length ? sum(prey, e => e.many * f(e)) / sum(prey, e => e.many * (e.seconds - A.findEnemy + A.findGroup * e.search)) * hour : 0; };
/** The ordinary enemies that live in those systems (data/systems.json cast, data/foes.json), each kind once. A galaxy that is not built yet has those of the one before it. */
function foesIn(place, hour) {
  const ids = new Set(systemsOf(place, hour).flatMap(q => (D.systems.find(s => s.id === q.id)?.cast || []).filter(c => c.kind === 'crew').map(c => c.foe || c.class)));
  const found = D.foes.filter(f => ids.has(f.id) && !f.boss).map(f => ({ name: f.name, id: f.id, hp: points(f), dps: hurts(f), worth: worthOf(f.id), lode: lodeIn(f) }));
  const before = D.universe.galaxies[D.universe.galaxies.findIndex(g => g.id === place) - 1];
  return found.length || !before ? found : foesIn(before.id, Infinity);
}
function fight(me, foe) {
  const time = foe.hp / (me.dps * (me.lasts > 30 ? 1 : me.low)), hurt = Math.max(0, (foe.dps - me.regen) * time);
  return { ...foe, time, win: hurt < (me.hull + me.shield) * 0.8, narrowly: hurt < me.hull + me.shield, seconds: A.findEnemy + time + Math.max(0, hurt - me.shield) / me.repair };
}

/** Deliver contracts (data/contracts.json "deliver"): a full hold carried k jumps for pieces x k x rate, then back empty. A jump is one system across at the slowest class's speed (data/systems.json crossSeconds) plus the jump charge
 *  (data/jump.json), twice for the round trip, plus a dock stop at each end. The best route of the data counts, the hold filled up to what the slots take (CARRY). Coins per hour; `at` is also what the --deliver table prints per jumps. */
const SLOWEST = Math.min(...D.ships.map(s => S.standardSpeed(s.id))), CROSS = sum(D.systems, s => s.crossSeconds) / D.systems.length;
const CARRY = D.contracts[0].slots * Math.max(...D.contracts[0].deliver.amounts);   // the contract slots full of the biggest job: the most a run can carry
const deliverAt = (me, pace, hour, jumps, rate = D.contracts[0].deliver.rate) => hour / (2 * (jumps * (SLOWEST * CROSS / pace + D.jump[0].chargeSeconds) + A.dock)) * Math.min(me.cargo, CARRY) * jumps * rate;
const deliverPay = (me, pace, hour) => Math.max(...D.contracts[0].deliver.routes.map(r => deliverAt(me, pace, hour, r.jumps)));
/** Hauls (contracts.json "deliver" → "hauls"): one big job at a time for a ship whose whole grid is Cargo, from a level on; each is offered once per table, so no more of one size an hour than there are tables. Coins per hour of the best one the ship can take. */
const haulPay = (ship, mark, level, speed, hour) => { const room = S.stats(ship, fill(ship, mark, ['cargo'])).cargo * skill('cargo', level), pace = speed * A.straight;
  return Math.max(0, ...D.contracts[0].deliver.hauls.filter(q => level >= q.level && level <= (q.until || Infinity) && room >= q.n).flatMap(q => D.contracts[0].deliver.routes.map(r =>
    Math.min(60 / EXCHANGE.refreshMinutes * hour / 3600, hour / (2 * (r.jumps * (SLOWEST * CROSS / pace + D.jump[0].chargeSeconds) + A.dock))) * q.n * r.jumps * (q.rate ?? D.contracts[0].deliver.rate)))); };

/** What the Collect contracts can take in an hour, in pieces: every table of offers (data/contracts.json, new every refreshMinutes) brought in whole, each offer the mean of `loads` holds of the ship as it is fitted. */
const EXCHANGE = D.contracts[0], collectMost = hold => 60 / EXCHANGE.refreshMinutes * EXCHANGE.offers * sum(EXCHANGE.loads, l => l) / EXCHANGE.loads.length * hold;

/** The skills (data/skills.json) a pilot has by a level, as if the points were spread evenly over the whole tree: a stat's sum times the share of the tree that is learned. */
const TREE = D.skills.length, STEPS = {}; for (const s of D.skills) if (s.stat) STEPS[s.stat] = (STEPS[s.stat] || 0) + s.step;
const skill = (stat, level) => 1 + STEPS[stat] / 100 * Math.min(1, (level - 1) / TREE);
/** What an ordinary enemy of each galaxy can take on average (hull and what covers it), from the real ones that live there (data/systems.json cast, data/foes.json): a kill's XP goes by it. A galaxy without systems yet counts as the one before it. */
const POINTS = {}; { let last = 0; for (const g of D.universe.galaxies) {
  const own = D.systems.filter(s => D.universe.systems.some(u => u.id === s.id && u.galaxy === g.id)).flatMap(s => s.cast || []).filter(c => c.kind === 'crew' && (c.foe || c.class) !== 'midt')
    .map(c => D.foes.find(f => f.id === (c.foe || c.class))).filter(Boolean).map(points);
  POINTS[g.id] = last = own.length ? sum(own, p => p) / own.length : last; } }
/** Pixels from one rock to the next a miner flies in each system (data/orefield.json): the rocks lie thickest in the belt round the station, the rest all over the system; guess.rockGap is the measured way in Sol, in cells (20 px),
 *  and sets the scale for the others. A system without a field yet has the middle one. */
const GAP = {}; { const raw = f => { const size = D.systems.find(s => s.id === f.system).crossSeconds * SLOWEST / 20 / 2 - f.rimGap;
  return Math.sqrt(Math.min(size ** 2 / f.count, f.beltRadius ** 2 / (f.count * f.beltShare))); };
  const sol = raw(D.orefield.find(f => f.system === 'sol')); for (const f of D.orefield) GAP[f.system] = raw(f) / sol * A.rockGap * 20;
  const all = Object.values(GAP).sort((a, b) => a - b); GAP.middle = all[all.length >> 1]; }
const RICH = Object.fromEntries(D.orefield.map(f => [f.system, (f.richMin + f.richMax) / 2]));
/** Coins per hour for every job one ship can do in one place, in the systems open by that hour. */
function jobs(ship, mark, place, level = 1, when = Infinity) {
  const me = S.stats(ship, fill(ship, mark)), k = stat => skill(stat, level), where = PLACE[place], pace = me.speed * k('speed') * A.straight, hour = 3600 * A.busy, C = R.contracts;
  me.cargo *= k('cargo'); me.pickup /= k('pickup-time'); me.dps *= k('damage'); me.shield *= k('shield'); me.hull *= k('hull'); me.regen *= k('recharge');
  // mining: the galaxy's systems with rocks (not its black hole); rich = bigger rocks, so fewer rocks fill the cargo
  const field = systemsOf(place, when).map(q => { const rich = RICH[q.id] ?? q.rich, gap = GAP[q.id] ?? GAP.middle, top = me.speed * k('speed');   // between rocks a pilot flies flat out
    const rocks = me.cargo / (R.loot.asteroid * rich * k('ore')), trips = hour / (rocks * (gap / top + A.look + A.pickup / me.pickup) + 2 * where.stationAway / pace + A.dock);
    const mean = sum(q.ores, r => value(S.RES[r].tier)) / q.ores.length, dear = Math.max(...q.ores.map(r => value(S.RES[r].tier))), asked = collectMost(me.cargo) / (trips * me.cargo);   // what the contracts take of an hour's ore, 1 = all of it
    return { rocks: trips * rocks, asked, mine: k('sell') * trips * me.cargo * mean, best: k('sell') * trips * me.cargo * dear };
  });
  const mine = sum(field, f => f.mine) / field.length, best = Math.max(...field.map(f => f.best)), asked = Math.min(...field.map(f => f.asked)), rocks = sum(field, f => f.rocks) / field.length;
  const deliver = k('pay') * Math.max(deliverPay(me, pace, hour), haulPay(ship, mark, level, me.speed * k('speed'), hour));
  const foes = foesIn(place, when).map(e => fight(me, e)), crews = crewsIn(place, when), most = f => Math.max(0, ...crews.map(c => anHour(me, c, hour, f)));
  const salvage = most(e => k('salvage') * e.worth), wrecks = most(e => e.lode), kills = most(() => 1), hunt = most(e => e.lode + (PREY.has(e.id) ? k('pay') * e.hp * C.hunt * Math.min(1, PAID / Math.max(1, kills)) : 0));
  return { ship, foes, mine, best, salvage, wrecks, deliver, hunt, asked, collect: mine * Math.min(1, asked) * C.collect * k('pay'), rocks, kills, antimatter: most(e => e.antimatter), killXp: most(e => R.xp.enemy + e.hp * R.xp.enemyPerPoint) };
}
/** What the player earns with the best of their ships. fast = a player who only does the best-paid thing. */
function income({ owned, mark, place, level, when }, fast) {
  return owned.map(ship => {
    const j = jobs(ship, mark, place, level, when), contract = Math.max(j.deliver, j.hunt, fast ? j.best * Math.min(1, j.asked) * R.contracts.collect * skill('pay', level) : j.mine * Math.min(1, j.asked / B.day.contract) * R.contracts.collect * skill('pay', level)), plan = fast ? { mine: 0, contract: 1, hunt: 0 } : B.day, day = j.wrecks > 0.7 * j.mine ? plan : { ...plan, mine: plan.mine + plan.hunt, hunt: 0 }, X = R.xp;   // where hunting pays much less than mining, as in the first hours, the time goes into mining (the AI player does that)
    return { ...j, contract, saved: day.hunt * j.salvage, coins: day.mine * j.mine + day.contract * contract + day.hunt * j.wrecks,
      xp: (day.mine + day.contract / 3) * j.rocks * X.ore + day.contract * 60 * A.busy / A.contractMinutes * X.contract + day.hunt * j.killXp };
  }).reduce((a, b) => b.coins > a.coins ? b : a);
}

/** The Lab's upgrades (data/labtuning.json, labgases.json, labmachines.json) in the order their levels come, and what of them a pilot of a level may buy. A normal player puts A.labShare of the income into them as they open. */
const LAB = [...D.labgases.map(g => ({ opens: g.opens, levels: D.labtuning[0].collectorLevels })), ...D.labmachines.map(() => ({ opens: 1, levels: D.labtuning[0].machineLevels }))]
  .flatMap(m => D.labtuning[0].upgrade.lode.slice(0, m.levels - 1).map((lode, i) => ({ lode, level: Math.max(m.opens, D.labtuning[0].upgrade.level[i]) })));
const LAB_ALL = sum(LAB, u => u.lode), labOpen = level => sum(LAB.filter(u => u.level <= level), u => u.lode);

/** What Earth pays for the missions (data/missions.json), each at its hour of the year plan, and the Lode a new pilot starts with. */
const GIFTS = [{ h: 0, lode: D.start?.[0]?.lode ?? 0 }, ...D.missions.map(m => ({ h: B.year.steps.find(s => s.name === m.name)?.h, lode: m.lode || 0 })).filter(g => g.h !== undefined)];
/** trick = somebody found a way to earn this many times more Lode. */
function play(fast, trick = 1) {
  const have = { ...R.start.modules }; let hour = 0, xp = 0, lab = 0, stock = 0, now = { ...B.path[0], owned: [R.start.ship], level: 1, when: 0 };
  const gifts = [...GIFTS];
  const earn = (coins, level = 1) => { // works until the Lode and the level are there
    while (gifts.some(g => g.h <= now.when) && coins > 0) { const g = gifts.splice(gifts.findIndex(x => x.h <= now.when), 1)[0], took = Math.min(coins, g.lode); coins -= took; if (g.lode > took) gifts.push({ h: g.h, lode: g.lode - took }); }
    const g = income(now, fast); let h = coins / g.coins / trick; const early = h;
    const put = Math.min(coins * A.labShare / (1 - A.labShare), Math.max(0, labOpen(now.level) - lab)); lab += put; h += put / g.coins / trick;
    while (S.levelOf(xp + g.xp * h).level < level) h += 0.1;
    hour += h; xp += g.xp * h; stock += g.saved * h; now.level = S.levelOf(xp).level; return h - early;
  };
  const salvage = worth => { // the pieces of destroyed ships the modules ask for: what ordinary hours did not bring is hunted on purpose, with the ship that is best at it
    const g = income(now, fast), most = Math.max(...now.owned.map(s => jobs(s, now.mark, now.place, now.level, now.when).salvage)), short = Math.max(0, worth - stock), h = short && short / most;
    hour += h; xp += g.killXp * h; stock = Math.max(0, stock - worth); return h;
  };
  return B.path.map(step => {
    now.when = step.by;
    const isNew = !now.owned.includes(step.ship), ship = S.SHIP[step.ship], from = hour, rate = income({ ...now, place: step.place }, fast).coins;
    now.place = step.place; let waited = isNew ? earn(ship.price, ship.level) : 0; const bought = hour;
    if (isNew) now.owned = [...now.owned, step.ship];
    const want = { ...step.also }; for (const p of S.partsOf(fill(step.ship, step.mark))) want[S.key(p)] = (want[S.key(p)] || 0) + (step.also?.[S.key(p)] ? 0 : 1);
    let modules = 0, pieces = 0;
    for (const [key, n] of Object.entries(want)) {
      const [id, m] = key.split(':'), more = Math.max(0, n - (have[key] || 0)); have[key] = (have[key] || 0) + more;
      const needs = Object.entries(S.needsOf(id, +m)).map(([r, k]) => ({ ore: S.RES[r].src === 'asteroid', worth: k * value(S.RES[r].tier) }));
      modules += more * (S.modulePrice(id, +m) + sum(needs.filter(x => x.ore), x => x.worth)); pieces += more * sum(needs.filter(x => !x.ore), x => x.worth);
    }
    waited += earn(modules * skill('buy', now.level), S.MARK[step.mark].level); const hunted = salvage(pieces); now.mark = step.mark;
    return { ...step, isNew, from, rate, bought, hour, waited, price: isNew ? ship.price : 0, modules, hunted, lab, level: S.levelOf(xp).level, xp, ...income(now, fast), ship: step.ship, earner: income(now, fast).ship, foes: foesIn(step.place, step.by).map(e => fight(S.stats(step.ship, fill(step.ship, step.mark, ['shield', 'generator'])), e)) };   // fitted to fight
  });
}

const normal = play(false), fast = play(true), bad = [], h = n => n.toFixed(1).padStart(8), c = n => Math.round(n).toLocaleString('en').padStart(12);
const reached = r => r.isNew ? r.bought : r.hour;
console.log('step        place        hour    goal   level  ship price     modules     the Lab     Lode/h  earned with  fast player');
normal.forEach((r, i) => {
  console.log((r.ship + ' M' + r.mark).padEnd(11), r.place.padEnd(7), h(reached(r)), h(r.by), String(r.level).padStart(5), c(r.price), c(r.modules), c(r.lab), c(r.coins), r.earner.padStart(10), h(reached(fast[i])));
  if (process.argv.includes('--enemies')) console.log('   ' + r.foes.map(e => `${e.name}${e.boss ? ' (boss)' : ''}: ${e.win ? 'win' : 'LOSE'} in ${Math.round(e.time)} s`).join(', '));
  if (Math.abs(reached(r) - r.by) > Math.max(0.3, r.by * B.tolerance)) bad.push(`${r.ship} M${r.mark} comes after ${reached(r).toFixed(1)} h, the goal is ${r.by} h`);
  if (!r.foes.some(e => e.narrowly)) bad.push(`${r.ship} M${r.mark} cannot beat any normal enemy in ${r.place}`);
});
if (process.argv.includes('--jobs')) {
  console.log('\nLode an hour of each kind of work (Salvage: what its pieces are worth in modules, they cannot be sold; XP of an hour of kills)\nstep            Mine     Collect     Deliver      Wrecks  +contracts     Salvage   kills   kill XP   hunted for modules');
  for (const r of normal) { const j = jobs(r.ship, r.mark, r.place, r.level, r.by); console.log((r.ship + ' M' + r.mark).padEnd(9), c(j.mine), c(j.collect), c(j.deliver), c(j.wrecks), c(j.hunt), c(j.salvage), j.kills.toFixed(0).padStart(7), c(j.killXp).slice(3), (r.hunted.toFixed(1) + ' h').padStart(12)); }
  const P = require('./playthrough-baseline.json').pace, sol = income({ owned: ['micro'], mark: 1, place: 'milky', level: 4, when: 0 }, false);   // the AI player in Sol
  if (P) console.log(`\nThe Micro in Sol, mining for Collect contracts as the AI player does: ${c(sol.collect).trim()} Lode and ${Math.round(sol.rocks)} rocks an hour; the AI player: ${c(P.lode).trim()} and ${P.rocks}`);
}
/** Hunt contracts (data/contracts.json "hunt"): Lode an hour of jobs of the middle size, flown from home and back, one alone and all the slots on one trip: the jumps (a system across at the slowest class's speed plus the charge), then finding and shooting each one. */
const HUNTER = { milky: 'mids', ember: 'bigs', shroud: 'maxf' };   // who hunts there: the plan's ship of the time, in Shroud the Fighter
const hunts = D.contracts[0].hunt.prey.flatMap(p => { const place = D.starmap.find(s => s.id === p.system).galaxy, ship = HUNTER[place], step = B.path.find(x => x.ship === ship), me = S.stats(ship, fill(ship, step.mark)), counts = D.contracts[0].hunt.counts, n = sum(counts, x => x) / counts.length;
  return p.foes.map(f => { const foe = D.foes.find(x => x.id === f.foe), hp = (foe.hull || S.SHIP[foe.class || foe.id].hull) + (foe.shield || 0) + (foe.silk || 0) + (foe.gel || 0);
    const way = 2 * (p.jumps * (SLOWEST * CROSS / (me.speed * A.straight) + D.jump[0].chargeSeconds) + A.dock), job = p.way + n * f.pay, at = k => 3600 * A.busy * k * job / (way + k * n * (A.findEnemy + hp / me.dps)), j = jobs(ship, step.mark, step.place, step.level || 1);
    return { system: p.system, place, foe: f.foe, ship, jumps: p.jumps, job, alone: at(1), hour: at(D.contracts[0].slots), mine: j.mine, collect: j.collect }; }); });
for (const h of hunts) if (h.hour < h.mine * 0.8) bad.push(`hunts for ${h.foe} in ${h.system} pay ${c(h.hour).trim()} Lode/h, under 80% of mining (${c(h.mine).trim()})`);
{ const best = hunts.filter(h => h.ship === 'maxf').reduce((a, b) => b.hour > a.hour ? b : a); if (best.hour <= Math.max(best.mine, best.collect)) bad.push(`the best hunt contract pays the Max Fighter ${c(best.hour).trim()} Lode/h, less than mining or collecting`); }
const JOB = { Transporter: 'deliver', Speed: 'mine', Fighter: 'hunt' };
for (const s of D.ships.filter(s => JOB[s.role])) { // every ship must be the best of its size at its job
  const step = B.path.find(p => p.ship === s.id), pay = id => jobs(id, step.mark, step.place, s.level)[JOB[s.role]];
  for (const o of D.ships) if (o.size === s.size && o !== s && pay(o.id) >= pay(s.id)) bad.push(`${o.name} earns more than ${s.name} with ${JOB[s.role]}: ${c(pay(o.id)).trim()} against ${c(pay(s.id)).trim()} coins/h`);
}
for (const p of B.path) { const j = jobs(p.ship, p.mark, p.place, p.level || 1); if (j.asked < B.day.contract) bad.push(`${p.ship} M${p.mark}: the Collect contracts take only ${Math.round(j.asked * 100)}% of an hour's ore, the plan spends ${B.day.contract * 100}% of the time on them`); }
for (const s of D.ships.filter(s => s.role === 'Fighter')) { // fighting must be worth it: a fighter earns most with hunt contracts
  const step = B.path.find(p => p.ship === s.id), j = jobs(s.id, step.mark, step.place);
  for (const k of ['mine', 'collect', 'deliver']) if (j[k] >= j.hunt) bad.push(`${s.name} earns more with ${k} than with hunt contracts`);
}
for (const place of D.universe.galaxies) for (const boss of bossesIn(place)) { // hard, but possible
  const beats = (id, m) => fight(S.stats(id, fill(id, m, ['shield', 'generator'])), boss).win, first = B.path.find(p => p.place === place.id);
  if (beats(first.ship, first.mark)) bad.push(`${boss.name} (boss) in ${place.name} is too easy for a ${first.ship} M${first.mark}`);
  if (!D.ships.some(s => beats(s.id, 4))) bad.push(`${boss.name} (boss) in ${place.name} cannot be beaten by any ship`);
}
// The built lairs (data/lairs.json, foes.json): boss, escort (half its damage: it dies first), drones or spinners, or nobody (the Listener). Fought standing, the ships before M2 must lose and some ship must win; how a pilot really fares: LairFightTests.
for (const lair of D.lairs) {
  const all = lairFight(lair), boss = all;
  const against = (id, m) => { const me = S.stats(id, fill(id, m, ['shield', 'generator'])); return fight(lair.storm ? { ...me, regen: 0 } : me, all); };
  if (process.argv.includes('--enemies')) console.log(`${boss.name}: ` + B.path.map(p => [p, against(p.ship, p.mark)]).map(([p, f]) => `${p.ship} M${p.mark} ${f.win ? 'wins' : 'loses'} (${Math.round(f.time)} s)`).join(', '));
  for (const p of B.path) if (p.mark === 1 && against(p.ship, 1).win) bad.push(`${boss.name} is too easy for a ${p.ship} M1`);
  if (!D.ships.some(s => against(s.id, 4).win)) bad.push(`${boss.name} cannot be beaten by any ship`);
}
// The planned bosses (gdd-data.js bosses → fight), against the best ship of the path at the hour the year plan meets them, fought standing, helpers at half their damage. It must take a while, and be lost by a pilot who never
// leaves to let the shield come back, but not by so much that two such pauses would not save them; a later ship of the path wins it standing.
for (const boss of D.bosses.filter(b => b.fight)) {
  const F = boss.fight, helpers = F.helpers || [], hour = B.year.steps.find(s => s.kind === 'boss' && s.name === 'Boss: ' + boss.name)?.h;
  if (hour === undefined) { bad.push(`${boss.name} has no step in the year plan`); continue; }
  const all = { hp: F.hull + (F.own || 0) + (F.heal || 0) + sum(helpers, x => x.count * x.hull), dps: F.dps + sum(helpers, x => (x.atOnce || x.count) * x.dps) / 2, worth: 0 };
  const stand = p => { const me = S.stats(p.ship, fill(p.ship, p.mark, ['shield', 'generator'])), f = fight(me, all); return { ...f, p, lost: Math.max(0, all.dps - me.regen) * f.time / ((me.hull + me.shield) * 0.8) }; };
  const owned = B.path.filter(p => p.by <= hour).map(stand), best = owned.reduce((a, b) => b.lost < a.lost ? b : a), later = B.path.filter(p => p.by > hour).map(stand).find(f => f.win);
  if (process.argv.includes('--enemies')) console.log(`${boss.name} at hour ${hour}: best with ${best.p.ship} M${best.p.mark}, ${Math.round(best.time)} s, takes ${best.lost.toFixed(1)} times what the ship holds; first wins standing: ${later ? `${later.p.ship} M${later.p.mark} (hour ${later.p.by})` : 'nobody'}`);
  if (best.win) bad.push(`${boss.name} is too easy at hour ${hour} for a ${best.p.ship} M${best.p.mark}`);
  if (best.lost > 3) bad.push(`${boss.name} is too hard at hour ${hour}: ${best.lost.toFixed(1)} times what a ${best.p.ship} M${best.p.mark} holds`);
  if (best.time < 30 || best.time > 90) bad.push(`${boss.name} takes ${Math.round(best.time)} s at hour ${hour}, must be 30 to 90`);
  if (!later) bad.push(`${boss.name} is beaten standing by no ship of the path`);
}
// Antimatter (data/foes.json a kill, data/lairs.json a boss, once an hour; the daily reward comes on top) against what the lab's two dearest levels cost.
// What the enemies of an hour of hunting give, as jobs() counts them; bosses in a lair from the first ship that wins them.
const AM = D.labtuning[0].upgrade.antimatter.filter(n => n > 0);
// All bosses of one galaxy once: nobody crosses to another one and back within the hour.
const galaxyOf = id => D.universe.systems.find(q => q.id === id).galaxy, MOST = Math.max(...D.universe.galaxies.map(g => sum(D.lairs.filter(l => !l.bounty && galaxyOf(l.system) === g.id), l => l.antimatter) + sum(D.bosses.filter(b => b.fight && galaxyOf(b.at) === g.id), b => b.fight.antimatter)));
console.log(`\nAntimatter an hour (lab levels ${AM.join(' and ')}; the daily reward, up to ${Math.max(...D.daily[0].amounts)} a day, not counted)\nlevel  ship       a normal hour  only hunting  bosses once   normal hours to ${AM[0]}`);
for (const [level, ship] of [[5, 'mili'], [12, 'mids'], [25, 'max']]) {
  const step = B.path.find(p => p.ship === ship), all = jobs(ship, step.mark, step.place, level, step.by).antimatter;
  const bosses = level < 20 ? 0 : MOST, normal = B.day.hunt * all;
  console.log(`${String(level).padEnd(7)}${S.SHIP[ship].name.padEnd(11)}${String(Math.round(normal)).padStart(9)}${String(Math.round(all)).padStart(14)}${String(bosses).padStart(13)}${(AM[0] / (normal + bosses)).toFixed(1).padStart(14)}`);
  if (AM[0] / (normal + bosses) < 1) bad.push(`at level ${level} the lab's ${AM[0]} Antimatter comes in under an hour of normal play`);
}
const end = normal.at(-1).hour, quick = fast.at(-1).hour, cheat = play(true, 10).at(-1).hour;
console.log(`\nEverything owned after ${end.toFixed(0)} h. A player who only does the best-paid thing: ${quick.toFixed(0)} h.
Somebody who finds a trick for 10 times the Lode: ${cheat.toFixed(0)} h, slowed down by levels.`);
if (quick < end * B.fastest) bad.push(`the fastest way takes ${quick.toFixed(0)} h, it should take at least ${(end * B.fastest).toFixed(0)} h`);
if (cheat < end * B.trick) bad.push(`with a coin trick everything takes only ${cheat.toFixed(0)} h, levels should keep it above ${(end * B.trick).toFixed(0)} h`);

// The year plan (balance.year): every ship step stands in the galaxy of its hour, and no checked phase (one with a gap) goes longer than its gap
// without something new: a ship, the first M2/M3/M4 modules, or a step that is not small.
const Y = B.year;
const phaseAt = hour => Y.phases.findIndex(p => hour <= p.until);
for (const r of normal) if (Y.phases[phaseAt(r.by)]?.place !== r.place) bad.push(`${r.ship} M${r.mark} is planned at ${r.by} h, which is ${Y.phases[phaseAt(r.by)]?.place ?? 'after the year'}, not ${r.place}`);
const events = [];
for (const r of normal) if (r.isNew) events.push({ h: r.bought, what: S.SHIP[r.ship].name + ' bought' });
for (const m of [2, 3, 4]) { const r = normal.find(r => r.mark === m); if (r) events.push({ h: r.hour, what: 'M' + m + ' modules' }); }
for (const st of Y.steps) if (!st.small) events.push({ h: st.h, what: st.name });
events.sort((a, b) => a.h - b.h);
console.log('\nPhase         hours      events  longest gap  limit  between');
Y.phases.forEach((p, i) => {
  if (!p.gap) return;
  const start = Y.phases[i - 1].until, mine = events.filter(e => e.h > start && e.h <= p.until);
  const line = [{ h: start, what: 'phase start' }, ...mine, { h: p.until, what: 'phase end' }]; // the start counts as the last event before the first one
  let worst = { gap: 0 };
  for (let k = 1; k < line.length; k++) if (line[k].h - line[k - 1].h > worst.gap) worst = { gap: line[k].h - line[k - 1].h, from: line[k - 1], to: line[k] };
  console.log(p.name.padEnd(13), `${start}-${p.until}`.padEnd(9), String(mine.length).padStart(6), (worst.gap.toFixed(1) + ' h').padStart(12), (p.gap + ' h').padStart(6), ' ', `${worst.from.what} (${worst.from.h.toFixed(1)}) and ${worst.to.what} (${worst.to.h.toFixed(1)})`);
  if (worst.gap > p.gap) bad.push(`${p.name}: ${worst.gap.toFixed(1)} h without anything new (limit ${p.gap} h), between ${worst.from.what} (${worst.from.h.toFixed(1)} h) and ${worst.to.what} (${worst.to.h.toFixed(1)} h)`);
});
if (process.argv.includes('--suggest')) normal.forEach((r, i) => { if (r.isNew) { const p = normal[i - 1]; console.log(r.ship.padEnd(6), c((r.by - p.by) * r.rate - p.modules)); } });
console.log(bad.length ? 'Problems:\n- ' + bad.join('\n- ') : 'The pace is fine.');
process.exitCode = bad.length ? 1 : 0;
if (process.argv.includes('--hunt')) { console.log('\nHunt contracts: the Lode of a job of the middle size, and the Lode per hour of one alone and of three on one trip:\nsystem     jumps enemy          ship        job     alone     three      mine   collect'); for (const h of hunts) console.log(h.system.padEnd(10), String(h.jumps).padStart(5), h.foe.padEnd(14), h.ship.padEnd(5), c(h.job), c(h.alone), c(h.hour), c(h.mine), c(h.collect)); }
if (process.argv.includes('--deliver')) { // what a Deliver run pays per hour at 1, 4 and 5 jumps, next to the old per-pixel model and the best collect
  console.log(`\nDeliver at rate ${D.contracts[0].deliver.rate} (Lode per piece and jump), Lode per hour:\nship   hold  old-model  collect   1 jump   4 jumps  5 jumps`);
  for (const s of D.ships.filter(s => process.argv.includes('--all') || s.role === 'Transporter')) {
    const step = B.path.find(p => p.ship === s.id), me = S.stats(s.id, fill(s.id, step.mark)), pace = me.speed * A.straight, hour = 3600 * A.busy, way = 2 * PLACE[step.place].stationAway;
    console.log(s.id.padEnd(6), String(me.cargo).padStart(6), c(hour / (way / pace + A.dock) * me.cargo * way / 1e4 * 0.25), c(jobs(s.id, step.mark, step.place).collect), ...[1, 4, 5].map(k => c(deliverAt(me, pace, hour, k))));
  }
}
