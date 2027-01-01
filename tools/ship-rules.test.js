// Run: node tools/ship-rules.test.js
globalThis.window = globalThis;
require('../design/gdd-data.js'); require('./ship-rules.js');
const assert = require('node:assert/strict'), S = globalThis.SHIPS, D = globalThis.GDD;
const rich = () => Object.assign(S.newGame(), { coins: 1e9, xp: 1e9 }); // for tests that are not about prices
const test = (name, fn) => { fn(); console.log('ok  ' + name); };
const inner = (f, x, y, rot) => ({ kind: 'inner', f, x, y, rot });

test('ship sizes match the brief', () => {
  const want = { nano: [1,1,3,1,1], micro: [1,2,3,1,1], mili: [1,3,3,1,2], mids: [2,2,5,4,4], midt: [2,3,6,2,4], max: [2,5,8,4] };
  for (const [id, w] of Object.entries(want)) { const s = S.SHIP[id]; assert.deepEqual([s.floors, s.w, s.h, s.engines, s.outer].slice(0, w.length), w); }
  for (const s of D.ships) { assert.equal(s.engines % s.floors, 0); assert.ok(s.engines / s.floors <= s.w); }
});
test('no engine, no speed: an empty ship has speed 0, one engine of several slots gives its share', () => {
  for (const s of D.ships) assert.equal(S.stats(s.id, S.emptySetup(s.id)).speed, 0, s.id);
  const one = S.emptySetup('mids'); one.engine[0] = { id: 'thruster', m: 1 };
  assert.equal(S.stats('mids', one).speed, 640 / 9.8);   // one of the four slots: a quarter of the 261 of all four
  assert.equal(S.stats('nano', S.newGame().setups.nano).speed, 200);
});
test('thrust grows by its own factors per mark, 1 / 1.2 / 1.4 / 1.7, not by the general mark multiplier', () => {
  assert.deepEqual(S.MODULE.thruster.factors, [1, 1.2, 1.4, 1.7]);
  assert.deepEqual([1, 2, 3, 4].map(m => S.outOf('thruster', m).thrust), [640, 768, 896, 1088]);
  assert.deepEqual([1, 2, 3, 4].map(m => S.outOf('shard', m).dps / S.outOf('shard', 1).dps), [1, 1.5, 2.2, 3.2], 'the other modules keep the general multiplier');
  const f = S.MODULE.thruster.factors; assert.equal(f.length, D.marks.length); assert.equal(f[0], 1); for (let i = 1; i < f.length; i++) assert.ok(f[i] >= f[i - 1]);
});
test('speed of the 11 classes with an engine in every slot (the table FitTests in C# holds too)', () => {
  const top = (id, m) => { const u = S.emptySetup(id); u.engine = u.engine.map(() => ({ id: 'thruster', m })); return S.stats(id, u).speed; };
  const want = { nano: [200, 340], micro: [211.9, 360.3], mili: [225.4, 383.1], mids: [261.2, 444.1], midt: [156.1, 265.4], bigs: [286.6, 487.2], bigt: [136.5, 232.1], max: [238.1, 404.8], maxs: [320, 544], maxf: [263.9, 448.7], maxt: [120, 204] };
  for (const [id, [m1, m4]] of Object.entries(want)) { assert.ok(Math.abs(top(id, 1) - m1) < 0.1, id + ' M1 ' + top(id, 1)); assert.ok(Math.abs(top(id, 4) - m4) < 0.1, id + ' M4 ' + top(id, 4)); }
});
test('the world keeps its size: the slowest class at M1 crosses it in systems.crossSeconds (487.5 s for 975 cells of radius)', () => {
  const slowest = Math.min(...D.ships.map(s => S.standardSpeed(s.id))); assert.equal(slowest, 80);
  assert.equal(slowest / 20 * D.systems.find(s => s.id === 'sol').crossSeconds / 2, 975);
});
test('speed ships are the fastest of their size, bigger ones faster still', () => {
  const top = id => { const u = S.emptySetup(id); u.engine = u.engine.map(() => ({ id: 'thruster', m: 1 })); return S.stats(id, u).speed; };
  assert.ok(top('mids') > top('midt') && top('bigs') > top('bigt') && top('maxs') > top('maxf') && top('maxf') > top('max') && top('max') > top('maxt'));
  assert.ok(top('maxs') > top('bigs') && top('bigs') > top('mids') && top('mids') > top('nano'));
});
test('a ship you buy is no punishment: only the Transporters are slower than the free Nano, and each role gets faster with its size (user, 2027-01-01)', () => {
  const v = id => { const u = S.emptySetup(id); u.engine = u.engine.map(() => ({ id: 'thruster', m: 1 })); return S.stats(id, u).speed; };
  for (const s of D.ships) if (s.role !== 'Transporter') assert.ok(v(s.id) >= v('nano'), s.id);
  assert.ok(v('nano') < v('micro') && v('micro') < v('mili') && v('mili') < v('max') && v('max') < v('maxf'));
  assert.ok(v('maxs') / v('maxt') < 3, 'the fastest is less than three times as fast as the slowest');
});
test('a ship full of shields works, even with no generator', () => {
  const st = rich(); S.buyShip(st, 'midt');
  for (let i = 0; i < 36; i++) S.buyModule(st, 'shield', 1);
  for (let f = 0; f < 2; f++) for (let y = 0; y < 6; y++) for (let x = 0; x < 3; x++) assert.equal(S.place(st, 'midt', { id: 'shield', m: 1 }, inner(f, x, y)), null);
  const t = S.stats('midt', S.setupOf(st, 'midt'));
  assert.equal(t.used, t.cells); assert.equal(t.shield, 1800); assert.ok(t.low > 0); assert.equal(t.speed, 0, 'no engine fitted');
});
test('shield, generator and cargo grow from 1×1 to 2×2; lasers and engines stay 1×1', () => {
  for (const id of ['shield', 'generator', 'cargo']) assert.deepEqual([1, 2, 3, 4].map(m => S.sizeOf(id, m).join('x')), ['1x1', '1x2', '2x2', '2x2']);
  for (const id of ['laser', 'shard', 'thruster']) for (const m of [1, 2, 3, 4]) assert.deepEqual(S.sizeOf(id, m), [1, 1]);
  for (const id of ['shield', 'generator', 'cargo']) for (const m of [2, 3, 4]) { const per = n => { const [w, h] = S.sizeOf(id, n); return Object.values(S.outOf(id, n))[0] / w / h; }; assert.ok(per(m) > per(m - 1)); }
});
test('the Prism Plate has one level, sends a fifth back and a ship carries only one (the shop sells it for each ship)', () => {
  const st = rich(); st.cargo = { teeth: 60 };
  assert.deepEqual(S.outOf('prism', 3), { prism: 0.2 }); assert.equal(S.useOf('prism', 3), 3); assert.equal(S.modulePrice('prism', 3), 250000);
  assert.equal(S.buyModule(st, 'prism', 4), 'This is not sold here.');
  assert.equal(S.buyModule(st, 'prism', 3), null); assert.equal(S.buyModule(st, 'prism', 3), null);
  S.buyShip(st, 'mids');
  assert.equal(S.place(st, 'mids', { id: 'prism', m: 3 }, inner(0, 0, 0)), null);
  assert.equal(S.place(st, 'mids', { id: 'prism', m: 3 }, inner(1, 0, 0)), 'A ship carries only one Prism Plate.');
  st.stock['prism:4'] = 1; assert.equal(S.place(st, 'mids', { id: 'prism', m: 4 }, inner(1, 0, 0)), 'There is no such level.');
  S.buyShip(st, 'mili'); assert.equal(S.place(st, 'mili', { id: 'prism', m: 3 }, inner(0, 0, 0)), null, 'the other ship has its own');
});
test('an M3 module does not fit in the 1-wide Nano', () => {
  const st = S.newGame(); st.stock['shield:3'] = 1; st.setups.nano.inner = [];
  assert.match(S.place(st, 'nano', { id: 'shield', m: 3 }, inner(0, 0, 0)), /space/);
});
test('better modules cost raw resources from the cargo', () => {
  const st = rich(); assert.match(S.buyModule(st, 'thruster', 3), /100 Titanium/);
  st.cargo = { titanium: 120 }; assert.equal(S.buyModule(st, 'thruster', 3), null); assert.deepEqual(st.cargo, { titanium: 20 });
  for (const m of D.modules) for (const n of Object.values(m.needs)) for (const r in n) assert.ok(S.RES[r]);
});
test('loot: 1–3 from small and mid enemies, 10–15 from big ones and bosses, tier 5 only from bosses', () => {
  for (const f of D.factions.filter(f => f.stance !== 'pilot')) for (const s of f.ships) {
    const L = Object.entries(s.loot), sum = i => L.reduce((a, [, v]) => a + v[i], 0); for (const [r] of L) assert.ok(S.RES[r] && (S.RES[r].tier < 5 || s.boss), s.id + ' ' + r);
    const big = s.boss || ['Big', 'Max'].includes(D.ships.find(x => x.id === (s.like || s.id)).size);
    if (D.lairs.some(l => l.boss.foe === s.id)) { assert.ok(sum(0) === sum(1) && sum(0) >= 10 && sum(0) <= 15, s.id + ': a named boss pays the same every time'); continue; }
    assert.ok(L.length); assert.deepEqual([sum(0), sum(1)], big ? [10, 15] : [1, 3], s.id);
  }
});
test('a generator also adds a battery, and an empty battery only slows modules down', () => {
  const st = rich(), none = S.emptySetup('nano'), one = S.emptySetup('nano'); one.inner.push({ id: 'generator', m: 1, f: 0, x: 0, y: 0 });
  assert.ok(S.stats('nano', one).energy > S.stats('nano', none).energy && S.stats('nano', one).supply > S.stats('nano', none).supply);
  S.buyShip(st, 'mili'); for (let i = 0; i < 9; i++) S.buyModule(st, 'shield', 1); S.buyModule(st, 'laser', 1);
  for (let k = 0; k < 9; k++) S.place(st, 'mili', { id: 'shield', m: 1 }, inner(0, k % 3, k / 3 | 0));
  S.place(st, 'mili', { id: 'laser', m: 1 }, { kind: 'outer', i: 0 }); S.switchShip(st, 'mili'); st.docked = false;
  for (let i = 0; i < 40; i++) { S.hit(st, 1); S.tick(st, 5); }
  assert.equal(st.energy, 0); S.hit(st, 300); const a = st.shield; S.tick(st, 1); assert.ok(st.shield > a);
  S.tick(st, 60); assert.ok(st.energy > 0);
});
test('one module serves many ships, but only once per ship', () => {
  const st = rich(); S.buyShip(st, 'micro'); S.buyShip(st, 'mili');
  const laser = { id: 'laser', m: 1 };
  assert.equal(S.place(st, 'micro', laser, { kind: 'outer', i: 0 }), null);
  assert.equal(S.place(st, 'mili', laser, { kind: 'outer', i: 0 }), null);
  assert.match(S.place(st, 'mili', laser, { kind: 'outer', i: 1 }), /already on this ship/);
});
test('modules go only in their own slot, without overlap', () => {
  const st = rich(); S.buyModule(st, 'cargo', 1); S.buyModule(st, 'laser', 1);
  assert.match(S.place(st, 'nano', { id: 'laser', m: 1 }, inner(0, 0, 0)), /outside/);
  assert.match(S.place(st, 'nano', { id: 'cargo', m: 1 }, inner(0, 0, 0)), /space/);
});
test('modules change in open space but not in combat; ships change only at a station', () => {
  const st = rich(); S.buyShip(st, 'micro'); st.docked = false;
  assert.equal(S.remove(st, 'nano', { kind: 'outer', i: 0 }), null);
  assert.match(S.switchShip(st, 'micro'), /station/);
  S.hit(st, 1); assert.match(S.place(st, 'nano', { id: 'laser', m: 1 }, { kind: 'outer', i: 0 }), /combat/);
});
test('shields recharge in combat, 5 s after reaching zero; HP only after combat', () => {
  const st = S.newGame(); st.docked = false; S.hit(st, 100); assert.equal(st.shield, 0); assert.equal(st.hull, 50);
  S.tick(st, 4.9); assert.equal(st.shield, 0); S.hit(st, 1); S.tick(st, 1); assert.ok(st.shield > 0); assert.equal(st.hull, 49);
  S.tick(st, 9); assert.equal(st.hull, 49); S.tick(st, 5); assert.ok(st.hull > 49);
});
test('a lost ship costs ship and cargo; the rebuy has the same setup', () => {
  const st = rich(); S.buyShip(st, 'micro'); S.place(st, 'micro', { id: 'laser', m: 1 }, { kind: 'outer', i: 0 });
  S.switchShip(st, 'micro'); st.cargo = { iron: 200 }; st.docked = false; const coins = st.coins, before = JSON.stringify(st.setups.micro), stock = JSON.stringify(st.stock);
  assert.equal(S.hit(st, 1e4), true);
  assert.deepEqual(st.cargo, {}); assert.equal(st.coins, coins); assert.ok(!st.owned.includes('micro')); assert.equal(JSON.stringify(st.stock), stock);
  assert.equal(S.buyShip(st, 'micro'), null); assert.equal(JSON.stringify(st.setups.micro), before); assert.equal(st.coins, coins - S.SHIP.micro.price * D.shipRules.lostShare);
});
test('ships and better modules need a level, a lost ship does not', () => {
  const st = S.newGame(); st.coins = 1e9; assert.match(S.buyShip(st, 'mids'), /level/); assert.match(S.buyModule(st, 'laser', 2), /level/);
  st.lost.push('mids'); assert.equal(S.buyShip(st, 'mids'), null); assert.deepEqual(st.lost, []);
});
test('the Nano is always free to take again', () => {
  const st = S.newGame(); st.coins = 0; st.docked = false; S.hit(st, 1e4); assert.equal(st.active, null);
  assert.equal(S.buyShip(st, 'nano'), null); assert.equal(st.active, 'nano');
});
test('cargo cannot be lost by swapping a hold or a ship', () => {
  const st = rich(); st.cargo = { iron: 600 }; S.buyShip(st, 'micro');
  assert.match(S.remove(st, 'nano', { kind: 'inner', i: 2 }), /cargo/); assert.match(S.switchShip(st, 'micro'), /cargo/i);
});
test('paints: some are bought for coins, the others only come from side missions', () => {
  const st = rich(), sale = D.paints.find(l => l.price), earned = D.paints.find(l => !l.price && l.id !== 'steel');
  assert.match(S.setLook(st, st.active, sale.id), /Buy this paint/); assert.equal(S.buyLook(st, sale.id), null); assert.equal(S.setLook(st, st.active, sale.id), null);
  assert.match(S.buyLook(st, earned.id), /not for sale/);
});
