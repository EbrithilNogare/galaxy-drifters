/* SHIP RULES — pure logic, no drawing. The model of the ship rules that tools/balance.js plays; tested by ship-rules.test.js. The game has the same rules in C# (Features/Fit/Sim/FitRules).
 * Numbers come from gdd-data.js. The rules in words: docs/design/01-ship.md.
 *
 * state = { coins, xp, lost:[shipId], docked, combat, active, owned:[shipId], paints:[lookId], looks:{shipId:lookId},
 *           stock:{'laser:1':n}, setups:{shipId:{inner:[{id,m,f,x,y,rot}], outer:[{id,m}|null], engine:[…]}},
 *           hull, shield, down, energy, cargo:{resourceId:n} }   down = seconds until an emptied shield recharges
 * Setups belong to a ship class, not to one bought ship, so they survive the loss of the ship.
 * Every action returns null when it worked, or a short reason why not.
 */
(function (root) {
  const D = root.GDD, R = D.shipRules;
  const SHIP = Object.fromEntries(D.ships.map(s => [s.id, s]));
  const MODULE = Object.fromEntries(D.modules.map(m => [m.id, m]));
  const MARK = Object.fromEntries(D.marks.map(m => [m.id, m]));
  const RES = Object.fromEntries(D.resources.map(r => [r.id, r]));
  const LOOK = Object.fromEntries(D.paints.map(l => [l.id, l]));
  const key = p => p.id + ':' + p.m;

  /** [w, h] in cells. Only growing modules get bigger. */
  const sizeOf = (id, m) => { const c = MODULE[id].cells; return MODULE[id].grows ? MARK[m].size : c ? [Math.max(...c.map(p => p[0])) + 1, Math.max(...c.map(p => p[1])) + 1] : [1, 1]; };
  /** What a module's output is multiplied by at a mark: the module's own `factors` (one number per mark; the Thruster has them, since thrust is the whole speed), else the mark's grow or mult. */
  const outputFactor = (id, m) => { const own = MODULE[id].factors; return own ? own[Math.min(m, own.length) - 1] : MODULE[id].grows ? MARK[m].grow : MARK[m].mult; };
  const outOf = (id, m) => Object.fromEntries(Object.entries(MODULE[id].out).map(([k, v]) => [k, v * outputFactor(id, m)]));
  const useOf = (id, m) => { const [w, h] = sizeOf(id, m); return MODULE[id].use * (MODULE[id].grows ? w * h : 1); };
  const needsOf = (id, m) => MODULE[id].needs[m] || {};
  const cargoUsed = st => Object.values(st.cargo).reduce((a, n) => a + n, 0);
  const modulePrice = (id, m) => MODULE[id].price * MARK[m].price;
  /** A ship you lost comes back cheaper. */
  const shipPrice = (st, id) => Math.round(SHIP[id].price * (st.lost.includes(id) ? R.lostShare : 1));
  /** Level from all XP ever earned; have / need = progress to the next level. */
  function levelOf(xp) { let level = 1; while (xp >= level * R.xp.perLevel) xp -= level++ * R.xp.perLevel; return { level, have: xp, need: level * R.xp.perLevel }; }
  const tooLow = (st, thing) => levelOf(st.xp).level < (thing.level || 1) ? 'You need level ' + thing.level + '.' : null;

  function emptySetup(shipId) {
    const s = SHIP[shipId];
    return { inner: [], outer: Array(s.outer).fill(null), engine: Array(s.engines).fill(null) };
  }
  const setupOf = (st, shipId) => st.setups[shipId] || (st.setups[shipId] = emptySetup(shipId));
  const partsOf = setup => [...setup.inner, ...setup.outer, ...setup.engine].filter(Boolean);
  const usedIn = (setup, k) => partsOf(setup).filter(p => key(p) === k).length;
  /** Copies not yet used in THIS ship. Other ships using them does not matter. */
  const free = (st, shipId, k) => (st.stock[k] || 0) - usedIn(setupOf(st, shipId), k);

  function cellsOf(p) {
    const own = MODULE[p.id].cells; if (own) return own.map(([x, y]) => p.rot ? [p.x + y, p.y + x] : [p.x + x, p.y + y]);
    let [w, h] = sizeOf(p.id, p.m); if (p.rot) [w, h] = [h, w];
    const out = []; for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) out.push([p.x + x, p.y + y]);
    return out;
  }
  function fits(setup, shipId, p) {
    const s = SHIP[shipId];
    if (p.f < 0 || p.f >= s.floors) return false;
    const taken = new Set(setup.inner.filter(q => q.f === p.f).flatMap(q => cellsOf(q).map(String)));
    return cellsOf(p).every(([x, y]) => x >= 0 && y >= 0 && x < s.w && y < s.h && !taken.has(String([x, y])));
  }

  /** Final numbers of a ship with a setup. level = how fast powered modules run (1 = full speed). */
  function stats(shipId, setup, level = 1) {
    const s = SHIP[shipId], o = {}; let use = 0;
    for (const p of partsOf(setup)) {
      const out = outOf(p.id, p.m); use += useOf(p.id, p.m);
      for (const k in out) o[k] = (o[k] || 0) + out[k];
    }
    const g = k => o[k] || 0;
    const supply = R.corePower.base + R.corePower.perSlot * (s.engines + s.outer) + g('power'), energy = R.coreEnergy + g('energy');
    return {
      supply, use, energy,
      low: use ? Math.max(R.minPower, Math.min(1, supply / use)) : 1,          // speed of modules once the battery is empty
      lasts: use > supply ? energy / (use - supply) : Infinity,                // seconds of combat at full speed
      hull: s.hull, shield: g('shield'), regen: g('regen') * level,
      repair: s.hull * R.hullRepair * (1 + g('repair') / 100),
      speed: g('thrust') / s.mass * level, cargo: s.cargo + g('cargo'),
      dps: g('dps') * level, pickup: 1 + g('pickup') / 100,
      cells: s.floors * s.w * s.h, used: setup.inner.reduce((n, p) => n + cellsOf(p).length, 0),
    };
  }

  /** The class's speed with a standard engine (the first module for an engine slot that gives thrust) at M1 in every engine slot: what code that knows no fitting uses (C#: ShipSpeeds). */
  function standardSpeed(shipId) {
    const engine = D.modules.find(m => m.slot === 'engine' && m.out.thrust > 0);
    return engine ? outOf(engine.id, 1).thrust * SHIP[shipId].engines / SHIP[shipId].mass : 0;
  }

  function newGame() {
    const st = { coins: R.start.coins, xp: 0, lost: [], paints: [D.paints[0].id], docked: true, combat: 0, active: R.start.ship, owned: [R.start.ship], looks: {},
      stock: { ...R.start.modules }, setups: {}, hull: 0, shield: 0, down: 0, energy: 0, cargo: {}, parts: {} };
    const set = setupOf(st, R.start.ship);
    set.inner.push({ id: 'shield', m: 1, f: 0, x: 0, y: 0, rot: false }, { id: 'generator', m: 1, f: 0, x: 0, y: 1, rot: false }, { id: 'cargo', m: 1, f: 0, x: 0, y: 2, rot: false });
    set.outer[0] = { id: 'laser', m: 1 }; set.engine[0] = { id: 'thruster', m: 1 };
    return refill(st);
  }
  function refill(st) { const t = stats(st.active, setupOf(st, st.active)); st.hull = t.hull; st.shield = t.shield; st.energy = t.energy; st.down = 0; return st; }
  /** After a setup change: keep points, never above the new maximum. */
  function clampPoints(st) {
    if (!st.active) return; const t = stats(st.active, setupOf(st, st.active));
    st.hull = Math.min(st.hull, t.hull); st.shield = Math.min(st.shield, t.shield); st.energy = Math.min(st.energy, t.energy);
  }
  const overloaded = (st, shipId, setup) => shipId === st.active && cargoUsed(st) > stats(shipId, setup).cargo;

  /* ---------- fitting: anywhere outside combat, only with a ship you own ---------- */
  function canFit(st, shipId) {
    if (!st.owned.includes(shipId)) return 'Buy this ship first.';
    if (st.combat > 0) return 'Not during combat.';
    if (!st.docked && shipId !== st.active) return 'Your other ships are at the station.';
    return null;
  }
  function place(st, shipId, part, slot) {
    const no = canFit(st, shipId); if (no) return no;
    const d = MODULE[part.id], setup = setupOf(st, shipId);
    if (d.slot !== slot.kind) return { inner: 'This goes inside the ship.', outer: 'Lasers go outside.', engine: 'This goes in an engine slot.' }[d.slot];
    if (!st.stock[key(part)]) return 'You do not own a ' + d.name + ' ' + MARK[part.m].name + ' yet.';
    const next = JSON.parse(JSON.stringify(setup));
    if (slot.kind !== 'inner') next[slot.kind][slot.i] = null;
    if ((st.stock[key(part)] || 0) - usedIn(next, key(part)) < 1) return 'Every ' + d.name + ' ' + MARK[part.m].name + ' you own is already on this ship. Buy another one.';
    if (slot.kind === 'inner') {
      const p = { id: part.id, m: part.m, f: slot.f, x: slot.x, y: slot.y, rot: !!slot.rot };
      if (!fits(next, shipId, p)) return 'Not enough space there.';
      next.inner.push(p);
    } else next[slot.kind][slot.i] = { id: part.id, m: part.m };
    st.setups[shipId] = next; clampPoints(st); return null;
  }
  function remove(st, shipId, slot) {
    const no = canFit(st, shipId); if (no) return no;
    const next = JSON.parse(JSON.stringify(setupOf(st, shipId)));
    if (slot.kind === 'inner') next.inner.splice(slot.i, 1); else next[slot.kind][slot.i] = null;
    if (overloaded(st, shipId, next)) return 'Your cargo would not fit any more.';
    st.setups[shipId] = next; clampPoints(st); return null;
  }

  /* ---------- station: buy, sell, switch ---------- */
  const atStation = st => st.docked ? null : 'Only at a station.';
  function switchShip(st, shipId) {
    const no = atStation(st); if (no) return no;
    if (!st.owned.includes(shipId)) return 'You do not own this ship.';
    if (cargoUsed(st) > stats(shipId, setupOf(st, shipId)).cargo) return 'Your cargo does not fit in this ship.';
    st.active = shipId; refill(st); return null;
  }
  function buyShip(st, shipId) {
    const no = atStation(st); if (no) return no;
    if (st.owned.includes(shipId)) return 'You already own it.';
    if (!st.lost.includes(shipId)) { const low = tooLow(st, SHIP[shipId]); if (low) return low; }
    const price = shipPrice(st, shipId); if (st.coins < price) return 'Not enough coins.';
    st.coins -= price; st.lost = st.lost.filter(x => x !== shipId); st.owned.push(shipId); setupOf(st, shipId);
    if (!st.active) { st.active = shipId; refill(st); }
    return null;
  }
  /** Paints are earned with missions and then work on every ship; one is put on the ship flown, at a station (Features/Paints: paint.set). */
  const lookOf = (st, shipId) => st.looks[shipId] || D.paints[0].id;
  function setLook(st, shipId, look) {
    if (!st.owned.includes(shipId)) return 'Buy this ship first.';
    const no = atStation(st); if (no) return no;
    if (shipId !== st.active) return 'Board this ship to paint it.';
    if (!st.paints.includes(look)) return LOOK[look].price ? 'Buy this paint first.' : 'You earn this paint with a side mission.';
    st.looks[shipId] = look; return null;
  }
  /** Some paints are bought (paints[].price), the others come from side missions. A bought paint is for all ships. */
  function buyLook(st, look) {
    const no = atStation(st); if (no) return no;
    const p = LOOK[look].price; if (!p) return 'This paint is not for sale.';
    if (st.paints.includes(look)) return 'You own this paint.';
    if (st.coins < p) return 'Not enough coins.';
    st.coins -= p; st.paints.push(look); return null;
  }
  function buyModule(st, id, m) {
    const no = atStation(st) || tooLow(st, MARK[m]); if (no) return no;
    if (st.coins < modulePrice(id, m)) return 'Not enough coins.';
    const needs = st.sandbox ? {} : needsOf(id, m); // sandbox = the playable space view, where coins are enough
    const bag = r => RES[r].src === 'salvage' ? (st.parts ||= {}) : st.cargo; // salvage is kept apart from cargo
    for (const r in needs) if ((bag(r)[r] || 0) < needs[r]) return 'You need ' + needs[r] + ' ' + RES[r].name + (RES[r].src === 'salvage' ? '.' : ' in your cargo.');
    for (const r in needs) if (!(bag(r)[r] -= needs[r])) delete bag(r)[r];
    st.coins -= modulePrice(id, m); const k = id + ':' + m; st.stock[k] = (st.stock[k] || 0) + 1; return null;
  }
  const engineCopies = st => Object.entries(st.stock).filter(([k]) => MODULE[k.split(':')[0]].out.thrust > 0).reduce((n, [, c]) => n + c, 0);
  /** Selling is the only thing that takes a module out of setups, and only where too few copies are left. */
  function sellModule(st, id, m) {
    const no = atStation(st); if (no) return no;
    const k = id + ':' + m, left = (st.stock[k] || 0) - 1;
    if (left < 0) return 'You have none to sell.';
    if (MODULE[id].out.thrust > 0 && engineCopies(st) <= 1) return 'Keep your last engine: no engine, no flight.';   // speed comes only from engines: a ship with none could never leave the station
    const next = JSON.parse(JSON.stringify(st.setups));
    for (const ship in next) {
      const s = next[ship]; let extra = usedIn(s, k) - left;
      for (const list of [s.inner, s.outer, s.engine]) for (let i = list.length - 1; i >= 0 && extra > 0; i--) if (list[i] && key(list[i]) === k) {
        if (list === s.inner) list.splice(i, 1); else list[i] = null; extra--;
      }
    }
    if (st.active && overloaded(st, st.active, next[st.active])) return 'Your cargo would not fit any more.';
    st.setups = next; st.stock[k] = left; st.coins += modulePrice(id, m) * R.sellShare; clampPoints(st); return null;
  }

  /** Sell everything, or only one resource. */
  function sellCargo(st, only) {
    const no = atStation(st); if (no) return no;
    for (const r of only ? [only] : Object.keys(st.cargo)) { st.coins += (st.cargo[r] || 0) * R.resourceValue[RES[r].tier]; delete st.cargo[r]; }
    return null;
  }
  function collect(st, r, n) {
    if (st.docked || !st.active) return 'Only in space.';
    if (RES[r].src === 'salvage') { st.parts ||= {}; st.parts[r] = (st.parts[r] || 0) + n; return null; } // salvage takes no cargo space and is never lost
    const room = stats(st.active, setupOf(st, st.active)).cargo - cargoUsed(st); n = Math.min(n, room);
    if (n <= 0) return 'Your cargo is full.';
    st.cargo[r] = (st.cargo[r] || 0) + n; return null;
  }

  /* ---------- flight: damage, repair, loss ---------- */
  function hit(st, dmg) {
    if (!st.active || st.docked) return false;
    st.combat = R.combatSeconds;
    const s = Math.min(st.shield, dmg); st.shield -= s; st.hull -= dmg - s; if (s && st.shield <= 0) st.down = R.shieldPause;
    if (st.hull > 0) return false;
    // Ship and cargo are gone. Coins, modules, looks and the setup stay.
    st.owned = st.owned.filter(x => x !== st.active); st.lost.push(st.active);
    Object.assign(st, { active: null, cargo: {}, hull: 0, shield: 0, energy: 0, combat: 0, docked: true });
    return true;
  }
  /** Modules draw power only in combat. The battery covers what the generators cannot; once empty, modules slow down. */
  function tick(st, dt) {
    if (!st.active) return;
    const set = setupOf(st, st.active), full = stats(st.active, set), fight = Math.min(dt, st.combat), calm = dt - fight;
    const level = fight && full.use > full.supply && st.energy <= 0 ? full.low : 1;
    st.energy = Math.max(0, Math.min(full.energy, st.energy + (full.supply - full.use) * fight + full.supply * calm));
    const off = Math.min(dt, st.down || 0); st.down = (st.down || 0) - off;
    st.shield = Math.min(full.shield, st.shield + full.regen * (level * Math.max(0, fight - off) + calm - Math.max(0, off - fight)));
    st.combat = Math.max(0, st.combat - dt);
    st.hull = Math.min(full.hull, st.hull + full.repair * calm);
  }

  root.SHIPS = { RES, standardSpeed, sizeOf, outOf, useOf, needsOf, cargoUsed, sellCargo, collect, SHIP, MODULE, MARK, LOOK, key, modulePrice, shipPrice, levelOf, emptySetup, setupOf, partsOf, free, cellsOf, fits, stats,
    newGame, canFit, place, remove, switchShip, buyShip, lookOf, setLook, buyLook, buyModule, sellModule, hit, tick };
})(typeof window !== 'undefined' ? window : globalThis);
