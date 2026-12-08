/* SHIP INTERIORS — one cutaway picture per floor. Needs gdd-data.js and ship-sprites.js.
 * The module grid always has the same plain tile. Everything around it (cockpit, machinery, cabins, pods) is decoration.
 * Grid sizes come from GDD.ships, so a changed grid redraws itself. 1 grid cell = 16×16 px, same pixel size as the ships outside. */
(function (root) {
  const { Ship, palette, paintInto } = root.SPRITES, CELL = 16;

  /* ---------- hull shapes ----------
   * Points are [distance from centre line, y], drawn on the left and mirrored. g = half grid width, T / B = grid top / bottom, E = hull end.
   * body: hull across the centre · pod: closed room beside it · fin: solid part, no room · bar: [inner, outer, y, height] strut. Order = drawing order. */
  const HULLS = {
    nano: { nose: 34, half: 34, parts: (g, T, B, E) => [{ bar: [g + 8, g + 14, T + 10, 5] }, { bar: [g + 8, g + 14, B - 12, 5] }, { pod: [[g + 14, T], [g + 21, T], [g + 24, T + 4], [g + 24, B + 2], [g + 21, B + 6], [g + 14, B + 6], [g + 12, B + 2], [g + 12, T + 4]] }, { body: [[7, 3], [14, 9], [g + 10, T - 10], [g + 10, B + 12], [g + 5, E]] }] },
    micro: { nose: 34, half: 48, parts: (g, T, B, E) => [{ fin: [[46, 4], [40, 4], [40, 14], [36, 20], [36, 30], [46, 30], [48, 22], [48, 10]], g: 'M' }, { bar: [37, 45, 26, 22] }, { pod: [[26, T + 12], [42, T + 12], [46, T + 16], [46, B + 4], [42, B + 8], [26, B + 8]] }, { body: [[16, 4], [24, 11], [g + 14, T - 8], [g + 14, B + 14], [g + 6, E]] }] },
    mili: { nose: 36, half: 66, parts: (g, T, B, E) => [{ bar: [30, 46, T + 8, 8] }, { bar: [30, 46, B - 14, 8] }, { pod: [[46, T - 14], [56, T - 14], [63, T - 6], [63, B + 6], [56, B + 14], [46, B + 14], [41, B + 6], [41, T - 6]] }, { body: [[14, 3], [22, 12], [g + 12, T - 4], [g + 12, B + 12], [g + 3, E]] }] },
    mids: { nose: 50, half: 66, parts: (g, T, B, E) => [{ fin: [[58, B - 34], [65, B - 14], [65, B + 18], [58, B + 10]], g: 'B' }, { bar: [22, 40, T + 24, 8] }, { bar: [22, 40, B - 16, 8] }, { pod: [[45, T - 6], [49, T - 6], [60, T + 22], [60, B + 10], [56, B + 16], [40, B + 16], [36, B + 10], [36, T + 14]] }, { body: [[2, 1], [6, 12], [15, T - 16], [g + 11, T + 4], [g + 11, B + 10], [g + 4, E]] }] },
    midt: { nose: 48, half: 72, parts: (g, T, B, E) => [{ bar: [30, 52, T + 14, 7] }, { bar: [30, 52, B - 12, 7] }, { pod: [[46, T - 12], [64, T - 12], [67, T - 8], [67, T + 30], [64, T + 34], [46, T + 34]] }, { pod: [[46, B - 46], [60, B - 46], [68, B - 38], [68, B + 14], [60, B + 22], [46, B + 22]] }, { body: [[g + 8, T - 14], [g + 14, T - 8], [g + 14, B + 16], [g + 4, E]] }, { body: [[18, 3], [32, 13], [39, 30], [39, 36], [33, T - 6]], open: true }] },
    bigs: { nose: 66, half: 92, parts: (g, T, B, E) => [{ pod: [[26, T - 4], [60, T + 40], [84, T + 30], [84, B + 6], [26, B + 10]] }, { fin: [[84, T - 4], [91, T + 18], [91, B + 4], [84, B + 12]], g: 'B' }, { pod: [[50, T + 50], [64, T + 50], [71, T + 58], [71, B + 12], [64, B + 18], [50, B + 18], [44, B + 12], [44, T + 58]] }, { body: [[2, 1], [7, 14], [17, T - 22], [g + 11, T], [g + 13, B + 10], [g + 7, E]] }] },
    bigt: { nose: 50, half: 78, parts: (g, T, B, E) => [{ pod: [[44, T], [70, T], [76, T + 6], [76, T + 52], [70, T + 58], [44, T + 58]] }, { pod: [[44, B - 58], [70, B - 58], [76, B - 52], [76, B + 2], [70, B + 8], [44, B + 8]] }, { body: [[26, 3], [44, 14], [g + 24, T - 10], [g + 24, B + 12], [g + 10, E]] }] },
    max: { nose: 56, half: 106, parts: (g, T, B, E) => [{ bar: [52, 72, T + 26, 14] }, { bar: [52, 72, B - 34, 14] }, { pod: [[74, T - 6], [98, T - 6], [104, T], [104, B - 8], [98, B - 2], [74, B - 2], [68, B - 8], [68, T]] }, { body: [[26, 3], [36, 12], [38, T - 24], [g + 20, T - 8], [g + 20, B + 10], [g + 4, E]] }] },
    maxs: { nose: 76, half: 92, parts: (g, T, B, E) => [{ bar: [42, 60, T + 20, 10] }, { bar: [42, 60, B - 22, 12] }, { pod: [[78, T - 50], [81, T - 50], [85, T], [85, B + 8], [79, B + 16], [60, B + 16], [56, B + 8], [56, T + 12], [70, T - 18]] }, { fin: [[82, T - 56], [91, T - 4], [91, B + 4], [85, B + 12], [85, T]], g: 'B' }, { body: [[2, 1], [7, 18], [22, T - 24], [g + 12, T + 2], [g + 13, B + 10], [g + 8, E]] }] },
    maxf: { nose: 62, half: 112, parts: (g, T, B, E) => [{ bar: [42, 72, T - 2, 14] }, { bar: [42, 72, B - 14, 14] }, { fin: [[106, T - 60], [102, T - 60], [96, T - 34], [110, T - 24]], g: 'B' }, { fin: [[76, T - 54], [72, T - 54], [66, T - 28], [82, T - 34]], g: 'B' }, { fin: [[106, B + 46], [102, B + 46], [94, B + 18], [110, B + 10]], g: 'B' }, { pod: [[72, T - 36], [102, T - 36], [110, T - 28], [110, T + 22], [102, T + 30], [72, T + 30], [62, T + 20], [62, T - 26]] }, { pod: [[72, B - 42], [102, B - 42], [110, B - 34], [110, B + 14], [102, B + 22], [72, B + 22], [62, B + 12], [62, B - 32]] }, { body: [[8, 8], [17, 3], [20, 18], [32, T - 24], [g + 16, T], [g + 16, B + 4], [g + 6, E]] }] },
    maxt: { nose: 62, half: 112, parts: (g, T, B, E) => [{ bar: [56, 88, T + 12, 8] }, { bar: [56, 88, T + 44, 8] }, { bar: [56, 88, B - 46, 8] }, { bar: [56, 88, B - 14, 8] }, { pod: [[82, T - 4], [105, T - 4], [110, T + 1], [110, T + 58], [105, T + 63], [82, T + 63], [78, T + 58], [78, T + 1]] }, { pod: [[86, T + 74], [102, T + 74], [110, T + 82], [110, B + 10], [102, B + 18], [86, B + 18], [78, B + 10], [78, T + 82]] }, { body: [[g + 18, T - 14], [g + 22, T - 10], [g + 22, B + 14], [g + 10, E]] }, { body: [[30, 3], [48, 14], [56, 34], [56, 46], [48, T - 5]], open: true }] },
  };

  /* ---------- props that fill the rooms: [width, height, draw] ---------- */
  const PROPS = {
    tank: [6, 15, (s, x, y) => s.tank(x, y, 6, 15, 'M')], bigTank: [10, 20, (s, x, y) => { s.box(x, y, 10, 20, { g: 'M', mode: 'tube', round: 3 }); s.fill(x, y + 5, 10, 2, 'B', 4); s.fill(x, y + 14, 10, 1, 'D', 1); s.fill(x + 4, y + 9, 2, 2, 'Y', 4); }],
    crate: [9, 8, (s, x, y) => s.crate(x, y, 9, 8, 'B', 2)], crate2: [7, 11, (s, x, y) => s.crate(x, y, 7, 11, 'M', 2)], small: [5, 5, (s, x, y) => { s.box(x, y, 5, 5, { g: 'B', t: 2 }); s.fill(x + 2, y, 1, 5, 'D', 2); }],
    fan: [9, 9, (s, x, y) => { s.box(x, y, 9, 9, { g: 'D', t: 3, round: 2 }); s.fill(x + 2, y + 2, 5, 5, 'K', 0); s.fill(x + 4, y + 2, 1, 5, 'M', 4); s.fill(x + 2, y + 4, 5, 1, 'M', 4); }],
    cells: [9, 12, (s, x, y) => { s.box(x, y, 9, 12, { g: 'D', t: 3 }); for (let r = 0; r < 3; r++) { s.fill(x + 2, y + 2 + r * 3, 5, 2, 'E', 2 + r % 2); } }],
    desk: [10, 6, (s, x, y) => { s.box(x, y, 10, 6, { g: 'D', t: 4 }); s.fill(x + 1, y + 1, 4, 2, 'G', 4); s.fill(x + 6, y + 1, 1, 1, 'Y', 4); s.fill(x + 8, y + 1, 1, 1, 'L', 4); s.fill(x + 1, y + 4, 7, 1, 'M', 2); }],
    bunk: [7, 13, (s, x, y) => { s.box(x, y, 7, 13, { g: 'M', t: 3 }); s.fill(x + 1, y + 1, 5, 3, 'M', 5); s.fill(x + 1, y + 5, 5, 7, 'B', 2); s.fill(x + 1, y + 5, 5, 1, 'B', 4); }],
    plant: [5, 5, (s, x, y) => { s.box(x, y, 5, 5, { g: 'M', t: 2, round: 1 }); s.fill(x + 1, y + 1, 3, 3, 'V', 3); s.fill(x + 2, y + 1, 1, 1, 'V', 5); s.fill(x + 3, y + 3, 1, 1, 'V', 1); }],
    pipes: [6, 11, (s, x, y) => { for (const a of [0, 3]) { s.box(x + a, y, 2, 11, { g: 'M', t: 4, mode: 'flat' }); s.fill(x + a + 1, y, 1, 11, 'M', 2); } s.fill(x, y + 5, 5, 2, 'D', 4); }],
    pump: [7, 7, (s, x, y) => { s.box(x, y, 7, 7, { g: 'M', mode: 'dome', round: 2 }); s.fill(x + 3, y + 3, 1, 1, 'L', 4); }],
    locker: [8, 5, (s, x, y) => { s.box(x, y, 8, 5, { g: 'M', t: 3 }); s.fill(x + 3, y + 1, 1, 3, 'D', 2); }],
  };
  /** What fills the rooms on each floor: living deck, machine deck, storage deck. */
  const DECKS = [['bunk', 'desk', 'plant', 'locker', 'cells', 'tank', 'small', 'pump'], ['bigTank', 'fan', 'pipes', 'cells', 'pump', 'tank', 'small'], ['crate', 'crate2', 'small', 'bigTank', 'crate', 'locker']];
  const DECK_NAMES = ['Living deck', 'Machine deck', 'Storage deck'];

  function draw(id, floor) {
    const S = root.GDD.ships.find(s => s.id === id), H = HULLS[id], gw = S.w * CELL, gh = S.h * CELL, per = S.engines / S.floors;
    const T = H.nose, B = T + gh, slotY = B + 5, E = slotY + CELL + 6, s = new Ship(H.half * 2 + 4, E + 9), c = s.c, room = new Uint8Array(s.w * s.h);
    let seed = [...id].reduce((a, k) => a * 31 + k.charCodeAt(0), 7 + floor * 977) % 2147483646 + 1; const rnd = () => (seed = seed * 16807 % 2147483647) / 2147483647;

    /** Painted hull wall with a dark floor inside. */
    const shell = (pts, open) => {
      const mark = new Ship(s.w, s.h); mark.part(pts, { mode: 'flat', cut: false }); s.part(pts, { t: 3 });
      let d = new Uint8Array(s.w * s.h);
      for (let y = 0; y < s.h; y++) for (let x = 0; x < s.w; x++) if (mark.has(x, y)) { let r = 4; for (let b = -4; b <= 4; b++) for (let a = -4; a <= 4; a++) if (!mark.has(x + a, y + b)) r = Math.min(r, Math.max(Math.abs(a), Math.abs(b)) - 1 + (a && b ? .5 : 0)); d[y * s.w + x] = r < 2 ? 1 : r < 3 ? 2 : 3; }
      for (let i = 0; i < d.length; i++) if (d[i]) { const x = i % s.w, y = i / s.w | 0; room[i] = 0; if (d[i] === 2) s.set(x, y, 'K', 0); if (d[i] === 3) { s.set(x, y, 'D', (x + y * 2) % 8 ? 1 : 2); room[i] = 1; } }
    };
    for (let n = 0; n < per; n++) s.engine(Math.round(c + (n - per / 2) * CELL) + 3, E - 1, 10, 6);
    for (const p of H.parts(gw / 2, T, B, E)) {
      const L = q => q.map(([a, y]) => [c - a, y]);
      if (p.bar) { const [a, b, y, h] = p.bar; s.box(c - b, y, b - a, h, { g: 'D', t: 3 }); s.fill(c - b, y + (h >> 1), b - a, 1, 'M', 3); }
      if (p.fin) s.part(L(p.fin), { g: p.g });
      if (p.pod) shell(L(p.pod));
      if (p.body) shell([...L(p.body), ...p.body.slice().reverse().map(([a, y]) => [c + a, y])]);
    }
    const take = (x, y, w, h) => { for (let b = y; b < y + h; b++) for (let a = x; a < x + w; a++) if (s.i(a, b) >= 0) room[s.i(a, b)] = 0; };
    const free = (x, y, w, h) => { for (let b = y; b < y + h; b++) for (let a = x; a < x + w; a++) if (s.i(a, b) < 0 || !room[s.i(a, b)]) return false; return true; };

    /* the grid: one tile pattern everywhere */
    const tile = (x, y, engine) => {
      for (let b = 0; b < CELL; b++) for (let a = 0; a < CELL; a++) { const edge = a === 0 || b === 0 || a === 15 || b === 15, dot = (a === 2 || a === 13) && (b === 2 || b === 13); s.set(x + a, y + b, 'F', edge ? 1 : a === 1 || b === 1 ? 4 : dot ? 1 : 3); }
      if (engine) for (let k = 0; k < 2; k++) for (let a = 0; a < 4; a++) { s.set(x + 4 + a, y + 5 + a + k * 4 - 1, 'E', 3); s.set(x + 11 - a, y + 5 + a + k * 4 - 1, 'E', 3); }
    };
    const well = (x, y, w, h) => { s.box(x - 2, y - 2, w + 4, h + 4, { g: 'M', t: 3, mode: 'flat' }); s.box(x, y, w, h, { g: 'F', mode: 'flat' }); take(x - 3, y - 3, w + 6, h + 6); };
    const gx = c - gw / 2, ex = c - per * CELL / 2;
    well(gx, T, gw, gh); for (let y = 0; y < S.h; y++) for (let x = 0; x < S.w; x++) tile(gx + x * CELL, T + y * CELL);
    well(ex, slotY, per * CELL, CELL); for (let n = 0; n < per; n++) tile(ex + n * CELL, slotY, true);

    /* nose: cockpit on the first floor, sensor or store below */
    const span = y => { let n = 0; while (room[s.i(c - 1 - n, y)]) n++; return n; };
    let y = 0; while (y < T && span(y) < 5) y++;
    const half = Math.min(18, span(y + 5), span(y + 9));
    if (half >= 5 && y + 18 < T) {
      if (!floor) { // window, console, seats
        const w = Math.max(5, half); s.box(c - w, y, w * 2, 5, { g: 'G', t: 3 }); s.fill(c - w + 1, y + 1, 4, 1, 'G', 5); s.box(c - w, y + 6, w * 2, 4, { g: 'D', t: 4 }); for (let a = 2; a < w; a += 3) s.set(c - a, y + 7, 'YLE'[a % 3], 4);
        const seat = x => { s.box(x, y + 12, 6, 6, { g: 'B', t: 3, round: 1 }); s.fill(x + 1, y + 15, 4, 2, 'B', 1); }; if (half > 9) seat(c - 8); else seat(c - 3);
        take(c - w - 1, y - 1, w * 2 + 2, 20);
      } else { const r = Math.min(8, half); s.box(c - r, y + 1, r * 2, r * 2, { g: 'M', mode: 'dome', round: 3 }); s.box(c - r + 3, y + 4, r * 2 - 6, r * 2 - 6, { g: floor === 1 ? 'E' : 'B', t: 3, mode: 'dome', round: 1 }); take(c - r - 1, y, r * 2 + 2, r * 2 + 2); }
    }
    /* fill the rooms (left half; the right half is its mirror) */
    const names = S.floors === 1 ? [...DECKS[0], 'pipes', 'crate'] : DECKS[floor]; let plants = 2;
    for (let b = 0; b < s.h; b++) for (let a = 0; a < c; a++) {
      if (!room[s.i(a, b)]) continue;
      const order = names.filter(n => n !== 'plant' || plants > 0).map(n => [PROPS[n][0] * PROPS[n][1] * (.2 + rnd()), n]).sort((p, q) => q[0] - p[0]);
      for (const [, n] of order) {
        const [w, h, f] = PROPS[n]; if (a + w > c || !free(a, b, w, h)) continue;
        if (w * h < 40 && rnd() < .7) { take(a, b, w + 1, h + 2); break; } // leave free floor
        if (n === 'plant') plants--;
        // the same thing in a short row, then a gap to walk through
        let y = b, k = n === 'plant' ? 1 : 2 + (rnd() * 2 | 0);
        for (; k && free(a, y, w, h); k--, y += h + 1) { f(s, a, y); s.tone(a, y, w, h, -1, 'M'); take(a - 1, y - 1, w + 2, h + 2); }
        take(a - 1, y, w + 2, 4); break;
      }
    }
    s.finish();
    return { s, grid: { x: gx, y: T, cols: S.w, rows: S.h }, engines: { x: ex, y: slotY, count: per } };
  }
  /** Picture of one floor, with the pixel position of its grid and engine slots (cell = 16 px). */
  /** The top-down plan of a ship in pixels (cell = 16 px): hull parts, grid and engine slots. The 3D models are built from it. */
  root.SPRITES.plan = id => {
    const S = root.GDD.ships.find(s => s.id === id), H = HULLS[id], T = H.nose, B = T + S.h * CELL, slotY = B + 5, E = slotY + CELL + 6;
    return { cell: CELL, half: H.half, grid: { w: S.w, h: S.h, top: T }, engineRow: slotY, end: E, perFloor: S.engines / S.floors, parts: H.parts(S.w * CELL / 2, T, B, E) };
  };
  root.SPRITES.inner = (id, floor = 0, paint) => {
    const { s, grid, engines } = draw(id, floor), p = palette(paint), add = palette({ main: '#46536b', accent: '#4f9e54' }); p.F = add.A; p.V = add.B;
    return { w: s.w, h: s.h, data: paintInto(s, p), grid, engines, cell: CELL, name: DECK_NAMES[floor] };
  };
})(typeof window !== 'undefined' ? window : globalThis);
